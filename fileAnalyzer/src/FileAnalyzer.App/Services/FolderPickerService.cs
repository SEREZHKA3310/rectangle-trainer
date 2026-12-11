using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace FileAnalyzer.App.Services;

/// <summary>
/// Выбор папки средствами Avalonia (StorageProvider) — без привязки ViewModel
/// к конкретному окну.
/// </summary>
public interface IFolderPickerService
{
    Task<string?> PickFolderAsync(string? suggestedPath = null);
}

/// <summary>
/// Модальные диалоги приложения.
/// </summary>
public interface IDialogService
{
    Task<bool> ConfirmAsync(string header, string message, string confirmText);

    Task ShowMessageAsync(string header, string message);
}

/// <summary>
/// Реализация выбора папки поверх StorageProvider главного окна.
/// </summary>
public sealed class FolderPickerService : IFolderPickerService
{
    public Window? Owner { get; set; }

    public async Task<string?> PickFolderAsync(string? suggestedPath = null)
    {
        if (Owner is null)
        {
            return null;
        }

        var startLocation = await TryResolveStartLocationAsync(suggestedPath);

        var folders = await Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Выберите папку для сканирования",
            AllowMultiple = false,
            SuggestedStartLocation = startLocation
        });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    private async Task<IStorageFolder?> TryResolveStartLocationAsync(string? path)
    {
        if (Owner is null || string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return null;
        }

        try
        {
            return await Owner.StorageProvider.TryGetFolderFromPathAsync(new Uri(Path.GetFullPath(path)));
        }
        catch (Exception)
        {
            return null;
        }
    }
}
