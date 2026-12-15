// The ancient researches (not in the web version). Ruins on the map hold fragments of weapons, hulls
// and cores, behind a guard that is a number of fleet points. A faction probes a ruin from afar for
// credits (a turn), then sends a real fleet there: it digs for three turns, docked on the planet,
// and brings the fragments home if its points reach the guard, or is wiped out if they do not.
// The first fleet to finish takes the ruin. Fragments feed the studies of the Institute, a
// building of the ground: one study at a time, three branches (weapons, the Sentinel, technologies).
// A weapon is fired at an enemy planet within reach of the Institute and makes the other camps
// mistrust the shooter, until none of them will sign a truce with it (GalaxyAiDiplomacy.Dreaded).
//
// The fleet is the plain fleet of the map: it travels the lanes, can be met on them, and a battle on
// its planet ends the dig, as it ends a formation (GalaxyAcademy.cs). The sentinels fight no battle:
// the guard is compared with the fleet's points, so that this rule needs no combat of its own.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>What a ruin holds, how well it is guarded, and who took it. Only on planets whose special is the ruins.</summary>
public sealed class AncientSite
{
    public Fragment Kind;
    /// <summary>Points of fleet that guard it, before the Resonance (Galaxies.GuardFor).</summary>
    public int Guard;
    public Side? DugBy;
}

/// <summary>The study under way at an Institute: what it is, and the seconds left of it, and in all.</summary>
public sealed class AncientStudy
{
    public AncientTech Tech;
    public double Remaining, Total;
}

/// <summary>A probe on its way: the planet it tells of, and the seconds left.</summary>
public sealed class AncientProbe
{
    public int Planet;
    public double Remaining;
}

/// <summary>A fleet digging at its planet's ruins: the seconds left, and in all.</summary>
public sealed class Digging
{
    public double Remaining, Total;
}

/// <summary>What a faction has of the ancients: fragments, studies, the ruins it knows, the charge of its weapons, the mistrust it earned.</summary>
public sealed class AncientState
{
    public int Weapon, Hull, Core;
    /// <summary>The studies done.</summary>
    public List<AncientTech> Done = [];
    public AncientStudy? Study;
    /// <summary>The ruins probed: what guards each and what it holds is known.</summary>
    public List<int> Known = [];
    public List<AncientProbe> Probes = [];
    /// <summary>Seconds before each weapon can fire again.</summary>
    public double LanceCharge, CataclysmCharge;
    /// <summary>What the other camps hold against it for the weapons it fired, 0 to Ancients.MistrustMax; it falls by one a turn.</summary>
    public double Mistrust;

    public int Of(Fragment kind) => kind switch { Fragment.Weapon => Weapon, Fragment.Hull => Hull, _ => Core };

    public void Add(Fragment kind, int n)
    {
        switch (kind)
        {
            case Fragment.Weapon: Weapon += n; break;
            case Fragment.Hull: Hull += n; break;
            default: Core += n; break;
        }
    }

    public bool Has(AncientTech tech) => Done.Contains(tech);

    public double ChargeOf(AncientTech weapon) => weapon == AncientTech.Cataclysm ? CataclysmCharge : LanceCharge;
}

public sealed partial class Planet
{
    /// <summary>The ruins' fragment and guard; null on any other planet.</summary>
    public AncientSite? Site;
    /// <summary>The Institute of the ancients, 0 or 1: a building of the ground, as the lab is.</summary>
    public int Institute;
}

public sealed partial class GalaxyFaction
{
    public AncientState Ancient = new();
}

/// <summary>`Side` probed the ruins of a planet: it knows their guard and fragment now.</summary>
public sealed record RuinsProbed(int PlanetId, Side Side) : GalaxyEvent;
/// <summary>`Side`'s fleet dug the ruins first and brought `Gain` fragments of `Kind` home.</summary>
public sealed record RuinsDug(int PlanetId, Side Side, Fragment Kind, int Gain) : GalaxyEvent;
/// <summary>A fleet of `Side` digging a planet's ruins was wiped out by their guard (points of fleet against points of guard).</summary>
public sealed record DigLost(int PlanetId, Side Side, double Power, double Guard) : GalaxyEvent;
/// <summary>A dig of `Side` ended without a fragment: `By` had taken the ruins first.</summary>
public sealed record DigBeaten(int PlanetId, Side Side, Side By) : GalaxyEvent;
/// <summary>A study of the Institute is done.</summary>
public sealed record StudyDone(Side Side, AncientTech Tech) : GalaxyEvent;
/// <summary>`Side` fired an ancient weapon at a planet, from the Institute's planet `From`.</summary>
public sealed record AncientFired(Side Side, AncientTech Weapon, int From, int Target) : GalaxyEvent;

