// Construction, hangars, economy, production, research and placement. Port of
// src/sim/structures.ts.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public enum BuildArea { Station, Outpost, Mine }

/// <summary>A disc on the map: a build area, and what it is around.</summary>
public readonly record struct Circle(double X, double Y, double R, BuildArea Area = BuildArea.Station) : IPoint;

/// <summary>Whether a structure may go there, and where it goes: mines snap onto their field.</summary>
public readonly record struct Placement(bool Ok, string Reason, double X, double Y);

public enum QueueSide { Units, Buildings }

public static class Structures
{
    public static void UpdateConstruction(World world, double dt)
    {
        foreach (var e in world.Entities)
        {
            if (e.Build >= 1) continue;
            var step = dt / e.BuildTime;
            e.Build = Math.Min(1, e.Build + step);
            e.Hull = Math.Min(e.MaxHull, e.Hull + e.MaxHull * 0.9 * step);
            if (e.Build >= 1) world.Events.Add(new Built(e.Id));
        }
    }

    static void Launch(World world, Entity hangar, ShipClass cls, int count)
    {
        // Launched craft hold position away from the station center.
        var parent = world.Entities.Get(hangar.ParentId);
        var from = parent ?? hangar;
        var a = parent is not null ? Math.Atan2(hangar.Y - parent.Y, hangar.X - parent.X) : Rand(world) * Math.PI * 2;
        var gx = hangar.X + Math.Cos(a) * 140;
        var gy = hangar.Y + Math.Sin(a) * 140;
        for (var i = 0; i < count; i++)
        {
            var s = SpawnShip(world, hangar.Side, cls, hangar.X, hangar.Y, Math.Atan2(hangar.Y - from.Y, hangar.X - from.X));
            // They keep that place beside what launched them, and follow it if it moves.
            Movement.Assign(s, from, gx + (i - (count - 1) / 2.0) * 24, gy);
            s.Launched = true;
            // An escort carrier's craft are tougher (EliteDoctrines.cs).
            if (parent?.Doctrine == EliteDoctrine.Escort) s.Hull = s.MaxHull *= EliteDoctrines.EscortHull;
            hangar.Hangar!.Launched.Add(s.Id);
        }
    }

    /// <summary>Hangar research: two more craft per level, launches 15 % faster per level.</summary>
    static (int Cap, double Interval) HangarLimits(World world, Entity e)
    {
        var lvl = ResearchLevel(world, e.Side, TechId.Hangars);
        var h = e.Hangar!.Def;
        return (h.Cap + 2 * lvl, h.Interval * (1 - 0.15 * lvl));
    }

    /// <summary>Hangars launch squadrons in turn, up to their cap of living craft.</summary>
    public static void UpdateHangars(World world, double dt)
    {
        foreach (var e in world.Entities)
        {
            var h = e.Hangar;
            if (h is null || e.Build < 1) continue;
            // Lost craft leave the count; in place, without a closure for every hangar every step.
            var n = 0;
            for (var i = 0; i < h.Launched.Count; i++)
            {
                if (world.Entities.Has(h.Launched[i])) h.Launched[n++] = h.Launched[i];
            }
            h.Launched.RemoveRange(n, h.Launched.Count - n);
            // A carrier's catapults: three times the pace (not in the web version).
            h.Timer -= dt * (AbilitySystem.IsActive(world, e, AbilityId.Launch) ? 3 : 1)
                * (AbilitySystem.OwnerOf(world, e).Doctrine == EliteDoctrine.FlightDeck ? EliteDoctrines.FlightDeckPace : 1);
            if (h.Timer > 0) continue;
            var sq = h.Def.Squadrons[h.Next % h.Def.Squadrons.Count];
            var limits = HangarLimits(world, e);
            if (h.Launched.Count + sq.Size > limits.Cap) continue;
            h.Timer = limits.Interval;
            h.Next++;
            Launch(world, e, sq.Cls, sq.Size);
        }
    }

    /// <summary>The AI's difficulty scales its income.</summary>
    static double IncomeMult(FactionState f) => f.AI is not null ? Difficulties[f.AI.Difficulty].BattleIncome : 1;

    static void Earn(FactionState f, double amount)
    {
        f.Credits += amount;
        f.Stats.Earned += amount;
    }

    /// <summary>A side's station doctrine: none before it picks one, at station level 3 or more.</summary>
    public static StationDoctrine DoctrineOf(World world, Side side) => world.Factions.TryGetValue(side, out var f) ? f.Doctrine : StationDoctrine.None;

    /// <summary>What the station brings in a second at a level, before traits: a trading post's more.</summary>
    public static double StationIncomeAt(FactionState f, int level) =>
        Station.Levels[level - 1].Income + (f.Doctrine == StationDoctrine.Trade ? StationDoctrines.TradeIncome : 0);

    static double StationIncome(FactionState f, Entity station) => StationIncomeAt(f, station.Level);

