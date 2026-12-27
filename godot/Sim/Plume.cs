// The flames of a ship's engines, drawn soft to go with the smooth hulls (Refine): the packs' and the
// forge's are a few pixels of flat color, cut square. Each nozzle gets a jet instead, white hot where
// it leaves the hull, of its strip's own color further out, thinning as it goes. Drawn over the same
// frames at the same scale: soft all over, they need no finer picture. Not in the web version. Pure
// code, so that it is tested, though only the view uses it (Game/scripts/Render/Assets.cs).
namespace SandboxShip.Sim;

public static class Plume
{
    /// <summary>How far under the hull's edge a jet starts, in pixels: it hides there.</summary>
    const double Under = 2.5;

    /// <summary>
    /// A strip of `frames` pictures of `w` × `h` pixels side by side, RGBA8, drawn again. `tops`: the
    /// row where each column's flame leaves the hull, -1 where there is none; a run of columns without a
    /// step is a nozzle.
    /// </summary>
    public static byte[] Build(byte[] rgba, int w, int h, int frames, int[] tops)
    {
        var made = new byte[rgba.Length];
        var (r, g, b) = Hue(rgba);
        for (var i = 0; i < made.Length; i += 4) (made[i], made[i + 1], made[i + 2]) = ((byte)r, (byte)g, (byte)b);
        var nozzles = new List<(int From, int To)>();
        for (var x = 0; x < w; x++)
        {
            if (tops[x] < 0) continue;
            var from = x;
            while (x + 1 < w && tops[x + 1] >= 0 && Math.Abs(tops[x + 1] - tops[x]) <= 3) x++;
            nozzles.Add((from, x + 1));
        }
        // A spark that strays beside a flame, or between two, is not a nozzle.
        if (nozzles.Any(n => n.To - n.From > 2)) nozzles.RemoveAll(n => n.To - n.From < 2);
        for (var f = 0; f < frames; f++)
            foreach (var n in nozzles) Jet(made, w, h, frames, f, n, tops, (r, g, b));
        return made;
    }

    /// <summary>The color of a strip: the mean of what it draws, its liveliest pixels first.</summary>
    internal static (double R, double G, double B) Hue(byte[] rgba)
    {
        var (r, g, b, sum) = (0.0, 0.0, 0.0, 1e-9);
        for (var i = 0; i < rgba.Length; i += 4)
        {
            if (rgba[i + 3] <= 60) continue;
            int most = Math.Max(rgba[i], Math.Max(rgba[i + 1], rgba[i + 2])), least = Math.Min(rgba[i], Math.Min(rgba[i + 1], rgba[i + 2]));
            var k = 1 + (most - least) * (double)most / 255;
            (r, g, b, sum) = (r + rgba[i] * k, g + rgba[i + 1] * k, b + rgba[i + 2] * k, sum + k);
        }
        // As bright as a light is.
        var up = 255 / Math.Max(1, Math.Max(r, Math.Max(g, b)) / sum);
        return (r / sum * up, g / sum * up, b / sum * up);
    }

    static void Jet(byte[] made, int w, int h, int frames, int f, (int From, int To) n, int[] tops, (double R, double G, double B) hue)
    {
        double wide = n.To - n.From, middle = (n.From + n.To) / 2.0, turn = Math.Tau * f / frames;
        // It flickers, each nozzle in its own time, and ends as it began: the strip loops.
        var flicker = 1 + 0.1 * Math.Sin(2 * turn + middle) + 0.06 * Math.Sin(3 * turn + middle * 2.3);
        var length = Math.Clamp(wide * 1.9, 9, h * 0.12 + 7) * flicker;
        for (var x = Math.Max(0, n.From - 2); x < Math.Min(w, n.To + 2); x++)
        {
            // The hull's edge there, its steps evened out.
            var (top, seen) = (0.0, 0);
            for (var c = x - 2; c <= x + 2; c++)
            {
                if (c < n.From || c >= n.To) continue;
                (top, seen) = (top + tops[c], seen + 1);
            }
            if (seen == 0) continue;
            top /= seen;
            // It ends within its frame.
            var reach = Math.Min(length, h - 1 - top);
            // A wide one is a row of jets side by side: streaks along it.
            var streak = 1 + (0.7 * Noise.Fbm(x * 0.45 + 50 + 0.8 * Math.Cos(turn), 9 + 0.8 * Math.Sin(turn), 1700) - 0.35) * Math.Clamp(wide / length - 0.6, 0, 1);
            for (var y = (int)Math.Max(0, top - Under); y < h; y++)
            {
                var along = (y + 0.5 - top) / reach;
                if (along >= 1) break;
                var gone = Math.Max(0, along);
                var half = wide / 2 + 0.8 - gone * Math.Min(wide * 0.32, reach * 0.3);
                var inside = (half - Math.Abs(x + 0.5 - middle)) / Math.Min(half, reach * 0.35);
                if (inside <= 0) continue;
                inside = Math.Min(1, inside);
                var heat = inside * inside * (3 - 2 * inside) * Math.Pow(1 - gone, 1.4) * streak;
                var white = Math.Clamp((heat - 0.45) / 0.5, 0, 1) * 0.85;
                var i = (y * w * frames + f * w + x) * 4;
                var a = (byte)(255 * Math.Clamp(heat * 1.35, 0, 1));
                if (a <= made[i + 3]) continue;
                (made[i], made[i + 1], made[i + 2], made[i + 3]) = (Mixed(hue.R), Mixed(hue.G), Mixed(hue.B), a);
                byte Mixed(double v) => (byte)(v + (255 - v) * white);
            }
        }
    }
}
