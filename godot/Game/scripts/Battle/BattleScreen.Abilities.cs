// Abilities shown on the hulls (not in the web version): no ring round a ship, but what an
// ability does where it does it. An afterburner's flame drawn longer; hot torpedo tubes and gun
// barrels, pixel muzzle flashes and smoke; strobes on a bulwark's wingtips and a carrier's deck;
// a shield film along the plates; the hull rippling as it cloaks; a laser spot on a marked
// target; arcs crawling over a stunned hull, darker; rust eating a corroded one; welding sparks
// on the ships repaired; a broken ring thrown out by an EMP; a bubble for a dome; filaments of
// sap for a graft; and a hero's star painted on its plating. Tuned with the user in the workshop
// page "Capacités sur la coque": the constants below are its export of 2026-12-03.
//
// What lies on a hull is placed in its sprite's pixels, from its distance field (Assets.Field):
// its edge, its inside, its tubes and wingtips (HullGeo), so that it turns, rolls and stays on
// the pixel grid with its ship. Lights are added in one layer (abilityLights), cold debris laid
// in another (abilityDebris), smoke goes among the battle's (Fumes); the film, the rust, the veins
// and the paint are sprites of the field under the ship's view, drawn by their shaders.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    // The user's choices, one line an ability. Lengths in radii or world units, times in seconds.
    const double SprintLength = 4.1, SprintGlow = 1.05, SprintFlicker = 0.45;
    const double SalvoFlash = 1.25, SalvoHeat = 0.7, SalvoSmoke = 0.5;
    const double BarrageFlash = 1.3, BarrageHeat = 0.75, BarrageWeight = 1.6, BarrageSmoke = 0.4;
    const double BroadsideFlash = 1.6, BroadsideHeat = 0.6, BroadsideWeight = 1.5, BroadsideSmoke = 0.6;
    const float FilmAmount = 0.5f, FilmSpeed = 0.8f, FilmGap = 2.5f;
    const double TauntFrequency = 1.2, TauntSize = 5.5;
    const double DeckSpeed = 1.2, DeckGlow = 0.8, DeckStreak = 0.7;
    const double CloakSeen = 0.24, CloakWave = 1.6;
    const double MarkSize = 3.5, MarkGlow = 1.1, MarkBeam = 0.35;
    const double StunDark = 0.45, StunArcs = 12, StunGlow = 1;
    const float RustSpread = 0.45f, RustGrain = 0.09f;
    const double RustMotes = 0.5;
    const int Welds = 8;
    const double WeldTime = 1.2, WeldGlow = 1;
    const double WaveWidth = 2, WaveRough = 0.5, WaveGlow = 1;
    const float DomeRim = 0.15f, DomeCells = 0.35f;
    const double DomeHits = 0.5;
    const double GraftVeins = 0.6, GraftGlow = 0.8;
    const double HeroAlpha = 0.75, HeroWear = 0.3, HeroStarSize = 0.28, HeroStarAt = 0.22, HeroStarMin = 7;
    static readonly Color HeroPaint = Palette.Hex(0xddd6c6), HeroLine = new(18 / 255f, 20 / 255f, 26 / 255f, 0.9f);
    /// <summary>Heat a firing ability builds in its guns each second, and loses once over.</summary>
    const double HeatUp = 0.45, HeatDown = 0.3;
    /// <summary>Bits of light and smoke in flight at most.</summary>
    const int MaxSpecks = 1500;

    // Shaders. The field's bytes: 127.5 + 127.5 * distance / RANGE pixels (Sim/DistanceField.cs);
    // `scale` is world units per pixel, so that `d` is in world units, negative within the hull.

    /// <summary>The lights' layer: its shapes added in their color; a texture drawn there is a silhouette (hot barrels), or in the smooth drawing metal that glows, its hollows less.</summary>
    const string LightsShader = """
        shader_type canvas_item;
        render_mode blend_add;
        uniform bool soft = false;
        varying vec4 tint;
        void vertex() { tint = COLOR; }
        void fragment() {
            vec4 t = texture(TEXTURE, UV);
            if (soft) COLOR = vec4(tint.rgb * min(1.0, 0.25 + 1.5 * dot(t.rgb, vec3(0.3, 0.59, 0.11))), tint.a * smoothstep(0.3, 0.9, t.a));
            else COLOR = vec4(tint.rgb, tint.a * step(0.235, t.a));
        }
        """;

    const string FieldCommon = """
        shader_type canvas_item;
        const float RANGE = 16.0;
        uniform bool soft = false;
        uniform float scale = 1.0;
        uniform float amount = 0.0;
        uniform float seed = 0.0;
        varying vec4 tint;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
        }
        float fbm(vec2 p) {
            float v = 0.0, a = 0.5;
            for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.0; a *= 0.5; }
            return v;
        }
        void vertex() { tint = COLOR; }
        // A pixel of the sprite: noise and distance read at its middle, so the effect keeps its grid; the very spot, in the smooth drawing.
        vec2 pixel(vec2 uv, vec2 texel) { return soft ? uv / texel : floor(uv / texel) + 0.5; }
        // TEXTURE is only known within fragment(): a macro, not a function.
        #define DIST(px) ((texture(TEXTURE, (px) * TEXTURE_PIXEL_SIZE).r - 0.5) * 2.0 * RANGE * scale)
        """ + "\n";

    /// <summary>Corrosion: patches of green rust with a bright rim, spreading as it eats in.</summary>
    static readonly string RustShader = FieldCommon + """
        uniform float progress = 0.0;
        uniform float grain = 0.09;
        uniform float spread = 0.45;
        // Where a jet of spores struck (field pixels) and how far the rust has gone from it; none: z below 0.
        uniform vec3 origin = vec3(0.0, 0.0, -1.0);
        const vec3 RUST = vec3(0.675, 0.804, 0.306), CRUST = vec3(0.141, 0.129, 0.086);
        void fragment() {
            vec2 px = pixel(UV, TEXTURE_PIXEL_SIZE);
            float d = DIST(px);
            float inside = 1.0 - smoothstep(-1.0, 0.3, d);
            float n = fbm(px * scale * grain + seed * 3.1);
            float th = 1.0 - progress * spread * 1.25;
            float front = 1.0;
            if (origin.z >= 0.0) {
                float r = length(px - origin.xy) + (fbm(px * 0.2 + seed) - 0.5) * 8.0;
                front = 1.0 - smoothstep(origin.z - 3.0, origin.z, r);
                th -= 0.45 * (1.0 - smoothstep(0.0, max(6.0, origin.z * 0.5), r));
            }
            float blot = smoothstep(th, th + 0.05, n) * front;
            float rim = smoothstep(th - 0.06, th, n) * (1.0 - smoothstep(th + 0.01, th + 0.06, n)) * front;
            vec3 col = mix(CRUST, RUST, clamp(rim * 2.0, 0.0, 1.0));
            float laid = clamp(blot * 0.88 + rim, 0.0, 1.0);
            if (soft) {
                // Eaten in from its rim, which gives way on both sides, and grainy.
                rim = smoothstep(th - 0.1, th + 0.01, n) * (1.0 - smoothstep(th + 0.01, th + 0.15, n)) * front;
                col = mix(CRUST, RUST, rim * 0.85) * (0.75 + 0.5 * noise(px * 0.9 + seed));
                laid = max(smoothstep(th - 0.02, th + 0.14, n) * front * 0.85, rim * 0.75);
            }
            COLOR = vec4(col * tint.rgb, inside * laid * amount * tint.a);
        }
        """;

    /// <summary>A graft: veins of sap under the plates, pulsing.</summary>
    static readonly string VeinsShader = Additive(FieldCommon) + """
        void fragment() {
            vec2 px = pixel(UV, TEXTURE_PIXEL_SIZE);
            float d = DIST(px);
            vec2 w = px * scale;
            float inside = 1.0 - smoothstep(-2.0, 0.0, d);
            float v = 1.0 - smoothstep(0.0, 0.05, abs(fbm(w * 0.08 + seed) - 0.5));
            float pulse = 0.5 + 0.5 * sin(TIME * 3.0 - length(w) * 0.09);
            float a = inside * v * amount * (0.35 + 0.65 * pulse);
            COLOR = vec4(min(mix(vec3(0.471, 1.0, 0.588), vec3(1.0), 0.25 * pulse) * a, vec3(1.0)) * tint.rgb, tint.a);
        }
        """;

    /// <summary>An overcharged shield: a film flowing along the plates, flaring as it comes up.</summary>
    static readonly string FilmShader = Additive(FieldCommon) + """
        uniform float gap = 2.5;
        uniform float speed = 0.8;
        uniform float zoom = 1.0;
        uniform float fresh = 0.0;
        void fragment() {
            vec2 px = UV / TEXTURE_PIXEL_SIZE;
            float d = (texture(TEXTURE, UV).r - 0.5) * 2.0 * RANGE * scale;
            float th = max(1.2, 1.0 / zoom);
            float band = exp(-((d - gap) * (d - gap)) / (th * th));
            float flow = smoothstep(0.5, 0.78, fbm(px * scale * 0.06 + vec2(TIME * speed * 0.7, -TIME * speed)));
            float a = band * amount * (0.28 + 1.1 * flow) * (1.0 + 2.5 * fresh);
            COLOR = vec4(min(mix(vec3(0.486, 0.769, 1.0), vec3(1.0), flow * 0.45) * a, vec3(1.0)), tint.a);
        }
        """;

    /// <summary>Cloaking: each row of the hull's pixels shifted by a whole pixel or two, like the air above a flame; by any amount, and without rows, in the smooth drawing.</summary>
    const string CloakShader = """
        shader_type canvas_item;
        uniform bool soft = false;
        uniform float wave = 0.0;
        varying vec4 tint;
        void vertex() { tint = COLOR; }
        void fragment() {
            float y = UV.y / TEXTURE_PIXEL_SIZE.y;
            if (!soft) y = floor(y);
            float off = wave * (sin(y * 0.55 + TIME * 7.0) * 0.7 + sin(y * 1.7 - TIME * 11.0) * 0.3);
            if (!soft) off = round(off);
            COLOR = texture(TEXTURE, UV - vec2(off * TEXTURE_PIXEL_SIZE.x, 0.0)) * tint;
        }
        """;

    /// <summary>A dome: clear in its middle, denser to its rim, faint hexagonal cells near it. Drawn on a square 2.04 radii wide.</summary>
    const string DomeShader = """
        shader_type canvas_item;
        render_mode blend_add;
        uniform float radius = 380.0;
        uniform float zoom = 1.0;
        uniform float amount = 0.0;
        uniform float rim = 0.15;
        uniform float cells = 0.35;
        const vec3 FAR = vec3(0.471, 0.745, 1.0), RIM = vec3(0.667, 0.843, 1.0);
        const float CELL = 14.0;
        const vec2 HEX = vec2(1.0, 1.7320508);
        vec4 cell(vec2 p) {
            vec4 c = floor(vec4(p, p - vec2(0.5, 1.0)) / HEX.xyxy) + 0.5;
            vec4 h = vec4(p - c.xy * HEX, p - (c.zw + 0.5) * HEX);
            return dot(h.xy, h.xy) < dot(h.zw, h.zw) ? vec4(h.xy, c.xy) : vec4(h.zw, c.zw + 0.5);
        }
        void fragment() {
            vec2 p = (UV - 0.5) * 2.04 * radius;
            float r = length(p);
            float q = r / (1.02 * radius);
            float ga = q < 0.7 ? 0.0 : q < 0.93 ? 0.08 * (q - 0.7) / 0.23 : q < 0.985 ? mix(0.08, 0.32, (q - 0.93) / 0.055) : 0.32 * (1.0 - clamp((q - 0.985) / 0.015, 0.0, 1.0));
            ga *= rim;
            vec3 gc = mix(FAR, RIM, clamp((q - 0.93) / 0.055, 0.0, 1.0));
            float unit = 1.7320508 * CELL;
            vec2 h = cell(p / unit).xy * unit;
            float dd = length(p - h) / radius;
            float hd = max(abs(h.x), 0.5 * abs(h.x) + 0.8660254 * abs(h.y));
            float w = max(0.8, 1.0 / zoom) * 0.5;
            float line = 1.0 - smoothstep(w, w + 0.7 / zoom, abs(hd - 0.96 * CELL * 0.8660254));
            float ca = dd >= 0.7 && dd <= 1.02 && r < 0.995 * radius ? 0.16 * cells * smoothstep(0.7, 0.98, dd) * line : 0.0;
            float a = ga + ca * (1.0 - ga);
            vec3 col = a > 0.0 ? (gc * ga + RIM * ca * (1.0 - ga)) / a : RIM;
            COLOR = vec4(col, clamp(a * amount, 0.0, 1.0));
        }
        """;

    static string Additive(string code) => code.Replace("shader_type canvas_item;", "shader_type canvas_item;\nrender_mode blend_add;");

    static Shader? rustShader, veinsShader, filmShader, cloakShader, domeShader;
    static readonly StringName AmountParam = "amount", SeedParam = "seed", ProgressParam = "progress", FreshParam = "fresh", WaveParam = "wave", RadiusParam = "radius",
        GrainParam = "grain", SpreadParam = "spread", SpeedParam = "speed", RimParam = "rim", CellsParam = "cells", OriginParam = "origin";

    DrawCanvas abilityLights = null!, abilityDebris = null!;

    static double Smooth(double a, double b, double x)
    {
        var t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static Color C8(int r, int g, int b, double a = 1) => new(r / 255f, g / 255f, b / 255f, (float)a);
    static Color Alpha(Color c, double a) => c with { A = (float)Math.Clamp(a, 0, 1) };
    /// <summary>Metal heating up: dull red, orange, then near white.</summary>
    static Color HeatColor(double h) => h < 0.5 ? C8(150, 30, 12).Lerp(C8(255, 120, 40), (float)(h * 2)) : C8(255, 120, 40).Lerp(C8(255, 236, 200), (float)((h - 0.5) * 2));
    /// <summary>A number's fractional hash, the same each frame: what flickers on a beat flickers alike.</summary>
    static double Fr(double v)
    {
        var h = Math.Sin(v * 12.9898 + 4.1) * 43758.5453;
        return h - Math.Floor(h);
    }
    double Between(double a, double b) => a + random.NextDouble() * (b - a);
    static double Seconds => Now / 1000;

    /// <summary>An engine's flame color, by race, as their packs draw it.</summary>
    static Color EngineTint(Faction f) => f switch
    {
        Faction.Klaed when Assets.Military => C8(255, 140, 61),
        Faction.Nairan when Assets.Military => C8(92, 189, 255),
        Faction.Nautolan when Assets.Military => C8(128, 255, 133),
        Faction.Klaed => C8(127, 240, 224),
        Faction.Nairan => C8(255, 181, 58),
        Faction.Nautolan => C8(110, 240, 150),
        Faction.Orghast => C8(255, 214, 128),
        Faction.Vahri => C8(90, 235, 225),
        Faction.Aelith => C8(255, 140, 205),
        Faction.Xyrr => C8(210, 240, 80),
        Faction.Mekhane => C8(180, 132, 255),
        _ => C8(255, 214, 160),
    };

    /// <summary>
    /// How far a running ability's look is in, 0 to 1: up over its first 0.3 s, down over its last
    /// 0.45 s; and how long it has run. Zero when it does not run.
    /// </summary>
    static (double Amp, double Since) Running(Entity e, AbilityId id)
    {
        foreach (var a in e.Abilities)
        {
            if (a.Id != id || a.Active <= 0) continue;
            var total = Abilities.Defs[id].Duration * (Arms.Is(id) ? Arms.Power(e.Cls) : 1) + (id == AbilityId.Taunt && e.Doctrine == EliteDoctrine.Bastion ? EliteDoctrines.BastionTaunt : 0);
            var since = Math.Max(0, total - a.Active);
            return (Smooth(0, 0.3, since) * Smooth(0, 0.45, a.Active), since);
        }
        return (0, 0);
    }

    // A hull's shape, in its sprite's pixels.

    /// <summary>
    /// What the effects need of a sprite's shape, from its distance field: its size and opaque box,
    /// points of its edge and of its plating well inside, its wingtips and bow, its torpedo tubes.
    /// Points in the sprite's pixels from its top left corner, a pixel's middle at .5.
    /// </summary>
    sealed class HullGeo
    {
        public required DistanceField Field;
        public required int W, H;
        public required Rect2I Box;
        public required Vector2[] Edge, Inside;
        /// <summary>Port wingtip, starboard wingtip, bow.</summary>
        public required Vector2[] Tips;
        public required Vector2[] Tubes;
        /// <summary>Distance at a pixel of the sprite, in its pixels; negative within the hull.</summary>
        public double D(double x, double y) => Field.At(x + Field.Margin, y + Field.Margin);
        public float Opaque => Math.Max(Box.Size.X, Box.Size.Y);
    }

    static readonly Dictionary<string, HullGeo?> geos = [];

    static HullGeo? GeoOf(string key)
    {
        if (geos.TryGetValue(key, out var hit)) return hit;
        if (Assets.Field(key) is not { } hf) return geos[key] = null;
        var f = hf.Field;
        var m = f.Margin;
        var (w, h) = (f.Width - 2 * m, f.Height - 2 * m);
        var box = Assets.OpaqueBox(key) ?? new Rect2I(0, 0, w, h);
        var (edge, inside) = (new List<Vector2>(), new List<Vector2>());
        for (var y = 0; y < f.Height; y++)
        {
            for (var x = 0; x < f.Width; x++)
            {
                var d = (f.Bytes[y * f.Width + x] - 127.5) / 127.5 * m;
                var p = new Vector2(x - m + 0.5f, y - m + 0.5f);
                if (d < -0.2 && d > -1.6) edge.Add(p);
                if (d < -2.5) inside.Add(p);
            }
        }
        if (edge.Count == 0) return geos[key] = null;
        Vector2 By(Func<Vector2, float> k) => edge.MinBy(k);
        var tips = new[] { By(p => p.X), By(p => -p.X), By(p => p.Y + Math.Abs(p.X - w / 2f) * 2) };
        // On each side of the keel, the first plating pixel from the bow.
        var (x0, y0, x1, y1) = (box.Position.X, box.Position.Y, box.End.X - 1, box.End.Y - 1);
        var cx = (x0 + x1 + 1) / 2.0;
        var dx = Math.Max(2, Js.Round(box.Size.X * 0.08));
        var tubes = new Vector2[2];
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1 : 1;
            var x = (int)Math.Floor(cx + side * dx - (side < 0 ? 1 : 0));
            tubes[i] = new Vector2((float)(cx + side * dx), y0 + 2);
            for (var y = y0; y < y1; y++)
            {
                if (f.At(x + m, y + m) >= -0.5) continue;
                tubes[i] = new Vector2(x + 0.5f, y + 1);
                break;
            }
        }
        return geos[key] = new HullGeo
        {
            Field = f, W = w, H = h, Box = box, Edge = [.. edge], Inside = inside.Count > 8 ? [.. inside] : [.. edge], Tips = tips, Tubes = tubes,
        };
    }

    /// <summary>A sprite's pixel grid in the world as its view lies now: its top left corner, and one pixel along each of its axes.</summary>
    readonly record struct Plate(Vector2 Corner, Vector2 Ux, Vector2 Uy)
    {
        public Vector2 At(double x, double y) => Corner + Ux * (float)x + Uy * (float)y;
        public Vector2 At(Vector2 p) => Corner + Ux * p.X + Uy * p.Y;
        /// <summary>World units a pixel spans, along the sprite's width.</summary>
        public float Pixel => Ux.Length();
    }

    static Plate PlateOf(Entity e, View v, HullGeo g) => PlateOf(e, v, g.W, g.H);

    static Plate PlateOf(Entity e, View v, float w, float h)
    {
        var l = v.Look.Layers[0];
        var s = (float)v.Scale;
        var rs = v.Root.Scale;
        var (c, n) = (MathF.Cos(v.Rotation), MathF.Sin(v.Rotation));
        Vector2 Turn(Vector2 p) => new(p.X * c - p.Y * n, p.X * n + p.Y * c);
        var corner = new Vector2((float)(l.X * e.Radius) - w / 2 * s, (float)(l.Y * e.Radius) - h / 2 * s);
        return new Plate(v.Position + Turn(corner * rs), Turn(new Vector2(s * rs.X, 0)), Turn(new Vector2(0, s * rs.Y)));
    }

    /// <summary>
    /// A rectangle of a sprite's pixels lit where they lie, in a layer that adds its light. In the smooth
    /// drawing, each of them a round light that reaches the middle of its neighbours: no pixel shows.
    /// </summary>
    static void Pixels(CanvasItem g, Plate p, double x, double y, double w, double h, Color c)
    {
        if (!Assets.SmoothNow)
        {
            Draw.Quad(g, p.At(x, y), p.At(x + w, y), p.At(x + w, y + h), p.At(x, y + h), c);
            return;
        }
        for (var j = 0; j < h; j++)
            for (var i = 0; i < w; i++) Draw.Dot(g, p.At(x + i + 0.5, y + j + 0.5), p.Ux, p.Uy, c);
    }

    // What a view carries for its abilities.

    /// <summary>A ship view's ability effects, made the first time one shows.</summary>
    sealed class HullFx
    {
        public HullGeo? Geo;
        public Sprite2D? Rust, Veins, Film;
        /// <summary>A beam's cut (when it was made), a titan's spine, a jammed hull's static (BattleScreen.Strikes.cs).</summary>
        public Sprite2D? Cut, Spine, Static;
        public double CutAt;
        /// <summary>A flagship's crown (BattleScreen.Summons.cs): painted, or over the hull when too small to read.</summary>
        public Sprite2D? Crown, BigCrown;
        public double CrownWidth;
        public ShaderMaterial? Cloak;
        public bool Cloaked;
        public DrawCanvas? Burner, BurnerGlow;
        public float BurnK = 1;
        public bool Burning;
        public Sprite2D? Paint, BigStar;
        public bool Painted;
        /// <summary>The hero's stars, in sprite pixels, their radius, and where one big star goes when they are too small to read.</summary>
        public Vector2[] Stars = [];
        public double StarRadius;
        public Vector2 BigAt;
        /// <summary>Arcs and spores owed, for an even pace whatever the frame rate.</summary>
        public double Arcs, Spores;

        /// <summary>Whether any of it still shows, to be put out once what lit it is over.</summary>
        public bool Lit => Rust is { Visible: true } || Veins is { Visible: true } || Film is { Visible: true } || Cloaked || Burner is { Visible: true };
    }

    HullFx FxOf(View v) => v.Fx ??= new HullFx { Geo = GeoOf(v.Look.Layers[0].Key) };

    /// <summary>A sprite of the hull's field under its view, drawn by `shader`: over the hull and under its parts, or among the effects.</summary>
    static Sprite2D FieldSprite(Entity e, View v, Shader shader, bool amongEffects)
    {
        var l = v.Look.Layers[0];
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter(ScaleParam, v.Scale);
        material.SetShaderParameter(SeedParam, (float)(e.Id * 0.37 % 10));
        material.SetShaderParameter(SoftParam, Assets.SmoothNow);
        var sprite = new Sprite2D
        {
            Texture = Assets.Field(l.Key)!.Texture, Material = material, TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            Position = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius)), Scale = Vector2.One * (float)v.Scale,
        };
        if (amongEffects)
        {
            sprite.ZIndex = Depth.Z(Depth.Fx - 0.5);
            sprite.ZAsRelative = false;
        }
        v.Root.AddChild(sprite);
        return sprite;
    }

    /// <summary>Shown or hidden, its shader given `amount`: a write only when it changes.</summary>
    static void Shade(Sprite2D? s, double amount)
    {
        if (s is null) return;
        var on = amount > 0.004;
        if (s.Visible != on) s.Visible = on;
        if (on) ((ShaderMaterial)s.Material).SetShaderParameter(AmountParam, (float)amount);
    }

    // State kept between frames.

    /// <summary>Heat in the guns of each ship firing under an ability, by id, 0 to 1; and their turrets, found once.</summary>
    readonly Dictionary<int, double> gunHeat = [];
    readonly Dictionary<int, List<int>> heatedGuns = [];
    /// <summary>Marked targets, by id: who marked them and the spot of the hull the laser holds.</summary>
    readonly Dictionary<int, (int Hunter, Vector2 Spot)> marks = [];
    readonly List<(int Hunter, double X, double Y, double At)> pendingMarks = [];
    /// <summary>Domes in view by caster, and the shots last seen within one: crossing in, a shot strikes it.</summary>
    readonly Dictionary<int, (Sprite2D Sprite, ShaderMaterial Material)> domes = [];
    Dictionary<int, bool> shotsInDome = [], shotsInDomeNext = [];
    readonly List<(int Caster, double Angle, double At)> domeHits = [];
    static ImageTexture? blank;
    /// <summary>Ships within a graft this frame, with how strong their veins show; and the filaments to draw.</summary>
    readonly Dictionary<int, double> grafted = [];
    readonly List<(int From, int To, int I, double Amp, double Since)> filaments = [];

    enum SpeckKind : byte { Flash, Muzzle, Spark, ColdSpark, Pop, Arc, Spore, Weld, Wave, Streak, Tail, Debris, Ember, Shell, Blast, Cross, Pin, Jet, Sap, Shock, Gash }

    /// <summary>
    /// A bit of light or debris: where and when it started, how long it lives, and what its kind needs.
    /// A struct, kept by value in the list: a battle flings dozens a frame (a weld one spark each).
    /// </summary>
    struct Speck
    {
        public Speck() { }
        public SpeckKind Kind;
        public double T0, Life, X, Y, Vx, Vy, R, A, N, Ps, Seed, G = 1, W;
        public Color C;
        public Vector2[]? Pts;
        public int Owner = -1;
        public Vector2 Pt;
    }

    readonly List<Speck> specks = [];

    void Fling(Speck s)
    {
        if (specks.Count >= MaxSpecks) return;
        if (s.T0 == 0) s.T0 = Seconds;
        specks.Add(s);
    }

    /// <summary>A puff of an ability's smoke, `r` its radius at first, among the battle's (Fumes); `tone` its color, a grey without.</summary>
    void Smoke(double x, double y, double vx, double vy, double r, double life, Color tone = default, double wait = 0)
    {
        if (!fumes.Crowded) fumes.Puff(x, y, vx, vy, r * 4, life, tone.A > 0 ? new Color(tone.R * 1.5f, tone.G * 1.5f, tone.B * 1.5f, 0.85f) : SmokeTint, wait);
    }

    /// <summary>A replay jumping back: ids start again, nothing stays on another ship.</summary>
    void ClearAbilityFx()
    {
        gunHeat.Clear();
        heatedGuns.Clear();
        marks.Clear();
        pendingMarks.Clear();
        shotsInDome.Clear();
        domeHits.Clear();
        specks.Clear();
        foreach (var d in domes.Values) d.Sprite.QueueFree();
        domes.Clear();
    }

    void BuildAbilityLayers()
    {
        abilityDebris = Layer(Depth.Fx - 0.2, "abilityDebris", PaintAbilityDebris);
        abilityLights = Layer(Depth.Fx - 0.1, "abilityLights", DrawAbilityLights);
        var lights = new ShaderMaterial { Shader = new Shader { Code = LightsShader } };
        lights.SetShaderParameter(SoftParam, Assets.SmoothNow);
        abilityLights.Material = lights;
        if (Assets.SmoothNow) abilityLights.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
    }

    // Events.

    const int FlareSparks = 18;

    /// <summary>An ability used: what shows of it at once (Repair, EMP), or what it starts (a mark).</summary>
    void AbilityFx(AbilityUsed a, Entity e)
    {
        if (a.Id == AbilityId.HuntMark)
        {
            pendingMarks.Add((a.EntityId, a.Tx, a.Ty, Seconds));
            return;
        }
        if (Zoom < LodSimple || !OnScreen(e.X, e.Y)) return;
        if (a.Id == AbilityId.Repair) RepairShown(e);
        else if (a.Id == AbilityId.Flares)
        {
            Fling(new Speck { Kind = SpeckKind.Flash, X = e.X, Y = e.Y, R = 16, C = C8(255, 226, 170), Life = 0.16 });
            for (var i = 0; i < FlareSparks; i++)
            {
                var angle = Math.Tau * i / FlareSparks + Between(-0.15, 0.15);
                var far = Between(50, 190);
                Fling(new Speck
                {
                    Kind = SpeckKind.Pop, X = e.X + Math.Cos(angle) * far, Y = e.Y + Math.Sin(angle) * far,
                    T0 = Seconds + far / 900, C = C8(255, 206, 120), Life = Between(0.4, 0.9), G = 0.9,
                });
            }
        }
        else if (a.Id == AbilityId.Emp)
        {
            Fling(new Speck { Kind = SpeckKind.Flash, X = e.X, Y = e.Y, R = 24, C = C8(200, 230, 255), Life = 0.16 });
            Fling(new Speck { Kind = SpeckKind.Wave, X = e.X, Y = e.Y, R = Abilities.Defs[AbilityId.Emp].Radius!.Value, Life = 0.42, Seed = random.NextDouble() * 100 });
        }
    }

    /// <summary>A repair: a flash at the caster, then welding on each ship it mended, here and there over its plating.</summary>
    void RepairShown(Entity caster)
    {
        Fling(new Speck { Kind = SpeckKind.Pop, X = caster.X, Y = caster.Y, C = C8(190, 255, 210), Life = 0.25, G = WeldGlow });
        var reach = Abilities.Defs[AbilityId.Repair].Radius!.Value;
        var now = Seconds;
        foreach (var t in World.Entities)
        {
            if (t.Kind != EntityKind.Ship || t == caster || t.Hull <= 0 || !Worlds.Allies(World, t.Side, caster.Side) || Worlds.Hypot(t.X - caster.X, t.Y - caster.Y) > reach) continue;
            if (!views.TryGetValue(t.Id, out var v) || FxOf(v).Geo is not { } g || !CanSee(t)) continue;
            for (var i = 0; i < Math.Max(2, Welds * WeldSize(t)); i++)
            {
                var w = Between(0.35, 0.7);
                Fling(new Speck { Kind = SpeckKind.Weld, Owner = t.Id, Pt = g.Inside[random.Next(g.Inside.Length)], T0 = now + random.NextDouble() * WeldTime, W = w, Life = w + 1.3 });
            }
        }
    }

    /// <summary>How large the welds of a ship are, 1 from a frigate up: whole, their light hides a craft.</summary>
    static double WeldSize(Entity e) => Math.Min(1, e.Radius * e.Radius / (18 * 18));

    /// <summary>A craft taking off while its carrier's catapults run: a streak down the deck, a puff, a flash, its engine lit.</summary>
    void LaunchShown(Entity craft, Entity carrier)
    {
        if (Zoom < LodSimple || !OnScreen(craft.X, craft.Y) || !CanSee(craft)) return;
        Fling(new Speck { Kind = SpeckKind.Streak, X = craft.X, Y = craft.Y, A = craft.Angle, R = 80, Life = 0.25, G = DeckStreak * DeckGlow });
        var (c, s) = (Math.Cos(carrier.Angle), Math.Sin(carrier.Angle));
        for (var i = 0; i < 3; i++)
        {
            var back = Between(10, 25);
            Smoke(craft.X, craft.Y, -c * back + Between(-6, 6), -s * back + Between(-6, 6), Between(2, 3.5) * DeckStreak, Between(0.4, 0.7));
        }
        Fling(new Speck { Kind = SpeckKind.Pop, X = craft.X, Y = craft.Y, C = C8(255, 214, 150), Life = 0.12, G = DeckGlow });
        Fling(new Speck { Kind = SpeckKind.Tail, Owner = craft.Id, C = EngineTint(craft.Race), Life = 1.2 });
    }

    /// <summary>The ship whose gun fired `p`, its gun, and the firing ability that runs on it, if any.</summary>
    (Entity Hull, Entity Gun, AbilityId Id, double Since)? Firing(Projectile p)
    {
        if (World.Entities.Get(p.From) is not { } gun) return null;
        var hull = gun.Kind == EntityKind.Hardpoint && World.Entities.Get(gun.ParentId) is { } parent ? parent : gun;
        foreach (var a in hull.Abilities)
        {
            if (a.Active > 0 && a.Id is AbilityId.Salvo or AbilityId.Barrage or AbilityId.Broadside)
                return (hull, gun, a.Id, Math.Max(0, Abilities.Defs[a.Id].Duration - a.Active));
        }
        return null;
    }

    /// <summary>How much bigger a shot fired under a barrage or a broadside is drawn: none for a torpedo or a missile.</summary>
    double? Heavy(Projectile p) =>
        p.Kind is WeaponKind.Torpedo or WeaponKind.Missile ? null
        : Firing(p) is { } f ? f.Id switch { AbilityId.Barrage => (double?)BarrageWeight, AbilityId.Broadside => BroadsideWeight, _ => null } : null;

    /// <summary>
    /// A shot fired under a salvo, a barrage or a broadside: a cone of pixels along its barrel instead
    /// of the round spark, and smoke. False when it is an ordinary shot, for the spark.
    /// </summary>
    bool ShotFlash(Projectile p)
    {
        if (Zoom < LodSimple || Firing(p) is not { } f) return false;
        var ps = views.TryGetValue(f.Hull.Id, out var hv) ? hv.Scale : 1;
        var a = Math.Atan2(p.Vy, p.Vx);
        var heavy = f.Gun.Kind == EntityKind.Hardpoint && Ids.IsRole(f.Gun.Type) && Ids.Role(f.Gun.Type) == HardpointRole.HeavyTurret;
        var volley = f.Id == AbilityId.Broadside && f.Since < 0.6;
        var n = f.Id == AbilityId.Salvo ? 4 * SalvoFlash : (heavy ? 6 : 4) * (f.Id == AbilityId.Barrage ? BarrageFlash : BroadsideFlash) * (volley ? 1.3 : 1);
        Fling(new Speck { Kind = SpeckKind.Muzzle, X = p.X, Y = p.Y, A = a, N = Js.Round(n), Ps = ps, Life = 0.11 });
        if (!OnScreen(p.X, p.Y)) return true;
        if (f.Id == AbilityId.Salvo)
        {
            // Out of vents on each flank of the hull, blown aside.
            if (hv is null || FxOf(hv).Geo is not { } g) return true;
            var plate = PlateOf(f.Hull, hv, g);
            var b = g.Box;
            var (c, s) = (Math.Cos(f.Hull.Angle + Facing), Math.Sin(f.Hull.Angle + Facing));
            for (var side = -1; side <= 1; side += 2)
            {
                var at = plate.At((b.Position.X + b.End.X) / 2.0 + side * b.Size.X * 0.22, b.Position.Y + b.Size.Y * 0.5);
                var (ox, oy) = (side * 16 * c - 6 * s, side * 16 * s + 6 * c);
                for (var i = 0; i < 2; i++)
                {
                    Smoke(at.X, at.Y, ox + Between(-5, 5), oy + Between(-5, 5), Between(2.5, 4) * (0.5 + SalvoSmoke), Between(0.7, 1.2));
                }
            }
            return true;
        }
        var smoke = f.Id == AbilityId.Barrage ? BarrageSmoke : BroadsideSmoke;
        for (var i = 0; i < (volley ? 5 : 2); i++)
        {
            Smoke(p.X, p.Y, Math.Cos(a) * 16 + Between(-8, 8), Math.Sin(a) * 16 + Between(-8, 8), Between(2.5, 4.5) * (0.5 + smoke) * (volley ? 1.5 : 1), Between(0.9, 1.8));
        }
        return true;
    }

    // Every frame.

    static bool Stunned(Entity e) => e.Effects.Stunned > 0;

    /// <summary>How see-through a cloaked ship is now: fading as its cloak comes up.</summary>
    static double CloakAlpha(Entity e) => 1 + (CloakSeen - 1) * Running(e, AbilityId.Cloak).Amp;

    /// <summary>After the views: heat, marks, overlays, afterburners, cloaks, arcs and spores, paint, domes.</summary>
    void SyncAbilities(double delta)
    {
        var now = Seconds;
        var z = Zoom;
        var simple = z < LodSimple;
        var rect = ViewRect();
        // Spent bits go once a frame.
        var kept = 0;
        for (var i = 0; i < specks.Count; i++)
        {
            var s = specks[i];
            if (now - s.T0 < s.Life) specks[kept++] = s;
        }
        specks.RemoveRange(kept, specks.Count - kept);
        ResolveMarks(now);
        grafted.Clear();
        filaments.Clear();
        // Grafts first: the ships they reach take their veins below.
        foreach (var e in World.Entities)
        {
            if (e.Abilities.Count == 0) continue;
            var (amp, since) = Running(e, AbilityId.Graft);
            if (amp <= 0) continue;
            var reach = Abilities.Defs[AbilityId.Graft].Radius!.Value;
            var i = 0;
            foreach (var t in World.Entities)
            {
                if (t.Kind != EntityKind.Ship || t == e || !Worlds.Allies(World, t.Side, e.Side) || Worlds.Hypot(t.X - e.X, t.Y - e.Y) > reach) continue;
                grafted[t.Id] = Math.Max(grafted.GetValueOrDefault(t.Id), amp);
                if (i < 12) filaments.Add((e.Id, t.Id, i, amp, since));
                i++;
            }
        }
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship) continue;
            HeatGuns(e, delta);
            if (!views.TryGetValue(e.Id, out var v)) continue;
            var fxs = e.Effects;
            // Passed over once nothing of it runs or shows: most ships, most of the time.
            var busy = e.Hero is not null || fxs.Stunned > 0 || fxs.Corroded > 0 || v.Fx is { Lit: true } || grafted.ContainsKey(e.Id) || HasRunning(e);
            if (!busy) continue;
            var fx = FxOf(v);
            if (fx.Geo is not { } g) continue;
            var shown = v.Shown && rect.Grow((float)e.Radius + 40).HasPoint(new Vector2((float)e.X, (float)e.Y));
            // Corrosion: its rust spreads over its 8 s, comes up and goes.
            var corroded = fxs.Corroded > 0 && shown && !simple ? Smooth(0, 0.3, Abilities.Corroded - fxs.Corroded) * Smooth(0, 0.45, fxs.Corroded) : 0;
            if (corroded > 0 && fx.Rust is null)
            {
                fx.Rust = FieldSprite(e, v, rustShader ??= new Shader { Code = RustShader }, false);
                ((ShaderMaterial)fx.Rust.Material).SetShaderParameter(GrainParam, RustGrain);
                ((ShaderMaterial)fx.Rust.Material).SetShaderParameter(SpreadParam, RustSpread);
            }
            if (corroded > 0) corroded = SporeRust(e, (ShaderMaterial?)fx.Rust?.Material, corroded);
            Shade(fx.Rust, corroded);
            if (corroded > 0) ((ShaderMaterial)fx.Rust!.Material).SetShaderParameter(ProgressParam, (float)Math.Clamp(1 - fxs.Corroded / Abilities.Corroded, 0, 1));
            var veins = shown && !simple ? grafted.GetValueOrDefault(e.Id) * GraftVeins * GraftGlow : 0;
            if (veins > 0 && fx.Veins is null) fx.Veins = FieldSprite(e, v, veinsShader ??= new Shader { Code = VeinsShader }, false);
            Shade(fx.Veins, veins);
            var (over, overSince) = Running(e, AbilityId.Overcharge);
            var film = shown && !simple ? over * FilmAmount : 0;
            if (film > 0 && fx.Film is null)
            {
                fx.Film = FieldSprite(e, v, filmShader ??= new Shader { Code = FilmShader }, true);
                ((ShaderMaterial)fx.Film.Material).SetShaderParameter(GapParam, FilmGap);
                ((ShaderMaterial)fx.Film.Material).SetShaderParameter(SpeedParam, FilmSpeed);
            }
            Shade(fx.Film, film);
            if (film > 0)
            {
                var m = (ShaderMaterial)fx.Film!.Material;
                m.SetShaderParameter(FreshParam, (float)Math.Max(0, 1 - overSince * 1.25));
                m.SetShaderParameter(ZoomParam, (float)z);
            }
            SyncCloak(e, v, fx);
            SyncBurner(e, v, fx, shown && !simple ? Running(e, AbilityId.Sprint).Amp : 0);
            if (e.Hero is not null && !fx.Painted) PaintHero(e, v, fx, g);
            if (fx.Painted) PlaceStar(v, fx, z);
            if (fx.BigCrown is null && fx.Painted && World.Mode.Flagships.TryGetValue(e.Side, out var flag) && flag == e.Id) PaintCrown(e, v, fx, g, e.Side);
            if (fx.BigCrown is not null) PlaceCrown(v, fx, z);
            if (!shown || simple || !CanSee(e)) continue;
            var plate = PlateOf(e, v, g);
            if (fxs.Stunned > 0)
            {
                // Arcs from one point of its edge to another a fair way along it.
                fx.Arcs = Math.Min(fx.Arcs + delta * StunArcs, 2);
                var span = g.Opaque;
                for (; fx.Arcs >= 1; fx.Arcs--)
                {
                    var a = g.Edge[random.Next(g.Edge.Length)];
                    for (var i = 0; i < 12; i++)
                    {
                        var b = g.Edge[random.Next(g.Edge.Length)];
                        var d = a.DistanceTo(b);
                        if (d <= span * 0.2 || d >= span * 0.75) continue;
                        Fling(new Speck { Kind = SpeckKind.Arc, Pts = Bolt(plate.At(a), plate.At(b), 0.3, 4), Life = Between(0.07, 0.14), C = C8(140, 190, 255), G = StunGlow });
                        break;
                    }
                }
            }
            else fx.Arcs = 0;
            if (corroded > 0)
            {
                fx.Spores = Math.Min(fx.Spores + delta * 14 * RustMotes, 2);
                for (; fx.Spores >= 1; fx.Spores--)
                {
                    var at = plate.At(g.Inside[random.Next(g.Inside.Length)]);
                    var t = random.NextDouble() * Math.Tau;
                    Fling(new Speck { Kind = SpeckKind.Spore, X = at.X, Y = at.Y, Vx = Math.Cos(t) * 9, Vy = Math.Sin(t) * 9, Life = Between(0.8, 1.6), R = Between(0.6, 1.3) });
                }
            }
        }
        // A ship gone while its guns were hot leaves no heat behind.
        foreach (var id in gunHeat.Keys)
        {
            if (World.Entities.Has(id)) continue;
            gunHeat.Remove(id);
            heatedGuns.Remove(id);
        }
        SyncDomes(z, rect);
    }

    /// <summary>Whether any of an entity's abilities runs: most never do, and are passed over.</summary>
    static bool HasRunning(Entity e)
    {
        foreach (var a in e.Abilities)
        {
            if (a.Active > 0) return true;
        }
        return false;
    }

    /// <summary>A ship's guns heat up while it fires under a salvo, a barrage or a broadside, and cool down after.</summary>
    void HeatGuns(Entity e, double delta)
    {
        var firing = false;
        var has = false;
        foreach (var a in e.Abilities)
        {
            if (a.Id is not (AbilityId.Salvo or AbilityId.Barrage or AbilityId.Broadside)) continue;
            has = true;
            firing |= a.Active > 0;
        }
        if (!has) return;
        var h = gunHeat.GetValueOrDefault(e.Id);
        h = Math.Clamp(h + delta * (firing ? HeatUp : -HeatDown), 0, 1);
        if (h > 0) gunHeat[e.Id] = h;
        else if (gunHeat.Remove(e.Id)) heatedGuns.Remove(e.Id);
    }

    /// <summary>Marks just made find their target (the marked enemy nearest the point aimed at); spent marks are dropped.</summary>
    void ResolveMarks(double now)
    {
        for (var i = pendingMarks.Count - 1; i >= 0; i--)
        {
            var (hunter, x, y, at) = pendingMarks[i];
            Entity? best = null;
            var bestD = 160.0;
            foreach (var e in World.Entities)
            {
                if (e.Effects.Marked <= 0 || e.Kind != EntityKind.Ship) continue;
                var d = Worlds.Hypot(e.X - x, e.Y - y);
                if (d < bestD) (best, bestD) = (e, d);
            }
            if (best is not null && views.TryGetValue(best.Id, out var v) && FxOf(v).Geo is { } g) marks[best.Id] = (hunter, g.Inside[random.Next(g.Inside.Length)]);
            if (best is not null || now - at > 1) pendingMarks.RemoveAt(i);
        }
        if (marks.Count == 0) return;
        foreach (var id in marks.Keys)
        {
            if (World.Entities.Get(id) is not { Effects.Marked: > 0 }) marks.Remove(id);
        }
    }

    /// <summary>The hull's sprites ripple while cloaked; back to their own look once out of it.</summary>
    static void SyncCloak(Entity e, View v, HullFx fx)
    {
        var amp = Running(e, AbilityId.Cloak).Amp;
        var on = amp > 0;
        if (on && fx.Cloak is null) fx.Cloak = new ShaderMaterial { Shader = cloakShader ??= new Shader { Code = CloakShader } };
        if (on != fx.Cloaked)
        {
            fx.Cloaked = on;
            fx.Cloak!.SetShaderParameter(SoftParam, Assets.SmoothNow);
            for (var i = 0; i < v.Hull.Count; i++)
            {
                var key = v.Look.Layers[i].Key;
                v.Hull[i].Material = on ? fx.Cloak : Coat(v.Hull[i], key, Steady(e));
                // The ripple reads the texture as it is; the page's material finds the smooth drawing by itself.
                if (v.Hull[i] is Sprite2D s) (s.Texture, s.TextureFilter) = on ? (Assets.Frame(key), Assets.Filter(key)) : (Assets.Plated(key), CanvasItem.TextureFilterEnum.ParentNode);
            }
        }
        if (on) fx.Cloak!.SetShaderParameter(WaveParam, (float)(CloakWave * amp));
    }

    /// <summary>
    /// An afterburner: the engine's own flame, below its nozzles, drawn longer, flickering, with a
    /// white-hot root added over it. Two canvases under the view, in place of its engine.
    /// </summary>
    void SyncBurner(Entity e, View v, HullFx fx, double amp)
    {
        // Lit as its engine is: under way, not stunned.
        var on = amp > 0 && e.Speed > 5 && v.Engine is not null && v.Look.Engine is string ek && Assets.FlameOf(ek) is not null && !Stunned(e);
        fx.Burning = on;
        if (!on)
        {
            if (fx.Burner is { Visible: true })
            {
                fx.Burner.Visible = false;
                fx.BurnerGlow!.Visible = false;
            }
            return;
        }
        if (fx.Burner is null)
        {
            var filter = Assets.SmoothNow ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest;
            fx.Burner = new DrawCanvas { OnDraw = c => PaintBurner(c, v, false), TextureFilter = filter };
            fx.BurnerGlow = new DrawCanvas { OnDraw = c => PaintBurner(c, v, true), TextureFilter = filter, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
            v.Root.AddChild(fx.Burner);
            v.Root.AddChild(fx.BurnerGlow);
            // Where the engine is, under the hull.
            var at = v.Engine!.GetIndex();
            v.Root.MoveChild(fx.Burner, at + 1);
            v.Root.MoveChild(fx.BurnerGlow, at + 2);
        }
        var flame = Assets.FlameOf(v.Look.Engine!)!;
        var len = Math.Max(1, fx.Geo!.H - flame.Top);
        var want = SprintLength * e.Radius / v.Scale;
        var t = Seconds;
        fx.BurnK = (float)((1 + (Math.Max(1, want / len) - 1) * amp) * (1 + SprintFlicker * 0.12 * (Math.Sin(t * 37) * 0.6 + Math.Sin(t * 23.7) * 0.4)));
        fx.Burner.Visible = true;
        fx.BurnerGlow!.Visible = true;
        fx.BurnerGlow.Modulate = new Color(1, 1, 1, (float)Math.Min(1, SprintGlow * amp));
        fx.Burner.QueueRedraw();
        fx.BurnerGlow.QueueRedraw();
    }

    static void PaintBurner(DrawCanvas c, View v, bool glow)
    {
        if (v.Fx is not { } fx || v.Look.Engine is not string ek || Assets.FlameOf(ek) is not { } flame) return;
        var frames = Assets.Anim(ek, true);
        var count = Math.Max(1, frames.GetFrameCount(DefaultAnim));
        var tex = frames.GetFrameTexture(DefaultAnim, (int)(Seconds * 22 + v.Root.GetInstanceId() % 97) % count);
        var size = tex.GetSize();
        var (w, h, top) = (size.X, size.Y, (float)flame.Top);
        var (len, k) = (h - top, fx.BurnK);
        c.DrawSetTransform(Vector2.Zero, 0, Vector2.One * (float)v.Scale);
        var (x0, y0) = (-w / 2, top - h / 2);
        if (!glow)
        {
            c.DrawTextureRectRegion(tex, new Rect2(x0, -h / 2, w, top), new Rect2(0, 0, w, top));
            c.DrawTextureRectRegion(tex, new Rect2(x0, y0, w, len * k), new Rect2(0, top, w, len));
            return;
        }
        c.DrawTextureRectRegion(tex, new Rect2(x0, y0, w, len * (1 + (k - 1) * 0.4f)), new Rect2(0, top, w, len));
        c.DrawTextureRectRegion(tex, new Rect2(x0, y0, w, len * 0.5f * (1 + (k - 1) * 0.25f)), new Rect2(0, top, w, len * 0.5f));
    }

    // A hero's star.

    /// <summary>
    /// A hero's star, painted on the widest clear plating left by its parts: on its keel, or as a
    /// pair on its wings; worn, kept on the hull only. Drawn once into a texture of its sprite's
    /// size, twice as fine, under its view.
    /// </summary>
    void PaintHero(Entity e, View v, HullFx fx, HullGeo g)
    {
        fx.Painted = true;
        var l = v.Look.Layers[0];
        var s = v.Scale;
        var (w, h) = (g.W, g.H);
        var clear = ClearMap(e, v, g);
        double At(double u, double vv)
        {
            var (x, y) = ((int)Math.Floor(u + w / 2.0), (int)Math.Floor(vv + h / 2.0));
            return x < 0 || y < 0 || x >= w || y >= h ? -9 : clear[y * w + x];
        }
        var b = g.Box;
        var cx = (b.Position.X + b.End.X) / 2.0 - w / 2.0;
        var cy = (b.Position.Y + b.End.Y) / 2.0 - h / 2.0;
        var want = b.Size.X * HeroStarSize / 2;
        var vp = cy - HeroStarAt * b.Size.Y / 2;
        (double Score, double R, double U, double V, bool Keel)? best = null;
        for (var y = b.Position.Y; y < b.End.Y; y++)
        {
            for (var x = b.Position.X; x < b.End.X; x++)
            {
                var (u, vv) = (x + 0.5 - w / 2.0, y + 0.5 - h / 2.0);
                var keel = Math.Abs(u - cx) < 1;
                var r = At(u, vv);
                if (r <= 0.5) continue;
                if (!keel)
                {
                    if (u < cx) continue;
                    r = Math.Min(r, Math.Min(At(2 * cx - u, vv), u - cx - 0.5));
                }
                var e2 = Math.Min(r, want);
                var score = e2 - 0.04 * Math.Abs(vv - vp) - (keel ? 0 : 0.6);
                if (best is null || score > best.Value.Score) best = (score, e2, u, vv, keel);
            }
        }
        var half = new Vector2(w / 2f, h / 2f);
        fx.BigAt = new Vector2((float)cx, (float)(best is { Keel: true } k ? k.V : cy)) + half;
        if (best is { } bs)
        {
            fx.StarRadius = bs.R;
            fx.Stars = bs.Keel ? [new Vector2((float)bs.U, (float)bs.V) + half] : [new Vector2((float)bs.U, (float)bs.V) + half, new Vector2((float)(2 * cx - bs.U), (float)bs.V) + half];
            fx.Paint = new Sprite2D
            {
                Texture = StarTexture(g, fx.Stars, bs.R), TextureFilter = PaintFilter,
                Position = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius)), Scale = Vector2.One * (float)(s / 2), Modulate = new Color(1, 1, 1, (float)HeroAlpha),
            };
            v.Root.AddChild(fx.Paint);
        }
        // Too small to read on its hull from afar: one star, HeroStarMin pixels wide on screen whatever
        // the zoom, and opaque: at 75 % it melted into pale canopies.
        fx.BigStar = new Sprite2D
        {
            Texture = BigStarTexture(), TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = new Vector2((float)(l.X * e.Radius + (fx.BigAt.X - w / 2.0) * s), (float)(l.Y * e.Radius + (fx.BigAt.Y - h / 2.0) * s)),
            Visible = false,
        };
        v.Root.AddChild(fx.BigStar);
    }

    /// <summary>Plating clear of the parts drawn over it: for each pixel of the hull's sprite, how far its middle is from the edge and the parts.</summary>
    float[] ClearMap(Entity e, View v, HullGeo g)
    {
        var l = v.Look.Layers[0];
        var s = v.Scale;
        var (w, h) = (g.W, g.H);
        var parts = Worlds.ChildrenOf(World, e.Id).Select(t => (U: (t.Oy - l.X * e.Radius) / s, V: (-t.Ox - l.Y * e.Radius) / s, R: t.Radius * 1.15 / s)).ToList();
        var clear = new float[w * h];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var (u, vv) = (x + 0.5 - w / 2.0, y + 0.5 - h / 2.0);
                var r = -g.D(x, y);
                foreach (var p in parts) r = Math.Min(r, Worlds.Hypot(u - p.U, vv - p.V) - p.R);
                clear[y * w + x] = (float)r;
            }
        }
        return clear;
    }

    /// <summary>The painted stars, or the one big star when they would be under HeroStarMin pixels across on screen.</summary>
    static void PlaceStar(View v, HullFx fx, double zoom)
    {
        var big = fx.StarRadius * 2 * v.Scale * zoom < HeroStarMin;
        if (fx.Paint is not null && fx.Paint.Visible == big) fx.Paint.Visible = !big;
        if (fx.BigStar is null) return;
        if (fx.BigStar.Visible != big) fx.BigStar.Visible = big;
        if (big) fx.BigStar.Scale = Vector2.One * (float)(1 / zoom);
    }

    static ImageTexture? bigStar;

    /// <summary>Distance from a five-pointed star's outline, its points `r` from its middle; negative within it.</summary>
    static double StarDistance(double x, double y, double r)
    {
        Span<Vector2> pts = stackalloc Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var a = -Math.PI / 2 + i * Math.PI / 5;
            var rr = i % 2 == 1 ? r * 0.4 : r;
            pts[i] = new Vector2((float)(Math.Cos(a) * rr), (float)(Math.Sin(a) * rr));
        }
        var p = new Vector2((float)x, (float)y);
        var (d, inside) = (double.MaxValue, false);
        for (int i = 0, j = 9; i < 10; j = i++)
        {
            var (a, b) = (pts[j], pts[i]);
            var ab = b - a;
            var t = Math.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1);
            d = Math.Min(d, (a + ab * t - p).Length());
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        return inside ? -d : d;
    }

    /// <summary>How what is painted on a hull is read.</summary>
    static CanvasItem.TextureFilterEnum PaintFilter => Assets.SmoothNow ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest;

    /// <summary>Wear over the paint: blotches of three sizes, as a 96-pixel pattern stretched over the hull; square, or melting into one another in the smooth drawing.</summary>
    static readonly float[] Wear = MakeWear();

    static float[] MakeWear()
    {
        const int n = 96;
        var v = new double[n * n];
        for (var o = 0; o < 3; o++)
        {
            var s = 4 << o;
            for (var i = 0; i < n * n; i++)
            {
                var (x, y) = (i % n, i / n);
                double At(int cx, int cy)
                {
                    var h = Math.Sin(cx * 12.9898 + cy * 78.233 + o * 7.1) * 43758.5453;
                    return h - Math.Floor(h);
                }
                var (cx, cy) = (x / s, y / s);
                var (u, w) = Assets.SmoothNow ? (Smooth(0, s, x % s), Smooth(0, s, y % s)) : (0, 0);
                v[i] += ((At(cx, cy) * (1 - u) + At(cx + 1, cy) * u) * (1 - w) + (At(cx, cy + 1) * (1 - u) + At(cx + 1, cy + 1) * u) * w) / (1 << o);
            }
        }
        if (Assets.SmoothNow) return [.. v.Select(t => (float)Smooth(0.5, 0.64, t / 1.75))];
        return [.. v.Select(t => t / 1.75 > 0.62 ? 1f : t / 1.75 > 0.55 ? 120 / 255f : 0f)];
    }

    /// <summary>What is left of the paint of a hull at (u, v), in its sprite's pixels: 1 where it is whole.</summary>
    static float Kept(HullGeo g, double u, double v)
    {
        var across = Math.Max(g.W, g.H) + 8.0;
        var (x, y) = ((int)Math.Floor((u - g.W / 2.0 + across / 2) / across * 96), (int)Math.Floor((v - g.H / 2.0 + across / 2) / across * 96));
        return (float)(1 - HeroWear * (x is >= 0 and < 96 && y is >= 0 and < 96 ? Wear[y * 96 + x] : 0));
    }

    /// <summary>
    /// A painted texel, `d` pixels out of the shape's outline (negative within): the paint, `edge` of dark
    /// line past `from`, nothing beyond. In the smooth drawing, each gives way to the next over a texel.
    /// </summary>
    static Color Painted(double d, double from, double edge, Color paint)
    {
        if (!Assets.SmoothNow) return d <= from ? paint : d <= from + edge ? HeroLine : default;
        var line = HeroLine.Lerp(paint, (float)Math.Clamp(0.5 + (from - d) * 2, 0, 1));
        return line with { A = line.A * (float)Math.Clamp(0.5 + (from + edge - d) * 2, 0, 1) };
    }

    static ImageTexture StarTexture(HullGeo g, Vector2[] stars, double r)
    {
        const int f = 2;
        var (w, h) = (g.W * f, g.H * f);
        var data = new byte[w * h * 4];
        for (var ty = 0; ty < h; ty++)
        {
            for (var tx = 0; tx < w; tx++)
            {
                var (u, v) = ((tx + 0.5) / f, (ty + 0.5) / f);
                // Near a star (its points within r, its rim one pixel out), and on the hull only, where its sprite is drawn.
                var sd = double.MaxValue;
                foreach (var s in stars)
                {
                    if (Math.Abs(u - s.X) <= r + 1 && Math.Abs(v - s.Y) <= r + 1) sd = Math.Min(sd, StarDistance(u - s.X, v - s.Y, r));
                }
                if (sd > 1.25 || g.D(u - 0.5, v - 0.5) >= 0) continue;
                var c = Painted(sd, 0, 1, HeroPaint);
                c.A *= Kept(g, u, v);
                var i = (ty * w + tx) * 4;
                (data[i], data[i + 1], data[i + 2], data[i + 3]) = ((byte)(c.R * 255), (byte)(c.G * 255), (byte)(c.B * 255), (byte)(c.A * 255));
            }
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8, data));
    }

    /// <summary>
    /// The far star, one texel to a pixel on screen: HeroStarMin pixels drawn by hand within a
    /// dark rim, unworn. Traced from a polygon at that size, it lost its points and melted into
    /// pale canopies.
    /// </summary>
    static readonly string[] BigStarPixels = ["...#...", "..###..", "#######", ".#####.", "..###..", ".##.##.", ".#...#."];

    static ImageTexture BigStarTexture() => bigStar ??= PixelMark(BigStarPixels, HeroPaint);

    /// <summary>A mark drawn by hand, one texel a pixel, in `color` within a dark rim one pixel wide.</summary>
    static ImageTexture PixelMark(string[] rows, Color color)
    {
        var (w, h) = (rows[0].Length + 2, rows.Length + 2);
        bool On(int x, int y) => x >= 1 && y >= 1 && x <= w - 2 && y <= h - 2 && rows[y - 1][x - 1] == '#';
        var data = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var rim = false;
                for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++) rim |= On(x + dx, y + dy);
                var c = On(x, y) ? color : rim ? HeroLine : default;
                var i = (y * w + x) * 4;
                (data[i], data[i + 1], data[i + 2], data[i + 3]) = ((byte)(c.R * 255), (byte)(c.G * 255), (byte)(c.B * 255), (byte)(c.A * 255));
            }
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8, data));
    }

    // Domes.

    /// <summary>Each running dome a bubble round its caster; shots of its foes crossing into it strike it.</summary>
    void SyncDomes(double z, Rect2 rect)
    {
        (shotsInDome, shotsInDomeNext) = (shotsInDomeNext, shotsInDome);
        shotsInDome.Clear();
        foreach (var e in World.Entities)
        {
            if (e.Abilities.Count == 0) continue;
            var (amp, id) = (0.0, AbilityId.ShieldDome);
            foreach (var a in e.Abilities)
            {
                if (a.Active <= 0 || a.Id is not (AbilityId.ShieldDome or AbilityId.SiegeShield or AbilityId.Aegis)) continue;
                (amp, id) = (Running(e, a.Id).Amp, a.Id);
            }
            var r = amp > 0 ? Abilities.Defs[id].Radius!.Value : 0;
            var shown = amp > 0 && CanSee(e) && rect.Grow((float)r).HasPoint(new Vector2((float)e.X, (float)e.Y));
            if (!shown)
            {
                if (domes.TryGetValue(e.Id, out var gone)) gone.Sprite.Visible = false;
                continue;
            }
            if (!domes.TryGetValue(e.Id, out var dome))
            {
                blank ??= ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));
                var m = new ShaderMaterial { Shader = domeShader ??= new Shader { Code = DomeShader } };
                m.SetShaderParameter(RimParam, DomeRim);
                m.SetShaderParameter(CellsParam, DomeCells);
                var sprite = new Sprite2D { Texture = blank, Material = m, ZIndex = Depth.Z(Depth.Fx - 0.3) };
                worldRoot.AddChild(sprite);
                domes[e.Id] = dome = (sprite, m);
            }
            dome.Sprite.Visible = true;
            dome.Sprite.Position = new Vector2((float)e.X, (float)e.Y);
            dome.Sprite.Scale = Vector2.One * (float)(2.04 * r / 4);
            dome.Material.SetShaderParameter(RadiusParam, (float)r);
            dome.Material.SetShaderParameter(ZoomParam, (float)z);
            dome.Material.SetShaderParameter(AmountParam, (float)(amp * (0.9 + 0.1 * Math.Sin(Seconds * 1.3))));
            foreach (var p in World.Projectiles)
            {
                if (!Worlds.Foes(World, p.Side, e.Side)) continue;
                var d = Worlds.Hypot(p.X - e.X, p.Y - e.Y);
                if (d > r + 80) continue;
                var inside = d < r;
                if (inside && shotsInDomeNext.TryGetValue(p.Id, out var was) && !was && domeHits.Count < 48) domeHits.Add((e.Id, Math.Atan2(p.Y - e.Y, p.X - e.X), Seconds));
                shotsInDome[p.Id] = inside;
            }
        }
        // Domes gone with their casters.
        if (domes.Count == 0) return;
        foreach (var (id, d) in domes)
        {
            if (World.Entities.Has(id)) continue;
            d.Sprite.QueueFree();
            domes.Remove(id);
        }
    }

    // Drawing.

    /// <summary>A signal light: a hard square core (round, smooth) and a halo, never smaller on screen than a few pixels.</summary>
    static void Strobe(CanvasItem g, Vector2 p, Color c, double a, double core, double halo, double z, double least = 13)
    {
        if (a <= 0.01) return;
        var r = Math.Max(core, 1.3 / z);
        var h = Math.Max(halo, least / z);
        Draw.Glow(g, p.X, p.Y, h, Alpha(c, a * 0.6), z);
        Draw.Glow(g, p.X, p.Y, h * 0.4, Alpha(c, a * 0.9), z);
        Core(g, p, r, Alpha(c.Lerp(Colors.White, 0.7f), a));
    }

    /// <summary>A mote (a spore): a square core at least two screen pixels across and a small halo.</summary>
    static void Mote(CanvasItem g, Vector2 p, Color c, double a, double core, double z)
    {
        if (a <= 0.01) return;
        var r = Math.Max(core, 1 / z);
        Draw.Glow(g, p.X, p.Y, Math.Max(r * 4, 6 / z), Alpha(c, a * 0.55), z);
        Core(g, p, r, Alpha(c.Lerp(Colors.White, 0.45f), a));
    }

    /// <summary>The bright heart of a light, `r` from its middle to its edge: a square, or a disc with a soft rim.</summary>
    static void Core(CanvasItem g, Vector2 p, double r, Color c)
    {
        if (Assets.SmoothNow) Draw.Dot(g, p, new Vector2((float)r * 1.5f, 0), new Vector2(0, (float)r * 1.5f), c, 0.4f);
        else Draw.Rect(g, p.X - r, p.Y - r, r * 2, r * 2, c);
    }

    /// <summary>Lightning by midpoint displacement: irregular at every scale, unlike an even zigzag.</summary>
    Vector2[] Bolt(Vector2 a, Vector2 b, double rough, int depth)
    {
        // Each pass halves every segment, its middle thrown aside by half as much as the pass before.
        var n = 1 << depth;
        var pts = new Vector2[n + 1];
        (pts[0], pts[n]) = (a, b);
        var amp = a.DistanceTo(b) * rough;
        for (var step = n; step > 1; step /= 2, amp *= 0.5)
        {
            for (var i = step / 2; i < n; i += step)
            {
                var (p, q) = (pts[i - step / 2], pts[i + step / 2]);
                var len = Math.Max(1e-3f, p.DistanceTo(q));
                var o = (float)((random.NextDouble() - 0.5) * amp);
                pts[i] = (p + q) / 2 + new Vector2(-(q.Y - p.Y), q.X - p.X) / len * o;
            }
        }
        return pts;
    }

    static void Polyline(CanvasItem g, Vector2[] pts, Color c, double width)
    {
        for (var i = 1; i < pts.Length; i++) Draw.Stroke(g, pts[i - 1].X, pts[i - 1].Y, pts[i].X, pts[i].Y, c, width);
    }

    /// <summary>Everything the abilities light up, added over the battle.</summary>
    void DrawAbilityLights(CanvasItem g)
    {
        var z = Zoom;
        var t = Seconds;
        var rect = ViewRect();
        foreach (var e in World.Entities)
        {
            var charge = Charge(e);
            if (e.Kind != EntityKind.Ship || (!HasRunning(e) && e.Effects.Marked <= 0 && charge <= 0 && !gunHeat.ContainsKey(e.Id))) continue;
            if (!rect.Grow((float)e.Radius + 40).HasPoint(new Vector2((float)e.X, (float)e.Y)) || !CanSee(e)) continue;
            if (!views.TryGetValue(e.Id, out var v) || !v.Shown || FxOf(v).Geo is not { } geo) continue;
            var p = PlateOf(e, v, geo);
            HullLights(g, e, v, geo, p, z, t);
            if (e.Effects.Marked > 0) MarkLight(g, e, geo, p, z, t);
            if (charge > 0 && z >= LodSimple) ChargeLights(g, e, v, geo, p, charge, z, t);
        }
        hotGuns.Flush(g);
        foreach (var (from, to, i, amp, since) in filaments) Filament(g, from, to, i, amp, since, z, t);
        DomeHitLights(g, z, t);
        StrikeLights(g, z, t);
        SummonLights(g, z, t);
        PaintSpecks(g, z, t, false);
    }

    void PaintAbilityDebris(CanvasItem g) => PaintSpecks(g, Zoom, Seconds, true);

    /// <summary>What a running ability lights on its own hull.</summary>
    void HullLights(CanvasItem g, Entity e, View v, HullGeo geo, Plate p, double z, double t)
    {
        foreach (var a in e.Abilities)
        {
            if (a.Active <= 0) continue;
            var amp = Running(e, a.Id).Amp;
            switch (a.Id)
            {
                case AbilityId.Sprint when v.Fx!.Burning && Assets.FlameOf(v.Look.Engine!) is { } flame:
                    // The nozzles glow where the flame leaves them.
                    var ec = EngineTint(e.Race);
                    foreach (var (x, w) in flame.Nozzles)
                    {
                        var at = p.At(x, flame.Top + 1);
                        Draw.Glow(g, at.X, at.Y, Math.Max(w * p.Pixel * 2.2, 6 / z), Alpha(ec, 0.4 * SprintGlow * amp), z);
                    }
                    break;
                case AbilityId.Taunt:
                    for (var i = 0; i < 3; i++)
                    {
                        var at = p.At(geo.Tips[i]);
                        if (i < 2)
                        {
                            // Wingtips: a white double flash, each on its own beat.
                            var ph = (t * TauntFrequency + i * 0.5) % 1;
                            var on = ph < 0.11 || (ph > 0.2 && ph < 0.31);
                            Strobe(g, at, C8(255, 246, 236), amp * (on ? 1 : 0.25), TauntSize * (on ? 0.3 : 0.18), TauntSize * (on ? 6.5 : 1.5), z);
                        }
                        else
                        {
                            // The bow: a red beacon, breathing slowly.
                            var on = 0.5 + 0.5 * Math.Cos(t * TauntFrequency * 0.5 % 1 * Math.Tau);
                            Strobe(g, at, C8(255, 60, 44), amp * (0.3 + 0.7 * on * on), TauntSize * 0.28, TauntSize * (2 + 3.5 * on), z);
                        }
                    }
                    break;
                case AbilityId.Charge:
                    var breath = 0.8 + 0.2 * Math.Sin(t * 14);
                    for (var i = 0; i < 3; i++)
                    {
                        var at = p.At(geo.Tips[i]);
                        Draw.Glow(g, at.X, at.Y, Math.Max(e.Radius * (i == 2 ? 0.9 : 0.5), 8 / z), C8(255, 120, 40, amp * breath * (i == 2 ? 0.75 : 0.45)), z);
                    }
                    break;
                case AbilityId.Launch:
                {
                    // The deck's lights along its keel, lit one after the other toward the bow.
                    var b = geo.Box;
                    var cx = (b.Position.X + b.End.X) / 2.0;
                    const int n = 12;
                    var (y0, y1) = (b.Position.Y + b.Size.Y * 0.1, b.End.Y - 1 - b.Size.Y * 0.16);
                    for (var i = 0; i < n; i++)
                    {
                        var y = Math.Floor(y1 + (y0 - y1) * i / (n - 1));
                        var ph = ((t * DeckSpeed - (double)i / n) % 1 + 1) % 1;
                        for (var side = -1; side <= 1; side += 2)
                        {
                            var x = Math.Floor(cx + side * 2.5);
                            Pixels(g, p, x, y, 1, 1, C8(255, 190, 110, 0.35 * amp));
                            if (ph <= 0.14) Strobe(g, p.At(x + 0.5, y + 0.5), C8(255, 196, 110), amp * DeckGlow * (1 - ph / 0.14 * 0.5), p.Pixel * 0.5, 6, z);
                        }
                    }
                    break;
                }
            }
        }
        if (gunHeat.TryGetValue(e.Id, out var heat)) HotGuns(g, e, geo, p, heat, z);
    }

    /// <summary>The hot barrels of the smooth drawing, every ship's sent together: one by one, they were some eighty draw calls in a large battle.</summary>
    readonly SpriteBatch hotGuns = new();

    /// <summary>Hot guns: a salvo's torpedo tubes, a barrage's or a broadside's barrels, glowing as they heat.</summary>
    void HotGuns(CanvasItem g, Entity e, HullGeo geo, Plate p, double heat, double z)
    {
        var salvo = false;
        var guns = 0.0;
        foreach (var a in e.Abilities)
        {
            if (a.Id == AbilityId.Salvo) salvo = true;
            else if (a.Id == AbilityId.Barrage) guns = Math.Max(guns, BarrageHeat);
            else if (a.Id == AbilityId.Broadside) guns = Math.Max(guns, BroadsideHeat);
        }
        if (salvo)
        {
            var h = heat * SalvoHeat;
            var c = HeatColor(h);
            foreach (var tb in geo.Tubes)
            {
                var at = p.At(tb);
                Draw.Glow(g, at.X, at.Y, Math.Max(4 + 5 * h, 8 / z), Alpha(c, 0.5 * h), z);
                Pixels(g, p, Math.Floor(tb.X) - (tb.X < geo.W / 2f ? 1 : 0), Math.Floor(tb.Y) - 1, 2, 3, Alpha(c, h * 1.4));
            }
        }
        if (guns <= 0 || heat * guns <= 0.01) return;
        if (!heatedGuns.TryGetValue(e.Id, out var ids))
        {
            ids = [.. Worlds.ChildrenOf(World, e.Id).Where(c => Ids.IsRole(c.Type) && Ids.Role(c.Type) is HardpointRole.Turret or HardpointRole.HeavyTurret).Select(c => c.Id)];
            heatedGuns[e.Id] = ids;
        }
        var hot = heat * guns;
        var color = HeatColor(hot);
        // The barrels go straight to the layer, not into its batch: no need to send the batch first,
        // since the layer adds its light (blend_add) and the order of what it adds does not show.
        foreach (var id in ids)
        {
            if (World.Entities.Get(id) is not { } gun || !views.TryGetValue(id, out var gv) || !gv.Shown) continue;
            var key = gv.Look.Layers[0].Key;
            if (Assets.OpaqueBox(key) is not { } box) continue;
            var tex = Assets.Frame(key);
            var size = tex.GetSize();
            // The front half of the turret: its barrels, brightest toward the muzzle.
            var (top, full, half) = (box.Position.Y, (int)Math.Ceiling(box.Size.Y * 0.275), (int)Math.Ceiling(box.Size.Y * 0.5));
            if (Assets.SmoothNow && tex is AtlasTexture { Atlas: var page, Region: var on })
            {
                // White at the muzzle, a dull red that dies out toward the breech.
                var turret = PlateOf(gun, gv, size.X, size.Y);
                var (tip, root) = (Alpha(color, hot * 1.2), Alpha(HeatColor(hot * 0.4), 0));
                hotGuns.Take(g, page);
                hotGuns.Quad(turret.At(0, top), turret.At(size.X, top), turret.At(size.X, top + half), turret.At(0, top + half),
                    new Rect2(on.Position.X, on.Position.Y + top, on.Size.X, half), tip, tip, root, root);
            }
            else
            {
                var l = gv.Look.Layers[0];
                var offset = new Vector2((float)(l.X * gun.Radius), (float)(l.Y * gun.Radius)).Rotated(gv.Rotation) * gv.Root.Scale;
                g.DrawSetTransform(gv.Position + offset, gv.Rotation, gv.Root.Scale * (float)gv.Scale);
                g.DrawTextureRectRegion(tex, new Rect2(-size.X / 2, top - size.Y / 2, size.X, full), new Rect2(0, top, size.X, full), Alpha(color, hot * 1.4));
                g.DrawTextureRectRegion(tex, new Rect2(-size.X / 2, top + full - size.Y / 2, size.X, half - full), new Rect2(0, top + full, size.X, half - full), Alpha(color, hot * 1.4 * 120 / 255));
                g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
            var aim = (float)(gv.Rotation - Facing);
            var muzzle = gv.Position + new Vector2(MathF.Cos(aim), MathF.Sin(aim)) * (float)(gun.Radius * 1.05);
            Draw.Glow(g, muzzle.X, muzzle.Y, Math.Max(gun.Radius * 0.9, 9 / z), Alpha(color, 0.55 * hot), z);
        }
    }

    /// <summary>A marked target: a red laser spot dancing on its hull, a faint beam back to its hunter while it is near.</summary>
    void MarkLight(CanvasItem g, Entity e, HullGeo geo, Plate p, double z, double t)
    {
        if (!marks.TryGetValue(e.Id, out var mark)) marks[e.Id] = mark = (-1, geo.Inside[random.Next(geo.Inside.Length)]);
        var red = C8(255, 52, 40);
        var at = p.At(mark.Spot) + new Vector2((float)(Math.Sin(t * 7.3) * 0.7 + Math.Sin(t * 13.1) * 0.4), (float)(Math.Cos(t * 6.1) * 0.7));
        if (World.Entities.Get(mark.Hunter) is { } hunter && CanSee(hunter) && Worlds.Hypot(hunter.X - e.X, hunter.Y - e.Y) <= Abilities.Defs[AbilityId.HuntMark].Range!.Value + 100)
        {
            const int n = 10;
            var from = new Vector2((float)hunter.X, (float)hunter.Y);
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (from.Lerp(at, (float)i / n), from.Lerp(at, (float)(i + 1) / n));
                var (faint, wide) = (Alpha(red, (0.03 + 0.52 * (i + 0.5) / n) * MarkBeam), Math.Max(0.8, 1.2 / z));
                Draw.Stroke(g, a.X, a.Y, b.X, b.Y, faint, wide);
            }
        }
        Strobe(g, at, red, MarkGlow * (0.85 + 0.15 * Math.Sin(t * 40)), MarkSize * 0.4, MarkSize * 5.5, z);
    }

    /// <summary>A graft's filaments to one of the ships it feeds: three wavering strands growing out, sap pulsing along them.</summary>
    void Filament(CanvasItem g, int fromId, int toId, int i, double amp, double since, double z, double t)
    {
        if (World.Entities.Get(fromId) is not { } s || World.Entities.Get(toId) is not { } a || !CanSee(s)) return;
        var (dx, dy) = (a.X - s.X, a.Y - s.Y);
        var len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        var (nx, ny) = (-dy / len, dx / len);
        var grow = Smooth(0, 0.9, since);
        double Off(double u, int k) => Math.Sin(u * Math.PI) * (0.1 * len * Math.Sin(t * 0.7 + i * 2) + 9 * Math.Sin(u * 9 + t * 1.6 + k * 2.1));
        Vector2 At(double u, int k)
        {
            var w = Off(u, k);
            return new Vector2((float)(s.X + dx * u + nx * w), (float)(s.Y + dy * u + ny * w));
        }
        var sap = C8(120, 255, 150);
        for (var k = 0; k < 3; k++)
        {
            var c = Alpha(sap, (k > 0 ? 0.12 : 0.24) * amp * GraftGlow);
            var prev = new Vector2((float)s.X, (float)s.Y);
            for (var j = 1; j <= 40 * grow; j++)
            {
                var next = At(j / 40.0, k);
                Draw.Stroke(g, prev.X, prev.Y, next.X, next.Y, c, Math.Max(1, 1.3 / z));
                prev = next;
            }
        }
        for (var k = 0; k < 3; k++)
        {
            var u = (t * 0.45 + k / 3.0 + i * 0.13) % 1;
            if (u <= grow) Strobe(g, At(u, 0), C8(150, 255, 170), 0.7 * amp * GraftGlow, 1, 6, z);
        }
    }

    /// <summary>Shots striking a dome: the rim lit where they crossed it, an arc and a glow, fading.</summary>
    void DomeHitLights(CanvasItem g, double z, double t)
    {
        var col = C8(140, 200, 255);
        for (var i = domeHits.Count - 1; i >= 0; i--)
        {
            var (caster, angle, at) = domeHits[i];
            var k = (t - at) / 0.5;
            if (k >= 1 || World.Entities.Get(caster) is not { } e)
            {
                domeHits.RemoveAt(i);
                continue;
            }
            var r = Abilities.Defs[e.Abilities.Exists(a => a.Id == AbilityId.SiegeShield) ? AbilityId.SiegeShield : e.Abilities.Exists(a => a.Id == AbilityId.Aegis && a.Active > 0) ? AbilityId.Aegis : AbilityId.ShieldDome].Radius!.Value;
            var (x, y, f) = (e.X + Math.Cos(angle) * r, e.Y + Math.Sin(angle) * r, (1 - k) * (1 - k));
            Draw.Glow(g, x, y, 36 + 30 * k, Alpha(col, 0.35 * f * DomeHits), z);
            var spread = 0.06 + 0.08 * k;
            Draw.Arc(g, e.X, e.Y, r, angle - spread, angle + spread, 8, C8(210, 235, 255, 0.75 * f * DomeHits), Math.Max(1.2, 2 / z));
        }
    }

    /// <summary>The bits in flight: lights added, or cold debris laid (`cold`).</summary>
    void PaintSpecks(CanvasItem g, double z, double t, bool cold)
    {
        var n = specks.Count;
        for (var i = 0; i < n; i++)
        {
            var q = specks[i];
            // Debris go in both passes: the cold ones are laid, the hot ones added.
            if (cold && q.Kind != SpeckKind.Debris) continue;
            var age = t - q.T0;
            if (age < 0) continue;
            var k = Math.Min(1, age / q.Life);
            var e = 1 - k;
            switch (q.Kind)
            {
                case SpeckKind.Flash:
                    Draw.Glow(g, q.X, q.Y, q.R * (1 + k), Alpha(q.C, e * e), z);
                    if (Assets.SmoothNow) Core(g, new Vector2((float)q.X, (float)q.Y), q.R * 0.3 * e, new Color(1, 1, 1, (float)(e * e)));
                    else Draw.Disc(g, q.X, q.Y, q.R * 0.3 * e, new Color(1, 1, 1, (float)(e * e)), z);
                    break;
                case SpeckKind.Jet:
                {
                    var wob = Math.Sin(q.Seed + age * 30) * 2.5 / Math.Max(1, Math.Sqrt(q.Vx * q.Vx + q.Vy * q.Vy));
                    Mote(g, new Vector2((float)(q.X + q.Vx * age - q.Vy * wob), (float)(q.Y + q.Vy * age + q.Vx * wob)), C8(190, 250, 110), q.A * (1 - k * 0.3), q.R, z);
                    break;
                }
                case SpeckKind.Sap:
                {
                    var f = (1 - Math.Exp(-4 * age)) / 4;
                    var s = Math.Max(q.Ps, 1 / z);
                    Draw.Bit(g, q.X + q.Vx * f, q.Y + q.Vy * f, s, Alpha(k < 0.3 ? C8(225, 255, 150) : C8(150, 220, 70), e));
                    break;
                }
                case SpeckKind.Muzzle:
                    Muzzle(g, q, k, e, z);
                    break;
                case SpeckKind.Debris:
                {
                    var f = (1 - Math.Exp(-q.W * age)) / q.W;
                    var (x, y, s) = (q.X + q.Vx * f, q.Y + q.Vy * f, Math.Max(q.Ps, 0.8 / z));
                    var hot = q.N > 0 && k < 0.6;
                    var chill = C8(74, 76, 86, Math.Min(1, e * 1.6));
                    if (Assets.SmoothNow) Chip(g, q, new Vector2((float)x, (float)y), s, age, hot ? 1 - k / 0.6 : 0, e, chill, cold);
                    else if (hot != cold) Draw.Rect(g, x - s / 2, y - s / 2, s, s, hot ? Alpha(HeatColor(1 - k / 0.6), e) : chill);
                    break;
                }
                case SpeckKind.Ember:
                {
                    var (x, y, s) = (q.X + q.Vx * age, q.Y + q.Vy * age, Math.Max(q.Ps, 1 / z));
                    var h = e * 0.9 * (0.85 + 0.15 * Math.Sin(t * 20 + q.Seed));
                    if (Assets.SmoothNow) Cinder(g, new Vector2((float)x, (float)y), s, h, Math.Min(1, e * 2.5));
                    else Draw.Rect(g, x - s / 2, y - s / 2, s, s, Alpha(HeatColor(h), Math.Min(1, e * 2.5)));
                    break;
                }
                case SpeckKind.Shell:
                {
                    var at = q.Pt.Lerp(new Vector2((float)q.X, (float)q.Y), (float)k);
                    var u = (new Vector2((float)q.X, (float)q.Y) - q.Pt).Normalized();
                    for (var j = 0; j < 4; j++)
                    {
                        var (a, b) = (at - u * (70f * (j + 1) / 4), at - u * (70f * j / 4));
                        Draw.Stroke(g, b.X, b.Y, a.X, a.Y, C8(255, 190, 110, 0.9 - j * 0.24), Math.Max(1.5, 2 / z), C8(255, 190, 110, Math.Max(0, 0.66 - j * 0.24)));
                    }
                    var r = Math.Max(1.2, 1.4 / z);
                    Draw.Glow(g, at.X, at.Y, 8, C8(255, 200, 120, 0.5), z);
                    Core(g, at, r, Colors.White);
                    break;
                }
                case SpeckKind.Blast:
                {
                    var r = q.R * (q.W + (1 - q.W) * Smooth(0, 0.3, k));
                    var a = q.A * e * e;
                    Draw.Glow(g, q.X, q.Y, r, C8(255, 220, 170, a), z);
                    Draw.Glow(g, q.X, q.Y, r * 0.6, C8(255, 255, 255, a), z);
                    break;
                }
                case SpeckKind.Cross:
                {
                    var arm = (int)Js.Round(q.N * (0.4 + 0.6 * e));
                    var (gx, gy, ps, a) = (Math.Floor(q.X / q.Ps), Math.Floor(q.Y / q.Ps), q.Ps, q.A * e);
                    if (Assets.SmoothNow)
                    {
                        // A glint: four rays, white then amber, out of a bright heart.
                        foreach (var d in new[] { Vector2.Right, Vector2.Down, Vector2.Left, Vector2.Up })
                        {
                            var (mid, tip) = (d * (float)((arm + 1) * ps * 0.45), d * (float)((arm + 1) * ps));
                            Draw.Band(g, q.X, q.Y, q.X + mid.X, q.Y + mid.Y, Alpha(Colors.White, a), ps, C8(255, 230, 170, a * 0.75));
                            Draw.Band(g, q.X + mid.X, q.Y + mid.Y, q.X + tip.X, q.Y + tip.Y, C8(255, 230, 170, a * 0.75), ps, C8(255, 170, 80, 0));
                        }
                        Draw.Glow(g, q.X, q.Y, ps * 5, Alpha(Colors.White, a), z);
                        break;
                    }
                    for (var j = -arm; j <= arm; j++)
                    {
                        var f = 1 - Math.Abs(j) / (arm + 1.0);
                        var c = Alpha(f > 0.6 ? Colors.White : f > 0.3 ? C8(255, 230, 170) : C8(255, 170, 80), a * (0.4 + 0.6 * f));
                        Draw.Rect(g, (gx + j) * ps, gy * ps, ps, ps, c);
                        if (j != 0) Draw.Rect(g, gx * ps, (gy + j) * ps, ps, ps, c);
                    }
                    Draw.Rect(g, (gx - 1) * ps, (gy - 1) * ps, 3 * ps, 3 * ps, Alpha(Colors.White, a));
                    break;
                }
                case SpeckKind.Pin:
                {
                    var u = k * k;
                    var (x, y, ps) = (q.X + (q.Pt.X - q.X) * u, q.Y + (q.Pt.Y - q.Y) * u, q.Ps);
                    // On the world's grid, in pixels.
                    if (!Assets.SmoothNow) (x, y) = ((Math.Floor(x / ps) + 0.5) * ps, (Math.Floor(y / ps) + 0.5) * ps);
                    Draw.Bit(g, x, y, ps, Alpha(u > 0.7 ? C8(255, 250, 230) : C8(255, 200, 110), q.A * Math.Sin(Math.PI * Math.Min(1, k * 1.1))));
                    break;
                }
                case SpeckKind.Spark or SpeckKind.ColdSpark:
                {
                    var (x, y, r) = (q.X + q.Vx * age, q.Y + q.Vy * age, Math.Max(q.Ps * 0.5, 0.7 / z));
                    var c = q.Kind == SpeckKind.ColdSpark ? (k < 0.4 ? C8(235, 245, 255) : C8(140, 190, 255))
                        : k < 0.3 ? C8(255, 244, 210) : k < 0.6 ? C8(255, 196, 90) : C8(230, 110, 40);
                    if (Assets.SmoothNow)
                    {
                        // Drawn out behind it by its speed.
                        Draw.Band(g, x, y, x - q.Vx * 0.04, y - q.Vy * 0.04, Alpha(c, e), r * 1.6, Alpha(c, 0));
                        Core(g, new Vector2((float)x, (float)y), r, Alpha(c.Lerp(Colors.White, 0.3f), e));
                    }
                    else Draw.Rect(g, x - r, y - r, r * 2, r * 2, Alpha(c, e));
                    break;
                }
                case SpeckKind.Pop:
                    Strobe(g, new Vector2((float)q.X, (float)q.Y), q.C, e * q.G, 1, 9, z);
                    break;
                case SpeckKind.Arc:
                    Polyline(g, q.Pts!, Alpha(q.C, 0.3 * q.G * (0.6 + 0.4 * e)), Math.Max(4.5 * 0.4, 4.5 / z * 0.7));
                    Polyline(g, q.Pts!, Alpha(C8(235, 245, 255), q.G * (0.6 + 0.4 * e)), Math.Max(1.5 * 0.4, 1.5 / z * 0.7));
                    break;
                case SpeckKind.Spore:
                    Mote(g, new Vector2((float)(q.X + q.Vx * age), (float)(q.Y + q.Vy * age)), C8(190, 250, 110), 0.8 * e * RustMotes, q.R * 0.4, z);
                    break;
                case SpeckKind.Weld:
                    Weld(g, q, age, z);
                    break;
                case SpeckKind.Wave:
                    Wave(g, q, age, k, e, z);
                    break;
                case SpeckKind.Shock:
                    PaintShock(g, q, age, k, e, z);
                    break;
                case SpeckKind.Gash:
                    PaintGash(g, q, k);
                    break;
                case SpeckKind.Streak:
                {
                    var (x2, y2) = (q.X + Math.Cos(q.A) * q.R * k, q.Y + Math.Sin(q.A) * q.R * k);
                    Draw.Stroke(g, x2, y2, q.X, q.Y, C8(255, 214, 160, 0.7 * e * q.G), Math.Max(1, 1.6 / z), C8(255, 214, 160, 0));
                    break;
                }
                case SpeckKind.Tail:
                    if (World.Entities.Get(q.Owner) is { } craft && CanSee(craft))
                    {
                        var back = craft.Radius * 0.7;
                        Strobe(g, new Vector2((float)(craft.X - Math.Cos(craft.Angle) * back), (float)(craft.Y - Math.Sin(craft.Angle) * back)), q.C, e * 0.8, 0.8, 7, z);
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// A chip of plating in the smooth drawing: longer than wide, tumbling; `heat` the light it still
    /// gives (0: none), added in the lights' layer over the chip itself, laid in the debris' (`cold`).
    /// </summary>
    static void Chip(CanvasItem g, Speck q, Vector2 at, double s, double age, double heat, double e, Color chill, bool cold)
    {
        var own = Fr(q.Vx * 0.71 + q.Vy);
        if (!cold)
        {
            if (heat > 0) Cinder(g, at, s, heat, e);
            return;
        }
        var way = Vector2.FromAngle((float)(own * Math.Tau + age * (own - 0.5) * 14));
        var thin = 0.35 + 0.3 * own;
        Draw.Dot(g, at, way * (float)(s * 0.85), way.Orthogonal() * (float)(s * thin), chill, 0.65f);
    }

    /// <summary>Something burning as it drifts, in the smooth drawing: a hot heart in the light it sheds.</summary>
    static void Cinder(CanvasItem g, Vector2 at, double s, double heat, double a)
    {
        var c = HeatColor(heat);
        var (heart, shed) = ((float)(s * 0.8), (float)(s * 2.6));
        Draw.Dot(g, at, new Vector2(shed, 0), new Vector2(0, shed), Alpha(c, a * 0.35));
        Draw.Dot(g, at, new Vector2(heart, 0), new Vector2(0, heart), Alpha(HeatColor(Math.Min(1, heat + 0.25)), a), 0.3f);
    }

    /// <summary>
    /// A muzzle flash as a cone of pixels along the barrel, shrinking over its three frames, sparks at its
    /// root on the first; in the smooth drawing, a tongue of fire that shrinks evenly.
    /// </summary>
    static void Muzzle(CanvasItem g, Speck q, double k, double e, double z)
    {
        var frame = Math.Min(2, (int)(k * 3));
        var len = Math.Max(2, (int)Js.Round(q.N * (frame == 0 ? 1 : frame == 1 ? 0.65 : 0.35)));
        var wide = Math.Max(1, (int)Js.Round(len * 0.32));
        var ps = q.Ps;
        Draw.Glow(g, q.X, q.Y, ps * len * 2.4, C8(255, 196, 120, 0.6 * e), z);
        var o = new Vector2((float)q.X, (float)q.Y);
        var ux = new Vector2((float)Math.Cos(q.A), (float)Math.Sin(q.A)) * (float)ps;
        var uy = new Vector2(-ux.Y, ux.X);
        if (Assets.SmoothNow)
        {
            var reach = Math.Max(2, q.N * (1 - 0.65 * k));
            const int n = 7;
            for (var i = 0; i < n; i++)
            {
                var u = (double)i / (n - 1);
                var c = u < 0.4 ? Palette.Hex(0xfffbe8).Lerp(Palette.Hex(0xffd27a), (float)(u / 0.4)) : Palette.Hex(0xffd27a).Lerp(Palette.Hex(0xff8a3a), (float)((u - 0.4) / 0.6));
                Draw.Dot(g, o + ux * (float)(reach * u * 0.85), ux * (float)(reach * 0.3), uy * (float)(0.8 + (1 - u) * reach * 0.34), Alpha(c, 0.75 * Math.Min(1, 1.4 * e)));
            }
            // Two short jets aside, out of the muzzle's brake, at first.
            if (k >= 0.4) return;
            for (var sg = -1; sg <= 1; sg += 2)
            {
                var tip = o + (ux * 0.6f + uy * sg) * (float)(reach * 0.5);
                Draw.Band(g, o.X, o.Y, tip.X, tip.Y, Palette.Hex(0xfff1c0), ps, Palette.Hex(0xffb04a, 0));
            }
            return;
        }
        void Cell(double x, double y, double w, double h, Color c) =>
            Draw.Quad(g, o + ux * (float)x + uy * (float)y, o + ux * (float)(x + w) + uy * (float)y, o + ux * (float)(x + w) + uy * (float)(y + h), o + ux * (float)x + uy * (float)(y + h), c);
        for (var i = 0; i < len; i++)
        {
            var hw = (int)Js.Round((1 - (double)i / len) * wide);
            var t = (double)i / len;
            Cell(i, -(hw + 0.5), 1, 2 * hw + 1, t < 0.25 ? Palette.Hex(0xfffbe8) : t < 0.6 ? Palette.Hex(0xffd27a) : Palette.Hex(0xff8a3a));
        }
        if (frame != 0) return;
        for (var sg = -1; sg <= 1; sg += 2)
        {
            for (var i = 1; i <= Js.Round(len * 0.45); i++) Cell(Js.Round(i * 0.6), sg * i - 0.5, 1, 1, i < 2 ? Palette.Hex(0xfff1c0) : Palette.Hex(0xffb04a));
        }
    }

    /// <summary>A weld on a mended ship: an arc flickering and throwing sparks, then the seam glowing as it cools.</summary>
    void Weld(CanvasItem g, Speck q, double age, double z)
    {
        if (World.Entities.Get(q.Owner) is not { } e || !views.TryGetValue(e.Id, out var v) || !v.Shown || v.Fx?.Geo is not { } geo || !CanSee(e)) return;
        var p = PlateOf(e, v, geo);
        var at = p.At(q.Pt);
        var size = WeldSize(e);
        if (age < q.W)
        {
            Strobe(g, at, C8(190, 220, 255), WeldGlow * (0.5 + 0.4 * random.NextDouble()), p.Pixel * 0.6, 11 * size, z, 13 * size);
            if (random.NextDouble() < 0.85 * size)
            {
                var a = random.NextDouble() * Math.Tau;
                var speed = Between(30, 110);
                Fling(new Speck { Kind = SpeckKind.Spark, X = at.X, Y = at.Y, Vx = Math.Cos(a) * speed, Vy = Math.Sin(a) * speed, Life = Between(0.25, 0.55), Ps = Math.Max(p.Pixel * 0.8, 2 / z) });
            }
            return;
        }
        var h = 1 - (age - q.W) / 1.3;
        if (h <= 0) return;
        var c = HeatColor(h * 0.8);
        Draw.Glow(g, at.X, at.Y, Math.Max(7, 9 / z) * size, Alpha(c, 0.45 * h * WeldGlow), z);
        Pixels(g, p, Math.Floor(q.Pt.X) - 1, Math.Floor(q.Pt.Y), 3, 1, Alpha(c, h * 1.3));
    }

    /// <summary>An EMP's front: a ring broken into flickering fragments, rough, thrown out to its reach.</summary>
    static void Wave(CanvasItem g, Speck q, double age, double k, double e, double z)
    {
        const int n = 72;
        var r = q.R * (1 - Math.Pow(1 - k, 3));
        var a = e * e * WaveGlow;
        var tick = Math.Floor(age * 30);
        for (var i = 0; i < n; i++)
        {
            var h = Fr(q.Seed + i * 1.618 + tick * 0.37);
            if (h < 0.3) continue;
            var a0 = (i + Fr(q.Seed + i) * 0.6) / n * Math.Tau;
            var span = (0.6 + h * 0.8) / n * Math.Tau;
            var c = Alpha(h > 0.8 ? C8(235, 245, 255) : C8(150, 200, 255), a * (0.4 + 0.6 * h));
            var width = Math.Max(WaveWidth * (0.5 + h), 1 / z);
            Vector2 At(int j)
            {
                var th = a0 + span * j / 3;
                // Broken at every point; in the smooth drawing, each fragment an arc a little off the others.
                var rr = r * (1 + WaveRough * 0.08 * (Fr(q.Seed + i * 3 + (Assets.SmoothNow ? 0 : j) + tick) - 0.5));
                return new Vector2((float)(q.X + Math.Cos(th) * rr), (float)(q.Y + Math.Sin(th) * rr));
            }
            for (var j = 1; j <= 3; j++)
            {
                var (p0, p1) = (At(j - 1), At(j));
                Draw.Stroke(g, p0.X, p0.Y, p1.X, p1.Y, c, width);
            }
        }
        // A faint sheen just inside the front.
        Draw.Ring(g, q.X, q.Y, r * 0.9, C8(120, 180, 255, 0.035 * a), r * 0.2, z);
    }
}
