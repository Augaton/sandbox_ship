namespace SandboxShip.Sim;

public static class Plates
{
    public const int Side = 512, PerPixel = 8;

    readonly record struct Plate(int X, int Y, int W, int H);

    public static byte[] Build(int seed)
    {
        var random = new Random(seed);
        var height = new float[Side * Side];
        var tone = new float[Side * Side];
        foreach (var p in Cut(random)) Draw(p, random, height, tone);
        var rgba = new byte[Side * Side * 4];
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                float At(int u, int v) => height[(v + Side) % Side * Side + (u + Side) % Side];
                var i = (y * Side + x) * 4;
                rgba[i] = Signed((At(x - 1, y) - At(x + 1, y)) * 0.5f);
                rgba[i + 1] = Signed((At(x, y - 1) - At(x, y + 1)) * 0.5f);
                rgba[i + 2] = Signed(tone[y * Side + x]);
                rgba[i + 3] = 255;
            }
        }
        return rgba;
    }

    static List<Plate> Cut(Random random)
    {
        var plates = new List<Plate>();
        var left = new Stack<Plate>();
        left.Push(new Plate(0, 0, Side, Side));
        while (left.TryPop(out var p))
        {
            var most = 34 + random.Next(56);
            if (p.W <= most && p.H <= most * 3 / 2)
            {
                plates.Add(p);
                continue;
            }
            var share = 0.32 + 0.36 * random.NextDouble();
            if (p.W * 3 > p.H * 2)
            {
                var w = (int)(p.W * share);
                left.Push(p with { W = w });
                left.Push(p with { X = p.X + w, W = p.W - w });
            }
            else
            {
                var h = (int)(p.H * share);
                left.Push(p with { H = h });
                left.Push(p with { Y = p.Y + h, H = p.H - h });
            }
        }
        return plates;
    }

    static void Draw(Plate p, Random random, float[] height, float[] tone)
    {
        var shade = (float)(random.NextDouble() - 0.5) * 0.36f;
        var lift = (float)random.NextDouble() * 0.5f;
        var kind = Math.Min(p.W, p.H) < 18 ? 0 : random.Next(9);
        var streak = random.Next(1000);
        for (var y = 0; y < p.H; y++)
        {
            for (var x = 0; x < p.W; x++)
            {
                var i = (p.Y + y) * Side + p.X + x;
                var (u, v) = (Math.Min(x, p.W - 1 - x), Math.Min(y, p.H - 1 - y));
                var edge = Math.Min(u, v);
                var h = edge == 0 ? -0.9f : lift + Math.Min(edge, 3) * 0.22f;
                var t = edge == 0 ? -0.75f : shade + (edge == 1 ? 0.14f : 0);
                if (kind >= 5 && edge > 3 && Rivet(u, v, p) is > 0 and var rivet) (h, t) = (h + rivet, t + 0.12f * rivet);
                if (kind is 1 or 2 && edge > 5)
                {
                    var slat = (kind == 1 ? y : x) % 5;
                    if (slat < 2) (h, t) = (h - 0.9f, t - 0.5f);
                }
                if (kind == 3 && edge is 6 or 7) (h, t) = (h - 0.7f, t - 0.35f);
                if (kind == 4 && edge > 5)
                {
                    var r = MathF.Sqrt((x - p.W / 2f) * (x - p.W / 2f) + (y - p.H / 2f) * (y - p.H / 2f));
                    var wide = Math.Min(p.W, p.H) / 2f - 6;
                    if (Math.Abs(r - wide) < 1.2f) (h, t) = (h - 0.7f, t - 0.4f);
                    else if (r < wide) h += 0.5f;
                }
                t += ((float)Noise.At((p.X + x) * 0.045, (p.Y + y) * 0.35, streak) - 0.5f) * 0.3f + ((float)Noise.At((p.X + x) * 0.5, (p.Y + y) * 0.5, streak) - 0.5f) * 0.16f;
                (height[i], tone[i]) = (h, t);
            }
        }
    }

    static float Rivet(int u, int v, Plate p)
    {
        var (du, dv) = (u == Math.Min(u, v) ? u - 6 : (u - 6) % 9, u == Math.Min(u, v) ? (v - 6) % 9 : v - 6);
        return Math.Max(p.W, p.H) < 24 || Math.Abs(du) > 1 || Math.Abs(dv) > 1 ? 0 : du == 0 || dv == 0 ? 0.8f : 0.4f;
    }

    static byte Signed(float v) => (byte)Math.Clamp(127.5f + 127.5f * v + 0.5f, 0, 255);
}
