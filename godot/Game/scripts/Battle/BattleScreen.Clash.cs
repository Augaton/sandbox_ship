// Hulls that meet (Sim/Collisions.cs), on screen: sparks and plates torn off along the line where
// the two hulls slide, a shock across it, a gash left glowing in each hull that cools as it goes
// on, the hulls rolling under the blow; and the charge before it, a prow heated red behind its
// bow wave, the engines drawn out. Pictures only: the simulation knows none of it.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>The damage of a blow shown at its hardest: what a dreadnought does ramming a titan.</summary>
    const double HardestBlow = 1500;
    /// <summary>The most a blow rolls a hull, in radians a second (Condition.BankRate).</summary>
    const double BlowRoll = 6;
    static readonly Color WhiteHot = new(1f, 0.95f, 0.82f), ProwHeat = C8(255, 120, 40);

    /// <summary>Two hulls that hit: light when they rub, all of it at once when a ram goes in.</summary>
    void Clash(Collided c)
    {
        // By its root: a frigate's blow, a third of a dreadnought's, is no light one.
        var hard = Math.Sqrt(Math.Min(1, c.Damage / HardestBlow));
        var (a, b) = (World.Entities.Get(c.A), World.Entities.Get(c.B));
        foreach (var id in new[] { c.A, c.B }) if (World.Entities.Get(id) is { } own && own.Side == Opts.Player) UnderFire(id, c.X, c.Y);
        Play(hard > 0.3 ? Sound.Crash : Sound.Hit, c.X, c.Y, 0.35 + 0.65 * hard);
        if (Zoom < LodSimple || !OnScreen(c.X, c.Y)) return;
        // Across: from one hull into the other, square to the line they slide along.
        var across = a is not null ? Outward(a, c.X, c.Y) : b is not null ? Outward(b, c.X, c.Y) + Math.PI : 0;
        var drift = (DriftOf(c.A) + DriftOf(c.B)) / 2;
        var few = fumes.Crowded || Settings.Current.Effects == EffectsAmount.Light;
        var n = (int)Math.Round((few ? 2 : 5) + (few ? 5 : 18) * hard);
        foreach (var along in new[] { across + Math.PI / 2, across - Math.PI / 2 })
        {
            fumes.Sparks(c.X, c.Y, along, 0.25, n / 2 + 1, 200 + 300 * hard, 0.3 + 0.3 * hard, WhiteHot, drift.X, drift.Y);
            fumes.Sparks(c.X, c.Y, along, 0.7, n, 120 + 220 * hard, 0.45 + 0.5 * hard, SparkTint, drift.X, drift.Y);
        }
        foreach (var (e, away) in new[] { (a, across + Math.PI), (b, across) })
        {
            if (e is null) continue;
            if (e.Shield > 0) fumes.Sparks(c.X, c.Y, away, 1.2, n / 2 + 1, 150 + 120 * hard, 0.4, ShieldSpark, drift.X, drift.Y);
            else if (hard > 0.15 && !few) TearPlates(e, c, away, across, hard, drift);
            Gash(e, c.X, c.Y, hard);
            Roll(e, c.X, c.Y, hard);
        }
        if (hard <= 0.3)
        {
            LightUp(new Vector2((float)c.X, (float)c.Y), drift, 4, 0.25);
            return;
        }
        Blast(c.X, c.Y, 4 + 30 * hard * hard, drift, shards: false);
        Fling(new Speck { Kind = SpeckKind.Shock, X = c.X, Y = c.Y, Vx = drift.X, Vy = drift.Y, A = across, R = 30 + 120 * hard, G = hard, Life = 0.3 + 0.15 * hard, Seed = random.NextDouble() * 100 });
        if (hard > 0.55) Shake(160 + 260 * hard, 0.0055 * hard * hard, true);
    }

    /// <summary>The way out of a hull at (x, y), a point of its edge.</summary>
    static double Outward(Entity e, double x, double y)
    {
        var (kx, ky) = Collisions.Keel(e, x, y);
        return Math.Atan2(y - ky, x - kx);
    }

    Vector2 DriftOf(int id) => views.TryGetValue(id, out var v) ? v.Wear.Velocity : Vector2.Zero;

    /// <summary>Plates of a hull torn off, in its race's color: along the line of the blow, and back over the hull they come from.</summary>
    void TearPlates(Entity e, Collided c, double away, double across, double hard, Vector2 drift)
    {
        var tint = e.Race switch
        {
            not Faction.Errant when Assets.Military => C8(164, 164, 166),
            > Faction.Errant => C8(164, 164, 166),
            Faction.Klaed => C8(236, 104, 84), Faction.Nairan => C8(134, 176, 142), Faction.Errant => C8(214, 160, 92), _ => C8(168, 148, 178),
        };
        for (var i = 0; i < 1 + 6 * hard; i++)
        {
            var side = i % 2 == 0 ? 1 : -1;
            var way = across + side * Math.PI / 2 + (away - across == 0 ? -side : side) * fumes.Between(0.1, 0.9);
            var speed = fumes.Between(40, 90 + 130 * hard);
            var scale = fumes.Between(0.4, 0.7 + 0.5 * hard);
            fumes.Add(new Fume
            {
                Kind = FumeKind.Shard, X = (float)c.X, Y = (float)c.Y, Vx = drift.X + (float)(Math.Cos(way) * speed), Vy = drift.Y + (float)(Math.Sin(way) * speed), Drag = 0.8f,
                Life = fumes.Between(0.9, 2.2), Turn = fumes.Between(0, Math.Tau), Spin = fumes.Between(-9, 9), From = scale, To = scale, Color = tint, Trail = hard > 0.6 && i % 3 == 0 ? 0.08f : 0,
            });
        }
    }

    /// <summary>The hull rolls away from the side it is hit on (Lean's spring brings it back), a craft-sized one the most.</summary>
    static void RollBy(View v, double starboard, double by) => v.Wear.BankRate -= Math.Sign(starboard) * by;

    void Roll(Entity e, double x, double y, double hard)
    {
        if (e.Kind != EntityKind.Ship || !views.TryGetValue(e.Id, out var v)) return;
        RollBy(v, (y - e.Y) * Math.Cos(e.Angle) - (x - e.X) * Math.Sin(e.Angle), BlowRoll * hard * Math.Min(1, 45 / e.Radius));
    }

    // Gashes.

    /// <summary>
    /// The mark of a blow: the pixels of the hull it went into, white then red as they cool. One hull
    /// grinding on another heats the same one again rather than leave one a blow.
    /// </summary>
    void Gash(Entity e, double x, double y, double hard)
    {
        if (e.Kind != EntityKind.Ship || e.Shield > 0 || !views.TryGetValue(e.Id, out var v) || FxOf(v).Geo is not { } g) return;
        var p = PlateOf(e, v, g);
        if (Inside(g, p, new Vector2((float)x, (float)y)) is not { } at) return;
        var size = 2 + 5 * hard;
        for (var i = 0; i < specks.Count; i++)
        {
            var old = specks[i];
            if (old.Kind != SpeckKind.Gash || old.Owner != e.Id || old.Pt.DistanceTo(at) > size * 1.5) continue;
            (old.T0, old.N) = (Seconds, Math.Max(old.N, size));
            specks[i] = old;
            return;
        }
        Fling(new Speck { Kind = SpeckKind.Gash, Owner = e.Id, Pt = at, N = size, Life = 1.6 + 2.4 * hard, Seed = random.NextDouble() * 100 });
    }

    /// <summary>The pixel of a hull's sprite under a spot of the world, or the first one of the hull on the way from there to its middle.</summary>
    static Vector2? Inside(HullGeo g, Plate p, Vector2 world)
    {
        var d = world - p.Corner;
        var at = new Vector2(d.Dot(p.Ux) / p.Ux.LengthSquared(), d.Dot(p.Uy) / p.Uy.LengthSquared());
        var middle = new Vector2(g.W / 2f, g.H / 2f);
        for (var i = 0; i <= 24; i++)
        {
            var q = at.Lerp(middle, i / 24f);
            if (g.D(q.X, q.Y) < -1) return q.Floor();
        }
        return null;
    }

    void PaintGash(CanvasItem g, Speck q, double k)
    {
        if (World.Entities.Get(q.Owner) is not { } e || !views.TryGetValue(e.Id, out var v) || !v.Shown || v.Fx?.Geo is not { } geo || !CanSee(e)) return;
        var p = PlateOf(e, v, geo);
        var n = (int)Math.Ceiling(q.N);
        for (var j = -n; j <= n; j++)
        {
            for (var i = -n; i <= n; i++)
            {
                // Ragged at its edge, which cools first.
                var d = Math.Sqrt(i * i + j * j) / q.N + 0.5 * Fr(q.Seed + i * 7.13 + j * 3.71);
                var heat = 1.15 - k * 1.1 - d * 0.75;
                if (d > 1.15 || heat <= 0.05 || geo.D(q.Pt.X + i, q.Pt.Y + j) > -0.5) continue;
                Pixels(g, p, q.Pt.X + i, q.Pt.Y + j, 1, 1, Alpha(HeatColor(heat), Math.Min(1, heat * 1.6)));
            }
        }
    }

    /// <summary>The shock of a blow, seen on edge: two bows opening either way from the line the hulls slide along, broken and flickering.</summary>
    static void PaintShock(CanvasItem g, Speck q, double age, double k, double e, double z)
    {
        const int n = 40;
        var r = q.R * (1 - Math.Pow(1 - k, 3));
        var (x, y) = (q.X + q.Vx * age, q.Y + q.Vy * age);
        var (c, s) = (Math.Cos(q.A), Math.Sin(q.A));
        var tick = Math.Floor(age * 30);
        Vector2 At(double turn)
        {
            // Narrow across, wide along.
            var (u, w) = (Math.Cos(turn) * r * 0.45, Math.Sin(turn) * r);
            return new Vector2((float)(x + u * c - w * s), (float)(y + u * s + w * c));
        }
        for (var i = 0; i < n; i++)
        {
            var h = Fr(q.Seed + i * 1.618 + tick * 0.37);
            if (h < 0.25) continue;
            var turn = i * Math.Tau / n;
            var (p0, p1) = (At(turn), At(turn + Math.Tau / n * 0.9));
            // Strongest along the line of the blow.
            var a = q.G * e * (0.25 + 0.75 * Math.Abs(Math.Sin(turn))) * h;
            Draw.Stroke(g, p0.X, p0.Y, p1.X, p1.Y, Alpha(h > 0.75 ? WhiteHot : ProwHeat, a), Math.Max((1.5 + 2.5 * h) * (1 - k * 0.6), 1 / z));
        }
    }

    // The charge.

    /// <summary>How hard a ship charges, from 0 at its cruise to 1 at a ram's full speed; 0 for one that does not ram.</summary>
    static double Charge(Entity e)
    {
        if (e.Kind != EntityKind.Ship || e.Size == SizeClass.Small) return 0;
        var def = Ships.Defs[e.Cls];
        return e.Ramming || def.Prow > 0 ? Math.Clamp(e.Speed / Math.Max(1, def.Speed) - 1, 0, 1) : 0;
    }

    /// <summary>A charging ship: the edge of its bow heated through, its bow wave ahead of it, its nozzles blazing.</summary>
    static void ChargeLights(CanvasItem g, Entity e, View v, HullGeo geo, Plate p, double charge, double z, double t)
    {
        var deep = geo.Box.Size.Y * 0.28;
        foreach (var q in geo.Edge)
        {
            var back = (q.Y - geo.Box.Position.Y) / deep;
            if (back >= 1) continue;
            var heat = charge * (1 - back) * (0.8 + 0.2 * Math.Sin(t * 23 + q.X * 1.7 + q.Y));
            if (heat > 0.08) Pixels(g, p, Math.Floor(q.X), Math.Floor(q.Y), 1, 1, Alpha(HeatColor(heat), heat));
        }
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        // Round the bow it is drawn with: 1.25 radii ahead of its middle.
        var girth = Math.Max(e.Girth * 0.8, 12);
        for (var i = 0; i < 3; i++)
        {
            var gap = 5 + 7 * i + 2 * Math.Sin(t * 31 + i * 2.1);
            var (r, spread) = (girth * (0.8 + 0.22 * i), 1.05 - 0.12 * i);
            var ahead = e.Radius * 1.25 + gap - r;
            Draw.Arc(g, e.X + c * ahead, e.Y + s * ahead, r, e.Angle - spread, e.Angle + spread, 16, Alpha(i == 0 ? WhiteHot : ProwHeat, charge * (0.5 - 0.14 * i)), Math.Max(2.2 - 0.5 * i, 1 / z));
        }
        if (v.Look.Engine is not string key || Assets.FlameOf(key) is not { } flame) return;
        foreach (var (x, w) in flame.Nozzles)
        {
            var at = p.At(x, flame.Top + 1);
            Draw.Glow(g, at.X, at.Y, Math.Max(w * p.Pixel * 2.4, 6 / z), Alpha(EngineTint(e.Race), 0.45 * charge), z);
        }
    }

    /// <summary>Embers coming off the heated bow and left behind.</summary>
    void ShedEmbers(Entity e, View v, double charge)
    {
        if (charge < 0.4 || flow <= 0 || fumes.Crowded || fumes.Between(0, 1) > flow * 26 * charge || !OnScreen(e.X, e.Y)) return;
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        var side = fumes.Between(-0.6, 0.6) * e.Girth;
        var (x, y) = (e.X + c * e.Radius * 1.1 - s * side, e.Y + s * e.Radius * 1.1 + c * side);
        fumes.Sparks(x, y, e.Angle + Math.PI + Math.Sign(side) * -0.5, 0.35, 1, 90, 0.5, SparkTint, v.Wear.Velocity.X * 0.5, v.Wear.Velocity.Y * 0.5);
    }
}
