// Targeting, weapons, projectiles, shields and repairs. Port of src/sim/combat.ts; targeting by
// score, beams, bursts, point defense and ion bolts are this version's.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class Combat
{
    const double RetargetInterval = 0.5;

    static bool Operational(Entity e) => e.Build >= 1;

    /// <summary>Edge-to-center distance: how far `e` must reach to hit `t`.</summary>
    static double Reach(Entity e, Entity t) => Gap(t, e.X, e.Y);

    /// <summary>
    /// What targeting and weapons weigh (not in the web version): the damage already flying at
    /// each entity, and how many ships of each side fight each ship or structure, a part counting
    /// as what it belongs to, gathered at most every GatherEvery seconds; and, every step, the
    /// torpedoes and missiles point defense may shoot down.
    /// </summary>
    internal sealed class Pressure
    {
        public double IncomingAt = double.NaN, ThreatsAt = double.NaN;
        public readonly Dictionary<int, double> Incoming = [];
        public readonly Dictionary<(int Side, int Target), int> Targeted = [];
        public readonly List<Projectile> Threats = [];
    }

    /// <summary>Targets are picked every half second: what they weigh may be a quarter of a second old.</summary>
    const double GatherEvery = 0.25;

    static Pressure Gather(World world)
    {
        var p = world.Pressure;
        if (world.Time - p.IncomingAt < GatherEvery) return p;
        p.IncomingAt = world.Time;
        p.Incoming.Clear();
        p.Targeted.Clear();
        foreach (var s in world.Projectiles)
        {
            if (s.Prey is not null || world.Entities.Get(s.TargetId) is not { } t) continue;
            p.Incoming[t.Id] = p.Incoming.GetValueOrDefault(t.Id) + s.Damage * s.Mult.Of(t.Size);
        }
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || world.Entities.Get(e.TargetId) is not { } t) continue;
            var key = (e.Side.Id, OwnerOf(world, t).Id);
            p.Targeted[key] = p.Targeted.GetValueOrDefault(key) + 1;
        }
        return p;
    }

    /// <summary>Damage a weapon keeps up in a second: a burst's rounds over the burst and its reload.</summary>
    internal static double Rate(WeaponDef w) =>
        w.Kind == WeaponKind.Beam ? w.Damage : w.Damage * w.Burst / Math.Max(0.05, w.Cooldown + (w.Burst - 1) * w.BurstGap);

    /// <summary>How well weapons hit a size class, against how well they hit on average: above 1, what they are made for.</summary>
    static double Effect(IEnumerable<WeaponDef> weapons, SizeClass size)
    {
        double at = 0, all = 0;
        foreach (var w in weapons)
        {
            var m = w.Multipliers;
            var rate = Rate(w);
            at += rate * m.Of(size);
            all += rate * (m.Small + m.Medium + m.Large + m.Structure) / 4;
        }
        return all > 0 ? at / all : 1;
    }

    /// <summary>A ship class's, by size: its own weapons and its turrets' together, what the ship closes in for.</summary>
    static readonly double[][] ClassEffects = Ships.All
        .Select(c => (Def: Ships.Defs[c], Guns: Ships.Defs[c].Weapons.Concat(Ships.Defs[c].Hardpoints?.SelectMany(h => h.Weapons ?? []) ?? []).ToList()))
        .Select(c => Enum.GetValues<SizeClass>().Select(s => c.Def.Prow > 0 ? RamEffect(s) : Effect(c.Guns, s)).ToArray())
        .ToArray();

    public static double EffectOf(ShipClass cls, SizeClass size) => ClassEffects[(int)cls][(int)size];

    /// <summary>What a ship made to ram goes for: the heavier the hull, the harder the blow; it never catches craft.</summary>
    public static double RamEffect(SizeClass size) => size switch { SizeClass.Small => 0, SizeClass.Medium => 1, SizeClass.Large => 1.4, _ => 0.8 };

    /// <summary>Share of its fire a ship wants in reach of what it fights ("most of its guns"), and the room it leaves at the edge of that reach.</summary>
    const double FireShare = 0.75, StopMargin = 0.92;

    /// <summary>
    /// How far from what it fights a ship of this class stops, by the target's size: as close as
    /// FireShare of what its guns do to that size reaches, the guns' places on the hull counted,
    /// the ship facing its target. It used to be 85 % of its longest gun: a leviathan then stood
    /// where only half of its fire reached.
    /// </summary>
    static readonly double[][] StopRanges = Ships.All
        .Select(c => Enum.GetValues<SizeClass>().Select(size => StopFor(Ships.Defs[c], size)).ToArray())
        .ToArray();

    static double StopFor(ShipDef def, SizeClass size)
    {
        var guns = def.Weapons.Select(w => (Reach: w.Range, Fire: Rate(w) * w.Multipliers.Of(size)))
            .Concat((def.Hardpoints ?? []).SelectMany(h => (h.Weapons ?? []).Select(w =>
                (Reach: h.X + Math.Sqrt(Math.Max(0, w.Range * w.Range - h.Y * h.Y)), Fire: Rate(w) * w.Multipliers.Of(size)))))
            .OrderByDescending(g => g.Reach).ToList();
        var total = guns.Sum(g => g.Fire);
        var sum = 0.0;
        foreach (var g in guns)
        {
            sum += g.Fire;
            if (sum >= total * FireShare) return g.Reach * StopMargin;
        }
        return 0;
    }

    /// <summary>How far from `t` a ship stops to fight it. Not to chase small craft: they come to it, and circle.</summary>
    public static double StopRange(Entity e, Entity t) => t.Size == SizeClass.Small ? e.Range * 0.85 * (e.Effects.Jammed > 0 ? Abilities.JamReach : 1)
        : StopRanges[(int)e.Cls][(int)t.Size] * ReachOf(e);

    /// <summary>
    /// Share of their reach the weapons of a ship or building have, `owner` being it: less while it is
    /// jammed, more for a gunner (EliteDoctrines.cs).
    /// </summary>
    static double ReachOf(Entity owner) =>
        Factions.Trait(owner.Race).Range * (owner.Effects.Jammed > 0 ? Abilities.JamReach : 1) * (owner.Doctrine == EliteDoctrine.Gunner ? EliteDoctrines.GunnerReach : 1);

    /// <summary>How far a ship shells a spot (the Bombard order), as its guns reach: less while jammed; 0 for one that cannot.</summary>
    public static double AreaReach(Entity e) => e.Kind == EntityKind.Ship ? Ships.Defs[e.Cls].AreaRange * ReachOf(e) : 0;

    /// <summary>
    /// A shell fired at a spot bursts this wide, and lands off it by up to this share of the
    /// distance it was fired from: 147 at the gun's 950, 200 at its area reach of 1 300.
    /// </summary>
    public const double ShellBlast = 70, ShellSpread = 0.155;

    /// <summary>
    /// Where a shell fired from (fromX, fromY) at (x, y) lands: anywhere within ShellSpread of that
    /// distance from (x, y), every place of the disc alike, drawn by the world's generator.
    /// </summary>
    public static Point Impact(World world, double fromX, double fromY, double x, double y)
    {
        // The root of an even draw: as many shells on each patch of the disc, not crowded at its middle.
        var r = ShellSpread * Hypot(x - fromX, y - fromY) * Math.Sqrt(Rand(world));
        var a = Rand(world) * Math.Tau;
        return new Point(x + Math.Cos(a) * r, y + Math.Sin(a) * r);
    }

    /// <summary>
    /// How much `t` is worth shooting for `e`, `d` away out of `range` (not in the web version,
    /// which took the nearest), in two parts. First what e's weapons are made for (`effect`, by
    /// size), nearer rather than further, a target already damaged to finish off, a pod for less.
    /// </summary>
    static double Promise(World world, Entity t, double d, double range, ReadOnlySpan<double> effect, double beat, out Entity owner, out double left)
    {
        var s = effect[(int)t.Size] * (1 - 0.5 * Math.Clamp(d / range, 0, 1)) * (t.Pod ? PodWorth : 1);
        owner = t;
        left = 0;
        // Out of the running even if finished off: no need to look up what it belongs to.
        if (s * Finish < beat) return 0;
        // A ship's parts share its shields.
        owner = OwnerOf(world, t);
        var shielded = owner.Kind == EntityKind.Ship ? owner : t;
        left = Math.Max(0, t.Hull) + shielded.Shield;
        var full = t.MaxHull + shielded.MaxShield;
        return full > 0 ? s * (1 + (Finish - 1) * (1 - Math.Clamp(left / full, 0, 1))) : s;
    }

    /// <summary>The most a target's damage raises its Promise by: a target all but destroyed.</summary>
    const double Finish = 1.6;

    const double Slack = 1 - 1e-12;

    /// <summary>
    /// What an escape pod is worth as a target against a ship of its size (Rescues.cs): unarmed, it
    /// draws the fire of what has nothing better in reach, not of what fights a warship.
    /// </summary>
    const double PodWorth = 0.3;

    /// <summary>
    /// Then, on the Promise: little for a target the shots in flight will destroy anyway; for a
    /// ship, the ship or structure its neighbours fight and the one that fights it, by what its
    /// hull aims at (a part counts as what it belongs to; `current` is what e's target belongs to);
    /// and an edge to the target e already has, so that it does not flicker between two. A hard
    /// AI aims, on big ships whose shield is down, at their guns and engines: aimed at while it
    /// holds, they drew fire the hulls needed (85 % of games won against Normal without them, 76 %
    /// with them all the time, 85 % with them once the shield is down). Its fleet no longer shoots
    /// one ship singled out first: against a hard AI without it, 45 games won and 44 lost of 96;
    /// singling out the ship with the most damage per point of hull, 30 won and 54 lost (2026-11-19).
    /// </summary>
    static double Score(World world, Entity e, Entity t, double s, Entity owner, double left, Pressure p, Entity? current, bool sharp)
    {
        if (sharp && t.Kind == EntityKind.Hardpoint && owner.Kind == EntityKind.Ship && owner.Size == SizeClass.Large && owner.Shield <= 0)
            s *= t.Weapons.Count > 0 || t.Type == Arms.Part ? GunEdge : t.Type == "engine" ? EngineEdge : 1;
        if (p.Incoming.TryGetValue(t.Id, out var coming) && coming >= left) s *= 0.15;
        if (e.Kind == EntityKind.Ship)
        {
            var others = p.Targeted.GetValueOrDefault((e.Side.Id, owner.Id)) - (current == owner ? 1 : 0);
            s *= 1 + 0.3 * Math.Min(others, 3);
            if (owner.Kind == EntityKind.Ship) s *= RoleWorth(e.Cls, owner.Cls);
            if (world.Entities.Get(owner.TargetId) is { } aimed && OwnerOf(world, aimed) == e) s *= 1.25;
        }
        if (e.TargetId == t.Id) s *= 1.15;
        return s;
    }

    const double RoleEdge = 1.5;

    static double RoleWorth(ShipClass cls, ShipClass target) => (cls, target) switch
    {
        (ShipClass.Interceptor, ShipClass.Support or ShipClass.Torpedo or ShipClass.Artillery) => RoleEdge,
        (ShipClass.Fighter, ShipClass.Bomber) => RoleEdge,
        (ShipClass.Scout, ShipClass.Support or ShipClass.Torpedo or ShipClass.Artillery or ShipClass.Jammer) => RoleEdge,
        _ => 1,
    };

    /// <summary>What a hard AI's aim adds to a target: a big ship's gun, its engine.</summary>
    const double GunEdge = 1.5, EngineEdge = 1.25;

    /// <summary>The most Score raises a Promise by, for a ship (neighbours on it, it fighting the ship, it already the target), for the rest, and what a hard AI's aim adds.</summary>
    const double ShipEdge = 1.9 * 1.25 * 1.15, OtherEdge = 1.15, SharpEdge = GunEdge;

    /// <summary>
    /// The foe most worth shooting within `range` of `e` (a pod only within its reach); ties go to the lowest id. Once one is
    /// found, a candidate whose Promise cannot beat it, whatever Score adds, is dropped before
    /// asking who it is allied with, whether it is seen and the rest. `near` is the grid as
    /// targeting found it: the cells holding only e's side, or nothing in range, are not walked.
    /// </summary>
    static Entity? BestHostile(World world, Entity e, double range, SpatialGrid.Bounded near)
    {
        // What e's weapons are made for, worked out once rather than for every candidate.
        Span<double> effect = stackalloc double[4];
        if (e.Kind == EntityKind.Ship) ClassEffects[(int)e.Cls].CopyTo(effect);
        else
        {
            // As Effect does, in one pass over the part's or the structure's weapons, with no list.
            var all = 0.0;
            foreach (var w in e.Weapons)
            {
                var m = w.Def.Multipliers;
                var rate = Rate(w.Def);
                effect[0] += rate * m.Small;
                effect[1] += rate * m.Medium;
                effect[2] += rate * m.Large;
                effect[3] += rate * m.Structure;
                all += rate * (m.Small + m.Medium + m.Large + m.Structure) / 4;
            }
            for (var size = 0; size < 4; size++) effect[size] = all > 0 ? effect[size] / all : 1;
        }
        var sharp = world.Factions.TryGetValue(e.Side, out var f) && f.AI is { } ai && Difficulties[ai.Difficulty].Sharp;
        var edge = (e.Kind == EntityKind.Ship ? ShipEdge : OtherEdge) * (sharp ? SharpEdge : 1)
            * (e.Kind == EntityKind.Ship && e.Cls is (ShipClass.Fighter or ShipClass.Scout or ShipClass.Interceptor) ? RoleEdge : 1);
        Entity? best = null;
        var bestScore = 0.0;
        Pressure? p = null;
        var was = world.Entities.Get(e.TargetId);
        var current = was is not null ? OwnerOf(world, was) : null;
        // Vision.IsVisible for a foe, with what it looks up taken once: whom e's side sees, and
        // which sides are foes (by side id, 1 foe, -1 not, 0 not asked yet).
        var seen = world.Fog ? world.Visible.GetValueOrDefault(e.Side) : null;
        Span<sbyte> foes = stackalloc sbyte[8];
        // Out of guns, it looks for something to ram (Movement.Prey): craft fly over it.
        var rams = e.Guns == 0;
        if (was is not null) Weigh(was, effect, foes);
        foreach (var t in near.Near(e.X, e.Y, range, SpatialGrid.Others(e.Side)))
        {
            if (t != was) Weigh(t, effect, foes);
        }
        return best;

        void Weigh(Entity t, ReadOnlySpan<double> effect, Span<sbyte> foes)
        {
            if (t.Side == e.Side || (rams && t.Size == SizeClass.Small)) return;
            var beat = best is null ? 0 : bestScore / edge * Slack;
            var most = effect[(int)t.Size] * Finish;
            if (most < beat) return;
            var middle = Hypot(e.X - t.X, e.Y - t.Y);
            var d = middle - Math.Max(t.Radius, t.Beam);
            if (t.Beam > 0)
            {
                if (d >= range + 1 || most * (1 - 0.5 * Math.Clamp((d - 1) / range, 0, 1)) < beat) return;
                d = Reach(e, t);
            }
            if (d >= range || (d >= e.Range && t.Pod)) return;
            var s = Promise(world, t, d, range, effect, beat, out var owner, out var left);
            if (best is not null && s < beat) return;
            var side = t.Side.Id;
            var foe = side < foes.Length ? (foes[side] != 0 ? foes[side] > 0 : (foes[side] = Foes(world, e.Side, t.Side) ? (sbyte)1 : (sbyte)-1) > 0)
                : Foes(world, e.Side, t.Side);
            if (!foe || Vision.Cloaked(t) || (world.Fog && seen?.Contains(t.Id) != true)) return;
            s = Score(world, e, t, s, owner, left, p ??= Gather(world), current, sharp);
            if (best is null || s > bestScore || (s == bestScore && t.Id < best.Id))
            {
                bestScore = s;
                best = t;
            }
        }
    }

    /// <summary>
    /// Ships look further than they shoot, so that they move in to engage; aggressive ones further
    /// still, and those holding their place only as far as they shoot.
    /// </summary>
    static double AggroRange(Entity e) => e.Kind != EntityKind.Ship ? e.Range : e.Stance switch
    {
        Stance.Aggressive => Math.Max(e.Range * 2.2, 550),
        Stance.Hold => e.Range,
        _ => Math.Max(e.Range * 1.6, 350),
    };

    /// <summary>Armed entities pick targets; so do ships whose weapons sit on their turrets, to close in.</summary>
    public static void UpdateTargeting(World world, double dt)
    {
        // Nothing moves while targets are picked: the grid's cells are bounded once for the pass, when a first one looks.
        SpatialGrid.Bounded? near = null;
        foreach (var e in world.Entities)
        {
            var seeks = e.Weapons.Count > 0 || (e.Kind == EntityKind.Ship && e.Range > 0);
            if (!seeks || !Operational(e)) continue;
            e.Retarget -= dt;
            if (e.Retarget > 0) continue;
            e.Retarget = RetargetInterval;
            if (Movement.KeepsTarget(world, e)) continue;
            // A passive ship and its turrets pick nothing: they only fire at what they are ordered to attack.
            // Nor does one shelling a spot: its guns are on it (Shell).
            var owner = OwnerOf(world, e);
            e.TargetId = owner.Stance == Stance.Passive || owner.Order?.Type == OrderType.Bombard ? null
                : BestHostile(world, e, AggroRange(e), near ??= world.Grid.Bound())?.Id;
            // Craft fly for their carrier: they go for what it fights (not in the web version).
            if (Movement.CarrierOf(world, e) is { } carrier && Movement.QuarryOf(world, e, carrier) is { } focus) e.TargetId = focus.Id;
            // Taunted: only the bulwark that did it, while it can be seen (not in the web version).
            // The guns on a taunted ship turn with it, those that can reach; a structure's stay on their own.
            var fx = e.Kind == EntityKind.Hardpoint && OwnerOf(world, e) is { Kind: EntityKind.Ship } ship ? ship.Effects : e.Effects;
            if (fx.Taunted > 0 && world.Entities.Get(fx.TauntedBy) is { } taunter && Vision.IsVisible(world, e.Side, taunter)
                && (e.Kind != EntityKind.Hardpoint || Reach(e, taunter) <= e.Range))
                e.TargetId = taunter.Id;
        }
    }

    /// <summary>Race trait, weapons research and damage abilities: for what its guns do, and its hull when it rams (Collisions.Hit).</summary>
    public static double DamageMult(World world, Entity e)
    {
        var m = Factions.Trait(e.Race).Damage * (1 + Techs.WeaponsBonus * ResearchLevel(world, e.Side, TechId.Weapons));
        if (IsActive(world, e, AbilityId.Barrage)) m *= 1.5;
        if (IsActive(world, e, AbilityId.Broadside)) m *= 2;
        // Out of hiding, the first blows hit hard.
        if (IsActive(world, e, AbilityId.Cloak)) m *= 2;
        var owner = OwnerOf(world, e);
        if (owner.Hero is HeroId h) m *= Heroes.Defs[h].Damage;
        // Stations and platforms, and the guns on them, hit harder with fortifications research.
        if (owner.Kind == EntityKind.Structure) m *= 1 + Techs.FortificationBonus * ResearchLevel(world, e.Side, TechId.Fortification);
        if (InCommandAura(world, owner)) m *= 1.15;
        if (ArmSystem.OfWing(owner)) m *= Arms.WingForce;
        // A veteran, and the guns on it, hit harder (Veterans.cs).
        if (owner.Rank > 0) m *= Veterans.DamageMult(owner);
        // A survival boss keeps the strength its class had before Ships.PowerOf (Survival.Ease).
        if (world.Mode.BossIds.Contains(owner.Id)) m /= Ships.PowerOf(owner.Cls);
        return m;
    }

    /// <summary>What an elite's doctrine adds to the damage of what is on it against `t`: a duelist's against small ships, a volleying beam's.</summary>
    static double DoctrineMult(World world, Entity e, Entity t, bool beam)
    {
        var d = OwnerOf(world, e).Doctrine;
        return d == EliteDoctrine.Duelist && t.Size == SizeClass.Small ? EliteDoctrines.DuelistSmall : beam && d == EliteDoctrine.Volleys ? EliteDoctrines.VolleysPace : 1;
    }

    static double Reload(World world, Entity e, WeaponDef w) =>
        // A little jitter keeps identical ships from firing in lockstep.
        w.Cooldown * (0.9 + Rand(world) * 0.2) * (IsActive(world, e, AbilityId.Salvo) ? 1.0 / 3 : 1)
        / (OwnerOf(world, e).Doctrine == EliteDoctrine.Volleys ? EliteDoctrines.VolleysPace : 1);

    /// <summary>After a shot: the next round of the burst, or the reload once the burst is spent.</summary>
    static void Fired(World world, Entity e, WeaponState w)
    {
        OwnerOf(world, e).FiredAt = world.Time;
        if (--w.Shots > 0)
        {
            w.Cooldown = w.Def.BurstGap;
            return;
        }
        w.Shots = w.Def.Burst;
        w.Cooldown = Reload(world, e, w.Def);
    }

    /// <summary>
    /// What it takes to shoot a torpedo or a missile down in flight; the rest cannot be. Two flak
    /// rounds for a torpedo: a lone gun may stop one if it is ready as the torpedo comes in reach. Ten
    /// for a siege shell (the guns that shell a spot): it takes a screen of several ships.
    /// </summary>
    static double Toughness(WeaponDef w) => w.AreaRange > 0 ? 40 : w.Kind switch
    {
        WeaponKind.Torpedo => 8,
        WeaponKind.Missile => 3,
        _ => 0,
    };

    /// <summary>Seconds between the sparks of a beam on its target.</summary>
    const double BeamSpark = 0.25;

    /// <summary>Within this of a torpedo or a missile, a point defense round may hit it, one time in InterceptOdds.</summary>
    const double InterceptRadius = 8, InterceptOdds = 0.5;

    static void Fire(World world, Entity e, WeaponState state, Entity t)
    {
        var w = state.Def;
        // Aim where the target will be when the shot arrives.
        var tvx = Math.Cos(t.Angle) * t.Speed;
        var tvy = Math.Sin(t.Angle) * t.Speed;
        var time = Dist(e, t) / w.ProjectileSpeed;
        var ax = t.X + tvx * time - e.X;
        var ay = t.Y + tvy * time - e.Y;
        var len = Hypot(ax, ay);
        if (len == 0) len = 1;
        // The rounds of a homing burst leave side by side: a swarm rather than a string.
        var lane = w.Burst > 1 && w.Homing ? (state.Shots - (w.Burst + 1) / 2.0) * 5 : 0;
        world.Projectiles.Add(new Projectile
        {
            Id = world.NextId++, Side = e.Side, Kind = w.Kind, From = e.Id,
            X = e.X - ay / len * lane, Y = e.Y + ax / len * lane,
            Vx = ax / len * w.ProjectileSpeed, Vy = ay / len * w.ProjectileSpeed,
            Speed = w.ProjectileSpeed, Damage = w.Damage * DamageMult(world, e) * DoctrineMult(world, e, t, false), Mult = w.Multipliers,
            TargetId = t.Id, Homing = w.Homing, Ttl = w.Range * ReachOf(OwnerOf(world, e)) * 1.3 / w.ProjectileSpeed,
            ShieldMult = w.ShieldMult, HullMult = w.HullMult, Hp = Toughness(w),
        });
    }

    /// <summary>
    /// A shell at a spot on the ground (the Bombard order), at no entity: it flies straight at its
    /// gun's speed to where it lands (Impact) and bursts there (Burst). Point defense may shoot it down.
    /// </summary>
    static void Shell(World world, Entity e, WeaponDef w, double x, double y) =>
        Shell(world, e, w, Impact(world, e.X, e.Y, x, y), w.ProjectileSpeed, 1);

    internal static void Saturate(World world, Entity e, double x, double y, double radius)
    {
        if (e.Weapons.Find(s => s.Def.AreaRange > 0)?.Def is not { } gun) return;
        for (var i = 0; i < Abilities.SaturationShells; i++)
        {
            var r = radius * Math.Sqrt(Rand(world));
            var a = Rand(world) * Math.Tau;
            Shell(world, e, gun, new Point(x + Math.Cos(a) * r, y + Math.Sin(a) * r), gun.ProjectileSpeed * (1 - 0.08 * i), Abilities.SaturationShare);
        }
    }

    internal static int Decoy(World world, Entity e, double radius, bool fire)
    {
        var n = 0;
        foreach (var p in world.Projectiles)
        {
            if (p.Hp <= 0 || p.Ttl <= 0 || Hypot(p.X - e.X, p.Y - e.Y) > radius || !Foes(world, p.Side, e.Side)) continue;
            n++;
            if (!fire) continue;
            p.Ttl = 0;
            world.Events.Add(new Intercepted(p.X, p.Y, e.Side));
        }
        return n;
    }

    static void Shell(World world, Entity e, WeaponDef w, Point at, double speed, double share)
    {
        var (ax, ay) = (at.X - e.X, at.Y - e.Y);
        var len = Hypot(ax, ay);
        world.Projectiles.Add(new Projectile
        {
            Id = world.NextId++, Side = e.Side, Kind = w.Kind, From = e.Id, X = e.X, Y = e.Y,
            Vx = len > 0 ? ax / len * speed : 0, Vy = len > 0 ? ay / len * speed : 0,
            Speed = speed, Damage = w.Damage * share * DamageMult(world, e), Mult = w.Multipliers,
            // Never none: a shell landing at the gun's foot still flies a step, and bursts.
            Ttl = Math.Max(1e-6, len / speed),
            Hp = Toughness(w), Blast = ShellBlast, Gx = at.X, Gy = at.Y,
        });
    }

    /// <summary>
    /// A shell's burst on its spot: every foe whose hull is within its blast takes its damage, by
    /// its size, as an orbital strike's blast takes it (AbilitySystem.Land); its gun learns from it.
    /// </summary>
    static void Burst(World world, Projectile p) => Land(world, new Strike
    {
        Kind = StrikeKind.Shell, Side = p.Side, By = p.From, X = p.Gx, Y = p.Gy, X2 = p.Gx, Y2 = p.Gy, Radius = p.Blast, Damage = p.Damage, Mult = p.Mult,
    });

    /// <summary>
    /// A beam holds on its target while it is in reach (not in the web version): damage every
    /// step, the line for the view, and a spark on the target now and then.
    /// </summary>
    static void HoldBeam(World world, Entity e, WeaponState w, Entity t, double dt)
    {
        var d = w.Def;
        Hurt(world, t, d.Damage * DamageMult(world, e) * DoctrineMult(world, e, t, true) * d.Multipliers.Of(t.Size) * dt, e.Side, d.ShieldMult, d.HullMult, e);
        world.Beams.Add(new BeamLine(e.Id, t.Id, e.Side));
        w.Cooldown -= dt;
        if (w.Cooldown > 0) return;
        w.Cooldown = BeamSpark;
        var owner = OwnerOf(world, t);
        var shieldOf = owner.Kind == EntityKind.Ship ? owner : t;
        // On the near side of the target, where the beam meets it: off its keel, for a long hull.
        var (kx, ky) = Keel(t, e.X, e.Y);
        var len = Math.Max(1, Hypot(e.X - kx, e.Y - ky));
        var (x, y) = (kx + (e.X - kx) / len * t.Girth * 0.7, ky + (e.Y - ky) / len * t.Girth * 0.7);
        world.Events.Add(new Hit(x, y, WeaponKind.Beam, t.Id, t.Side, shieldOf.Shield > 0 ? shieldOf.Id : null));
    }

    /// <summary>The torpedoes and missiles in flight, gathered once a step for point defense.</summary>
    static void GatherThreats(World world)
    {
        var p = world.Pressure;
        if (p.ThreatsAt == world.Time) return;
        p.ThreatsAt = world.Time;
        p.Threats.Clear();
        foreach (var s in world.Projectiles)
        {
            if (s.Hp > 0) p.Threats.Add(s);
        }
    }

    /// <summary>
    /// The torpedo or missile most worth shooting down within `range` of `e`: a foe's, flying at
    /// e's side or an ally's, not yet doomed by the rounds already sent at it, the nearest to what
    /// it flies at. The list is in id order: ties go to the oldest.
    /// </summary>
    static Projectile? Threat(World world, Entity e, double range)
    {
        Projectile? best = null;
        var bestD = double.PositiveInfinity;
        foreach (var p in world.Pressure.Threats)
        {
            if (Math.Abs(p.X - e.X) > range || Math.Abs(p.Y - e.Y) > range) continue;
            if (p.Ttl <= 0 || p.Aimed >= p.Hp || Allies(world, p.Side, e.Side) || Hypot(p.X - e.X, p.Y - e.Y) > range) continue;
            double d;
            // A shell fired at a spot threatens what is about where it lands, within the gun's reach.
            if (p.Blast > 0)
            {
                if (Hypot(p.Gx - e.X, p.Gy - e.Y) > range) continue;
                d = Hypot(p.Gx - p.X, p.Gy - p.Y);
            }
            else
            {
                if (world.Entities.Get(p.TargetId) is not { } t || !Allies(world, t.Side, e.Side)) continue;
                d = Dist(p, t);
            }
            if (d < bestD)
            {
                bestD = d;
                best = p;
            }
        }
        return best;
    }

    /// <summary>A point defense round at a torpedo or a missile, aimed where it will be.</summary>
    static void Intercept(World world, Entity e, WeaponDef w, Projectile prey)
    {
        var damage = w.Damage * DamageMult(world, e);
        prey.Aimed += damage;
        var time = Hypot(prey.X - e.X, prey.Y - e.Y) / w.ProjectileSpeed;
        var ax = prey.X + prey.Vx * time - e.X;
        var ay = prey.Y + prey.Vy * time - e.Y;
        var len = Hypot(ax, ay);
        if (len == 0) len = 1;
        world.Projectiles.Add(new Projectile
        {
            Id = world.NextId++, Side = e.Side, Kind = w.Kind,
            X = e.X, Y = e.Y,
            Vx = ax / len * w.ProjectileSpeed, Vy = ay / len * w.ProjectileSpeed,
            Speed = w.ProjectileSpeed, Damage = damage, Homing = true, Prey = prey, Ttl = w.Range * 1.3 / w.ProjectileSpeed,
        });
    }

    /// <summary>The foe closest to where a pilot aims, among those within `range`.</summary>
    public static Entity? AimedTarget(World world, Entity e, Pilot pilot, double range)
    {
        Entity? best = null;
        var bestD = double.PositiveInfinity;
        foreach (var t in world.Entities)
        {
            if (!Foes(world, e.Side, t.Side) || Reach(e, t) > range || !Vision.IsVisible(world, e.Side, t)) continue;
            var d = Gap(t, pilot.AimX, pilot.AimY);
            if (d < bestD)
            {
                bestD = d;
                best = t;
            }
        }
        return best;
    }

    /// <summary>A hand-flown ship and its turrets only fire while the pilot holds the trigger.</summary>
    static Pilot? PilotOf(World world, Entity e) => e.Pilot ?? world.Entities.Get(e.ParentId)?.Pilot;

    public static void UpdateWeapons(World world, double dt)
    {
        world.Beams.Clear();
        GatherThreats(world);
        foreach (var e in world.Entities)
        {
            if (e.Weapons.Count == 0 || !Operational(e) || IsStunned(world, e)) continue;
            var pilot = PilotOf(world, e);
            var jam = ReachOf(OwnerOf(world, e));
            if (pilot is not null)
            {
                foreach (var w in e.Weapons)
                {
                    if (w.Def.Kind == WeaponKind.Beam)
                    {
                        if (pilot.Firing && AimedTarget(world, e, pilot, w.Def.Range * jam) is { } held) HoldBeam(world, e, w, held, dt);
                        continue;
                    }
                    w.Cooldown -= dt;
                    if (w.Cooldown > 0) continue;
                    var t = pilot.Firing ? AimedTarget(world, e, pilot, w.Def.Range * jam) : null;
                    if (t is null)
                    {
                        w.Cooldown = 0;
                        continue;
                    }
                    Fire(world, e, w, t);
                    Fired(world, e, w);
                }
                continue;
            }
            // A ship's turrets fire at what the ship was ordered to attack, once it is in their reach,
            // rather than at the nearest foe (not in the web version): focus fire, and a flagship under
            // its station's guns can still be singled out. A weapon that barely scratches that target
            // (flak against a big ship) fires at its own instead, and point defense shoots torpedoes
            // and missiles down first.
            var commander = e.Kind == EntityKind.Hardpoint ? OwnerOf(world, e) : e;
            var ordered = commander.Order?.Type == OrderType.Attack ? world.Entities.Get(commander.Order.TargetId) : null;
            // Shelling a spot (the Bombard order): the weapons that can fire at it, once it is within their reach.
            var shelled = commander.Order is { Type: OrderType.Bombard } bombard ? bombard : null;
            var auto = world.Entities.Get(e.TargetId);
            foreach (var w in e.Weapons)
            {
                var beam = w.Def.Kind == WeaponKind.Beam;
                if (!beam)
                {
                    w.Cooldown -= dt;
                    if (w.Cooldown > 0) continue;
                    if (w.Def.PointDefense && Threat(world, e, w.Def.Range * jam) is { } prey)
                    {
                        Intercept(world, e, w.Def, prey);
                        Fired(world, e, w);
                        continue;
                    }
                    if (shelled is not null && w.Def.AreaRange > 0)
                    {
                        if (Hypot(shelled.X - e.X, shelled.Y - e.Y) > w.Def.AreaRange * jam) w.Cooldown = 0;
                        else
                        {
                            Shell(world, e, w.Def, shelled.X, shelled.Y);
                            Fired(world, e, w);
                        }
                        continue;
                    }
                }
                var orderedInReach = ordered is not null && Reach(e, ordered) <= w.Def.Range * jam;
                var t = orderedInReach && w.Def.Multipliers.Of(ordered!.Size) >= 0.5 ? ordered
                    : auto is not null && Reach(e, auto) <= w.Def.Range * jam ? auto
                    : orderedInReach ? ordered : null;
                if (beam)
                {
                    if (t is not null) HoldBeam(world, e, w, t, dt);
                    continue;
                }
                if (t is null)
                {
                    w.Cooldown = 0;
                    continue;
                }
                Fire(world, e, w, t);
                Fired(world, e, w);
            }
        }
    }

    public static void UpdateProjectiles(World world, double dt)
    {
        // Survivors are packed to the front of the same list, in order: no new list every step.
        var all = world.Projectiles;
        var kept = 0;
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            // Shot down by a round that came before it in the list.
            if (p.Ttl <= 0) continue;
            if (p.Prey is not null)
            {
                Chase(world, p, dt);
                if (p.Ttl > 0) all[kept++] = p;
                continue;
            }
            var t = world.Entities.Get(p.TargetId);
            if (p.Homing && t is not null)
            {
                var len = Dist(p, t);
                if (len == 0) len = 1;
                p.Vx = (t.X - p.X) / len * p.Speed;
                p.Vy = (t.Y - p.Y) / len * p.Speed;
            }
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Ttl -= dt;
            // Crashed on the rocks of a belt (Terrain.cs): a spark, as a shot brought down.
            if (world.Terrain.Count > 0 && Terrains.Stops(world, p.Kind, p.X, p.Y))
            {
                world.Events.Add(new Intercepted(p.X, p.Y, p.Side));
                p.Ttl = 0;
                continue;
            }
            // A shell fired at a spot flies to it whatever it passes, and bursts there.
            if (p.Blast > 0)
            {
                if (p.Ttl > 0) all[kept++] = p;
                else Burst(world, p);
                continue;
            }
            if (t is not null && Gap(t, p.X, p.Y) <= 0)
            {
                var owner = OwnerOf(world, t);
                var shieldOf = owner.Kind == EntityKind.Ship ? owner : t;
                int? shieldId = shieldOf.Shield > 0 ? shieldOf.Id : null;
                Hurt(world, t, p.Damage * p.Mult.Of(t.Size), p.Side, p.ShieldMult, p.HullMult, world.Entities.Get(p.From));
                world.Events.Add(new Hit(p.X, p.Y, p.Kind, t.Id, t.Side, shieldId));
                // Landed: point defense rounds still after it give up.
                p.Ttl = 0;
                continue;
            }
            if (p.Ttl > 0) all[kept++] = p;
        }
        all.RemoveRange(kept, all.Count - kept);
    }

    /// <summary>
    /// A point defense round flies at its torpedo or missile and, half the time, hits it: enough
    /// blows bring it down. One that misses, or is spent before reaching it, lets other rounds be
    /// sent at it; one whose prey is gone flies on, harmless, until it is spent.
    /// </summary>
    static void Chase(World world, Projectile p, double dt)
    {
        var prey = p.Prey!;
        if (prey.Ttl <= 0)
        {
            p.Prey = null;
            p.Homing = false;
        }
        else
        {
            var len = Dist(p, prey);
            if (len == 0) len = 1;
            p.Vx = (prey.X - p.X) / len * p.Speed;
            p.Vy = (prey.Y - p.Y) / len * p.Speed;
        }
        p.X += p.Vx * dt;
        p.Y += p.Vy * dt;
        p.Ttl -= dt;
        if (p.Prey is null) return;
        if (Dist(p, prey) <= InterceptRadius)
        {
            prey.Aimed -= p.Damage;
            p.Ttl = 0;
            if (Rand(world) >= InterceptOdds) return;
            prey.Hp -= p.Damage;
            if (prey.Hp > 0) return;
            prey.Ttl = 0;
            world.Events.Add(new Intercepted(prey.X, prey.Y, p.Side));
            return;
        }
        if (p.Ttl <= 0) prey.Aimed -= p.Damage;
    }

    /// <summary>Stations and ships with shield generators lose their shields with the last generator.</summary>
    public static void UpdateShields(World world, double dt)
    {
        foreach (var e in world.Entities)
        {
            // Slower in a nebula (Terrain.cs), faster for a veteran (Veterans.cs).
            var share = Terrains.RepairShare(world, e) * (e.Rank > 0 ? Veterans.RegenMult(e) : 1);
            // Biomechanical hulls mend themselves, but a ship already lost stays lost.
            var regen = Factions.Trait(e.Race).HullRegen;
            if (regen > 0 && e.Kind == EntityKind.Ship && e.Hull > 0) e.Hull = Math.Min(e.MaxHull, e.Hull + e.MaxHull * regen * share * dt);
            // Stunned or jammed, shields stay as they are.
            if (e.MaxShield <= 0 || !Operational(e) || e.Effects.Stunned > 0 || e.Effects.Jammed > 0) continue;
            if (e.ShieldDown > 0)
            {
                e.ShieldDown -= dt;
                continue;
            }
            if (e.ShieldGens == 0)
            {
                e.Shield = 0;
                continue;
            }
            var boost = IsActive(world, e, AbilityId.Overcharge) ? 4 : 1;
            e.Shield = Math.Min(e.MaxShield, e.Shield + e.ShieldRegen * boost * share * dt);
        }
    }

    /// <summary>Support ships repair the most damaged ship or structure of their side or an ally's in range; repair research speeds them up.</summary>
    public static void UpdateRepair(World world, double dt)
    {
        // Repairs move nothing: the grid's cells are bounded once for the pass, when a first one looks.
        SpatialGrid.Bounded? near = null;
        foreach (var e in world.Entities)
        {
            // Repair docks mend every ship of their side and its allies around them.
            var dock = e.Kind == EntityKind.Structure && Operational(e) ? Structures.DockRepair(e) : null;
            if (dock is not null)
            {
                foreach (var t in (near ??= world.Grid.Bound()).Near(e.X, e.Y, dock.Range, AlliesOf(world, e.Side)))
                {
                    if (t.Kind == EntityKind.Ship && t.Hull > 0 && Allies(world, t.Side, e.Side) && Dist(e, t) <= dock.Range)
                        t.Hull = Math.Min(t.MaxHull, t.Hull + dock.Rate * RepairBoost(world, e) * dt);
                }
                continue;
            }
            if (e.Kind != EntityKind.Ship) continue;
            var repair = Ships.Defs[e.Cls].Repair;
            if (repair is null) continue;
            Entity? best = null;
            var bestRatio = 1.0;
            foreach (var t in (near ??= world.Grid.Bound()).Near(e.X, e.Y, repair.Range, AlliesOf(world, e.Side)))
            {
                // What is already lost this step is not brought back.
                var ratio = t.Hull / t.MaxHull;
                if (!(ratio < bestRatio) || t == e || !Operational(t) || t.Hull <= 0 || !Allies(world, t.Side, e.Side)) continue;
                if (Gap(t, e.X, e.Y) <= repair.Range)
                {
                    bestRatio = ratio;
                    best = t;
                }
            }
            if (best is null) continue;
            var before = best.Hull;
            best.Hull = Math.Min(best.MaxHull, best.Hull + repair.Rate * RepairBoost(world, e) * MendMult(e) * dt);
            Veterans.Mended(world, e, best.Hull - before);
        }
    }

    /// <summary>The bits (SpatialGrid.SideBit) of `side` and of its allies, and the one the sides past the 31st share.</summary>
    static int AlliesOf(World world, Side side)
    {
        var mask = SpatialGrid.SideBit(side) | 1 << 31;
        foreach (var other in world.Factions.Keys)
        {
            if (Allies(world, other, side)) mask |= SpatialGrid.SideBit(other);
        }
        return mask;
    }

    static double RepairBoost(World world, Entity e) => 1 + Techs.RepairBonus * ResearchLevel(world, e.Side, TechId.Repair);

    /// <summary>A mechanic support's repairs go faster (EliteDoctrines.cs).</summary>
    internal static double MendMult(Entity e) => e.Doctrine == EliteDoctrine.Mechanics ? EliteDoctrines.MechanicsRepair : 1;
}
