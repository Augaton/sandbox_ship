using Godot;
using SandboxShip.Core;
using SandboxShip.Render;

namespace SandboxShip.Campaign;

public partial class PlanetRing : Sprite2D
{
    public readonly record struct State(double Radius, Color Owner, bool Owned, int Picked, Color Taker, double Taken, Color Suitor, double Courted, bool Battle);

    const float Margin = 30;

    const string Code = """
        shader_type canvas_item;
        render_mode blend_premul_alpha, unshaded;
        uniform float radius = 20.0;
        uniform float extent = 50.0;
        uniform vec4 owner;
        uniform float owned = 0.0;
        uniform float picked = 0.0;
        uniform vec3 accent;
        uniform vec3 alarm;
        uniform vec4 taker;
        uniform float taken = 0.0;
        uniform vec4 suitor;
        uniform float courted = 0.0;
        uniform float battle = 0.0;
        uniform float motion = 1.0;
        float band(float r, float at, float half_wide) { return clamp(half_wide + 0.5 - abs(r - at), 0.0, 1.0); }
        float glow(float r, float at, float wide) { float d = (r - at) / wide; return exp(-d * d); }
        void over(inout vec4 c, vec3 tint, float a) { c = vec4(tint * a, a) + c * (1.0 - a); }
        void gauge(inout vec4 c, float r, float turn, float at, float half_wide, vec4 tint, float done) {
            over(c, vec3(0.02, 0.03, 0.05), band(r, at, half_wide + 1.0) * 0.75 * tint.a);
            float soft = 0.5 / (TAU * at);
            float on = smoothstep(done + soft, done - soft, turn) * step(0.001, done);
            over(c, mix(tint.rgb, vec3(1.0), 0.15), band(r, at, half_wide) * (0.16 + 0.84 * on) * tint.a);
            float away = abs(turn - done);
            away = min(away, 1.0 - away) * TAU * at;
            c.rgb += mix(tint.rgb, vec3(1.0), 0.5) * exp(-(away * away + (r - at) * (r - at)) / 9.0) * 0.9 * tint.a;
        }
        void fragment() {
            vec2 p = (UV * 2.0 - 1.0) * extent;
            float r = length(p);
            float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
            float t = TIME * motion;
            vec4 c = vec4(0.0);
            float line = radius + 4.0;
            float sun = 0.5 + 0.5 * dot(p / max(r, 0.001), normalize(vec2(-0.55, -0.62)));
            if (owned > 0.5) {
                float wave = 0.5 + 0.5 * cos((turn - t / 14.0) * TAU * 3.0);
                wave = wave * wave * wave;
                c.rgb += owner.rgb * glow(r, line, 5.5) * (0.26 + 0.24 * wave) * owner.a;
                over(c, vec3(0.02, 0.03, 0.05), band(r, line, 2.1) * 0.7 * owner.a);
                over(c, mix(owner.rgb * (0.62 + 0.45 * sun), vec3(1.0), 0.4 * wave), band(r, line, 1.1) * owner.a);
            } else {
                float count = max(12.0, floor(line * TAU / 9.0));
                float dash = abs(fract(turn * count) - 0.5) * TAU * line / count;
                over(c, owner.rgb * (0.7 + 0.4 * sun), band(r, line, 0.6) * clamp(2.6 - dash, 0.0, 1.0) * owner.a);
            }
            if (taken > 0.0) gauge(c, r, turn, radius + 9.0, 1.6, taker, taken);
            if (courted > 0.0) gauge(c, r, turn, radius + 13.5, 0.8, suitor, courted);
            if (picked > 0.0) {
                float at = radius + 13.0 + (picked > 1.5 ? 1.2 * sin(t * 3.0) : 0.0);
                float arc = abs(fract(turn * 4.0) - 0.5) / 4.0 * TAU * at;
                float reach = at * (picked > 2.5 ? 0.46 : 0.36);
                float a = clamp(reach - arc, 0.0, 1.0);
                float strong = picked > 1.5 ? 1.0 : 0.6;
                c.rgb += accent * glow(r, at, 4.0) * 0.3 * smoothstep(reach + 5.0, reach - 3.0, arc) * strong;
                over(c, accent, band(r, at, picked > 2.5 ? 1.5 : picked > 1.5 ? 1.0 : 0.4) * a * strong);
                over(c, accent, clamp(1.6 - abs(arc - reach + 1.0), 0.0, 1.0) * clamp(2.5 - abs(r - at + 2.0), 0.0, 1.0) * strong);
            }
            if (battle > 0.5) {
                float beat = motion > 0.5 ? fract(t * 0.8) : 0.4;
                c.rgb += alarm * glow(r, line, 9.0) * (0.35 + 0.25 * sin(t * 6.0));
                float out_ = radius + 6.0 + 19.0 * beat;
                over(c, alarm, band(r, out_, 1.0) * (1.0 - beat));
                float ticks = abs(fract(turn * 12.0 + t * 0.12) - 0.5) / 12.0 * TAU * (radius + 18.0);
                over(c, alarm, band(r, radius + 18.0, 2.2) * clamp(1.6 - ticks, 0.0, 1.0));
            }
            COLOR = c;
        }
        """;

    readonly ShaderMaterial look = Cosmos.Material(Code);
    State? last;

    public PlanetRing()
    {
        Texture = Cosmos.White;
        Material = look;
        look.SetShaderParameter("accent", Cosmos.Rgb(Palette.Accent));
        look.SetShaderParameter("alarm", Cosmos.Rgb(Palette.Danger));
        look.SetShaderParameter("motion", Settings.Current.ReduceMotion ? 0f : 1f);
    }

    public void Show(State s)
    {
        if (s == last) return;
        last = s;
        var extent = (float)s.Radius + Margin;
        Scale = new Vector2(extent * 2, extent * 2);
        look.SetShaderParameter("extent", extent);
        look.SetShaderParameter("radius", (float)s.Radius);
        look.SetShaderParameter("owner", s.Owner);
        look.SetShaderParameter("owned", s.Owned ? 1f : 0f);
        look.SetShaderParameter("picked", (float)s.Picked);
        look.SetShaderParameter("taker", s.Taker);
        look.SetShaderParameter("taken", (float)s.Taken);
        look.SetShaderParameter("suitor", s.Suitor);
        look.SetShaderParameter("courted", (float)s.Courted);
        look.SetShaderParameter("battle", s.Battle ? 1f : 0f);
    }
}
