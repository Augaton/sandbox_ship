// The battle's fire and smoke, drawn by code as strips of small pictures on one sheet: billows
// that churn, thin out and tear apart, in a few flat tones like the packs' sprites rather than
// soft gradients. Made once as the game loads (Game/scripts/Render/Fumes.cs shows them). Not in
// the web version. Pure code, so that it is tested, though only the view uses it.
namespace SandboxShip.Sim;

public static class FxFrames
{
    /// <summary>A picture's side in pixels, the pictures of a strip, the different billows of each kind.</summary>
    public const int Cell = 32, Frames = 12, Variants = 4;
    /// <summary>The sheet's rows: smoke, fireballs, flames (two variants), shards of plating, the streaks of a wake.</summary>
    public const int SmokeRow = 0, FireRow = Variants, FlameRow = 2 * Variants, FlameVariants = 2, ShardRow = FlameRow + FlameVariants, WakeRow = ShardRow + 1, Rows = WakeRow + 1;
    /// <summary>Two rows of plain white end the sheet, for what is drawn without a picture.</summary>
    public const int Width = Cell * Frames, White = Cell * Rows, Height = White + 2;

    /// <summary>Heat's tones, coldest first: soot, dark red, orange, amber, near white.</summary>
    static readonly (double Above, int R, int G, int B, int A)[] Heat =
    [
        (0.02, 46, 40, 42, 150), (0.14, 122, 34, 20, 225), (0.3, 214, 78, 24, 240), (0.48, 250, 146, 44, 255), (0.68, 255, 214, 110, 255), (0.9, 255, 248, 222, 255),
    ];

    /// <summary>The whole sheet, RGBA8 row by row.</summary>
    public static byte[] Sheet()
    {
        var sheet = new byte[Width * Height * 4];
        sheet.AsSpan(White * Width * 4).Fill(255);
        for (var f = 0; f < Frames; f++)
        {
            var k = f / (double)(Frames - 1);
            for (var v = 0; v < Variants; v++)
            {
                Paint(sheet, f, SmokeRow + v, (x, y) => Smoke(x, y, k, v));
                Paint(sheet, f, FireRow + v, (x, y) => Fire(x, y, k, v));
            }
            for (var v = 0; v < FlameVariants; v++) Paint(sheet, f, FlameRow + v, (x, y) => Flame(x, y, f, v));
            Paint(sheet, f, ShardRow, (x, y) => Shard(x, y, f));
            Paint(sheet, f, WakeRow, (x, y) => Wake((x + 1) / 2 + f, y));
        }
        return sheet;
    }

    /// <summary>Fills a picture from its pixels' middles, -1 to 1 each way.</summary>
    static void Paint(byte[] sheet, int column, int row, Func<double, double, (int R, int G, int B, int A)> tone)
    {
        for (var y = 0; y < Cell; y++)
        {
            for (var x = 0; x < Cell; x++)
            {
                var (r, g, b, a) = tone((x + 0.5) / Cell * 2 - 1, (y + 0.5) / Cell * 2 - 1);
                var i = ((row * Cell + y) * Width + column * Cell + x) * 4;
                (sheet[i], sheet[i + 1], sheet[i + 2], sheet[i + 3]) = ((byte)r, (byte)g, (byte)b, (byte)a);
            }
        }
    }

    /// <summary>How thick a billow is at a point: round, its edge and its inside churned by noise, never past its picture.</summary>
    static double Billow(double x, double y, double size, double k, int seed)
    {
        var (wx, wy) = (Noise.Fbm(x * 1.6 + 5, y * 1.6 + k, seed + 31) - 0.5, Noise.Fbm(x * 1.6 + k, y * 1.6 + 9, seed + 57) - 0.5);
        var n = Noise.Fbm(x * 2.3 + wx * 1.8 + 20, y * 2.3 + wy * 1.8 + 20 - k * 0.7, seed) - 0.5;
        var r = Math.Sqrt(x * x + y * y);
        return Math.Min(1 - r / size + n * 1.7, (0.95 - r) * 6);
    }

