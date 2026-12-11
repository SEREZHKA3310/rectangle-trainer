using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FileAnalyzer.App.Services;
using FileAnalyzer.App.ViewModels;
using FileAnalyzer.App.Views;
using FileAnalyzer.Core.Services;

namespace FileAnalyzer.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Composition root: единственное место, где приложение знает
            // о конкретных реализациях сервисов.
            var folderPicker = new FolderPickerService();
            var dialogs = new DialogService();

            var viewModel = new MainWindowViewModel(
                new DuplicateFinder(),
                new FileDeleter(),
                folderPicker,
                dialogs);

            var window = new MainWindow
            {
                DataContext = viewModel
            };

            folderPicker.Owner = window;
            dialogs.Owner = window;

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
