// The AI of the campaign and the ancient researches (GalaxyAncients.cs): it probes the ruins near its planets, digs them with a
// fleet that clearly outweighs their guard, builds an Institute once it has fragments and credits to spare, studies by its
// personality, and fires the Lance of the First Age at a planet of a camp it fights, when a fleet of its own stands near enough to
// follow the blow. The easy AI plays none of it. The Cataclysm is never one of its studies: its mistrust (40 a shot) would close
// every truce in a few shots, and the AIs would end up unable to make peace with anyone.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

public static partial class GalaxyAi
{
    /// <summary>The credits it keeps back after a purchase of the ancients.</summary>
    const double AncientReserve = 600;

    /// <summary>
    /// An Institute or a study is bought from a surplus: the treasury must hold this times its price (the AI spends what it has
    /// on its fleet, and the first run, with the price and a reserve, shortened no war and lengthened the campaigns by two minutes).
    /// </summary>
    const double AncientSurplus = 1.5;

    /// <summary>A fleet digs a known ruin when it weighs this times the guard: a fifth to spare.</summary>
    const double DigMargin = 1.2;

    /// <summary>The AI does not fire once its mistrust reaches this: the camps that would still trust it would stop.</summary>
    const double FireCeiling = Ancients.Dreaded - 15;

    /// <summary>Lanes from its planets within which an AI probes a ruin.</summary>
    const int ProbeReach = 2;

    /// <summary>What each personality studies first: the weapon for the aggressive, the technologies for the defensive and the thrifty, a bit of everything for the rest.</summary>
    static AncientTech[] StudyOrder(Personality p) => p switch
    {
        Personality.Aggressive => [AncientTech.Resonance, AncientTech.FirstLance, AncientTech.Alloys, AncientTech.SentinelPlans, AncientTech.SentinelShip, AncientTech.StableCore],
        Personality.Defensive or Personality.Technological => [AncientTech.Alloys, AncientTech.StableCore, AncientTech.Resonance, AncientTech.SentinelPlans, AncientTech.SentinelShip, AncientTech.FirstLance],
        Personality.Economic => [AncientTech.Resonance, AncientTech.Alloys, AncientTech.StableCore, AncientTech.SentinelPlans, AncientTech.SentinelShip, AncientTech.FirstLance],
        _ => [AncientTech.Resonance, AncientTech.Alloys, AncientTech.SentinelPlans, AncientTech.SentinelShip, AncientTech.FirstLance, AncientTech.StableCore],
    };

    /// <summary>One think of the AI about the ancients: a probe, an Institute, a study, the Sentinel, a shot. At most one of each, and none for the easy AI.</summary>
    public static void Antiquities(Galaxy g, Side side, GalaxyAIState ai)
    {
        if (Clumsy(ai) || !HasSites(g)) return;
        var f = g.Factions[side];
        ProbeNearest(g, side, f);
        BuildInstitute(g, side, f);
        StudyNext(g, side, f, ai);
        BuildSentinel(g, side, f);
        FireLance(g, side, f);
    }

    /// <summary>The nearest ruin within reach of its planets that it knows nothing of, probed when the treasury can well pay it.</summary>
    static void ProbeNearest(Galaxy g, Side side, GalaxyFaction f)
    {
        if (f.Ancient.Probes.Count > 0 || f.Credits < Ancients.ProbeCost * 3) return;
        var reach = Hops(g, g.Planets.Where(p => p.Owner == side).Select(p => p.Id));
        var site = g.Planets.Where(p => p.Site is { DugBy: null } && !KnowsSite(g, side, p) && reach.GetValueOrDefault(p.Id, 99) <= ProbeReach)
            .OrderBy(p => reach[p.Id]).ThenBy(p => p.Id).FirstOrDefault();
        if (site is not null) Probe(g, side, site.Id);
    }

    /// <summary>
    /// The Institute, once it has dug something (two fragments) and holds the price with a reserve: on its highest station that has the
    /// level. A planet that dug nothing has no use for one.
    /// </summary>
    static void BuildInstitute(Galaxy g, Side side, GalaxyFaction f)
    {
        var a = f.Ancient;
        if (a.Weapon + a.Hull + a.Core < 2 || f.Credits < Ancients.InstituteCost * AncientSurplus + AncientReserve) return;
        var build = GalaxyBuild.Of(GalaxyBuildKind.Institute);
        var site = g.Planets.Where(p => p.Owner == side).OrderByDescending(p => p.Station).ThenBy(p => p.Id).FirstOrDefault(p => CanBuild(g, side, p.Id, build).Ok);
        if (site is not null) EnqueueBuild(g, side, site.Id, build);
    }

