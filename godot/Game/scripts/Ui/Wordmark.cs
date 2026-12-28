using Godot;
using SandboxShip.Core;
using SandboxShip.Render;

namespace SandboxShip.Ui;

public partial class Wordmark : TextureRect
{
    const float Tall = 10, Weight = 1.75f, Gap = 2.1f, Space = 5.4f, Margin = 3, Reach = 3;
    const int Texels = 12;

    readonly record struct Letter(float Wide, bool Closed, Vector2[][] Strokes);

    static Vector2[] Path(params float[] v) => [.. Enumerable.Range(0, v.Length / 2).Select(i => new Vector2(v[2 * i], v[2 * i + 1]))];

    static readonly Dictionary<char, Letter> letters = new()
    {
        ['S'] = new(8, false, [Path(9, 0, 1.6f, 0, 0, 1.6f, 0, 3.4f, 1.6f, 5, 6.4f, 5, 8, 6.6f, 8, 8.4f, 6.4f, 10, -1, 10)]),
        ['A'] = new(9.4f, false, [Path(-0.8f, 12, 4, 0, 5.4f, 0, 10.2f, 12), Path(3.2f, 7.2f, 6.2f, 7.2f)]),
        ['N'] = new(8, false, [Path(0, 12, 0, -2), Path(8, 12, 8, -2), Path(-1.2f, -1.5f, 9.2f, 11.5f)]),
        ['D'] = new(8, true, [Path(0, 0, 5.8f, 0, 8, 2.2f, 8, 7.8f, 5.8f, 10, 0, 10)]),
        ['B'] = new(8, true, [Path(0, 0, 5.8f, 0, 7.4f, 1.6f, 7.4f, 3.4f, 5.8f, 5, 0, 5), Path(0, 5, 6.2f, 5, 8, 6.8f, 8, 8.2f, 6.2f, 10, 0, 10)]),
        ['O'] = new(8.4f, true, [Path(2.2f, 0, 6.2f, 0, 8.4f, 2.2f, 8.4f, 7.8f, 6.2f, 10, 2.2f, 10, 0, 7.8f, 0, 2.2f)]),
        ['X'] = new(8.4f, false, [Path(-0.84f, -1, 9.24f, 11), Path(9.24f, -1, -0.84f, 11)]),
        ['H'] = new(8, false, [Path(0, -2, 0, 12), Path(8, -2, 8, 12), Path(0, 5, 8, 5)]),
        ['I'] = new(0, false, [Path(0, -2, 0, 12)]),
        ['P'] = new(8, false, [Path(0, 12, 0, 0, 6.2f, 0, 8, 1.8f, 8, 4.4f, 6.2f, 6.2f, 0, 6.2f)]),
        ['U'] = new(8, false, [Path(0, -2, 0, 8, 2, 10, 6, 10, 8, 8, 8, -2)]),
        ['G'] = new(8, false, [Path(9, 0, 2, 0, 0, 2, 0, 8, 2, 10, 8, 10, 8, 5.2f, 4.4f, 5.2f)]),
        ['T'] = new(8, false, [Path(-0.9f, 0, 8.9f, 0), Path(4, 0, 4, 12)]),
    };

    static readonly Dictionary<string, (ImageTexture Field, Vector2 Units)> fields = [];

    static (ImageTexture Field, Vector2 Units) FieldOf(string text)
    {
        if (fields.TryGetValue(text, out var made)) return made;
        var shapes = new List<(float From, float To, Vector2[][] Rings)>();
        var clip = Weight / 2;
        var x = Margin + clip;
        foreach (var ch in text)
        {
            if (ch == ' ')
            {
                x += Space;
                continue;
            }
            var l = letters[ch];
            var at = new Vector2(x, Margin + clip);
            Vector2[] box = [new(-clip, -clip), new(l.Wide + clip, -clip), new(l.Wide + clip, Tall + clip), new(-clip, Tall + clip)];
            foreach (var stroke in l.Strokes)
            {
                var outline = Geometry2D.OffsetPolyline(stroke, clip, Geometry2D.PolyJoinType.Miter, l.Closed ? Geometry2D.PolyEndType.Joined : Geometry2D.PolyEndType.Butt);
                List<Vector2[]> rings = [];
                foreach (var ring in outline) rings.AddRange(Geometry2D.IntersectPolygons(ring, box));
                shapes.Add((at.X - clip - Reach, at.X + l.Wide + clip + Reach, [.. rings.Select(r => r.Select(p => p + at).ToArray())]));
            }
            x += l.Wide + Weight + Gap;
        }
        var units = new Vector2(x - Gap - clip + Margin, Tall + Weight + 2 * Margin);
        int w = (int)MathF.Ceiling(units.X * Texels), h = (int)MathF.Ceiling(units.Y * Texels);
        var bytes = new byte[w * h * 2];
        Parallel.For(0, h, row =>
        {
            for (var col = 0; col < w; col++)
            {
                var p = new Vector2((col + 0.5f) / Texels, (row + 0.5f) / Texels);
                var best = -Reach;
                foreach (var (from, to, rings) in shapes)
                {
                    if (p.X >= from && p.X <= to) best = MathF.Max(best, Depth(p, rings));
                }
                BitConverter.TryWriteBytes(bytes.AsSpan((row * w + col) * 2, 2), (Half)best);
            }
        });
        using var img = Image.CreateFromData(w, h, false, Image.Format.Rh, bytes);
        return fields[text] = (ImageTexture.CreateFromImage(img), units);
    }