    /// <summary>The station's shield and its regeneration at a level, for a side: research, and a fortress's more.</summary>
    public static (double Shield, double Regen) StationShieldAt(World world, Side side, int level)
    {
        var lvl = Station.Levels[level - 1];
        var mult = ShieldMult(world, side);
        var fortress = DoctrineOf(world, side) == StationDoctrine.Fortress;
        return (lvl.Shield * mult * (fortress ? StationDoctrines.FortressShield : 1), lvl.ShieldRegen * mult * (fortress ? StationDoctrines.FortressRegen : 1));
    }

    /// <summary>What a working mine brings in a second, with mining research, before traits: a trading post's more.</summary>
    static double MineIncome(FactionState f, Entity e) =>
        e.Income * (1 + Techs.MiningBonus * f.Research[TechId.Mining]) * (f.Doctrine == StationDoctrine.Trade ? StationDoctrines.TradeMines : 1);

    /// <summary>Credits per second a side earns now: its station and its working mines.</summary>
    public static double IncomeRate(World world, Side side)
    {
        if (!Modes.HasEconomy(world.Mode.Kind) || !world.Factions.TryGetValue(side, out var f)) return 0;
        var rate = StationOf(world, side) is { } station ? StationIncome(f, station) : 0;
        foreach (var e in world.Entities)
        {
            if (e.Side == side && e.Income > 0 && e.Build >= 1) rate += MineIncome(f, e);
        }
        return rate * IncomeMult(f);
    }

    public static void UpdateEconomy(World world, double dt)
    {
        if (!Modes.HasEconomy(world.Mode.Kind)) return;
        foreach (var f in world.Factions.Values)
        {
            var station = StationOf(world, f.Id);
            // Each station level brings in a little more.
            if (station is not null) Earn(f, StationIncome(f, station) * IncomeMult(f) * dt);
        }
        foreach (var e in world.Entities)
        {
            if (e.Income > 0 && e.Build >= 1 && world.Factions.TryGetValue(e.Side, out var f)) Earn(f, MineIncome(f, e) * IncomeMult(f) * dt);
        }
    }

    static void ApplyUpgrade(World world, Entity station)
    {
        var next = Station.Levels[station.Level];
        station.Level++;
        var hull = next.Hull * HullMult(world, station.Side);
        station.Hull += hull - station.MaxHull;
        station.MaxHull = hull;
        SetStationShield(world, station);
        AddHardpoints(world, station, next.Hardpoints);
        if (station.Level >= Station.SiegeLevel) GrantSiegeShield(station);
    }

    /// <summary>The station's shield and its regeneration at its level: research, and a fortress's more.</summary>
    static void SetStationShield(World world, Entity station) =>
        (station.MaxShield, station.ShieldRegen) = StationShieldAt(world, station.Side, station.Level);

    /// <summary>The citadel's siege shield (station level 5), ready at once.</summary>
    internal static void GrantSiegeShield(Entity station)
    {
        if (!station.Abilities.Exists(a => a.Id == Station.SiegeAbility)) station.Abilities.Add(new AbilityState(Station.SiegeAbility));
    }

    /// <summary>Whether a side may pick this doctrine now: once, with its station at level 3 or more.</summary>
    public static Result CanChooseDoctrine(World world, Side side, StationDoctrine doctrine)
    {
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        if (!StationDoctrines.Defs.ContainsKey(doctrine)) return Result.Fail("Doctrine inconnue");
        if (f.Doctrine != StationDoctrine.None) return Result.Fail("Doctrine déjà choisie");
        if (station.Level < StationDoctrines.MinStationLevel) return Result.Fail($"Station niveau {StationDoctrines.MinStationLevel} requise");
        return Result.OK;
    }

    /// <summary>
    /// The station takes its doctrine for the battle: its part goes on (Station.DoctrineSlot), and a
    /// fortress's shield and guns grow at once.
    /// </summary>
    public static Result ChooseDoctrine(World world, Side side, StationDoctrine doctrine)
    {
        var r = CanChooseDoctrine(world, side, doctrine);
        if (!r.Ok) return r;
        var station = StationOf(world, side)!;
        world.Factions[side].Doctrine = doctrine;
        AddHardpoints(world, station, [Station.DoctrineSlot with { Role = StationDoctrines.Defs[doctrine].Role }]);
        if (doctrine != StationDoctrine.Fortress) return Result.OK;
        var shield = station.MaxShield;
        SetStationShield(world, station);
        station.Shield *= shield > 0 ? station.MaxShield / shield : 1;
        foreach (var part in world.Entities)
        {
            if (part.ParentId == station.Id) ArmStationPart(world, part);
        }
        return Result.OK;
    }

    /// <summary>A station part's guns: a fortress's reach farther. Called as each part is made, and once on the doctrine's choice.</summary>
    internal static void ArmStationPart(World world, Entity part)
    {
        if (part.Weapons.Count == 0 || world.Entities.Get(part.ParentId) is not { Type: "station" } station || DoctrineOf(world, station.Side) != StationDoctrine.Fortress) return;
        var role = Enum.TryParse<HardpointRole>(part.Type, true, out var r) ? r : HardpointRole.Turret;
        var weapons = Hardpoints.Defs[role].Weapons.Select(w => w with { Range = w.Range * StationDoctrines.FortressRange }).ToList();
        part.Weapons = Armed(weapons);
        part.Range = Weapons.MaxRange(weapons) * Factions.Trait(part.Race).Range;
    }

