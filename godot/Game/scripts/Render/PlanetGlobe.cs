using Godot;

namespace SandboxShip.Render;

public enum PlanetKind { Terran, Ocean, Desert, Ice, Lava, Gas, Barren, Toxic }

public partial class PlanetGlobe : Sprite2D
{
    sealed record Look(string Low, string Coast, string Ground, string High, string Peak, string Air, float Sea, float Clouds, float Caps, float Bands, float Fire, float Rough);

    static readonly Dictionary<PlanetKind, Look> looks = new()
    {
        [PlanetKind.Terran] = new("#12305e", "#2a6a9a", "#3f7a3c", "#8a7a48", "#cfc8b4", "#6fb8ff", 0.52f, 0.55f, 0.84f, 0, 0, 1),
        [PlanetKind.Ocean] = new("#0c2a5c", "#1d5a94", "#2f8a9c", "#7ab88c", "#d8e8d0", "#74d0ff", 0.64f, 0.7f, 0.9f, 0, 0, 1),
        [PlanetKind.Desert] = new("#5c2e1c", "#8c4c2a", "#b87840", "#d8a868", "#f0d8a0", "#ffc890", 0, 0.18f, 0.96f, 0, 0, 1),
        [PlanetKind.Ice] = new("#38608c", "#6c9cc0", "#a8cce0", "#d4e8f0", "#ffffff", "#b0e4ff", 0.38f, 0.3f, 0.6f, 0, 0, 0.8f),
        [PlanetKind.Lava] = new("#1c1014", "#2c181a", "#40221e", "#583028", "#7a4636", "#ff7a3c", 0, 0, 2, 0, 1, 1.2f),
        [PlanetKind.Gas] = new("#6a4030", "#a06c48", "#d0a070", "#ecd0a0", "#fff0d0", "#ffd8a0", 0, 0, 2, 1, 0, 0.6f),
        [PlanetKind.Barren] = new("#34343c", "#54545c", "#76747a", "#9a969a", "#c0bcbc", "#8890a0", 0, 0, 2, 0, 0, 1.4f),
        [PlanetKind.Toxic] = new("#2a3418", "#4c5c20", "#7a8c2c", "#a8b84c", "#dce890", "#c0f060", 0.4f, 0.75f, 2, 0, 0, 0.8f),
    };

