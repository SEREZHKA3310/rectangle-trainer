using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace RectangleTrainer.App;

public partial class SettingsWindow : Window
{
    public SettingsWindow() => InitializeComponent();

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.Escape || e.Handled) return;
        Close();
        e.Handled = true;
    }
}
