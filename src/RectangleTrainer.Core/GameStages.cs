namespace RectangleTrainer.Core;

public abstract record GameStage(TaskKind Quantity);

public sealed record ResizeStage(TaskKind Quantity, GridRectangle Start, RectangleTask Example) : GameStage(Quantity)
{
    public int Target => Example.Answer(Quantity);
    public bool Satisfies(RectangleTask size) => size.Answer(Quantity) == Target;
}

public sealed record MatchStage(TaskKind Quantity, IReadOnlyList<RectangleTask> Figures, IReadOnlyList<int> Options)
    : GameStage(Quantity)
{
    public bool Satisfies(IReadOnlyList<int?> assignments) =>
        assignments.Count == Figures.Count &&
        Figures.Select((figure, index) => figure.Answer(Quantity) == assignments[index]).All(correct => correct);
}

public sealed class LevelGenerator(Random? random = null)
{
    private readonly Random _random = random ?? Random.Shared;
    private readonly RectangleTaskGenerator _rectangles = new(random);
    public const int Length = 5;

    public IReadOnlyList<GameStage> Create(TaskKind? fixedQuantity = null)
    {
        // Include both mechanics, then shuffle so neither has a fixed position.
        var resize = new bool[Length];
        resize[0] = true;
        for (var i = 2; i < Length; i++)
            resize[i] = _random.Next(2) == 0;
        _random.Shuffle(resize);
        return Array.AsReadOnly(resize.Select(isResize =>
        {
            var quantity = fixedQuantity ?? (_random.Next(2) == 0 ? TaskKind.Area : TaskKind.Perimeter);
            return isResize ? (GameStage)CreateResize(quantity) : CreateMatch(quantity);
        }).ToArray());
    }

    private ResizeStage CreateResize(TaskKind quantity)
    {
        const int left = 1, top = 1;
        var example = _rectangles.Generate(GridRectangle.Columns - left, GridRectangle.Rows - top);
        RectangleTask start;
        do
        {
            start = _rectangles.Generate(7, 5);
        }
        while (start.Answer(quantity) == example.Answer(quantity));

        return new(quantity, new(left, top, left + start.A, top + start.B), example);
    }

    private MatchStage CreateMatch(TaskKind quantity)
    {
        var figures = new List<RectangleTask>(3);
        var values = new HashSet<int>();
        while (figures.Count < 3)
        {
            var rectangle = _rectangles.Generate(9, 7);
            if (values.Add(rectangle.Answer(quantity)))
                figures.Add(rectangle);
        }

        var answers = figures.Select(f => f.Answer(quantity)).ToArray();
        var options = (int[])answers.Clone();
        do { _random.Shuffle(options); } while (options.SequenceEqual(answers));
        return new(quantity, figures.AsReadOnly(), Array.AsReadOnly(options));
    }
}
