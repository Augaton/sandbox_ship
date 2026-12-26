// The free port (not in the web version): a neutral trading station at the middle of a standard
// skirmish's map, after the merchant docks of Empire at War's. Ships of a single camp around it
// take it as they would a zone control beacon (ZoneControl.Hold), and the camp that holds it hires
// its mercenaries for hardly more than the price of building them. It is a place, not an entity:
// nothing shoots at it, nothing runs into it, and it changes hands without ever falling.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class FreePorts
{
    /// <summary>What a mercenary costs the camp that holds the port, against building the same ship; Structures.MercenaryPremium without it.</summary>
    public const double Premium = 1.25;
    /// <summary>The room the station takes, its arms included: no structure goes on it.</summary>
    public const double Radius = 175;

    /// <summary>What the AI sends to the port at least, in ship value; and how much more than the foes it sees there.</summary>
    const double PartyMin = 500, PartyEdge = 1.2;
    /// <summary>The share of its idle warships' value a party may take: the rest stays home.</summary>
    const double PartyShare = 0.5;
    /// <summary>How far round the port the foes seen are reckoned.</summary>
    const double FoesReach = 900;

    /// <summary>The port of this battle, or null: zone control's beacons are not ports.</summary>
    public static Beacon? Of(World world) =>
        world.Mode.Kind == BattleMode.Standard && world.Mode.Beacons.Count > 0 ? world.Mode.Beacons[0] : null;

    /// <summary>Whether the side's camp holds the port.</summary>
    public static bool Held(World world, Side side) => Of(world)?.Holder is Side h && Allies(world, h, side);

    /// <summary>What a mercenary costs the side now, × the price of building it.</summary>
    public static double PremiumOf(World world, Side side) => Held(world, side) ? Premium : Structures.MercenaryPremium;

    public static void Setup(World world) => world.Mode.Beacons = [new Beacon(world.Width / 2, world.Height / 2)];

    public static void Update(World world, double dt)
    {
        if (Of(world) is not null) ZoneControl.Hold(world, dt);
    }

    /// <summary>
    /// Whether an AI's ship is on duty at the port: idle there, it stays, to take it and then to
    /// watch over it, until a wave or a threat to its station calls it.
    /// </summary>
    public static bool Posted(World world, Entity e) => Of(world) is { } port && Dist(e, port) <= ZoneControl.Radius;

    /// <summary>
    /// The AI sends a party to a port its camp does not hold, or whose hold is contested: the idle
    /// warships nearest to it, worth more than the foes it sees there with those already on their
    /// way, and never more than half of what waits at home. Not once it goes all in: the last wave
    /// takes everything.
    /// </summary>
    public static void Think(World world, FactionState f)
    {
        if (Of(world) is not { } port || f.AI is not { } ai || StationOf(world, f.Id) is null) return;
        if (Difficulties[ai.Difficulty].HomeOnly || world.Time >= Personalities.Defs[ai.Personality].AllInTime) return;
        if (Held(world, f.Id) && !port.Contested) return;
        var needed = Math.Max(PartyMin, Ai.FoesAround(world, f, port, FoesReach) * PartyEdge);
        var idle = new List<Entity>();
        foreach (var e in Ai.Warships(world, f))
        {
            var bound = e.Order is { Type: OrderType.AttackMove } o && Hypot(o.X - port.X, o.Y - port.Y) <= ZoneControl.Radius;
            if (bound || Posted(world, e)) needed -= Ai.ShipValue(e);
            // Scouts look around for raids, and a ship holding a spot for a mine stays there.
            else if (e.Order is null && e.Stance != Stance.Hold && e.Cls != ShipClass.Scout) idle.Add(e);
        }
        if (needed <= 0 || idle.Sum(Ai.ShipValue) * PartyShare < needed) return;
        var party = new List<Entity>();
        foreach (var e in idle.OrderBy(e => Dist(e, port)))
        {
            if (needed <= 0) break;
            party.Add(e);
            needed -= Ai.ShipValue(e);
        }
        foreach (var e in party) e.Stance = Stance.Defensive;
        Movement.IssueMove(world, party.Select(e => e.Id), port.X, port.Y, true);
    }
}
