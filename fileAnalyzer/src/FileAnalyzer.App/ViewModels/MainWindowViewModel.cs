using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileAnalyzer.App.Common;
using FileAnalyzer.App.Services;
using FileAnalyzer.Core.Formatting;
using FileAnalyzer.Core.Models;
using FileAnalyzer.Core.Services;

namespace FileAnalyzer.App.ViewModels;

/// <summary>
/// ViewModel главного окна: состояние экрана, команды и статистика.
/// Вся работа с файловой системой выполняется в <see cref="FileAnalyzer.Core"/>.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly IDuplicateFinder _finder;
    private readonly IFileDeleter _deleter;
    private readonly IFolderPickerService _folderPicker;
    private readonly IDialogService _dialogs;

    private CancellationTokenSource? _scanCancellation;
    private int _scanGeneration;
    private IReadOnlyList<ScanIssue> _issues = [];

    public MainWindowViewModel(
        IDuplicateFinder finder,
        IFileDeleter deleter,
        IFolderPickerService folderPicker,
        IDialogService dialogs)
    {
        _finder = finder;
        _deleter = deleter;
        _folderPicker = folderPicker;
        _dialogs = dialogs;

        UpdateEmptyState();
    }

    public ObservableCollection<DuplicateGroupViewModel> Groups { get; } = [];

    [ObservableProperty]
    public partial string FolderPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = "Выберите папку и запустите сканирование.";

    [ObservableProperty]
    public partial string PhaseText { get; set; } = "Сканирование…";

    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int ScannedFileCount { get; set; }

    [ObservableProperty]
    public partial int GroupCount { get; set; }

    [ObservableProperty]
    public partial int DuplicateCount { get; set; }

    [ObservableProperty]
    public partial long ReclaimableBytes { get; set; }

    [ObservableProperty]
    public partial int SelectedCount { get; set; }

    [ObservableProperty]
    public partial long SelectedBytes { get; set; }

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial bool HasIssues { get; set; }

    [ObservableProperty]
    public partial bool HasScanned { get; set; }

    [ObservableProperty]
    public partial string EmptyStateTitle { get; set; } = "Готов к работе";

    [ObservableProperty]
    public partial string EmptyStateText { get; set; } =
        "Выберите папку и нажмите «Сканировать». Приложение найдёт файлы с одинаковым содержимым.";

    // ----- Производные свойства для привязок -----

    public bool IsIdle => !IsBusy;

    public bool IsEmptyStateVisible => !IsBusy && !HasResults;

    public string ScannedFilesText => ScannedFileCount.ToString("N0");

    public string GroupCountText => GroupCount.ToString("N0");

    public string DuplicateCountText => DuplicateCount.ToString("N0");

    public string ReclaimableText => ByteSize.Format(ReclaimableBytes);

    public string ResultsSummary => $"Найдено {Plural.Groups(GroupCount)} · {Plural.Copies(DuplicateCount)}";

    public string IssuesSummary => $"Пропущено объектов: {_issues.Count} · показать подробности";

    public string SelectionText => SelectedCount == 0
        ? "Ничего не выбрано"
        : $"Выбрано: {Plural.Files(SelectedCount)} · {ByteSize.Format(SelectedBytes)}";

    public string DeleteButtonText => SelectedCount == 0
        ? "Удалить выбранные"
        : $"Удалить выбранные ({SelectedCount})";

    // ----- Уведомления о зависимых свойствах -----

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(IsEmptyStateVisible));
        NotifyCommands();
    }

    partial void OnHasResultsChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEmptyStateVisible));
        SelectRedundantCommand.NotifyCanExecuteChanged();
        ClearSelectionCommand.NotifyCanExecuteChanged();
    }

    partial void OnFolderPathChanged(string value) => ScanCommand.NotifyCanExecuteChanged();

    partial void OnScannedFileCountChanged(int value) => OnPropertyChanged(nameof(ScannedFilesText));

    partial void OnGroupCountChanged(int value)
    {
        OnPropertyChanged(nameof(GroupCountText));
        OnPropertyChanged(nameof(ResultsSummary));
    }

    partial void OnDuplicateCountChanged(int value)
    {
        OnPropertyChanged(nameof(DuplicateCountText));
        OnPropertyChanged(nameof(ResultsSummary));
    }

    partial void OnReclaimableBytesChanged(long value) => OnPropertyChanged(nameof(ReclaimableText));

    partial void OnSelectedCountChanged(int value)
    {
        OnPropertyChanged(nameof(SelectionText));
        OnPropertyChanged(nameof(DeleteButtonText));
        DeleteSelectedCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedBytesChanged(long value) => OnPropertyChanged(nameof(SelectionText));

    partial void OnHasIssuesChanged(bool value)
    {
        OnPropertyChanged(nameof(IssuesSummary));
        ShowIssuesCommand.NotifyCanExecuteChanged();
    }

    // ----- Команды -----

    private bool CanBrowse() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanBrowse))]
    private async Task BrowseAsync()
    {
        var selected = await _folderPicker.PickFolderAsync(FolderPath);
        if (string.IsNullOrWhiteSpace(selected))
        {
            return;
        }

        ClearResults();
        FolderPath = selected;
        StatusText = "Папка выбрана. Нажмите «Сканировать», чтобы найти дубликаты.";
    }

    private bool CanScan() => !IsBusy && !string.IsNullOrWhiteSpace(FolderPath);

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        if (!Directory.Exists(FolderPath))
        {
            StatusText = $"Папка не найдена: {FolderPath}";
            return;
        }

        CancelActiveScan();
        var cancellation = new CancellationTokenSource();
        _scanCancellation = cancellation;
        var generation = ++_scanGeneration;

        ClearResults();
        IsBusy = true;
        IsProgressIndeterminate = true;
        ProgressValue = 0;
        PhaseText = "Поиск файлов…";
        ProgressText = string.Empty;
        StatusText = FolderPath;

        var progress = new Progress<ScanProgress>(report =>
        {
            if (generation == _scanGeneration)
            {
                ApplyProgress(report);
            }
        });

        try
        {
            var result = await _finder.FindDuplicatesAsync(FolderPath, progress, cancellation.Token);
            if (generation != _scanGeneration)
            {
                return;
            }

            ApplyResult(result);
        }
        catch (OperationCanceledException)
        {
            if (generation == _scanGeneration)
            {
                StatusText = "Сканирование отменено.";
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (generation == _scanGeneration)
            {
                StatusText = $"Не удалось прочитать папку: {exception.Message}";
            }
        }
        catch (Exception exception)
        {
            if (generation == _scanGeneration)
            {
                StatusText = $"Ошибка сканирования: {exception.Message}";
            }
        }
        finally
        {
            if (generation == _scanGeneration)
            {
                IsBusy = false;
                IsProgressIndeterminate = false;
                UpdateEmptyState();
            }

            if (ReferenceEquals(_scanCancellation, cancellation))
            {
                _scanCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    private bool CanCancel() => IsBusy;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => CancelActiveScan();

    /// <summary>Отменяет текущее сканирование (используется и при закрытии окна).</summary>
    public void CancelActiveScan() => _scanCancellation?.Cancel();

    private bool CanSelect() => HasResults && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanSelect))]
    private void SelectRedundant()
    {
        foreach (var group in Groups)
        {
            for (var i = 1; i < group.Files.Count; i++)
            {
                group.Files[i].IsSelected = true;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanSelect))]
    private void ClearSelection()
    {
        foreach (var file in Groups.SelectMany(group => group.Files))
        {
            file.IsSelected = false;
        }
    }

    [RelayCommand(CanExecute = nameof(HasIssues))]
    private async Task ShowIssuesAsync()
    {
        if (_issues.Count == 0)
        {
            return;
        }

        const int limit = 30;
        var lines = _issues
            .Take(limit)
            .Select(issue => $"{issue.Path}\n   {issue.Message}");

        var message = string.Join("\n\n", lines);
        if (_issues.Count > limit)
        {
            message += $"\n\n…и ещё {_issues.Count - limit}.";
        }

        await _dialogs.ShowMessageAsync("Пропущенные объекты", message);
    }

    private bool CanDeleteSelected() => !IsBusy && SelectedCount > 0;

    [RelayCommand(CanExecute = nameof(CanDeleteSelected))]
    private async Task DeleteSelectedAsync()
    {
        var selected = Groups
            .SelectMany(group => group.Files)
            .Where(file => file.IsSelected)
            .ToList();

        if (selected.Count == 0)
        {
            return;
        }

        var totalBytes = selected.Sum(file => file.Size);
        var confirmed = await _dialogs.ConfirmAsync(
            "Удалить выбранные файлы?",
            $"Будет удалено {Plural.Files(selected.Count)} общим размером {ByteSize.Format(totalBytes)}.\n\n" +
            "Файлы удаляются безвозвратно, минуя корзину.",
            "Удалить");

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        StatusText = "Удаление файлов…";

        try
        {
            var result = await _deleter.DeleteAsync(selected.Select(file => file.FullPath).ToArray());
            RemoveDeletedFiles(result);

            StatusText = result.FailedCount == 0
                ? $"Удалено {Plural.Files(result.DeletedCount)} · освобождено {result.FreedText}"
                : $"Удалено {Plural.Files(result.DeletedCount)} · не удалось удалить: {result.FailedCount}";

            if (result.FailedCount > 0)
            {
                const int limit = 30;
                var message = string.Join(
                    "\n\n",
                    result.Failed.Take(limit).Select(failure => $"{failure.Path}\n   {failure.Message}"));

                await _dialogs.ShowMessageAsync("Не удалось удалить часть файлов", message);
            }
        }
        catch (Exception exception)
        {
            StatusText = $"Ошибка удаления: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            UpdateEmptyState();
        }
    }

    // ----- Вспомогательные методы -----

    private void ApplyProgress(ScanProgress progress)
    {
        switch (progress.Phase)
        {
            case ScanPhase.Enumerating:
                PhaseText = "Поиск файлов…";
                IsProgressIndeterminate = true;
                ProgressText = progress.Processed == 0
                    ? string.Empty
                    : $"найдено {progress.Processed:N0}";
                break;

            case ScanPhase.Hashing:
                PhaseText = "Сравнение содержимого (SHA-256)…";
                IsProgressIndeterminate = false;
                ProgressValue = progress.Percent;
                ProgressText = $"{progress.Processed:N0} / {progress.Total:N0}";
                break;

            case ScanPhase.Completed:
                IsProgressIndeterminate = false;
                ProgressValue = 100;
                break;
        }
    }

    private void ApplyResult(ScanResult result)
    {
        foreach (var group in result.Groups)
        {
            var groupViewModel = new DuplicateGroupViewModel(group);
            AttachGroup(groupViewModel);
            Groups.Add(groupViewModel);
        }

        ScannedFileCount = result.ScannedFileCount;
        GroupCount = result.GroupCount;
        DuplicateCount = result.DuplicateFileCount;
        ReclaimableBytes = result.ReclaimableBytes;
        HasResults = GroupCount > 0;
        HasScanned = true;
        _issues = result.Issues;
        HasIssues = _issues.Count > 0;

        RecalculateSelection();
        UpdateEmptyState();

        StatusText = HasResults
            ? $"Готово за {result.Elapsed.TotalSeconds:0.0} с · {Plural.Groups(GroupCount)} · {Plural.Copies(DuplicateCount)}"
            : $"Готово за {result.Elapsed.TotalSeconds:0.0} с · дубликаты не найдены";

        if (HasIssues)
        {
            StatusText += $" · пропущено объектов: {_issues.Count}";
        }
    }

    private void AttachGroup(DuplicateGroupViewModel group)
    {
        foreach (var file in group.Files)
        {
            file.PropertyChanged += OnFilePropertyChanged;
        }
    }

    private void DetachGroup(DuplicateGroupViewModel group)
    {
        foreach (var file in group.Files)
        {
            file.PropertyChanged -= OnFilePropertyChanged;
        }
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DuplicateFileViewModel.IsSelected))
        {
            RecalculateSelection();
        }
    }

    private void RecalculateSelection()
    {
        var selected = Groups
            .SelectMany(group => group.Files)
            .Where(file => file.IsSelected)
            .ToList();

        SelectedCount = selected.Count;
        SelectedBytes = selected.Sum(file => file.Size);
    }

    private void RemoveDeletedFiles(DeleteResult result)
    {
        var deleted = new HashSet<string>(result.Deleted, StringComparer.OrdinalIgnoreCase);

        for (var index = Groups.Count - 1; index >= 0; index--)
        {
            var group = Groups[index];

            foreach (var file in group.Files.Where(file => deleted.Contains(file.FullPath)).ToList())
            {
                file.PropertyChanged -= OnFilePropertyChanged;
                group.Files.Remove(file);
            }

            if (group.Files.Count < 2)
            {
                DetachGroup(group);
                Groups.RemoveAt(index);
            }
            else
            {
                group.RefreshStatistics();
            }
        }

        ScannedFileCount = Math.Max(0, ScannedFileCount - result.DeletedCount);
        GroupCount = Groups.Count;
        DuplicateCount = Groups.Sum(group => group.RedundantCount);
        ReclaimableBytes = Groups.Sum(group => group.WastedBytes);
        HasResults = Groups.Count > 0;

        RecalculateSelection();
    }

    private void ClearResults()
    {
        foreach (var group in Groups)
        {
            DetachGroup(group);
        }

        Groups.Clear();
        ScannedFileCount = 0;
        GroupCount = 0;
        DuplicateCount = 0;
        ReclaimableBytes = 0;
        HasResults = false;
        HasIssues = false;
        HasScanned = false;
        _issues = [];
        SelectedCount = 0;
        SelectedBytes = 0;
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        if (HasResults)
        {
            return;
        }

        if (HasScanned)
        {
            EmptyStateTitle = "Дубликаты не найдены";
            EmptyStateText = "В выбранной папке нет файлов с одинаковым содержимым.";
        }
        else
        {
            EmptyStateTitle = "Начните сканирование";
            EmptyStateText = "Выберите папку и нажмите «Сканировать». Приложение найдёт файлы с одинаковым содержимым.";
        }
    }

    private void NotifyCommands()
    {
        BrowseCommand.NotifyCanExecuteChanged();
        ScanCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
        SelectRedundantCommand.NotifyCanExecuteChanged();
        ClearSelectionCommand.NotifyCanExecuteChanged();
        DeleteSelectedCommand.NotifyCanExecuteChanged();
    }
}
