using System.Numerics;

namespace SandboxShip.Sim;

public enum Metal : byte { None, Steel, Dark, Bright, Deck, Void, Glass, Lamp, Flare, Core }

public readonly record struct Rgb(float R, float G, float B)
{
    public static Rgb operator *(Rgb c, float k) => new(c.R * k, c.G * k, c.B * k);
    public Rgb To(Rgb o, float t) => new(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t);
}

public sealed record Livery(Rgb Steel, Rgb Dark, Rgb Paint, Rgb Lamp, Rgb Flare, Rgb Stain, float Stained, float Mottle, float Streak, float Wear, float Gloss);

public sealed class Slab
{
    const int Extra = 2, Dense = Refine.Fineness * Extra;

    public readonly record struct Zone(int X0, int Y0, int W, int H, float[] D, bool Twin);

    public int Width { get; }
    public int Height { get; }
    public double PerUnit { get; }
    public double Pixel => 1 / PerUnit;
    public List<(double X, double Y, double R)> Nozzles { get; } = [];

    readonly int gw, gh, seed;
    readonly double scale;
    readonly float[] z, tone, paint, bright, heat;
    readonly Metal[] mat;

    public Slab(double halfWidth, double halfLength, double perUnit, int seed)
    {
        (PerUnit, this.seed, scale) = (perUnit, seed, perUnit * Dense);
        Width = 2 * (int)Math.Ceiling(halfWidth * perUnit);
        Height = 2 * (int)Math.Ceiling(halfLength * perUnit);
        (gw, gh) = (Width * Dense, Height * Dense);
        var n = gw * gh;
        (z, tone, paint, bright, heat, mat) = (new float[n], new float[n], new float[n], new float[n], new float[n], new Metal[n]);
        Array.Fill(tone, 1);
    }

    Slab(Slab from, int width, int height)
    {
        (PerUnit, seed, scale, Width, Height, gw, gh, Nozzles) = (from.PerUnit, from.seed, from.scale, width, height, width * Dense, height * Dense, from.Nozzles);
        var (dx, dy) = ((from.gw - gw) / 2, (from.gh - gh) / 2);
        T[] Cut<T>(T[] all, T[] part)
        {
            for (var y = 0; y < gh; y++) Array.Copy(all, (y + dy) * from.gw + dx, part, y * gw, gw);
            return part;
        }
        (z, tone, paint, bright, heat, mat) = (Cut(from.z, new float[gw * gh]), Cut(from.tone, new float[gw * gh]), Cut(from.paint, new float[gw * gh]), Cut(from.bright, new float[gw * gh]), Cut(from.heat, new float[gw * gh]), Cut(from.mat, new Metal[gw * gh]));
    }

    public Slab Trim(double room)
    {
        var (mx, my) = (0, 0);
        for (var y = 0; y < gh; y++)
        {
            for (var x = 0; x < gw; x++)
            {
                if (mat[y * gw + x] == Metal.None) continue;
                (mx, my) = (Math.Max(mx, Math.Max(x + 1 - gw / 2, gw / 2 - x)), Math.Max(my, Math.Max(y + 1 - gh / 2, gh / 2 - y)));
            }
        }
        var w = Math.Min(Width, 2 * ((mx + Dense - 1) / Dense + 1));
        var h = Math.Min(Height, 2 * ((my + Dense - 1) / Dense + 1 + (int)(room * PerUnit)));
        return new Slab(this, w, h);
    }

    double WorldX(int i) => (i + 0.5 - gw / 2.0) / scale;
    double WorldY(int j) => (j + 0.5 - gh / 2.0) / scale;

    (Zone Zone, float[] D) Room(double x0, double y0, double x1, double y1, bool twin)
    {
        var (i0, i1) = (Math.Max(0, (int)Math.Floor(x0 * scale + gw / 2.0)), Math.Min(gw, (int)Math.Ceiling(x1 * scale + gw / 2.0)));
        var (j0, j1) = (Math.Max(0, (int)Math.Floor(y0 * scale + gh / 2.0)), Math.Min(gh, (int)Math.Ceiling(y1 * scale + gh / 2.0)));
        var (w, h) = (Math.Max(0, i1 - i0), Math.Max(0, j1 - j0));
        var d = new float[w * h];
        return (new Zone(i0, j0, w, h, d, twin), d);
    }