public static partial class Galaxies
{
    // The ruins.

    /// <summary>
    /// Ruins enough for the galaxy (Ancients.SiteCount): the planets that already have them first, then others with
    /// no special and no capital, drawn from a stream of their own (the layouts and the other specials stay as they
    /// were drawn); each gets what it holds and how it is guarded from that stream.
    /// </summary>
    static void AddSites(Galaxy g, IReadOnlyList<int> capitals, long seed)
    {
        var rnd = GalaxyGen.SeededRandom(unchecked((int)seed * 6151 + 50021));
        var free = g.Planets.Where(p => p.Special is null && !capitals.Contains(p.Id)).Select(p => p.Id).ToList();
        for (var i = free.Count - 1; i > 0; i--)
        {
            var j = (int)Math.Floor(rnd() * (i + 1));
            (free[i], free[j]) = (free[j], free[i]);
        }
        var have = g.Planets.Count(p => p.Special == PlanetSpecial.Ruins);
        for (var i = 0; have < Ancients.SiteCount(g.Planets.Count) && i < free.Count; i++, have++) g.Planets[free[i]].Special = PlanetSpecial.Ruins;
        var first = (int)Math.Floor(rnd() * 3);
        var n = 0;
        foreach (var p in g.Planets.Where(p => p.Special == PlanetSpecial.Ruins))
        {
            var kind = (Fragment)((first + n++) % 3);
            var step = Ancients.GuardSteps[(int)Math.Floor(rnd() * Ancients.GuardSteps.Count)];
            p.Site = new AncientSite { Kind = kind, Guard = Ancients.BaseGuard(kind) + step };
        }
    }

    /// <summary>
    /// A planet with the ruins and no site (a save from before them, or forged): a site made from its number alone,
    /// so that the same save reads the same on every machine. Every planet read goes through here.
    /// </summary>
    internal static void SaneSite(Planet p)
    {
        p.Institute = Math.Clamp(p.Institute, 0, 1);
        if (p.Special != PlanetSpecial.Ruins)
        {
            p.Site = null;
            return;
        }
        p.Site ??= new AncientSite { Kind = (Fragment)(p.Id % 3), Guard = Ancients.BaseGuard((Fragment)(p.Id % 3)) + Ancients.GuardSteps[p.Id / 3 % Ancients.GuardSteps.Count] };
        p.Site.Guard = Math.Clamp(p.Site.Guard, 1, 999);
    }

    /// <summary>The faction's side of the ancients, made if its save had none; every number a finite, positive, bounded one.</summary>
    internal static void SaneAncient(IReadOnlyList<Planet> planets, GalaxyFaction f)
    {
        f.Ancient ??= new();
        var a = f.Ancient;
        static int Count(int n) => Math.Clamp(n, 0, 99);
        static double Time(double v, double max) => double.IsFinite(v) ? Math.Clamp(v, 0, max) : 0;
        (a.Weapon, a.Hull, a.Core) = (Count(a.Weapon), Count(a.Hull), Count(a.Core));
        a.Done = [.. (a.Done ?? []).Where(Defined).Distinct()];
        a.Known = [.. (a.Known ?? []).Where(id => (uint)id < (uint)planets.Count && planets[id].Site is not null).Distinct()];
        a.Probes = [.. (a.Probes ?? []).Where(p => (uint)p.Planet < (uint)planets.Count && planets[p.Planet].Site is not null && !a.Known.Contains(p.Planet)).DistinctBy(p => p.Planet)];
        foreach (var p in a.Probes) p.Remaining = Time(p.Remaining, Ancients.ProbeTurns * Ancients.Turn);
        if (a.Study is { } s)
        {
            if (!Defined(s.Tech) || a.Done.Contains(s.Tech)) a.Study = null;
            else (s.Total, s.Remaining) = (Time(s.Total, 1e6), Time(s.Remaining, Time(s.Total, 1e6)));
        }
        a.LanceCharge = Time(a.LanceCharge, Ancients.LanceRecharge);
        a.CataclysmCharge = Time(a.CataclysmCharge, Ancients.CataclysmRecharge);
        a.Mistrust = Time(a.Mistrust, Ancients.MistrustMax);
    }

