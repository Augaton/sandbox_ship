// A veteran's rank (Veterans.cs), drawn the same way everywhere: one chevron for rank 1, two for
// rank 2, a star for the elite, in gold on a dark plate edged in gold. The plate keeps it legible
// over any hull and any background, on the field at every zoom as in the panels (selection,
// reserve, campaign fleets).
using Godot;
using SandboxShip.Core;
using Shapes = SandboxShip.Render.Draw;

namespace SandboxShip.Ui;

public static class Insignia
{
    public static readonly Color Gold = Palette.Hex(0xe8c14a);
    static readonly Color Plate = Palette.Hex(0x121620);
    static readonly Color ElitePlate = Palette.Hex(0x2a2210);

    /// <summary>
    /// Rank `rank` (1 to 3; nothing below) on a square plate `size` across, centred on (x, y), in
    /// the units of `g`: world units on the field (a screen size divided by the zoom), pixels in a control.
    /// </summary>
    public static void Draw(CanvasItem g, int rank, double x, double y, double size)
    {
        if (rank <= 0) return;
        var half = size / 2;
        var edge = size / 16;
        Shapes.Rect(g, x - half, y - half, size, size, Gold with { A = 0.9f });
        Shapes.Rect(g, x - half + edge, y - half + edge, size - 2 * edge, size - 2 * edge, rank >= 3 ? ElitePlate : Plate);
        if (rank >= 3) Star(g, x, y + size * 0.03, size * 0.38);
        else if (rank == 2)
        {
            Chevron(g, x, y - size * 0.14, size);
            Chevron(g, x, y + size * 0.16, size);
        }
        else Chevron(g, x, y + size * 0.02, size);
    }

    /// <summary>A filled chevron pointing up, its apex `size` × 0.14 above `y`: a polygon rather than two lines, for a sharp apex.</summary>
    static void Chevron(CanvasItem g, double x, double y, double size)
    {
        var w = size * 0.3;
        var rise = size * 0.14;
        var thick = size * 0.15;
        var outerLeft = new Vector2((float)(x - w), (float)(y + rise));
        var top = new Vector2((float)x, (float)(y - rise));
        var outerRight = new Vector2((float)(x + w), (float)(y + rise));
        var innerRight = outerRight + new Vector2(0, (float)thick);
        var bottom = top + new Vector2(0, (float)thick);
        var innerLeft = outerLeft + new Vector2(0, (float)thick);
        Shapes.Triangle(g, outerLeft, top, bottom, Gold);
        Shapes.Triangle(g, outerLeft, bottom, innerLeft, Gold);
        Shapes.Triangle(g, top, outerRight, innerRight, Gold);
        Shapes.Triangle(g, top, innerRight, bottom, Gold);
    }

    /// <summary>A five-pointed star of outer radius `r`, filled as a fan from its centre.</summary>
    static void Star(CanvasItem g, double x, double y, double r)
    {
        var c = new Vector2((float)x, (float)y);
        Vector2 Point(int i)
        {
            var a = -Math.PI / 2 + i * Math.PI / 5;
            var d = i % 2 == 0 ? r : r * 0.45;
            return new Vector2((float)(x + Math.Cos(a) * d), (float)(y + Math.Sin(a) * d));
        }
        for (var i = 0; i < 10; i++) Shapes.Triangle(g, c, Point(i), Point(i + 1), Gold);
    }
}

/// <summary>The insignia as a control, for panels and cards; draws nothing below rank 1.</summary>
public partial class InsigniaIcon : Control
{
    int rank;

    public InsigniaIcon(int rank, float size = 16)
    {
        this.rank = rank;
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public int Rank
    {
        get => rank;
        set
        {
            if (value == rank) return;
            rank = value;
            QueueRedraw();
        }
    }

    public override void _Draw() => Insignia.Draw(this, rank, Size.X / 2, Size.Y / 2, Math.Min(Size.X, Size.Y));
}
