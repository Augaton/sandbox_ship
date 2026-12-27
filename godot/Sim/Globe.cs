// The planet of the battles' sky, of the campaign's map and of the menus: its ground, its seas, its
// ice and its clouds laid out flat, by longitude and latitude, made once as the game loads. The view
// wraps it round a ball lit from the sun (Game/scripts/Render/Planet.cs). Not in the web version. Pure
// code, so that it is tested, though only the view uses it.
namespace SandboxShip.Sim;

public static class Globe
{
    public const int Width = 1024, Height = 512;

    /// <summary>The ground's tones by how high it lies, from the abyss to the peaks: sea under 0.5, land over it.</summary>
    static readonly (double At, double R, double G, double B)[] Sea = [(0, 6, 20, 46), (0.3, 9, 38, 78), (0.44, 16, 66, 108), (0.5, 46, 118, 138)];
    static readonly (double At, double R, double G, double B)[] Wet = [(0.5, 66, 92, 50), (0.6, 44, 78, 40), (0.75, 78, 84, 54), (0.9, 128, 120, 106), (1, 222, 224, 226)];
    static readonly (double At, double R, double G, double B)[] Dry = [(0.5, 158, 138, 94), (0.62, 172, 134, 84), (0.78, 138, 98, 64), (0.92, 132, 116, 102), (1, 218, 216, 214)];

    /// <summary>
    /// RGBA8 row by row, from the north pole down, its left edge joining its right one: the ground's
    /// color, and in the alpha how thick the clouds are over it.
    /// </summary>
    public static byte[] Map()
    {
        var map = new byte[Width * Height * 4];
        Parallel.For(0, Height, v =>
        {
            var lat = ((v + 0.5) / Height - 0.5) * Math.PI;
            var (up, round) = (Math.Sin(lat), Math.Cos(lat));
            for (var u = 0; u < Width; u++)
            {
                var lon = (u + 0.5) / Width * Math.Tau;
                var (x, y, z) = (Math.Cos(lon) * round, up, Math.Sin(lon) * round);
                var (r, g, b) = Ground(x, y, z);
                var i = (v * Width + u) * 4;
                (map[i], map[i + 1], map[i + 2], map[i + 3]) = (Byte(r), Byte(g), Byte(b), Byte(255 * Clouds(x, y, z)));
            }
        });
        return map;
    }

    static (double R, double G, double B) Ground(double x, double y, double z)
    {
        // Coasts bent by a slower noise: bays and peninsulas rather than blobs.
        var bend = (Fbm(x * 1.7, y * 1.7, z * 1.7, 3, 11) - 0.5) * 1.1;
        var high = Fbm(x * 1.35 + bend, y * 1.35 + bend * 0.6, z * 1.35 - bend, 7, 23);
        // Stretched round the sea's level: a third of land or so, its peaks near 1.
        high = Math.Clamp(0.5 + (high - 0.535) * 2.6, 0, 1);
        var cold = Math.Abs(y) + (Fbm(x * 4, y * 4, z * 4, 4, 41) - 0.5) * 0.28;
        var ice = Step(0.84, 0.9, cold);
        (double R, double G, double B) c;
        if (high < 0.5) c = Tone(Sea, high);
        else
        {
            // Deserts under the tropics' dry air, forests at the equator and where it is temperate.
            var dry = Step(0.42, 0.62, Fbm(x * 2.3 + 7, y * 2.3, z * 2.3, 4, 59) + 0.32 * Math.Exp(-Math.Pow((Math.Abs(y) - 0.38) / 0.16, 2)) - 0.12);
            c = Mix(Tone(Wet, high), Tone(Dry, high), dry);
            var grain = 0.86 + 0.28 * Fbm(x * 21, y * 21, z * 21, 3, 71);
            c = (c.R * grain, c.G * grain, c.B * grain);
            // Tundra, then snow sooner than on the sea.
            c = Mix(c, (126, 122, 104), Step(0.6, 0.76, cold) * 0.7);
            ice = Math.Max(ice, Step(0.74, 0.82, cold));
        }
        return Mix(c, (228, 236, 242), ice);
    }

    static double Clouds(double x, double y, double z)
    {
        // Fronts drawn out along the parallels, and rolled up by a slower noise.
        var roll = (Fbm(x * 2, y * 2, z * 2, 3, 83) - 0.5) * 1.6;
        var thick = Fbm(x * 2.4 + roll, y * 5.2 + roll * 0.7, z * 2.4 - roll, 6, 97);
        return Step(0.5, 0.74, thick) * 0.96;
    }

    static (double, double, double) Tone((double At, double R, double G, double B)[] ramp, double v)
    {
        var i = 1;
        while (i < ramp.Length - 1 && ramp[i].At < v) i++;
        var (a, b) = (ramp[i - 1], ramp[i]);
        return Mix((a.R, a.G, a.B), (b.R, b.G, b.B), Math.Clamp((v - a.At) / (b.At - a.At), 0, 1));
    }

    static (double, double, double) Mix((double R, double G, double B) a, (double R, double G, double B) b, double k) =>
        (a.R + (b.R - a.R) * k, a.G + (b.G - a.G) * k, a.B + (b.B - a.B) * k);

    static double Step(double from, double to, double v)
    {
        var t = Math.Clamp((v - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static byte Byte(double v) => (byte)Math.Clamp(Math.Round(v), 0, 255);

    /// <summary>Noise in space rather than on the map, so that nothing pinches at the poles nor breaks where the map closes.</summary>
    static double Fbm(double x, double y, double z, int octaves, int seed)
    {
        double v = 0, a = 0.5, sum = 0;
        for (var i = 0; i < octaves; i++)
        {
            // Two planes of the flat noise blended along the third way.
            var k = (int)Math.Floor(z);
            var f = z - k;
            f = f * f * (3 - 2 * f);
            v += a * (Noise.At(x, y, seed + i * 101 + k * 7919) * (1 - f) + Noise.At(x, y, seed + i * 101 + (k + 1) * 7919) * f);
            sum += a;
            (x, y, z, a) = (x * 2.03 + 17, y * 2.03 + 17, z * 2.03 + 17, a * 0.5);
        }
        return v / sum;
    }
}
