using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow : Window
{
    private readonly SettingsStore _store = new();
    private readonly LevelGenerator _generator = new();
    private readonly AppSettings _saved;
    private readonly AppSettings _settings;
    private TrainerMode _mode = TrainerMode.Quiz;
    private LevelSession? _level;
    private bool _updating;
    private int _selectedFigure;
    private Window? _dialog;

    public MainWindow()
    {
        _saved = _store.Load();
        _settings = App.StartupOptions.ApplyTo(_saved);
        Appearance.Apply(Application.Current!, _settings);
        InitializeComponent();
        for (var i = 0; i < LevelGenerator.Length; i++)
        {
            var segment = new Border { CornerRadius = new CornerRadius(4) };
            Grid.SetColumn(segment, i);
            ProgressTrack.Children.Add(segment);
        }
        CreateMatchCards();
        Drawing.Dragged += (handle, x, y) =>
        {
            _level?.Move(handle, x, y);
            RefreshStage();
        };
        MeasureBox.SelectionChanged += (_, _) =>
        {
            if (_updating || MeasureBox.SelectedIndex < 0) return;
            ChangeInteraction((MeasurementMode)MeasureBox.SelectedIndex);
        };
        AddHandler(KeyDownEvent, HandleShortcut, RoutingStrategies.Tunnel);
        SizeChanged += (_, e) => ArrangePage(e.NewSize);
        ArrangePage(new Size(Width, Height));
        Refresh();
    }

    private static string ModeName(TrainerMode mode) => mode == TrainerMode.Learning ? "Обучение" : "Проверка знаний";
    private static string QuantityName(TaskKind kind) => kind == TaskKind.Area ? "Площадь" : "Периметр";
    private static string Units(TaskKind kind) => kind == TaskKind.Area ? "ед²" : "ед.";
    private static IBrush Brush(string key) => (IBrush)Application.Current!.Resources[key]!;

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

    private void Start_Click(object? sender, RoutedEventArgs e) => Start();
    private void Start()
    {
        _level = new LevelSession(_generator.Create(App.StartupOptions.TaskKind), _mode);
        EnterPage();
    }

    private void Next_Click(object? sender, RoutedEventArgs e) => Next();
    private void Next()
    {
        if (_level?.Advance() == true) EnterPage();
    }

    private void EnterPage()
    {
        Drawing.CancelDrag();
        _selectedFigure = 0;
        AnswerBox.Text = "";
        InputMessage.IsVisible = false;
        PageScroll.Offset = default;
        Refresh();
    }

    private void Refresh()
    {
        Home.IsVisible = _level is null;
        HomeMode.Text = ModeName(_mode);
        Results.IsVisible = _level?.Finished == true;
        Game.IsVisible = _level is { Finished: false };
        if (Results.IsVisible && _level is { } completed)
            ResultText.Text = completed.Mode == TrainerMode.Learning
                ? $"Пройдено этапов — {completed.Completed} из {LevelGenerator.Length}."
                : $"Верно с первой попытки — {completed.CorrectFirstTime} из {LevelGenerator.Length}.";
        if (Game.IsVisible) RefreshStage();
    }

    private void RefreshStage()
    {
        if (_level?.Stage is not { } stage) return;
        GameMode.Text = ModeName(_level.Mode);
        StageCounter.Text = $"Этап {_level.Completed + 1} из {LevelGenerator.Length}";
        for (var i = 0; i < ProgressTrack.Children.Count; i++)
        {
            var bar = (Border)ProgressTrack.Children[i];
            bar.Background = Brush(i <= _level.Completed ? "ActionBrush" : "RuleBrush");
            bar.Opacity = i == _level.Completed ? .65 : 1;
        }
        bool resizeTask = stage is ResizeStage;
        ResizePanel.IsVisible = resizeTask;
        MatchPanel.IsVisible = !resizeTask;
        if (stage is ResizeStage resize) RefreshResize(resize);
        else RefreshMatch((MatchStage)stage);

        CheckButton.IsEnabled = _level.CanCheck;
        CheckButton.IsVisible = !_level.LastCheck.HasValue;
        NextButton.IsVisible = _level.CanAdvance;
        NextButton.Content = _level.Completed + 1 == LevelGenerator.Length ? "Посмотреть итог" : "Следующий этап";
        FeedbackCard.IsVisible = _level.LastCheck.HasValue;
        if (_level.LastCheck is { } correct)
        {
            FeedbackCard.Background = Brush(correct ? "SuccessBrush" : "ErrorBrush");
            FeedbackText.Foreground = Brush(correct ? "SuccessInkBrush" : "ErrorInkBrush");
            FeedbackText.Text = correct
                ? (resizeTask ? "Верно! Цель достигнута." : "Верно! Все три пары собраны.")
                : (resizeTask ? "Пока не совпало. Измените размеры и проверьте ещё раз."
                              : "Есть несовпадения. Измените пары и проверьте ещё раз.");
        }
        ExplanationCard.IsVisible = _level.ExplanationVisible;
        if (!_level.ExplanationVisible)
        {
            ExplanationText.Text = null;
        }
        else if (stage is ResizeStage goal)
        {
            ExplanationTitle.Text = "Один из вариантов";
            ExplanationText.Text = $"Возьмите стороны {goal.Example.A} и {goal.Example.B}. {goal.Example.Formula(goal.Quantity)}";
        }
        else if (stage is MatchStage pairs)
        {
            ExplanationTitle.Text = "Правильные пары";
            ExplanationText.Text = string.Join("\n", pairs.Figures.Select((figure, i) =>
                $"Фигура {i + 1}   ·   {figure.Formula(pairs.Quantity)}"));
        }
    }

    private void RefreshResize(ResizeStage stage)
    {
        var rectangle = _level!.Rectangle!;
        var size = rectangle.Size;
        bool area = stage.Quantity == TaskKind.Area;
        StageKind.Text = "Изменение фигуры";
        TaskTitle.Text = $"{QuantityName(stage.Quantity)} — {stage.Target} {Units(stage.Quantity)}";
        TaskSubtitle.Text = area ? "Измените прямоугольник, чтобы получить заданную площадь."
                                 : "Измените прямоугольник, чтобы получить заданный периметр.";
        Drawing.Figure = rectangle;
        Drawing.Dark = _settings.Theme == AppTheme.Dark;
        Drawing.Accent = Color.Parse(_settings.AccentColor);
        Drawing.Measurement = _settings.MeasurementMode;
        Drawing.InvalidateVisual();
        _updating = true;
        MeasureBox.SelectedIndex = (int)_settings.MeasurementMode;
        _updating = false;
        CurrentSize.Text = $"Стороны: {size.A} × {size.B} ед.";
        bool learning = _level.Mode == TrainerMode.Learning;
        Calculations.IsVisible = learning;
        CurrentArea.Text = learning ? size.Formula(TaskKind.Area) : null;
        CurrentPerimeter.Text = learning ? size.Formula(TaskKind.Perimeter) : null;
        GoalStatus.Text = learning ? (stage.Satisfies(size) ? "Цель достигнута!" : "Цель ещё не достигнута") : null;
    }

    private void Check_Click(object? sender, RoutedEventArgs e) => Check();
    private void Check()
    {
        if (_level?.Check() is null) return;
        RefreshStage();
    }

    private void HandleShortcut(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || _dialog != null) return;
        var focused = FocusManager?.GetFocusedElement();
        if (focused is TextBox)
        {
            if (e.Key == Key.Enter && ReferenceEquals(focused, AnswerBox))
            {
                AssignTyped();
                e.Handled = true;
            }
            return;
        }
        if (focused is ComboBox { IsDropDownOpen: true }) return;
        if (e.Key == Key.N)
        {
            if (_level is null || _level.Finished) Start(); else Next();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && (focused is not (Button or ComboBox) ||
                 (focused is Button { } card && (_figures.Contains(card) || _options.Contains(card)) && _level?.CanCheck == true)))
        {
            if (_level is null || _level.Finished) Start();
            else if (_level.CanAdvance) Next();
            else Check();
            e.Handled = true;
        }
    }
}
