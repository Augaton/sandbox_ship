// Convoy: team 2 escorts a transport from its side of the map to the first station of team 1,
// which must destroy it or hold until the clock runs out. The transport goes by itself, at a
// crawl, while ships of its camp are around it and none of the other's: a foe beside it halts
// it, and so does the lack of an escort. It delivers in front of the defending station. Losing
// every station loses, for either side, as in the standard rules. Each side starts with a fleet
// and a level 2 station, without terrain; the defense keeps its two guard platforms, the escort
// has none (Scenario.GiveGuards), and the goal lies within the defending station's guns.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

/// <summary>What the convoy's transport does: waits for an escort, goes, or is held by foes around it.</summary>
public enum ConvoyRun { Halted, Moving, Contested }

public static class Convoys
{
    public const int Defenders = Assault.Defenders, Escorts = Assault.Attackers;
    /// <summary>Both sides' stations: hulls big enough to fight over the transport within the clock.</summary>
    public const int StartLevel = 2;
    /// <summary>The transport's pace, × its class's top speed (Modes.Pace): 15 a second, some 4 min from end to end of a medium map unopposed.</summary>
    public const double Pace = 0.3;
    /// <summary>Ships this close to the transport count: its camp's to move it, the other's to halt it.</summary>
    public const double Radius = 450;
    /// <summary>
    /// The goal lies this far before the defending station, towards the transport, under its guns
    /// and its platforms'; the transport delivers this close to it. At 800, out of their reach, the
    /// escort delivered in 12 games of 12 between AIs, in 5 min (2026-11-24).
    /// </summary>
    public const double Short = 500, Arrive = 150;
    /// <summary>
    /// The transport's hull and shields, × its class's: it must outlast a wave or two, its parts
    /// (engines, hangars) being as frail as ever. With the defense on the goal and the stronger
    /// escort, × 3 gave the escort 7 games of 18, × 4 9 of 18, none drawn, the median at 9 min,
    /// before the AI took its research first (2026-11-24; see EscortIncome).
    /// </summary>
    public const double Armor = 4;
    /// <summary>
    /// Credits per second each escorting side gets on top of its station and mines, while its
    /// station stands, as an assault's attackers do: the defense builds all it can on the goal,
    /// the escort must feed a moving fight. Once every AI took its research first, the escort won
    /// 2 games of 18 without it; 15 of 24 with 2, 17 of 24 with 3, 14 of 18 with 8, 18 of 18 with
    /// 25 (2026-11-24). The balance tips fast: measure again when the AI's economy changes.
    /// </summary>
    public const double EscortIncome = 2.5;
    /// <summary>The escort's AI keeps its idle warships this far ahead of the transport.</summary>
    const double Lead = 250;
    /// <summary>
    /// The defense's AI keeps its idle warships on the goal, under its platforms and its station's
    /// guns, and throws them at the transport once it is this close to the goal. Going out to meet
    /// it (its waves, its idle ships from a quarter of the way, then from 1 800 of the goal), it
    /// fought the escort and the transport's craft out of its guns' reach and lost: 11 deliveries
    /// of 12 or more, whatever the transport's armor (2026-11-24).
    /// </summary>
    const double Engage = 900;

    static readonly (ShipClass Cls, int Count)[] Guard =
        [(ShipClass.Frigate, 4), (ShipClass.Torpedo, 2), (ShipClass.Battlecruiser, 1), (ShipClass.Bomber, 3)];
    // The escort comes stronger than the guard, which has its platforms, its station's guns and all
    // it builds on the goal: as strong, it lost 14 games of 18; with two frigates, a torpedo boat, a
    // battlecruiser and a support more, 11. A bulwark more, a wall parked on the transport's way,
    // held it up: 15 (2026-11-24).
    static readonly (ShipClass Cls, int Count)[] Escort =
        [(ShipClass.Frigate, 6), (ShipClass.Torpedo, 3), (ShipClass.Battlecruiser, 2), (ShipClass.Support, 2)];

    /// <summary>
    /// Each side's fleet before its station, towards the map's middle; the transport before the
    /// first escorting station, towards the first defending one, whose front is the goal.
    /// </summary>
    public static void Setup(World world, int minutes)
    {
        var m = world.Mode;
        m.Deadline = minutes * 60;
        foreach (var f in world.Factions.Values)
        {
            if (StationOf(world, f.Id) is not { } station) continue;
            var toward = Math.Atan2(world.Height / 2 - station.Y, world.Width / 2 - station.X);
            var ships = new ShipCounts();
            foreach (var (cls, n) in f.Team == Defenders ? Guard : Escort) ships.Increase(cls, n);
            Battle.PlaceShips(world, new BattleSide { Side = f.Id, Ships = ships },
                station.X + Math.Cos(toward) * 600, station.Y + Math.Sin(toward) * 600, toward);
        }
        var home = world.Factions.Values.Where(f => f.Team == Escorts).Select(f => StationOf(world, f.Id)).OfType<Entity>().FirstOrDefault();
        var target = world.Factions.Values.Where(f => f.Team == Defenders).Select(f => StationOf(world, f.Id)).OfType<Entity>().FirstOrDefault();
        if (home is null || target is null) return;
        var heading = Math.Atan2(target.Y - home.Y, target.X - home.X);
        var t = SpawnShip(world, home.Side, ShipClass.Carrier, home.X + Math.Cos(heading) * 350, home.Y + Math.Sin(heading) * 350, heading);
        t.MaxHull *= Armor;
        t.Hull = t.MaxHull;
        t.MaxShield *= Armor;
        t.Shield = t.MaxShield;
        // It never runs after what it fights: it goes where the mode sends it.
        t.Stance = Stance.Hold;
        m.Convoy = t.Id;
        (m.FromX, m.FromY) = (t.X, t.Y);
        (m.GoalX, m.GoalY) = (target.X - Math.Cos(heading) * Short, target.Y - Math.Sin(heading) * Short);
    }

