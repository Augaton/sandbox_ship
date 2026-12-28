// What abilities bring and mark (not in the web version), from the same workshop page as
// BattleScreen.Strikes.cs: the swarm laid from the stern, each craft drawing a thread of sap, and
// withering away at its end; the field turret dropped from its engineer, unfolding, blinking
// before it folds; a jet of spores whose rust spreads from where it struck; a flagship's crown
// painted on its stern, two gold lights on its wingtips. All of it drawn: the battle's rules,
// where things are and when they fire, are untouched.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    // The user's choices.
    /// <summary>The swarm, « Ponte »: seconds between two craft, and how much sap their threads hold.</summary>
    const double SwarmStagger = 0.12, SwarmSap = 0.6;
    /// <summary>The field turret, « Largage ».</summary>
    const double TurretFlight = 0.5, TurretDeploy = 0.9, TurretFold = 0.35, TurretDust = 0.6, TurretGlow = 1, TurretWarning = 10;
    /// <summary>The spores, « Jet ».</summary>
    const double JetTrail = 0.6, JetSplash = 0.6;
    /// <summary>The flagship, « Couronne peinte »: its crown never under this many pixels on screen, its wingtip lights.</summary>
    const double CrownMin = 9, CrownLights = 0.6;

    /// <summary>A craft of a swarm or a field turret, by id: when it was called, from where, and what was last seen of it.</summary>
    sealed class Summon
    {
        public bool Turret;
        public double Cast, Born, Left = double.MaxValue;
        public Vector2 From, Vel, At, Drift;
        public float FromAngle;
        public bool Landed;
        public Vector2? Gun;
        public readonly List<(Vector2 At, double T)> Trail = [];
    }

    readonly Dictionary<int, Summon> summons = [];
    /// <summary>A jet of spores on its way, by its target: where on its sprite it strikes (field pixels) and the seconds it takes.</summary>
    readonly Dictionary<int, (Vector2 Origin, double Flight)> jets = [];
    /// <summary>A jet still spitting: from, to, since when, and the motes it owes.</summary>
    readonly List<(Vector2 From, Vector2 To, Vector2 Out, double T0, double Owed)> spitting = [];

    void ClearSummonFx()
    {
        // A turret caught unfolding or folding gets its gun back whole.
        foreach (var (id, s) in summons)
            if (s.Gun is { } scale && views.TryGetValue(id, out var v) && v.Gun is not null) v.Gun.Scale = scale;
        summons.Clear();
        jets.Clear();
        spitting.Clear();
    }

    /// <summary>An ability used, seen or not: what it summoned is found at once, to come out its own way.</summary>
    void SummonCast(AbilityUsed a)
    {
        if (World.Entities.Get(a.EntityId) is not { } caster) return;
        if (a.Id == AbilityId.Swarm) SwarmLaid(caster);
        else if (a.Id == AbilityId.Wing) WingLaunched(caster);
        else if (a.Id == AbilityId.FieldTurret) TurretDropped(caster, a.Tx, a.Ty);
        else if (a.Id == AbilityId.Spores) SporeJet(caster, a.Tx, a.Ty);
    }

    void SwarmLaid(Entity caster)
    {
        var back = new Vector2((float)-Math.Cos(caster.Angle), (float)-Math.Sin(caster.Angle));
        var stern = new Vector2((float)caster.X, (float)caster.Y) + back * (float)caster.Radius;
        var i = 0;
        foreach (var e in World.Entities)
        {
            if (!e.Launched || e.Side != caster.Side || e.Expires is not > 29 || summons.ContainsKey(e.Id) || Worlds.Hypot(e.X - caster.X, e.Y - caster.Y) > caster.Radius + 90) continue;
            var vel = back * 130 + new Vector2((float)Between(-15, 15), (float)Between(-15, 15));
            summons[e.Id] = new Summon { Cast = World.Time, Born = 0.15 + i++ * SwarmStagger, From = stern, Vel = vel, FromAngle = vel.Angle() };
        }
    }

    void WingLaunched(Entity caster)
    {
        if (ArmSystem.Mount(World, caster) is not { } bay) return;
        var ahead = new Vector2((float)Math.Cos(caster.Angle), (float)Math.Sin(caster.Angle));
        var mouth = new Vector2((float)bay.X, (float)bay.Y) + ahead * (float)bay.Radius;
        var i = 0;
        foreach (var e in World.Entities)
        {
            if (!e.Launched || e.Side != caster.Side || e.Expires is not > Arms.WingLife - 1 || summons.ContainsKey(e.Id) || Worlds.Hypot(e.X - bay.X, e.Y - bay.Y) > bay.Radius + 60) continue;
            var vel = ahead * 170 + new Vector2((float)Between(-25, 25), (float)Between(-25, 25));
            summons[e.Id] = new Summon { Cast = World.Time, Born = 0.1 + i++ * SwarmStagger, From = mouth, Vel = vel, FromAngle = vel.Angle() };
        }
    }

    void TurretDropped(Entity caster, double x, double y)
    {
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Structure || e.Side != caster.Side || e.Expires is not > 44 || summons.ContainsKey(e.Id) || Worlds.Hypot(e.X - x, e.Y - y) > 20) continue;
            var nose = new Vector2((float)(caster.X + Math.Cos(caster.Angle) * caster.Radius), (float)(caster.Y + Math.Sin(caster.Angle) * caster.Radius));
            summons[e.Id] = new Summon { Turret = true, Cast = World.Time, From = nose };
        }
    }

    /// <summary>A jet of spores from the rover's nose to the nearest point of its prey's hull.</summary>
    void SporeJet(Entity caster, double x, double y)
    {
        Entity? prey = null;
        var near = 200.0;
        foreach (var e in World.Entities)
        {
            if (e.Effects.Corroded < Abilities.Corroded - 0.3 || !Worlds.Foes(World, e.Side, caster.Side)) continue;
            var d = Worlds.Hypot(e.X - x, e.Y - y);
            if (d < near) (prey, near) = (e, d);
        }
        if (prey is null || !views.TryGetValue(prey.Id, out var v) || FxOf(v).Geo is not { } g) return;
        var from = new Vector2((float)(caster.X + Math.Cos(caster.Angle) * caster.Radius), (float)(caster.Y + Math.Sin(caster.Angle) * caster.Radius));
        var plate = PlateOf(prey, v, g);
        var spot = g.Edge.MinBy(q => plate.At(q).DistanceSquaredTo(from));
        var hit = plate.At(spot);
        var flight = from.DistanceTo(hit) / 760.0;
        jets[prey.Id] = (spot + Vector2.One * g.Field.Margin, flight);
        if (Zoom >= LodSimple && CanSee(caster) && CanSee(prey))
            spitting.Add((from, hit, (hit - new Vector2((float)prey.X, (float)prey.Y)).Normalized(), Seconds, 0));
    }

    /// <summary>The rust of a prey reached by a jet: none before the spores arrive, then spreading from where they struck.</summary>
    double SporeRust(Entity e, ShaderMaterial? material, double amount)
    {
        if (material is null) return amount;
        if (!jets.TryGetValue(e.Id, out var jet))
        {
            material.SetShaderParameter(OriginParam, new Vector3(0, 0, -1));
            return amount;
        }
        var since = Abilities.Corroded - e.Effects.Corroded - jet.Flight;
        var box = FxOf(views[e.Id]).Geo!.Box;
        var reach = 3 + Math.Max(box.Size.X, box.Size.Y) * 1.2 * Smooth(0, 0.35, Math.Clamp(since / 8, 0, 1));
        material.SetShaderParameter(OriginParam, new Vector3(jet.Origin.X, jet.Origin.Y, (float)reach));
        return amount * Smooth(0, 0.25, since);
    }

    /// <summary>Where and how a summoned thing is drawn this frame; null for everything else (SyncViews).</summary>
    (Vector2 At, float Rotation, double Alpha, float Grow)? PoseOf(Entity e, View v)
    {
        if (!summons.TryGetValue(e.Id, out var s)) return null;
        var age = World.Time - s.Cast;
        var at = new Vector2((float)e.X, (float)e.Y);
        if (!s.Turret)
        {
            // Out of the stern, trailing back, then joining its own course.
            var a = age - s.Born;
            var rotation = (float)(e.Angle + Facing);
            if (a >= 1.6) return (at, rotation, 1, 1);
            var thrown = s.From + s.Vel * (float)((1 - Math.Exp(-2.2 * Math.Max(0, a))) / 2.2);
            var b = (float)Smooth(0.2, 1.6, a);
            var heading = Mathf.LerpAngle(s.FromAngle, (float)e.Angle, b) + (float)Facing;
            return (thrown.Lerp(at, b), heading, a < 0 ? 0 : 1, 1);
        }
        var (grow, turn, gun) = (1.0, 0.0, 1.0);
        var alpha = 1.0;
        if (age < TurretFlight)
        {
            var u = age / TurretFlight;
            var h = Math.Sin(Math.PI * u);
            at = s.From.Lerp(at, (float)u) + Up * (float)(h * 26);
            (grow, turn, gun) = (0.42 * (1 + 0.45 * h), u * 5, 0);
        }
        else if (age < TurretFlight + TurretDeploy)
        {
            var u = (age - TurretFlight) / TurretDeploy;
            (grow, turn, gun) = (0.42 + 0.58 * BackOut(u), (1 - u) * 0.8, Smooth(0.6, 1, u));
        }
        if (e.Expires is double left && left < TurretFold)
        {
            var f = 1 - left / TurretFold;
            (grow, turn, gun) = (1 - 0.58 * Smooth(0, 1, f), f * 0.6, 1 - Smooth(0, 0.5, f));
        }
        if (v.Gun is not null)
        {
            s.Gun ??= v.Gun.Scale;
            v.Gun.Scale = s.Gun.Value * (float)gun;
        }
        return (at, (float)turn, alpha, (float)grow);
    }

    /// <summary>Every frame: the turrets touching down, the sap threads, the jets, what was last seen of each summoned thing.</summary>
    void SyncSummons(double delta)
    {
        var now = World.Time;
        foreach (var (id, s) in summons)
        {
            if (World.Entities.Get(id) is not { } e)
            {
                // Its end is told by the battle (Faded); gone otherwise, it is forgotten.
                if (s.Left < double.MaxValue) summons.Remove(id);
                continue;
            }
            var at = new Vector2((float)e.X, (float)e.Y);
            if (views.TryGetValue(id, out var v) && v.Shown) at = v.Position;
            if (delta > 0 && s.At != default) s.Drift = (at - s.At) / (float)delta;
            (s.At, s.Left) = (at, e.Expires ?? 0);
            if (s.Turret)
            {
                if (s.Landed || now - s.Cast < TurretFlight) continue;
                s.Landed = true;
                if (CanSee(e) && OnScreen(e.X, e.Y)) TurretLanded(e.X, e.Y);
                continue;
            }
            var a = now - s.Cast - s.Born;
            if (a >= 0 && a < 1.5 && CanSee(e) && (s.Trail.Count == 0 || s.Trail[^1].At != at)) s.Trail.Add((at, Seconds));
            s.Trail.RemoveAll(q => Seconds - q.T >= 1.2);
        }
        foreach (var id in jets.Keys)
        {
            if (World.Entities.Get(id) is not { Effects.Corroded: > 0 }) jets.Remove(id);
        }
        for (var i = spitting.Count - 1; i >= 0; i--)
        {
            var j = spitting[i];
            if (Seconds - j.T0 >= 0.5)
            {
                spitting.RemoveAt(i);
                continue;
            }
            var owed = Math.Min(j.Owed + delta * 150, 8);
            var way = j.To - j.From;
            var dist = way.Length();
            for (; owed >= 1; owed--)
            {
                var a = way.Angle() + Between(-0.05, 0.05);
                var v = Between(700, 820);
                var life = dist * Between(0.97, 1.02) / v;
                Fling(new Speck { Kind = SpeckKind.Jet, X = j.From.X, Y = j.From.Y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = life, Seed = random.NextDouble() * Math.Tau, R = Between(0.5, 1.1), A = 0.5 + 0.5 * JetTrail });
                if (random.NextDouble() >= JetSplash * 0.4) continue;
                var b = j.Out.Angle() + Between(-1.1, 1.1);
                var w = Between(40, 140);
                Fling(new Speck { Kind = SpeckKind.Sap, X = j.To.X, Y = j.To.Y, Vx = Math.Cos(b) * w, Vy = Math.Sin(b) * w, Life = Between(0.3, 0.7), Ps = 1.2, T0 = Seconds + life });
            }
            spitting[i] = j with { Owed = owed };
        }
    }

    void TurretLanded(double x, double y)
    {
        for (int i = 0, n = (int)Js.Round(TurretDust * 18); i < n; i++)
        {
            var a = random.NextDouble() * Math.Tau;
            var r = Between(6, 16);
            Dust(x + Math.Cos(a) * r, y + Math.Sin(a) * r, Math.Cos(a) * Between(40, 90), Math.Sin(a) * Between(40, 90), Between(4, 8), Between(0.6, 1.2));
        }
        for (var i = 0; i < 6; i++)
        {
            var a = random.NextDouble() * Math.Tau;
            var v = Between(40, 120);
            Fling(new Speck { Kind = SpeckKind.Spark, X = x, Y = y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = Between(0.15, 0.3), Ps = 1.4 });
        }
        Shake(150, 0.002 * TurretDust, true);
    }

    void Dust(double x, double y, double vx, double vy, double r, double life) =>
        Smoke(x, y, vx, vy, r, life, C8(150, 140, 120));

    /// <summary>
    /// A summoned thing gone at the end of its time rather than shot down: a turret folded away in a
    /// puff, a swarm craft withering as it drifts. False for what was destroyed, which explodes.
    /// </summary>
    bool Faded(Destroyed d)
    {
        if (!summons.TryGetValue(d.Id, out var s)) return false;
        summons.Remove(d.Id);
        if (s.Left > 0.5 || !views.TryGetValue(d.Id, out var v)) return false;
        if (!v.Shown) return true;
        if (s.Turret)
        {
            Fling(new Speck { Kind = SpeckKind.Pop, X = d.X, Y = d.Y, C = C8(255, 220, 170), Life = 0.15, G = TurretGlow });
            for (var i = 0; i < 4; i++) Dust(d.X, d.Y, Between(-30, 30), Between(-30, 30), Between(4, 7), Between(0.5, 0.9));
            return true;
        }
        var tex = Assets.Frame(v.Look.Layers[0].Key);
        var (from, drift, rotation, scale) = (v.Position, s.Drift, v.Rotation, v.Scale);
        Add(fxList, 1200, (g, u) =>
        {
            var at = from + drift * (float)(u * 1.2 * (1 - u * 0.5) * 0.6);
            var lit = (float)(1 - 0.7 * u);
            Draw.Sprite(g, tex, at.X, at.Y, rotation + u * 0.8, scale * (1 - 0.3 * u), new Color(lit, lit, lit, (float)(1 - u)));
        });
        return true;
    }

    /// <summary>The sap threads, the turrets' end beacons and the flagships' wingtip lights, in the lights' layer.</summary>
    void SummonLights(CanvasItem g, double z, double t)
    {
        foreach (var (id, s) in summons)
        {
            foreach (var (at, born) in s.Trail)
            {
                var u = (t - born) / 1.2;
                var r = Math.Max(1, 1.3 / z) * (1 - u * 0.6);
                Draw.Bit(g, at.X, at.Y, r, C8(160, 230, 90, (1 - u) * SwarmSap * 0.8));
            }
            // On the turret's aft arm, blinking faster as its end nears.
            if (!s.Turret || s.Left >= TurretWarning || s.Left <= TurretFold) continue;
            if (World.Entities.Get(id) is not { } e || !CanSee(e) || !views.TryGetValue(id, out var v) || !v.Shown || FxOf(v).Geo is not { } geo) continue;
            var on = t * (1 + 5 * (1 - s.Left / TurretWarning)) % 1 < 0.3;
            var box = geo.Box;
            var spot = PlateOf(e, v, geo).At((box.Position.X + box.End.X) / 2.0, box.End.Y - 2.5);
            Strobe(g, spot, C8(255, 60, 44), (on ? 1 : 0.15) * TurretGlow, 0.7, on ? 7 : 2, z);
        }
        foreach (var id in World.Mode.Flagships.Values)
        {
            if (World.Entities.Get(id) is not { } e || !CanSee(e) || !views.TryGetValue(id, out var v) || !v.Shown || FxOf(v).Geo is not { } geo) continue;
            var plate = PlateOf(e, v, geo);
            for (var i = 0; i < 2; i++)
                Strobe(g, plate.At(geo.Tips[i]), C8(255, 196, 90), CrownLights * (0.6 + 0.4 * Math.Sin(t * Math.PI + i * Math.PI)), 0.7, 6, z);
        }
    }

    // A flagship's crown.

    /// <summary>The far crown, one texel to a pixel on screen, within a dark rim.</summary>
    internal static readonly string[] BigCrownPixels = ["#...#...#", "##.###.##", "#########", "#########", "#########"];

    /// <summary>
    /// The crown painted on a flagship's stern plating, in its side's color, clear of its parts and
    /// of its hero's star; and the one drawn over the hull when it would be too small to read.
    /// </summary>
    void PaintCrown(Entity e, View v, HullFx fx, HullGeo g, Side side)
    {
        var (w, h) = (g.W, g.H);
        var clear = ClearMap(e, v, g);
        var b = g.Box;
        var cx = (b.Position.X + b.End.X) / 2.0 - w / 2.0;
        var stern = (b.Position.Y + b.End.Y) / 2.0 - h / 2.0 + 0.3 * b.Size.Y;
        var stars = fx.Stars.Select(p => p - new Vector2(w / 2f, h / 2f)).ToArray();
        (double Score, double V, double Cw)? best = null;
        for (var k = 1.0; k > 0.45 && best is null; k -= 0.15)
        {
            var (cw, ch) = (b.Size.X * 0.3 * k, b.Size.X * 0.3 * k * 0.62);
            for (var vv = b.Position.Y - h / 2.0 + ch / 2; vv <= b.End.Y - h / 2.0 - ch / 2; vv += 0.5)
            {
                var (n, ok) = (0, 0);
                for (var y = (int)Math.Floor(vv - ch / 2); y < vv + ch / 2; y++)
                {
                    for (var x = (int)Math.Floor(cx - cw / 2); x < cx + cw / 2; x++)
                    {
                        n++;
                        var (px, py) = ((int)Math.Floor(x + w / 2.0), (int)Math.Floor(y + h / 2.0));
                        if (px >= 0 && py >= 0 && px < w && py < h && clear[py * w + px] > 0.4
                            && stars.All(s => Worlds.Hypot(x + 0.5 - s.X, y + 0.5 - s.Y) > fx.StarRadius + 1.5)) ok++;
                    }
                }
                var share = (double)ok / Math.Max(1, n);
                var score = share - 0.004 * Math.Abs(vv - stern);
                if (share >= 0.85 && (best is null || score > best.Value.Score)) best = (score, vv, cw);
            }
        }
        var color = Palette.Of(World, side);
        var l = v.Look.Layers[0];
        var at = best?.V ?? stern;
        if (best is { } c)
        {
            fx.CrownWidth = c.Cw;
            fx.Crown = new Sprite2D
            {
                Texture = CrownTexture(g, new Vector2((float)(cx + w / 2.0), (float)(c.V + h / 2.0)), c.Cw, color), TextureFilter = PaintFilter,
                Position = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius)), Scale = Vector2.One * (float)(v.Scale / 2), Modulate = new Color(1, 1, 1, 0.85f),
            };
            v.Root.AddChild(fx.Crown);
        }
        fx.BigCrown = new Sprite2D
        {
            Texture = PixelMark(BigCrownPixels, color), TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = new Vector2((float)(l.X * e.Radius + cx * v.Scale), (float)(l.Y * e.Radius + at * v.Scale)), Visible = false,
        };
        v.Root.AddChild(fx.BigCrown);
    }

    /// <summary>The painted crown, or the one of CrownMin pixels when it would be smaller on screen.</summary>
    static void PlaceCrown(View v, HullFx fx, double zoom)
    {
        var big = fx.CrownWidth * v.Scale * zoom < CrownMin;
        if (fx.Crown is not null && fx.Crown.Visible == big) fx.Crown.Visible = !big;
        if (fx.BigCrown is null) return;
        if (fx.BigCrown.Visible != big) fx.BigCrown.Visible = big;
        if (big) fx.BigCrown.Scale = Vector2.One * (float)(1 / zoom);
    }

    /// <summary>A crown `cw` pixels wide centred on `m`, painted on the hull's pixels twice as fine, worn, within a dark edge.</summary>
    static ImageTexture CrownTexture(HullGeo g, Vector2 m, double cw, Color color)
    {
        const int f = 2;
        var (w, h) = (g.W * f, g.H * f);
        var (cx, cy, ch, tw) = (m.X, m.Y, cw * 0.62, (float)cw);
        var (l, r, top, bot, mid) = (cx - tw / 2, cx + tw / 2, (float)(cy - ch / 2), (float)(cy + ch / 2), (float)(cy + ch * 0.12));
        var shoulder = (float)(top + ch * 0.2);
        Vector2[] shape = [new(l, bot), new(l, shoulder), new(l + tw * 0.25f, mid), new(cx, top), new(r - tw * 0.25f, mid), new(r, shoulder), new(r, bot)];
        var edge = Math.Max(1, cw * 0.08) / 2 + 0.25;
        var data = new byte[w * h * 4];
        for (var ty = 0; ty < h; ty++)
        {
            for (var tx = 0; tx < w; tx++)
            {
                var p = new Vector2((tx + 0.5f) / f, (ty + 0.5f) / f);
                if (p.X < l - 2 || p.X > r + 2 || p.Y < top - 2 || p.Y > bot + 2 || g.D(p.X - 0.5, p.Y - 0.5) >= 0) continue;
                var (d, inside) = (double.MaxValue, false);
                for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                {
                    var (a, b) = (shape[j], shape[i]);
                    var ab = b - a;
                    var t = Math.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1);
                    d = Math.Min(d, (a + ab * t - p).Length());
                    if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                }
                // Its dark line lies on both sides of its outline.
                var c = Painted(inside ? -d : d, -edge, 2 * edge, color);
                c.A *= Kept(g, p.X, p.Y);
                var k = (ty * w + tx) * 4;
                (data[k], data[k + 1], data[k + 2], data[k + 3]) = ((byte)(c.R * 255), (byte)(c.G * 255), (byte)(c.B * 255), (byte)(c.A * 255));
            }
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8, data));
    }
}
