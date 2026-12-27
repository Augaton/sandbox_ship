// Everything that burns, smokes or flies off in a battle: billows, fireballs, flames, sparks and
// shards of plating, shown from the sheet Sim/FxFrames.cs draws, all in one batch. They keep the
// speed of what threw them, slow down, and stop with the battle when it is paused.
using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public enum FumeKind : byte { Smoke, Fire, Flame, Spark, Shard }

/// <summary>One of them. A struct, kept by value: a battle holds more than a thousand.</summary>
public struct Fume
{
    public Fume() { }
    public FumeKind Kind;
    /// <summary>Its age starts below zero when it is to wait first.</summary>
    public float X, Y, Vx, Vy, Age, Life = 1;
    /// <summary>The share of its speed it loses in a second (over 1: sooner).</summary>
    public float Drag;
    public float Turn, Spin;
    /// <summary>World units a pixel of its picture spans, at first and at last; a spark's length in seconds of its flight.</summary>
    public float From = 1, To = 1;
    public Color Color = Colors.White;
    /// <summary>Seconds between the puffs it leaves behind; none at 0.</summary>
    public float Trail, Owed;
    public byte Variant;
}

public partial class Fumes : Node2D
{
    /// <summary>What the player's setting allows (Settings.Effects), against the usual: how much at once, and how long smoke stays.</summary>
    static (double Much, float Long) Allowed => Core.Settings.Current.Effects switch
    {
        Core.EffectsAmount.Light => (0.3, 0.65f),
        Core.EffectsAmount.Rich => (2.5, 1.5f),
        _ => (1, 1f),
    };
    /// <summary>At most; beyond, the oldest go.</summary>
    static int Max => (int)(2400 * Allowed.Much);
    /// <summary>Past this many, what is not essential (a trail, a jet) is left out.</summary>
    static int Busy => (int)(1500 * Allowed.Much);

    readonly List<Fume> fumes = [];
    readonly List<Fume> born = [];
    readonly SpriteBatch batch = new();
    readonly Random random = new();
    /// <summary>The part of the world on screen: what is out of it is not drawn.</summary>
    public Rect2 View;

    public bool Crowded => fumes.Count > Busy;
    /// <summary>How full the air is, 0 to 1 and over once Crowded.</summary>
    public double Load => fumes.Count / (double)Busy;
    public float Between(double a, double b) => (float)(a + random.NextDouble() * (b - a));

    public void Add(in Fume f)
    {
        if (fumes.Count >= Max) fumes.RemoveRange(0, Max / 12);
        var one = f;
        one.Variant = (byte)random.Next(FxFrames.Frames * FxFrames.Variants);
        fumes.Add(one);
    }

    /// <summary>A puff of smoke: `size` world units across once grown.</summary>
    public void Puff(double x, double y, double vx, double vy, double size, double life, Color color, double wait = 0)
    {
        var s = (float)size / FxFrames.Cell;
        Add(new Fume
        {
            Kind = FumeKind.Smoke, X = (float)x, Y = (float)y, Vx = (float)vx, Vy = (float)vy, Life = (float)life * Allowed.Long, Age = (float)-wait, Drag = 0.9f,
            From = s * 0.62f, To = s * 1.15f, Color = color, Turn = Between(-0.35, 0.35), Spin = Between(-0.25, 0.25),
        });
    }

    /// <summary>A fireball: `size` world units across once grown.</summary>
    public void Fire(double x, double y, double vx, double vy, double size, double life, double wait = 0)
    {
        var s = (float)size / FxFrames.Cell;
        Add(new Fume
        {
            Kind = FumeKind.Fire, X = (float)x, Y = (float)y, Vx = (float)vx, Vy = (float)vy, Life = (float)life, Age = (float)-wait, Drag = 1.8f,
            From = s * 0.75f, To = s * 1.1f, Turn = Between(0, Math.Tau), Spin = Between(-0.5, 0.5),
        });
    }

    /// <summary>`count` sparks thrown around `angle`, within `spread` radians either side of it.</summary>
    public void Sparks(double x, double y, double angle, double spread, int count, double speed, double life, Color color, double vx = 0, double vy = 0, double wait = 0)
    {
        for (var i = 0; i < count; i++)
        {
            var a = angle + Between(-spread, spread);
            var v = speed * Between(0.35, 1);
            Add(new Fume
            {
                Kind = FumeKind.Spark, X = (float)x, Y = (float)y, Vx = (float)(vx + Math.Cos(a) * v), Vy = (float)(vy + Math.Sin(a) * v), Life = (float)life * Between(0.5, 1),
                Age = (float)-wait, Drag = 2.2f, From = 0.07f, To = 0.03f, Color = color,
            });
        }
    }

