using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using RectangleTrainer.App.ViewModels;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private Window? _dialog;

    public MainWindow() : this(new MainWindowViewModel(new SettingsStore(), App.StartupOptions)) { }

    public MainWindow(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        ApplyAppearance();
        InitializeComponent();
        DataContext = viewModel;
        CreateProgressSegments();
        CreateMatchCards();
        Drawing.Dragged += viewModel.Move;
        viewModel.PageChanged += ResetPage;
        viewModel.AppearanceChanged += RefreshAppearance;
        Closed += (_, _) =>
        {
            Drawing.Dragged -= viewModel.Move;
            viewModel.PageChanged -= ResetPage;
            viewModel.AppearanceChanged -= RefreshAppearance;
        };
        AddHandler(KeyDownEvent, HandleShortcut, RoutingStrategies.Tunnel);
        SizeChanged += (_, e) => ArrangePage(e.NewSize);
        ArrangePage(new Size(Width, Height));
    }

    private void ResetPage(object? sender, EventArgs e)
    {
        Drawing.CancelDrag();
        PageScroll.Offset = default;
    }

    private void RefreshAppearance(object? sender, EventArgs e) => ApplyAppearance();

    private void ApplyAppearance() => Appearance.Apply(Application.Current!, _viewModel.Dark, _viewModel.AccentColor);

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        if (_dialog != null) return;
        _viewModel.PrepareSettings();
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

    private void HandleShortcut(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || _dialog != null) return;
        var focused = FocusManager?.GetFocusedElement();
        if (focused is TextBox)
        {
            if (e.Key == Key.Enter && ReferenceEquals(focused, AnswerBox))
            {
                _viewModel.AssignTypedCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }
        if (focused is ComboBox { IsDropDownOpen: true }) return;
        if (e.Key == Key.N)
        {
            var command = _viewModel.IsPlaying ? _viewModel.NextCommand : _viewModel.StartCommand;
            command.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && (focused is not (Button or ComboBox) ||
                 (focused is Button { } card && card.Classes.Contains("cardChoice") && _viewModel.CanCheck)))
        {
            var command = !_viewModel.IsPlaying ? _viewModel.StartCommand
                : _viewModel.CanAdvance ? _viewModel.NextCommand : _viewModel.CheckCommand;
            command.Execute(null);
            e.Handled = true;
        }
    }
}