    /// <summary>What a building costs the side: a fortress's platforms less.</summary>
    public static double BuildCost(World world, Side side, BuildableType type) =>
        Js.Round(Buildables.Defs[type].Cost * (type == BuildableType.Platform && DoctrineOf(world, side) == StationDoctrine.Fortress ? StationDoctrines.FortressPlatformCost : 1));

    /// <summary>What a building's next level costs the side: a fortress's platforms less.</summary>
    public static double TierCost(World world, Entity e, TierDef tier) =>
        Js.Round(tier.Cost * (e.Type == "platform" && DoctrineOf(world, e.Side) == StationDoctrine.Fortress ? StationDoctrines.FortressPlatformCost : 1));

    /// <summary>What a ship costs the side: its race's price, an arsenal's large hulls less.</summary>
    public static double ShipCost(World world, Side side, ShipClass cls)
    {
        if (!world.Factions.TryGetValue(side, out var f)) return Ships.Defs[cls].Cost;
        var cost = Ships.Cost(cls, f.Race);
        return f.Doctrine == StationDoctrine.Arsenal && Ships.Defs[cls].Size == SizeClass.Large ? Js.Round(cost * StationDoctrines.ArsenalLargeCost) : cost;
    }

    /// <summary>
    /// Ships come one after the other (paused while the shipyard is down); building works, the
    /// station's upgrade and the levels of platforms and outposts, all go on at once, one per
    /// building (not in the web version, where they queued too).
    /// </summary>
    public static void UpdateProduction(World world, double dt)
    {
        foreach (var f in world.Factions.Values)
        {
            var station = StationOf(world, f.Id);
            if (station is null) continue;
            for (var i = 0; i < f.BuildQueue.Count; i++)
            {
                var work = f.BuildQueue[i];
                // A building lost meanwhile takes its work with it.
                var target = work.Kind == QueueKind.Tier ? world.Entities.Get(work.TargetId) : null;
                if (work.Kind == QueueKind.Tier && target is null)
                {
                    f.BuildQueue.RemoveAt(i--);
                    continue;
                }
                if ((work.Remaining -= dt) > 0) continue;
                f.BuildQueue.RemoveAt(i--);
                if (work.Kind == QueueKind.Upgrade) ApplyUpgrade(world, station);
                else ApplyTier(world, target!);
            }
            if (f.HeroCooldowns.Count > 0)
            {
                foreach (var id in f.HeroCooldowns.Keys.ToList()) f.HeroCooldowns[id] = Math.Max(0, f.HeroCooldowns[id] - dt);
            }
            // Classes in a loop go back in the queue once none of them is waiting; short of credits, they wait.
            foreach (var cls in f.Repeat)
            {
                if (!f.Queue.Exists(q => q.Kind == QueueKind.Ship && q.Cls == cls)) EnqueueShip(world, f.Id, cls);
            }
            var item = f.Queue.Count > 0 ? f.Queue[0] : null;
            if (item is null || (item.Kind != QueueKind.Ship && item.Kind != QueueKind.Hero) || !HasHardpoint(world, station.Id, HardpointRole.Shipyard)) continue;
            item.Remaining -= dt;
            if (item.Remaining > 0) continue;
            f.Queue.RemoveAt(0);
            // Every ship waits in reserve, to be called in by hyperspace (not in the web version).
            var hull = item.Kind == QueueKind.Hero ? Heroes.Defs[item.Hero].Base : item.Cls;
            var many = item.Kind == QueueKind.Hero ? 1 : Ships.Defs[hull].Squad ?? 1;
            f.Stats.Built += many;
            for (var i = 0; i < many; i++) f.Reserve.Add(new ReserveShip(hull, item.Kind == QueueKind.Hero ? item.Hero : null));
        }
    }