    static bool Defined(AncientTech t) => Enum.IsDefined(t);

    /// <summary>A dig read from a save or a replica: it has a fleet docked on a ruin to go on; else it stops there.</summary>
    internal static void SaneDig(IReadOnlyList<Planet> planets, Fleet f)
    {
        if (f.Dig is not { } d) return;
        if (f.At is not int at || (uint)at >= (uint)planets.Count || planets[at].Site is null || f.Training is not null)
        {
            f.Dig = null;
            return;
        }
        d.Total = double.IsFinite(d.Total) ? Math.Clamp(d.Total, 0, 1e6) : 0;
        d.Remaining = double.IsFinite(d.Remaining) ? Math.Clamp(d.Remaining, 0, d.Total) : 0;
    }

    public static bool IsSite(Planet p) => p.Site is not null;

    /// <summary>Whether the ruins of this planet are still to be dug.</summary>
    public static bool Diggable(Planet p) => p.Site is { DugBy: null };

    /// <summary>The points of guard a faction meets at a ruin: the site's, less a fifth for a side that studied the Resonance.</summary>
    public static double GuardFor(Galaxy g, Side side, Planet p) =>
        p.Site is not { } site ? 0
        : Math.Ceiling(site.Guard * (g.Factions.TryGetValue(side, out var f) && f.Ancient.Has(AncientTech.Resonance) ? 1 - Ancients.ResonanceCut : 1));

    /// <summary>A fleet's points as a dig measures them: its ships and heroes against the fleet cap's scale, less the damage it carries.</summary>
    public static double DigPower(Fleet f) => Weight(f) / (double)Grain * f.Condition;

    /// <summary>Whether the faction knows what guards a ruin and what it holds: it probed it, or took it.</summary>
    public static bool KnowsSite(Galaxy g, Side side, Planet p) =>
        p.Site is not null && (p.Site.DugBy is not null || g.Factions.TryGetValue(side, out var f) && f.Ancient.Known.Contains(p.Id));

    /// <summary>Whether the faction is probing this ruin now.</summary>
    public static bool Probing(Galaxy g, Side side, int planet) => g.Factions.TryGetValue(side, out var f) && f.Ancient.Probes.Exists(p => p.Planet == planet);

    public static Result CanProbe(Galaxy g, Side side, int planetId)
    {
        if (!g.Factions.TryGetValue(side, out var f) || f.Eliminated) return Result.Fail("Faction inconnue");
        var p = g.Planets[planetId];
        if (p.Site is null) return Result.Fail("Pas de ruines ici");
        if (p.Site.DugBy is not null) return Result.Fail("Ruines déjà fouillées");
        if (KnowsSite(g, side, p)) return Result.Fail("Ruines déjà sondées");
        if (Probing(g, side, planetId)) return Result.Fail("Sonde en route");
        return f.Credits < Ancients.ProbeCost ? Result.Fail(NoCredits) : Result.OK;
    }

    /// <summary>Sends a probe: it costs credits and a turn, then the ruins' guard and fragment are known.</summary>
    public static Result Probe(Galaxy g, Side side, int planetId)
    {
        var r = CanProbe(g, side, planetId);
        if (!r.Ok) return r;
        var f = g.Factions[side];
        f.Credits -= Ancients.ProbeCost;
        f.Ancient.Probes.Add(new AncientProbe { Planet = planetId, Remaining = Ancients.ProbeTurns * Ancients.Turn });
        return Result.OK;
    }

    // The digs.

    const string InDig = "Flotte en fouille";

