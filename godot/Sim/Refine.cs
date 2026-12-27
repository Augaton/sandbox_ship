// A hull's pixel art made smooth: its sprite drawn again `Fineness` times finer, its contours
// curves rather than stairs, its black lines grooves between plates, its flat tones gradients, and
// lit from the sun pixel by pixel. Every ship, part and building goes through it once as the game
// loads (Game/scripts/Render/Assets.cs), the packs' as well as the forge's, so that nobody has to
// draw them twice. Not in the web version. Pure code, so that it is tested, though only the view
// uses it.
using System.Numerics;

namespace SandboxShip.Sim;

public static class Refine
{
    /// <summary>Fine pixels per pixel of the sprite, each way.</summary>
    public const int Fineness = 2;

    /// <summary>
    /// How strongly the sun lights a plate that faces it, against one lying flat, and how dark or
    /// bright it may make it. The shader (Plating) undoes this light by the same rule before it lights
    /// the hull as it lies.
    /// </summary>
    public const float Gain = 0.95f, Darkest = 0.35f, Brightest = 1.7f;

    /// <summary>How far round it a fine pixel looks for its color, in fine pixels, and how sharply.</summary>
    const int Reach = 3;
    const double Sharpness = 1.2;
    /// <summary>How much the contour of a thick part is evened out, in pixels: long shallow stairs need it wide. Thin parts, which it would eat, keep a tight one.</summary>
    const double Even = 1.25, Tight = 0.6;
    /// <summary>How deep from its edge a hull is rounded, at most, in pixels; a small one by a share of its size.</summary>
    const double Round = 9, RoundShare = 0.2;
    /// <summary>What is darker than this is a line, not a plate.</summary>
    const double Line = 0.05;

    /// <summary>
    /// An RGBA8 sprite `w`×`h` drawn finer, and the way each of its pixels faces: two bytes, across and
    /// down, as in Relief.Build. A sprite drawn `lit` from the sun already shows half of the light this
    /// one adds. The black outline round the sprite goes: the fine drawing stops a pixel short of it.
    /// </summary>
    public static (byte[] Color, byte[] Facing) Build(ReadOnlySpan<byte> rgba, int w, int h, bool lit, int seed)
    {
        const int K = Fineness;
        var color = new byte[w * h * K * K * 4];
        var facing = new byte[w * h * K * K * 2];
        Array.Fill(facing, Signed(0));
        // Pack sprites leave a lot of empty room round the ship: only what is drawn is worked on.
        var (x0, y0, x1, y1) = (w, h, -1, -1);
        for (var i = 0; i < w * h; i++)
        {
            if (rgba[i * 4 + 3] <= 64) continue;
            (x0, x1, y0, y1) = (Math.Min(x0, i % w), Math.Max(x1, i % w), Math.Min(y0, i / w), Math.Max(y1, i / w));
        }
        if (x1 < 0) return (color, facing);
        var (bw, bh) = (x1 - x0 + 1, y1 - y0 + 1);
        var part = new byte[bw * bh * 4];
        for (var y = 0; y < bh; y++) rgba.Slice(((y0 + y) * w + x0) * 4, bw * 4).CopyTo(part.AsSpan(y * bw * 4));
        var (fine, faces) = Drawn(part, bw, bh, lit, seed);
        for (var y = 0; y < bh * K; y++)
        {
            var (from, to) = (y * bw * K, ((y0 * K + y) * w + x0) * K);
            fine.AsSpan(from * 4, bw * K * 4).CopyTo(color.AsSpan(to * 4));
            faces.AsSpan(from * 2, bw * K * 2).CopyTo(facing.AsSpan(to * 2));
        }
        return (color, facing);
    }

