// The hulls' plating: one material for every sprite of a battle's texture pages. It lights each
// hull from a sun that stays at the top left of the screen while the hull turns and rolls under
// it, reading which way each pixel faces from the page's relief (Sim/Relief.cs), and chars it as
// it is damaged, with embers at the edge of the burns. In a few flat steps, on the sprite's own
// pixels, whose edges are softened over the screen's if the player wants (Settings.SmoothHulls):
// blurred nowhere, but no stairs along a hull at an angle, nor pixels lost once zoomed out. A blast
// close by lights it too, from its own side. Shared, so that the renderer still draws a run of ships at once.
using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public static class Plating
{
    /// <summary>How strongly the sun lights and shades a hull, and in how many steps.</summary>
    const string Gain = "1.15", Steps = "7.0";
    /// <summary>The blasts that light the hulls at a time.</summary>
    public const int Blazes = 6;

    // `roll`: how far the hull leans, in radians, starboard down; `burn`: the share of it burnt;
    // `seed`: where it burns (Relief.Turn). Engine flames, shadows and guns share the material:
    // the relief is flat there, and they are drawn as they are.
    static readonly string Code = $$"""
        shader_type canvas_item;
        uniform sampler2D relief : filter_nearest, repeat_disable;
        uniform float span = 1.0;
        uniform vec3 sun = vec3(-0.55, -0.62, 0.56);
        uniform bool smooth_edges = false;
        uniform sampler2D page : filter_linear, repeat_disable;
        // Where each blast is, how far it reaches, how bright it is; 0 for none.
        uniform vec4 blazes[{{Blazes}}];
        instance uniform float roll = 0.0;
        instance uniform float burn = 0.0;
        instance uniform float seed = 0.0;
        varying flat vec3 light;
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
        void fragment() {
            if (smooth_edges) {
                // Read between two pixels only over the width of a screen's pixel, flat within each.
                vec2 at = UV / TEXTURE_PIXEL_SIZE - 0.5, x = dFdx(at), y = dFdy(at);
                vec2 wide = clamp(sqrt(x * x + y * y), 0.001, 1.0);
                vec2 first = floor(at), past = clamp((at - first - 0.5) / wide + 0.5, 0.0, 1.0);
                COLOR = tint * texture(page, (first + 0.5 + past) * TEXTURE_PIXEL_SIZE);
            }
            vec4 r = texture(relief, vec2(UV.x, UV.y * span));
            vec2 slope = r.rg * 2.0 - 1.0;
            vec3 facing = vec3(slope, sqrt(max(0.0, 1.0 - dot(slope, slope))));
            float lit = dot(facing, light) - (r.b * 2.0 - 1.0);
            lit = floor(lit * {{Steps}} + 0.5) / {{Steps}};
            vec3 c = COLOR.rgb * clamp(1.0 + {{Gain}} * lit, 0.3, 1.8);
            if (burn > 0.0 && r.a < 0.998) {
                float turn = abs(fract(r.a + seed) * 2.0 - 1.0);
                float under = burn - turn;
                // Soot round a burn, charred metal in it, its edge still glowing here and there.
                c *= under > 0.0 ? 0.34 : under > -0.07 ? 0.68 : 1.0;
                vec2 px = floor(UV / TEXTURE_PIXEL_SIZE);
                float h = fract(sin(dot(px, vec2(12.9898, 78.233)) + seed * 7.0) * 43758.5453);
                float glow = 0.5 + 0.5 * sin(TIME * (1.5 + 3.0 * h) + h * 40.0);
                float ember = step(0.0, under) * step(under, 0.045) * step(0.45, h) * smoothstep(0.12, 0.3, burn);
                c = mix(c, mix(vec3(0.45, 0.09, 0.03), vec3(1.0, 0.55, 0.16), glow), ember);
            }
            if (blaze > 0.0 && r.a < 0.998) {
                float far = length(toward);
                float hit = max(0.0, 1.0 - far * far) * blaze * max(0.0, dot(facing, normalize(vec3(toward, 0.3))));
                c += (COLOR.rgb + 0.06 * tint.rgb) * vec3(2.6, 1.4, 0.5) * floor(hit * {{Steps}} + 0.5) / {{Steps}};
            }
            COLOR.rgb = c;
        }
        """;

    static readonly StringName ReliefParam = "relief", SpanParam = "span", PageParam = "page", SmoothParam = "smooth_edges", RollParam = "roll", BurnParam = "burn", SeedParam = "seed", BlazesParam = "blazes";
    static Shader? shader;
    static readonly Dictionary<Texture2D, ShaderMaterial> materials = [], stills = [];
    static Shader? stillShader;
    /// <summary>When each pixel of a hull's sprite burns (Relief's alpha), row by row, and the sprite's width.</summary>
    static readonly Dictionary<string, (byte[] Burn, int W)> burns = [];

    /// <summary>
    /// A page of sprites and its relief, which covers the first rows of it only: past them, its last
    /// row, left flat, goes on.
    /// </summary>
    public static void Cover(Texture2D page, Image relief)
    {
        materials[page] = Dressed(shader ??= new Shader { Code = Code }, page, relief);
        stills[page] = Dressed(stillShader ??= new Shader { Code = Code.Replace("instance uniform", "const") }, page, relief);
    }

    static ShaderMaterial Dressed(Shader code, Texture2D page, Image relief)
    {
        var m = new ShaderMaterial { Shader = code };
        m.SetShaderParameter(ReliefParam, ImageTexture.CreateFromImage(relief));
        m.SetShaderParameter(SpanParam, page.GetHeight() / (float)relief.GetHeight());
        m.SetShaderParameter(PageParam, page);
        m.SetShaderParameter(SmoothParam, Core.Settings.Current.SmoothHulls);
        return m;
    }

    /// <summary>Settings.SmoothHulls changed.</summary>
    public static void Smooth()
    {
        foreach (var m in materials.Values.Concat(stills.Values)) m.SetShaderParameter(SmoothParam, Core.Settings.Current.SmoothHulls);
    }

    /// <summary>The blasts of now: x, y, reach, brightness.</summary>
    public static void Light(Vector4[] blazes)
    {
        foreach (var m in materials.Values.Concat(stills.Values)) m.SetShaderParameter(BlazesParam, blazes);
    }

    /// <summary>The material of the sprites of a texture page; none for a texture that is not one.</summary>
    public static Material? Of(Texture2D page) => materials.GetValueOrDefault(page);

    public static Material? Still(Texture2D page) => stills.GetValueOrDefault(page);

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

    public static void Char(CanvasItem hull, float burn, float seed)
    {
        hull.SetInstanceShaderParameter(BurnParam, burn);
        hull.SetInstanceShaderParameter(SeedParam, seed);
    }
}
