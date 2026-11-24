using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

/// <summary>A schematic of the same kind of rectangle the player will manipulate.</summary>
public sealed class GeometryPreview : Control
{
    public RectangleTask? Figure { get; set; }
    public Color Tint { get; set; } = Color.Parse("#57DED3");
    public int Columns { get; set; } = 9;
    public int Rows { get; set; } = 7;
    public bool Cover { get; set; }
    public bool Dark { get; set; }

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        if (Cover)
        {
            DrawCover(ctx, w, h);
            return;
        }
        if (Figure is null) return;
        var cell = Math.Min((w - 14) / Columns, (h - 10) / Rows);
        if (cell <= 0) return;
        var size = new Size(cell * Figure.A, cell * Figure.B);
        var area = new Rect((w - size.Width) / 2, (h - size.Height) / 2, size.Width, size.Height);
        DrawCells(ctx, area, cell, Tint, Dark);
    }

    private static void DrawCover(DrawingContext ctx, double w, double h)
    {
        var u = Math.Min((w - 28) / 12, (h - 24) / 8);
        if (u <= 0) return;
        double x = (w - 12 * u) / 2, y = (h - 8 * u) / 2;
        var grid = new Pen(new SolidColorBrush(Color.Parse("#35536B")), 1);
        for (var i = 0; i <= 12; i++)
            ctx.DrawLine(grid, new Point(x + i * u, y), new Point(x + i * u, y + 8 * u));
        for (var i = 0; i <= 8; i++)
            ctx.DrawLine(grid, new Point(x, y + i * u), new Point(x + 12 * u, y + i * u));

        var back = new Rect(x + 5 * u, y + u, 6 * u, 4 * u);
        DrawCells(ctx, back, u, Color.Parse("#FFC65C"), true);
        var front = new Rect(x + u, y + 3 * u, 7 * u, 4 * u);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#184658")), front);
        DrawCells(ctx, front, u, Color.Parse("#63E9D6"), true);
        var dots = new Pen(new SolidColorBrush(Color.Parse("#19354A")), 2);
        foreach (var corner in new[] { front.TopLeft, front.TopRight, front.BottomLeft, front.BottomRight })
            ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#D1FFF4")), dots, corner, 5, 5);
    }

    private static void DrawCells(DrawingContext ctx, Rect area, double cell, Color tint, bool dark)
    {
        var stroke = new SolidColorBrush(tint);
        var grid = new Pen(new SolidColorBrush(Color.FromArgb(dark ? (byte)96 : (byte)110, tint.R, tint.G, tint.B)), 1);
        ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(56, tint.R, tint.G, tint.B)), area);
        for (var x = area.Left + cell; x < area.Right - .2; x += cell)
            ctx.DrawLine(grid, new Point(x, area.Top), new Point(x, area.Bottom));
        for (var y = area.Top + cell; y < area.Bottom - .2; y += cell)
            ctx.DrawLine(grid, new Point(area.Left, y), new Point(area.Right, y));
        ctx.DrawRectangle(new Pen(stroke, 2), area);
    }
}
