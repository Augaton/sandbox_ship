// The shots drawn soft, to go with the smooth hulls (Refine): the packs' are a few flat pixels. A
// bolt becomes a drop of light, white at its heart, in its strip's own color; a ray a band of
// light round a white core that winds in it; a torpedo keeps its body, made smooth as a hull is, over an
// engine's jet (Plume). Not in the web version. Pure code, so that it is tested, though only the
// view uses it (Game/scripts/Render/Assets.cs).
namespace SandboxShip.Sim;

public enum BoltShape { Drop, Ray, Torpedo }

public static class Bolts
{
    /// <summary>Fine pixels per pixel of the strip, each way, and the room added round each frame for its glow, in the strip's pixels.</summary>
    public const int Fineness = Refine.Fineness, Margin = 5;

    /// <summary>
    /// A strip of `frames` pictures of `w` × `h` pixels side by side, RGBA8, drawn again: as many
    /// pictures, each with Margin more on every side, Fineness times finer.
    /// </summary>
    public static byte[] Build(byte[] rgba, int w, int h, int frames, BoltShape shape, int seed)
    {
        const int K = Fineness;
        if (shape == BoltShape.Torpedo) return Torpedo(rgba, w, h, frames, seed);
        var (fw, fh) = ((w + 2 * Margin) * K, (h + 2 * Margin) * K);
        var made = new byte[fw * frames * fh * 4];
        var hue = Plume.Hue(rgba);
        var light = shape == BoltShape.Ray ? Ray(w, h, frames) : Drop(rgba, w, h, frames);
        for (var i = 0; i < made.Length / 4; i++)
        {
            var (x, y) = (i % (fw * frames), i / (fw * frames));
            var (cover, white) = light((x % fw + 0.5) / K - Margin, (y + 0.5) / K - Margin, x / fw);
            byte Mixed(double v) => (byte)(v + (255 - v) * Math.Clamp(white, 0, 1));
            // Clear, but of its color still: read between pixels, its edge would darken.
            (made[i * 4], made[i * 4 + 1], made[i * 4 + 2], made[i * 4 + 3]) = (Mixed(hue.R), Mixed(hue.G), Mixed(hue.B), (byte)(255 * Math.Clamp(cover, 0, 1)));
        }
        return made;
    }

