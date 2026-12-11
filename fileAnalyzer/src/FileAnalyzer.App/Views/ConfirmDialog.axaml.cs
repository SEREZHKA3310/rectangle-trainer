using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FileAnalyzer.App.Views;

/// <summary>
/// Небольшое модальное окно подтверждения действия.
/// Возвращает true, если пользователь подтвердил операцию.
/// </summary>
public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    public ConfirmDialog(string header, string message, string confirmText)
        : this()
    {
        HeaderText.Text = header;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
