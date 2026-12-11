using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileAnalyzer.App.Common;
using FileAnalyzer.Core.Formatting;
using FileAnalyzer.Core.Models;

namespace FileAnalyzer.App.ViewModels;

/// <summary>
/// Группа файлов с одинаковым содержимым в терминах UI.
/// </summary>
public sealed partial class DuplicateGroupViewModel : ObservableObject
{
    public DuplicateGroupViewModel(DuplicateGroup group)
    {
        Hash = group.Hash;
        Size = group.Size;
        Files = new ObservableCollection<DuplicateFileViewModel>(
            group.Files.Select(file => new DuplicateFileViewModel(file)));
    }

    public string Hash { get; }

    public long Size { get; }

    public ObservableCollection<DuplicateFileViewModel> Files { get; }

    public int RedundantCount => Math.Max(0, Files.Count - 1);

    public long WastedBytes => Size * RedundantCount;

    public string CountText => Plural.Copies(Files.Count);

    public string SizeText => $"Размер: {ByteSize.Format(Size)}";

    public string WastedText => $"Лишних: {RedundantCount} · {ByteSize.Format(WastedBytes)}";

    public string HashShort => Hash.Length > 16 ? Hash[..16] + "…" : Hash;

    /// <summary>Помечает все копии, кроме первой, — безопасный вариант «удалить лишние».</summary>
    [RelayCommand]
    private void SelectRedundant()
    {
        for (var i = 1; i < Files.Count; i++)
        {
            Files[i].IsSelected = true;
        }
    }

    public void RefreshStatistics()
    {
        OnPropertyChanged(nameof(RedundantCount));
        OnPropertyChanged(nameof(WastedBytes));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(WastedText));
    }
}
