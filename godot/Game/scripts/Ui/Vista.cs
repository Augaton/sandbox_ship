using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim.Data;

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

    sealed class Hull(Node2D node, double x, double back, double speed, float size, IReadOnlyList<Vector3> nozzles)
    {
        public readonly Node2D Node = node;
        public readonly double X = x, Back = back, Speed = speed;
        public readonly float Size = size;
        public readonly IReadOnlyList<Vector3> Nozzles = nozzles;
        public float K, Alpha;
        public Vector2 At;
    }

    static readonly (ShipClass Class, double X, double Back)[] formation =
    [
        (ShipClass.Titan, 0.5, 0), (ShipClass.Dreadnought, -1.45, 0.55), (ShipClass.Dreadnought, 2.15, 0.8),
        (ShipClass.Battlecruiser, -0.55, 1.6), (ShipClass.Battlecruiser, 1.55, 1.9), (ShipClass.Frigate, -2.3, 1.7), (ShipClass.Frigate, 3.0, 2.1),
        (ShipClass.Frigate, 0.45, 2.7), (ShipClass.Fighter, -1.0, -0.5), (ShipClass.Fighter, -0.72, -0.8), (ShipClass.Fighter, -1.28, -0.8),
        (ShipClass.Fighter, 1.55, -0.4), (ShipClass.Fighter, 1.83, -0.7), (ShipClass.Fighter, 1.27, -0.7),
    ];

    const float Flat = 0.44f;

    readonly ColorRect sky = new() { MouseFilter = MouseFilterEnum.Ignore };
    readonly ShaderMaterial look = Cosmos.Material(SkyCode);
    readonly Node2D fleet = new();
    readonly Node2D fires = new() { Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
    readonly GlowBatch glows = new();
    readonly List<Hull> hulls = [];
    double sailed, drift;

    public float Dawn { set => look.SetShaderParameter("dawn", value); }
    public float Bright
    {
        set
        {
            look.SetShaderParameter("bright", value);
            fleet.Modulate = fires.Modulate = new Color(value, value, value);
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
        AddChild(fires);
        AddChild(fleet);
        fires.Draw += Burn;
        Resized += Fit;
        Fit();
    }

    void Fit() => look.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));

    public void Launch()
    {
        if (hulls.Count > 0 || Settings.Current.ReduceMotion) return;
        foreach (var (cls, x, back) in formation)
        {
            var art = Assets.ShipLook(Faction.Nairan, cls);
            var key = art.Layers[0].Key;
            var node = new Node2D { Material = Assets.Plate(key), Visible = false };
            node.Draw += () => ShipArt.Draw(node, Faction.Nairan, cls, Vector2.Zero, 1, -Math.PI / 2);
            fleet.AddChild(node);
            var unit = (float)(Ships.Defs[cls].Radius * 2 * art.Layers[0].Size / Assets.OpaqueSize(key));
            var frame = new Vector2(Assets.FrameWidth(key) ?? 0, Assets.FrameHeight(key) ?? 0) / 2;
            var nozzles = art.Engine is { } e && Assets.FlameOf(e) is { } flame
                ? flame.Nozzles.Select(n => new Vector3(((float)n.X - frame.X) * unit, (flame.Top - frame.Y) * unit, (float)n.W * unit)).ToList() : [];
            hulls.Add(new Hull(node, x, back, 1, (float)Ships.Defs[cls].Radius, nozzles));
        }
        foreach (var h in hulls.OrderBy(h => h.Size)) fleet.MoveChild(h.Node, -1);
    }

    public override void _Process(double delta)
    {
        if (!Settings.Current.ReduceMotion) drift += delta;
        look.SetShaderParameter("drift", drift);
        if (hulls.Count == 0) return;
        sailed += delta;
        if (hulls.TrueForAll(h => h.Alpha <= 0) && sailed > 6) sailed = -4;
        var goal = new Vector2(Size.X / 2 + 0.36f * Size.Y, 0.8f * Size.Y);
        foreach (var h in hulls)
        {
            var z = 0.55 + (sailed * 0.36 - h.Back * 0.5) * (1 + Math.Max(0, sailed - h.Back) * 0.07);
            h.Node.Visible = z > 0.42;
            if (!h.Node.Visible)
            {
                h.Alpha = 0;
                continue;
            }
            var near = (float)(1 / z);
            h.K = near * Size.Y / 330;
            h.At = goal + new Vector2((float)(h.X - 0.5) * 0.52f - 0.16f, 0.42f) * near * Size.Y;
            h.Alpha = (float)Math.Clamp((9 - z) / 3, 0, 1);
            var shade = Mathf.Lerp(0.72f, 0.34f, Math.Clamp((float)(z - 1) / 5, 0, 1));
            h.Node.Position = h.At;
            h.Node.Scale = new Vector2(h.K, h.K * Flat);
            h.Node.Modulate = new Color(shade * 0.95f, shade, shade * 1.15f, h.Alpha);
        }
        fires.QueueRedraw();
    }

    void Burn()
    {
        foreach (var h in hulls)
        {
            if (h.Alpha <= 0) continue;
            for (var i = 0; i < h.Nozzles.Count; i++)
            {
                var n = h.Nozzles[i];
                var flick = 0.88f + 0.12f * MathF.Sin((float)sailed * 31 + i * 2.1f + h.Size);
                var at = h.At + new Vector2(n.X * h.K, n.Y * h.K * Flat);
                var wide = Math.Max(n.Z * h.K * 0.8f, 1.6f);
                var tail = at + new Vector2(0, wide * 7 * flick);
                glows.Band(at, tail, wide, new Color(0.35f, 0.65f, 1, 0.75f * h.Alpha), new Color(0.2f, 0.4f, 1, 0));
                glows.Spot(at, wide * 4.2f * flick, new Color(0.3f, 0.6f, 1, 0.7f * h.Alpha));
                glows.Spot(at, wide * 1.2f, new Color(0.9f, 0.97f, 1, 0.95f * h.Alpha));
            }
        }
        glows.Flush(fires);
    }
}