    Zone Make(double x0, double y0, double x1, double y1, bool twin, Func<double, double, double> inside)
    {
        var (a, d) = Room(x0, y0, x1, y1, twin);
        for (var j = 0; j < a.H; j++)
            for (var i = 0; i < a.W; i++) d[j * a.W + i] = (float)inside(WorldX(a.X0 + i), WorldY(a.Y0 + j));
        return a;
    }

    public Zone Shape(bool twin, params (double X, double Y)[] p)
    {
        var (a, d) = Room(p.Min(q => q.X), p.Min(q => q.Y), p.Max(q => q.X), p.Max(q => q.Y), twin);
        var (xs, best, odd) = (new double[a.W], new double[a.W], new bool[a.W]);
        for (var i = 0; i < a.W; i++) xs[i] = WorldX(a.X0 + i);
        for (var row = 0; row < a.H; row++)
        {
            var y = WorldY(a.Y0 + row);
            Array.Fill(best, double.MaxValue);
            Array.Clear(odd);
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                Nearer(xs, best, y, p[i], p[j]);
                if ((p[i].Y > y) == (p[j].Y > y)) continue;
                var cross = (p[j].X - p[i].X) * (y - p[i].Y) / (p[j].Y - p[i].Y) + p[i].X;
                for (var k = 0; k < xs.Length && xs[k] < cross; k++) odd[k] = !odd[k];
            }
            for (var k = 0; k < xs.Length; k++) d[row * a.W + k] = (float)(odd[k] ? Math.Sqrt(best[k]) : -Math.Sqrt(best[k]));
        }
        return a;
    }

    static void Nearer(double[] xs, double[] best, double y, (double X, double Y) a, (double X, double Y) b)
    {
        var (ex, ey, wy) = (b.X - a.X, b.Y - a.Y, y - a.Y);
        var len = ex * ex + ey * ey + 1e-12;
        var up = wy * ey;
        var i = 0;
        var (vax, vex, vey, vwy, vlen, vup) = (new Vector<double>(a.X), new Vector<double>(ex), new Vector<double>(ey), new Vector<double>(wy), new Vector<double>(len), new Vector<double>(up));
        for (; i <= xs.Length - Vector<double>.Count; i += Vector<double>.Count)
        {
            var wx = new Vector<double>(xs, i) - vax;
            var t = Vector.Min(Vector.Max((wx * vex + vup) / vlen, Vector<double>.Zero), Vector<double>.One);
            var (dx, dy) = (wx - vex * t, vwy - vey * t);
            Vector.Min(new Vector<double>(best, i), dx * dx + dy * dy).CopyTo(best, i);
        }
        for (; i < xs.Length; i++)
        {
            var wx = xs[i] - a.X;
            var t = Math.Clamp((wx * ex + up) / len, 0, 1);
            var (dx, dy) = (wx - ex * t, wy - ey * t);
            best[i] = Math.Min(best[i], dx * dx + dy * dy);
        }
    }

    public Zone Body(params (double X, double Y)[] half) => Shape(false, [.. half, .. half.Reverse().Select(p => (-p.X, p.Y))]);

    public Zone Box(double cx, double y0, double y1, double half, double cut = 0) => cut <= 0
        ? Shape(cx > 0, (cx - half, y0), (cx + half, y0), (cx + half, y1), (cx - half, y1))
        : Shape(cx > 0, (cx - half + cut, y0), (cx + half - cut, y0), (cx + half, y0 + cut), (cx + half, y1 - cut), (cx + half - cut, y1), (cx - half + cut, y1), (cx - half, y1 - cut), (cx - half, y0 + cut));

    public Zone Disc(double cx, double cy, double r) => Make(cx - r, cy - r, cx + r, cy + r, cx > 0, (x, y) => r - Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)));

    public Zone Ring(double r, double half) => Make(-r - half, -r - half, r + half, r + half, false, (x, y) => half - Math.Abs(Math.Sqrt(x * x + y * y) - r));

    public Zone Bar(double ax, double ay, double bx, double by, double r)
    {
        var (ex, ey) = (bx - ax, by - ay);
        var len = ex * ex + ey * ey + 1e-9;
        return Make(Math.Min(ax, bx) - r, Math.Min(ay, by) - r, Math.Max(ax, bx) + r, Math.Max(ay, by) + r, ax > 0 || bx > 0, (x, y) =>
        {
            var t = Math.Clamp(((x - ax) * ex + (y - ay) * ey) / len, 0, 1);
            var (dx, dy) = (x - ax - ex * t, y - ay - ey * t);
            return r - Math.Sqrt(dx * dx + dy * dy);
        });
    }

    void Each(Zone a, Action<int, float> act)
    {
        for (var j = 0; j < a.H; j++)
        {
            var row = (a.Y0 + j) * gw;
            for (var i = 0; i < a.W; i++)
            {
                var d = a.D[j * a.W + i];
                if (d <= 0) continue;
                act(row + a.X0 + i, d);
                if (a.Twin) act(row + gw - 1 - a.X0 - i, d);
            }
        }
    }

    static bool Hard(Metal m) => m is Metal.Steel or Metal.Dark or Metal.Bright or Metal.Deck;

    void Set(int i, float height, Metal m, float shade)
    {
        if (mat[i] != Metal.None && height <= z[i]) return;
        (z[i], mat[i], tone[i], paint[i], heat[i]) = (height, m, shade, 0, 0);
    }

    public Zone Rise(Zone a, double height, double bevel, Metal m = Metal.Steel, double shade = 1)
    {
        var (h, b, s) = ((float)height, (float)bevel, (float)shade);
        Each(a, (i, d) => Set(i, h - Math.Max(0, b - d), m, s));
        return a;
    }

    public Zone Swell(Zone a, double height, double round, Metal m = Metal.Steel, double shade = 1)
    {
        var (h, r, s) = ((float)height, (float)round, (float)shade);
        Each(a, (i, d) =>
        {
            var t = 1 - Math.Min(1, d / r);
            Set(i, h - r * 0.8f * (1 - MathF.Sqrt(1 - t * t)), m, s);
        });
        return a;
    }

    public static (double X, double Y)[] Curve(params (double X, double Y)[] p)
    {
        const int Steps = 4;
        var n = p.Length;
        var made = new List<(double, double)>(n * Steps);
        for (var i = 0; i < n; i++)
        {
            var (a, b, c, d) = (p[(i + n - 1) % n], p[i], p[(i + 1) % n], p[(i + 2) % n]);
            for (var k = 0; k < Steps; k++)
            {
                var t = k / (double)Steps;
                double At(double a, double b, double c, double d) => 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                made.Add((At(a.X, b.X, c.X, d.X), At(a.Y, b.Y, c.Y, d.Y)));
            }
        }
        return [.. made];
    }

    public Zone Smooth(params (double X, double Y)[] half) => Shape(false, Curve([.. half, .. half.Reverse().Where(p => p.X != 0).Select(p => (-p.X, p.Y))]));

    public void Trace(Zone a, double inset, double width, double from, double to, Metal m, double power)
    {
        var (c, w, p) = ((float)inset, (float)(width / 2), (float)power);
        Each(a, (i, d) =>
        {
            if (!Hard(mat[i]) || Math.Abs(d - c) > w) return;
            var y = WorldY(i / gw);
            if (y < from || y > to) return;
            (mat[i], bright[i]) = (m, p);
        });
    }

    public void Scales(Zone a, double step, double lean, double lift, double glow, double reach)
    {
        var (up, line) = ((float)lift, 0.8 * Pixel / step);
        Each(a, (i, d) =>
        {
            if (!Hard(mat[i])) return;
            var x = Math.Abs(WorldX(i % gw));
            var s = (WorldY(i / gw) - lean * x) / step + 1000;
            var f = s - Math.Floor(s);
            z[i] += up * (float)(1 - f) - (f < line ? up * 0.7f : 0);
            tone[i] *= 0.88f + 0.2f * (float)(1 - f);
            if (glow > 0 && f > 1 - 1.5 * line && x < reach && (int)s % 2 == 0) (mat[i], bright[i]) = (Metal.Lamp, (float)(glow * (1 - 0.6 * x / reach)));
        });
    }

    public void Rivets(Zone a, double inset, double step)
    {
        var (c, r) = ((float)inset, (float)(0.55 * Pixel));
        var up = (float)(0.8 * Pixel);
        Each(a, (i, d) =>
        {
            if (!Hard(mat[i]) || Math.Abs(d - c) > r) return;
            var s = (WorldY(i / gw) + Math.Abs(WorldX(i % gw))) / step;
            if (s - Math.Floor(s) < 1.4 * Pixel / step) z[i] += up;
        });
    }

    public void Tube(double ax, double ay, double bx, double by, double r, double height, Metal m = Metal.Dark, double shade = 1)
    {
        var (h, q, s) = ((float)height, (float)r, (float)shade);
        Each(Bar(ax, ay, bx, by, r), (i, d) => Set(i, h + MathF.Sqrt(Math.Max(0, q * q - (q - d) * (q - d))), m, s));
    }

    public void Dome(double cx, double cy, double r, double height, double swell, Metal m, double shade = 1)
    {
        var (h, q, k, s) = ((float)height, (float)r, (float)swell, (float)shade);
        Each(Disc(cx, cy, r), (i, d) => Set(i, h + k * MathF.Sqrt(Math.Max(0, q * q - (q - d) * (q - d))), m, s));
    }

    public void Sink(Zone a, double depth, Metal? m = null)
    {
        var (f, soft) = ((float)depth, (float)(0.6 * Pixel));
        Each(a, (i, d) =>
        {
            if (mat[i] == Metal.None) return;
            z[i] -= f * Math.Min(1, d / soft);
            if (m is { } o) (mat[i], paint[i]) = (o, 0);
        });
    }

    public void Rim(Zone a, double inset, double width, double depth)
    {
        var (c, w, f) = ((float)inset, (float)(width / 2), (float)depth);
        Each(a, (i, d) =>
        {
            if (Hard(mat[i])) z[i] -= f * Math.Clamp((w - Math.Abs(d - c)) / w * 1.6f, 0, 1);
        });
    }

    public void Color(Zone a, double strength = 1)
    {
        var s = (float)strength;
        Each(a, (i, _) =>
        {
            if (Hard(mat[i])) paint[i] = s;
        });
    }

    public void Shade(Zone a, double k)
    {
        var s = (float)k;
        Each(a, (i, _) => tone[i] *= s);
    }

    public void Scorch(Zone a, double most, double reach)
    {
        var (s, r) = ((float)most, (float)reach);
        Each(a, (i, d) => heat[i] = Math.Max(heat[i], s * Math.Min(1, d / r)));
    }

    public void Light(Zone a, Metal m, double power = 1)
    {
        var p = (float)power;
        Each(a, (i, _) =>
        {
            if (mat[i] == Metal.None) return;
            (mat[i], bright[i]) = (m, p);
        });
    }

    public void Panels(Zone a, double wide, double tall, double line, double depth, double inset, int salt)
    {
        var (half, f) = ((float)(line / 2), (float)depth);
        for (var j = 0; j < a.H; j++)
        {
            var y = WorldY(a.Y0 + j);
            var row = (int)Math.Floor(y / tall);
            var fy = (y / tall - row) * tall;
            var shift = Cell(row, 3, salt) * wide;
            for (var i = 0; i < a.W; i++)
            {
                if (a.D[j * a.W + i] <= inset) continue;
                var ax = Math.Abs(WorldX(a.X0 + i)) + shift;
                var col = (int)Math.Floor(ax / wide);
                var fx = (ax / wide - col) * wide;
                var near = (float)Math.Min(Math.Min(fx, wide - fx), Math.Min(fy, tall - fy));
                var roll = Cell(col, row, salt);
                var plate = roll > 0.93 ? 1.17f : roll < 0.08 ? 0.8f : 0.93f + 0.14f * (float)roll;
                var cut = f * Math.Clamp((half - near) / half * 1.6f, 0, 1);
                Work(a.X0 + i);
                if (a.Twin) Work(gw - 1 - a.X0 - i);
                void Work(int x)
                {
                    var k = (a.Y0 + j) * gw + x;
                    if (!Hard(mat[k])) return;
                    tone[k] *= plate;
                    z[k] -= cut;
                }
            }
        }
    }

    public double TopAt(double x, double y)
    {
        var (i, j) = ((int)(x * scale + gw / 2.0), (int)(y * scale + gh / 2.0));
        return i < 0 || j < 0 || i >= gw || j >= gh || mat[j * gw + i] == Metal.None ? double.NaN : z[j * gw + i];
    }

    public void Fit(Zone a, double unit, double share, Random rand)
    {
        var inside = 0;
        foreach (var d in a.D) if (d > 0) inside++;
        var count = (int)(inside / (scale * scale) / (unit * unit) * share);
        for (var n = 0; n < count; n++)
        {
            var (i, j) = (rand.Next(Math.Max(1, a.W)), rand.Next(Math.Max(1, a.H)));
            var kind = rand.Next(7);
            var (sw, sh) = (unit * (0.35 + rand.NextDouble() * 0.6), unit * (0.4 + rand.NextDouble() * 0.9));
            if (a.W * a.H == 0 || a.D[j * a.W + i] < Math.Max(sw, sh) + 0.4 * Pixel) continue;
            var (x, y) = (Math.Abs(WorldX(a.X0 + i)), WorldY(a.Y0 + j));
            if (x < sw) x = 0;
            var top = TopAt(x, y);
            if (double.IsNaN(top) || !Hard(mat[(a.Y0 + j) * gw + a.X0 + i])) continue;
            switch (kind)
            {
                case 0:
                case 1:
                    Rise(Box(x, y - sh, y + sh, sw, sw * 0.3), top + unit * 0.35, unit * 0.2, kind == 0 ? Metal.Dark : Metal.Steel, 0.9 + rand.NextDouble() * 0.25);
                    break;
                case 2:
                    Sink(Box(x, y - sh, y + sh, sw), unit * 0.25, Metal.Dark);
                    for (var k = y - sh + Pixel; k < y + sh; k += 1.5 * Pixel) Rise(Box(x, k, k + 0.6 * Pixel, sw), top + unit * 0.02, 0.1 * Pixel, Metal.Dark, 1.25);
                    break;
                case 3:
                    Rim(Disc(x, y, sw), sw * 0.25, Pixel * 0.8, unit * 0.2);
                    break;
                case 4:
                    Tube(x, y - sh * 1.4, x, y + sh * 1.4, Math.Max(0.5 * Pixel, unit * 0.12), top, Metal.Bright, 0.85);
                    break;
                case 5:
                    Dome(x, y, sw * 0.6, top, 0.6, Metal.Steel, 1.1);
                    break;
                default:
                    Rim(Box(x, y - sh, y + sh, sw), Pixel * 0.6, Pixel * 0.8, unit * 0.2);
                    break;
            }
        }
    }

    static double Cell(int x, int y, int salt)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / (double)0xffffff;
        }
    }

    float[] Blur(float[] from, int r, float[] across, float[] made)
    {
        var a = from;
        var sums = new float[gw];
        var wide = (float)(2 * r + 1);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var y = 0; y < gh; y++)
            {
                float sum = 0;
                var row = a.AsSpan(y * gw, gw);
                var into = across.AsSpan(y * gw, gw);
                for (var x = -r; x < gw; x++)
                {
                    if (x + r < gw) sum += row[x + r];
                    if (x - r - 1 >= 0) sum -= row[x - r - 1];
                    if (x >= 0) into[x] = sum / wide;
                }
            }
            Array.Clear(sums);
            for (var y = -r; y < gh; y++)
            {
                if (y + r < gh) Join(sums, across.AsSpan((y + r) * gw, gw));
                if (y - r - 1 >= 0) Leave(sums, across.AsSpan((y - r - 1) * gw, gw));
                if (y >= 0) Share(sums, wide, made.AsSpan(y * gw, gw));
            }
            a = made;
        }
        return made;
    }

    static void Join(float[] sums, ReadOnlySpan<float> row)
    {
        var x = 0;
        for (; x <= sums.Length - Vector<float>.Count; x += Vector<float>.Count) (new Vector<float>(sums, x) + new Vector<float>(row[x..])).CopyTo(sums, x);
        for (; x < sums.Length; x++) sums[x] += row[x];
    }

    static void Leave(float[] sums, ReadOnlySpan<float> row)
    {
        var x = 0;
        for (; x <= sums.Length - Vector<float>.Count; x += Vector<float>.Count) (new Vector<float>(sums, x) - new Vector<float>(row[x..])).CopyTo(sums, x);
        for (; x < sums.Length; x++) sums[x] -= row[x];
    }

    static void Share(float[] sums, float by, Span<float> into)
    {
        var x = 0;
        var all = new Vector<float>(by);
        for (; x <= sums.Length - Vector<float>.Count; x += Vector<float>.Count) (new Vector<float>(sums, x) / all).CopyTo(into[x..]);
        for (; x < sums.Length; x++) into[x] = sums[x] / by;
    }

    static float Ease(float from, float to, float v)
    {
        var t = Math.Clamp((v - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    public (byte[] Sprite, byte[] Color, byte[] Facing) Render(Livery livery)
    {
        var n = gw * gh;
        var u = (float)Pixel;
        var (there, flame, across, mask) = (new float[n], new float[n], new float[n], new float[n]);
        for (var i = 0; i < n; i++)
        {
            there[i] = mat[i] == Metal.None ? 0 : 1;
            flame[i] = mat[i] is Metal.Lamp or Metal.Flare or Metal.Core ? bright[i] : 0;
        }
        float[] Level(int r)
        {
            Blur(there, r, across, mask);
            var level = Blur(z, r, across, new float[n]);
            for (var i = 0; i < n; i++) if (there[i] > 0) level[i] /= mask[i];
            return level;
        }
        var (near, wide) = (Level(Dense / 2), Level(Dense * 3));
        var halo = Blur(flame, Dense, across, new float[n]);
        var (red, green, blue, nx, ny) = (across, mask, flame, new float[n], new float[n]);
        const float SunX = (float)Relief.SunX, SunY = (float)Relief.SunY, SunZ = (float)Relief.SunZ;
        var step = (float)(2 / scale);
        var (cloud, drip, dust) = (new Noise.Walk[4], new Noise.Walk(), new Noise.Walk());
        for (var y = 0; y < gh; y++)
        {
            for (var x = 0; x < gw; x++)
            {
                var i = y * gw + x;
                if (there[i] == 0) continue;
                float At(int k, bool ok) => ok && there[k] > 0 ? z[k] : z[i] - 0.35f * step;
                var gx = (At(i + 1, x + 1 < gw) - At(i - 1, x > 0)) / step;
                var gy = (At(i + gw, y + 1 < gh) - At(i - gw, y > 0)) / step;
                (gx, gy) = (Math.Clamp(gx, -1.6f, 1.6f) * 0.8f, Math.Clamp(gy, -1.6f, 1.6f) * 0.8f);
                var len = MathF.Sqrt(gx * gx + gy * gy + 1);
                (nx[i], ny[i]) = (-gx / len, -gy / len);
                var kind = mat[i];
                if (kind is Metal.Lamp or Metal.Flare or Metal.Core or Metal.Glass)
                {
                    var hue = kind switch { Metal.Lamp => livery.Lamp, Metal.Flare => livery.Flare, Metal.Core => new Rgb(1f, 0.34f, 0.16f), _ => new Rgb(0.10f, 0.17f, 0.24f) };
                    var white = Math.Clamp(bright[i] - 1, 0, 1);
                    var c = hue.To(new Rgb(1, 1, 1), white) * Math.Min(1, 0.25f + 0.75f * bright[i]);
                    if (kind == Metal.Glass) c = hue.To(new Rgb(0.55f, 0.72f, 0.85f), Ease(0.5f, 1.0f, nx[i] * SunX + ny[i] * SunY + SunZ / len));
                    (red[i], green[i], blue[i]) = (c.R, c.G, c.B);
                    continue;
                }
                var (wx, wy) = (x / (double)Dense, y / (double)Dense);
                var mx = Math.Abs(wx - Width / 2.0) + (wx < Width / 2.0 ? 91 : 0);
                var mottle = (float)Noise.Fbm(mx * 0.16, wy * 0.16, seed, cloud) - 0.5f;
                var streak = (float)drip.At(mx * 1.1, wy * 0.07, seed + 5) - 0.5f;
                var grain = (float)dust.At(mx * 2.3, wy * 2.3, seed + 9) - 0.5f;
                var baseTone = kind switch
                {
                    Metal.Dark => livery.Dark,
                    Metal.Bright => livery.Steel.To(new Rgb(0.80f, 0.81f, 0.82f), 0.5f),
                    Metal.Deck => livery.Dark.To(livery.Steel, 0.35f),
                    Metal.Void => new Rgb(0.03f, 0.032f, 0.04f),
                    _ => livery.Steel,
                };
                var body = baseTone * (tone[i] * (1 + livery.Mottle * mottle + livery.Streak * streak + 0.10f * grain));
                var stain = livery.Stained * Ease(0.02f, 0.3f, mottle + 0.7f * streak) * (kind == Metal.Void ? 0 : 1);
                body = body.To(livery.Stain * tone[i], stain);
                var rise = (z[i] - near[i]) / u;
                var worn = livery.Wear * Ease(0.05f, 0.34f, rise) * (kind == Metal.Void ? 0 : 1);
                if (paint[i] > 0)
                {
                    var chip = Ease(0.02f, 0.10f, mottle + 0.35f * grain + 0.8f * worn - 0.12f);
                    body = body.To(livery.Paint * (tone[i] * (1 + 0.35f * mottle + 0.25f * streak)), paint[i] * (1 - 0.85f * chip));
                }
                body = body.To(new Rgb(0.70f, 0.71f, 0.72f), 0.42f * worn);
                if (heat[i] > 0)
                {
                    var h = heat[i];
                    var burnt = h < 0.5f ? new Rgb(0.46f, 0.34f, 0.22f) : new Rgb(0.46f, 0.34f, 0.22f).To(new Rgb(0.24f, 0.27f, 0.42f), (h - 0.5f) * 2);
                    body = body.To(burnt, Math.Min(0.7f, h) * (0.8f + 0.6f * mottle));
                }
                var crease = Math.Clamp((near[i] - z[i]) / u * 0.9f, 0, 0.55f);
                var shut = Math.Clamp((wide[i] - z[i]) / (6 * u) * 0.8f, 0, 0.5f);
                body = body.To(new Rgb(0.09f, 0.075f, 0.06f), 0.5f * crease);
                var lit = nx[i] * SunX + ny[i] * SunY + SunZ / len;
                var sun = Math.Clamp(1 + Refine.Gain * (lit - SunZ), Refine.Darkest, Refine.Brightest);
                var k = sun * (1 - crease) * (1 - shut);
                k += livery.Gloss * Ease(0.75f, 1f, lit);
                var g = halo[i] * 1.1f;
                var glow = livery.Lamp.To(livery.Flare, 0.5f) * Math.Min(0.6f, g);
                (red[i], green[i], blue[i]) = (body.R * k + glow.R * 0.6f, body.G * k + glow.G * 0.6f, body.B * k + glow.B * 0.6f);
            }
        }
        return Shrink(there, red, green, blue, nx, ny);
    }

    (byte[], byte[], byte[]) Shrink(float[] there, float[] red, float[] green, float[] blue, float[] nx, float[] ny)
    {
        const int K = Refine.Fineness;
        var (fw, fh) = (Width * K, Height * K);
        var (color, facing, sprite) = (new byte[fw * fh * 4], new byte[fw * fh * 2], new byte[Width * Height * 4]);
        static byte Tone(float v) => (byte)Math.Clamp(v * 255 + 0.5f, 0, 255);
        static byte Signed(float v) => (byte)Math.Clamp(MathF.Round(127.5f + 127.5f * v), 0, 255);
        for (var y = 0; y < fh; y++)
        {
            for (var x = 0; x < fw; x++)
            {
                float a = 0, r = 0, g = 0, b = 0, p = 0, q = 0;
                for (var j = 0; j < Extra; j++)
                {
                    for (var i = 0; i < Extra; i++)
                    {
                        var k = (y * Extra + j) * gw + x * Extra + i;
                        if (there[k] == 0) continue;
                        (a, r, g, b, p, q) = (a + 1, r + red[k], g + green[k], b + blue[k], p + nx[k], q + ny[k]);
                    }
                }
                var at = y * fw + x;
                if (a == 0)
                {
                    (facing[at * 2], facing[at * 2 + 1]) = (Signed(0), Signed(0));
                    continue;
                }
                (color[at * 4], color[at * 4 + 1], color[at * 4 + 2], color[at * 4 + 3]) = (Tone(r / a), Tone(g / a), Tone(b / a), Tone(a / (Extra * Extra)));
                (facing[at * 2], facing[at * 2 + 1]) = (Signed(p / a), Signed(q / a));
            }
        }
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                int a = 0, r = 0, g = 0, b = 0;
                for (var j = 0; j < K; j++)
                {
                    for (var i = 0; i < K; i++)
                    {
                        var k = ((y * K + j) * fw + x * K + i) * 4;
                        (r, g, b, a) = (r + color[k] * color[k + 3], g + color[k + 1] * color[k + 3], b + color[k + 2] * color[k + 3], a + color[k + 3]);
                    }
                }
                if (a < 128 * K * K) continue;
                var at = (y * Width + x) * 4;
                (sprite[at], sprite[at + 1], sprite[at + 2], sprite[at + 3]) = ((byte)(r / a), (byte)(g / a), (byte)(b / a), 255);
            }
        }
        return (sprite, color, facing);
    }
}