    /// <summary>Build, for a sprite cut to what it draws.</summary>
    static (byte[] Color, byte[] Facing) Drawn(ReadOnlySpan<byte> rgba, int w, int h, bool lit, int seed)
    {
        const int K = Fineness;
        var (fw, fh) = (w * K, h * K);
        var fn = fw * fh;
        var color = new byte[fn * 4];
        var facing = new byte[fn * 2];
        Array.Fill(facing, Signed(0));
        var (solid, groove, tone, far) = Plates(rgba, w, h);

        var from = Slant(tone, w, h);
        var (red, green, blue) = Spread(tone, far, from, fw, fh);
        var cover = Contour(solid, w, h);
        var inside = new float[fn];
        for (var i = 0; i < fn; i++)
        {
            // Half covered is the edge; the ramp round it is about a fine pixel wide.
            cover[i] = Math.Clamp((cover[i] - 0.5f) * 1.1f * K + 0.5f, 0, 1);
            if (cover[i] > 0.02f) inside[i] = 1;
        }

        // The tones of one material run into each other; what stands out from what is round it stays.
        var around = Blur(inside, fw, fh, 0.75 * K);
        float[] Soft(float[] c)
        {
            var held = new float[fn];
            for (var i = 0; i < fn; i++) held[i] = c[i] * inside[i];
            return Blur(held, fw, fh, 0.75 * K);
        }
        var (softRed, softGreen, softBlue) = (Soft(red), Soft(green), Soft(blue));
        var glow = new float[fn];
        var luma = new float[fn];
        var (glowRed, glowGreen, glowBlue) = (new float[fn], new float[fn], new float[fn]);
        for (var i = 0; i < fn; i++)
        {
            if (inside[i] == 0) continue;
            var (r, g, b) = (red[i], green[i], blue[i]);
            // Lights and engines: bright and colored, or next to white.
            var (most, least) = (Math.Max(r, Math.Max(g, b)), Math.Min(r, Math.Min(g, b)));
            var shine = Math.Max(Ramp(most, 0.82f, 0.92f) * Ramp(most - least, 0.3f, 0.45f), Ramp(Luma(r, g, b), 0.8f, 0.9f));
            glow[i] = shine;
            (glowRed[i], glowGreen[i], glowBlue[i]) = (r * shine, g * shine, b * shine);
            var (sr, sg, sb) = (softRed[i] / around[i], softGreen[i] / around[i], softBlue[i] / around[i]);
            var apart = (r - sr) * (r - sr) + (g - sg) * (g - sg) + (b - sb) * (b - sb);
            var share = 0.7f * MathF.Exp(-apart / (2 * 0.13f * 0.13f));
            (r, g, b) = (r + (sr - r) * share, g + (sg - g) * share, b + (sb - b) * share);
            luma[i] = Luma(r, g, b);
            // Paint a little faded; lights keep their own color.
            var fade = 0.15f * (1 - shine);
            (red[i], green[i], blue[i]) = (r + (luma[i] - r) * fade, g + (luma[i] - g) * fade, b + (luma[i] - b) * fade);
        }

        // Its height: rounded from its edge, what is bright raised, its grooves sunk.
        var depth = Depth(inside, fw, fh);
        var round = (float)Math.Clamp(Math.Min(w, h) * RoundShare, 2, Round);
        var raised = Blur(luma, fw, fh, 0.35 * K);
        var lines = new float[fn];
        for (var i = 0; i < fn; i++) lines[i] = groove[from[i]] ? 1 : 0;
        var sunk = Blur(lines, fw, fh, 0.4 * K);
        var height = new float[fn];
        for (var i = 0; i < fn; i++)
        {
            if (inside[i] == 0) continue;
            var t = 1 - Math.Min(1, depth[i] / round);
            height[i] = round * 0.42f * MathF.Sqrt(1 - t * t) + raised[i] * (lit ? 1.7f : 2.1f) - sunk[i] * 0.6f;
        }
        Panels(red, green, blue, height, raised, depth, glow, fw, fh, seed);
        height = Blur(height, fw, fh, 0.22 * K);
        var (level, broad) = (Blur(height, fw, fh, 1.3 * K), Blur(height, fw, fh, 3.5 * K));
        (glowRed, glowGreen, glowBlue) = (Blur(glowRed, fw, fh, 1.3 * K), Blur(glowGreen, fw, fh, 1.3 * K), Blur(glowBlue, fw, fh, 1.3 * K));

        var gain = lit ? Gain / 2 : Gain;
        for (var i = 0; i < fn; i++)
        {
            if (inside[i] == 0) continue;
            var (x, y) = (i % fw, i / fw);
            // Past the sprite's sides, nothing: a contour there falls away as any other.
            var (left, right) = (x > 0 ? height[i - 1] : 0, x < fw - 1 ? height[i + 1] : 0);
            var (above, below) = (y > 0 ? height[i - fw] : 0, y < fh - 1 ? height[i + fw] : 0);
            // Lights are flat: the sun does not change them.
            var plain = 1 - glow[i];
            var (nx, ny) = ((left - right) * K / 2 * plain, (above - below) * K / 2 * plain);
            var len = MathF.Sqrt(nx * nx + ny * ny + 1);
            var shown = (nx * (float)Relief.SunX + ny * (float)Relief.SunY + (float)Relief.SunZ) / len;
            // Lit from the sun, darker where it lies lower than what is round it.
            var light = Math.Clamp(1 + gain * (shown - (float)Relief.SunZ), Darkest, Brightest) * Math.Clamp(1 - (level[i] - height[i]) * 0.42f - Math.Max(0, broad[i] - height[i]) * 0.1f, 0.42f, 1.14f);
            var worn = Ramp(height[i] - level[i], 0.1f, 0.42f) * Ramp((float)Noise.At(Math.Abs(x - (fw - 1) / 2.0) * 0.45 / K, y * 0.45 / K, seed + 7), 0.45f, 0.62f) * 0.4f * plain;
            var bare = 0.16f + 0.75f * Luma(red[i], green[i], blue[i]);
            (red[i], green[i], blue[i]) = (red[i] + (bare - red[i]) * worn, green[i] + (bare - green[i]) * worn, blue[i] + (bare * 1.04f - blue[i]) * worn);
            light = light * plain + 1.05f * glow[i];
            color[i * 4] = Byte(red[i] * light + 0.4f * glowRed[i]);
            color[i * 4 + 1] = Byte(green[i] * light + 0.4f * glowGreen[i]);
            color[i * 4 + 2] = Byte(blue[i] * light + 0.4f * glowBlue[i]);
            color[i * 4 + 3] = Byte(cover[i]);
            facing[i * 2] = Signed(nx / len);
            facing[i * 2 + 1] = Signed(ny / len);
        }
        return (color, facing);
    }

