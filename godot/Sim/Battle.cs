// A space battle fought over a planet of the galaxy map: built from fleets and planet
// defenses, run by the tactical simulation, and read back as survivors. Port of
// src/sim/battle.ts.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

/// <summary>Ships by class; a missing class counts as none.</summary>
public sealed class ShipCounts : Dictionary<ShipClass, int>
{
    public ShipCounts() { }
    public ShipCounts(IDictionary<ShipClass, int> from) : base(from) { }

    public int Of(ShipClass c) => TryGetValue(c, out var n) ? n : 0;
    public void Increase(ShipClass c, int n = 1) => this[c] = Of(c) + n;
    public ShipCounts Clone() => new(this);
}

public sealed record PlanetDefense
{
    /// <summary>Station level, 0 without a station.</summary>
    public int Station { get; set; }
    public int Platforms { get; set; }
    public int Mines { get; set; }
    public int RepairDock { get; set; }
    public int IonCannon { get; set; }
    public int Landmark { get; set; }
    /// <summary>Level of the platforms, 1 to 3.</summary>
    public int PlatformTier { get; set; } = 1;

    public static PlanetDefense None => new();
}

public sealed class BattleSide
{
    public Side Side;
    /// <summary>Null: the race whose own side it is (see Side).</summary>
    public Faction? Race;
    /// <summary>Null: the side's default color.</summary>
    public uint? Color;
    public ShipCounts Ships = [];
    /// <summary>The veterans among them (Veterans.cs): they come in with their rank, the best placed first.</summary>
    public RankCounts Ranks = [];
    public List<HeroId> Heroes = [];
    public ResearchLevels? Research;
    /// <summary>The hull the ancient alloys add to every ship of the side, as a share (Galaxies.HullBonusOf); none by default.</summary>
    public double HullBonus;
    /// <summary>Share of their hull the ships come in with, after earlier battles; heroes come in whole.</summary>
    public double Condition = 1;
    /// <summary>The campaign AI's personality, which its battle AI plays by (Battle.UpdateBattleAI); Balanced for a player.</summary>
    public Personality Personality;
}

/// <summary>The attacker took the planet, the defender held it, or the attacker fell back.</summary>
public enum BattleResult { Attacker, Defender, Retreat }

/// <summary>How a battle looks likely to end for one side (Battle.Outlook).</summary>
public enum BattleOutlook { CertainDefeat, Unfavorable, Even, Favorable, CertainVictory }

public static class Battle
{
    public const double Width = 4000;
    public const double Height = 2600;

    /// <summary>
    /// Seconds without a single hit after which a planet battle ends with the attacker falling
    /// back: ships that cannot hurt what is left would otherwise circle forever.
    /// </summary>
    public const double Stalemate = 240;

    public static int CountShips(ShipCounts ships) => Data.Ships.All.Sum(ships.Of);

    /// <summary>
    /// A rough measure of fighting strength, in credits: the price of the ships times their power (Ships.Weight), since a class made
    /// stronger at the same price is worth that much more in a fight. A hero is weighed with the power of the class it flies.
    /// </summary>
    public static double FleetValue(ShipCounts ships, IEnumerable<HeroId>? heroes = null) =>
        Data.Ships.All.Sum(c => ships.Of(c) * Data.Ships.Weight(c))
        + (heroes ?? []).Sum(h => Data.Heroes.Defs[h].Cost * Data.Ships.PowerOf(Data.Heroes.Defs[h].Base));

    /// <summary>
    /// All of a side's ships round (x, y), facing `angle`, as its fleets left the galaxy: what is
    /// on the planet fights (the empire's fleet cap, on the map, bounds what a side may own; see
    /// GalaxyFleetCap.cs). No more of a class than a snapshot reads (Reserves.MaxReserve), whatever
    /// the fleets of a forged save add up to; none below zero.
    /// </summary>
    internal static void PlaceShips(World world, BattleSide side, double x, double y, double angle)
    {
        var list = side.Heroes.Select(h => new ReserveShip(Data.Heroes.Defs[h].Base, h))
            .Concat(Data.Ships.All.SelectMany(c => Enumerable.Repeat(new ReserveShip(c), Math.Clamp(side.Ships.Of(c), 0, Reserves.MaxReserve))))
            // Heavy ships in the middle, as for a move order.
            .OrderByDescending(k => Data.Ships.Defs[k.Cls].Radius).ToList();
        var offsets = Movement.FormationOffsets(list.Count, 90).OrderBy(p => Hypot(p.X, p.Y)).ToList();
        var placed = new ShipCounts();
        for (var i = 0; i < list.Count; i++)
        {
            var (px, py) = (x + offsets[i].X, y + offsets[i].Y);
            if (list[i].Hero is HeroId hero)
            {
                SpawnHero(world, side.Side, hero, px, py, angle);
                continue;
            }
            var s = SpawnShip(world, side.Side, list[i].Cls, px, py, angle);
            Enlist(world, s, side.Ranks.RankOf(s.Cls, placed.Of(s.Cls)), side.Condition);
            placed.Increase(s.Cls);
        }
    }

