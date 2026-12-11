using Avalonia.Controls;
using FileAnalyzer.App.Views;

namespace FileAnalyzer.App.Services;

/// <summary>
/// Реализация диалогов на отдельных окнах Avalonia.
/// </summary>
public sealed class DialogService : IDialogService
{
    public Window? Owner { get; set; }

    public async Task<bool> ConfirmAsync(string header, string message, string confirmText)
    {
        if (Owner is null)
        {
            return false;
        }

        var dialog = new ConfirmDialog(header, message, confirmText);
        return await dialog.ShowDialog<bool>(Owner).ConfigureAwait(true);
    }

    public async Task ShowMessageAsync(string header, string message)
    {
        if (Owner is null)
        {
            return;
        }

        var dialog = new MessageDialog(header, message);
        await dialog.ShowDialog(Owner).ConfigureAwait(true);
    }
}