    static double Ease(double from, double to, double v)
    {
        var t = Math.Clamp((v - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>A drop flying up its picture, as long as its strip's shots and as wide as they are on average; its tail beats.</summary>
    static Func<double, double, int, (double Cover, double White)> Drop(byte[] rgba, int w, int h, int frames)
    {
        var (count, top, end) = (0, h, 0);
        for (var i = 0; i < rgba.Length / 4; i++)
        {
            if (rgba[i * 4 + 3] <= 60) continue;
            var y = i / (w * frames);
            (count, top, end) = (count + 1, Math.Min(top, y), Math.Max(end, y + 1));
        }
        double length = Math.Max(2, end - top), half = 0.5 * count / frames / length + 0.6;
        return (x, y, f) =>
        {
            // Discs along its keel, smaller and smaller: how far in the nearest edge is, and how far aft.
            var tail = length * (1 + 0.12 * Math.Sin(Math.Tau * f / frames)) - half;
            var (inside, aft) = (double.MinValue, 0.0);
            for (var k = 0; k <= 16; k++)
            {
                var along = k / 16.0;
                var (dx, dy) = (x - w / 2.0, y - top - half - along * (tail - half));
                var s = half * Math.Pow(1 - along, 0.7) - Math.Sqrt(dx * dx + dy * dy);
                if (s > inside) (inside, aft) = (s, along);
            }
            var fade = 1 - 0.6 * aft;
            var halo = 0.42 * Math.Exp(-Math.Pow(Math.Min(0, inside) / 1.7, 2)) * Ease(-Margin, -Margin * 0.5, inside);
            return (Math.Max(Ease(-0.7, 0.6, inside), halo) * fade, Ease(0, 0.8, inside / half) * fade);
        };
    }

    /// <summary>A length of ray, from the top of its picture to its foot: a band of color, a white core winding in it, the strip looping.</summary>
    static Func<double, double, int, (double Cover, double White)> Ray(int w, int h, int frames) => (x, y, f) =>
    {
        const double Half = 3, Turn = 16;
        var off = x - w / 2.0;
        var ends = Ease(0, 7, Math.Min(y, h - y));
        // It winds, and swells and thins as it does.
        var turn = Math.Tau * (y / Turn + f / (double)frames);
        var white = Math.Exp(-Math.Pow((off - 0.9 * Math.Sin(turn)) / (1.35 + 0.3 * Math.Cos(2 * turn)), 2));
        var band = Ease(Half + 0.9, Half - 1.8, Math.Abs(off)) * 0.9;
        var halo = 0.4 * Math.Exp(-Math.Pow(off / (Half + 1.5), 2)) * Ease(w / 2.0 + Margin, w / 2.0, Math.Abs(off));
        return (Math.Max(Math.Max(band, white), halo) * ends, white);
    };

    /// <summary>
    /// A torpedo's body, the same in every frame, over its motor's jet. The motor's flame is what is
    /// brightly colored at the foot of the strip; what flits round the body, in few of the frames, goes.
    /// </summary>
    static byte[] Torpedo(byte[] rgba, int w, int h, int frames, int seed)
    {
        const int K = Fineness;
        int At(int f, int x, int y) => (y * w * frames + f * w + x) * 4;
        bool Drawn(int f, int x, int y) => rgba[At(f, x, y) + 3] > 60;
        bool Lively(int f, int x, int y)
        {
            var i = At(f, x, y);
            int most = Math.Max(rgba[i], Math.Max(rgba[i + 1], rgba[i + 2])), least = Math.Min(rgba[i], Math.Min(rgba[i + 1], rgba[i + 2]));
            return most >= 90 && most - least >= 0.35 * most;
        }
        // Up from the foot, as long as most of what a row draws is flame.
        var foot = h;
        var burning = false;
        for (var y = h - 1; y >= 0; y--)
        {
            var row = Enumerable.Range(0, w).Where(x => Drawn(0, x, y)).ToList();
            if (row.Count == 0 && !burning) continue;
            if (row.Count(x => Lively(0, x, y)) * 2 < row.Count || row.Count == 0) break;
            (foot, burning) = (y, true);
        }
        var body = new byte[w * h * 4];
        for (var y = 0; y < foot; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var seen = Enumerable.Range(0, frames).Where(f => Drawn(f, x, y)).Select(f => BitConverter.ToInt32(rgba, At(f, x, y))).ToList();
                if (seen.Count * 2 <= frames) continue;
                // The color most of them have there, but for the white gleam that runs along some.
                BitConverter.TryWriteBytes(body.AsSpan((y * w + x) * 4), seen.GroupBy(c => c).MaxBy(g => g.Key == -1 ? 0 : g.Count())!.Key);
            }
        }

        // Its nozzle is as wide as its plating is there, its black outline left out.
        bool Nozzle(int x) => Enumerable.Range(Math.Max(0, foot - 3), Math.Min(3, foot)).Any(y => Math.Max(body[(y * w + x) * 4], Math.Max(body[(y * w + x) * 4 + 1], body[(y * w + x) * 4 + 2])) > 40);

        var (fw, fh) = ((w + 2 * Margin) * K, (h + 2 * Margin) * K);
        var flames = new byte[fw * frames * fh * 4];
        var tops = Enumerable.Repeat(-1, fw).ToArray();
        for (var y = foot; y < h; y++)
        {
            for (var x = 0; x < w * frames; x++)
            {
                if (!Drawn(x / w, x % w, y) || !Lively(x / w, x % w, y)) continue;
                for (var p = 0; p < K * K; p++)
                {
                    var (fx, fy) = ((x % w + Margin) * K + p % K, (y + Margin) * K + p / K);
                    rgba.AsSpan((y * w * frames + x) * 4, 4).CopyTo(flames.AsSpan((fy * fw * frames + x / w * fw + fx) * 4));
                    if (y == foot && Nozzle(x % w)) tops[fx] = (foot + Margin) * K;
                }
            }
        }
        var made = Plume.Build(flames, fw, fh, frames, tops);
        var (color, _) = Refine.Build(body, w, h, false, seed);
        for (var y = 0; y < h * K; y++)
        {
            for (var x = 0; x < w * K; x++)
            {
                var from = (y * w * K + x) * 4;
                double over = color[from + 3] / 255.0;
                if (over == 0) continue;
                for (var f = 0; f < frames; f++)
                {
                    var to = ((y + Margin * K) * fw * frames + f * fw + x + Margin * K) * 4;
                    // Laid over the jet's root, where there is one.
                    var under = made[to + 3] / 255.0 * (1 - over);
                    for (var c = 0; c < 3; c++) made[to + c] = (byte)((color[from + c] * over + made[to + c] * under) / (over + under));
                    made[to + 3] = (byte)(255 * (over + under));
                }
            }
        }
        return made;
    }
}