    /// <summary>
    /// Whether the fleet can start digging: docked on a ruin still to be dug, in no battle, no formation, no dig.
    /// A guard the faction knows and the fleet does not reach is refused (a fleet is sent to its death only blind).
    /// </summary>
    public static Result CanDig(Galaxy g, Side side, int fleetId)
    {
        if (!g.Fleets.TryGetValue(fleetId, out var fleet) || fleet.Side != side || fleet.At is not int at || fleet.BattleId is not null) return Result.Fail("Flotte indisponible");
        if (!g.Factions.ContainsKey(side)) return Result.Fail("Faction inconnue");
        if (Captive(fleet)) return Result.Fail(InCaptivity);
        var planet = g.Planets[at];
        if (planet.Site is null) return Result.Fail("Pas de ruines ici");
        if (planet.Site.DugBy is not null) return Result.Fail("Ruines déjà fouillées");
        if (fleet.Dig is not null) return Result.Fail("Déjà en fouille");
        if (fleet.Training is not null) return Result.Fail("Flotte en formation");
        // A ghost on enemy ground is in no battle: it would dig where none can stop it, and it has its missions.
        if (fleet.IsGhost) return Result.Fail("Un détachement furtif ne fouille pas");
        if (BattleAt(g, at)) return Result.Fail("Combat en cours");
        if (Battle.CountShips(fleet.Ships) + fleet.Heroes.Count == 0) return Result.Fail("Flotte vide");
        if (KnowsSite(g, side, planet) && DigPower(fleet) < GuardFor(g, side, planet))
            return Result.Fail($"Puissance insuffisante ({Math.Floor(DigPower(fleet))} points contre une garde de {GuardFor(g, side, planet)})");
        return Result.OK;
    }

    public static Result Dig(Galaxy g, Side side, int fleetId)
    {
        var r = CanDig(g, side, fleetId);
        if (!r.Ok) return r;
        var time = Ancients.DigTurns * Ancients.Turn;
        g.Fleets[fleetId].Dig = new Digging { Remaining = time, Total = time };
        return Result.OK;
    }

    public static Result StopDig(Galaxy g, Side side, int fleetId)
    {
        if (!g.Fleets.TryGetValue(fleetId, out var fleet) || fleet.Side != side) return Result.Fail("Flotte indisponible");
        if (fleet.Dig is null) return Result.Fail("Pas en fouille");
        fleet.Dig = null;
        return Result.OK;
    }

    /// <summary>A battle opens on the fleet's planet: its dig stops, with nothing lost. Nothing for a fleet not digging.</summary>
    static void CancelDig(Fleet fleet) => fleet.Dig = null;

    /// <summary>The digs advance; one ends when it cannot go on, when another side took the ruins first, or when it is done.</summary>
    static void UpdateDigs(Galaxy g, double dt)
    {
        // Most steps nobody digs: no list then.
        List<Fleet>? digging = null;
        foreach (var f in g.Fleets.Values) if (f.Dig is not null) (digging ??= []).Add(f);
        if (digging is null) return;
        foreach (var fleet in digging)
        {
            if (fleet.Dig is not { } dig) continue;
            if (fleet.At is not int at || fleet.BattleId is not null || g.Planets[at].Site is null || BattleAt(g, at) || fleet.Training is not null)
            {
                fleet.Dig = null;
                continue;
            }
            var planet = g.Planets[at];
            if (planet.Site!.DugBy is Side by)
            {
                fleet.Dig = null;
                g.Events.Add(new DigBeaten(at, fleet.Side, by));
                continue;
            }
            if ((dig.Remaining -= dt) > 0) continue;
            fleet.Dig = null;
            var power = DigPower(fleet);
            var guard = GuardFor(g, fleet.Side, planet);
            if (power < guard)
            {
                // The sentinels wake: the fleet is gone, ships and heroes. The faction now knows what it met.
                g.Fleets.Remove(fleet.Id);
                if (g.Factions.TryGetValue(fleet.Side, out var loser) && !loser.Ancient.Known.Contains(at)) loser.Ancient.Known.Add(at);
                g.Events.Add(new DigLost(at, fleet.Side, power, guard));
                continue;
            }
            var gain = power >= guard * Ancients.DoubleGuard ? 2 : 1;
            planet.Site.DugBy = fleet.Side;
            if (g.Factions.TryGetValue(fleet.Side, out var f)) f.Ancient.Add(planet.Site.Kind, gain);
            g.Events.Add(new RuinsDug(at, fleet.Side, planet.Site.Kind, gain));
        }
    }

    // The Institute and its studies.

    /// <summary>Whether the faction has an Institute standing.</summary>
    public static bool HasInstitute(Galaxy g, Side side) => g.Planets.Exists(p => p.Owner == side && p.Institute > 0);

    /// <summary>Whether the faction has an Institute built or in its yards' queues: it needs only one.</summary>
    internal static bool HasInstituteOrQueued(Galaxy g, Side side) =>
        g.Planets.Exists(p => p.Owner == side && (p.Institute > 0 || p.Buildings.Exists(q => q.Kind == GalaxyBuildKind.Institute)));

