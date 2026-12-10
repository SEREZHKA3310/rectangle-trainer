using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using RectangleTrainer.Core;

namespace RectangleTrainer.App.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly SettingsStore _store;
    private readonly CommandLineOptions _options;
    private readonly LevelGenerator _generator = new();
    private readonly AppSettings _saved;
    private readonly AppSettings _settings;
    private readonly RelayCommand _check;
    private readonly RelayCommand _next;
    private TrainerMode _mode = TrainerMode.Quiz;
    private LevelSession? _level;
    private int _selectedFigure;

    public MainWindowViewModel(SettingsStore store, CommandLineOptions options)
    {
        _store = store;
        _options = options;
        _saved = store.Load();
        _settings = options.ApplyTo(_saved);
        StartCommand = new RelayCommand(Start);
        CheckCommand = _check = new RelayCommand(Check, () => _level is { CanCheck: true, LastCheck: null });
        NextCommand = _next = new RelayCommand(Next, () => CanAdvance);
        SelectFigureCommands = Enumerable.Range(0, 3).Select(index => (ICommand)
            new RelayCommand(() => SelectFigure(index))).ToArray();
        AssignOptionCommands = Enumerable.Range(0, 3).Select(index => (ICommand)
            new RelayCommand(() => AssignOption(index))).ToArray();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? PageChanged;

    public ICommand StartCommand { get; }
    public ICommand CheckCommand { get; }
    public ICommand NextCommand { get; }
    public IReadOnlyList<ICommand> SelectFigureCommands { get; }
    public IReadOnlyList<ICommand> AssignOptionCommands { get; }

    private GameStage? Stage => _level?.Stage;
    private int Completed => _level?.Completed ?? 0;
    public bool IsHome => _level is null;
    public bool IsPlaying => _level is { Finished: false };
    public bool IsFinished => _level is { Finished: true };
    public bool IsResize => Stage is ResizeStage;
    public bool IsMatch => Stage is MatchStage;
    public string ModeName => _mode == TrainerMode.Learning ? "Обучение" : "Проверка знаний";
    public string StageCounter => $"Этап {Completed + 1} из {LevelGenerator.Length}";
    public string StageKind => IsResize ? "Изменение фигуры" : "Сопоставление";
    public string TaskTitle => Stage switch
    {
        ResizeStage goal => $"{(goal.Quantity == TaskKind.Area ? "Площадь" : "Периметр")} — {goal.Target} {Units(goal.Quantity)}",
        MatchStage pairs => pairs.Quantity == TaskKind.Area ? "Найдите три площади" : "Найдите три периметра",
        _ => ""
    };
    public string TaskSubtitle => Stage switch
    {
        ResizeStage { Quantity: TaskKind.Area } => "Измените прямоугольник, чтобы получить заданную площадь.",
        ResizeStage => "Измените прямоугольник, чтобы получить заданный периметр.",
        MatchStage => "Выберите фигуру, затем карточку ответа.",
        _ => ""
    };
    public string ResultText => _level?.Mode == TrainerMode.Learning
        ? $"Пройдено этапов — {Completed} из {LevelGenerator.Length}."
        : $"Верно с первой попытки — {_level?.CorrectFirstTime ?? 0} из {LevelGenerator.Length}.";

    public GridRectangle? Rectangle => _level?.Rectangle;
    public bool ShowCalculations => IsResize && _mode == TrainerMode.Learning;
    public string? CurrentArea => ShowCalculations ? Rectangle?.Size.Formula(TaskKind.Area) : null;
    public string? CurrentPerimeter => ShowCalculations ? Rectangle?.Size.Formula(TaskKind.Perimeter) : null;
    public string? GoalStatus => ShowCalculations && Stage is ResizeStage goal && Rectangle is { } rectangle
        ? (goal.Satisfies(rectangle.Size) ? "Цель достигнута!" : "Цель ещё не достигнута") : null;

    public bool CanCheck => _level?.CanCheck == true;
    public bool CanAdvance => _level?.CanAdvance == true;
    public bool ShowCheck => IsPlaying && !CanAdvance;
    public string NextLabel => Completed + 1 == LevelGenerator.Length ? "Посмотреть итог" : "Следующий этап";
    public bool ShowFeedback => CanAdvance;
    public bool IsCorrect => _level?.LastCheck == true;
    public string? FeedbackText => (_level?.LastCheck, IsResize) switch
    {
        (true, true) => "Верно! Цель достигнута.",
        (true, false) => "Верно! Все три пары собраны.",
        (false, true) => "Пока не совпало. Измените размеры и проверьте ещё раз.",
        (false, false) => "Есть несовпадения. Измените пары и проверьте ещё раз.",
        _ => null
    };
    public bool ShowExplanation => IsPlaying && _level?.ExplanationVisible == true;
    public string ExplanationTitle => IsResize ? "Один из вариантов" : "Правильные пары";
    public string? ExplanationText => ShowExplanation ? Stage switch
    {
        ResizeStage goal => $"Возьмите стороны {goal.Example.A} и {goal.Example.B}. {goal.Example.Formula(goal.Quantity)}",
        MatchStage pairs => string.Join("\n", pairs.Figures.Select((figure, i) =>
            $"Фигура {i + 1}   ·   {figure.Formula(pairs.Quantity)}")),
        _ => null
    } : null;

    public IReadOnlyList<ProgressSegment> Progress { get; private set; } = MakeProgress(0);
    public IReadOnlyList<FigureCard?> Figures { get; private set; } = new FigureCard?[3];
    public IReadOnlyList<AnswerCard?> Answers { get; private set; } = new AnswerCard?[3];

    public string? StorageMessage { get; private set; }
    public bool ShowStorageMessage => StorageMessage != null;
    public MeasurementMode Measurement => _settings.MeasurementMode;

    public int ModeIndex
    {
        get => (int)_mode;
        set
        {
            if (!Enum.IsDefined((TrainerMode)value) || value == ModeIndex) return;
            _mode = (TrainerMode)value;
            if (IsPlaying) Start();
            else Notify(null);
        }
    }

    public int MeasurementIndex
    {
        get => (int)Measurement;
        set
        {
            if (!Enum.IsDefined((MeasurementMode)value) || value == MeasurementIndex) return;
            _saved.MeasurementMode = _settings.MeasurementMode = (MeasurementMode)value;
            Persist();
            Notify(nameof(MeasurementIndex));
            Notify(nameof(Measurement));
        }
    }

    private void Persist()
    {
        try { _store.Save(_saved); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StorageMessage = "Сохранить настройки в файл не удалось. Выбор действует до выхода.";
            Notify(nameof(StorageMessage));
            Notify(nameof(ShowStorageMessage));
        }
    }

    private void Start()
    {
        _level = new LevelSession(_generator.Create(_options.TaskKind), _mode);
        EnterPage();
    }

    private void Next()
    {
        if (_level?.Advance() == true) EnterPage();
    }

    private void EnterPage()
    {
        _selectedFigure = 0;
        Progress = MakeProgress(Completed);
        RefreshCards();
        Notify(null);
        _check.UpdateAvailability();
        _next.UpdateAvailability();
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Move(Handle handle, int x, int y)
    {
        var before = Rectangle;
        _level?.Move(handle, x, y);
        if (Rectangle == before) return;
        RefreshFeedback();
    }

    private void Check()
    {
        if (_level?.Check() is not null) RefreshFeedback();
    }

    private void RefreshFeedback()
    {
        Notify(null);
        _check.UpdateAvailability();
        _next.UpdateAvailability();
    }

    private void SelectFigure(int index)
    {
        if (!IsMatch) return;
        _selectedFigure = index;
        RefreshCards();
    }

    private void AssignOption(int index)
    {
        if (Stage is MatchStage stage) AssignValue(stage.Options[index]);
    }

    private void AssignValue(int value)
    {
        if (_level?.Assign(_selectedFigure, value) != true) return;
        var next = Enumerable.Range(0, 3).FirstOrDefault(i => !_level.Assignments[i].HasValue, _selectedFigure);
        SelectFigure(next);
        RefreshFeedback();
    }

    private void RefreshCards()
    {
        if (Stage is MatchStage stage && _level is { } level)
        {
            var unit = Units(stage.Quantity);
            var columns = stage.Figures.Max(figure => figure.A);
            var rows = stage.Figures.Max(figure => figure.B);
            Figures = stage.Figures.Select((figure, i) => new FigureCard(figure, columns, rows, i + 1,
                i == _selectedFigure, level.Assignments[i] is { } answer ? $"→ {answer} {unit}" : "Без пары")).ToArray();
            Answers = stage.Options.Select(value => new AnswerCard($"{value} {unit}",
                Enumerable.Range(0, 3).FirstOrDefault(i => level.Assignments[i] == value, -1) + 1)).ToArray();
        }
        else
        {
            Figures = new FigureCard?[3];
            Answers = new AnswerCard?[3];
        }
        Notify(nameof(Figures));
        Notify(nameof(Answers));
    }

    private static ProgressSegment[] MakeProgress(int completed) => Enumerable.Range(0, LevelGenerator.Length)
        .Select(index => new ProgressSegment(index <= completed, index == completed)).ToArray();

    private static string Units(TaskKind kind) => kind == TaskKind.Area ? "ед²" : "ед.";
    private void Notify([CallerMemberName] string? property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

public sealed record ProgressSegment(bool IsReached, bool IsCurrent);

public sealed record FigureCard(RectangleTask Figure, int Columns, int Rows, int Number, bool IsSelected, string Assignment)
{
    public string Title => IsSelected ? $"● Фигура {Number}" : $"Фигура {Number}";
    public string Dimensions => $"{Figure.A} × {Figure.B} ед.";
    public string AccessibleName => $"Фигура {Number}, {Dimensions}, {Assignment}" + (IsSelected ? ", выбрана" : "");
}

public sealed record AnswerCard(string Value, int Owner)
{
    public bool IsAssigned => Owner > 0;
    public string Title => IsAssigned ? $"{Value} · №{Owner}" : Value;
    public string AccessibleName => IsAssigned ? $"{Value}, назначено фигуре {Owner}" : Value;
}