    /// <summary>The transport while it flies; null once it is down, or without one.</summary>
    public static Entity? Transport(World world) => world.Mode.Convoy >= 0 ? world.Entities.Get(world.Mode.Convoy) : null;

    /// <summary>
    /// The clock's warnings and the escort's income, as in an assault; then the transport: held while a foe ship is around
    /// it, going for the goal while one of its camp is (and none of the other), waiting otherwise.
    /// Hangar craft count for neither, the transport's own included. Whatever order it was given,
    /// the mode's stands.
    /// </summary>
    public static void Update(World world, double dt)
    {
        var m = world.Mode;
        var left = m.Deadline - world.Time;
        foreach (var warn in new[] { 300.0, 60.0 })
        {
            if (left <= warn && left + dt > warn) world.Events.Add(new ClockWarning(warn));
        }
        foreach (var f in world.Factions.Values)
        {
            if (f.Team != Escorts || f.StationId is null) continue;
            f.Credits += EscortIncome * dt;
            f.Stats.Earned += EscortIncome * dt;
        }
        if (Transport(world) is not { } t) return;
        bool escorted = false, held = false;
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Launched || e.Pod || e.Id == t.Id || Dist(e, t) > Radius) continue;
            if (Allies(world, e.Side, t.Side)) escorted = true;
            else if (Foes(world, e.Side, t.Side)) held = true;
        }
        m.Run = held ? ConvoyRun.Contested : escorted ? ConvoyRun.Moving : ConvoyRun.Halted;
        if (m.Run == ConvoyRun.Moving)
        {
            var going = t.Order is { Type: OrderType.Move } o && Hypot(o.X - m.GoalX, o.Y - m.GoalY) < Arrive;
            if (!going) Movement.IssueMove(world, [t.Id], m.GoalX, m.GoalY);
        }
        else if (t.Order is not null) Movement.IssueStop(world, [t.Id]);
        var total = Hypot(m.GoalX - m.FromX, m.GoalY - m.FromY);
        var gap = Hypot(m.GoalX - t.X, m.GoalY - t.Y);
        m.Progress = total <= 0 ? 1 : Math.Clamp(1 - gap / total, 0, 1);
        if (gap <= Arrive) m.Delivered = true;
    }

    /// <summary>
    /// The transport delivered: its camp wins. Down: the defense wins. Time up: the first defender
    /// still holding a station wins with its team. Until then, the standard rules hold.
    /// </summary>
    public static bool Decide(World world)
    {
        var m = world.Mode;
        if (m.Delivered && (Transport(world)?.Side ?? world.Factions.Values.FirstOrDefault(f => f.Team == Escorts)?.Id) is Side by)
        {
            Modes.Win(world, by);
            return true;
        }
        // Counted in place, as the victory check that asks every step: the first defender, and the first holding a station.
        FactionState? first = null, holder = null;
        foreach (var f in world.Factions.Values)
        {
            if (f.Team != Defenders) continue;
            first ??= f;
            if (f.StationId is null) continue;
            holder = f;
            break;
        }
        if (m.Convoy >= 0 && Transport(world) is null && (holder ?? first) is { } stopper)
        {
            Modes.Win(world, stopper.Id);
            return true;
        }
        if (world.Time < m.Deadline || holder is null) return false;
        Modes.Win(world, holder.Id);
        return true;
    }

    /// <summary>
    /// Neither side's AI sends waves (Modes.WaveTarget). The escort's keeps its idle warships ahead
    /// of the transport on its way, on attack-move; the defense's gathers them on the goal, and
    /// throws them at the transport once it comes within Engage of it.
    /// </summary>
    public static void Think(World world, FactionState f)
    {
        if (Transport(world) is not { } t) return;
        var m = world.Mode;
        var gap = Hypot(m.GoalX - t.X, m.GoalY - t.Y);
        if (f.Team == Escorts)
        {
            var lead = Math.Min(Lead, gap);
            var (x, y) = gap <= 1 ? (t.X, t.Y) : (t.X + (m.GoalX - t.X) / gap * lead, t.Y + (m.GoalY - t.Y) / gap * lead);
            var idle = Modes.Idle(world, f, e => e.Id != t.Id && Hypot(e.X - x, e.Y - y) > Radius / 2);
            if (idle.Count > 0) Movement.IssueMove(world, idle, x, y, true);
        }
        else if (f.Team == Defenders && gap < Engage)
        {
            // On attack-move, fighting the escort on the way: told to attack the transport itself,
            // the whole defense shot it down at three quarters of the way whatever its armor, its
            // escort firing on ships that never answered (14 games of 18 to the defense).
            var idle = Modes.Idle(world, f);
            if (idle.Count > 0) Movement.IssueMove(world, idle, t.X, t.Y, true);
        }
        else if (f.Team == Defenders)
        {
            var idle = Modes.Idle(world, f, e => Hypot(e.X - m.GoalX, e.Y - m.GoalY) > Radius / 2);
            if (idle.Count > 0) Movement.IssueMove(world, idle, m.GoalX, m.GoalY, true);
        }
    }
}
