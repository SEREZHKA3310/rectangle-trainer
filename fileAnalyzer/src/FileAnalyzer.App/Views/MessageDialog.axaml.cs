using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FileAnalyzer.App.Views;

/// <summary>
/// Модальное окно с текстом отчёта (например, списком ошибок удаления).
/// </summary>
public partial class MessageDialog : Window
{
    public MessageDialog()
    {
        InitializeComponent();
    }

    public MessageDialog(string header, string message)
        : this()
    {
        HeaderText.Text = header;
        MessageText.Text = message;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
