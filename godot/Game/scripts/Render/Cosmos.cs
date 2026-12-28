using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public sealed record SkyPaint(Color Void, Color Deep, Color Body, Color Hot, Color Other, Color Star, float Density = 1, float Light = 0.76f);

public static class Cosmos
{
    public const int Tile = 1024;

    public static readonly SkyPaint Dawn = new(new("#04060e"), new("#14182c"), new("#5a3028"), new("#d9854a"), new("#1c4468"), new("#ffd9a0"));

    public static readonly Dictionary<BackdropPalette, SkyPaint> Paints = new()
    {
        [BackdropPalette.Origin] = new(new("#07050f"), new("#1d1636"), new("#4d2a6e"), new("#d070b8"), new("#23407e"), new("#ffd0f0")),
        [BackdropPalette.Night] = new(new("#03060f"), new("#0d1c3c"), new("#1f4a86"), new("#7cc4f0"), new("#3a2a72"), new("#bcd8ff")),
        [BackdropPalette.Ember] = new(new("#0a0506"), new("#2a1014"), new("#7a2a1c"), new("#ffa050"), new("#4a1c48"), new("#ffc080"), 0.85f, 0.5f),
        [BackdropPalette.Abyss] = new(new("#02090b"), new("#0a2428"), new("#17605c"), new("#7ae8c0"), new("#1c3f70"), new("#a0f0dc")),
        [BackdropPalette.Ash] = new(new("#07080b"), new("#171b22"), new("#3c4452"), new("#a8b0bc"), new("#33394c"), new("#dce4f0"), 0.85f),
        [BackdropPalette.Aubergine] = new(new("#090512"), new("#241234"), new("#6a2458"), new("#ff86a0"), new("#33307c"), new("#ffb0d0")),
    };

    public const string Noise = """
        uniform int seed = 1;
        float cell(ivec2 p, int per, int s) {
            p = ((p % per) + per) % per;
            uint n = uint(p.x) * 374761393u + uint(p.y) * 668265263u + uint(s) * 2246822519u;
            n = (n ^ (n >> 13u)) * 1274126177u;
            n ^= n >> 16u;
            return float(n & 0xffffffu) / 16777215.0;
        }
        float noise(vec2 p, int per, int s) {
            ivec2 i = ivec2(floor(p));
            vec2 f = fract(p);
            f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
            return mix(mix(cell(i, per, s), cell(i + ivec2(1, 0), per, s), f.x), mix(cell(i + ivec2(0, 1), per, s), cell(i + ivec2(1, 1), per, s), f.x), f.y);
        }
        float fbm(vec2 uv, int per, int octaves, int s) {
            float sum = 0.0, amp = 0.5, all = 0.0;
            for (int i = 0; i < octaves; i++) {
                sum += amp * noise(uv * float(per), per, s + i * 17);
                all += amp;
                amp *= 0.5;
                per *= 2;
            }
            return sum / all;
        }
        """;

    const string Dither = """
        uniform bool smooth_look = false;
        float bayer(vec2 at) {
            ivec2 p = ivec2(at) & ivec2(3);
            int m[16] = int[](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
            return (float(m[p.y * 4 + p.x]) + 0.5) / 16.0 - 0.5;
        }
        float steps(float v, float n, vec2 px) { return smooth_look ? v : floor(v * n + bayer(px) + 0.5) / n; }
        """;

