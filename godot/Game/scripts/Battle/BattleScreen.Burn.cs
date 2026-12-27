// How ships move, burn and die on screen: a hull that leans into its turn and swings back out of
// it under a sun that stays put, thrusters firing on its flanks to turn it, a plume that follows
// its throttle, a wake that keeps the curve it flew; plating that chars, then smokes and burns at
// the same breaches as it is damaged; fireballs one after the other as it blows up, and the pieces
// of its own sprite drifting away, still smoking. Pictures only: the simulation knows none of it.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>What a view carries of its motion and its damage.</summary>
    sealed class Condition
    {
        /// <summary>How far it leans, in radians, starboard down, and how fast that changes.</summary>
        public double Bank, BankRate;
        public float LeanShown;
        /// <summary>Its speed in world units a second, and half the length of its keel beyond its girth.</summary>
        public Vector2 Velocity;
        public double Keel, Girth, LastSpeed;
        /// <summary>How long its plume is drawn, 1 as its strip has it.</summary>
        public float Plume = 1, PlumeShown = 1;
        /// <summary>From its middle back to where its flames start, in world units, and its nozzles (Nozzles); found once.</summary>
        public double Aft;
        public (float X, float W)[]? Nozzles;
        /// <summary>Whether its strip's flames were found: without, its plume keeps its length.</summary>
        public bool Throttled;
        /// <summary>The share of its plating burnt, as last written, and where it burns.</summary>
        public float Burnt = -1;
        public float Seed;
        /// <summary>Where its hull gives way, in its sprite's pixels, the first first; found once it is hurt.</summary>
        public Vector2[]? Breaches;
        /// <summary>Its thrusters, in its sprite's pixels: port bow, starboard bow, port stern, starboard stern.</summary>
        public Vector2[]? Vents;
        public double SmokeOwed, FlameOwed, JetOwed;
        /// <summary>Where its stern was, oldest first.</summary>
        public readonly List<WakePoint> Wake = [];
    }

    /// <summary>A point of a wake: where the stern was, which way was starboard, when, how hard the engine pushed.</summary>
    readonly record struct WakePoint(Vector2 At, Vector2 Side, double Time, float Power);

    /// <summary>A piece of a hull torn off, in its sprite's texture: its outline round its middle, in world units.</summary>
    sealed class Wreck
    {
        public required Texture2D Page;
        public required Vector2[] Points, Uvs;
        /// <summary>For the smooth drawing (WreckShader): 0 where the hull was torn, 1 as far as it gets from there; and how far that is, in the sprite's pixels.</summary>
        public required float[] Whole;
        public required float Half;
        public Vector2 At, Velocity;
        public double Turn, Spin, Born, Life, SmokeOwed;
        public float Size;
    }

    /// <summary>Hull left below which it starts smoking, below which it burns (Smoking), and the share burnt at the last.</summary>
    const double Fuming = 0.6, BurntAtLast = 0.55;
    /// <summary>Pieces of wrecks adrift at most.</summary>
    const int MaxWrecks = 90;
    static readonly Color SmokeTint = new(0.74f, 0.71f, 0.70f, 0.85f), SootTint = new(0.47f, 0.43f, 0.43f, 0.92f), JetTint = new(0.86f, 0.93f, 1f, 0.75f);
    static readonly Color SparkTint = new(1f, 0.78f, 0.40f), ShieldSpark = new(0.62f, 0.86f, 1f), WakeCold = new(0.52f, 0.58f, 0.68f);

    Fumes fumes = null!;
    readonly SpriteBatch wakes = new();
    readonly List<Wreck> wrecks = [];
    DrawCanvas wreckLayer = null!;
    /// <summary>Seconds of battle shown, standing still while it is paused; and those of the last frame.</summary>
    double flown, flow;

    void BuildBurnLayers()
    {
        // Under the ships, over the structures.
        wreckLayer = Layer(Depth.Ship - 1.2, "wrecks", DrawWrecks);
        if (Assets.SmoothNow)
        {
            wreckLayer.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            wreckLayer.Material = new ShaderMaterial { Shader = new Shader { Code = WreckShader } };
        }
        fumes = new Fumes { ZIndex = Depth.Z(Depth.Fx - 1), TextureFilter = SpriteBatch.Filter };
        worldRoot.AddChild(fumes);
    }

    void ClearBurnFx()
    {
        fumes.Clear();
        wrecks.Clear();
        blazes.Clear();
        foreach (var v in views.Values) v.Wear.Wake.Clear();
    }

    /// <summary>Before the views: how much time goes by for what burns and drifts.</summary>
    void StartFlow(double delta)
    {
        flow = Paused ? 0 : Math.Min(delta, 0.1) * Math.Min(Speed, 3);
        flown += flow;
    }

    /// <summary>After the views: what is in the air moves on.</summary>
    void SyncFumes()
    {
        SpinRocks();
        fumes.View = ViewRect();
        fumes.Visible = Zoom >= LodSimple;
        fumes.Step(flow);
        SyncBlazes();
        for (var i = wrecks.Count - 1; i >= 0; i--)
        {
            var w = wrecks[i];
            var age = flown - w.Born;
            if (age >= w.Life)
            {
                wrecks.RemoveAt(i);
                continue;
            }
            w.At += w.Velocity * (float)flow;
            w.Velocity *= MathF.Exp(-0.25f * (float)flow);
            w.Turn += w.Spin * flow;
            if (age > w.Life * 0.5 || (w.SmokeOwed += flow) < 0.16 || fumes.Crowded) continue;
            w.SmokeOwed = 0;
            fumes.Puff(w.At.X, w.At.Y, w.Velocity.X * 0.4 + fumes.Between(-5, 5), w.Velocity.Y * 0.4 + fumes.Between(-5, 5), Math.Clamp(w.Size * 0.9, 9, 26), 1.7, age < 1 ? SmokeTint : SootTint);
        }
        wreckLayer.QueueRedraw();
    }

    /// <summary>How far a hull leans when it turns as hard as it can, in radians: its sprite narrows by its cosine (View.MaxRoll).</summary>
    static double FullBank(View v) => Math.Acos(1 - v.MaxRoll);

    /// <summary>
    /// The lean of a ship turning at `v.Turn`: a spring, so that it takes its time, leans a little too
    /// far and swings back. Returns how narrow its sprite is drawn.
    /// </summary>
    float Lean(Entity e, View v, double delta)
    {
        var w = v.Wear;
        var want = Math.Clamp(v.Turn / v.MaxTurn, -1, 1) * FullBank(v);
        var (stiff, damp) = e.Size switch { SizeClass.Small => (11.0, 0.7), SizeClass.Medium => (5.5, 0.55), _ => (2.6, 0.6) };
        var dt = Math.Min(delta, 0.05);
        w.BankRate += ((want - w.Bank) * stiff * stiff - 2 * damp * stiff * w.BankRate) * dt;
        w.Bank = Math.Clamp(w.Bank + w.BankRate * dt, -1.2, 1.2);
        if (Math.Abs(w.Bank - w.LeanShown) > 0.01 && Zoom >= LodSimple)
        {
            w.LeanShown = (float)w.Bank;
            foreach (var s in v.Hull) Plating.Lean(s, w.LeanShown);
        }
        return (float)Math.Cos(w.Bank);
    }

    /// <summary>A ship under way: its speed on screen, its plume as long as its throttle, its thrusters as it turns, its wake.</summary>
    void SyncMotion(Entity e, View v, bool seen, bool engineOn)
    {
        var w = v.Wear;
        w.Velocity = new Vector2((float)(Math.Cos(e.Angle) * e.Speed), (float)(Math.Sin(e.Angle) * e.Speed));
        (w.Keel, w.Girth) = (e.Beam > 0 ? e.Radius - e.Beam : 0, e.Girth);
        var charge = Charge(e);
        if (flow > 0)
        {
            var def = Ships.Defs[e.Cls];
            var push = Math.Clamp((e.Speed - w.LastSpeed) / flow / Math.Max(1, def.Accel), -1, 1);
            w.LastSpeed = e.Speed;
            var want = 0.55 + 0.45 * Math.Min(1.2, e.Speed / Math.Max(1, def.Speed)) + 0.35 * push + 0.6 * charge;
            w.Plume += (float)((want - w.Plume) * Math.Min(1, flow * 5));
        }
        w.Nozzles ??= NozzlesOf(e, v);
        if (w.Throttled && v.Engine is Node2D plume && engineOn)
        {
            // Stretched from its nozzles down, unsteady as a flame is.
            var k = (float)Math.Max(0.35, w.Plume * (1 + 0.05 * Math.Sin(flown * 41 + e.Id) + 0.04 * Math.Sin(flown * 27 + e.Id * 2.3)));
            if (Math.Abs(k - w.PlumeShown) > 0.03f)
            {
                w.PlumeShown = k;
                plume.Scale = new Vector2((float)v.Scale, (float)v.Scale * k);
                plume.Position = new Vector2(0, (float)w.Aft * (1 - k));
            }
        }
        if (!seen) return;
        TrackWake(e, v, engineOn);
        ShedEmbers(e, v, charge);
        if (flow > 0 && e.Size != SizeClass.Small && Math.Abs(v.Turn) > v.MaxTurn * 0.3 && !Stunned(e)) FireThrusters(e, v);
    }

    /// <summary>Short jets off the flanks of a turning hull: at its bow on the side it turns from, at its stern on the other.</summary>
    void FireThrusters(Entity e, View v)
    {
        var w = v.Wear;
        if ((w.JetOwed += flow) < 0.045 || fumes.Crowded || !OnScreen(e.X, e.Y)) return;
        w.JetOwed = 0;
        if (FxOf(v).Geo is not { } g) return;
        var vents = w.Vents ??= VentsOf(g);
        var plate = PlateOf(e, v, g);
        var right = plate.Ux.Normalized();
        var size = Math.Clamp(w.Girth * 0.42, 7, 20);
        for (var i = 0; i < 2; i++)
        {
            // Turning to starboard: port at the bow, starboard at the stern.
            var starboard = v.Turn > 0 == (i == 1);
            var at = plate.At(vents[i * 2 + (starboard ? 1 : 0)]);
            var d = starboard ? right : -right;
            // Cold gas: three small puffs in line, the nearest the densest, gone at once.
            for (var j = 0; j < 3; j++)
            {
                var speed = 30 + 34 * j;
                fumes.Puff(at.X + d.X * size * 0.16 * j, at.Y + d.Y * size * 0.16 * j, w.Velocity.X * 0.9 + d.X * speed + fumes.Between(-5, 5), w.Velocity.Y * 0.9 + d.Y * speed + fumes.Between(-5, 5),
                    size * (0.42 + 0.16 * j), 0.24 + 0.09 * j, JetTint with { A = 0.8f - 0.2f * j });
            }
        }
    }

    /// <summary>The edge of a hull on each side, a fifth of the way from its bow and from its stern.</summary>
    static Vector2[] VentsOf(HullGeo g)
    {
        var vents = new Vector2[4];
        for (var i = 0; i < 4; i++)
        {
            var y = g.Box.Position.Y + (int)(g.Box.Size.Y * (i < 2 ? 0.2 : 0.8));
            var (x, step) = i % 2 == 0 ? (g.Box.Position.X, 1) : (g.Box.End.X - 1, -1);
            while (x > g.Box.Position.X - 1 && x < g.Box.End.X && g.D(x, y) >= -0.5 && Math.Abs(x - g.W / 2) > 1) x += step;
            vents[i] = new Vector2(x + 0.5f, y + 0.5f);
        }
        return vents;
    }

    // Damage.

    /// <summary>Its plating chars with the hull it has lost; under Fuming it smokes from its breaches, under Smoking they burn.</summary>
    void SyncDamage(Entity e, View v, bool seen)
    {
        var w = v.Wear;
        var left = e.MaxHull > 0 && e.Build >= 1 ? Math.Clamp(e.Hull / e.MaxHull, 0, 1) : 1;
        var burnt = (float)(BurntAtLast * Math.Max(0, 1 - left - 0.1) / 0.9);
        // By steps: a write a point of hull lost would be one a frame for every ship under fire.
        if (w.Burnt < 0 ? burnt > 0 : Math.Abs(burnt - w.Burnt) > 0.012 || burnt == 0 && w.Burnt != 0)
        {
            w.Burnt = burnt;
            foreach (var s in v.Hull) Plating.Char(s, burnt, w.Seed);
        }
        if (!seen || flow <= 0 || left >= Fuming || e.Build < 1 || !OnScreen(e.X, e.Y)) return;
        if (w.Breaches is null)
        {
            if (FxOf(v).Geo is not { } geo) return;
            w.Breaches = BreachesOf(v.Look.Layers[0].Key, geo, w.Seed, Math.Clamp((int)(e.Radius / 13), 1, 7));
        }
        var open = Math.Clamp((int)Math.Ceiling((1 - left / Fuming) * w.Breaches.Length), 1, w.Breaches.Length);
        // The more there is in the air already, the less each ship adds to it.
        var pace = 1 + 2.0 * fumes.Load;
        var smoke = (w.SmokeOwed += flow) >= 0.15 * pace;
        var burning = left < Smoking;
        var flame = burning && (w.FlameOwed += flow) >= 0.07 * pace;
        if (!smoke && !flame) return;
        var plate = PlateOf(e, v, FxOf(v).Geo!);
        var size = Math.Clamp(w.Girth * 0.7, 11, 38);
        // Flames lie back along the flight; on a hull at rest they reach away from its middle.
        for (var i = 0; i < open; i++)
        {
            var at = plate.At(w.Breaches[i]);
            if (smoke)
            {
                fumes.Puff(at.X + fumes.Between(-2, 2), at.Y + fumes.Between(-2, 2), w.Velocity.X * 0.35 + fumes.Between(-7, 7), w.Velocity.Y * 0.35 + fumes.Between(-7, 7),
                    size * fumes.Between(0.8, 1.3), fumes.Between(2, 3.4), burning ? SootTint : SmokeTint);
            }
            if (!flame) continue;
            var back = e.Speed > 12 ? -w.Velocity : at - v.Position;
            var a = Math.Atan2(back.Y, back.X) + fumes.Between(-0.35, 0.35);
            var s = (float)(size * fumes.Between(0.6, 0.95) / FxFrames.Cell);
            fumes.Add(new Fume
            {
                Kind = FumeKind.Flame, X = at.X + (float)(Math.Cos(a) * size * 0.25), Y = at.Y + (float)(Math.Sin(a) * size * 0.25), Vx = w.Velocity.X * 0.96f, Vy = w.Velocity.Y * 0.96f,
                Life = fumes.Between(0.26, 0.42), From = s, To = s * 1.15f, Turn = (float)(a + Math.PI / 2),
            });
            if (fumes.Between(0, 1) < 0.08) fumes.Sparks(at.X, at.Y, a, 0.8, 2, 60, 0.6, SparkTint, w.Velocity.X, w.Velocity.Y);
        }
        if (smoke) w.SmokeOwed = 0;
        if (flame) w.FlameOwed = 0;
    }

    /// <summary>Where a hull gives way: the plating that burns first on this ship, apart from one another.</summary>
    static Vector2[] BreachesOf(string key, HullGeo g, double seed, int count)
    {
        var apart = g.Opaque * 0.2f;
        var found = new List<Vector2>(count);
        foreach (var p in g.Inside.OrderBy(p => Plating.Turn(key, (int)p.X, (int)p.Y, seed)))
        {
            if (found.Exists(q => q.DistanceTo(p) < apart)) continue;
            found.Add(p);
            if (found.Count == count) break;
        }
        return found.Count > 0 ? [.. found] : [g.Inside[0]];
    }

    // Wakes.

    /// <summary>Past this many wakes on screen, each ship draws one only (Settings.Effects); and how many were, the frame before: ships, then craft.</summary>
    static int ManyWakes => Settings.Current.Effects switch { EffectsAmount.Light => 0, EffectsAmount.Rich => 200, _ => 60 };
    readonly int[] wakesShown = new int[2];

    /// <summary>Seconds a wake lasts, and between two points of it.</summary>
    static (double Life, double Step) WakeOf(Entity e) => e.Size switch { SizeClass.Small => (0.8, 0.1), SizeClass.Medium => (1.5, 0.15), _ => (2.6, 0.24) };

    void TrackWake(Entity e, View v, bool engineOn)
    {
        var w = v.Wear;
        var (life, step) = WakeOf(e);
        var gone = 0;
        while (gone < w.Wake.Count && flown - w.Wake[gone].Time > life) gone++;
        if (gone > 0) w.Wake.RemoveRange(0, gone);
        if (!engineOn || e.Speed < 20 || (w.Wake.Count > 0 && flown - w.Wake[^1].Time < step)) return;
        var here = Stern(e, v);
        // Moved at once (a jump, a replay, a snapshot come late): not a line across the map.
        if (w.Wake.Count > 0 && w.Wake[^1].At.DistanceTo(here) > 60 + e.Speed * 0.6) w.Wake.Clear();
        w.Wake.Add(new WakePoint(here, Starboard(e), flown, w.Plume));
    }

    static Vector2 Starboard(Entity e) => new((float)-Math.Sin(e.Angle), (float)Math.Cos(e.Angle));

    /// <summary>Where a ship's flames start, on its keel.</summary>
    static Vector2 Stern(Entity e, View v) => v.Position - new Vector2((float)(Math.Cos(e.Angle) * v.Wear.Aft), (float)(Math.Sin(e.Angle) * v.Wear.Aft));

    /// <summary>
    /// The engine wakes of the ships, or of the craft (theirs fly with them, over the ships): from
    /// each nozzle, streaks that keep the curve it flew, hot in its race's color, then cold and thin,
    /// down to nothing at their last point however young it is.
    /// </summary>
    void DrawTrails(CanvasItem g, bool craft)
    {
        if (Zoom < LodSimple) return;
        var rect = ViewRect().Grow(80);
        // In a crowd, one wake a ship, from its middle nozzle: nobody counts them there.
        var many = wakesShown[craft ? 1 : 0] > ManyWakes;
        var shown = 0;
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || (e.Size == SizeClass.Small) != craft || !views.TryGetValue(e.Id, out var v) || !v.Shown || v.Wear.Wake.Count == 0 || v.Wear.Nozzles is not { } nozzles) continue;
            if (!rect.HasPoint(v.Position)) continue;
            shown++;
            ReadOnlySpan<(float X, float W)> drawn = many ? nozzles.AsSpan(nozzles.Length / 2, 1) : nozzles;
            var hot = EngineTint(e.Race);
            var life = (float)WakeOf(e).Life;
            var wake = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(v.Wear.Wake);
            var lit = 0.8f * v.Alpha * (1 - v.Dark);
            var next = v.EngineOn ? new WakePoint(Stern(e, v), Starboard(e), flown, v.Wear.Plume) : wake[^1];
            var age = (float)Math.Clamp((flown - next.Time) / life, 0, 1);
            var tint = Glow(hot, next.Power, age, lit);
            var run = 0f;
            var newer = next.At * 2 - wake[^1].At;
            // Its colors and its streaks worked out once a point, for all of its nozzles.
            for (var i = wake.Length - 1; i >= 0; i--)
            {
                ref readonly var p = ref wake[i];
                var len = next.At.DistanceTo(p.At);
                if (len < 0.5f) continue;
                var older = i == 0 ? 1 : (float)Math.Clamp((flown - p.Time) / life, 0, 1);
                var fading = Glow(hot, p.Power, older, lit);
                // In a bend, the curve through its points rather than the line from one to the next.
                var from = i == 0 ? p.At * 2 - next.At : wake[i - 1].At;
                var pieces = many ? 1 : Bends(newer, next.At, p.At, from);
                var (a, sideA, ageA, tintA) = (next.At, next.Side, age, tint);
                for (var k = 1; k <= pieces; k++)
                {
                    var t = k / (float)pieces;
                    var (b, sideB, ageB, tintB) = k == pieces ? (p.At, p.Side, older, fading)
                        : (next.At.CubicInterpolate(p.At, newer, from, t), next.Side.Lerp(p.Side, t).Normalized(), age + (older - age) * t, tint.Lerp(fading, t));
                    // The streaks lie still where they were left: read along the way flown, a piece at a time.
                    var along = Math.Min(a.DistanceTo(b) / (float)v.Scale, FxFrames.Width * 0.5f);
                    if (run + along > FxFrames.Width) run = 0;
                    var streaks = new Rect2(run, FxFrames.WakeRow * FxFrames.Cell, along, FxFrames.Cell);
                    foreach (var (x, width) in drawn)
                    {
                        var (wa, wb) = (width * (0.5f + 0.45f * ageA), width * (0.5f + 0.45f * ageB));
                        wakes.Quad(a + sideA * (x - wa), b + sideB * (x - wb), b + sideB * (x + wb), a + sideA * (x + wa), streaks, tintA, tintB);
                    }
                    run += along;
                    (a, sideA, ageA, tintA) = (b, sideB, ageB, tintB);
                }
                newer = next.At;
                (next, age, tint) = (p, older, fading);
            }
        }
        wakesShown[craft ? 1 : 0] = shown;
        wakes.Flush(g);
    }

    /// <summary>How many pieces a wake is drawn in between two of its points, `a` and `b`: one, but where it turns there.</summary>
    static int Bends(Vector2 before, Vector2 a, Vector2 b, Vector2 after)
    {
        var way = b - a;
        var turn = Math.Max(Math.Abs((a - before).AngleTo(way)), Math.Abs(way.AngleTo(after - b)));
        return Math.Clamp((int)MathF.Ceiling(turn / 0.16f), 1, 4);
    }

    /// <summary>A wake's color `age` (0 to 1) into its life, left by an engine at `power`.</summary>
    static Color Glow(Color hot, float power, float age, float lit)
    {
        if (age >= 1) return WakeCold with { A = 0 };
        var k = Math.Min(1, age * 2.4f);
        return new Color(hot.R + (WakeCold.R - hot.R) * k, hot.G + (WakeCold.G - hot.G) * k, hot.B + (WakeCold.B - hot.B) * k, lit * (1 - age) * MathF.Sqrt(1 - age) * Math.Clamp(power, 0.3f, 1.2f));
    }

    /// <summary>Up to three nozzles of a ship, across its keel in world units, and how wide each flame is; and how far aft they are.</summary>
    static (float X, float W)[] NozzlesOf(Entity e, View v)
    {
        var flame = v.Look.Engine is string ek ? Assets.FlameOf(ek) : null;
        var (w, h) = flame is null ? (0, 0) : (Assets.FrameWidth(v.Look.Engine!) ?? 0, Assets.FrameHeight(v.Look.Engine!) ?? 0);
        v.Wear.Throttled = flame is not null;
        v.Wear.Aft = flame is null ? e.Radius * 0.8 : (flame.Top - h / 2.0) * v.Scale;
        if (e.Size == SizeClass.Small || flame is not { Nozzles: { Count: > 0 } all }) return [(0, (float)Math.Max(3, e.Radius * 0.5))];
        // A stern that burns from side to side is one wide nozzle: three wakes along it, not a sheet as wide as the hull.
        if (all.Count == 1 && all[0].W * v.Scale > e.Girth * 0.7)
        {
            var (middle, half) = ((all[0].X - w / 2.0) * v.Scale, all[0].W * v.Scale / 2);
            return [.. new[] { -1, 0, 1 }.Select(i => ((float)(middle + i * half * 0.6), (float)(half * 0.3)))];
        }
        // Of many, the outermost two and the middle one.
        var n = Math.Min(3, all.Count);
        return [.. Enumerable.Range(0, n).Select(i => all[n == 1 ? 0 : i * (all.Count - 1) / (n - 1)]).Select(j => ((float)((j.X - w / 2.0) * v.Scale), (float)Math.Max(2.5, j.W * v.Scale * 0.9)))];
    }

    /// <summary>A torpedo's or a missile's motor smoking along its way: the first thing left out as the air fills.</summary>
    void TrailShot(Projectile p, Shot shot)
    {
        if ((shot.SmokeOwed += flow) < 0.05 || fumes.Load > 0.6) return;
        shot.SmokeOwed = 0;
        var torpedo = p.Kind == WeaponKind.Torpedo;
        fumes.Puff(p.X - p.Vx * 0.03, p.Y - p.Vy * 0.03, p.Vx * 0.06, p.Vy * 0.06, torpedo ? 9 : 6, torpedo ? 0.9 : 0.55, SmokeTint with { A = 0.55f });
    }

    // Hits and deaths.

    /// <summary>A shot striking home: sparks thrown back off the hull and a lick of fire; blue sparks off a shield.</summary>
    void Impact(double x, double y, int target, bool shield)
    {
        if (Zoom < LodSimple || !OnScreen(x, y)) return;
        var a = 0.0;
        var (vx, vy) = (0.0, 0.0);
        if (World.Entities.Get(target) is { } e)
        {
            var (kx, ky) = Worlds.Keel(e, x, y);
            a = Math.Atan2(y - ky, x - kx);
            if (views.TryGetValue(target, out var v)) (vx, vy) = (v.Wear.Velocity.X, v.Wear.Velocity.Y);
        }
        fumes.Sparks(x, y, a, 0.9, fumes.Crowded ? 2 : 4, 190, 0.32, shield ? ShieldSpark : SparkTint, vx, vy);
        if (shield || fumes.Crowded) return;
        fumes.Fire(x, y, vx, vy, 11, 0.24);
        if (fumes.Between(0, 1) < 0.3) fumes.Puff(x, y, vx * 0.4 + Math.Cos(a) * 12, vy * 0.4 + Math.Sin(a) * 12, 10, 0.8, SmokeTint with { A = 0.6f });
    }

    /// <summary>
    /// Where a beam bites: the target's own pixels, white at the middle, in the beam's color around
    /// it, those at the edge coming and going, or, drawn smooth, a light that wavers; sparks thrown
    /// back towards the ship that fires.
    /// </summary>
    void BeamEnd(CanvasItem g, Vector2 at, Entity target, Color color, double back, double z)
    {
        var known = views.TryGetValue(target.Id, out var v);
        var (s, c) = MathF.SinCos(known ? v!.Rotation : 0);
        var ps = (float)Math.Max(known ? v!.Scale : 1, 1.2 / z);
        var (ux, uy) = (new Vector2(c, s) * ps, new Vector2(-s, c) * ps);
        if (Assets.SmoothNow)
        {
            var flare = ps * (0.85 + 0.3 * random.NextDouble());
            Draw.Glow(g, at.X, at.Y, 9 * flare, color with { A = 0.75f }, z);
            Draw.Glow(g, at.X, at.Y, 4 * flare, Colors.White, z);
        }
        else for (var j = -2; j <= 2; j++)
        {
            for (var i = -2; i <= 2; i++)
            {
                var d = i * i + j * j;
                if (d > 5 || (d > 1 && random.NextDouble() < 0.2 + 0.13 * d)) continue;
                var p = at + ux * (i - 0.5f) + uy * (j - 0.5f);
                Draw.Quad(g, p, p + ux, p + ux + uy, p + uy, d == 0 ? Colors.White : d == 1 ? color.Lerp(Colors.White, 0.6f) : color with { A = 0.85f });
            }
        }
        if (fumes.Crowded || Zoom < LodSimple || random.NextDouble() > flow * 16) return;
        var (vx, vy) = known ? (v!.Wear.Velocity.X, v.Wear.Velocity.Y) : (0, 0);
        fumes.Sparks(at.X, at.Y, back, 1, 1, 130, 0.45, target.Shield > 0 ? ShieldSpark : SparkTint, vx, vy);
    }

    /// <summary>
    /// A blast `radius` across: a first fireball, then others about it, one after the other along
    /// the keel of a long hull, each leaving its smoke; sparks, and shards that trail smoke too.
    /// </summary>
    void Blast(double x, double y, double radius, Vector2 drift = default, double angle = 0, double keel = 0, bool shards = true)
    {
        if (Zoom < LodSimple || !OnScreen(x, y)) return;
        var (vx, vy) = (drift.X * 0.6, drift.Y * 0.6);
        var (c, s) = (Math.Cos(angle), Math.Sin(angle));
        var n = Math.Clamp((int)(radius / 6 + keel / 9), 2, 30);
        if (fumes.Crowded || Settings.Current.Effects == EffectsAmount.Light) n = Math.Max(2, n / 2);
        var last = Math.Min(1.1, 0.12 + radius * 0.007 + keel * 0.004);
        for (var i = 0; i < n; i++)
        {
            var wait = i == 0 ? 0 : last * i / n * fumes.Between(0.6, 1.3);
            var along = i == 0 ? 0 : fumes.Between(-keel, keel);
            var (a, d) = (fumes.Between(0, Math.Tau), i == 0 ? 0 : radius * 0.7 * Math.Sqrt(fumes.Between(0, 1)));
            var (ox, oy) = (Math.Cos(a) * d, Math.Sin(a) * d);
            var (px, py) = (x + c * along + ox + vx * wait, y + s * along + oy + vy * wait);
            var size = Math.Clamp(radius * (i == 0 ? 1.9 : fumes.Between(0.7, 1.35)), 9, 84);
            fumes.Fire(px, py, vx + ox * 0.9, vy + oy * 0.9, size, fumes.Between(0.45, 0.8) * (i == 0 ? 0.8 : 1), wait);
            fumes.Puff(px, py, vx * 0.6 + ox * 0.35, vy * 0.6 + oy * 0.35, size * 1.15, fumes.Between(1.5, 2.8), i % 3 == 0 ? SmokeTint : SootTint, wait + 0.22);
            if (i % 3 == 0) fumes.Sparks(px, py, a, Math.PI, 5, 110 + radius * 2.4, 0.9, SparkTint, vx, vy, wait);
        }
        Fling(new Speck { Kind = SpeckKind.Pop, X = x, Y = y, C = C8(255, 206, 140), Life = 0.3, G = 0.8, R = radius * 1.6 });
        LightUp(new Vector2((float)x, (float)y), drift * 0.6f, (float)(radius + keel), last + 0.5);
        if (!shards) return;
        var pieces = Math.Clamp((int)(radius / 3), 3, 20);
        for (var i = 0; i < pieces; i++)
        {
            var a = fumes.Between(0, Math.Tau);
            var v = fumes.Between(20, 70 + radius * 1.6);
            var along = fumes.Between(-keel, keel);
            var scale = fumes.Between(0.45, 0.95) * (float)Math.Clamp(radius / 26, 0.7, 1.5);
            fumes.Add(new Fume
            {
                Kind = FumeKind.Shard, X = (float)(x + c * along), Y = (float)(y + s * along), Vx = (float)(vx + Math.Cos(a) * v), Vy = (float)(vy + Math.Sin(a) * v), Drag = 0.7f,
                Life = fumes.Between(1, 2.6), Turn = fumes.Between(0, Math.Tau), Spin = fumes.Between(-7, 7), From = scale, To = scale, Trail = radius >= 16 && i % 3 == 0 ? 0.07f : 0,
            });
        }
    }

    // The light of the blasts on the hulls about them (Plating).

    /// <summary>A blast lighting the hulls about it: how far it reaches, in world units.</summary>
    readonly record struct Blaze(Vector2 At, Vector2 Drift, float Reach, double Born, double Life);

    readonly List<Blaze> blazes = [];
    readonly Vector4[] blazeLights = new Vector4[Plating.Blazes];
    /// <summary>Whether the hulls may still be lit: at first too, their material being shared with the battle before.</summary>
    bool blazing = true;
    const double WaveLife = 0.8;

    void LightUp(Vector2 at, Vector2 drift, float size, double life)
    {
        if (Settings.Current.Effects == EffectsAmount.Light) return;
        var blaze = new Blaze(at, drift, Math.Clamp(60 + size * 5, 80, 520), flown, life);
        if (blazes.Count < Plating.Blazes)
        {
            blazes.Add(blaze);
            return;
        }
        // The widest ones only, once there are too many.
        var least = 0;
        for (var i = 1; i < blazes.Count; i++) if (blazes[i].Reach < blazes[least].Reach) least = i;
        if (blazes[least].Reach <= blaze.Reach) blazes[least] = blaze;
    }

    /// <summary>Where the blasts are by now, and how bright: at their full at once, then flickering out.</summary>
    void SyncBlazes()
    {
        blazes.RemoveAll(b => flown - b.Born >= b.Life);
        if (blazes.Count == 0 && !blazing) return;
        blazing = blazes.Count > 0;
        Array.Clear(blazeLights);
        for (var i = 0; i < blazes.Count; i++)
        {
            var b = blazes[i];
            var age = flown - b.Born;
            var left = 1 - age / b.Life;
            var flicker = 0.85 + 0.15 * Math.Sin(age * 47 + b.Reach);
            var at = b.At + b.Drift * (float)age;
            if (b.Reach > 240 && age < WaveLife && Zoom >= LodIcons)
            {
                var spent = (float)(age / WaveLife);
                lens.Wave(ScreenPoint(at), b.Reach * (0.15f + 1.1f * spent) * Zoom, Math.Min(9, b.Reach * 0.03f * Zoom) * (1 - spent) * (1 - spent));
            }
            blazeLights[i] = new Vector4(at.X, at.Y, b.Reach, (float)(left * flicker));
        }
        Plating.Light(blazeLights);
    }

    /// <summary>
    /// A hull broken along ragged lines into pieces of its own sprite, thrown apart from where it lay.
    /// Craft and parts are too small for it.
    /// </summary>
    void BreakUp(int id, View v, double radius)
    {
        if (radius < 16 || v.ShipPart || Zoom < LodSimple || !OnScreen(v.Position.X, v.Position.Y)) return;
        if (GeoOf(v.Look.Layers[0].Key) is not { } g || Assets.PageOf(v.Look.Layers[0].Key) is not { } from) return;
        var box = g.Box;
        var tall = box.Size.Y >= box.Size.X;
        var ratio = Math.Max(box.Size.X, box.Size.Y) / (double)Math.Max(1, Math.Min(box.Size.X, box.Size.Y));
        var (most, least) = (Math.Clamp((int)Math.Round(ratio * 2), 2, 5), 2);
        var (cols, rows) = tall ? (least, most) : (most, least);
        // The corners, the middles of the sides and of the pieces, each moved at random but shared by its
        // neighbours. Less where the tears are ragged by themselves: an outline that folds over shows a straight cut.
        var torn = wreckLayer.Material is not null;
        var stray = torn ? 0.3 : 0.45;
        var grid = new Vector2[2 * cols + 1, 2 * rows + 1];
        var step = new Vector2(box.Size.X / (2f * cols), box.Size.Y / (2f * rows));
        for (var j = 0; j <= 2 * rows; j++)
        {
            for (var i = 0; i <= 2 * cols; i++)
            {
                var free = new Vector2(i == 0 || i == 2 * cols ? 0 : 1, j == 0 || j == 2 * rows ? 0 : 1);
                grid[i, j] = box.Position + new Vector2(i, j) * step + new Vector2(fumes.Between(-stray, stray), fumes.Between(-stray, stray)) * step * free;
            }
        }
        // The lines between the pieces, where it tears: not round the box, where the hull ends by itself.
        float Whole(int i, int j) => i % 2 == 0 && i > 0 && i < 2 * cols || j % 2 == 0 && j > 0 && j < 2 * rows ? 0 : 1;
        var l = v.Look.Layers[0];
        var scale = (float)v.Scale;
        var size = from.Page.GetSize();
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (u, w) = (2 * i + 1, 2 * j + 1);
                Vector2[] ring = [grid[u, w], grid[u - 1, w - 1], grid[u, w - 1], grid[u + 1, w - 1], grid[u + 1, w], grid[u + 1, w + 1], grid[u, w + 1], grid[u - 1, w + 1], grid[u - 1, w]];
                // A corner of the sprite with next to no plating.
                if (ring.Count(p => g.D(p.X, p.Y) < 0) < 3) continue;
                float[] whole = [1, Whole(u - 1, w - 1), Whole(u, w - 1), Whole(u + 1, w - 1), Whole(u + 1, w), Whole(u + 1, w + 1), Whole(u, w + 1), Whole(u - 1, w + 1), Whole(u - 1, w)];
                if (torn)
                {
                    // Past the line it broke along, which the tear eats back to; from the middle of its
                    // outline, never close to a side of it: the tear would have no room there.
                    ring[0] = ring.Skip(1).Aggregate((a, b) => a + b) / 8;
                    for (var k = 1; k < 9; k++) if (whole[k] == 0) ring[k] = (ring[0] + (ring[k] - ring[0]) * TearRoom).Clamp(box.Position, box.End);
                }
                var middle = ring[0];
                var local = (middle - new Vector2(g.W / 2f, g.H / 2f)) * scale + new Vector2((float)(l.X * v.Wear.Girth), (float)(l.Y * v.Wear.Girth));
                var out_ = local.Rotated(v.Rotation);
                if (wrecks.Count >= MaxWrecks) wrecks.RemoveAt(0);
                wrecks.Add(new Wreck
                {
                    Page = from.Page, Points = [.. ring.Select(p => (p - middle) * scale)], Uvs = [.. ring.Select(p => (from.Corner + p) / size)],
                    Whole = whole, Half = Math.Min(step.X, step.Y) * TearRoom,
                    At = v.Position + out_, Turn = v.Rotation, Spin = fumes.Between(-0.55, 0.55) * Math.Clamp(40 / radius, 0.35, 1.6),
                    Velocity = v.Wear.Velocity * 0.6f + out_ * fumes.Between(0.22, 0.42) + new Vector2(fumes.Between(-6, 6), fumes.Between(-6, 6)),
                    Born = flown, Life = fumes.Between(4, 6.5), Size = step.Length() * scale,
                });
            }
        }
    }

    /// <summary>How far past the line it broke along a piece is drawn, for the tear to eat into, of its size.</summary>
    const float TearRoom = 1.2f;
    /// <summary>How bright a piece is as it breaks off, and once cold.</summary>
    const float WreckHot = 0.8f, WreckCold = 0.38f;

    /// <summary>
    /// The pieces in the smooth drawing: torn rather than cut. A piece ends short of its outline, by a
    /// noise that lies on the hull, wide on a big one; its plating is charred there, and glows until it
    /// has cooled. Its color says how bright it is, how far from a tear (Wreck.Whole), how large (Wreck.Half) and how faded.
    /// </summary>
    static readonly string WreckShader = $$"""
        shader_type canvas_item;
        varying vec4 piece;
        void vertex() { piece = COLOR; }
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
        }
        void fragment() {
            // In the sprite's pixels: where it is on the hull, how large the piece is, how far the tear.
            vec2 px = UV * vec2(textureSize(TEXTURE, 0)) / {{Refine.Fineness}}.0;
            float across = piece.b * 128.0, fine = clamp(across / 12.0, 0.35, 1.0);
            float ragged = 0.24 * across * noise(px * 2.2 / across) + fine * (1.7 * noise(px * 0.5) + 0.9 * noise(px * 1.3));
            float left = piece.g * across - ragged;
            float edge = max(0.35, 0.7 * fwidth(left));
            vec4 c = texture(TEXTURE, UV);
            float hot = clamp((piece.r - {{Plating.Num(WreckCold)}}) / {{Plating.Num(WreckHot - WreckCold)}}, 0.0, 1.0);
            c.rgb *= piece.r * vec3(1.0, 0.96, 0.96) * mix(0.3, 1.0, smoothstep(0.0, 5.0 * fine, left));
            // Brightest on the tear itself, a dull red further in.
            float glow = hot * (1.0 - smoothstep(0.0, 2.6 * fine + edge, left)) * (0.4 + 0.6 * noise(px * 0.7 + 31.0));
            c.rgb = mix(c.rgb, mix(vec3(0.45, 0.09, 0.03), vec3(1.0, 0.72, 0.34), glow), min(1.0, 1.5 * glow));
            COLOR = vec4(c.rgb, c.a * piece.a * smoothstep(-edge, edge, left));
        }
        """;

    // Every piece in one call, a page at a time: nine points each, the first its middle.
    readonly Vector2[] wreckPoints = new Vector2[9 * MaxWrecks], wreckUvs = new Vector2[9 * MaxWrecks];
    readonly Color[] wreckTones = new Color[9 * MaxWrecks];
    static readonly int[] wreckFans = [.. Enumerable.Range(0, MaxWrecks).SelectMany(w => Enumerable.Range(1, 8).SelectMany(i => new[] { 9 * w, 9 * w + i, 9 * w + i % 8 + 1 }))];

    void DrawWrecks(CanvasItem g)
    {
        if (Zoom < LodSimple) return;
        var held = 0;
        var torn = g.Material is not null;
        for (var n = 0; n < wrecks.Count; n++)
        {
            var w = wrecks[n];
            var k = (flown - w.Born) / w.Life;
            var (s, c) = MathF.SinCos((float)w.Turn);
            var cold = (float)(WreckHot - (WreckHot - WreckCold) * Math.Min(1, k * 2.5));
            var tone = new Color(cold, cold * 0.96f, cold * 0.96f, (float)Math.Min(1, (1 - k) * 2.2));
            for (var i = 0; i < 9; i++)
            {
                var p = w.Points[i];
                wreckPoints[9 * held + i] = w.At + new Vector2(p.X * c - p.Y * s, p.X * s + p.Y * c);
                wreckUvs[9 * held + i] = w.Uvs[i];
                wreckTones[9 * held + i] = torn ? tone with { G = w.Whole[i], B = Math.Min(1, w.Half / 128) } : tone;
            }
            held++;
            if (n + 1 < wrecks.Count && ReferenceEquals(wrecks[n + 1].Page, w.Page)) continue;
            RenderingServer.CanvasItemAddTriangleArray(g.GetCanvasItem(), wreckFans.AsSpan(0, 24 * held), wreckPoints.AsSpan(0, 9 * held), wreckTones.AsSpan(0, 9 * held),
                wreckUvs.AsSpan(0, 9 * held), ReadOnlySpan<int>.Empty, ReadOnlySpan<float>.Empty, w.Page.GetRid(), -1);
            held = 0;
        }
    }
}
