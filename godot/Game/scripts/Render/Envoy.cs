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
        uniform sampler2D light : filter_linear_mipmap, repeat_disable;
        uniform sampler2D drift : filter_linear, repeat_disable;
        uniform vec3 tint = vec3(0.9, 0.3, 0.2);
        uniform vec3 cell = vec3(200.0, 152.0, 276.0);
        uniform vec4 view = vec4(0.0, 0.0, 1.0, 1.0);
        uniform vec3 brow = vec3(-1.0, -1.0, 1.0);
        uniform vec2 lids = vec2(0.0);
        uniform vec3 mouth = vec3(-1.0, -1.0, 1.0);
        uniform vec3 turn = vec3(0.0);
        uniform float lean = 0.0;
        uniform float war = 0.0;
        uniform float breath = 0.0;
        uniform float roll = 0.0;
        uniform float flare = 0.0;
        uniform vec3 sway = vec3(0.0);
        uniform vec4 beard = vec4(0.0);
        uniform vec4 fins = vec4(0.0);
        const vec2 WHOLE = vec2(720.0, 640.0);
        const vec2 SHEET = vec2(1440.0, 1304.0);
        const vec2 EYES = vec2(240.0, 152.0);
        const vec2 LIPS = vec2(240.0, 256.0);

        vec4 at(vec2 p, vec2 from, vec2 extent, vec2 dx, vec2 dy) {
            return textureGrad(sheet, (from + clamp(p, vec2(2.0), extent - 2.0)) / SHEET, dx, dy);
        }

        vec4 eyes(float i, vec2 p, vec2 dx, vec2 dy) {
            if (i < -0.5) return at(p + cell.xy, vec2(0.0), WHOLE, dx, dy);
            vec2 from = i < 5.5 ? vec2(720.0 + mod(i, 3.0) * EYES.x, floor(i / 3.0 + 0.01) * EYES.y) : vec2((i - 6.0) * EYES.x, 640.0);
            return at(p, from, EYES, dx, dy);
        }

        vec4 lips(float i, vec2 p, vec2 dx, vec2 dy) {
            if (i < -0.5) return at(p + cell.xz, vec2(0.0), WHOLE, dx, dy);
            return at(p, vec2(mod(i, 6.0) * LIPS.x, 792.0 + floor(i / 6.0 + 0.01) * LIPS.y), LIPS, dx, dy);
        }

        vec2 moved(float i, vec2 p, vec2 extent, float top) {
            if (i < -0.5) return vec2(0.0);
            vec2 q = vec2(mod(i, 6.0), floor(i / 6.0 + 0.01)) * extent * 0.25 + clamp(p * 0.25, vec2(0.5), extent * 0.25 - 0.5);
            return (textureLod(drift, (q + vec2(0.0, top)) / vec2(360.0, 204.0), 0.0).rg * 255.0 - 128.0) * (48.0 / 127.0);
        }

        void morph(vec3 pick, vec2 p, vec2 extent, float top, out vec2 a, out vec2 b) {
            vec2 q = p, da = vec2(0.0), db = vec2(0.0);
            for (int n = 0; n < 6; n++) {
                da = moved(pick.x, q, extent, top);
                db = moved(pick.y, q, extent, top);
                if (n < 5) q = mix(q, p - mix(da, db, pick.z), 0.75);
            }
            a = q + da;
            b = q + db;
        }

        float edge(vec2 p, vec2 extent, float soft) {
            vec2 e = min(p, extent - p);
            return smoothstep(3.0, 22.0, e.x) * smoothstep(1.0, soft, e.y);
        }

        vec2 solid(vec2 p) { return texture(light, vec2(p.x / WHOLE.x, 0.5 + 0.5 * clamp(p.y / WHOLE.y, 0.004, 0.996))).gb - vec2(0.45, 0.0); }
        float deep(vec2 p) { vec2 s = solid(p); return s.x * s.y; }

        void fragment() {
            vec2 p = (view.xy + UV * view.zw) * WHOLE;
            vec2 foot = vec2(0.5 * WHOLE.x, WHOLE.y);
            p = foot + mat2(vec2(cos(roll), sin(roll)), vec2(-sin(roll), cos(roll))) * (p - foot) / (1.0 + lean);
            float up = solid(p).y;
            float a = turn.z * up;
            vec2 neck = vec2(cell.x + 0.5 * EYES.x, 0.68 * WHOLE.y);
            p = neck + mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * (p - neck);
            vec2 swing = turn.xy * 357.0;
            p -= swing * deep(p - swing * deep(p));
            p.y += breath * smoothstep(WHOLE.y, 0.6 * WHOLE.y, p.y);
            if (beard.w > 0.0) {
                float hang = clamp((p.y - beard.y) / beard.w, 0.0, 1.0) * (1.0 - smoothstep(beard.y + beard.w, beard.y + beard.w * 1.35, p.y));
                float side = smoothstep(beard.x - beard.z - 30.0, beard.x - beard.z, p.x) * (1.0 - smoothstep(beard.x + beard.z, beard.x + beard.z + 30.0, p.x));
                p.x += hang * side * (sway.x * 90.0 + 3.5 * sin(sway.z * 1.15 - p.y * 0.016 + p.x * 0.013));
                p.y += hang * side * sway.y * 45.0;
            }
            if (fins.w > 0.0) {
                float out_x = p.x > fins.y ? p.x - fins.y : min(p.x - fins.x, 0.0);
                float near = 1.0 - smoothstep(0.75 * fins.w, fins.w, abs(p.y - fins.z));
                near *= 1.0 - smoothstep(0.7 * fins.w, 0.95 * fins.w, abs(out_x));
                float beat = flare + 0.02 * sin(sway.z * 1.7);
                p.x -= out_x * near * (1.0 - 1.0 / (1.0 + beat));
                p.y += near * out_x * (sway.y * 0.5 + 0.012 * sin(sway.z * 2.3 + abs(out_x) * 0.03));
            }
            vec2 dx = dFdx(p) / SHEET, dy = dFdy(p) / SHEET;
            vec4 c = at(p, vec2(0.0), WHOLE, dx, dy);
            vec2 e = p - cell.xy, l = p - cell.xz;
            float k = edge(e, EYES, 26.0);
            if (k > 0.0) {
                vec4 f;
                if (brow.z >= 1.0 || brow.x == brow.y) f = eyes(brow.y, e, dx, dy);
                else {
                    vec2 a, b;
                    morph(brow, e, EYES, 128.0, a, b);
                    f = mix(eyes(brow.x, a, dx, dy), eyes(brow.y, b, dx, dy), brow.z);
                }
                if (lids.y > 0.0) f = mix(f, eyes(lids.x, e, dx, dy), lids.y);
                c = mix(c, f, k);
            }
            k = edge(l, LIPS, 26.0);
            if (k > 0.0) {
                vec4 f;
                if (mouth.z >= 1.0 || mouth.x == mouth.y) f = lips(mouth.y, l, dx, dy);
                else {
                    vec2 a, b;
                    morph(mouth, l, LIPS, 0.0, a, b);
                    f = mix(lips(mouth.x, a, dx, dy), lips(mouth.y, b, dx, dy), mouth.z);
                }
                c = mix(c, f, k);
            }
            vec2 q = clamp(p / WHOLE, vec2(0.0), vec2(1.0, 0.996)) * vec2(1.0, 0.5);
            if (war > 0.0) {
                vec3 r = texture(light, q).rgb * 2.0;
                c.rgb *= mix(vec3(1.0), r * r, war);
            }
            c.rgb += tint * texture(light, q + vec2(0.0, 0.5)).r * 0.12 * c.a;
            c.a *= smoothstep(0.0, 6.0, min(p.x, p.y)) * smoothstep(0.0, 70.0, WHOLE.x - p.x);
            COLOR = c;
        }
        """;

    sealed record Cast(string Name, Vector3 Cell, Rect2 Portrait, Vector3 Ember, Manner Manner, Vector4 Beard = default, Vector4 Fins = default);

    static readonly Cast[] casts =
    [
        new("klaed", new(218, 174, 298), new(0.247f, 0.159f, 0.4444f, 0.50f), new(1f, 0.43f, 0.09f), new(24, 1.1f)),
        new("nairan", new(219, 201, 325), new(0.247f, 0.202f, 0.4444f, 0.50f), new(0.3f, 0.72f, 1f), new(27, 0.8f, Rest: 1.2f)),
        new("nautolan", new(219, 175, 299), new(0.247f, 0.161f, 0.4444f, 0.50f), new(0.42f, 1f, 0.3f), new(23, 1), new(342, 385, 115, 190), new(262, 446, 306, 120)),
        new("orghast", new(221, 194, 318), new(0.247f, 0.191f, 0.4444f, 0.50f), new(1f, 0.66f, 0.22f), new(17, 0.45f, Rest: 1.9f, Snap: 0.6f)),
        new("vahri", new(219, 191, 315), new(0.247f, 0.186f, 0.4444f, 0.50f), new(0.1f, 0.9f, 0.8f), new(35, 1.5f, Rest: 0.8f, Snap: 1.3f, Idle: Smile), Fins: new(262, 424, 284, 60)),
        new("aelith", new(221, 204, 328), new(0.247f, 0.206f, 0.4444f, 0.50f), new(1f, 0.4f, 0.8f), new(21, 0.6f, Rest: 1.5f, Snap: 0.55f)),
        new("xyrr", new(221, 204, 328), new(0.247f, 0.206f, 0.4444f, 0.50f), new(0.7f, 1f, 0.15f), new(33, 1.4f, Rest: 0.7f, Snap: 2.2f, Step: 0.28f), Fins: new(280, 395, 110, 150)),
        new("mekhane", new(220, 201, 325), new(0.247f, 0.202f, 0.4444f, 0.50f), new(0.6f, 0.35f, 1f), new(29, 0.5f, Rest: 2.4f, Snap: 1.8f, Step: 0.7f, Air: 0)),
    ];

    static readonly StringName Tint = "tint", War = "war", Brow = "brow", Lids = "lids", Mouth = "mouth", Turn = "turn", Lean = "lean", Breath = "breath", Seat = "seat", Ember = "ember",
        Extent = "size", View = "view", Cell = "cell", Sheet = "sheet", Light = "light", Drift = "drift", Roll = "roll", Flare = "flare", Sway = "sway", Beard = "beard", Fins = "fins";
    static readonly Shader bridge = new() { Code = Bridge }, body = new() { Code = Body };

    static Cast Of(Faction race) => Array.Find(casts, c => c.Name.Equals(race.ToString(), StringComparison.OrdinalIgnoreCase)) ?? casts[0];

    static ShaderMaterial Dress(Cast who, Color tint, Rect2 view)
    {
        var paint = new ShaderMaterial { Shader = body };
        paint.SetShaderParameter(Sheet, GD.Load<Texture2D>($"res://assets/envoys/{who.Name}.webp"));
        paint.SetShaderParameter(Light, GD.Load<Texture2D>($"res://assets/envoys/{who.Name}-light.webp"));
        paint.SetShaderParameter(Drift, GD.Load<Texture2D>($"res://assets/envoys/{who.Name}-drift.png"));
        paint.SetShaderParameter(Tint, new Vector3(tint.R, tint.G, tint.B));
        paint.SetShaderParameter(Cell, who.Cell);
        paint.SetShaderParameter(Beard, who.Beard);
        paint.SetShaderParameter(Fins, who.Fins);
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
        var face = new ColorRect { Name = "face", Material = Dress(who, tint, who.Portrait), MouseFilter = Control.MouseFilterEnum.Ignore };
        face.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        back.AddChild(face);
        return back;
    }

    public static void Show(Control thumb, Feeling feeling)
    {
        var paint = (ShaderMaterial)thumb.GetChild<ColorRect>(0).Material;
        var (brow, mouth) = (BrowOf(feeling), RestOf(feeling));
        if (paint.GetShaderParameter(Brow).AsVector3().Y == brow && paint.GetShaderParameter(Mouth).AsVector3().Y == mouth) return;
        paint.SetShaderParameter(Brow, new Vector3(brow, brow, 1));
        paint.SetShaderParameter(Mouth, new Vector3(mouth, mouth, 1));
    }

    public sealed partial class Live : Control
    {
        SubViewport view = null!;
        ShaderMaterial room = null!, paint = null!;
        ColorRect figure = null!;
        Acting acting = null!;
        Label? line;
        double anger;
        bool war, still;

        public static Live Of(Faction race, Color tint, Vector2I size)
        {
            var who = Envoy.Of(race);
            var live = new Live { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, acting = new Acting(who.Manner) };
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
            live.Ready += live.Place;
            return live;
        }

        void Place()
        {
            var tall = Size.Y * 1.3f;
            figure.Size = new Vector2(tall * 1.125f, tall);
            figure.Position = new Vector2(Math.Clamp(Size.X * 0.2f - figure.Size.X * 0.5f, -0.12f * figure.Size.X, 0), -0.05f * tall);
        }

        public void Speak(Label label, bool aloud)
        {
            line = label;
            label.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
            label.VisibleCharacters = -1;
            if (Settings.Current.ReduceMotion || !aloud) acting.Hush();
            else acting.Say(label.Text);
        }

        public void React(Feeling feeling, Gesture gesture)
        {
            still = false;
            acting.React(feeling, gesture);
        }

        public void Mood(bool atWar, Feeling rest)
        {
            if (acting.Rest != rest) still = false;
            acting.Rest = rest;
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
                acting.Freeze();
                if (line is not null) line.VisibleCharacters = -1;
                anger = war ? 1 : 0;
            }
            else
            {
                still = false;
                acting.Step(Math.Min(dt, 0.1));
                if (line is not null && line.VisibleCharacters != acting.Shown) line.VisibleCharacters = acting.Shown;
                anger = Mathf.MoveToward(anger, war ? 1 : 0, dt * 2.5);
            }
            paint.SetShaderParameter(War, (float)anger);
            paint.SetShaderParameter(Brow, acting.Brow);
            paint.SetShaderParameter(Lids, acting.Lids);
            paint.SetShaderParameter(Mouth, acting.Mouth);
            paint.SetShaderParameter(Turn, acting.Turn);
            paint.SetShaderParameter(Lean, acting.Lean);
            paint.SetShaderParameter(Breath, acting.Breath);
            paint.SetShaderParameter(Roll, acting.Roll);
            paint.SetShaderParameter(Flare, acting.Flare);
            paint.SetShaderParameter(Sway, acting.Sway);
        }
    }
}
