using Godot;
using SandboxShip.Core;
using SandboxShip.Render;

namespace SandboxShip.Ui;

public partial class Vista : Control
{
    const string GroundCode = $$"""
        shader_type canvas_item;
        render_mode blend_disabled, unshaded;
        {{Cosmos.Noise}}
        void fragment() {
            vec2 warp = vec2(fbm(UV, 4, 5, 11), fbm(UV, 4, 5, 411)) - 0.5;
            float land = fbm(UV + warp * 0.12, 5, 8, 90);
            float cloud = fbm(UV * vec2(1.0, 1.0) + warp * 0.3, 6, 8, 700);
            cloud = smoothstep(0.47, 0.75, cloud) * (0.5 + 0.8 * fbm(UV + warp * 0.2, 24, 5, 1500));
            float ground = smoothstep(0.5, 0.54, land);
            float towns = smoothstep(0.5, 0.72, fbm(UV + warp * 0.1, 12, 4, 2100));
            float webs = pow(1.0 - abs(2.0 * fbm(UV + warp * 0.05, 40, 4, 2500) - 1.0), 6.0);
            float sparks = pow(noise(UV * 512.0 + warp * 60.0, 512, 3100) * 0.55 + noise(UV * 300.0 - warp.yx * 45.0, 300, 3300) * 0.45, 6.0) * 1.9;
            float lamps = ground * towns * (0.25 * webs + 1.6 * sparks * (0.3 + webs));
            COLOR = vec4(land, clamp(cloud, 0.0, 1.0), clamp(lamps, 0.0, 1.0), 1.0);
        }
        """;