    static float Depth(Vector2 p, Vector2[][] rings)
    {
        var near = float.MaxValue;
        var inside = false;
        foreach (var ring in rings)
        {
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                Vector2 a = ring[j], b = ring[i], ab = b - a;
                var t = Math.Clamp((p - a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-9f), 0, 1);
                near = MathF.Min(near, (a + ab * t - p).LengthSquared());
                if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
            }
        }
        var d = MathF.Sqrt(near);
        return inside ? d : -MathF.Min(d, Reach);
    }

    const string Code = """
        shader_type canvas_item;
        uniform vec2 units;
        uniform float shown = 1.0;
        uniform float shine = -1.0;
        uniform float halo = 0.0;
        uniform vec3 amber : source_color;
        varying float tint;
        void vertex() { tint = COLOR.a; }
        void fragment() {
            vec2 at = UV * units;
            float d = texture(TEXTURE, UV).r;
            vec2 e = vec2(0.09, 0.0) / units;
            vec2 slope = vec2(texture(TEXTURE, UV + e.xy * vec2(1.0, 0.0)).r - texture(TEXTURE, UV - e.xy * vec2(1.0, 0.0)).r,
                texture(TEXTURE, UV + vec2(0.0, 0.09 / units.y)).r - texture(TEXTURE, UV - vec2(0.0, 0.09 / units.y)).r) / 0.18;
            float px = max(fwidth(at.y), 0.0001);
            float body = smoothstep(-0.5 * px, 0.5 * px, d);
            float y = clamp((at.y - 3.0) / 11.75, 0.0, 1.0);
            vec3 steel = mix(vec3(0.97, 0.98, 1.0), vec3(0.56, 0.62, 0.72), smoothstep(0.0, 0.62, y));
            steel = mix(steel, vec3(0.86, 0.88, 0.92), smoothstep(0.6, 0.64, y) * (1.0 - smoothstep(0.64, 1.0, y)));
            float bevel = 1.0 - smoothstep(0.16, 0.34, d);
            float lit = dot(slope, vec2(0.35, 0.94));
            vec3 c = steel;
            c = mix(c, lit > 0.0 ? mix(c, vec3(1.0), 0.85 * lit) : mix(c, amber * 1.05, -0.95 * lit), bevel);
            float gleam = exp(-pow((at.x / units.x + (y - 0.5) * 0.06 - shine) * 16.0, 2.0));
            c += gleam * vec3(1.0, 0.86, 0.62) * (0.45 + 0.55 * bevel);
            float way = abs(UV.x - 0.5) * 2.0;
            float open = smoothstep(way - 0.18, way + 0.02, shown * 1.22 - 0.02) * step(0.001, shown);
            float glow = halo * exp(min(d, 0.0) * 1.5) * smoothstep(-3.0, -1.4, d) * (1.0 - body);
            float shade = 0.55 * smoothstep(-1.1, 0.0, d) * (1.0 - body);
            float edge = smoothstep(0.0, 0.5, open) * (1.0 - smoothstep(0.5, 1.0, open));
            c += edge * vec3(1.0, 0.75, 0.4) * 0.8;
            float a = max(max(body, shade), glow);
            vec3 under = mix(vec3(0.02, 0.025, 0.04), amber, glow / max(glow + shade, 0.0001));
            COLOR = vec4(mix(under, c, body), a * open * tint);
        }
        """;

    static Shader? shader;
    readonly ShaderMaterial look;
    readonly Vector2 units;

    public Wordmark() : this("SANDBOX SHIP") { }

    public Wordmark(string text)
    {
        (Texture, units) = FieldOf(text);
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.Scale;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Linear;
        AccessibilityName = text;
        look = new ShaderMaterial { Shader = shader ??= new Shader { Code = Code } };
        look.SetShaderParameter("units", units);
        look.SetShaderParameter("amber", Palette.Accent);
        Material = look;
    }

    public float Aspect => units.X / units.Y;

    public float InkLeft(float width) => width * Margin / units.X;

    public Wordmark Sized(float width)
    {
        CustomMinimumSize = new Vector2(width, width / Aspect);
        Size = CustomMinimumSize;
        return this;
    }

    public float Shown
    {
        get;
        set
        {
            field = value;
            look.SetShaderParameter("shown", value);
        }
    } = 1;
    public float Shine { set => look.SetShaderParameter("shine", value); }
    public float Halo
    {
        get;
        set
        {
            field = value;
            look.SetShaderParameter("halo", value);
        }
    }
}
