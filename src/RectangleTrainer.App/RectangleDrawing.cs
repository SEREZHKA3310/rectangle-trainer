using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public sealed class RectangleDrawing : Control
{
    private IPointer? _pointer;
    private GridDrag? _drag;
    public event Action<Handle, int, int>? Dragged;

    public static readonly StyledProperty<GridRectangle?> FigureProperty =
        AvaloniaProperty.Register<RectangleDrawing, GridRectangle?>(nameof(Figure));
    public static readonly StyledProperty<bool> DarkProperty =
        AvaloniaProperty.Register<RectangleDrawing, bool>(nameof(Dark));
    public static readonly StyledProperty<string> AccentColorProperty =
        AvaloniaProperty.Register<RectangleDrawing, string>(nameof(AccentColor), "#1599D6");
    public static readonly StyledProperty<MeasurementMode> MeasurementProperty =
        AvaloniaProperty.Register<RectangleDrawing, MeasurementMode>(nameof(Measurement));

    static RectangleDrawing() =>
        AffectsRender<RectangleDrawing>(FigureProperty, DarkProperty, AccentColorProperty, MeasurementProperty);

    public GridRectangle? Figure { get => GetValue(FigureProperty); set => SetValue(FigureProperty, value); }
    public bool Dark { get => GetValue(DarkProperty); set => SetValue(DarkProperty, value); }
    public string AccentColor { get => GetValue(AccentColorProperty); set => SetValue(AccentColorProperty, value); }
    public MeasurementMode Measurement { get => GetValue(MeasurementProperty); set => SetValue(MeasurementProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MeasurementProperty) CancelDrag();
    }

    // The same square-cell transform is used for drawing, hit-testing and snapping.
    private double Cell => Math.Max(0, Math.Min((Bounds.Width - 76) / GridRectangle.Columns,
                                              (Bounds.Height - 58) / GridRectangle.Rows));
    private Point Origin => new((Bounds.Width - Cell * GridRectangle.Columns) / 2,
                                (Bounds.Height - Cell * GridRectangle.Rows) / 2);
    private Point At(double x, double y) => new(Origin.X + Cell * x, Origin.Y + Cell * y);

    private Point ToGrid(Point p) => new((p.X - Origin.X) / Cell, (p.Y - Origin.Y) / Cell);

    public override void Render(DrawingContext ctx)
    {
        if (Figure is not { } box || Cell <= 0) return;
        var paper = Paint(Dark ? "#17273A" : "#F0F6F9");
        var grid = new Pen(Paint(Dark ? "#35475A" : "#D2E0E7"), 1);
        var ink = Paint(Dark ? "#F1F7FA" : "#203547");
        ctx.FillRectangle(paper, new Rect(Bounds.Size));
        for (var x = 0; x <= GridRectangle.Columns; x++)
            ctx.DrawLine(grid, At(x, 0), At(x, GridRectangle.Rows));
        for (var y = 0; y <= GridRectangle.Rows; y++)
            ctx.DrawLine(grid, At(0, y), At(GridRectangle.Columns, y));

        var accent = Color.Parse(AccentColor);
        var line = new SolidColorBrush(accent);
        var fill = new SolidColorBrush(Color.FromArgb(57, accent.R, accent.G, accent.B));
        var bounds = new Rect(At(box.Left, box.Top), At(box.Right, box.Bottom));
        ctx.DrawRectangle(fill, new Pen(line, 2.5), bounds);
        var corners = Measurement == MeasurementMode.GridPoints;
        foreach (var (_, p) in Points(box))
            ctx.DrawEllipse(corners ? line : paper, new Pen(corners ? ink : line, 1.5), p, corners ? 5.5 : 3, corners ? 5.5 : 3);
        if (!corners)
        {
            foreach (var (handle, a, b) in Edges(box))
            {
                var center = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                var horizontal = handle is Handle.Top or Handle.Bottom;
                var dx = horizontal ? 6 : 2.5;
                var dy = horizontal ? 2.5 : 6;
                ctx.DrawRectangle(line, new Pen(ink, 1), new Rect(center.X - dx, center.Y - dy, 2 * dx, 2 * dy), 2, 2);
            }
        }
        Label(ctx, box.Size.A.ToString(), bounds.Center.X, bounds.Top - 15, ink);
        Label(ctx, box.Size.B.ToString(), bounds.Left - 19, bounds.Center.Y, ink);
    }

    private static SolidColorBrush Paint(string hex) => new(Color.Parse(hex));

    private static void Label(DrawingContext ctx, string value, double x, double y, IBrush brush)
    {
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), 13, brush);
        ctx.DrawText(text, new Point(x - text.Width / 2, y - text.Height / 2));
    }

    private (Handle, Point)[] Points(GridRectangle b) =>
    [
        (Handle.TopLeft, At(b.Left, b.Top)), (Handle.TopRight, At(b.Right, b.Top)),
        (Handle.BottomLeft, At(b.Left, b.Bottom)), (Handle.BottomRight, At(b.Right, b.Bottom))
    ];

    private (Handle, Point, Point)[] Edges(GridRectangle b) =>
    [
        (Handle.Left, At(b.Left, b.Top), At(b.Left, b.Bottom)),
        (Handle.Right, At(b.Right, b.Top), At(b.Right, b.Bottom)),
        (Handle.Top, At(b.Left, b.Top), At(b.Right, b.Top)),
        (Handle.Bottom, At(b.Left, b.Bottom), At(b.Right, b.Bottom))
    ];

    private Handle? Hit(Point p)
    {
        if (Figure is not { } box || Cell <= 0) return null;
        var candidates = Measurement == MeasurementMode.GridPoints
            ? Points(box).Select(item => (item.Item1, Distance(p, item.Item2)))
            : Edges(box).Select(item => (item.Item1, Distance(p, new Point(
                Math.Clamp(p.X, item.Item2.X, item.Item3.X), Math.Clamp(p.Y, item.Item2.Y, item.Item3.Y)))));
        var (handle, distance) = candidates.MinBy(candidate => candidate.Item2);
        return distance <= 12 ? handle : null;
    }

    private static double Distance(Point p, Point q) => Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2));

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var position = e.GetPosition(this);
        if (_pointer != null || Figure is not { } start || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
            Hit(position) is not { } handle) return;
        var grab = ToGrid(position);
        Focus();
        _drag = new GridDrag(start, handle, grab.X, grab.Y);
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer == e.Pointer) DragTo(e.GetPosition(this));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointer != e.Pointer) return;
        DragTo(e.GetPosition(this));
        CancelDrag();
        e.Handled = true;
    }

    private void DragTo(Point p)
    {
        if (_drag is not { } drag || Cell <= 0) return;
        var position = ToGrid(p);
        var (x, y) = drag.TargetAt(position.X, position.Y);
        Dragged?.Invoke(drag.Handle, x, y);
    }

    public void CancelDrag()
    {
        var previous = _pointer;
        _drag = null;
        _pointer = null;
        if (previous?.Captured == this) previous.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer != _pointer) return;
        _drag = null;
        _pointer = null;
    }
}
