// Nomads (not in the web version): small camps of the Errants between the capitals, to hold the
// great factions apart a while, and a caravan now and then between the Errants' planets. A camp
// is an Errant planet like their site, only weaker: a few ships that never leave it, no station.
// Whoever takes one has its mine and a planet nearer the front; leaving it alone costs nothing.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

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
            site.Owner = Faction.Errant;
            site.Camp = true;
            site.Mines = 1;
            AddShipsAt(g, Faction.Errant, site.Id, CampGarrison());
        }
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
