using Avalonia.Controls;
using FileAnalyzer.App.ViewModels;

namespace FileAnalyzer.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CancelActiveScan();
        }

        base.OnClosing(e);
    }
}
