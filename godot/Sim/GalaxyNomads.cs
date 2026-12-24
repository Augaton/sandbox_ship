// Nomads (not in the web version): small camps of the Errants between the capitals, to hold the
// great factions apart a while, and a caravan now and then between the Errants' planets. A camp
// is an Errant planet like their site, only weaker: a few ships that never leave it, no station.
// Whoever takes one has its mine and a planet nearer the front; leaving it alone costs nothing.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>
/// How present the nomads are in a new campaign. Few: a camp between each capital and its nearest
/// rival, the caravans, and a raid of the camps now and then (Galaxies.StartSmallRaid). Many: up to two
/// camps there, raids twice as often (Galaxies.FewRaidPace), and mercenaries camp near them (Galaxies.StartIncident). The numbers are those of the old yes (1) and no (0).
/// </summary>
public enum NomadLevel { Off, Few, Many }

public sealed partial class Galaxy
{
    /// <summary>The nomads this galaxy was made with (CampaignSetup.Nomads); an older save without it reads as Few if it has camps.</summary>
    public NomadLevel Nomads;
}

public sealed partial class Planet
{
    /// <summary>A nomad camp (GalaxyNomads.cs): an Errant planet with a small garrison, which a conquest makes an ordinary planet again.</summary>
    public bool Camp;
}

public static partial class Galaxies
{
    /// <summary>What a camp holds: about what guards a free planet two lanes from the capitals.</summary>
    static ShipCounts CampGarrison() => new() { [ShipClass.Frigate] = 3, [ShipClass.Support] = 1 };

    /// <summary>The ships of a caravan: slow, unarmed, and worth their price to whoever sinks them (Bounties).</summary>
    static ShipCounts CaravanShips() => new() { [ShipClass.Support] = 4 };

    /// <summary>Galaxy seconds before a caravan that never arrived is taken off the map.</summary>
    public const double CaravanTime = 900;

    /// <summary>
    /// A camp on the free planet halfway between each capital and its nearest rival (the planets
    /// on a shortest route between the two, the most even first, then the lowest number), none
    /// where they are less than two lanes apart. Nothing is drawn: the same galaxy, the same camps.
    /// </summary>
    static void PlaceCamps(Galaxy g, IReadOnlyList<int> capitals)
    {
        var hops = capitals.Select(c => Hops(g, [c])).ToList();
        int Away(int i, int j) => hops[i].GetValueOrDefault(capitals[j], int.MaxValue);
        var pairs = new SortedSet<(int, int)>();
        for (var i = 0; i < capitals.Count; i++)
        {
            var near = Enumerable.Range(0, capitals.Count).Where(j => j != i).OrderBy(j => Away(i, j)).ThenBy(j => j).Cast<int?>().FirstOrDefault();
            if (near is int j) pairs.Add((Math.Min(i, j), Math.Max(i, j)));
        }
        foreach (var (a, b) in pairs)
        {
            var d = Away(a, b);
            if (d is < 2 or int.MaxValue) continue;
            var site = g.Planets.Where(p => p.Owner is null && hops[a].TryGetValue(p.Id, out var ha) && hops[b].TryGetValue(p.Id, out var hb)
                    && ha + hb == d && Math.Abs(ha - hb) <= 1)
                .OrderBy(p => Math.Abs(hops[a][p.Id] - hops[b][p.Id])).ThenBy(p => p.Id).FirstOrDefault();
            if (site is null) continue;
            Camp(g, site);
            // Many: a second camp on the same road, away from the first, when the road is long enough for two.
            if (g.Nomads != NomadLevel.Many || d < 3) continue;
            var next = g.Planets.Where(p => p.Owner is null && p.Id != site.Id && hops[a].TryGetValue(p.Id, out var ha) && hops[b].TryGetValue(p.Id, out var hb) && ha + hb == d)
                .OrderBy(p => Neighbours(g, site.Id).Contains(p.Id)).ThenBy(p => Math.Abs(hops[a][p.Id] - hops[b][p.Id])).ThenBy(p => p.Id).FirstOrDefault();
            if (next is not null) Camp(g, next);
        }
    }

    static void Camp(Galaxy g, Planet site)
    {
        site.Owner = Faction.Errant;
        site.Camp = true;
        site.Mines = 1;
        AddShipsAt(g, Faction.Errant, site.Id, CampGarrison());
    }

    /// <summary>The ships of a camp's raiding band: less than the Errants' war band (Spoils), and no more than a frontier garrison.</summary>
    static ShipCounts CampBand(double time) => (time / 60) switch
    {
        < 12 => new() { [ShipClass.Frigate] = 2 },
        < 25 => new() { [ShipClass.Frigate] = 3 },
        _ => new() { [ShipClass.Frigate] = 3, [ShipClass.Battlecruiser] = 1 },
    };

