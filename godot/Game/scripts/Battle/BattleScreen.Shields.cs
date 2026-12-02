// Shields along the hull (not in the web version): a shield shows only where a shot strikes it.
// That stretch of the hull's outline lights up, a few units out from its plates, and fades; a
// spent shield takes a warm tint and crackles; a broken one flares all round and flies apart.
// Tuned with the user in the workshop page "Bouclier de coque" (direction Film). A ship or
// structure struck gets a sprite of its hull's distance field (Assets.Field) under its view,
// drawn among the effects by ShieldShader with its last strikes: kept in the field's pixels, the
// sprite turns, rolls and stretches with the hull it hugs. The shader ages the strikes and the
// break from the time it is given each frame: the rest of its parameters go only when they change.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>Gap between the plates and the shield's line, in world units.</summary>
    const double ShieldGap = 2.5;
    /// <summary>How long a strike stays lit, and a broken shield flares, in milliseconds.</summary>
    const double ShieldHitMs = 450, ShieldBreakMs = 800;
    /// <summary>Strikes a shield shows at once: as many as its shader takes.</summary>
    const int ShieldStrikes = 8;
    /// <summary>Under this share of its charge, a shield takes its spent tint and crackles.</summary>
    const double ShieldSpent = 0.3;
    /// <summary>Shards a broken shield throws out; all of them in flight at most.</summary>
    const int ShieldShards = 36, MaxShards = 360;

    /// <summary>
    /// A hull's field drawn as its shield. Distances and sizes in world units; strikes as (x, y) in
    /// the texture's pixels, when they landed, strength (ShieldStrength); times in seconds since
    /// shieldEpoch, `now` the frame's.
    /// </summary>
    const string ShieldShader = """
        shader_type canvas_item;
        render_mode blend_add;
        // The field's bytes: 127.5 + 127.5 * distance / RANGE pixels (Sim/DistanceField.cs).
        const float RANGE = 16.0;
        const float THICK = 1.2, SPREAD = 16.0, GROW = 0.8, FADE = 1.6, HEART = 3.5, HEART_GLOW = 0.9;
        const float VEIL = 0.25, VEIL_IN = 4.0, FLARE = 1.2, CELL = 6.0, LIFE = 0.45, BREAK = 0.8;
        const vec3 TINT = vec3(0.486, 0.769, 1.0), WHITE = vec3(0.894, 0.953, 1.0), SPENT = vec3(1.0, 0.604, 0.353);
        const vec2 HEX = vec2(1.0, 1.7320508);
        uniform float gap;
        uniform float scale;
        uniform float zoom = 1.0;
        uniform vec4 hits[8];
        uniform int count;
        uniform float spent;
        uniform float crackle;
        uniform float now;
        uniform float broke_at = -1e9;
        varying float shown;
        vec4 cell(vec2 p) {
            vec4 c = floor(vec4(p, p - vec2(0.5, 1.0)) / HEX.xyxy) + 0.5;
            vec4 h = vec4(p - c.xy * HEX, p - (c.zw + 0.5) * HEX);
            return dot(h.xy, h.xy) < dot(h.zw, h.zw) ? vec4(h.xy, c.xy) : vec4(h.zw, c.zw + 0.5);
        }
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        void vertex() { shown = COLOR.a; }
        void fragment() {
            vec2 px = UV / TEXTURE_PIXEL_SIZE;
            float d = (texture(TEXTURE, UV).r - 0.5) * 2.0 * RANGE * scale;
            // A line at least a pixel thick on screen, however far out the camera.
            float w = max(THICK, 1.0 / zoom);
            float band = exp(-((d - gap) * (d - gap)) / (w * w));
            float veil = smoothstep(-VEIL_IN, gap, d) * (1.0 - smoothstep(gap, gap + 2.0 * w, d));
            float lit = 0.0, heart = 0.0;
            for (int i = 0; i < count; i++) {
                vec4 h = hits[i];
                float k = (now - h.z) / LIFE;
                if (k >= 1.0) continue;
                float r = length(px - h.xy) * scale, m = min(h.w, 1.6);
                float sp = SPREAD * sqrt(h.w) * (1.0 + GROW * k), hr = HEART * sqrt(h.w);
                lit += exp(-(r * r) / (sp * sp)) * pow(1.0 - k, FADE) * m;
                heart += exp(-(r * r) / (hr * hr)) * (1.0 - k) * (1.0 - k) * (1.0 - k) * m;
            }
            float a = band * lit + veil * VEIL * lit + heart * HEART_GLOW;
            float white = 0.0;
            float broke = (now - broke_at) / BREAK;
            if (broke >= 0.0 && broke < 1.0) {
                // Broken: the whole line flares, its cells going out one by one.
                float alive = step(broke, 0.15 + 0.85 * hash(cell(px * scale / CELL).zw));
                a += FLARE * (band * (1.0 - broke) * alive * 1.5 + veil * (1.0 - broke) * (1.0 - broke) * 0.6);
                white = FLARE * pow(1.0 - broke, 4.0) * band;
            }
            vec3 c = mix(mix(TINT, SPENT, spent), WHITE, clamp(heart * HEART_GLOW + band * lit * 0.35 + white, 0.0, 1.0));
            COLOR = vec4(c, clamp(a, 0.0, 1.0) * (1.0 - crackle) * shown);
        }
        """;

    static Shader? shieldShader;
    static readonly StringName GapParam = "gap", ScaleParam = "scale", ZoomParam = "zoom", HitsParam = "hits", CountParam = "count",
        SpentParam = "spent", CrackleParam = "crackle", NowParam = "now", BrokeAtParam = "broke_at";

    /// <summary>The shader's times count from here, in seconds: small enough for its floats to keep the milliseconds.</summary>
    readonly double shieldEpoch = Now;

    float ShieldTime(double ms) => (float)((ms - shieldEpoch) / 1000);

    /// <summary>A shield's sprite under its view, and the strikes it shows.</summary>
    sealed class ShieldFx
    {
        public required Sprite2D Sprite;
        public required ShaderMaterial Material;
        public required DistanceField Field;
        /// <summary>World units per field pixel, and where the field's centre sits under the view's root.</summary>
        public required double Scale;
        public required Vector2 Offset;
        /// <summary>Strikes in the shader's pixels, oldest first, with when they landed.</summary>
        public readonly List<(float X, float Y, double At, float Strength)> Strikes = [];
        public readonly Vector4[] Buffer = new Vector4[ShieldStrikes];
        public double BrokeAt = double.NegativeInfinity;
        /// <summary>
        /// What the shader was last given: the strikes again once one more landed (an array goes to
        /// the engine as a new packed array each time), the rest once it changed; whether it shows.
        /// </summary>
        public bool Struck, Shown;
        public float Zoom = float.NaN, Spent = float.NaN, Crackle = float.NaN;
    }

    /// <summary>Shields lit now, by entity id; those whose break was shown, until they are up again.</summary>
    readonly Dictionary<int, ShieldFx> litShields = [];
    readonly List<int> brokenShields = [];
    readonly List<(double X, double Y, double Vx, double Vy, double At, double Life)> shards = [];

    /// <summary>How wide and bright a strike lights, by what it was struck with (Hit.Kind).</summary>
    static float ShieldStrength(WeaponKind kind) => kind switch
    {
        WeaponKind.Bullet => 0.6f,
        WeaponKind.Torpedo => 2f,
        WeaponKind.Ray => 1.5f,
        WeaponKind.Beam => 0.7f,
        WeaponKind.Missile => 0.8f,
        _ => 1f,
    };

    /// <summary>An entity's shield sprite, made the first time it shows; none for a look without a field.</summary>
    ShieldFx? ShieldOf(Entity e, View v)
    {
        if (v.Shield is { } made) return made;
        var layer = v.Look.Layers[0];
        if (Assets.Field(layer.Key) is not { } field) return null;
        shieldShader ??= new Shader { Code = ShieldShader };
        var scale = LayerScale(e, layer.Key, layer.Size);
        var material = new ShaderMaterial { Shader = shieldShader };
        material.SetShaderParameter(GapParam, ShieldGap);
        material.SetShaderParameter(ScaleParam, scale);
        var offset = new Vector2((float)(layer.X * e.Radius), (float)(layer.Y * e.Radius));
        // Under its view, so that it moves, turns and fades with it; drawn with the effects, over the parts.
        var sprite = new Sprite2D
        {
            Texture = field.Texture, Material = material, TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            Position = offset, Scale = Vector2.One * (float)scale, ZIndex = Depth.Z(Depth.Fx - 0.5), ZAsRelative = false, Visible = false,
        };
        v.Root.AddChild(sprite);
        return v.Shield = new ShieldFx { Sprite = sprite, Material = material, Field = field.Field, Scale = scale, Offset = offset };
    }

    /// <summary>A world point in the field's pixels (DistanceField: a pixel's centre at its index).</summary>
    static Vector2 ToField(View v, ShieldFx fx, double x, double y)
    {
        var local = (new Vector2((float)x, (float)y) - v.Position).Rotated(-v.Rotation) / v.Root.Scale;
        return (local - fx.Offset) / (float)fx.Scale + new Vector2(fx.Field.Width, fx.Field.Height) / 2 - new Vector2(0.5f, 0.5f);
    }

    static Vector2 FromField(View v, ShieldFx fx, double x, double y)
    {
        var local = (new Vector2((float)x + 0.5f, (float)y + 0.5f) - new Vector2(fx.Field.Width, fx.Field.Height) / 2) * (float)fx.Scale + fx.Offset;
        return (local * v.Root.Scale).Rotated(v.Rotation) + v.Position;
    }

    /// <summary>
    /// A shot met a shield: the point of the shield's line it struck, found from where the
    /// simulation saw it land (often within the hull, its circle smaller than the sprite) along
    /// the line from the hull's middle, or its keel for a long hull. Not off screen.
    /// </summary>
    void ShieldHit(int id, double x, double y, WeaponKind kind)
    {
        if (!OnScreen(x, y) || World.Entities.Get(id) is not { } e || !views.TryGetValue(id, out var v) || ShieldOf(e, v) is not { } fx) return;
        var p = ToField(v, fx, x, y);
        var (cx, cy) = (fx.Field.Width / 2.0 - 0.5, fx.Field.Height / 2.0 - 0.5);
        // A long hull's sprite lies along its keel, up and down the field.
        var half = e.Beam > 0 ? Math.Max(0, e.Radius - e.Beam) / fx.Scale : 0;
        var ky = Math.Clamp(p.Y, cy - half, cy + half);
        var (sx, sy) = fx.Field.Toward(p.X, p.Y, cx, ky, ShieldGap / fx.Scale) ?? (p.X, p.Y);
        if (fx.Strikes.Count == ShieldStrikes) fx.Strikes.RemoveAt(0);
        // In the shader's pixels, which run from a pixel's corner.
        fx.Strikes.Add(((float)sx + 0.5f, (float)sy + 0.5f, Now, ShieldStrength(kind)));
        fx.Struck = true;
        litShields[id] = fx;
    }

    /// <summary>A shield just broken flares and flies apart; one already down when it comes into view does not.</summary>
    void ShieldBroke(Entity e, View v)
    {
        if (Worlds.ShieldBreak(e.Size) - e.ShieldDown > 0.3 || brokenShields.Contains(e.Id) || ShieldOf(e, v) is not { } fx) return;
        brokenShields.Add(e.Id);
        fx.BrokeAt = Now;
        fx.Material.SetShaderParameter(BrokeAtParam, ShieldTime(fx.BrokeAt));
        litShields[e.Id] = fx;
        if (Zoom < LodSimple) return;
        // Shards leave from points of the shield's line, outward along the field.
        var (f, level) = (fx.Field, ShieldGap / fx.Scale);
        for (int made = 0, tries = 0; made < ShieldShards && tries < 4000 && shards.Count < MaxShards; tries++)
        {
            var (x, y) = (random.NextDouble() * (f.Width - 1), random.NextDouble() * (f.Height - 1));
            if (Math.Abs(f.At(x, y) - level) > 1) continue;
            var at = FromField(v, fx, x, y);
            var away = FromField(v, fx, x + f.At(x + 1, y) - f.At(x - 1, y), y + f.At(x, y + 1) - f.At(x, y - 1)) - at;
            var dir = away.LengthSquared() > 1e-6f ? away.Normalized() : Vector2.Up;
            var speed = 30 + random.NextDouble() * 90;
            shards.Add((at.X, at.Y, dir.X * speed, dir.Y * speed, Now, 500 + random.NextDouble() * 600));
            made++;
        }
    }

    /// <summary>Every frame: each lit shield given the time, and its strikes and charge when they changed; those gone dark hidden.</summary>
    void SyncShields()
    {
        for (var i = brokenShields.Count - 1; i >= 0; i--)
        {
            if (World.Entities.Get(brokenShields[i]) is not { ShieldDown: > 0 }) brokenShields.RemoveAt(i);
        }
        if (litShields.Count == 0) return;
        var now = Now;
        var zoom = (float)Zoom;
        // Removing while walking a dictionary is allowed: no copy of it every frame.
        foreach (var (id, fx) in litShields)
        {
            // Its view rebuilt (a structure's new level) or gone with it: the sprite went too.
            if (World.Entities.Get(id) is not { } e || !views.TryGetValue(id, out var v) || v.Shield != fx)
            {
                litShields.Remove(id);
                continue;
            }
            while (fx.Strikes.Count > 0 && now - fx.Strikes[0].At >= ShieldHitMs) fx.Strikes.RemoveAt(0);
            var flare = (now - fx.BrokeAt) / ShieldBreakMs;
            if (fx.Strikes.Count == 0 && flare >= 1)
            {
                fx.Sprite.Visible = fx.Shown = false;
                litShields.Remove(id);
                continue;
            }
            var m = fx.Material;
            // The strikes once one more landed: those that expired since, the shader passes over.
            if (fx.Struck)
            {
                Array.Clear(fx.Buffer);
                for (var i = 0; i < fx.Strikes.Count; i++)
                {
                    var s = fx.Strikes[i];
                    fx.Buffer[i] = new Vector4(s.X, s.Y, ShieldTime(s.At), s.Strength);
                }
                m.SetShaderParameter(HitsParam, fx.Buffer);
                m.SetShaderParameter(CountParam, fx.Strikes.Count);
                fx.Struck = false;
            }
            m.SetShaderParameter(NowParam, ShieldTime(now));
            if (zoom != fx.Zoom) m.SetShaderParameter(ZoomParam, fx.Zoom = zoom);
            var spent = (float)(e.MaxShield > 0 && e.ShieldDown <= 0 ? Math.Clamp((ShieldSpent - e.Shield / e.MaxShield) / ShieldSpent, 0, 1) : 0);
            if (spent != fx.Spent) m.SetShaderParameter(SpentParam, fx.Spent = spent);
            var crackle = (float)(spent > 0 && random.NextDouble() < 0.35 ? 0.35 * spent : 0);
            if (crackle != fx.Crackle) m.SetShaderParameter(CrackleParam, fx.Crackle = crackle);
            if (!fx.Shown) fx.Sprite.Visible = fx.Shown = true;
        }
    }

    /// <summary>A broken shield's shards, streaking out and fading.</summary>
    void DrawShards(CanvasItem g, double z, double now)
    {
        var kept = 0;
        for (var i = 0; i < shards.Count; i++)
        {
            if (now - shards[i].At < shards[i].Life) shards[kept++] = shards[i];
        }
        shards.RemoveRange(kept, shards.Count - kept);
        foreach (var (x0, y0, vx, vy, at, life) in shards)
        {
            var t = (now - at) / 1000;
            var (x, y) = (x0 + vx * t, y0 + vy * t);
            Draw.Line(g, x, y, x - vx * 0.05, y - vy * 0.05, Palette.Hex(0x9fd4ff, (float)(0.8 * (1 - (now - at) / life))), 1.5 / z + 0.5);
        }
    }

    /// <summary>A replay jumping back starts a world afresh, its ids again from the start: no shield stays lit on another ship.</summary>
    void ClearShields()
    {
        foreach (var fx in litShields.Values)
        {
            if (GodotObject.IsInstanceValid(fx.Sprite)) fx.Sprite.Visible = fx.Shown = false;
        }
        litShields.Clear();
        brokenShields.Clear();
        shards.Clear();
    }
}
