// The relief of a sprite, guessed from its picture: which way each pixel of its plating faces, so
// that the battle view lights a hull from a sun that stays put while the hull turns and rolls
// under it (Game/scripts/Render/Plating.cs), and in what order its plating burns. Worked out once
// as the game loads. Not in the web version. Pure code, so that it is tested, though only the view
// uses it.
namespace SandboxShip.Sim;

public static class Relief
{
    /// <summary>
    /// Towards the sun, from the top left of the screen and above it: where ShipForge lights its
    /// sculptures from, and what the ships' shadows fall away from.
    /// </summary>
    public const double SunX = -0.55, SunY = -0.62, SunZ = 0.56;

    /// <summary>How deep from its edge a hull is rounded, at most, in pixels; a small one by a share of its size.</summary>
    const double Round = 9, RoundShare = 0.22;
    /// <summary>How much a pixel's brightness raises it: panel lines sink, ridges stand out.</summary>
    const double Detail = 3.2;

    /// <summary>
    /// Four bytes a pixel for an RGBA8 sprite `w`×`h`. Red and green: the way it faces, across and
    /// down (127.5: not at all). Blue: how much of the sun its picture shows already, when `lit` it
    /// was drawn lit from the sun with its bow up; a hull drawn lit from above shows a flat one's.
    /// Alpha: when it burns, evenly spread from 0 (first) to 254 (last). Where nothing is drawn: flat,
    /// never burnt (Flat).
    /// </summary>
    public static byte[] Build(ReadOnlySpan<byte> rgba, int w, int h, bool lit, int seed)
    {
        var field = DistanceField.Build(rgba, w, h, 16);
        var n = w * h;
        int minX = w, minY = h, maxX = -1, maxY = -1;
        var height = new double[n];
        for (var i = 0; i < n; i++)
        {
            if (rgba[i * 4 + 3] <= 64) continue;
            var (x, y) = (i % w, i / w);
            (minX, maxX, minY, maxY) = (Math.Min(minX, x), Math.Max(maxX, x), Math.Min(minY, y), Math.Max(maxY, y));
        }
        var result = new byte[n * 4];
        for (var i = 0; i < n; i++) Flat.CopyTo(result, i * 4);
        if (maxX < 0) return result;
        var round = Math.Clamp(Math.Min(maxX - minX + 1, maxY - minY + 1) * RoundShare, 2, Round);
        for (var i = 0; i < n; i++)
        {
            if (rgba[i * 4 + 3] <= 64) continue;
            var depth = Math.Clamp(-field.At(i % w + field.Margin, i / w + field.Margin) / round, 0, 1);
            var light = (rgba[i * 4] * 0.3 + rgba[i * 4 + 1] * 0.59 + rgba[i * 4 + 2] * 0.11) / 255;
            height[i] = round * 0.75 * Math.Sqrt(1 - (1 - depth) * (1 - depth)) + Detail * light;
        }
        height = Soften(height, w, h);
        var order = new List<(double Noise, int At)>();
        double H(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : height[y * w + x];
        for (var i = 0; i < n; i++)
        {
            if (rgba[i * 4 + 3] <= 64) continue;
            var (x, y) = (i % w, i / w);
            var (nx, ny) = ((H(x - 1, y) - H(x + 1, y)) / 2, (H(x, y - 1) - H(x, y + 1)) / 2);
            var len = Math.Sqrt(nx * nx + ny * ny + 1);
            (nx, ny) = (nx / len, ny / len);
            var shown = lit ? nx * SunX + ny * SunY + SunZ / len : SunZ / len;
            result[i * 4] = Signed(nx);
            result[i * 4 + 1] = Signed(ny);
            result[i * 4 + 2] = Signed(shown);
            order.Add((Noise.Fbm(x * 0.11, y * 0.11, seed), i));
        }
        // By rank rather than by value: a hull burnt by a third has a third of its pixels burnt.
        order.Sort();
        for (var k = 0; k < order.Count; k++) result[order[k].At * 4 + 3] = (byte)(k * 254L / Math.Max(1, order.Count - 1));
        return result;
    }

    /// <summary>What leaves a picture as it is: flat, lit as a flat plate, never burnt.</summary>
    public static readonly byte[] Flat = [Signed(0), Signed(0), Signed(SunZ), 255];

    /// <summary>A pixel's turn to burn on one ship, 0 first to 1: its byte folded round the ship's `seed`, so that two ships of a class burn elsewhere. The shader does the same.</summary>
    public static double Turn(byte burn, double seed)
    {
        var t = burn / 255.0 + seed;
        return Math.Abs((t - Math.Floor(t)) * 2 - 1);
    }

    static byte Signed(double v) => (byte)Math.Clamp(Math.Round(127.5 + 127.5 * v), 0, 255);

    /// <summary>Each pixel the mean of the nine round it: plates curve rather than break.</summary>
    static double[] Soften(double[] from, int w, int h)
    {
        var to = new double[from.Length];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                double sum = 0;
                for (var v = Math.Max(0, y - 1); v <= Math.Min(h - 1, y + 1); v++)
                    for (var u = Math.Max(0, x - 1); u <= Math.Min(w - 1, x + 1); u++) sum += from[v * w + u];
                to[y * w + x] = sum / 9;
            }
        }
        return to;
    }
}

/// <summary>Smooth noise, the same for the same seed: between 0 and 1, about 0.5.</summary>
public static class Noise
{
    static double Cell(int x, int y, int seed)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / (double)0xffffff;
        }
    }

    public static double At(double x, double y, int seed)
    {
        var (ix, iy) = ((int)Math.Floor(x), (int)Math.Floor(y));
        var (fx, fy) = (x - ix, y - iy);
        (fx, fy) = (fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy));
        var top = Cell(ix, iy, seed) * (1 - fx) + Cell(ix + 1, iy, seed) * fx;
        var bottom = Cell(ix, iy + 1, seed) * (1 - fx) + Cell(ix + 1, iy + 1, seed) * fx;
        return top * (1 - fy) + bottom * fy;
    }

    public struct Walk
    {
        int ix, iy, seed;
        double a, b, c, d;
        bool set;

        public double At(double x, double y, int seed)
        {
            var (nx, ny) = ((int)Math.Floor(x), (int)Math.Floor(y));
            if (!set || nx != ix || ny != iy || seed != this.seed)
            {
                (ix, iy, this.seed, set) = (nx, ny, seed, true);
                (a, b, c, d) = (Cell(ix, iy, seed), Cell(ix + 1, iy, seed), Cell(ix, iy + 1, seed), Cell(ix + 1, iy + 1, seed));
            }
            var (fx, fy) = (x - ix, y - iy);
            (fx, fy) = (fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy));
            var top = a * (1 - fx) + b * fx;
            var bottom = c * (1 - fx) + d * fx;
            return top * (1 - fy) + bottom * fy;
        }
    }

    public static double Fbm(double x, double y, int seed, Walk[] walks)
    {
        double v = 0, a = 0.5;
        for (var i = 0; i < 4; i++)
        {
            v += a * walks[i].At(x, y, seed + i * 101);
            (x, y, a) = (x * 2.03 + 17, y * 2.03 + 17, a * 0.5);
        }
        return v / 0.9375;
    }

    /// <summary>Four octaves of it.</summary>
    public static double Fbm(double x, double y, int seed)
    {
        double v = 0, a = 0.5;
        for (var i = 0; i < 4; i++)
        {
            v += a * At(x, y, seed + i * 101);
            (x, y, a) = (x * 2.03 + 17, y * 2.03 + 17, a * 0.5);
        }
        return v / 0.9375;
    }
}