    const string Code = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform vec3 c0; uniform vec3 c1; uniform vec3 c2; uniform vec3 c3; uniform vec3 c4;
        uniform vec3 air;
        uniform vec3 sun = vec3(-0.55, -0.62, 0.42);
        uniform float sea;
        uniform float clouds;
        uniform float caps;
        uniform float bands;
        uniform float fire;
        uniform float rough;
        uniform float seed;
        uniform float pixels = 100.0;
        uniform float extent = 1.3;
        uniform float ring = 0.0;
        uniform vec3 ring_tint = vec3(0.8, 0.7, 0.55);
        uniform float tilt = 0.35;
        uniform float turn = 0.05;
        uniform bool smooth_look = false;
        uniform int detail = 5;
        float steps(float v, float n, float dots) { return smooth_look ? v : floor(v * n + 0.5 + dots) / n; }
        float hash(vec3 p) {
            p = fract(p * 0.3183099 + 0.1);
            p *= 17.0;
            return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
        }
        float noise(vec3 x) {
            vec3 i = floor(x), f = fract(x);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
                mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
        }
        float fbm(vec3 p, int octaves) {
            float sum = 0.0, amp = 0.5;
            for (int i = 0; i < octaves; i++) {
                sum += amp * noise(p);
                p = p * 2.03 + 7.1;
                amp *= 0.5;
            }
            return sum / (1.0 - amp * 2.0);
        }
        float bayer(vec2 at) {
            ivec2 p = ivec2(at) & ivec2(3);
            int m[16] = int[](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
            return (float(m[p.y * 4 + p.x]) + 0.5) / 16.0 - 0.5;
        }
        vec3 ramp(float h) {
            vec3 c = mix(c0, c1, smoothstep(0.0, 0.25, h));
            c = mix(c, c2, smoothstep(0.25, 0.42, h));
            c = mix(c, c3, smoothstep(0.48, 0.68, h));
            return mix(c, c4, smoothstep(0.74, 0.95, h));
        }
        varying flat vec4 shade;
        void vertex() { shade = COLOR; }
        void fragment() {
            vec2 px = floor(UV * pixels);
            vec2 p = ((smooth_look ? UV : (px + 0.5) / pixels) * 2.0 - 1.0) * extent;
            float wide = smooth_look ? fwidth(p.x) : 0.0;
            float dots = bayer(px);
            float r = length(p);
            vec3 light = normalize(sun);
            vec4 c = vec4(0.0);
            float side = dot(p / max(r, 0.001), light.xy / length(light.xy));
            if (r < 1.0 + wide) {
                vec3 n = vec3(p, sqrt(max(0.0, 1.0 - r * r)));
                float ct = cos(tilt), st = sin(tilt);
                vec3 q = vec3(n.x * ct + n.y * st, n.y * ct - n.x * st, n.z);
                float spin = TIME * turn + seed;
                float cs = cos(spin), sn = sin(spin);
                vec3 g = vec3(q.x * cs + q.z * sn, q.y, q.z * cs - q.x * sn);
                vec3 at = g * 1.9 * rough + seed * 3.7;
                float h;
                if (bands > 0.0) {
                    float wave = fbm(g * vec3(2.0, 5.0, 2.0) + seed, 4) - 0.5;
                    float y = g.y * 5.5 + wave * 1.1;
                    h = 0.5 + 0.32 * sin(y * 2.1 + seed) + 0.2 * sin(y * 5.3 + seed * 2.0) + wave * 0.35;
                    vec2 storm = vec2(atan(g.z, g.x) - 1.0, (g.y - 0.32) * 2.6);
                    h = mix(h, 0.05, smoothstep(0.34, 0.2, length(storm)) * 0.8);
                } else {
                    h = fbm(at + 0.7 * fbm(at * 1.6, 3), detail);
                    h = clamp((h - 0.5) * 2.0 + 0.5, 0.0, 1.0);
                }
                float bump = 0.0;
                if (bands <= 0.0 && h > sea) bump = (h - clamp((fbm(at + 0.7 * fbm(at * 1.6, 3) + vec3(-0.09, -0.09, 0.03), detail) - 0.5) * 2.0 + 0.5, 0.0, 1.0)) * 1.6;
                bool water = h < sea;
                vec3 ground = ramp(sea > 0.0 ? 0.3 + 0.7 * max(0.0, h - sea) / (1.0 - sea) : h);
                float shore = smooth_look ? 0.015 : 0.00001;
                if (sea > 0.0) ground = mix(mix(c0, c1, smoothstep(sea - 0.22, sea, h)), ground, smoothstep(sea - shore, sea + shore, h));
                float ice = smoothstep(caps - 0.03, caps + 0.03, abs(g.y) + (h - 0.5) * 0.25);
                ground = mix(ground, vec3(0.88, 0.94, 1.0), ice);
                float day = dot(n, light) + bump;
                float gleam = water ? pow(max(0.0, dot(reflect(-light, n), vec3(0.0, 0.0, 1.0))), 14.0) * 0.55 : 0.0;
                float cover = 0.0;
                if (clouds > 0.0) {
                    vec3 drift = vec3(g.x * cos(spin * 0.2) + g.z * sin(spin * 0.2), g.y * 1.7, g.z * cos(spin * 0.2) - g.x * sin(spin * 0.2)) * 2.6 + seed;
                    cover = smoothstep(0.72 - clouds * 0.32, 0.86 - clouds * 0.2, fbm(drift + 0.6 * fbm(drift * 2.0, 3), 4));
                }
                float lit = smoothstep(-0.18, 0.85, day);
                lit = clamp(steps(lit, 9.0, dots), 0.0, 1.0);
                vec3 warm = mix(vec3(0.75, 0.4, 0.45), vec3(1.0), smoothstep(0.05, 0.5, lit));
                vec3 col = (ground + gleam) * (0.05 + 1.12 * lit * warm);
                vec3 veil = mix(vec3(0.96, 0.97, 1.0), air, 0.18) * (0.06 + 1.05 * lit * warm);
                col = mix(col, veil, steps(cover * 0.85, 4.0, dots));
                if (fire > 0.0) {
                    float crack = pow(1.0 - abs(2.0 * fbm(at * 1.7 + 4.0, 4) - 1.0), 9.0);
                    crack = max(crack, smoothstep(0.36, 0.22, h));
                    crack = steps(crack, 5.0, dots);
                    col += mix(vec3(0.75, 0.13, 0.03), vec3(1.0, 0.72, 0.25), crack) * crack * fire * (1.0 - 0.35 * lit);
                }
                float rim = pow(1.0 - n.z, 3.0) * smoothstep(-0.35, 0.6, dot(n, light));
                col += air * steps(rim * 0.75, 8.0, dots);
                if (ring > 0.0) {
                    vec2 e = vec2(p.x * ct + p.y * st, (p.y * ct - p.x * st) / 0.28) - light.xy * 0.35;
                    float er = length(e);
                    col *= 1.0 - 0.45 * smoothstep(1.35, 1.45, er) * smoothstep(2.15, 2.0, er) * step(e.y, 0.0);
                }
                c = vec4(col, 1.0);
            }
            float ball = smooth_look ? clamp((1.0 - r) / wide + 0.5, 0.0, 1.0) : step(r, 0.99999);
            if (ball < 1.0) {
                float halo = exp(-(r - 1.0) * 15.0) * (0.2 + 0.8 * smoothstep(-0.6, 0.8, side)) * 0.6 * smoothstep(extent, 1.0, r);
                halo = steps(halo, 10.0, dots);
                c = mix(vec4(air, clamp(halo, 0.0, 1.0)), c, ball);
            }
            if (ring > 0.0) {
                float ct = cos(tilt), st = sin(tilt);
                vec2 e = vec2(p.x * ct + p.y * st, (p.y * ct - p.x * st) / 0.28);
                float er = length(e);
                if (er > 1.35 && er < 2.15 && (r >= 1.0 || e.y > 0.0)) {
                    float grain = 0.55 + 0.45 * sin(er * 46.0 + seed) * sin(er * 17.0) * (1.0 - 0.85 * smoothstep(0.012, 0.04, wide));
                    float gap = smoothstep(0.0, 0.03, abs(er - 1.82));
                    float a = grain * gap * smoothstep(1.35, 1.42, er) * smoothstep(2.15, 2.02, er) * ring;
                    a = clamp(steps(a, 7.0, dots), 0.0, 1.0);
                    vec2 back = p - light.xy / length(light.xy) * dot(p, light.xy / length(light.xy));
                    float dark = dot(p, light.xy) < 0.0 && r >= 1.0 ? mix(0.25, 1.0, smoothstep(0.9, 1.04, length(back))) : 1.0;
                    c = vec4(mix(c.rgb * c.a, ring_tint * dark, a) / max(mix(c.a, 1.0, a), 0.001), mix(c.a, 1.0, a));
                }
            }
            COLOR = c * shade;
        }
        """;

    readonly ShaderMaterial look;
    readonly float extent;
    readonly bool earth;

    public PlanetGlobe() : this(PlanetKind.Terran, 1) { }

    public PlanetGlobe(PlanetKind kind, int seed, bool ringed = false, Color? hue = null)
    {
        var l = looks[kind];
        look = Cosmos.Material(Code);
        if (kind == PlanetKind.Terran && !ringed && hue is null && PlanetView.On(this, seed * 0.13 % 1, !Core.Settings.Current.ReduceMotion) is { } map)
        {
            (earth, Texture) = (true, map);
            return;
        }
        extent = ringed ? 2.2f : 1.35f;
        Color Shade(string hex) => hue is { } h ? new Color(hex).Lerp(h * new Color(hex).Luminance * 1.55f, 0.75f) : new Color(hex);
        string[] ramp = [l.Low, l.Coast, l.Ground, l.High, l.Peak];
        for (var i = 0; i < ramp.Length; i++) look.SetShaderParameter($"c{i}", Cosmos.Rgb(Shade(ramp[i])));
        look.SetShaderParameter("air", Cosmos.Rgb(hue is { } tone ? tone.Lightened(0.3f) : new Color(l.Air)));
        look.SetShaderParameter("sea", l.Sea);
        look.SetShaderParameter("clouds", l.Clouds);
        look.SetShaderParameter("caps", l.Caps);
        look.SetShaderParameter("bands", l.Bands);
        look.SetShaderParameter("fire", l.Fire);
        look.SetShaderParameter("rough", l.Rough);
        look.SetShaderParameter("seed", (float)((seed * 0.618034 % 1 + 1) % 1 * 20));
        look.SetShaderParameter("extent", extent);
        look.SetShaderParameter("ring", ringed ? 0.9f : 0f);
        look.SetShaderParameter("ring_tint", Cosmos.Rgb(Shade(l.High)));
        look.SetShaderParameter("tilt", -0.45f + (seed & 7) * 0.11f);
        look.SetShaderParameter("turn", Core.Settings.Current.ReduceMotion ? 0f : 0.05f);
        Texture = Cosmos.White;
        Material = look;
    }

    public void LitFrom(Vector2 way) => look.SetShaderParameter("sun", new Vector3(way.X, way.Y, 0.5f));

    public void Size(double radius, double pixel = 2)
    {
        if (earth)
        {
            Scale = Vector2.One * (float)(radius / PlanetView.Radius);
            return;
        }
        var side = (float)(radius * 2 * extent);
        Scale = new Vector2(side, side);
        look.SetShaderParameter("pixels", Mathf.Max(8, Mathf.Round(side / (float)pixel)));
        if (Assets.SmoothNow) look.SetShaderParameter("detail", Math.Clamp((int)Math.Round(Math.Log2(radius / 2.5)), 2, 6));
    }
}