    /// <summary>What is up in the air, `dt` seconds on: 0 while the battle is paused.</summary>
    public void Step(double dt)
    {
        QueueRedraw();
        if (dt <= 0) return;
        var d = (float)dt;
        var kept = 0;
        for (var i = 0; i < fumes.Count; i++)
        {
            var f = fumes[i];
            f.Age += d;
            if (f.Age >= f.Life) continue;
            if (f.Age > 0)
            {
                f.X += f.Vx * d;
                f.Y += f.Vy * d;
                var slow = MathF.Exp(-f.Drag * d);
                f.Vx *= slow;
                f.Vy *= slow;
                f.Turn += f.Spin * d;
                if (f.Trail > 0 && f.Age < f.Life * 0.6f && (f.Owed += d) >= f.Trail)
                {
                    f.Owed = 0;
                    born.Add(f);
                }
            }
            fumes[kept++] = f;
        }
        fumes.RemoveRange(kept, fumes.Count - kept);
        foreach (var f in born) Puff(f.X, f.Y, f.Vx * 0.25, f.Vy * 0.25, 13, 0.9, new Color(0.62f, 0.56f, 0.54f, 0.8f));
        born.Clear();
    }

    public void Clear() => fumes.Clear();

    public void Lights(GlowBatch halos, Color tint)
    {
        var view = View.Grow(60);
        foreach (ref readonly var f in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(fumes))
        {
            if (f.Kind is not (FumeKind.Fire or FumeKind.Flame) || f.Age < 0 || !view.HasPoint(new Vector2(f.X, f.Y))) continue;
            var k = f.Age / f.Life;
            var size = (f.From + (f.To - f.From) * MathF.Sqrt(k)) * FxFrames.Cell;
            halos.Spot(new Vector2(f.X, f.Y), size * 1.25f, tint with { A = (f.Kind == FumeKind.Fire ? 0.34f : 0.16f) * (1 - k) });
        }
    }

    public override void _Draw()
    {
        var t = Battle.StressProbe.Start();
        var view = View.Grow(60);
        // Smoke under the fire, and what flies over both.
        for (var pass = 0; pass < 3; pass++)
        {
            foreach (ref readonly var f in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(fumes))
            {
                if (f.Age < 0 || !view.HasPoint(new Vector2(f.X, f.Y)) || (f.Kind switch { FumeKind.Smoke => 0, FumeKind.Fire or FumeKind.Flame => 1, _ => 2 }) != pass) continue;
                var k = f.Age / f.Life;
                var frame = Math.Min(FxFrames.Frames - 1, (int)(k * FxFrames.Frames));
                var size = (f.From + (f.To - f.From) * MathF.Sqrt(k)) * FxFrames.Cell;
                switch (f.Kind)
                {
                    case FumeKind.Smoke:
                        // Born glowing in the fire it comes from, it greys within its first fifth.
                        batch.Sprite(frame, FxFrames.SmokeRow + f.Variant % FxFrames.Variants, f.X, f.Y, size, f.Turn, f.Color with { A = f.Color.A * (1 - k * 0.45f) });
                        break;
                    case FumeKind.Fire:
                        batch.Sprite(frame, FxFrames.FireRow + f.Variant % FxFrames.Variants, f.X, f.Y, size, f.Turn, f.Color);
                        break;
                    case FumeKind.Flame:
                        batch.Sprite((frame + f.Variant) % FxFrames.Frames, FxFrames.FlameRow + f.Variant % FxFrames.FlameVariants, f.X, f.Y, size, f.Turn, f.Color with { A = f.Color.A * (1 - k * k) });
                        break;
                    case FumeKind.Shard:
                        batch.Sprite(f.Variant % FxFrames.Frames, FxFrames.ShardRow, f.X, f.Y, size, f.Turn, f.Color with { A = f.Color.A * Math.Min(1, (1 - k) * 3) });
                        break;
                    case FumeKind.Spark:
                        var tail = f.From + (f.To - f.From) * k;
                        batch.Stroke(new Vector2(f.X, f.Y), new Vector2(f.X - f.Vx * tail, f.Y - f.Vy * tail), 1.5f * (1 - k * 0.5f), f.Color with { A = f.Color.A * (1 - k * k) });
                        break;
                }
            }
        }
        batch.Flush(this);
        Battle.StressProbe.Stop("fumes", t);
    }
}

/// <summary>Pictures of the fire and smoke sheet, or of another page (Take), gathered into one list of triangles, sent with a single call (see ShapeBatch).</summary>
public sealed class SpriteBatch
{
    static ImageTexture? sheet;
    /// <summary>How the sheet is read: between its pixels when it is drawn soft.</summary>
    public static CanvasItem.TextureFilterEnum Filter { get; private set; } = CanvasItem.TextureFilterEnum.Nearest;
    Vector2[] points = new Vector2[4096], uvs = new Vector2[4096];
    Color[] colors = new Color[4096];
    int[] indices = new int[6144];
    int count;
    /// <summary>The page the pictures are cut from when it is not the sheet, and the size of either.</summary>
    Texture2D? page;
    Vector2 extent = new(FxFrames.Width, FxFrames.Height);

