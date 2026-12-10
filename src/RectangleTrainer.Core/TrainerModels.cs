namespace RectangleTrainer.Core;

public enum TrainerMode { Quiz, Learning }
public enum TaskKind { Perimeter, Area }
public enum MeasurementMode { GridPoints, SideLengths }

public sealed record RectangleTask
{
    public int A { get; }
    public int B { get; }

    public RectangleTask(int a, int b)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(a);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(b);
        (A, B) = (a, b);
    }

    public int Area => checked(A * B);
    public int Perimeter => checked(2 * (A + B));
    public int Answer(TaskKind kind) => kind == TaskKind.Area ? Area : Perimeter;
    public string Formula(TaskKind kind) => kind == TaskKind.Area
        ? $"S = a × b = {A} × {B} = {Area} ед²"
        : $"P = 2 × (a + b) = 2 × ({A} + {B}) = {Perimeter} ед.";
}

public sealed record AppSettings
{
    public MeasurementMode MeasurementMode { get; set; } = MeasurementMode.GridPoints;
}