    const string SkyCode = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform sampler2D nebula : filter_linear, repeat_enable;
        uniform sampler2D stars : filter_linear, repeat_enable;
        uniform sampler2D ground : filter_linear, repeat_enable;
        uniform float aspect = 1.78;
        uniform float dawn = 0.0;
        uniform float drift = 0.0;
        uniform float bright = 1.0;
        const float R = 2.5;
        const vec2 MIDDLE = vec2(-0.1, 2.76);
        const vec2 WAY = vec2(0.196, -0.9806);
        float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        void fragment() {
            vec2 p = (UV - 0.5) * vec2(aspect, 1.0);
            vec2 q = p - MIDDLE;
            float r = length(q);
            vec2 out_ = q / r;
            float along = dot(out_, WAY);
            float wide = 1.0 - along;
            float px = fwidth(p.y);
            float rise = mix(-0.09, 0.022, dawn);
            vec2 sun = MIDDLE + WAY * (R + rise);
            vec2 s = p - sun;
            float far = length(s);
            float clear_ = smoothstep(-0.012, 0.03, rise);
            float power = smoothstep(0.0, 1.0, dawn);

            vec2 sky = p * 0.42 + vec2(0.18 + drift * 0.02, 0.31);
            vec3 c = texture(nebula, sky).rgb;
            c = c * c * 1.5 + c * 0.28;
            vec4 star = texture(stars, p * 0.6 + vec2(drift * 0.03, 0.1));
            c += star.rgb * star.a * (1.0 - 0.6 * power * exp(-far * 1.6));

            float high = max(r - R, 0.0);
            float near_sun = exp(-wide * mix(260.0, 46.0, power));
            float ring = exp(-wide * mix(40.0, 7.0, power));
            float air = exp(-high * 34.0);
            float haze = exp(-high * 95.0);
            vec3 blue = vec3(0.16, 0.42, 0.95), warm = vec3(1.0, 0.5, 0.2);
            c += blue * air * ring * (0.10 + 0.55 * power);
            c += mix(blue, vec3(0.75, 0.88, 1.0), 0.5) * haze * ring * (0.15 + 0.75 * power);
            c += warm * exp(-high * 60.0) * near_sun * (0.25 + 0.9 * power);

            if (r < R + px) {
                vec3 n = vec3(q / R, sqrt(max(1.0 - r * r / (R * R), 0.0)));
                float t = 1.05, co = cos(t), si = sin(t);
                vec3 m = vec3(n.x, n.y * co + n.z * si, -n.y * si + n.z * co);
                vec2 map = vec2(atan(m.x, m.z) + drift * 0.035, asin(clamp(m.y, -1.0, 1.0))) * 0.8;
                vec3 g = texture(ground, map).rgb;
                vec3 fine = texture(ground, map * 4.0 + 0.37).rgb;
                float veil = texture(ground, map + vec2(0.003, -0.004)).g;
                float land = smoothstep(0.49, 0.53, g.r + (fine.r - 0.5) * 0.12);
                float cloud = clamp(g.g * (0.65 + 0.8 * fine.r), 0.0, 1.0);
                float day = along - n.z * mix(13.0, 3.6, dawn) - wide * mix(9.0, 2.0, dawn);
                float lit = smoothstep(-0.1, 1.0, day) * (0.35 + 0.65 * power);
                float dusk = exp(-pow((day - 0.1) * 3.0, 2.0));
                vec3 sea = vec3(0.012, 0.045, 0.1), soil = mix(vec3(0.07, 0.085, 0.05), vec3(0.2, 0.15, 0.09), fine.r);
                vec3 face = mix(sea, soil, land);
                face = mix(face, vec3(0.62, 0.68, 0.76), cloud * 0.85);
                face *= 1.0 - 0.45 * veil * (1.0 - cloud);
                vec3 light = mix(vec3(1.0, 0.45, 0.2), vec3(1.0, 0.9, 0.78), smoothstep(0.0, 0.7, day));
                vec3 disc = face * light * lit * 1.5;
                disc += face * vec3(0.05, 0.085, 0.16) * 0.55;
                disc += vec3(1.0, 0.62, 0.26) * g.b * (1.0 - 0.8 * cloud) * (1.0 - smoothstep(-0.5, 0.15, day)) * 1.5 * smoothstep(0.0, 0.3, n.z);
                disc += warm * dusk * cloud * 0.22 * ring;
                float rim = pow(1.0 - n.z, 4.0);
                disc += blue * rim * ring * (0.12 + 0.75 * power);
                disc += mix(warm, vec3(1.0, 0.9, 0.75), 0.35) * pow(1.0 - n.z, 9.0) * near_sun * (0.3 + 1.0 * power);
                c = mix(disc, c, smoothstep(R - px, R + px, r));
            }

            float disc_ = smoothstep(0.031, 0.017, far) * smoothstep(R - px, R + px * 2.0, r);
            float halo = 0.0045 / (far * far + 0.004) + 0.10 * exp(-far * 3.2);
            c += vec3(1.0, 0.72, 0.42) * halo * clear_ * 0.62;
            c += vec3(1.0, 0.97, 0.9) * disc_ * 2.0;
            float streak = exp(-abs(s.y) * 210.0) * exp(-abs(s.x) * 2.1);
            c += vec3(0.55, 0.72, 1.0) * streak * clear_ * 0.75;
            vec2 eye = -sun;
            for (int i = 0; i < 3; i++) {
                float f = i == 0 ? 0.55 : i == 1 ? 1.25 : 1.75, size = i == 0 ? 0.035 : i == 1 ? 0.075 : 0.022;
                float ghost = length(p - (sun + eye * f));
                c += (i == 1 ? vec3(0.2, 0.45, 0.9) : vec3(0.9, 0.55, 0.25)) * smoothstep(size, size * 0.8, ghost) * 0.035 * clear_;
            }

            c *= 1.0 - 0.42 * smoothstep(0.35, 1.15, length(p * vec2(0.85, 1.0)));
            c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14) * 1.12;
            c += (hash(UV * 971.0 + fract(TIME)) - 0.5) * 0.014;
            COLOR = vec4(clamp(c * bright, 0.0, 1.0), 1.0);
        }
        """;

    sealed record Hull(Node2D Node, Sprite2D Fire, Vector2 Lane, float Lead, float Size);

    static readonly (string Ship, float X, float Y, float Lead, float Size, bool Flip)[] formation =
    [
        ("frigate", -0.62f, 0.03f, 2.3f, 0.36f, true), ("frigate", 0.75f, 0.04f, 2.1f, 0.36f, false),
        ("cruiser", 0.88f, 0.1f, 1.5f, 0.66f, false), ("cruiser", -0.78f, 0.13f, 1.4f, 0.66f, true),
        ("fighter", -0.36f, 0.02f, 1.3f, 0.14f, true), ("fighter", -0.27f, 0.05f, 1.22f, 0.14f, true), ("fighter", -0.45f, 0.055f, 1.2f, 0.14f, true),
        ("flagship", 0.13f, 0.14f, 1, 1.12f, false),
        ("frigate", -0.5f, 0.27f, 0.92f, 0.36f, true), ("fighter", 0.62f, 0.2f, 0.88f, 0.14f, false), ("fighter", 0.72f, 0.23f, 0.84f, 0.14f, false),
    ];

    const double Near = 0.7, Pace = 0.135, Far = 9, Again = 23;

    readonly ColorRect sky = new() { MouseFilter = MouseFilterEnum.Ignore };
    readonly ShaderMaterial look = Cosmos.Material(SkyCode);
    readonly Node2D fleet = new();
    readonly CanvasItemMaterial add = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
    readonly List<Hull> hulls = [];
    double sailed, drift;

    public float Dawn { set => look.SetShaderParameter("dawn", value); }
    public float Bright
    {
        set
        {
            look.SetShaderParameter("bright", value);
            fleet.Modulate = new Color(value, value, value);
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        SkyPaint paint = Cosmos.Dawn with { Light = 0.7f };
        var ground = Cosmos.Baked(new ShaderMaterial { Shader = new Shader { Code = GroundCode } }, 2048);
        var nebula = Cosmos.Nebula(paint, 5);
        var stars = Cosmos.Stars(paint, 8, 40, 0.3f);
        foreach (var (view, name) in new[] { (ground, "ground"), (nebula, "nebula"), (stars, "stars") })
        {
            AddChild(view);
            look.SetShaderParameter(name, view.GetTexture());
        }
        sky.Material = look;
        sky.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(sky);
        AddChild(fleet);
        Resized += Fit;
        Fit();
    }

    void Fit() => look.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));

    public void Launch()
    {
        if (hulls.Count > 0 || Settings.Current.ReduceMotion) return;
        foreach (var (ship, x, y, lead, size, flip) in formation)
        {
            Sprite2D Part(string file, Material? material) => new()
            {
                Texture = GD.Load<Texture2D>($"res://assets/fleet/{file}.webp"), FlipH = flip, Material = material, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            };
            var node = new Node2D { Visible = false };
            var fire = Part($"{ship}-light", add);
            node.AddChild(Part(ship, null));
            node.AddChild(fire);
            fleet.AddChild(node);
            hulls.Add(new Hull(node, fire, new Vector2(x, y), lead, size));
        }
    }

    public override void _Process(double delta)
    {
        if (!Settings.Current.ReduceMotion) drift += delta;
        look.SetShaderParameter("drift", drift);
        if (hulls.Count == 0) return;
        sailed = (sailed + delta) % Again;
        var goal = new Vector2(Size.X / 2 + 0.375f * Size.Y, 0.79f * Size.Y);
        for (var i = 0; i < hulls.Count; i++)
        {
            var h = hulls[i];
            var z = (float)(Near * h.Lead * Math.Exp(Pace * sailed));
            var sway = new Vector2(MathF.Sin((float)sailed * 0.7f + i * 1.9f), MathF.Cos((float)sailed * 0.9f + i * 2.3f)) * 0.004f;
            var alpha = Math.Clamp(((float)Far - z) / 4, 0, 1) * Math.Clamp((float)(Again - sailed), 0, 1);
            h.Node.Visible = alpha > 0;
            var climb = new Vector2(0, 0.9f * MathF.Exp(-1.5f * (float)sailed));
            h.Node.Position = goal + (h.Lane + sway + climb) * Size.Y / z;
            h.Node.Scale = Vector2.One * (h.Size * Size.Y / z / h.Fire.Texture.GetWidth());
            var haze = Math.Clamp((z - 1) / 7, 0, 1);
            h.Node.Modulate = new Color(0.78f - 0.14f * haze, 0.82f - 0.12f * haze, 0.92f - 0.05f * haze, alpha);
            h.Fire.SelfModulate = Colors.White with { A = 0.86f + 0.14f * MathF.Sin((float)sailed * 23 + i * 2.1f) * MathF.Sin((float)sailed * 9 + i) };
        }
    }
}
