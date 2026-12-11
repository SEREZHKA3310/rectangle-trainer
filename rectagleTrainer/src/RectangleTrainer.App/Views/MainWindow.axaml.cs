using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using RectangleTrainer.App.ViewModels;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private Window? _dialog;

    public MainWindow()
    {
        _viewModel = new MainWindowViewModel(new SettingsStore(), App.StartupOptions);
        InitializeComponent();
        DataContext = _viewModel;
        CreateProgressSegments();
        CreateMatchCards();
        Drawing.Dragged += _viewModel.Move;
        _viewModel.PageChanged += ResetPage;
        Closed += (_, _) =>
        {
            Drawing.Dragged -= _viewModel.Move;
            _viewModel.PageChanged -= ResetPage;
        };

        SizeChanged += (_, e) => ArrangePage(e.NewSize);
        ArrangePage(new Size(Width, Height));
    }

    private void ResetPage(object? sender, EventArgs e)
    {
        Drawing.CancelDrag();
        PageScroll.Offset = default;
    }

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        if (_dialog != null) return;
        _dialog = new SettingsWindow { DataContext = _viewModel };
        try { await _dialog.ShowDialog(this); }
        finally { _dialog = null; }
    }

    private void ArrangePage(Size size)
    {
        var width = size.Width;
        bool shortWindow = size.Height < 580;
        TopBar.Height = shortWindow ? 44 : 60;
        Game.Spacing = shortWindow ? 6 : 12;
        StageHeader.Padding = new Thickness(shortWindow ? 10 : 20);
        StageKind.IsVisible = !shortWindow;
        TaskTitle.FontSize = shortWindow ? 21 : 26;
        MatchPanel.Padding = new Thickness(shortWindow ? 8 : 14);
        MatchContent.Spacing = shortWindow ? 4 : 9;
        foreach (var preview in _previews)
            preview.Height = shortWindow ? 44 : 90;
        bool compact = width < 720;
        Body.Margin = new Thickness(compact ? 12 : 26, shortWindow ? 6 : compact ? 14 : 22);
        HeroArt.IsVisible = width >= 630;
        HeroGrid.ColumnDefinitions = new ColumnDefinitions(HeroArt.IsVisible ? "6*,5*" : "*,0");
        StackIfNarrow(IntroGrid, MatchIntro, compact, "*,*");
        StackIfNarrow(ResizePanel, ResizeInfo, compact, "5*,3*");
        Drawing.Height = compact ? 224 : 270;
    }

    private static void StackIfNarrow(Grid grid, Control second, bool stacked, string columns)
    {
        grid.ColumnDefinitions = new ColumnDefinitions(stacked ? "*" : columns);
        grid.RowDefinitions = new RowDefinitions(stacked ? "Auto,Auto" : "Auto");
        Grid.SetColumn(second, stacked ? 0 : 1);
        Grid.SetRow(second, stacked ? 1 : 0);
    }
}