    /// <summary>Whether the galaxy has any ruins: without, the Institute has nothing to study.</summary>
    public static bool HasSites(Galaxy g) => g.Planets.Exists(p => p.Site is not null);

    /// <summary>Whether the faction can start a study now, and if not, why.</summary>
    public static Result CanStudy(Galaxy g, Side side, AncientTech tech)
    {
        if (!g.Factions.TryGetValue(side, out var f) || f.Eliminated) return Result.Fail("Faction inconnue");
        var def = Ancients.Defs[tech];
        var a = f.Ancient;
        if (a.Has(tech)) return Result.Fail("Déjà étudié");
        if (!HasInstitute(g, side)) return Result.Fail("Institut des antiques requis");
        if (a.Study is not null) return Result.Fail("Une étude à la fois");
        if (def.Needs is AncientTech need && !a.Has(need)) return Result.Fail($"Étude requise : {Ancients.Defs[need].Name}");
        if (a.Weapon < def.Weapon || a.Hull < def.Hull || a.Core < def.Core) return Result.Fail("Fragments insuffisants");
        return f.Credits < def.Credits ? Result.Fail(NoCredits) : Result.OK;
    }

    /// <summary>Starts a study: its fragments and credits are paid now; it goes on while an Institute stands.</summary>
    public static Result Study(Galaxy g, Side side, AncientTech tech)
    {
        var r = CanStudy(g, side, tech);
        if (!r.Ok) return r;
        var f = g.Factions[side];
        var def = Ancients.Defs[tech];
        f.Credits -= def.Credits;
        f.Ancient.Weapon -= def.Weapon;
        f.Ancient.Hull -= def.Hull;
        f.Ancient.Core -= def.Core;
        var time = def.Turns * Ancients.Turn;
        f.Ancient.Study = new AncientStudy { Tech = tech, Remaining = time, Total = time };
        return Result.OK;
    }

    /// <summary>Whether the faction may build the Sentinel: its study is done.</summary>
    public static bool CanFieldSentinel(Galaxy g, Side side) => g.Factions.TryGetValue(side, out var f) && f.Ancient.Has(AncientTech.SentinelShip);

    /// <summary>The hull bonus the faction's studies give its ships in a battle: the alloys' fifteen in a hundred.</summary>
    public const double AlloysHull = 0.15;

    public static double HullBonusOf(Galaxy g, Side side) => g.Factions.TryGetValue(side, out var f) && f.Ancient.Has(AncientTech.Alloys) ? AlloysHull : 0;

    // The weapons.

    /// <summary>The planets of the faction with an Institute that reach this planet: within the weapons' lanes.</summary>
    public static bool InReach(Galaxy g, Side side, int target) =>
        g.Planets.Exists(p => p.Owner == side && p.Institute > 0 && LanesBetween(g, p.Id, target) <= Ancients.Reach);

    /// <summary>The Institute planet from which a shot at this planet would leave: the nearest one in reach.</summary>
    public static int? ShotFrom(Galaxy g, Side side, int target) =>
        g.Planets.Where(p => p.Owner == side && p.Institute > 0 && LanesBetween(g, p.Id, target) <= Ancients.Reach)
            .OrderBy(p => LanesBetween(g, p.Id, target)).Select(p => (int?)p.Id).FirstOrDefault();

    public static Result CanFire(Galaxy g, Side side, AncientTech weapon, int target)
    {
        if (!g.Factions.TryGetValue(side, out var f) || f.Eliminated || !Defined(weapon) || !Ancients.Defs[weapon].IsWeapon) return Result.Fail("Ordre invalide");
        if (!f.Ancient.Has(weapon)) return Result.Fail("Arme non étudiée");
        if (f.Ancient.ChargeOf(weapon) > 0) return Result.Fail($"En charge : {Math.Ceiling(f.Ancient.ChargeOf(weapon))} s");
        var t = g.Planets[target];
        if (t.Owner is not Side owner || Allies(g, owner, side) || !(IsFaction(g, owner) || owner == Faction.Errant)) return Result.Fail("Choisis une planète ennemie");
        if (AtPeace(g, side, owner)) return Result.Fail("Trêve en cours");
        if (BattleAt(g, target)) return Result.Fail("Combat en cours");
        if (!HasInstitute(g, side)) return Result.Fail("Institut des antiques requis");
        if (!InReach(g, side, target)) return Result.Fail($"Hors de portée ({Ancients.Reach} voies de l'Institut au plus)");
        return Result.OK;
    }