    /// <summary>From now on the pictures are cut from `from`: those already gathered from another page are sent first.</summary>
    public void Take(CanvasItem g, Texture2D from)
    {
        if (ReferenceEquals(from, page)) return;
        Flush(g);
        (page, extent) = (from, from.GetSize());
    }

    /// <summary>The sheet's bytes made into a texture, on the main thread (Assets.Load).</summary>
    public static void Load(byte[] rgba)
    {
        // Drawn soft or in pixels as the game starts (Assets.Smooth): its size says which.
        var fine = rgba.Length == FxFrames.Width * FxFrames.Height * 4 ? 1 : FxFrames.Fineness;
        using var img = Image.CreateFromData(FxFrames.Width * fine, FxFrames.Height * fine, false, Image.Format.Rgba8, rgba);
        if (fine > 1)
        {
            Filter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            img.GenerateMipmaps();
        }
        sheet = ImageTexture.CreateFromImage(img);
        if (Core.Dev.Dump is string into) img.SavePng($"{into}/fx-sheet.png");
    }

    /// <summary>Four corners in turn over a part of the sheet, `start` the color of the first and the last, `end` that of the two others.</summary>
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect2 from, Color start, Color end) => Quad(a, b, c, d, from, start, end, end, start);

    /// <summary>Four corners in turn, each with its place on the page (in its pixels) and its color.</summary>
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect2 from, Color ca, Color cb, Color cc, Color cd)
    {
        if (count + 4 > points.Length)
        {
            Array.Resize(ref points, points.Length * 2);
            Array.Resize(ref uvs, points.Length);
            Array.Resize(ref colors, points.Length);
            Array.Resize(ref indices, points.Length / 4 * 6);
        }
        var i = count / 4 * 6;
        (indices[i], indices[i + 1], indices[i + 2], indices[i + 3], indices[i + 4], indices[i + 5]) = (count, count + 1, count + 2, count, count + 2, count + 3);
        var (u0, v0, u1, v1) = (from.Position.X / extent.X, from.Position.Y / extent.Y, from.End.X / extent.X, from.End.Y / extent.Y);
        (points[count], uvs[count], colors[count++]) = (a, new Vector2(u0, v0), ca);
        (points[count], uvs[count], colors[count++]) = (b, new Vector2(u1, v0), cb);
        (points[count], uvs[count], colors[count++]) = (c, new Vector2(u1, v1), cc);
        (points[count], uvs[count], colors[count++]) = (d, new Vector2(u0, v1), cd);
    }

    public void Sprite(int column, int row, float x, float y, float size, float turn, Color color)
    {
        var (c, s) = (MathF.Cos(turn) * size / 2, MathF.Sin(turn) * size / 2);
        Quad(new Vector2(x - c + s, y - s - c), new Vector2(x + c + s, y + s - c), new Vector2(x + c - s, y + s + c), new Vector2(x - c - s, y - s + c),
            new Rect2(column * FxFrames.Cell, row * FxFrames.Cell, FxFrames.Cell, FxFrames.Cell), color, color);
    }

    /// <summary>A stroke fading to its end, and to its sides in the smooth drawing.</summary>
    public void Stroke(Vector2 from, Vector2 to, float width, Color color)
    {
        var side = (to - from).Orthogonal().Normalized() * width;
        var (white, none) = (new Rect2(Solid, Vector2.Zero), color with { A = 0 });
        if (Filter == CanvasItem.TextureFilterEnum.Nearest)
        {
            Quad(from + side / 2, to + side / 2, to - side / 2, from - side / 2, white, color, none);
            return;
        }
        Quad(from + side, to + side, to, from, white, none, none, none, color);
        Quad(from, to, to - side, from - side, white, color, none, none, none);
    }

    /// <summary>A spot of the sheet that is plain white.</summary>
    static readonly Vector2 Solid = new(FxFrames.Width / 2f, FxFrames.White + 1);

    public void Flush(CanvasItem g)
    {
        if (count == 0 || (page ?? sheet) is not { } from) return;
        RenderingServer.CanvasItemAddTriangleArray(g.GetCanvasItem(), new ReadOnlySpan<int>(indices, 0, count / 4 * 6),
            new ReadOnlySpan<Vector2>(points, 0, count), new ReadOnlySpan<Color>(colors, 0, count), new ReadOnlySpan<Vector2>(uvs, 0, count),
            ReadOnlySpan<int>.Empty, ReadOnlySpan<float>.Empty, from.GetRid(), -1);
        count = 0;
    }
}