    /// <summary>Whether the side can queue this ship class right now, and if not, why.</summary>
    public static Result CanBuildShip(World world, Side side, ShipClass cls)
    {
        var def = Ships.Defs[cls];
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        if (def.FromHangar) return Result.Fail("Lancé par les hangars");
        if (def.Antique) return Result.Fail("Se construit en campagne, après son étude");
        if (Ships.CanBuild(f.Race, cls) is { Ok: false } foreign) return foreign;
        if (!HasHardpoint(world, station.Id, HardpointRole.Shipyard)) return Result.Fail("Chantier naval détruit");
        if (station.Level < def.MinStationLevel) return Result.Fail($"Station niveau {def.MinStationLevel} requise");
        if (f.Queue.Count >= Buildables.MaxQueue) return Result.Fail("File d'attente pleine");
        if (def.Limit is int limit && InService(world, side, cls) >= limit) return Result.Fail(def.LimitReason);
        if (f.Credits < ShipCost(world, side, cls)) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>How many of this class the side fields, has in its queue, in reserve or on their way.</summary>
    public static int InService(World world, Side side, ShipClass cls)
    {
        var type = Ids.Of(cls);
        var n = 0;
        foreach (var e in world.Entities) if (e.Type == type && e.Kind == EntityKind.Ship && e.Side == side) n++;
        return n + Reserves.Waiting(world, side, cls) + (world.Factions.TryGetValue(side, out var f) ? f.Queue.Count(q => q.Kind == QueueKind.Ship && q.Cls == cls) : 0);
    }

    public static Result EnqueueShip(World world, Side side, ShipClass cls)
    {
        var r = CanBuildShip(world, side, cls);
        if (!r.Ok) return r;
        var def = Ships.Defs[cls];
        var f = world.Factions[side];
        var cost = ShipCost(world, side, cls);
        f.Credits -= cost;
        var time = def.BuildTime * (1 - Techs.LogisticsBonus * f.Research[TechId.Logistics]) * (f.Doctrine == StationDoctrine.Arsenal ? StationDoctrines.ArsenalBuildTime : 1) * Factions.Trait(f.Race).BuildTime;
        f.Queue.Add(new QueueItem { Kind = QueueKind.Ship, Cls = cls, Remaining = time, Total = time, Cost = cost });
        return Result.OK;
    }

    /// <summary>What a mercenary costs, against building the same ship: they come ready, from nowhere.</summary>
    public const double MercenaryPremium = 2.5;

    /// <summary>Whether a class may be hired: what a shipyard builds, bar the one-of-a-kind ships.</summary>
    public static bool Hirable(ShipClass cls) => Ships.Defs[cls] is { FromHangar: false, Limit: null };

    public static double HireCost(World world, Side side, ShipClass cls) => Js.Round(ShipCost(world, side, cls) * MercenaryPremium);

    /// <summary>Whether the side can hire this class now: a station of the right level, and the credits. No yard, no queue.</summary>
    public static Result CanHireShip(World world, Side side, ShipClass cls)
    {
        var def = Ships.Defs[cls];
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        if (!Hirable(cls)) return Result.Fail("Pas de mercenaires de cette classe");
        // A campaign battle (no Origin) has no mercenaries: its ships are the empire's, bound by its fleet cap.
        if (world.Origin is null) return Result.Fail("Pas de mercenaires dans une bataille de campagne");
        if (station.Level < def.MinStationLevel) return Result.Fail($"Station niveau {def.MinStationLevel} requise");
        if (f.Credits < HireCost(world, side, cls)) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>Pays the premium; the whole order (a squadron's ships) waits in reserve at once.</summary>
    public static Result HireShip(World world, Side side, ShipClass cls)
    {
        var r = CanHireShip(world, side, cls);
        if (!r.Ok) return r;
        var f = world.Factions[side];
        f.Credits -= HireCost(world, side, cls);
        var many = Ships.Defs[cls].Squad ?? 1;
        f.Stats.Built += many;
        for (var i = 0; i < many; i++) f.Reserve.Add(new ReserveShip(cls, null));
        return Result.OK;
    }

    static bool HeroInService(World world, Side side, HeroId id)
    {
        foreach (var e in world.Entities) if (e.Hero == id && e.Side == side) return true;
        // In reserve, or on its way.
        foreach (var j in world.Jumps) if (j.Side == side && j.Hero == id) return true;
        if (!world.Factions.TryGetValue(side, out var f)) return false;
        foreach (var r in f.Reserve) if (r.Hero == id) return true;
        foreach (var q in f.Queue) if (q.Kind == QueueKind.Hero && q.Hero == id) return true;
        return false;
    }

    /// <summary>One of each hero at a time, and a delay before a fallen hero can be built again.</summary>
    public static Result CanBuildHero(World world, Side side, HeroId id)
    {
        var def = Heroes.Defs[id];
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        if (def.Id.Faction != f.Race) return Result.Fail("Héros d'une autre faction");
        if (!HasHardpoint(world, station.Id, HardpointRole.Shipyard)) return Result.Fail("Chantier naval détruit");
        if (station.Level < def.MinStationLevel) return Result.Fail($"Station niveau {def.MinStationLevel} requise");
        if (HeroInService(world, side, id)) return Result.Fail("Déjà en service");
        var wait = f.HeroCooldowns.GetValueOrDefault(id);
        if (wait > 0) return Result.Fail($"Disponible dans {Math.Ceiling(wait)} s");
        if (f.Queue.Count >= Buildables.MaxQueue) return Result.Fail("File d'attente pleine");
        if (f.Credits < def.Cost) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    public static Result EnqueueHero(World world, Side side, HeroId id)
    {
        var r = CanBuildHero(world, side, id);
        if (!r.Ok) return r;
        var def = Heroes.Defs[id];
        var f = world.Factions[side];
        f.Credits -= def.Cost;
        f.Queue.Add(new QueueItem { Kind = QueueKind.Hero, Hero = id, Remaining = def.BuildTime, Total = def.BuildTime, Cost = def.Cost });
        return Result.OK;
    }

    public static Result CanUpgrade(World world, Side side)
    {
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        if (station.Level >= Station.Levels.Count) return Result.Fail("Niveau maximum");
        if (f.BuildQueue.Exists(q => q.Kind == QueueKind.Upgrade)) return Result.Fail("Amélioration déjà en cours");
        if (f.Credits < Station.Levels[station.Level].UpgradeCost) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    public static Result EnqueueUpgrade(World world, Side side)
    {
        var r = CanUpgrade(world, side);
        if (!r.Ok) return r;
        var f = world.Factions[side];
        var next = Station.Levels[StationOf(world, side)!.Level];
        f.Credits -= next.UpgradeCost;
        f.BuildQueue.Add(new QueueItem { Kind = QueueKind.Upgrade, Remaining = next.UpgradeTime, Total = next.UpgradeTime, Cost = next.UpgradeCost });
        return Result.OK;
    }

    /// <summary>Cancels a queued ship (units) or station upgrade (buildings) and refunds it in full.</summary>
    public static void CancelQueued(World world, Side side, int index, QueueSide which = QueueSide.Units)
    {
        if (!world.Factions.TryGetValue(side, out var f)) return;
        var queue = which == QueueSide.Units ? f.Queue : f.BuildQueue;
        if (index < 0 || index >= queue.Count) return;
        var item = queue[index];
        queue.RemoveAt(index);
        f.Credits += item.Cost;
    }

    /// <summary>A station rebuilds its lost parts one at a time, while nobody shoots at it.</summary>
    public static void UpdateRebuild(World world, double dt)
    {
        foreach (var e in world.Entities)
        {
            if (e.Rebuild.Count == 0 || world.Time - e.HitAt < Buildables.RebuildQuiet) continue;
            var next = e.Rebuild[0];
            next.Timer -= dt;
            if (next.Timer > 0) continue;
            e.Rebuild.RemoveAt(0);
            AddHardpoints(world, e, [new HardpointSlot(next.Role, next.X, next.Y)]);
            world.Events.Add(new Rebuilt(e.Id, e.Side, next.Role));
        }
    }

    static BuildableDef? BuildableOf(Entity e) => Ids.IsBuildable(e.Type, out var b) ? Buildables.Defs[b] : null;

    /// <summary>Next level of a platform or outpost: sturdier, better armed, a wider build area.</summary>
    public static void ApplyTier(World world, Entity e)
    {
        var tiers = BuildableOf(e)?.Tiers;
        if (tiers is null || e.Level - 1 >= tiers.Count) return;
        var tier = tiers[e.Level - 1];
        e.Level++;
        if (tier.Radius is double radius) e.Radius = radius;
        if (tier.Hardpoints is not null) AddHardpoints(world, e, tier.Hardpoints);
        var hull = tier.Hull * HullMult(world, e.Side);
        e.Hull += hull - e.MaxHull;
        e.MaxHull = hull;
        e.MaxShield = tier.Shield * ShieldMult(world, e.Side);
        if (tier.Weapons is not null)
        {
            e.Weapons = Armed(tier.Weapons);
            e.Range = Weapons.MaxRange(tier.Weapons) * Factions.Trait(e.Race).Range;
        }
        if (tier.Hangar is not null && e.Hangar is not null) e.Hangar.Def = tier.Hangar;
        if (tier.Income is double income) e.Income = income;
    }

    /// <summary>A built repair dock's repair at its level; null for anything else.</summary>
    public static RepairDef? DockRepair(Entity e)
    {
        if (BuildableOf(e) is not { Repair: RepairDef repair } def) return null;
        return e.Level > 1 ? def.Tiers![e.Level - 2].Repair ?? repair : repair;
    }

    /// <summary>How fast a side's research goes: its best working laboratory's speed, 0 without one.</summary>
    public static double LabSpeed(World world, Side side)
    {
        var best = 0.0;
        foreach (var e in world.Entities)
        {
            if (e.Side != side || e.Type != "lab" || e.Build < 1) continue;
            best = Math.Max(best, e.Level > 1 ? Buildables.Defs[BuildableType.Lab].Tiers![e.Level - 2].Research ?? 1 : 1);
        }
        return best;
    }

    /// <summary>How many levels a structure has: the station's, a building's tiers and one; 1 for anything else.</summary>
    public static int LevelsOf(Entity e) =>
        e.Type == "station" ? Station.Levels.Count
        : e.Kind == EntityKind.Structure && BuildableOf(e) is { } def ? 1 + (def.Tiers?.Count ?? 0)
        : 1;

    /// <summary>
    /// Whether an entity's level is one it may have: a structure's from 1 to its last, no more than 1
    /// for anything else. A level read from a file or the network indexes the tables of levels.
    /// </summary>
    public static bool LevelFits(Entity e) => e.Level >= (e.Kind == EntityKind.Structure ? 1 : 0) && e.Level <= LevelsOf(e);

    /// <summary>Whether this building is taking its next level now.</summary>
    public static bool Upgrading(FactionState f, int id) => f.BuildQueue.Exists(q => q.Kind == QueueKind.Tier && q.TargetId == id);

    public static Result CanUpgradeStructure(World world, Side side, int id)
    {
        var e = world.Entities.Get(id);
        var tiers = e?.Kind == EntityKind.Structure ? BuildableOf(e)?.Tiers : null;
        if (e is null || !world.Factions.TryGetValue(side, out var f) || e.Side != side || tiers is null) return Result.Fail("Rien à améliorer");
        if (e.Build < 1) return Result.Fail("En construction");
        if (e.Level > tiers.Count) return Result.Fail("Niveau maximum");
        // One level at a time on each building, every building at once.
        if (Upgrading(f, id)) return Result.Fail("Amélioration en cours");
        var tier = tiers[e.Level - 1];
        if ((StationOf(world, side)?.Level ?? 1) < tier.MinStationLevel) return Result.Fail($"Station niveau {tier.MinStationLevel} requise");
        if (tier.Radius is double radius && radius > e.Radius && !RoomToGrow(world, e, radius)) return Result.Fail("Pas assez de place autour");
        if (f.Credits < TierCost(world, e, tier)) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>Whether a building may widen to `radius` where it stands: as clear of the others as a new one would be.</summary>
    static bool RoomToGrow(World world, Entity e, double radius)
    {
        foreach (var o in world.Entities)
        {
            if (o == e || o.Kind == EntityKind.Ship || o.ParentId == e.Id) continue;
            if (Hypot(o.X - e.X, o.Y - e.Y) < o.Radius + radius + 10) return false;
        }
        return world.Terrain.Count == 0 || Terrains.Clear(world, e.X, e.Y, radius);
    }

    /// <summary>Starts the next level of a platform or outpost, alongside every other building work.</summary>
    public static Result UpgradeStructure(World world, Side side, int id)
    {
        var r = CanUpgradeStructure(world, side, id);
        if (!r.Ok) return r;
        var f = world.Factions[side];
        var e = world.Entities.Get(id)!;
        var tier = BuildableOf(e)!.Tiers![e.Level - 1];
        var cost = TierCost(world, e, tier);
        f.Credits -= cost;
        f.BuildQueue.Add(new QueueItem { Kind = QueueKind.Tier, TargetId = id, Remaining = tier.Time, Total = tier.Time, Cost = cost });
        return Result.OK;
    }

    /// <summary>
    /// The next level of each of these buildings (the station's, if it is one of them), in this
    /// order, as long as the credits last: those that cannot go are passed over. OK if one went.
    /// </summary>
    public static Result UpgradeMany(World world, Side side, IReadOnlyList<int> ids)
    {
        var done = 0;
        var last = Result.Fail("Rien à améliorer");
        foreach (var id in ids.Distinct())
        {
            var r = StationOf(world, side)?.Id == id ? EnqueueUpgrade(world, side) : UpgradeStructure(world, side, id);
            if (r.Ok) done++;
            else last = r;
        }
        return done > 0 ? Result.OK : last;
    }

    /// <summary>
    /// What upgrading these buildings at once would do now, as UpgradeMany goes: how many could
    /// take their next level if credits were no object, how many the credits pay for in this order,
    /// and what those cost.
    /// </summary>
    public static (int Ready, int Paid, double Cost) PlanUpgrades(World world, Side side, IReadOnlyList<int> ids)
    {
        if (!world.Factions.TryGetValue(side, out var f)) return (0, 0, 0);
        var station = StationOf(world, side);
        var (ready, paid, cost, left) = (0, 0, 0.0, f.Credits);
        foreach (var id in ids.Distinct())
        {
            var isStation = station?.Id == id;
            var r = isStation ? CanUpgrade(world, side) : CanUpgradeStructure(world, side, id);
            if (!r.Ok && r.Reason != "Crédits insuffisants") continue;
            ready++;
            var e = world.Entities.Get(id)!;
            var price = isStation ? Station.Levels[e.Level].UpgradeCost : TierCost(world, e, BuildableOf(e)!.Tiers![e.Level - 1]);
            if (price > left) continue;
            paid++;
            cost += price;
            left -= price;
        }
        return (ready, paid, cost);
    }

    /// <summary>Calls off a structure still under construction, for a full refund.</summary>
    public static void CancelConstruction(World world, Side side, int id)
    {
        var e = world.Entities.Get(id);
        if (e is null || !world.Factions.TryGetValue(side, out var f) || e.Side != side || e.Kind != EntityKind.Structure || e.Build >= 1 || e.Type == "station") return;
        world.Entities.Remove(id);
        // What it costs now: a doctrine only ever lowers a price, so never more than was paid.
        f.Credits += Ids.IsBuildable(e.Type, out var type) ? BuildCost(world, side, type) : 0;
        var field = world.Fields.Find(fl => fl.MineId == id);
        if (field is not null) field.MineId = null;
    }

    /// <summary>Whether the next level of this tech can join the queue: judged on the level it would reach.</summary>
    public static Result CanResearch(World world, Side side, TechId tech)
    {
        var station = StationOf(world, side);
        if (!world.Factions.TryGetValue(side, out var f) || station is null) return Result.Fail("Aucune station");
        var level = ResearchQueue.PlannedLevel(f, tech);
        if (!HasLab(world, side)) return Result.Fail("Laboratoire requis");
        if (level >= Techs.Defs[tech].MaxLevel) return Result.Fail("Niveau maximum");
        if (ResearchQueue.Jobs(f).Count >= Buildables.MaxQueue) return Result.Fail("File d'attente pleine");
        // Research levels past the first need a station of that level, the last ones the last station.
        var needs = Techs.StationFor(level + 1);
        if (station.Level < needs) return Result.Fail($"Station niveau {needs} requise");
        if (f.Credits < Techs.Defs[tech].Costs[level]) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    public static Result StartResearch(World world, Side side, TechId tech)
    {
        var r = CanResearch(world, side, tech);
        if (!r.Ok) return r;
        ResearchQueue.Queue(world.Factions[side], tech);
        return Result.OK;
    }

    /// <summary>Cancels a research job, 0 being the running one; later levels of the same tech go too.</summary>
    public static void CancelResearch(World world, Side side, int index = 0)
    {
        if (world.Factions.TryGetValue(side, out var f)) ResearchQueue.CancelAt(f, index);
    }

    public static void UpdateResearch(World world, double dt)
    {
        foreach (var f in world.Factions.Values)
        {
            var job = f.Researching;
            // Without its lab, research waits for a new one; a laboratory of a higher level goes faster.
            var speed = job is null ? 0 : LabSpeed(world, f.Id);
            if (speed <= 0) continue;
            var before = job!.Tech == TechId.Armor ? HullMult(world, f.Id) : ShieldMult(world, f.Id);
            if (ResearchQueue.Advance(f, dt * speed) is not TechId done) continue;
            RescaleForResearch(world, f.Id, done, before);
            world.Events.Add(new Researched(f.Id, done));
        }
    }

    /// <summary>Construction radius of a built outpost at its level; 0 for anything else.</summary>
    public static double ZoneOf(Entity e)
    {
        var def = e.Kind == EntityKind.Structure && e.Build >= 1 ? BuildableOf(e) : null;
        if (def?.Zone is not double zone) return 0;
        return e.Level > 1 ? def.Tiers![e.Level - 2].Zone ?? zone : zone;
    }

    /// <summary>Where this structure may go: around the station and outposts, and around mines for some.</summary>
    public static List<Circle> BuildZones(World world, Side side, BuildableType type)
    {
        var station = StationOf(world, side);
        var zones = station is not null ? new List<Circle> { new(station.X, station.Y, Station.ConstructionRadius) } : [];
        var nearMines = Buildables.Defs[type].NearMines;
        foreach (var e in world.Entities)
        {
            if (e.Side != side || e.Kind != EntityKind.Structure) continue;
            var r = ZoneOf(e);
            if (r > 0) zones.Add(new Circle(e.X, e.Y, r, BuildArea.Outpost));
            else if (nearMines && e.Type == "mine" && e.Build >= 1) zones.Add(new Circle(e.X, e.Y, Buildables.MineZone, BuildArea.Mine));
        }
        return zones;
    }

    static int PlatformCap(BuildArea area) => area switch
    {
        BuildArea.Station => Buildables.StationPlatforms,
        BuildArea.Outpost => Buildables.OutpostPlatforms,
        _ => Buildables.MinePlatforms,
    };

    static int PlatformsIn(World world, Side side, Circle z) =>
        world.Entities.Count(e => e.Side == side && e.Type == "platform" && Hypot(e.X - z.X, e.Y - z.Y) <= z.R);

    /// <summary>Platforms the side may still build, over all its build areas.</summary>
    public static int PlatformRoom(World world, Side side) =>
        BuildZones(world, side, BuildableType.Platform).Sum(z => RoomIn(world, side, z));

    /// <summary>Platforms the side may still build in this build area.</summary>
    public static int RoomIn(World world, Side side, Circle z) => Math.Max(0, PlatformCap(z.Area) - PlatformsIn(world, side, z));

    /// <summary>Whether a research building stands and works.</summary>
    public static bool HasLab(World world, Side side)
    {
        foreach (var e in world.Entities)
        {
            if (e.Side == side && e.Type == "lab" && e.Build >= 1) return true;
        }
        return false;
    }

    /// <summary>Outside the build areas: a ship of the side must hold the spot, with no foe fighting near.</summary>
    static Result HoldCheck(World world, Side side, IPoint at, double r)
    {
        var held = false;
        var fight = false;
        var c = new Point(at.X, at.Y);
        foreach (var e in world.Entities)
        {
            var d = Dist(e, c) - r;
            if (e.Side == side && e.Kind == EntityKind.Ship && d <= Buildables.HoldRange) held = true;
            if (e.Kind != EntityKind.Hardpoint && (e.Kind == EntityKind.Ship || e.Weapons.Count > 0) && d <= Buildables.DangerRange && Foes(world, e.Side, side)) fight = true;
        }
        if (fight) return Result.Fail("Combat trop proche");
        if (!held) return Result.Fail("Un vaisseau doit tenir la position");
        return Result.OK;
    }

    /// <summary>Why an outpost may not stand at (x, y), too close to the side's station or to one of its outposts; null if it may.</summary>
    public static string? OutpostCrowded(World world, Side side, double x, double y)
    {
        foreach (var e in world.Entities)
        {
            if (e.Side != side || e.Kind != EntityKind.Structure || e.Type is not ("station" or "outpost")) continue;
            if (Hypot(e.X - x, e.Y - y) < Buildables.OutpostSpacing)
                return e.Type == "station" ? "Trop près de la station" : "Trop près d'un autre avant-poste";
        }
        return null;
    }

    static bool InBuildZone(World world, Side side, BuildableType type, double x, double y) =>
        BuildZones(world, side, type).Exists(z => Hypot(z.X - x, z.Y - y) <= z.R);

    /// <summary>
    /// Mines snap onto a free asteroid field anywhere on the map. Other structures go
    /// inside the station's construction radius, clear of everything else.
    /// </summary>
    public static Placement CheckPlacement(World world, Side side, BuildableType type, double x, double y)
    {
        var def = Buildables.Defs[type];
        var station = StationOf(world, side);
        var spot = new Point(x, y);
        Placement At(Result r, double px, double py) => new(r.Ok, r.Reason, px, py);
        if (!world.Factions.TryGetValue(side, out var f)) return At(Result.Fail("Faction inconnue"), x, y);
        if (!Buildables.Builds(f.Race, type)) return At(Result.Fail($"Réservé aux {Factions.Defs[def.Race!.Value].Name}"), x, y);
        // Without a station (an invasion force), only what a level 1 station would allow.
        if ((station?.Level ?? 1) < def.MinStationLevel) return At(Result.Fail($"Station niveau {def.MinStationLevel} requise"), x, y);
        if (f.Credits < BuildCost(world, side, type)) return At(Result.Fail("Crédits insuffisants"), x, y);
        if (type == BuildableType.StarLance && world.Entities.Any(e => e.Side == side && e.Type == "starLance"))
            return At(Result.Fail("Une seule Lance stellaire"), x, y);
        if (type == BuildableType.Mine)
        {
            var field = world.Fields.Find(fl => Dist(fl, spot) <= fl.Radius);
            if (field is null) return At(Result.Fail("Placer sur un champ d'astéroïdes"), x, y);
            if (field.MineId is not null) return At(Result.Fail("Champ déjà exploité"), field.X, field.Y);
            // Within a build area the field is safe; away from them, a ship must hold it, with no fight there.
            var home = BuildZones(world, side, BuildableType.Mine).Exists(z => Dist(z, field) <= z.R + field.Radius);
            if (!home)
            {
                var held = HoldCheck(world, side, field, field.Radius);
                if (!held.Ok) return At(held, field.X, field.Y);
            }
            return At(Result.OK, field.X, field.Y);
        }
        if (x < 0 || y < 0 || x > world.Width || y > world.Height) return At(Result.Fail("Hors de la carte"), x, y);
        if (type == BuildableType.Outpost)
        {
            if (world.Fields.Exists(fl => Dist(fl, spot) < fl.Radius + def.Radius)) return At(Result.Fail("Pas sur un champ d'astéroïdes"), x, y);
            if (OutpostCrowded(world, side, x, y) is { } crowded) return At(Result.Fail(crowded), x, y);
            if (!InBuildZone(world, side, type, x, y))
            {
                var held = HoldCheck(world, side, spot, def.Radius);
                if (!held.Ok) return At(held, x, y);
            }
        }
        else if (!InBuildZone(world, side, type, x, y))
        {
            return At(Result.Fail(def.NearMines ? "Trop loin de la station, des avant-postes et des mines" : "Trop loin de la station et des avant-postes"), x, y);
        }
        else if (type == BuildableType.Platform)
        {
            // Each area holds a few platforms: 3 around the station, 2 per outpost, 1 per mine.
            var here = BuildZones(world, side, type).Where(z => Hypot(z.X - x, z.Y - y) <= z.R).ToList();
            if (!here.Exists(z => PlatformsIn(world, side, z) < PlatformCap(z.Area)))
                return At(Result.Fail($"Plateformes au maximum ici ({here.Max(z => PlatformCap(z.Area))})"), x, y);
        }
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship && Dist(e, spot) < e.Radius + def.Radius + 10) return At(Result.Fail("Emplacement occupé"), x, y);
        }
        if (world.Terrain.Count > 0 && !Terrains.Clear(world, x, y, def.Radius)) return At(Result.Fail("Terrain impraticable"), x, y);
        return At(Result.OK, x, y);
    }

    public static Result PlaceStructure(World world, Side side, BuildableType type, double x, double y)
    {
        var p = CheckPlacement(world, side, type, x, y);
        if (!p.Ok) return Result.Fail(p.Reason);
        world.Factions[side].Credits -= BuildCost(world, side, type);
        var e = SpawnStructure(world, side, type, p.X, p.Y, false);
        if (type == BuildableType.Mine)
        {
            var field = world.Fields.Find(fl => fl.X == p.X && fl.Y == p.Y)!;
            field.MineId = e.Id;
            e.FieldId = field.Id;
        }
        return Result.OK;
    }
}
