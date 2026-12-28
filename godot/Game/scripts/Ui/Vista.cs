using Godot;
using SandboxShip.Core;
using SandboxShip.Render;

namespace SandboxShip.Ui;

public partial class Vista : Control
{
    const string SkyCode = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform sampler2D nebula : filter_linear_mipmap, repeat_disable;
        uniform sampler2D ground : filter_linear_mipmap_anisotropic, repeat_enable;
        uniform float aspect = 1.78;
        uniform float dawn = 0.0;
        uniform float drift = 0.0;
        uniform float bright = 1.0;
        uniform float leave = 0.0;
        const float R = 2.5;
        const vec2 CENTRE = vec2(-0.1, 2.76);
        const vec2 WAY = vec2(0.196, -0.9806);
        float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        void fragment() {
            vec2 p = (UV - 0.5) * vec2(aspect, 1.0);
            vec2 middle = CENTRE + vec2(0.0, 0.42 * leave);
            vec2 q = p - middle;
            float r = length(q);
            vec2 out_ = q / r;
            float along = dot(out_, WAY);
            float wide = 1.0 - along;
            float px = fwidth(p.y);
            float rise = mix(-0.09, 0.022, dawn);
            vec2 sun = middle + WAY * (R + rise);
            vec2 s = p - sun;
            float far = length(s);
            float clear_ = smoothstep(-0.012, 0.03, rise);
            float power = smoothstep(0.0, 1.0, dawn);

            float cover = max(aspect, 1.778);
            vec2 sky = 0.5 + p / vec2(cover, cover / 1.778) * (0.95 - 0.07 * leave) + vec2(sin(drift * 0.025) * 0.022, cos(drift * 0.019) * 0.012 - 0.012 - 0.035 * leave);
            vec3 c = texture(nebula, sky).rgb;
            c = c * c * (0.62 + 0.2 * power) + c * 0.06;
            c *= 1.0 - 0.5 * power * exp(-far * 2.2);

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
                vec2 map = vec2((atan(m.x, m.z) + drift * 0.012) * 0.5 + 0.17, (asin(clamp(m.y, -1.0, 1.0)) + 0.55) * 2.0);
                vec4 g = texture(ground, map);
                vec3 face = g.rgb * g.rgb;
                float lamps = g.a * g.a;
                float pale = smoothstep(0.12, 0.6, min(face.r, face.b));
                float day = along - n.z * mix(13.0, 3.05, dawn) - wide * mix(9.0, 2.0, dawn);
                float lit = smoothstep(-0.1, 1.0, day) * (0.35 + 0.65 * power);
                float dusk = exp(-pow((day - 0.1) * 3.0, 2.0));
                vec3 light = mix(vec3(1.0, 0.45, 0.2), vec3(1.0, 0.9, 0.78), smoothstep(0.0, 0.7, day));
                vec3 disc = face * light * lit * 2.1;
                disc += face * vec3(0.05, 0.085, 0.16) * 0.8;
                disc += mix(vec3(1.0, 0.5, 0.16), vec3(1.0, 0.84, 0.6), lamps) * lamps * (1.0 - smoothstep(-0.5, 0.15, day)) * 1.7 * smoothstep(0.0, 0.22, n.z);
                disc += warm * dusk * pale * 0.3 * ring;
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

            c *= 1.0 - 0.3 * smoothstep(0.45, 1.15, length(p * vec2(0.85, 1.0)));
            c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14) * 1.12;
            c += (hash(UV * 971.0 + fract(TIME)) - 0.5) * 0.005;
            COLOR = vec4(clamp(c * bright, 0.0, 1.0), COLOR.a);
        }
        """;

    readonly ColorRect sky = new() { MouseFilter = MouseFilterEnum.Ignore };
    readonly ShaderMaterial look = Cosmos.Material(SkyCode);
    double drift;

    public float Dawn { set => look.SetShaderParameter("dawn", value); }
    public float Leave { set => look.SetShaderParameter("leave", value); }
    public float Bright { set => look.SetShaderParameter("bright", value); }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        look.SetShaderParameter("nebula", GD.Load<Texture2D>("res://assets/opening/sky.webp"));
        look.SetShaderParameter("ground", GD.Load<Texture2D>("res://assets/opening/planet.webp"));
        sky.Material = look;
        sky.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(sky);
        Resized += Fit;
        Fit();
    }

    void Fit() => look.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));

    public override void _Process(double delta)
    {
        if (Settings.Current.ReduceMotion) return;
        drift += delta;
        look.SetShaderParameter("drift", drift);
    }
}