    /// <summary>
    /// The sprite without its black lines: what is plating, which of it are grooves (the lines
    /// within), the color of every pixel, 0xRRGGBB, taken from the nearest plate where there is
    /// none, and how far that plate was.
    /// </summary>
    static (bool[] Solid, bool[] Groove, int[] Tone, int[] Far) Plates(ReadOnlySpan<byte> rgba, int w, int h)
    {
        var n = w * h;
        var drawn = new bool[n];
        var solid = new bool[n];
        var groove = new bool[n];
        var tone = new int[n];
        var far = new int[n];
        for (var i = 0; i < n; i++) drawn[i] = rgba[i * 4 + 3] > 64;
        for (var i = 0; i < n; i++)
        {
            tone[i] = rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2];
            far[i] = int.MaxValue;
            if (!drawn[i]) continue;
            groove[i] = Luma(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]) < Line * 255;
            solid[i] = !groove[i] || !Beside(drawn, w, h, i);
            groove[i] &= solid[i];
        }
        // All of it as dark as a line: it is left as it is.
        if (!solid.Contains(true)) (solid, groove) = (drawn, new bool[n]);
        var queue = new Queue<int>();
        for (var i = 0; i < n; i++)
        {
            if (!solid[i] || groove[i]) continue;
            far[i] = 0;
            queue.Enqueue(i);
        }
        while (queue.TryDequeue(out var i))
        {
            void Reach(int j)
            {
                if (j < 0 || j >= n || far[j] != int.MaxValue) return;
                (far[j], tone[j]) = (far[i] + 1, tone[i]);
                queue.Enqueue(j);
            }
            if (i % w > 0) Reach(i - 1);
            if (i % w < w - 1) Reach(i + 1);
            Reach(i - w);
            Reach(i + w);
        }
        for (var i = 0; i < n; i++)
        {
            if (groove[i]) tone[i] = (int)((tone[i] >> 16) * 0.52) << 16 | (int)((tone[i] >> 8 & 255) * 0.52) << 8 | (int)((tone[i] & 255) * 0.52);
        }
        return (solid, groove, tone, far);
    }

    /// <summary>Whether one of the eight pixels round it is off the sprite.</summary>
    static bool Beside(bool[] drawn, int w, int h, int i)
    {
        var (x, y) = (i % w, i / w);
        for (var v = y - 1; v <= y + 1; v++)
            for (var u = x - 1; u <= x + 1; u++)
                if (u < 0 || v < 0 || u >= w || v >= h || !drawn[v * w + u]) return true;
        return false;
    }

    static int[] Slant(int[] tone, int w, int h)
    {
        const int K = Fineness;
        var from = new int[w * h * K * K];
        bool Same(int a, int b) => Math.Abs((tone[a] >> 16) - (tone[b] >> 16)) + Math.Abs((tone[a] >> 8 & 255) - (tone[b] >> 8 & 255)) + Math.Abs((tone[a] & 255) - (tone[b] & 255)) < 20;
        for (var i = 0; i < w * h; i++)
        {
            var (x, y) = (i % w, i / w);
            var (up, down) = (y > 0 ? i - w : i, y < h - 1 ? i + w : i);
            var (left, right) = (x > 0 ? i - 1 : i, x < w - 1 ? i + 1 : i);
            var alone = (up == i || !Same(i, up)) && (down == i || !Same(i, down)) && (left == i || !Same(i, left)) && (right == i || !Same(i, right));
            var bent = !alone && !Same(up, down) && !Same(left, right);
            for (var p = 0; p < K * K; p++)
            {
                var (across, along) = (p % K * 2 < K ? left : right, p / K * 2 < K ? up : down);
                from[(y * K + p / K) * w * K + x * K + p % K] = bent && Same(across, along) ? along : i;
            }
        }
        return from;
    }

    /// <summary>
    /// The color of each fine pixel: of those round it, weighed by how near and how many they are,
    /// the most present wins nearly all, so that the line between two of them is a curve.
    /// </summary>
    static (float[] R, float[] G, float[] B) Spread(int[] tone, int[] far, int[] from, int fw, int fh)
    {
        const int K = Fineness, Side = 2 * Reach + 1;
        var (red, green, blue) = (new float[from.Length], new float[from.Length], new float[from.Length]);
        var known = new Dictionary<int, int>();
        var tones = new List<int>();
        var ids = new int[tone.Length];
        for (var i = 0; i < tone.Length; i++)
        {
            if (!known.TryGetValue(tone[i], out var id))
            {
                known[tone[i]] = id = tones.Count;
                tones.Add(tone[i]);
            }
            ids[i] = id;
        }
        var fine = new int[from.Length];
        for (var i = 0; i < fine.Length; i++) fine[i] = ids[from[i]];
        Span<float> weights = stackalloc float[Side * Side];
        for (var q = 0; q < Side * Side; q++)
        {
            var (dx, dy) = (q % Side - Reach, q / Side - Reach);
            weights[q] = (float)Math.Exp(-(dx * dx + dy * dy) / (2 * Sharpness * Sharpness));
        }
        var share = new float[tones.Count];
        Span<int> met = stackalloc int[Side * Side];
        for (var i = 0; i < fine.Length; i++)
        {
            var (x, y) = (i % fw, i / fw);
            if (far[y / K * (fw / K) + x / K] > 3) continue;
            var count = 0;
            for (var v = -Reach; v <= Reach; v++)
            {
                var row = Math.Clamp(y + v, 0, fh - 1) * fw;
                for (var u = -Reach; u <= Reach; u++)
                {
                    var id = fine[row + Math.Clamp(x + u, 0, fw - 1)];
                    if (share[id] == 0) met[count++] = id;
                    share[id] += weights[(v + Reach) * Side + u + Reach];
                }
            }
            float r = 0, g = 0, b = 0, sum = 0;
            for (var k = 0; k < count; k++)
            {
                var c = tones[met[k]];
                var s = share[met[k]];
                share[met[k]] = 0;
                s *= s;
                s *= s;
                sum += s;
                r += s * (c >> 16);
                g += s * (c >> 8 & 255);
                b += s * (c & 255);
            }
            (red[i], green[i], blue[i]) = (r / sum / 255, g / sum / 255, b / sum / 255);
        }
        return (red, green, blue);
    }

    /// <summary>How much of each fine pixel's surroundings the sprite covers; its contour is where it is a half.</summary>
    static float[] Contour(bool[] solid, int w, int h)
    {
        const int K = Fineness;
        var (fw, fh) = (w * K, h * K);
        // Thick: covered by some 3 × 3 square that is all plating.
        var thick = new bool[solid.Length];
        var thin = new bool[solid.Length];
        void Square(int i, bool[] into)
        {
            for (var v = Math.Max(0, i / w - 1); v <= Math.Min(h - 1, i / w + 1); v++)
                for (var u = Math.Max(0, i % w - 1); u <= Math.Min(w - 1, i % w + 1); u++) into[v * w + u] = true;
        }
        for (var i = 0; i < solid.Length; i++)
        {
            if (solid[i] && !Beside(solid, w, h, i)) Square(i, thick);
        }
        for (var i = 0; i < solid.Length; i++)
        {
            if (solid[i] && !thick[i]) Square(i, thin);
        }
        var wide = Blur(Finer(thick, w, h), fw, fh, Even * K);
        if (!thin.Contains(true)) return wide;
        var tight = Blur(Finer(solid, w, h), fw, fh, Tight * K);
        var near = Blur(Finer(thin, w, h), fw, fh, 0.5 * K);
        for (var i = 0; i < wide.Length; i++) wide[i] = Math.Max(wide[i], tight[i] * Math.Min(1, near[i] * 1.6f));
        return wide;
    }

    /// <summary>
    /// Plates and wear on the flat of the hull: strakes along it, the same on both sides, crossed by
    /// a few seams, each plate a shade of its own, and soot trailing aft.
    /// </summary>
    static void Panels(float[] red, float[] green, float[] blue, float[] height, float[] luma, float[] depth, float[] glow, int fw, int fh, int seed)
    {
        const int K = Fineness;
        var random = new Random(seed);
        var middle = (fw - 1) / 2.0;
        // Each strake: where it ends, out from the keel, and for each row its plate's shade and whether a seam crosses there.
        var strakes = new List<(double End, float[] Shade, bool[] Seam)>();
        for (var end = 0.0; end < middle + 1;)
        {
            end += (5 + 6 * random.NextDouble()) * K;
            var (shade, seam) = (new float[fh], new bool[fh]);
            var tint = (float)(random.NextDouble() * 2 - 1);
            var next = (int)(random.NextDouble() * 16 * K);
            for (var y = 0; y < fh; y++)
            {
                if (y == next)
                {
                    seam[y] = true;
                    tint = (float)(random.NextDouble() * 2 - 1);
                    next += (int)((9 + 17 * random.NextDouble()) * K);
                }
                shade[y] = tint;
            }
            strakes.Add((end, shade, seam));
        }
        for (var x = 1; x < fw - 1; x++)
        {
            var off = Math.Abs(x - middle);
            var s = strakes.FindIndex(p => off < p.End);
            var (end, shade, seam) = strakes[s];
            var start = s > 0 ? strakes[s - 1].End : 0;
            var edge = end - off <= 1;
            var plate = 0;
            for (var y = 1; y < fh - 1; y++)
            {
                if (seam[y]) plate = y;
                var i = y * fw + x;
                if (depth[i] <= 1.2f) continue;
                // Only where the sprite draws nothing of its own.
                var (dx, dy) = ((luma[i + 1] - luma[i - 1]) * K / 2, (luma[i + fw] - luma[i - fw]) * K / 2);
                var flat = Math.Max(0, 1 - MathF.Sqrt(dx * dx + dy * dy) / 0.08f) * Math.Min(1, depth[i] - 1.2f) * (1 - glow[i]);
                var line = (edge ? 0.8f : seam[y] ? 1f : 0) * flat;
                var (across, along) = (off - start, y - plate);
                var rivet = !edge && along % (3 * K) == K && (Math.Abs(across - 1.5) < 0.5 || Math.Abs(end - off - 2.5) < 0.5) ? flat : 0;
                var kind = (int)(Math.Abs(shade[y]) * 1000) % 5;
                var (wide, tall) = (across - 2 * K, along - 2 * K);
                var inside = kind < 2 && wide >= 0 && end - off > 2 * K && tall >= 0 && tall < 5 * K;
                var vent = inside && kind == 0 && tall % K == 0 ? flat : 0;
                var hatch = inside && kind == 1 && (wide < 1 || end - off - 2 * K <= 1 || tall < 1 || tall >= 5 * K - 1) ? flat * 0.7f : 0;
                var soot = Math.Max(0, (float)Noise.At(x * 0.5 / K, y * 0.12 / K, seed) - 0.45f) * 0.45f * (1 - glow[i]);
                var grain = ((float)Noise.At(x * 1.7 / K, y * 0.5 / K, seed + 3) - 0.5f) * 0.12f * (1 - glow[i]);
                var cut = Math.Max(line, Math.Max(vent, hatch));
                var tint = (1 + 0.12f * shade[y] * flat + grain - 0.3f * cut) * (1 - soot);
                height[i] += rivet * 0.22f - cut * 0.3f;
                (red[i], green[i], blue[i]) = (red[i] * tint, green[i] * tint, blue[i] * tint);
            }
        }
    }

    /// <summary>
    /// How far in from the contour each fine pixel lies, in pixels of the sprite: two sweeps from
    /// neighbour to neighbour, close enough for shading and far cheaper than the exact DistanceField,
    /// which also measures the outside.
    /// </summary>
    static float[] Depth(float[] inside, int w, int h)
    {
        const float Side = 1f / Fineness, Corner = 1.41421f / Fineness;
        var d = new float[inside.Length];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                if (inside[i] == 0) continue;
                // Past the sprite's sides, nothing: a pixel on its border is on the contour.
                d[i] = x == 0 || y == 0 || x == w - 1 || y == h - 1 ? Side / 2
                    : Math.Min(Math.Min(d[i - 1], d[i - w]) + Side, Math.Min(d[i - w - 1], d[i - w + 1]) + Corner);
            }
        }
        for (var y = h - 2; y > 0; y--)
        {
            for (var x = w - 2; x > 0; x--)
            {
                var i = y * w + x;
                d[i] = Math.Min(d[i], Math.Min(Math.Min(d[i + 1], d[i + w]) + Side, Math.Min(d[i + w + 1], d[i + w - 1]) + Corner));
            }
        }
        return d;
    }

    static float[] Finer(bool[] m, int w, int h)
    {
        const int K = Fineness;
        var to = new float[m.Length * K * K];
        for (var i = 0; i < to.Length; i++) to[i] = m[i / (w * K) / K * w + i % (w * K) / K] ? 1 : 0;
        return to;
    }

    /// <summary>A gaussian blur, `sigma` in fine pixels; past the sprite's sides, nothing.</summary>
    static float[] Blur(float[] m, int w, int h, double sigma)
    {
        var r = (int)Math.Ceiling(sigma * 2.6);
        var kernel = Enumerable.Range(-r, 2 * r + 1).Select(k => (float)Math.Exp(-k * k / (2 * sigma * sigma))).ToArray();
        var sum = kernel.Sum();
        var across = new float[m.Length];
        var both = new float[m.Length];
        for (var y = 0; y < h; y++)
        {
            for (var k = -r; k <= r; k++)
            {
                var len = w - Math.Abs(k);
                if (len > 0) Add(m.AsSpan(y * w + Math.Max(0, k), len), across.AsSpan(y * w + Math.Max(0, -k), len), kernel[k + r] / sum);
            }
        }
        for (var y = 0; y < h; y++)
        {
            for (var v = Math.Max(0, y - r); v <= Math.Min(h - 1, y + r); v++) Add(across.AsSpan(v * w, w), both.AsSpan(y * w, w), kernel[v - y + r] / sum);
        }
        return both;
    }

    /// <summary>Adds `k` times a row to another, as many pixels at a time as the processor takes.</summary>
    static void Add(ReadOnlySpan<float> from, Span<float> to, float k)
    {
        var i = 0;
        for (; i <= from.Length - Vector<float>.Count; i += Vector<float>.Count) (new Vector<float>(from[i..]) * k + new Vector<float>(to[i..])).CopyTo(to[i..]);
        for (; i < from.Length; i++) to[i] += from[i] * k;
    }

    static float Luma(float r, float g, float b) => r * 0.3f + g * 0.59f + b * 0.11f;

    static float Ramp(float v, float from, float to) => Math.Clamp((v - from) / (to - from), 0, 1);

    static byte Byte(float v) => (byte)Math.Clamp(v * 255 + 0.5f, 0, 255);

    static byte Signed(float v) => (byte)Math.Clamp(127.5f + 127.5f * v + 0.5f, 0, 255);
}
