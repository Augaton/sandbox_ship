using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public sealed partial class Lens(CanvasItem? world, CanvasLayer? sky, bool crisp = true) : CanvasLayer
{
    public const int Waves = 4;
    const uint Apart = 1u << 1;

    const string EnlargeCode = """
        shader_type canvas_item;
        render_mode unshaded, blend_disabled;
        uniform sampler2D picture : filter_nearest, repeat_disable;
        void side(inout vec2 dir, inout float len, float w, float a, float b, float c, float d, float e) {
            float dx = d - b, dy = e - a;
            dir += vec2(dx, dy) * w;
            float lx = clamp(abs(dx) / max(max(abs(d - c), abs(c - b)), 1e-5), 0.0, 1.0);
            float ly = clamp(abs(dy) / max(max(abs(e - c), abs(c - a)), 1e-5), 0.0, 1.0);
            len += (lx * lx + ly * ly) * w;
        }
        void tap(inout vec4 sum, vec2 off, vec2 dir, vec2 stretch, float lobe, float clip, vec3 c) {
            vec2 v = vec2(dot(off, dir), dot(off, vec2(-dir.y, dir.x))) * stretch;
            float d2 = min(dot(v, v), clip);
            float wb = 0.4 * d2 - 1.0, wa = lobe * d2 - 1.0;
            float w = (1.5625 * wb * wb - 0.5625) * wa * wa;
            sum += vec4(c * w, w);
        }
        float bright(vec3 c) { return c.g + 0.5 * (c.r + c.b); }
        void fragment() {
            ivec2 size = textureSize(picture, 0);
            vec2 at = UV * vec2(size) - 0.5;
            ivec2 f0 = ivec2(floor(at)), last = size - 1;
            vec2 p = fract(at);
            #define PICK(x, y) texelFetch(picture, clamp(f0 + ivec2(x, y), ivec2(0), last), 0).rgb
            vec3 b = PICK(0, -1), c = PICK(1, -1), e = PICK(-1, 0), f = PICK(0, 0), g = PICK(1, 0), h = PICK(2, 0);
            vec3 i = PICK(-1, 1), j = PICK(0, 1), k = PICK(1, 1), l = PICK(2, 1), n = PICK(0, 2), o = PICK(1, 2);
            float fl = bright(f), gl = bright(g), jl = bright(j), kl = bright(k);
            vec2 dir = vec2(0.0);
            float len = 0.0;
            side(dir, len, (1.0 - p.x) * (1.0 - p.y), bright(b), bright(e), fl, gl, jl);
            side(dir, len, p.x * (1.0 - p.y), bright(c), fl, gl, bright(h), kl);
            side(dir, len, (1.0 - p.x) * p.y, fl, bright(i), jl, kl, bright(n));
            side(dir, len, p.x * p.y, gl, jl, kl, bright(l), bright(o));
            dir = dot(dir, dir) < 1.0 / 32768.0 ? vec2(1.0, 0.0) : normalize(dir);
            len = 0.25 * len * len;
            float far = 1.0 / max(abs(dir.x), abs(dir.y));
            vec2 stretch = vec2(1.0 + (far - 1.0) * len, 1.0 - 0.5 * len);
            float lobe = 0.5 - 0.29 * len, clip = 1.0 / lobe;
            vec4 sum = vec4(0.0);
            tap(sum, vec2(0.0, -1.0) - p, dir, stretch, lobe, clip, b);
            tap(sum, vec2(1.0, -1.0) - p, dir, stretch, lobe, clip, c);
            tap(sum, vec2(-1.0, 1.0) - p, dir, stretch, lobe, clip, i);
            tap(sum, vec2(0.0, 1.0) - p, dir, stretch, lobe, clip, j);
            tap(sum, -p, dir, stretch, lobe, clip, f);
            tap(sum, vec2(-1.0, 0.0) - p, dir, stretch, lobe, clip, e);
            tap(sum, vec2(1.0, 1.0) - p, dir, stretch, lobe, clip, k);
            tap(sum, vec2(2.0, 1.0) - p, dir, stretch, lobe, clip, l);
            tap(sum, vec2(2.0, 0.0) - p, dir, stretch, lobe, clip, h);
            tap(sum, vec2(1.0, 0.0) - p, dir, stretch, lobe, clip, g);
            tap(sum, vec2(1.0, 2.0) - p, dir, stretch, lobe, clip, o);
            tap(sum, vec2(0.0, 2.0) - p, dir, stretch, lobe, clip, n);
            COLOR = vec4(clamp(sum.rgb / sum.a, min(min(f, g), min(j, k)), max(max(f, g), max(j, k))), 1.0);
        }
        """;

    const string FinishCode = """
        shader_type canvas_item;
        render_mode unshaded, blend_disabled;
        uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
        uniform float sharp = 0.0;
        uniform float bloom = 0.0;
        uniform float unit = 1.0;
        uniform int count = 0;
        uniform vec4 waves[4];
        void fragment() {
            vec2 px = SCREEN_PIXEL_SIZE, uv = SCREEN_UV;
            for (int i = 0; i < count; i++) {
                vec2 away = uv / px - waves[i].xy;
                float r = length(away), wide = 10.0 * unit + waves[i].z * 0.12;
                float ring = (r - waves[i].z) / wide;
                uv -= away / max(r, 1.0) * sin(clamp(ring, -1.0, 1.0) * PI) * waves[i].w * px;
            }
            vec3 e = textureLod(screen, uv, 0.0).rgb;
            if (sharp > 0.0) {
                vec3 b = textureLod(screen, uv - vec2(0.0, px.y), 0.0).rgb, d = textureLod(screen, uv - vec2(px.x, 0.0), 0.0).rgb;
                vec3 f = textureLod(screen, uv + vec2(px.x, 0.0), 0.0).rgb, h = textureLod(screen, uv + vec2(0.0, px.y), 0.0).rgb;
                vec3 low = min(min(b, d), min(f, h)), high = max(max(b, d), max(f, h));
                vec3 under = min(low, e) / max(4.0 * high, vec3(1e-4));
                vec3 past = (1.0 - max(high, e)) / min(4.0 * low - 4.0, vec3(-1e-4));
                vec3 lobes = max(-under, past);
                float lobe = max(-0.1875, min(max(lobes.r, max(lobes.g, lobes.b)), 0.0)) * sharp;
                e = (lobe * (b + d + f + h) + e) / (4.0 * lobe + 1.0);
            }
            if (bloom > 0.0) {
                float deep = log2(max(unit, 0.5));
                vec3 near = textureLod(screen, uv, 2.5 + deep).rgb, mid = textureLod(screen, uv, 4.0 + deep).rgb, wide = textureLod(screen, uv, 5.5 + deep).rgb;
                vec3 light = max(near - 0.3, vec3(0.0)) * 0.5 + max(mid - 0.2, vec3(0.0)) * 0.55 + max(wide - 0.12, vec3(0.0)) * 0.5;
                e = 1.0 - (1.0 - clamp(e, 0.0, 1.0)) * (1.0 - clamp(light * bloom, 0.0, 1.0));
                float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)))) - 0.5;
                e += grain / 255.0;
            }
            COLOR = vec4(e, 1.0);
        }
        """;

    static readonly string PlainCode = FinishCode.Replace("filter_linear_mipmap", "filter_linear");
    readonly ShaderMaterial blooming = new() { Shader = new Shader { Code = FinishCode } }, plain = new() { Shader = new Shader { Code = PlainCode } };
    readonly RenderPace pace = new();
    bool paced;
    readonly ColorRect glass = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    readonly TextureRect picture = new() { MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Visible = false };
    readonly Vector4[] waves = new Vector4[Waves];
    ShaderMaterial? enlarge;
    SubViewport? low;
    int count;

    public override void _Ready()
    {
        Layer = 0;
        foreach (var c in new Control[] { picture, glass })
        {
            c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(c);
        }
        RenderingServer.FramePreDraw += Sync;
        Sync();
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Sync;
        if (low is not null && sky is not null) sky.CustomViewport = GetViewport();
    }

    double Share => Settings.Current.Render switch
    {
        RenderSize.Auto => pace.Share,
        RenderSize.Performance => 0.5, RenderSize.Balanced => 0.59, RenderSize.Quality => 0.67, RenderSize.Super => 1.5, _ => 1,
    };

    public void Wave(Vector2 at, float radius, float push)
    {
        if (count < Waves && !Settings.Current.ReduceMotion) waves[count++] = new Vector4(at.X, at.Y, radius, push);
    }

    void Sync()
    {
        if (!IsInsideTree()) return;
        var s = Settings.Current;
        Pace(world is not null && s.Render == RenderSize.Auto);
        var share = world is null ? 1 : Share;
        Resize(share);
        var unit = GetViewport().GetFinalTransform().Scale.X;
        for (var i = 0; i < count; i++) waves[i] *= unit;
        var sharp = !crisp || !Assets.SmoothNow ? 0f : share < 1 ? 0.87f : s.Sharpen ? 0.5f : 0f;
        glass.Visible = sharp > 0 || s.Bloom || count > 0;
        if (glass.Visible)
        {
            var finish = s.Bloom ? blooming : plain;
            glass.Material = finish;
            finish.SetShaderParameter("sharp", sharp);
            finish.SetShaderParameter("bloom", s.Bloom ? 1f : 0f);
            finish.SetShaderParameter("unit", unit);
            finish.SetShaderParameter("count", count);
            if (count > 0) finish.SetShaderParameter("waves", waves);
        }
        count = 0;
    }

    void Pace(bool auto)
    {
        var root = GetViewport().GetViewportRid();
        if (auto != paced)
        {
            paced = auto;
            pace.Reset();
            if (auto) RenderingServer.ViewportSetMeasureRenderTime(root, true);
        }
        if (!auto) return;
        var ms = RenderingServer.ViewportGetMeasuredRenderTimeGpu(root);
        if (low is not null) ms += RenderingServer.ViewportGetMeasuredRenderTimeGpu(low.GetViewportRid());
        pace.Frame(ms, RenderPace.Budget(Engine.MaxFps));
    }

    void Resize(double share)
    {
        var root = GetViewport();
        if (share == 1 || world is null || sky is null)
        {
            if (low is null) return;
            sky!.CustomViewport = root;
            sky.Transform = Transform2D.Identity;
            world!.VisibilityLayer = 1;
            picture.Visible = false;
            picture.Texture = null;
            low.QueueFree();
            low = null;
            return;
        }
        if (low is null)
        {
            low = new SubViewport
            {
                Disable3D = true, World2D = root.FindWorld2D(), RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
                CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
            };
            AddChild(low);
            RenderingServer.ViewportSetMeasureRenderTime(low.GetViewportRid(), true);
            sky.CustomViewport = low;
            world.VisibilityLayer = Apart;
            root.CanvasCullMask &= ~Apart;
            picture.Texture = low.GetTexture();
            picture.Visible = true;
        }
        enlarge ??= new ShaderMaterial { Shader = new Shader { Code = EnlargeCode } };
        enlarge.SetShaderParameter("picture", picture.Texture);
        picture.Material = share < 1 ? enlarge : null;
        picture.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        var seen = root.GetVisibleRect().Size;
        var final = root.GetFinalTransform();
        var full = seen * final.Scale;
        var size = new Vector2I(Math.Max(2, (int)Math.Round(full.X * share)), Math.Max(2, (int)Math.Round(full.Y * share)));
        if (low.Size != size) low.Size = size;
        var fit = Transform2D.Identity.Scaled(size / seen);
        low.CanvasTransform = fit * root.CanvasTransform;
        sky.Transform = fit;
    }
}
