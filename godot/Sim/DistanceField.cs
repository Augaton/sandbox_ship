// A sprite's signed distance field: how far each pixel lies from the edge of what is drawn,
// negative inside. The battle view draws a shield along a hull's outline, a few units out from
// its plates (Game/scripts/Battle/BattleScreen.Shields.cs): each hull's field is built once as
// the game loads, packed one byte a pixel for a texture, and read back here to find where on
// that outline a shot struck. Not in the web version. Pure code, so that it is tested, though
// only the view uses it.
namespace SandboxShip.Sim;

/// <summary>
/// A field of `Width`×`Height` pixels: the sprite with `Margin` pixels all round it. Each byte is
/// 127.5 + 127.5 × distance / Margin, so distances past ±Margin pixels are held there.
/// </summary>
public sealed class DistanceField
{
    public int Width { get; }
    public int Height { get; }
    public int Margin { get; }
    public byte[] Bytes { get; }

    DistanceField(int width, int height, int margin, byte[] bytes) => (Width, Height, Margin, Bytes) = (width, height, margin, bytes);

    const double Far = 1e20;

    /// <summary>The field of an RGBA8 sprite `w`×`h`, row by row: a pixel more opaque than `inside` is in it.</summary>
    public static DistanceField Build(ReadOnlySpan<byte> rgba, int w, int h, int margin, byte inside = 64)
    {
        if (w <= 0 || h <= 0 || margin <= 0 || rgba.Length < w * h * 4) throw new ArgumentException("Sprite illisible");
        var (fw, fh) = (w + 2 * margin, h + 2 * margin);
        var n = fw * fh;
        // Squared distances to the nearest pixel in (for those out), and to the nearest out (for those in).
        var toIn = new double[n];
        var toOut = new double[n];
        for (var y = 0; y < fh; y++)
        {
            for (var x = 0; x < fw; x++)
            {
                var (sx, sy) = (x - margin, y - margin);
                var opaque = sx >= 0 && sy >= 0 && sx < w && sy < h && rgba[(sy * w + sx) * 4 + 3] > inside;
                toIn[y * fw + x] = opaque ? 0 : Far;
                toOut[y * fw + x] = opaque ? Far : 0;
            }
        }
        Squared(toIn, fw, fh);
        Squared(toOut, fw, fh);
        var bytes = new byte[n];
        for (var i = 0; i < n; i++)
        {
            // Half a pixel either side of the edge: it runs between the pixels, not through them.
            var d = toIn[i] == 0 ? -(Math.Sqrt(toOut[i]) - 0.5) : Math.Sqrt(toIn[i]) - 0.5;
            bytes[i] = (byte)Math.Clamp(Math.Round(127.5 + 127.5 * d / margin), 0, 255);
        }
        return new DistanceField(fw, fh, margin, bytes);
    }

    /// <summary>The distance in pixels at a point of the field, between its pixels' values; past its edge, Margin.</summary>
    public double At(double x, double y)
    {
        if (!(x >= 0 && y >= 0 && x <= Width - 1 && y <= Height - 1)) return Margin;
        var (ix, iy) = (Math.Min((int)x, Width - 2), Math.Min((int)y, Height - 2));
        var (fx, fy) = (x - ix, y - iy);
        var i = iy * Width + ix;
        var top = Bytes[i] * (1 - fx) + Bytes[i + 1] * fx;
        var bottom = Bytes[i + Width] * (1 - fx) + Bytes[i + Width + 1] * fx;
        return ((top * (1 - fy) + bottom * fy) - 127.5) / 127.5 * Margin;
    }

    /// <summary>
    /// Where the line from (cx, cy) through (x, y) meets the distance `level`: from (x, y) outward
    /// when the point is within it, inward when beyond. Null if the line never meets it (nothing
    /// drawn that way), or for a point or a level that is not a number.
    /// </summary>
    public (double X, double Y)? Toward(double x, double y, double cx, double cy, double level)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(cx) || !double.IsFinite(cy) || !double.IsFinite(level)) return null;
        var (dx, dy) = (x - cx, y - cy);
        var len = Math.Sqrt(dx * dx + dy * dy);
        // A point on the centre has no side: it looks up, where a sprite's bow is.
        var (ux, uy) = len > 1e-9 ? (dx / len, dy / len) : (0.0, -1.0);
        var before = At(x, y) - level;
        if (before == 0) return (x, y);
        // Outward, the field's edge is past any level under Margin; inward, no further than the centre.
        var sign = before < 0 ? 1 : -1;
        const double Step = 0.5;
        var steps = before < 0 ? (int)((Width + Height) / Step) : (int)(len / Step) + 1;
        var (px, py) = (x, y);
        for (var s = 0; s < steps; s++)
        {
            var (nx, ny) = (px + sign * ux * Step, py + sign * uy * Step);
            var after = At(nx, ny) - level;
            if (Math.Sign(after) != Math.Sign(before) || after == 0)
            {
                var t = before / (before - after);
                return (px + (nx - px) * t, py + (ny - py) * t);
            }
            (px, py, before) = (nx, ny, after);
        }
        return null;
    }

    /// <summary>The exact squared distance transform of a grid, in place (Felzenszwalb and Huttenlocher): by columns, then by rows.</summary>
    static void Squared(double[] g, int w, int h)
    {
        var n = Math.Max(w, h);
        var (f, d, v, z) = (new double[n], new double[n], new int[n], new double[n + 1]);
        for (var x = 0; x < w; x++)
        {
            for (var y = 0; y < h; y++) f[y] = g[y * w + x];
            Line(f, h, d, v, z);
            for (var y = 0; y < h; y++) g[y * w + x] = d[y];
        }
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++) f[x] = g[y * w + x];
            Line(f, w, d, v, z);
            for (var x = 0; x < w; x++) g[y * w + x] = d[x];
        }
    }

    /// <summary>One line of the transform: the lower envelope of the parabolas rooted at each sample.</summary>
    static void Line(double[] f, int n, double[] d, int[] v, double[] z)
    {
        var k = 0;
        v[0] = 0;
        z[0] = -Far;
        z[1] = Far;
        for (var q = 1; q < n; q++)
        {
            var s = (f[q] + q * q - (f[v[k]] + v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
            while (s <= z[k])
            {
                k--;
                s = (f[q] + q * q - (f[v[k]] + v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
            }
            k++;
            v[k] = q;
            z[k] = s;
            z[k + 1] = Far;
        }
        k = 0;
        for (var q = 0; q < n; q++)
        {
            while (z[k + 1] < q) k++;
            d[q] = (double)(q - v[k]) * (q - v[k]) + f[v[k]];
        }
    }
}
