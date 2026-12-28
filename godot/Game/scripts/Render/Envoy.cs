using Godot;
using SandboxShip.Core;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static partial class Envoy
{
    const string Bridge = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform vec3 tint = vec3(0.9, 0.3, 0.2);
        uniform vec3 ember = vec3(1.0, 0.43, 0.09);
        uniform float war = 0.0;
        uniform float seat = 0.3;
        uniform vec2 size = vec2(960.0, 280.0);

        float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
        float noise(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        float grain(vec2 p) { return noise(p) * 0.55 + noise(p * 2.3) * 0.3 + noise(p * 5.1) * 0.15; }

        vec3 bridge(vec2 p) {
            vec3 mood = mix(tint, vec3(1.0, 0.16, 0.08), war * 0.6);
            vec3 c = mix(vec3(0.018, 0.024, 0.036), vec3(0.05, 0.065, 0.09), smoothstep(-1.2, 1.2, p.y));
            vec2 v = p * vec2(0.9, 1.0) + vec2(0.0, -0.1);
            float slant = v.x + 0.22 * v.y;
            float cell = fract(slant / 1.5 + 0.5) - 0.5;
            float bar = abs(abs(cell) - 0.5) * 1.5;
            float pane = smoothstep(0.045, 0.065, bar) * smoothstep(-0.68, -0.655, v.y) * smoothstep(0.98, 0.955, v.y);
            vec3 sky = vec3(0.006, 0.009, 0.018) + mood * 0.09 * pow(grain(p * 0.9 + 4.0), 2.0) + vec3(0.03, 0.05, 0.1) * grain(p * 1.4 + 11.0);
            vec2 g = p * 26.0;
            float star = hash(floor(g));
            sky += vec3(0.85, 0.92, 1.0) * step(0.965, star) * smoothstep(0.32, 0.0, length(fract(g) - 0.5)) * (star - 0.94) * 14.0;
            vec2 o = p - vec2(2.6, -1.15);
            float far = length(o), world = smoothstep(1.262, 1.25, far);
            float day = smoothstep(-0.5, 1.0, dot(normalize(vec3(o, sqrt(max(0.0, 1.6 - far * far)))), normalize(vec3(-0.7, 0.65, 0.25))));
            vec3 land = mix(vec3(0.1, 0.17, 0.24), mood * 0.35 + 0.12, grain(o * 3.0)) + 0.18 * smoothstep(0.55, 0.75, grain(o * vec2(2.0, 6.0) + 7.0));
            sky = mix(sky + vec3(0.25, 0.5, 0.9) * 0.35 * smoothstep(1.5, 1.24, far) * day, land * (0.05 + 1.3 * day), world);
            c = mix(c * (0.75 + 0.35 * noise(p * vec2(3.0, 60.0))), sky, pane);
            float lip = smoothstep(0.02, 0.0, abs(bar - 0.05)) * step(-0.68, v.y) * step(v.y, 0.98);
            c += mood * 0.1 * lip + vec3(0.07, 0.09, 0.12) * smoothstep(0.012, 0.0, abs(v.y + 0.7)) ;
            float lamps = smoothstep(0.035, 0.0, abs(v.y + 0.82)) * step(0.35, fract(v.x * 2.2)) ;
            c += ember * lamps * 0.4;
            return c;
        }

        void fragment() {
            float ratio = size.x / size.y;
            vec2 p = vec2((UV.x - seat) * ratio, 0.5 - UV.y) * 2.0;
            vec3 mood = mix(tint, vec3(1.0, 0.16, 0.08), war * 0.6);
            vec3 c = bridge(p) * 1.15 + mood * 0.16 * exp(-0.9 * dot(p, p));
            vec2 k = UV - 0.5;
            c *= 1.0 - 0.9 * dot(k, k);
            c = c / (1.0 + 0.32 * c);
            COLOR = vec4(pow(max(c, 0.0), vec3(0.86)), 1.0);
        }
        """;

    const string Body = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform sampler2D sheet : filter_linear_mipmap, repeat_disable;
        uniform sampler2D rim : filter_linear_mipmap, repeat_disable;
        uniform vec3 tint = vec3(0.9, 0.3, 0.2);
        uniform vec2 cell = vec2(200.0, 125.0);
        uniform vec4 view = vec4(0.0, 0.0, 1.0, 1.0);
        uniform vec3 pose = vec3(0.0);
        uniform float war = 0.0;
        uniform float breath = 0.0;
        uniform float sway = 0.0;
        const vec2 WHOLE = vec2(720.0, 640.0);
        const vec2 FACE = vec2(240.0, 352.0);
        const vec2 SHEET = vec2(1440.0, 992.0);

        vec4 at(vec2 p, vec2 from, vec2 extent, vec2 dx, vec2 dy) {
            return textureGrad(sheet, (from + clamp(p, vec2(2.0), extent - 2.0)) / SHEET, dx, dy);
        }

        vec4 mood(vec2 p, float side, vec2 dx, vec2 dy) {
            vec4 c = at(p, vec2(side * WHOLE.x, 0.0), WHOLE, dx, dy);
            vec2 f = p - cell;
            vec2 e = min(f, FACE - f);
            float mask = smoothstep(4.0, 26.0, min(e.x, e.y));
            float sum = (pose.x + pose.y + pose.z) * mask;
            if (sum <= 0.0) return c;
            vec4 face = vec4(0.0);
            for (int i = 0; i < 3; i++) {
                if (pose[i] > 0.0) face += pose[i] * at(f, vec2((side * 3.0 + float(i)) * FACE.x, WHOLE.y), FACE, dx, dy);
            }
            return c * (1.0 - sum) + face * mask;
        }

        void fragment() {
            vec2 p = (view.xy + UV * view.zw) * WHOLE;
            float up = 1.0 - smoothstep(0.55 * WHOLE.y, 0.78 * WHOLE.y, p.y);
            float a = sway * up;
            vec2 neck = vec2(cell.x + 0.5 * FACE.x, 0.7 * WHOLE.y);
            p = neck + mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * (p - neck);
            p.y += breath * smoothstep(WHOLE.y, 0.6 * WHOLE.y, p.y);
            vec2 dx = dFdx(p) / SHEET, dy = dFdy(p) / SHEET;
            vec4 c = war < 1.0 ? mood(p, 0.0, dx, dy) : vec4(0.0);
            if (war > 0.0) c = mix(c, mood(p, 1.0, dx, dy), war);
            c.rgb += tint * texture(rim, p / WHOLE).r * 0.22 * c.a;
            vec2 e = min(p, vec2(WHOLE.x - p.x, p.y));
            c.a *= smoothstep(0.0, 6.0, min(e.x, e.y));
            COLOR = c;
        }
        """;

    sealed record Cast(string Name, Vector2 Cell, Rect2 Portrait, Vector3 Ember);

    static readonly Cast[] casts =
    [
        new("klaed", new(200, 125), new(0.22f, 0.10f, 0.4444f, 0.50f), new(1f, 0.43f, 0.09f)),
        new("nairan", new(202, 141), new(0.24f, 0.16f, 0.4444f, 0.50f), new(0.3f, 0.72f, 1f)),
        new("nautolan", new(207, 150), new(0.23f, 0.12f, 0.4444f, 0.50f), new(0.42f, 1f, 0.3f)),
    ];

    static readonly StringName Tint = "tint", War = "war", Pose = "pose", Breath = "breath", Sway = "sway", Seat = "seat", Ember = "ember", Extent = "size", View = "view", Cell = "cell", Sheet = "sheet", Rim = "rim";
    static readonly Shader bridge = new() { Code = Bridge }, body = new() { Code = Body };

    static Cast Of(Faction race) => casts[race == Faction.Errant ? 0 : (int)race];

    static ShaderMaterial Dress(Cast who, Color tint, Rect2 view)
    {
        var paint = new ShaderMaterial { Shader = body };
        paint.SetShaderParameter(Sheet, GD.Load<Texture2D>($"res://assets/envoys/{who.Name}.webp"));
        paint.SetShaderParameter(Rim, GD.Load<Texture2D>($"res://assets/envoys/{who.Name}-rim.webp"));
        paint.SetShaderParameter(Tint, new Vector3(tint.R, tint.G, tint.B));
        paint.SetShaderParameter(Cell, who.Cell);
        paint.SetShaderParameter(View, new Vector4(view.Position.X, view.Position.Y, view.Size.X, view.Size.Y));
        return paint;
    }

    static (SubViewport View, ShaderMaterial Paint) Room(Cast who, Color tint, Vector2I size, float seat)
    {
        var paint = new ShaderMaterial { Shader = bridge };
        paint.SetShaderParameter(Tint, new Vector3(tint.R, tint.G, tint.B));
        paint.SetShaderParameter(Ember, who.Ember);
        paint.SetShaderParameter(Seat, seat);
        paint.SetShaderParameter(Extent, (Vector2)size);
        var view = new SubViewport { Size = size, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        view.AddChild(new ColorRect { Size = size, Material = paint });
        return (view, paint);
    }

    public static Control Thumb(Faction race, Color tint, int side)
    {
        var who = Of(race);
        var back = new ColorRect { Color = tint.Darkened(0.82f), CustomMinimumSize = new Vector2(side, side), MouseFilter = Control.MouseFilterEnum.Ignore };
        var face = new ColorRect { Material = Dress(who, tint, who.Portrait), MouseFilter = Control.MouseFilterEnum.Ignore };
        face.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        back.AddChild(face);
        return back;
    }

    public sealed partial class Live : Control
    {
        SubViewport view = null!;
        ShaderMaterial room = null!, paint = null!;
        ColorRect figure = null!;
        double clock, talk, blink = 2.5, anger;
        bool war, still;

        public static Live Of(Faction race, Color tint, Vector2I size)
        {
            var who = Envoy.Of(race);
            var live = new Live { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
            (live.view, live.room) = Room(who, tint, size, 0.19f);
            var back = new TextureRect
            {
                Texture = live.view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                TextureFilter = TextureFilterEnum.Linear, MouseFilter = MouseFilterEnum.Ignore,
            };
            back.SetAnchorsPreset(LayoutPreset.FullRect);
            back.AddChild(live.view);
            live.paint = Dress(who, tint, new Rect2(0, 0, 1, 1));
            live.figure = new ColorRect { Material = live.paint, MouseFilter = MouseFilterEnum.Ignore };
            live.AddChild(back);
            live.AddChild(live.figure);
            live.Resized += live.Place;
            return live;
        }

        void Place()
        {
            var tall = Size.Y * 1.06f;
            figure.Size = new Vector2(tall * 1.125f, tall);
            figure.Position = new Vector2(Math.Max(0, Size.X * 0.19f - figure.Size.X * 0.5f), Size.Y - tall);
        }

        public void Speak() => talk = 1.6;

        public void Mood(bool atWar)
        {
            if (atWar == war) return;
            war = atWar;
            still = false;
            room.SetShaderParameter(War, war ? 1f : 0f);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        public override void _Process(double dt)
        {
            if (!IsVisibleInTree()) return;
            if (Settings.Current.ReduceMotion)
            {
                if (still) return;
                still = true;
                paint.SetShaderParameter(War, war ? 1f : 0f);
                paint.SetShaderParameter(Pose, Vector3.Zero);
                return;
            }
            still = false;
            clock += dt;
            talk = Math.Max(0, talk - dt);
            anger = Mathf.MoveToward(anger, war ? 1 : 0, dt * 2.5);
            if ((blink -= dt) < -0.16) blink = 2.2 + GD.Randf() * 3.6;
            var shut = blink < 0 ? Math.Clamp(1.6 * Math.Sin(-blink / 0.16 * Math.PI), 0, 1) : 0;
            var voice = talk > 0 ? Math.Min(1, talk * 4) * Math.Clamp(0.55 + 0.45 * Math.Sin(clock * 17) + 0.35 * Math.Sin(clock * 9.7), 0, 1) * (1 - shut) : 0;
            var wide = Math.Clamp(voice * 1.6 - 0.6, 0, 1);
            paint.SetShaderParameter(War, (float)anger);
            paint.SetShaderParameter(Pose, new Vector3((float)shut, (float)(Math.Min(1, voice * 1.6) * (1 - wide)), (float)wide));
            paint.SetShaderParameter(Breath, (float)(Math.Sin(clock * 1.3) * 2.6));
            paint.SetShaderParameter(Sway, (float)(Math.Sin(clock * 0.43) * 0.011 + Math.Sin(clock * 0.91) * 0.005 + voice * 0.004));
        }
    }
}
