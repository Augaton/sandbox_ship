// Attrition: no income and no bounty, so nothing is built (Modes.HasEconomy): every side gets the
// same free fleet before its station at the start, then every Interval seconds, bigger and heavier
// as the battle goes on. What is lost is lost for good; the last camp with a station wins, as in
// a skirmish. The lobby's wave strength scales the reinforcements (SkirmishOptions.WaveStrength).
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class Attrition
{
    /// <summary>Seconds between two reinforcements; the first comes at once.</summary>
    public const double Interval = 60;
    /// <summary>Ships of one reinforcement at most: past what that many could spend, they get bigger instead.</summary>
    const int MaxShips = 16;
    /// <summary>A side with this many warships flying gets no more until it has lost some.</summary>
    public const int Cap = 60;

    /// <summary>Its credits gone, and the first reinforcement due at once.</summary>
    public static void Setup(World world)
    {
        foreach (var f in world.Factions.Values) f.Credits = 0;
        world.Mode.NextWave = 0;
    }

    /// <summary>Value of reinforcement `wave`'s ships at the usual strength: it grows with each.</summary>
    public static double Budget(int wave) => 1500 + 500 * (wave - 1);

    /// <summary>The classes a reinforcement draws from: bigger hulls join as they go on, dreadnoughts from the tenth. No unique hull (titan, leviathan).</summary>
    static ShipClass[] Roster(int wave) => wave switch
    {
        < 3 => [ShipClass.Scout, ShipClass.Corvette, ShipClass.Frigate, ShipClass.Bomber, ShipClass.Support],
        < 6 => [ShipClass.Corvette, ShipClass.Frigate, ShipClass.Bomber, ShipClass.Support, ShipClass.Torpedo, ShipClass.Battlecruiser, ShipClass.Artillery, ShipClass.Rammer],
        < 10 => [ShipClass.Frigate, ShipClass.Bomber, ShipClass.Support, ShipClass.Torpedo, ShipClass.Battlecruiser, ShipClass.Artillery,
            ShipClass.Bulwark, ShipClass.Carrier, ShipClass.Jammer, ShipClass.Stealth, ShipClass.Rammer],
        _ => [ShipClass.Frigate, ShipClass.Support, ShipClass.Torpedo, ShipClass.Battlecruiser, ShipClass.Artillery,
            ShipClass.Bulwark, ShipClass.Carrier, ShipClass.Jammer, ShipClass.Stealth, ShipClass.Rammer, ShipClass.Dreadnought],
    };

    /// <summary>
    /// Reinforcement `wave`'s ships, drawn at random from its roster until its budget (× the
    /// lobby's strength) is spent or MaxShips are in; each worth at least the share of the budget
    /// two caps would leave it. Drawn once, the same for every side.
    /// </summary>
    public static ShipCounts Compose(World world, int wave)
    {
        var budget = Budget(wave) * Survival.Strength(world);
        var roster = Roster(wave);
        var floor = budget / (2.0 * MaxShips);
        var pool = roster.Where(c => Ships.Weight(c) >= floor).ToArray();
        if (pool.Length == 0) pool = roster;
        var ships = new ShipCounts();
        for (var n = 0; n < MaxShips; n++)
        {
            var fits = pool.Where(c => Ships.Weight(c) <= budget).ToArray();
            if (fits.Length == 0) break;
            var c = fits[(int)Math.Floor(Rand(world) * fits.Length)];
            ships.Increase(c);
            budget -= Ships.Weight(c);
        }
        return ships;
    }

    /// <summary>When one is due, the next reinforcement, before every station still standing whose side flies fewer than Cap warships.</summary>
    public static void Update(World world)
    {
        var m = world.Mode;
        if (world.Time < m.NextWave) return;
        m.Wave++;
        m.NextWave = world.Time + Interval;
        var ships = Compose(world, m.Wave);
        foreach (var f in world.Factions.Values)
        {
            if (f.Race == Faction.Errant || StationOf(world, f.Id) is not { } station) continue;
            if (world.Entities.Count(e => e.Side == f.Id && e.Kind == EntityKind.Ship && !e.Launched && !e.Pod) >= Cap) continue;
            var toward = Math.Atan2(world.Height / 2 - station.Y, world.Width / 2 - station.X);
            Battle.PlaceShips(world, new BattleSide { Side = f.Id, Ships = ships },
                station.X + Math.Cos(toward) * 600, station.Y + Math.Sin(toward) * 600, toward);
        }
    }
}