    /// <summary>
    /// Fires an ancient weapon. The Lance of the First Age breaks the platforms, ion cannon and repair dock of a planet
    /// and halves the fleets docked there; the Cataclysm wipes those fleets out and takes a level off the station.
    /// Either one makes the other camps mistrust the shooter.
    /// </summary>
    public static Result Fire(Galaxy g, Side side, AncientTech weapon, int target)
    {
        var r = CanFire(g, side, weapon, target);
        if (!r.Ok) return r;
        var from = ShotFrom(g, side, target)!.Value;
        var a = g.Factions[side].Ancient;
        var t = g.Planets[target];
        if (weapon == AncientTech.Cataclysm)
        {
            a.CataclysmCharge = Ancients.CataclysmRecharge;
            foreach (var f in FleetsAt(g, target).Where(f => !Allies(g, f.Side, side) && !Lurking(g, f)).ToList()) g.Fleets.Remove(f.Id);
            t.Station = Math.Max(0, t.Station - 1);
        }
        else
        {
            a.LanceCharge = Ancients.LanceRecharge;
            t.Platforms = 0;
            t.IonCannon = 0;
            t.RepairDock = 0;
            HalveFleets(g, target, side);
        }
        Distrust(g, side, weapon == AncientTech.Cataclysm ? Ancients.CataclysmMistrust : Ancients.LanceMistrust);
        g.Events.Add(new AncientFired(side, weapon, from, target));
        return Result.OK;
    }

    /// <summary>The mistrust of a faction as the others see it: what its weapons earned, less what has faded.</summary>
    public static double MistrustOf(Galaxy g, Side side) => g.Factions.TryGetValue(side, out var f) ? f.Ancient.Mistrust : 0;

    /// <summary>The other camps mistrust a shooter: its mistrust rises, and each AI outside its team trusts it less, by a share of that.</summary>
    static void Distrust(Galaxy g, Side shooter, double amount)
    {
        var a = g.Factions[shooter].Ancient;
        a.Mistrust = Math.Min(Ancients.MistrustMax, a.Mistrust + amount);
        g.DiploChanges++;
        foreach (var f in g.Factions.Values)
        {
            if (f.AI is not null && !f.Eliminated && !Allies(g, f.Id, shooter)) Trusts(g, f.Id, shooter, -amount * Ancients.TrustShare, cause: TrustCause.Ancient);
        }
    }

    // The clock.

    /// <summary>Probes, digs, studies, charges and mistrust go on a step.</summary>
    static void UpdateAncients(Galaxy g, double dt)
    {
        UpdateDigs(g, dt);
        foreach (var f in g.Factions.Values)
        {
            var a = f.Ancient;
            if (a.Probes.Count > 0)
            {
                foreach (var probe in a.Probes.ToList())
                {
                    if ((probe.Remaining -= dt) > 0) continue;
                    a.Probes.Remove(probe);
                    if (!a.Known.Contains(probe.Planet)) a.Known.Add(probe.Planet);
                    g.Events.Add(new RuinsProbed(probe.Planet, f.Id));
                }
            }
            if (a.Study is { } study && HasInstitute(g, f.Id) && (study.Remaining -= dt) <= 0)
            {
                a.Study = null;
                a.Done.Add(study.Tech);
                // A stable core is a free level of shields, up to the last one.
                if (study.Tech == AncientTech.StableCore && f.Research[TechId.Shields] < Techs.Defs[TechId.Shields].MaxLevel)
                {
                    f.Research[TechId.Shields]++;
                    g.Events.Add(new TechResearched(f.Id, TechId.Shields));
                }
                g.Events.Add(new StudyDone(f.Id, study.Tech));
            }
            if (a.LanceCharge > 0) a.LanceCharge = Math.Max(0, a.LanceCharge - dt);
            if (a.CataclysmCharge > 0) a.CataclysmCharge = Math.Max(0, a.CataclysmCharge - dt);
            if (a.Mistrust > 0) a.Mistrust = Math.Max(0, a.Mistrust - dt / Ancients.Turn);
        }
    }
}