    /// <summary>A campaign ship comes into battle as its fleet left it: its veteran rank, and its hull (its parts too) worn to `condition`.</summary>
    internal static void Enlist(World world, Entity ship, int rank, double condition)
    {
        Veterans.Promote(world, ship, rank, news: false);
        var c = Math.Max(0.05, condition);
        foreach (var part in ChildrenOf(world, ship.Id).Prepend(ship)) part.Hull = part.MaxHull * c;
    }

    /// <summary>
    /// Defender on the left around its station, attacker arriving from the right. Both sides
    /// bring their research, and the AI handles their ship abilities unless told otherwise.
    /// Every ship on the planet fights: there is no cap on what a battle engages (the empire's cap
    /// on the galaxy map bounds both fleets already).
    /// </summary>
    public static World CreatePlanetBattle(BattleSide attacker, BattleSide defender, PlanetDefense defense, int seed = 1, bool nebula = false)
    {
        var w = CreateWorld(Width, Height, seed);
        w.Fog = true;
        foreach (var side in new[] { defender, attacker })
        {
            var f = AddSide(w, side.Side, side.Race ?? (Faction)side.Side.Id, 0, color: side.Color);
            f.AutoAbilities = true;
            f.Personality = side.Personality;
            if (side.Research is not null) f.Research = side.Research.Clone();
            f.HullBonus = side.HullBonus;
        }
        var home = new Point(800, Height / 2);
        Scenario.ScatterFields(w, 5 + (int)Math.Floor(Rand(w) * 4), [home, new Point(Width - 500, home.Y)], 380);
        if (defense.Station > 0) SpawnStation(w, defender.Side, home.X, home.Y, defense.Station);
        var fields = w.Fields.OrderBy(a => Dist(a, home)).Take(defense.Mines).ToList();
        foreach (var field in fields)
        {
            var mine = SpawnStructure(w, defender.Side, BuildableType.Mine, field.X, field.Y);
            mine.FieldId = field.Id;
            field.MineId = mine.Id;
        }
        for (var i = 0; i < defense.Platforms; i++)
        {
            var a = (i - (defense.Platforms - 1) / 2.0) * 0.5;
            var platform = SpawnStructure(w, defender.Side, BuildableType.Platform, home.X + Math.Cos(a) * 420, home.Y + Math.Sin(a) * 420);
            for (var t = 1; t < defense.PlatformTier; t++) Structures.ApplyTier(w, platform);
        }
        if (defense.RepairDock > 0) SpawnStructure(w, defender.Side, BuildableType.RepairDock, home.X - 260, home.Y + 260);
        if (defense.IonCannon > 0) SpawnStructure(w, defender.Side, BuildableType.IonCannon, home.X - 260, home.Y - 260);
        if (defense.Landmark > 0 && Factions.Trait(RaceOf(w, defender.Side)).Building is BuildableType own) SpawnStructure(w, defender.Side, own, home.X + (own == BuildableType.Wall ? 540 : 240), home.Y + (own == BuildableType.Wall ? 0 : -260));
        PlaceShips(w, defender, home.X + 550, home.Y, 0);
        PlaceShips(w, attacker, Width - 500, home.Y, Math.PI);
        if (nebula) Terrains.PlanetNebula(w, home, new Point(Width - 500, home.Y));
        return w;
    }