    const string NebulaCode = $$"""
        shader_type canvas_item;
        render_mode blend_disabled, unshaded;
        uniform vec3 empty;
        uniform vec3 deep;
        uniform vec3 body;
        uniform vec3 hot;
        uniform vec3 other;
        uniform float density = 1.0;
        uniform float light = 0.7;
        uniform bool wisps = false;
        {{Noise}}
        {{Dither}}
        void fragment() {
            vec2 px = floor(UV * {{TileText}});
            vec2 uv = (px + 0.5) / {{TileText}};
            int s = seed * 101 + (wisps ? 5000 : 0);
            vec2 warp = vec2(fbm(uv, 3, 5, s), fbm(uv, 3, 5, s + 400)) - 0.5;
            vec2 far = vec2(fbm(uv + warp * 0.3, 4, 5, s + 800), fbm(uv + warp * 0.3, 4, 5, s + 1200)) - 0.5;
            float mass = smoothstep(0.34, 0.7, fbm(uv + warp * 0.35, 2, 4, s + 1600));
            float cloud = fbm(uv + far * 0.32, 4, 7, s + 2000);
            float thread = 1.0 - abs(2.0 * fbm(uv + far * 0.24, 5, 6, s + 2400) - 1.0);
            thread = pow(thread, 7.0);
            float dust = smoothstep(0.5, 0.72, fbm(uv + far * 0.4, 5, 6, s + 2800));
            float gas = clamp(mass * smoothstep(0.3, 0.85, cloud) * 0.95 + mass * thread * 0.35, 0.0, 1.0) * density;
            float grain = fbm(uv + far * 0.5, 9, 6, s + 4000);
            float fine = smooth_look ? 255.0 : 52.0;
            float step_ = bayer(px) / fine;
            if (wisps) {
                float a = clamp(gas - 0.18, 0.0, 1.0) * 0.55;
                a = floor((a + step_) * fine + 0.5) / fine;
                COLOR = vec4(mix(deep, other, clamp(cloud * 1.3 - 0.3, 0.0, 1.0)), clamp(a, 0.0, 1.0));
            } else {
                float tone = fbm(uv + warp * 0.2, 2, 3, s + 3200);
                vec3 main = mix(body, other, smoothstep(0.42, 0.62, tone));
                vec3 c = mix(empty, deep, clamp(0.25 + cloud * 0.6 + mass * 0.4, 0.0, 1.0));
                c = mix(c, main, smoothstep(0.08, 0.65, gas));
                c = mix(c, hot, smoothstep(0.55, 1.05, gas + thread * mass * 0.3) * 0.5);
                c *= 1.0 - 0.62 * dust * mass;
                c *= light * (0.45 + 1.1 * smoothstep(0.25, 0.8, grain));
                c = floor((c + step_) * fine + 0.5) / fine;
                vec2 at = uv * 190.0;
                ivec2 id = ivec2(floor(at));
                float luck = cell(id, 190, s + 3600);
                if (luck > 0.8) {
                    vec2 home = floor((vec2(cell(id, 190, s + 3601), cell(id, 190, s + 3602)) * 0.8 + 0.1) * {{TileText}} / 190.0);
                    vec2 here = floor(fract(at) * {{TileText}} / 190.0);
                    if (home == here) c = max(c, mix(vec3(0.75, 0.82, 1.0), vec3(1.0, 0.86, 0.7), cell(id, 190, s + 3603)) * mix(0.2, 0.7, pow((luck - 0.8) / 0.2, 3.0)) * (1.0 - 0.6 * dust * mass));
                }
                COLOR = vec4(max(c, vec3(0.0)), 1.0);
            }
        }
        """;

    const string TileText = "1024.0";

    const string StarsCode = $$"""
        shader_type canvas_item;
        render_mode blend_disabled, unshaded;
        uniform vec3 star;
        uniform int cells = 40;
        uniform float chance = 0.3;
        uniform bool smooth_look = false;
        {{Noise}}
        void fragment() {
            float side = {{TileText}} * (smooth_look ? 2.0 : 1.0);
            vec2 px = floor(UV * side);
            float wide = side / float(cells);
            ivec2 id = ivec2(floor(px / wide));
            float luck = cell(id, cells, seed * 77);
            COLOR = vec4(0.0);
            if (luck < chance) {
                float k = 1.0 - luck / chance;
                vec2 home = floor((vec2(cell(id, cells, seed * 77 + 1), cell(id, cells, seed * 77 + 2)) * 0.5 + 0.25) * wide);
                vec2 d = abs(px - floor(vec2(id) * wide) - home);
                float heat = cell(id, cells, seed * 77 + 3);
                vec3 tint = heat < 0.45 ? vec3(0.8, 0.88, 1.0) : heat < 0.75 ? vec3(1.0, 0.95, 0.86) : star;
                float big = k * k * k;
                float reach = big > 0.86 ? 4.0 : big > 0.6 ? 2.0 : big > 0.35 ? 1.0 : 0.0;
                float line = min(d.x, d.y), far = max(d.x, d.y);
                float a = 0.0;
                if (smooth_look) {
                    vec2 f = (px - floor(vec2(id) * wide) - home) * 0.5;
                    float e = length(f);
                    a = mix(0.45, 1.0, sqrt(k)) * exp(-e * e / mix(0.35, 1.5, big)) + 0.3 * big * exp(-e * 0.55);
                    if (reach >= 2.0) a += 0.45 * big * (exp(-abs(f.x) * 2.2 - abs(f.y) * 0.45) + exp(-abs(f.y) * 2.2 - abs(f.x) * 0.45));
                    COLOR = vec4(mix(tint, vec3(1.0), exp(-e * 0.9) * 0.6), clamp(a, 0.0, 1.0) * smoothstep(wide * 0.24, wide * 0.12, max(d.x, d.y)));
                } else {
                    if (far == 0.0) a = mix(0.4, 1.0, sqrt(k));
                    else if (line == 0.0 && far <= reach) a = 0.62 * (1.0 - far / (reach + 1.0));
                    else if (reach >= 4.0 && d.x + d.y <= 2.0) a = 0.3;
                    COLOR = vec4(mix(tint, vec3(1.0), far == 0.0 ? 0.5 : 0.0), a);
                }
            }
        }
        """;

