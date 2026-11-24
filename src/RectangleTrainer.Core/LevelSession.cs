namespace RectangleTrainer.Core;

/// <summary>One run through five stages, scored on the first accepted check of each stage.</summary>
public sealed class LevelSession
{
    private readonly IReadOnlyList<GameStage> _stages;
    private readonly int?[] _assignments = new int?[3];

    public TrainerMode Mode { get; }
    public int Completed { get; private set; }
    private readonly StatisticsTracker _statistics = new();
    public int CorrectFirstTime => _statistics.Correct;
    public bool Finished => Completed == _stages.Count;
    public GameStage? Stage => Finished ? null : _stages[Completed];
    public GridRectangle? Rectangle { get; private set; }
    public IReadOnlyList<int?> Assignments { get; }
    public bool? FirstCheck { get; private set; }
    public bool? LastCheck { get; private set; }
    public bool Moved { get; private set; }
    public bool ExplanationVisible => Mode == TrainerMode.Learning || FirstCheck.HasValue;
    public bool CanAdvance => LastCheck.HasValue;
    public bool CanCheck => Stage switch
    {
        ResizeStage => Moved,
        MatchStage => _assignments.All(v => v.HasValue),
        _ => false
    };

    public LevelSession(IReadOnlyList<GameStage> stages, TrainerMode mode = TrainerMode.Quiz)
    {
        if (stages.Count != LevelGenerator.Length)
            throw new ArgumentException("В уровне должно быть пять этапов.", nameof(stages));
        Mode = mode;
        _stages = stages;
        Assignments = Array.AsReadOnly(_assignments);
        ResetStage();
    }

    public void Move(Handle handle, int x, int y)
    {
        if (Rectangle is null) return;
        var resized = Rectangle.Drag(handle, x, y);
        if (resized == Rectangle) return;
        Rectangle = resized;
        Moved = true;
        LastCheck = null;
    }

    public bool Assign(int figure, int value)
    {
        if (Stage is not MatchStage match || figure < 0 || figure >= _assignments.Length ||
            !match.Options.Contains(value)) return false;
        if (_assignments[figure] == value) return true;
        var previous = Array.IndexOf(_assignments, (int?)value);
        if (previous >= 0) _assignments[previous] = null;
        _assignments[figure] = value;
        LastCheck = null;
        return true;
    }

    public bool? Check()
    {
        if (!CanCheck) return null;
        LastCheck = Stage switch
        {
            ResizeStage resize => resize.Satisfies(Rectangle!.Size),
            MatchStage match => match.Satisfies(Assignments),
            _ => throw new InvalidOperationException()
        };
        if (!FirstCheck.HasValue)
        {
            FirstCheck = LastCheck;
            _statistics.Record(FirstCheck.Value);
        }
        return LastCheck;
    }

    public bool Advance()
    {
        if (!CanAdvance) return false;
        Completed++;
        ResetStage();
        return true;
    }

    private void ResetStage()
    {
        Array.Clear(_assignments);
        Rectangle = (Stage as ResizeStage)?.Start;
        Moved = false;
        FirstCheck = LastCheck = null;
    }
}