    /// <summary>
    /// A raid in progress: a band announced or out of its camp, or any Errant fleet that is not a garrison or a caravan,
    /// away from the Errants' planets. Only one camp raid at a time.
    /// </summary>
    static bool CampRaidBusy(Galaxy g) =>
        g.Ongoing.Exists(i => i.Kind == IncidentKind.WarBand && g.Planets[i.Planet].Camp)
        || g.Fleets.Values.Any(f => f.Side == Faction.Errant && !(f.At is int at && g.Planets[at].Owner == Faction.Errant)
            && !g.Ongoing.Exists(i => i.Kind == IncidentKind.Caravan && i.Fleet == f.Id));

    /// <summary>
    /// The raids a camp may send: from each camp, at the planet next to it of a galaxy faction that lies nearest
    /// (the player's or an AI's, whatever it holds there: the band aims badly), unless a raid has just pillaged it
    /// (Disturbed). None while one is on.
    /// </summary>
    static List<(Planet Camp, Planet Target)> CampRaids(Galaxy g)
    {
        if (CampRaidBusy(g)) return [];
        var raids = new List<(Planet, Planet)>();
        foreach (var camp in g.Planets.Where(p => p.Camp && p.Owner == Faction.Errant && !BattleAt(g, p.Id)))
        {
            var target = Neighbours(g, camp.Id).Select(n => g.Planets[n]).Where(n => Held(g, n.Id) && !BattleAt(g, n.Id) && !Disturbed(g, n.Id) && !g.Ongoing.Exists(i => i.Other == n.Id))
                .OrderBy(n => Math.Abs(n.X - camp.X) + Math.Abs(n.Y - camp.Y)).ThenBy(n => n.Id).FirstOrDefault();
            if (target is not null) raids.Add((camp, target));
        }
        return raids;
    }

    /// <summary>The company's ships wait this many galaxy seconds for someone to hire them.</summary>
    public const double MercenaryTime = 240;

    /// <summary>
    /// Where a company of mercenaries may camp: a planet of a galaxy faction within two lanes of a camp, with
    /// nothing else going on there. One company at a time. None without camps.
    /// </summary>
    static List<int> MercenarySites(Galaxy g)
    {
        if (g.Nomads != NomadLevel.Many || g.Ongoing.Exists(i => i.Kind == IncidentKind.Mercenaries)) return [];
        var camps = g.Planets.Where(p => p.Camp && p.Owner == Faction.Errant).Select(p => p.Id).ToList();
        if (camps.Count == 0) return [];
        var near = Hops(g, camps);
        return g.Planets.Where(p => Held(g, p.Id) && near.GetValueOrDefault(p.Id, int.MaxValue) <= 2 && !BattleAt(g, p.Id)
            && !g.Ongoing.Exists(i => i.Planet == p.Id || i.Other == p.Id)).Select(p => p.Id).ToList();
    }

    /// <summary>The company at a planet, if mercenaries wait there.</summary>
    public static Incident? CompanyAt(Galaxy g, int planet) =>
        g.Ongoing.Find(i => i.Kind == IncidentKind.Mercenaries && i.Planet == planet);

    /// <summary>What a company costs `side`: the price of its ships for its race, to the 50.</summary>
    public static double MercenaryPrice(Galaxy g, Side side, ShipCounts ships) =>
        Math.Ceiling(ships.Sum(s => s.Value * Data.Ships.Cost(s.Key, RaceOf(g, side))) / 50) * 50;

