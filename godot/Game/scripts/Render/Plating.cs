// The hulls' plating: one material for every sprite of a battle's texture pages. It lights each
// hull from a sun that stays at the top left of the screen while the hull turns and rolls under
// it, reading which way each pixel faces from the page's relief (Sim/Relief.cs), and chars it as
// it is damaged, with embers at the edge of the burns. A hull is drawn smooth, from its finer picture
// (Sim/Refine.cs), laid out as the page's hulls are in a texture of its own: the page, and so the
// order things are drawn in, stay as they are. With Settings.SmoothHulls off, it is drawn on the
// sprite's own pixels, in a few flat steps. A blast close by lights it too, from its own side. A
// building going up shows its frame, plated patch by patch (`built`). Shared, so that the renderer
// still draws a run of ships at once.
using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public static class Plating
{
    /// <summary>How strongly the sun lights and shades a hull drawn in pixels, and in how many steps.</summary>
    const string Gain = "1.15", Steps = "7.0";
    /// <summary>A number as a shader reads it, whatever the player's language.</summary>
    internal static string Num(double v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>The blasts that light the hulls at a time.</summary>
    public const int Blazes = 6;

    // `roll`: how far the hull leans, in radians, starboard down; `burn`: the share of it burnt;
    // `seed`: where it burns (Relief.Turn); `built`: how much of it is up, its patches in the same
    // order as they burn, its lights last. Engine flames, shadows and guns share the material:
    // the relief is flat there, and they are drawn as they are.
    static readonly string Code = $$"""
        shader_type canvas_item;
        uniform sampler2D relief : filter_nearest, repeat_disable;
        uniform float span = 1.0;
        uniform vec3 sun = vec3(-0.55, -0.62, 0.56);
        uniform bool smooth_hulls = false;
        uniform sampler2D page : filter_linear, repeat_disable;
        // The hulls' finer pictures and the way they face, over the same rows of the page; when they
        // burn, read from the page's relief between its pixels.
        uniform sampler2D fine : filter_linear_mipmap, repeat_disable;
        uniform sampler2D fine_facing : filter_linear_mipmap, repeat_disable;
        uniform sampler2D turns : filter_linear, repeat_disable;
        uniform sampler2D plates : filter_linear_mipmap, repeat_enable;
        uniform float plated = 1.0;
        // Where each blast is, how far it reaches, how bright it is; 0 for none.
        uniform vec4 blazes[{{Blazes}}];
        instance uniform float roll = 0.0;
        instance uniform float burn = 0.0;
        instance uniform float seed = 0.0;
        instance uniform float built = 1.0;
        varying flat vec3 light;
        varying flat vec3 glint;
        varying flat vec4 tint;
        varying flat float blaze;
        varying vec2 toward;
        void vertex() {
            tint = COLOR;
            // The sun in the sprite's own frame: turned back by its heading, then by its roll.
            vec2 across = normalize(MODEL_MATRIX[0].xy), down = normalize(MODEL_MATRIX[1].xy);
            vec3 s = vec3(dot(across, sun.xy), dot(down, sun.xy), sun.z);
            float c = cos(roll), n = sin(roll);
            light = vec3(s.x * c - s.z * n, s.y, s.z * c + s.x * n);
            // The way a plate faces when it sends the sun to the eye.
            glint = normalize(light + vec3(0.0, 0.0, 1.0));
            // The blast that lights it most, the same one for its four corners; the way to it from
            // each of them, in the sprite's own frame, 1 long where its light ends.
            blaze = 0.0;
            toward = vec2(2.0);
            vec2 here = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
            float most = 0.0;
            for (int i = 0; i < {{Blazes}}; i++) {
                if (blazes[i].w <= 0.0) continue;
                float near = blazes[i].w * blazes[i].z / (distance(MODEL_MATRIX[3].xy, blazes[i].xy) + 1.0);
                if (near <= most) continue;
                most = near;
                blaze = blazes[i].w;
                vec2 way = (blazes[i].xy - here) / blazes[i].z;
                toward = vec2(dot(across, way), dot(down, way));
            }
        }
        // What a smooth hull makes of the way it faces the sun: Refine's rule.
        float sunlit(float way) {
            return clamp(1.0 + {{Num(Refine.Gain)}} * (way - {{Num(Relief.SunZ)}}), {{Num(Refine.Darkest)}}, {{Num(Refine.Brightest)}});
        }
        // What the page draws between its pixels, as a smooth curve through them (a cubic B-spline,
        // in four reads): the engines' jets (Sim/Plume.cs), soft already. Where nothing is drawn, the
        // page is black: the color is weighed back by how much of it is.
        vec4 curve(vec2 at, vec2 pixel) {
            vec2 first = floor(at - 0.5) + 0.5, f = at - first, g = 1.0 - f;
            vec2 w0 = g * g * g / 6.0, w3 = f * f * f / 6.0;
            vec2 w1 = 2.0 / 3.0 - 0.5 * f * f * (2.0 - f), w2 = 1.0 - w0 - w1 - w3;
            vec2 near = w0 + w1, far = w2 + w3;
            vec2 a = (first - 1.0 + w1 / near) * pixel, b = (first + 1.0 + w3 / far) * pixel;
            vec4 c = (texture(page, a) * near.x + texture(page, vec2(b.x, a.y)) * far.x) * near.y
                + (texture(page, vec2(a.x, b.y)) * near.x + texture(page, b) * far.x) * far.y;
            return vec4(c.rgb / max(c.a, 0.004), c.a);
        }
        // The grain of embers and welds: a number for each of the sprite's pixels, or easing from one to the next.
        float speck(vec2 at, float turn) { return fract(sin(dot(at, vec2(12.9898, 78.233)) + turn) * 43758.5453); }
        float grain(vec2 at, float turn) {
            if (!smooth_hulls) return speck(at, turn);
            vec2 i = floor(at), f = smoothstep(0.0, 1.0, fract(at));
            return mix(mix(speck(i, turn), speck(i + vec2(1.0, 0.0), turn), f.x), mix(speck(i + vec2(0.0, 1.0), turn), speck(i + vec2(1.0), turn), f.x), f.y);
        }
        void fragment() {
            vec2 over = vec2(UV.x, UV.y * span), px = UV / TEXTURE_PIXEL_SIZE;
            // When it burns, 0 first; past 0.998, never: not a hull.
            float turns_at = 1.0;
            vec3 facing = vec3(0.0, 0.0, 1.0), c;
            float lit = 0.0;
            c = vec3(0.0);
            if (!smooth_hulls) {
                vec4 r = texture(relief, over);
                vec2 slope = r.rg * 2.0 - 1.0;
                facing.xy = slope;
                facing.z = sqrt(max(0.0, 1.0 - dot(slope, slope)));
                turns_at = r.a;
                lit = floor((dot(facing, light) - (r.b * 2.0 - 1.0)) * {{Steps}} + 0.5) / {{Steps}};
                c = COLOR.rgb * clamp(1.0 + {{Gain}} * lit, 0.3, 1.8);
                px = floor(px);
            } else if (over.y < 1.0) {
                vec4 near = texture(fine, over), wide_ = texture(fine, over, 1.6);
                if (near.a <= 0.0 && wide_.a <= 0.0) {
                    COLOR = vec4(0.0);
                } else {
                    COLOR = tint * vec4(max(vec3(0.0), near.rgb + (near.rgb - wide_.rgb) * 0.55 * smoothstep(0.93, 1.0, wide_.a)), near.a);
                    vec2 slope = texture(fine_facing, over).rg * 2.0 - 1.0;
                    facing.xy = slope;
                    facing.z = sqrt(max(0.0, 1.0 - dot(slope, slope)));
                    float shown = dot(facing, sun);
                    float shine = smoothstep(0.62, 0.86, max(near.r, max(near.g, near.b)));
                    vec3 plate = texture(plates, px / {{Num(Plates.Side / Plates.PerPixel)}}).rgb * 2.0 - 1.0;
                    plate *= plated * (1.0 - shine);
                    facing = normalize(facing + vec3(plate.rg * 0.42, 0.0));
                    COLOR.rgb *= 1.0 + 0.42 * plate.b;
                    float way = dot(facing, light);
                    lit = way - shown;
                    c = COLOR.rgb * (sunlit(way) / sunlit(shown)) + tint.rgb * (0.3 * pow(max(0.0, dot(facing, glint)), 48.0) + 0.09 * pow(max(0.0, dot(facing, glint)), 9.0));
                    c *= mix(mix(vec3(0.8, 0.92, 1.2), vec3(1.07, 1.01, 0.93), smoothstep(0.45, 1.2, sunlit(way))), vec3(1.0), shine);
                    c += tint.rgb * vec3(0.2, 0.32, 0.5) * 0.55 * pow(1.0 - facing.z, 2.0) * max(0.0, -dot(facing.xy, normalize(light.xy))) * (1.0 - shine);
                    if (burn > 0.0 || blaze > 0.0 || built < 1.0) turns_at = texture(turns, over).a;
                }
            } else {
                COLOR = tint * curve(px, TEXTURE_PIXEL_SIZE);
                c = COLOR.rgb;
            }
            // How far under the burn's edge, and how much of that one pixel of the screen spans.
            float under = burn - abs(fract(turns_at + seed) * 2.0 - 1.0);
            float wide = smooth_hulls ? fwidth(under) : 0.0;
            if (burn > 0.0 && turns_at < 0.998) {
                // Soot round a burn, charred metal in it, its edge still glowing here and there.
                c *= smooth_hulls ? mix(1.0, 0.3, smoothstep(-0.09 - wide, 0.015 + wide, under)) : under > 0.0 ? 0.34 : under > -0.07 ? 0.68 : 1.0;
                float h = grain(smooth_hulls ? px * 0.4 : px, seed * 7.0);
                // Pixels lit one by one, each at its own pace; in the smooth drawing, a line of embers that swells
                // and thins, all at one pace: neighbours would drift apart, and the line break into dots.
                float glow = 0.5 + 0.5 * sin(smooth_hulls ? TIME * 2.2 + h * 9.0 : TIME * (1.5 + 3.0 * h) + h * 40.0);
                float ember = smooth_hulls ? min(1.0, 2.0 * smoothstep(-0.006 - wide, 0.008 + wide, under) * smoothstep(0.05 + wide, 0.02 - wide, under)) * smoothstep(0.38, 0.62, h)
                    : step(0.0, under) * step(under, 0.045) * step(0.45, h);
                ember *= smoothstep(0.12, 0.3, burn);
                c = mix(c, mix(vec3(0.45, 0.09, 0.03), vec3(1.0, 0.55, 0.16), glow), ember);
            }
            if (blaze > 0.0 && turns_at < 0.998) {
                float far = length(toward);
                float hit = max(0.0, 1.0 - far * far) * blaze * max(0.0, dot(facing, normalize(vec3(toward, 0.3))));
                c += (COLOR.rgb + 0.06 * tint.rgb) * vec3(2.6, 1.4, 0.5) * (smooth_hulls ? hit : floor(hit * {{Steps}} + 0.5) / {{Steps}});
            }
            if (built < 1.0) {
                float turn = turns_at < 0.998 ? abs(fract(turns_at + seed) * 2.0 - 1.0) * 0.94 : 0.96;
                float missing = turn - built;
                if (missing > 0.0) {
                    // Not up yet: the girders its plates will lie on, crossed.
                    vec2 along = mod(vec2(px.x + px.y, px.x - px.y), 5.0), off = 2.5 - abs(along - 2.5);
                    float girder = smooth_hulls ? smoothstep(0.75, 0.35, min(off.x, off.y)) : step(min(along.x, along.y), 0.99);
                    c = vec3(0.34, 0.36, 0.41) * tint.rgb * (0.8 + 0.5 * lit);
                    COLOR.a *= 0.9 * girder;
                } else if (missing > -0.03 && turns_at < 0.998) {
                    // Just welded on, still hot.
                    float h = grain(px, floor(TIME * 9.0));
                    c = mix(c, vec3(1.0, 0.74, 0.36), (smooth_hulls ? smoothstep(0.42, 0.68, h) : step(0.55, h)) * 0.85);
                }
            }
            COLOR.rgb = c;
        }
        """;

    const string ShadowCode = """
        shader_type canvas_item;
        uniform float span = 1.0;
        uniform bool smooth_hulls = false;
        uniform sampler2D fine : filter_linear_mipmap, repeat_disable;
        varying flat float dim;
        void vertex() { dim = COLOR.a; }
        void fragment() {
            vec2 over = vec2(UV.x, UV.y * span);
            COLOR = vec4(0.0, 0.0, 0.0, smooth_hulls && over.y < 1.0 ? dim * texture(fine, over).a : COLOR.a);
        }
        """;

    static readonly StringName ReliefParam = "relief", SpanParam = "span", PageParam = "page", SmoothParam = "smooth_hulls", FineParam = "fine", FineFacingParam = "fine_facing", TurnsParam = "turns", RollParam = "roll", BurnParam = "burn", SeedParam = "seed", BuiltParam = "built", BlazesParam = "blazes";
    static Shader? shader;
    static readonly Dictionary<Texture2D, ShaderMaterial> materials = [], stills = [], parts = [], shadows = [];
    static Shader? stillShader, shadowShader;
    static ImageTexture? plates;
    public static readonly bool Scarce = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    const int Leases = 160;
    static readonly HashSet<ulong> leased = [];
    static readonly StringName PlatesParam = "plates", PlatedParam = "plated";
    /// <summary>When each pixel of a hull's sprite burns (Relief's alpha), row by row, and the sprite's width.</summary>
    static readonly Dictionary<string, (byte[] Burn, int W)> burns = [];

    /// <summary>
    /// A page of sprites and its relief, which covers the first rows of it only: past them, its last
    /// row, left flat, goes on. `fine` and `facing` (Refine.Build) cover the same rows, more finely, if they were made.
    /// </summary>
    public static void Cover(Texture2D page, Image relief, Texture2D? fine = null, Texture2D? facing = null)
    {
        var raised = ImageTexture.CreateFromImage(relief);
        materials[page] = Dressed(shader ??= new Shader { Code = Code }, page, relief, raised, fine, facing);
        stills[page] = Dressed(stillShader ??= new Shader { Code = Code.Replace("instance uniform", "const") }, page, relief, raised, fine, facing);
        stills[page].SetShaderParameter(PlatedParam, 0f);
        parts[page] = Dressed(stillShader, page, relief, raised, fine, facing);
        var shadow = shadows[page] = new ShaderMaterial { Shader = shadowShader ??= new Shader { Code = ShadowCode } };
        shadow.SetShaderParameter(SpanParam, page.GetHeight() / (float)relief.GetHeight());
        if (fine is not null) shadow.SetShaderParameter(FineParam, fine);
        shadow.SetShaderParameter(SmoothParam, Assets.SmoothNow);
    }

    static ImageTexture MakePlates()
    {
        using var img = Image.CreateFromData(Plates.Side, Plates.Side, false, Image.Format.Rgba8, Plates.Build(5));
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    static ShaderMaterial Dressed(Shader code, Texture2D page, Image relief, Texture2D raised, Texture2D? fine, Texture2D? facing)
    {
        var m = new ShaderMaterial { Shader = code };
        m.SetShaderParameter(ReliefParam, raised);
        m.SetShaderParameter(SpanParam, page.GetHeight() / (float)relief.GetHeight());
        m.SetShaderParameter(PageParam, page);
        m.SetShaderParameter(PlatesParam, plates ??= MakePlates());
        if (fine is not null && facing is not null)
        {
            m.SetShaderParameter(FineParam, fine);
            m.SetShaderParameter(FineFacingParam, facing);
            m.SetShaderParameter(TurnsParam, raised);
        }
        m.SetShaderParameter(SmoothParam, Assets.SmoothNow);
        return m;
    }

    /// <summary>Settings.SmoothHulls changed.</summary>
    public static void Smooth()
    {
        foreach (var m in Lit().Concat(shadows.Values)) m.SetShaderParameter(SmoothParam, Assets.SmoothNow);
    }

    /// <summary>The blasts of now: x, y, reach, brightness.</summary>
    public static void Light(Vector4[] blazes)
    {
        foreach (var m in Lit()) m.SetShaderParameter(BlazesParam, blazes);
    }

    /// <summary>The material of the sprites of a texture page; none for a texture that is not one.</summary>
    public static Material? Of(Texture2D page) => materials.GetValueOrDefault(page);

    public static Material? Still(Texture2D page) => stills.GetValueOrDefault(page);

    public static Material? Part(Texture2D page) => parts.GetValueOrDefault(page);

    static IEnumerable<ShaderMaterial> Lit() => materials.Values.Concat(stills.Values).Concat(parts.Values);

    public static bool Lease(CanvasItem hull)
    {
        var id = hull.GetInstanceId();
        if (!Scarce || leased.Contains(id)) return true;
        if (leased.Count >= Leases) return false;
        leased.Add(id);
        hull.TreeExited += () => leased.Remove(id);
        return true;
    }

    public static Material? Shadow(Texture2D page) => shadows.GetValueOrDefault(page);

    public static void KeepBurn(string key, byte[] relief, int w)
    {
        var burn = new byte[relief.Length / 4];
        for (var i = 0; i < burn.Length; i++) burn[i] = relief[i * 4 + 3];
        burns[key] = (burn, w);
    }

    /// <summary>When a pixel of a sprite burns on the ship of this `seed`, 0 first to 1; past 1, never.</summary>
    public static double Turn(string key, int x, int y, double seed) =>
        burns.TryGetValue(key, out var b) && x >= 0 && x < b.W && y >= 0 && y * b.W + x < b.Burn.Length && b.Burn[y * b.W + x] < 255 ? Relief.Turn(b.Burn[y * b.W + x], seed) : 2;

    public static void Lean(CanvasItem hull, float roll) => hull.SetInstanceShaderParameter(RollParam, roll);

    /// <summary>How much of a building is up, 0 to 1; its patches go up in an order of its own (`seed`).</summary>
    public static void Raise(CanvasItem hull, float built, float seed)
    {
        hull.SetInstanceShaderParameter(BuiltParam, built);
        hull.SetInstanceShaderParameter(SeedParam, seed);
    }

    public static void Char(CanvasItem hull, float burn, float seed)
    {
        hull.SetInstanceShaderParameter(BurnParam, burn);
        hull.SetInstanceShaderParameter(SeedParam, seed);
    }
}