    const string TwinkleCode = $$"""
        shader_type canvas_item;
        render_mode unshaded;
        uniform float cells = 40.0;
        uniform float pulse = 0.35;
        void fragment() {
            vec4 c = texture(TEXTURE, UV);
            vec2 id = mod(floor(UV * cells), cells);
            float h = fract(sin(dot(id, vec2(12.9898, 78.233))) * 43758.5453);
            c.a *= 1.0 - pulse * (0.5 + 0.5 * sin(TIME * (0.6 + 2.2 * h) + h * 60.0));
            COLOR = c;
        }
        """;

    const string SunCode = $$"""
        shader_type canvas_item;
        render_mode blend_add, unshaded;
        uniform vec3 tint;
        uniform float pixels = 200.0;
        uniform float core = 0.08;
        uniform float motion = 1.0;
        {{Noise}}
        {{Dither}}
        void fragment() {
            vec2 px = floor(UV * pixels);
            vec2 p = smooth_look ? UV * 2.0 - 1.0 : (px + 0.5) / pixels * 2.0 - 1.0;
            float r = length(p), a = atan(p.y, p.x) / TAU + 0.5;
            float t = TIME * 0.02 * motion;
            float ray = fbm(vec2(a, 0.13 * r - t), 9, 4, seed);
            float edge = clamp(1.0 - r, 0.0, 1.0);
            float halo = core / max(r, core) * edge * edge * (0.5 + 0.7 * ray);
            float spike = exp(-abs(p.x) * 90.0) * exp(-abs(p.y) * 5.0) + exp(-abs(p.y) * 90.0) * exp(-abs(p.x) * 5.0);
            float disc = smoothstep(core * 1.12, core * 0.85, r);
            float light = halo * 0.85 + spike * 0.6 * edge;
            light = steps(light, 18.0, px);
            vec3 c = tint * max(light, 0.0) + mix(tint, vec3(1.0), 0.75) * disc;
            COLOR = vec4(c, 1.0);
        }
        """;

    const string HoleCode = $$"""
        shader_type canvas_item;
        render_mode blend_premul_alpha, unshaded;
        uniform vec3 tint;
        uniform vec3 cold;
        uniform float pixels = 200.0;
        uniform float motion = 1.0;
        {{Noise}}
        {{Dither}}
        vec4 disc(vec2 q, float t) {
            float r = length(q);
            float a = atan(q.y, q.x) / TAU + 0.5;
            float swirl = a + 0.16 / max(r, 0.05) + t / max(r, 0.2);
            float bands = fbm(vec2(swirl, r * 1.4), 6, 5, seed);
            float body = smoothstep(0.27, 0.36, r) * smoothstep(0.96, 0.42, r);
            float heat = body * (0.3 + 1.1 * bands) * (1.0 - 0.55 * q.x);
            vec3 c = mix(cold, tint, smoothstep(0.1, 0.55, heat));
            c = mix(c, vec3(1.0, 0.97, 0.9), smoothstep(0.6, 1.15, heat));
            return vec4(c * heat, clamp(heat * 1.1, 0.0, 1.0));
        }
        void fragment() {
            vec2 px = floor(UV * pixels);
            vec2 p = smooth_look ? UV * 2.0 - 1.0 : (px + 0.5) / pixels * 2.0 - 1.0;
            p = mat2(vec2(0.95, -0.31), vec2(0.31, 0.95)) * p;
            float r = length(p), t = TIME * 0.02 * motion;
            vec4 c = vec4(0.0);
            vec4 flat_ = disc(vec2(p.x, p.y / 0.26), t);
            float bent = smoothstep(0.23, 0.27, r) * smoothstep(0.42, 0.27, r) * (0.55 + 0.45 * fbm(vec2(atan(p.y, p.x) / TAU + 0.5 + t, r), 5, 4, seed + 9)) * (1.0 - 0.6 * p.x);
            c.rgb = tint * bent + vec3(1.0, 0.95, 0.85) * exp(-abs(r - 0.245) * 70.0) * 0.7;
            c.a = clamp(bent + exp(-abs(r - 0.245) * 70.0), 0.0, 1.0);
            float haze = 0.22 * exp(-r * 3.4) * (1.0 - smoothstep(0.7, 1.0, r));
            c.rgb += tint * haze;
            if (p.y < 0.0) c = vec4(flat_.rgb + c.rgb * (1.0 - flat_.a * 0.6), max(c.a, flat_.a));
            if (r < 0.235) c = vec4(0.0, 0.0, 0.0, 1.0);
            if (p.y >= 0.0) c = vec4(flat_.rgb + c.rgb * (1.0 - flat_.a), max(c.a, flat_.a));
            c = vec4(steps(c.r, 16.0, px), steps(c.g, 16.0, px), steps(c.b, 16.0, px), steps(c.a, 16.0, px));
            COLOR = clamp(c, vec4(0.0), vec4(1.0));
        }
        """;