    /// <summary>Whether `side` may hire the company at `planet` now, and if not, why.</summary>
    public static Result CanHire(Galaxy g, Side side, int planet)
    {
        if ((uint)planet >= (uint)g.Planets.Count || !g.Factions.TryGetValue(side, out var f) || f.Eliminated) return Result.Fail("Ordre invalide");
        if (CompanyAt(g, planet) is not { } company) return Result.Fail("Pas de mercenaires ici");
        if (g.Planets[planet].Owner != side) return Result.Fail("Pas votre planète");
        if (BattleAt(g, planet)) return Result.Fail("Bataille en cours");
        // Hired ships count against the cap as built ones do.
        var weight = 0L;
        foreach (var (cls, n) in company.Ships) weight += (long)n * ShipWeight(cls);
        if (OverCap(g, side, (int)Math.Min(weight, int.MaxValue)) is { } over) return over;
        if (f.Credits < MercenaryPrice(g, side, company.Ships)) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>`side` pays and the company joins the fleet at its planet at once.</summary>
    public static Result Hire(Galaxy g, Side side, int planet)
    {
        var r = CanHire(g, side, planet);
        if (!r.Ok) return r;
        var company = CompanyAt(g, planet)!;
        g.Factions[side].Credits -= MercenaryPrice(g, side, company.Ships);
        AddShipsAt(g, side, planet, company.Ships);
        g.Ongoing.Remove(company);
        g.Events.Add(new IncidentEnded(IncidentKind.Mercenaries, planet, -1, side));
        return Result.OK;
    }

    /// <summary>Price of hiring one order of a class: the build price times the premium (Structures.MercenaryPremium).</summary>
    public static double HireShipPrice(Galaxy g, Planet planet, ShipClass cls) =>
        Js.Round(BuildPrice(g, planet, GalaxyBuild.Ship(cls)) * Structures.MercenaryPremium);

    /// <summary>Whether the side can hire this class at the planet now: a station of the right level, no battle, the credits.</summary>
    public static Result CanHireShip(Galaxy g, Side side, int planetId, ShipClass cls)
    {
        if (!g.Factions.TryGetValue(side, out var f) || g.Planets[planetId] is not { } planet || planet.Owner != side) return Result.Fail("Planète non contrôlée");
        if (!Structures.Hirable(cls)) return Result.Fail("Pas de mercenaires de cette classe");
        var yard = Shipyard(planet, cls);
        if (!yard.Ok) return yard;
        if (BattleAt(g, planetId)) return Result.Fail("Bataille en cours");
        if (OverCap(g, side, OrderWeight(GalaxyBuild.Ship(cls))) is { } full) return full;
        if (f.Credits < HireShipPrice(g, planet, cls)) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>`side` pays the premium and the ships are delivered at once, as a built order would be.</summary>
    public static Result HireShip(Galaxy g, Side side, int planetId, ShipClass cls)
    {
        var r = CanHireShip(g, side, planetId, cls);
        if (!r.Ok) return r;
        var planet = g.Planets[planetId];
        g.Factions[side].Credits -= HireShipPrice(g, planet, cls);
        Deliver(g, planet, new ShipCounts { [cls] = Data.Ships.Defs[cls].Squad ?? 1 }, []);
        g.Events.Add(new PlanetBuilt(planetId, side, Data.Ships.OrderName(cls), true));
        return Result.OK;
    }

    /// <summary>Lanes a caravan's leg should cross at least, if the map has one that long: it must be a leg worth ambushing.</summary>
    const int CaravanReach = 3;

    /// <summary>
    /// The ordered pairs of Errant planets, a camp at one end, a caravan may go between, the long
    /// ones if there are any; none while one is under way or a battle holds the planet.
    /// </summary>
    static List<(int From, int To)> CaravanLegs(Galaxy g)
    {
        if (!g.Planets.Exists(p => p.Camp) || g.Ongoing.Exists(i => i.Kind == IncidentKind.Caravan)) return [];
        var legs = new List<(int From, int To, int Lanes)>();
        foreach (var a in g.Planets.Where(a => a.Owner == Faction.Errant && !BattleAt(g, a.Id)))
        {
            var hops = Hops(g, [a.Id]);
            foreach (var b in g.Planets.Where(b => b.Owner == Faction.Errant && b.Id != a.Id && (a.Camp || b.Camp))) legs.Add((a.Id, b.Id, hops.GetValueOrDefault(b.Id)));
        }
        var far = legs.Where(l => l.Lanes >= CaravanReach).ToList();
        return (far.Count > 0 ? far : legs).Select(l => (l.From, l.To)).ToList();
    }

    /// <summary>A caravan sets out from one Errant planet for another, out of the dark; nothing if no route is open.</summary>
    public static void SendCaravan(Galaxy g, int from, int to)
    {
        var f = new Fleet { Id = g.NextId++, Side = Faction.Errant, Ships = CaravanShips(), At = from, From = from, Came = from, ArrivedAt = g.Time };
        g.Fleets[f.Id] = f;
        if (!SendFleet(g, f.Id, to).Ok)
        {
            g.Fleets.Remove(f.Id);
            return;
        }
        g.Ongoing.Add(new Incident { Kind = IncidentKind.Caravan, Planet = from, Other = to, Remaining = CaravanTime, Fleet = f.Id });
        g.Events.Add(new IncidentStarted(IncidentKind.Caravan, from, to));
    }

    /// <summary>
    /// A caravan is over once its fleet is gone: sunk, or merged into the garrison it came to.
    /// Past its time it is taken off the map, unless a battle holds it.
    /// </summary>
    static bool EndCaravan(Galaxy g, Incident caravan, double dt)
    {
        if (g.Fleets.TryGetValue(caravan.Fleet, out var fleet))
        {
            if ((caravan.Remaining -= dt) > 0 || fleet.BattleId is not null) return false;
            g.Fleets.Remove(fleet.Id);
        }
        g.Events.Add(new IncidentEnded(IncidentKind.Caravan, caravan.Planet, caravan.Other));
        return true;
    }
}