    /// <summary>
    /// The defender holds while it keeps a station or a ship; the attacker while it keeps a ship (pods are none).
    /// A ship still in its side's reserve or in hyperspace counts: it may yet come in. Returns
    /// null while both sides still stand.
    /// </summary>
    public static BattleResult? Outcome(World world, Side attacker, Side defender)
    {
        var att = false;
        var def = StationOf(world, defender) is not null;
        foreach (var e in world.Entities)
        {
            // A side left with nothing but escape pods is beaten.
            if (e.Kind != EntityKind.Ship || e.Pod) continue;
            if (e.Side == attacker) att = true;
            else if (e.Side == defender) def = true;
        }
        if (!att && !Waits(world, attacker)) return BattleResult.Defender;
        if (!def && !Waits(world, defender)) return BattleResult.Attacker;
        if (world.Time - world.LastDamage > Stalemate) return BattleResult.Retreat;
        return null;
    }

    /// <summary>Whether a side has ships in its reserve or in hyperspace.</summary>
    static bool Waits(World world, Side side) =>
        (world.Factions.TryGetValue(side, out var f) && f.Reserve.Count > 0) || world.Jumps.Exists(j => j.Side == side);

    /// <summary>
    /// Ships that can go back to the galaxy map: hangar craft stay behind, heroes are counted apart.
    /// Those still in the reserve or in hyperspace go back as they came.
    /// </summary>
    public static ShipCounts Survivors(World world, Side side)
    {
        var out_ = new ShipCounts();
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Side != side || e.Hero is not null || e.Launched) continue;
            if (!Data.Ships.Defs[e.Cls].FromHangar) out_.Increase(e.Cls);
        }
        foreach (var s in Reserves.Pending(world, side)) if (s.Hero is null) out_.Increase(s.Cls);
        return out_;
    }

    /// <summary>
    /// Share of their hull the surviving ships keep, 1 when none survive. Those that never came in
    /// keep what they came with (FactionState.ReserveCondition), weighed by their hull.
    /// </summary>
    public static double SurvivorCondition(World world, Side side)
    {
        double hull = 0, max = 0;
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Side != side || e.Hero is not null || e.Launched || e.Pod) continue;
            hull += Math.Max(0, e.Hull);
            max += e.MaxHull;
        }
        double waiting = 0;
        foreach (var s in Reserves.Pending(world, side)) if (s.Hero is null) waiting += Data.Ships.Defs[s.Cls].Hull;
        if (waiting > 0 && world.Factions.TryGetValue(side, out var f))
        {
            waiting *= HullMult(world, side);
            hull += waiting * f.ReserveCondition;
            max += waiting;
        }
        return max > 0 ? hull / max : 1;
    }

    /// <summary>The heroes of a side still in the battle: on the field, in its reserve or in hyperspace.</summary>
    public static List<HeroId> HeroSurvivors(World world, Side side)
    {
        var out_ = new List<HeroId>();
        foreach (var e in world.Entities) if (e.Hero is HeroId h && e.Side == side) out_.Add(h);
        foreach (var s in Reserves.Pending(world, side)) if (s.Hero is HeroId h) out_.Add(h);
        return out_;
    }

    public static PlanetDefense DefenseLeft(World world, Side side)
    {
        var left = new PlanetDefense { Station = StationOf(world, side)?.Level ?? 0 };
        foreach (var e in world.Entities)
        {
            if (e.Side != side || e.Kind != EntityKind.Structure) continue;
            if (e.Type == "platform")
            {
                left.Platforms++;
                left.PlatformTier = Math.Max(left.PlatformTier, e.Level);
            }
            if (e.Type == "mine") left.Mines++;
            if (e.Type == "repairDock") left.RepairDock++;
            if (e.Type == "ionCannon") left.IonCannon++;
            if (e.Type is "wall" or "spire" or "relay") left.Landmark = 1;
        }
        return left;
    }

    /// <summary>
    /// What a side opposes to `foe` in a fight to the end, by Lanchester's square law: the damage it
    /// keeps up against what the foe is made of, times the hull and shields that stand in the way.
    /// As Outcome judges a battle, mines and docks neither fight nor have to fall, and do not count.
    /// What stands still counts for less (FixedHull, FixedRate): a fleet fights it last, out of reach
    /// of most of it. Measured against the automatic resolution in OutlookTests. The ships still in
    /// a reserve or in hyperspace count as they will come in (Pending), veterans with their rank.
    /// </summary>
    public static double Power(World world, Side side, Side foe)
    {
        var (scratch, times) = Pending(world, side, foe);
        double hull = 0, foeTotal = 0;
        var foeBySize = new Dictionary<SizeClass, double>();
        void Weigh(World w, Entity e, int n)
        {
            if (!Stands(e) || (e.Side != side && e.Side != foe)) return;
            var body = (e.Hull + e.Shield) * n;
            if (e.Side == side) hull += body * (Moves(w, e) ? 1 : FixedHull);
            else
            {
                foeBySize[e.Size] = foeBySize.GetValueOrDefault(e.Size) + body;
                foeTotal += body;
            }
        }
        foreach (var e in world.Entities) Weigh(world, e, 1);
        if (scratch is not null) foreach (var e in scratch.Entities) Weigh(scratch, e, times[e.ParentId ?? e.Id]);
        double Against(WeaponDef w)
        {
            if (foeTotal <= 0) return Combat.Rate(w);
            double hit = 0;
            foreach (var (size, body) in foeBySize) hit += body / foeTotal * w.Multipliers.Of(size);
            return Combat.Rate(w) * hit;
        }
        // A ship made to ram has its hull for a weapon, which never catches craft.
        double Charge() => RamRate * (foeTotal <= 0 ? 1 : foeBySize.Sum(kv => kv.Value / foeTotal * (kv.Key == SizeClass.Structure ? RamFixed : Combat.RamEffect(kv.Key))));
        double rate = 0;
        void Fire(World w, Entity e, int n)
        {
            if (e.Side != side || e.Launched) return;
            var mult = Combat.DamageMult(w, e) * (Moves(w, e) ? 1 : FixedRate) * n;
            foreach (var weapon in e.Weapons) rate += Against(weapon.Def) * mult;
            if (e.Kind == EntityKind.Ship && Data.Ships.Defs[e.Cls].Prow > 0) rate += Charge() * mult;
            if (e.Hangar is not { } hangar) return;
            // A hangar keeps its craft up to its cap: the average of what it launches, that many times.
            rate += hangar.Def.Squadrons.Average(q => Data.Ships.Defs[q.Cls].Weapons.Sum(Against)) * hangar.Def.Cap * mult;
        }
        foreach (var e in world.Entities) Fire(world, e, 1);
        if (scratch is not null) foreach (var e in scratch.Entities) Fire(scratch, e, times[e.ParentId ?? e.Id]);
        return rate * hull;
    }

    /// <summary>
    /// The ships of `side` and `foe` not on the field yet, each kind and rank once, as it will come
    /// in (its side's race, research, veterans and wear), in a world of their own; with, by the id
    /// of each, how many of its kind and rank wait. No world when none waits.
    /// </summary>
    static (World? Scratch, Dictionary<int, int> Times) Pending(World world, Side side, Side foe)
    {
        var times = new Dictionary<int, int>();
        World? scratch = null;
        var kinds = new Dictionary<(Side, ReserveShip, int Rank), int>();
        foreach (var s in new[] { side, foe })
        {
            // A campaign fleet's veterans wait with the others, the best of each class first, as they come in (Reserves.Update).
            var ranks = world.Factions.TryGetValue(s, out var owner) ? owner.ReserveRanks : null;
            var counted = new ShipCounts();
            foreach (var r in Reserves.Pending(world, s))
            {
                var rank = r.Hero is null && ranks is not null ? ranks.RankOf(r.Cls, counted.Of(r.Cls)) : 0;
                if (r.Hero is null) counted.Increase(r.Cls);
                kinds[(s, r, rank)] = kinds.GetValueOrDefault((s, r, rank)) + 1;
            }
        }
        foreach (var ((s, r, rank), n) in kinds)
        {
            if (!world.Factions.TryGetValue(s, out var f)) continue;
            if (scratch is null) scratch = CreateWorld(world.Width, world.Height);
            if (!scratch.Factions.ContainsKey(s)) AddSide(scratch, s, f.Race, 0, f.Team, f.Color).Research = f.Research.Clone();
            scratch.Factions[s].HullBonus = f.HullBonus;
            var e = r.Hero is HeroId hero ? SpawnHero(scratch, s, hero, 0, 0) : SpawnShip(scratch, s, r.Cls, 0, 0);
            if (r.Hero is null) Enlist(scratch, e, rank, f.ReserveCondition);
            times[e.Id] = n;
        }
        return (scratch, times);
    }

    /// <summary>Whether fire must go through it: a ship (not a pod), the station, or what carries guns.</summary>
    static bool Stands(Entity e) => e.Kind == EntityKind.Ship ? !e.Pod : e.Type == "station" || e.Weapons.Count > 0;

    /// <summary>A ship or a part of one, against a station, a platform and their parts.</summary>
    static bool Moves(World world, Entity e) =>
        e.Kind == EntityKind.Ship || (e.Kind == EntityKind.Hardpoint && world.Entities.Get(e.ParentId)?.Kind == EntityKind.Ship);

    /// <summary>What a structure's hull and guns count for against a ship's, fitted on 2 211 battles (OutlookTests).</summary>
    const double FixedHull = 0.3, FixedRate = 0.5;

    /// <summary>
    /// What the blows of a ship made to ram come to a second on a hull its own size (Combat.RamEffect), its
    /// approach included; and the share of it against structures. Fitted on 800 battles settled on their own.
    /// </summary>
    const double RamRate = 15, RamFixed = 0.2;

    /// <summary>
    /// The attacker's power over the defender's from which a battle looks unfavorable to it, even,
    /// favorable, almost won; under Doomed, almost lost. At equal power a defender wins more often
    /// than not. Measured against the automatic resolution in OutlookTests.
    /// </summary>
    const double Doomed = 0.25, Unfavorable = 2.0 / 3, Favorable = 2, Crushing = 6;

    /// <summary>A battle in words for its attacker, from each side's Power; sides that cannot hurt each other are even.</summary>
    public static BattleOutlook Outlook(double attacker, double defender)
    {
        if (attacker <= 0 && defender <= 0) return BattleOutlook.Even;
        var edge = defender > 0 ? attacker / defender : double.PositiveInfinity;
        return edge >= Crushing ? BattleOutlook.CertainVictory
            : edge >= Favorable ? BattleOutlook.Favorable
            : edge >= Unfavorable ? BattleOutlook.Even
            : edge >= Doomed ? BattleOutlook.Unfavorable
            : BattleOutlook.CertainDefeat;
    }

    /// <summary>
    /// Once per second, each side calls in its reserve (a battle saved before every ship fought may
    /// hold one), and its idle warships attack-move towards the nearest foe they can see; seeing none, towards a
    /// foe's station, or else to scout the middle.
    /// </summary>
    public static void UpdateBattleAI(World world, IEnumerable<Side> sides, double dt)
    {
        if (Math.Floor(world.Time) == Math.Floor(world.Time - dt)) return;
        foreach (var side in sides)
        {
            Reserves.CallAll(world, side);
            var idle = new List<Entity>();
            // Its elites take their doctrine, those promoted or brought back from the campaign since the last second.
            var personality = world.Factions.TryGetValue(side, out var f) ? f.AI?.Personality ?? f.Personality : Personality.Balanced;
            foreach (var e in world.Entities)
            {
                if (e.Kind != EntityKind.Ship || e.Side != side) continue;
                if (e.Rank == Veterans.MaxRank && e.Doctrine == EliteDoctrine.None) Veterans.AiDoctrine(world, e, personality);
                // A pod makes for its haven by itself (Rescues.Update).
                if (e.Order is null && !e.Launched && !e.Pod) idle.Add(e);
            }
            if (idle.Count == 0) continue;
            var c = new Point(idle.Sum(e => e.X) / idle.Count, idle.Sum(e => e.Y) / idle.Count);
            IPoint? target = null;
            foreach (var e in world.Entities)
            {
                if (Foes(world, side, e.Side) && !e.Pod && Vision.IsVisible(world, side, e) && (target is null || Dist(e, c) < Dist(target, c))) target = e;
            }
            if (target is null)
            {
                var station = world.Factions.Keys.Where(f => Foes(world, side, f)).Select(f => StationOf(world, f)).FirstOrDefault(s => s is not null);
                var center = new Point(world.Width / 2, world.Height / 2);
                target = station ?? (StationOf(world, side) is not null || Dist(c, center) < 200 ? null : (IPoint)center);
            }
            if (target is not null) Movement.IssueMove(world, idle.Select(e => e.Id), target.X, target.Y, true);
        }
    }
}