    /// <summary>The first study of its personality's order that the fragments and the treasury allow, with a reserve left. One at a time.</summary>
    static void StudyNext(Galaxy g, Side side, GalaxyFaction f, GalaxyAIState ai)
    {
        if (f.Ancient.Study is not null || !HasInstitute(g, side)) return;
        foreach (var tech in StudyOrder(ai.Personality))
        {
            if (f.Credits < Ancients.Defs[tech].Credits * AncientSurplus + AncientReserve || !CanStudy(g, side, tech).Ok) continue;
            Study(g, side, tech);
            return;
        }
    }

    /// <summary>The Sentinel, once studied, when the treasury could pay it twice over its first slice: a yard of level 3, the highest one.</summary>
    static void BuildSentinel(Galaxy g, Side side, GalaxyFaction f)
    {
        if (!CanFieldSentinel(g, side) || f.Credits < Ships.Defs[ShipClass.Sentinel].Cost + AncientReserve) return;
        var build = GalaxyBuild.Ship(ShipClass.Sentinel);
        var yard = g.Planets.Where(p => p.Owner == side).OrderByDescending(p => p.Station).ThenBy(p => p.Id).FirstOrDefault(p => CanBuild(g, side, p.Id, build).Ok);
        if (yard is not null) EnqueueBuild(g, side, yard.Id, build);
    }

    /// <summary>
    /// The Lance of the First Age at the planet of a camp it fights, within reach, that holds the most (Threat): only when a fleet of its own
    /// stands within two lanes of it, to follow the blow, and while its mistrust is low. Never more often than the weapon charges.
    /// </summary>
    static void FireLance(Galaxy g, Side side, GalaxyFaction f)
    {
        var a = f.Ancient;
        if (!a.Has(AncientTech.FirstLance) || a.LanceCharge > 0 || a.Mistrust >= FireCeiling) return;
        Planet? best = null;
        var most = 0.0;
        foreach (var p in g.Planets)
        {
            if (p.Owner is not Side owner || !IsFaction(g, owner) || !AtWar(g, side, owner) || !Contact(g, side, owner)) continue;
            if (!CanFire(g, side, AncientTech.FirstLance, p.Id).Ok) continue;
            var threat = Threat(g, p, side);
            if (threat <= most || !g.Fleets.Values.Any(x => x.Side == side && x.At is int at && Around(g, p.Id).Contains(at))) continue;
            (best, most) = (p, threat);
        }
        if (best is not null) Fire(g, side, AncientTech.FirstLance, best.Id);
    }

    /// <summary>
    /// A fleet of its own at a ruin it knows, still to dig, that outweighs the guard by a fifth: it digs. A fleet already digging is left
    /// alone, unless enemies come near: it comes back whole.
    /// </summary>
    static bool DigHere(Galaxy g, Side side, Fleet fleet, HashSet<int> seen)
    {
        if (fleet.At is not int at || fleet.Dig is not null) return false;
        var planet = g.Planets[at];
        if (planet.Site is not { DugBy: null } || !KnowsSite(g, side, planet) || planet.Owner != side) return false;
        return DigPower(fleet) >= GuardFor(g, side, planet) * DigMargin && Menace(g, side, planet, seen) == 0 && Dig(g, side, fleet.Id).Ok;
    }

    /// <summary>
    /// A fleet with nothing to strike goes to a ruin of its own planets within two lanes that it knows and outweighs, to dig it; false when
    /// there is none. A ruin another fleet of the same side is already digging or heading for is left to it.
    /// </summary>
    static bool GoDig(Galaxy g, Side side, Fleet fleet, HashSet<int> seen)
    {
        if (fleet.At is not int at) return false;
        foreach (var id in Around(g, at).OrderBy(id => id))
        {
            var p = g.Planets[id];
            if (id == at || p.Owner != side || p.Site is not { DugBy: null } || !KnowsSite(g, side, p)) continue;
            if (DigPower(fleet) < GuardFor(g, side, p) * DigMargin || Heading(g, side, id) || FleetsAt(g, id, side).Count > 0) continue;
            if (Menace(g, side, p, seen) > 0 || !SafeRoute(g, side, at, id, seen)) continue;
            if (SendFleet(g, fleet.Id, id).Ok) return true;
        }
        return false;
    }
}