    /// <summary>A puff: it swells, then holes open in it. Lit from the sun; grey, to be tinted.</summary>
    static (int, int, int, int) Smoke(double x, double y, double k, int v)
    {
        var seed = 700 + v * 13;
        var size = 0.42 + 0.42 * Math.Sqrt(k);
        double At(double u, double w) => Billow(u, w, size, k, seed);
        var d = At(x, y) - 0.95 * k * k;
        if (d <= 0) return default;
        const double e = 0.09;
        var facing = (At(x + e, y) - At(x - e, y)) * -Relief.SunX + (At(x, y + e) - At(x, y - e)) * -Relief.SunY;
        // Facing the sun, thickness falls towards it.
        var tone = 0.66 - Math.Clamp(-facing * 0.75, -0.34, 0.34);
        tone = Math.Round(tone * 6) / 6;
        var grey = (int)Math.Clamp(tone * 255, 0, 255);
        var a = d > 0.34 ? 225 : d > 0.14 ? 165 : 88;
        return (grey, grey, grey, a);
    }

    /// <summary>A fireball: white at its heart, bursting out, cooling from its rim into soot, torn apart.</summary>
    static (int, int, int, int) Fire(double x, double y, double k, int v)
    {
        var d = Billow(x, y, 0.36 + 0.56 * Math.Pow(k, 0.45), k * 1.4, 900 + v * 17);
        return Hot(d * 1.15 + 0.5 - 1.25 * k);
    }

    /// <summary>A flame licking up from the bottom of its picture, in a loop.</summary>
    static (int, int, int, int) Flame(double x, double y, int f, int v)
    {
        var up = (1 - y) / 2;
        // Two passes of the noise crossed over, so that the last picture leads to the first.
        var k = f / (double)Frames;
        double Pass(double t) => Noise.Fbm(x * 2.2 + 40, up * -2.4 + t * 2.4 + 40, 1100 + v * 23) - 0.5;
        var n = Pass(k + 1) * (1 - k) + Pass(k) * k;
        var width = 0.5 * Math.Sqrt(Math.Max(0, 1 - up)) * Math.Min(1, 0.55 + up * 3);
        var d = 1 - Math.Abs(x + n * 0.9 * up) / Math.Max(0.05, width) - up * 0.55 + n * 1.3;
        return d <= 0 ? default : Hot(Math.Min(d * 0.95, (0.97 - Math.Max(Math.Abs(x), Math.Abs(y))) * 8));
    }

    static (int, int, int, int) Hot(double h)
    {
        for (var i = Heat.Length - 1; i >= 0; i--)
        {
            var (above, r, g, b, a) = Heat[i];
            if (h > above) return (r, g, b, a);
        }
        return default;
    }

    /// <summary>A torn piece of plating: a jagged outline, three tones of steel, an edge still hot. Another at each frame.</summary>
    static (int, int, int, int) Shard(double x, double y, int f)
    {
        var a = Math.Atan2(y, x);
        var stretch = 1 + 0.9 * Noise.At(f * 3.7, 1.5, 1300);
        var r = Math.Sqrt(x * x * stretch * stretch + y * y);
        var rim = 0.18 + 0.4 * Noise.At(a * 1.1 + 10, f * 5.3, 1301);
        // Where the angle wraps round, a straight tear.
        if (r > rim) return default;
        if (r > rim - 0.09 && x > 0.05) return (232, 106, 34, 255);
        var tone = x * Relief.SunX + y * Relief.SunY;
        return tone > 0.06 ? (164, 162, 166, 255) : tone > -0.08 ? (104, 102, 110, 255) : (58, 56, 66, 255);
    }

    /// <summary>An engine's wake: streaks along `u` (in pictures, the strip joining its end to its start), thinner at its edges. White, to be tinted.</summary>
    static (int, int, int, int) Wake(double u, double y)
    {
        var k = u / Frames;
        double Pass(double t) => Noise.Fbm(t * 1.5, y * 4 + 30, 1500);
        var n = Pass(u + Frames) * (1 - k) + Pass(u) * k;
        var d = (1 - Math.Abs(y)) * 1.25 + (n - 0.5) * 1.5;
        return d < 0.18 ? default : (255, 255, 255, d > 0.85 ? 235 : d > 0.5 ? 150 : 70);
    }
}