    static readonly Dictionary<string, Shader> shaders = [];
    static readonly Texture2D white = MakeWhite();

    static ImageTexture MakeWhite()
    {
        using var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.Fill(Colors.White);
        return ImageTexture.CreateFromImage(img);
    }

    public static Texture2D White => white;

    public static ShaderMaterial Material(string code)
    {
        if (!shaders.TryGetValue(code, out var shader)) shaders[code] = shader = new Shader { Code = code };
        var m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("smooth_look", Assets.SmoothNow);
        return m;
    }

    public static Vector3 Rgb(Color c) => new(c.R, c.G, c.B);

    public static CanvasItem.TextureFilterEnum Filter => Assets.SmoothNow ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest;

    public static SubViewport Baked(ShaderMaterial m, int side = Tile)
    {
        var view = new SubViewport { Size = new Vector2I(side, side), Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        view.AddChild(new ColorRect { Size = new Vector2(side, side), Material = m });
        return view;
    }

    public static SubViewport Nebula(SkyPaint paint, int seed, bool wisps = false)
    {
        var m = Material(NebulaCode);
        m.SetShaderParameter("seed", seed & 0xffff);
        m.SetShaderParameter("empty", Rgb(paint.Void));
        m.SetShaderParameter("deep", Rgb(paint.Deep));
        m.SetShaderParameter("body", Rgb(paint.Body));
        m.SetShaderParameter("hot", Rgb(paint.Hot));
        m.SetShaderParameter("other", Rgb(paint.Other));
        m.SetShaderParameter("density", paint.Density);
        m.SetShaderParameter("light", paint.Light);
        m.SetShaderParameter("wisps", wisps);
        return Baked(m);
    }

    public static SubViewport Stars(SkyPaint paint, int seed, int cells, float chance)
    {
        var m = Material(StarsCode);
        m.SetShaderParameter("seed", seed & 0xffff);
        m.SetShaderParameter("star", Rgb(paint.Star));
        m.SetShaderParameter("cells", cells);
        m.SetShaderParameter("chance", chance);
        return Baked(m, Assets.SmoothNow ? Tile * 2 : Tile);
    }

    public static ShaderMaterial Twinkle(int cells, float pulse)
    {
        var m = Material(TwinkleCode);
        m.SetShaderParameter("cells", (float)cells);
        m.SetShaderParameter("pulse", pulse);
        return m;
    }

    static Sprite2D Square(ShaderMaterial m, float size, float pixel)
    {
        m.SetShaderParameter("pixels", MathF.Round(size / pixel));
        m.SetShaderParameter("motion", Core.Settings.Current.ReduceMotion ? 0f : 1f);
        return new Sprite2D { Texture = white, Scale = new Vector2(size, size), Material = m };
    }

    public static Sprite2D Sun(Color tint, float size, float core, int seed)
    {
        var m = Material(SunCode);
        m.SetShaderParameter("tint", Rgb(tint));
        m.SetShaderParameter("core", core);
        m.SetShaderParameter("seed", seed & 0xffff);
        return Square(m, size, 2);
    }

    public static Sprite2D Hole(Color tint, Color cold, float size, int seed)
    {
        var m = Material(HoleCode);
        m.SetShaderParameter("tint", Rgb(tint));
        m.SetShaderParameter("cold", Rgb(cold));
        m.SetShaderParameter("seed", seed & 0xffff);
        return Square(m, size, 2);
    }
}
