// What a side has left idle on the galaxy map: fleets docked and doing nothing, planets that can
// build and have nothing queued. Read-only, so that the HUD asks them of a host's galaxy and of a
// network client's replica alike (the snapshot carries a side's own queues and fleets).
namespace SandboxShip.Sim;

public static partial class Galaxies
{
    /// <summary>
    /// The side's idle fleets, by id: docked at a planet, not fighting nor in formation, with a ship or a hero.
    /// A fleet on a lane, or one in a battle, is not idle.
    /// </summary>
    public static List<Fleet> IdleFleets(Galaxy g, Side side) =>
        [.. g.Fleets.Values.Where(f => f.Side == side && f.At is not null && f.BattleId is null && f.HeldUntil is null && f.Training is null && f.Dig is null && Battle.CountShips(f.Ships) + f.Heroes.Count > 0).OrderBy(f => f.Id)];

    /// <summary>
    /// The side's planets that can build and build nothing, by id: a station, no battle over it, and
    /// an empty ships queue, an empty buildings queue and no ship kept in production.
    /// </summary>
    public static List<Planet> EmptyQueues(Galaxy g, Side side) =>
        [.. g.Planets.Where(p => p.Owner == side && p.Station > 0 && p.Units.Count == 0 && p.Buildings.Count == 0 && p.Repeat.Count == 0 && !BattleAt(g, p.Id))];
}
