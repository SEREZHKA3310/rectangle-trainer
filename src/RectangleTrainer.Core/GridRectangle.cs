namespace RectangleTrainer.Core;

public enum Handle
{
    TopLeft, TopRight, BottomLeft, BottomRight, Left, Right, Top, Bottom
}

/// <summary>Edges are grid-line indices, so the distance between two lines is a side length.</summary>
public sealed record GridRectangle
{
    public const int Columns = 12;
    public const int Rows = 8;

    public int Left { get; }
    public int Top { get; }
    public int Right { get; }
    public int Bottom { get; }
    public RectangleTask Size => new(Right - Left, Bottom - Top);

    public GridRectangle(int left, int top, int right, int bottom)
    {
        if (left < 0 || left >= right || right > Columns || top < 0 || top >= bottom || bottom > Rows)
            throw new ArgumentOutOfRangeException(nameof(left), "Прямоугольник должен занимать хотя бы одну клетку и помещаться на поле.");
        (Left, Top, Right, Bottom) = (left, top, right, bottom);
    }

    public GridRectangle Drag(Handle handle, int x, int y)
    {
        int left = Left, right = Right, top = Top, bottom = Bottom;
        if (handle is Handle.Left or Handle.TopLeft or Handle.BottomLeft)
            left = Math.Clamp(x, 0, Right - 1);
        if (handle is Handle.Right or Handle.TopRight or Handle.BottomRight)
            right = Math.Clamp(x, Left + 1, Columns);
        if (handle is Handle.Top or Handle.TopLeft or Handle.TopRight)
            top = Math.Clamp(y, 0, Bottom - 1);
        if (handle is Handle.Bottom or Handle.BottomLeft or Handle.BottomRight)
            bottom = Math.Clamp(y, Top + 1, Rows);
        return new(left, top, right, bottom);
    }
}

/// <summary>Maps continuous grid coordinates to a handle destination, relative to the original grab.</summary>
public sealed class GridDrag(GridRectangle start, Handle handle, double grabColumn, double grabRow)
{
    public Handle Handle { get; } = handle;

    public (int X, int Y) TargetAt(double column, double row)
    {
        var x = Handle is Handle.TopLeft or Handle.BottomLeft or Handle.Left ? start.Left : start.Right;
        var y = Handle is Handle.TopLeft or Handle.TopRight or Handle.Top ? start.Top : start.Bottom;
        var dx = Math.Round(column - grabColumn, MidpointRounding.AwayFromZero);
        var dy = Math.Round(row - grabRow, MidpointRounding.AwayFromZero);
        return ((int)Math.Clamp(x + dx, 0, GridRectangle.Columns),
                (int)Math.Clamp(y + dy, 0, GridRectangle.Rows));
    }
}
