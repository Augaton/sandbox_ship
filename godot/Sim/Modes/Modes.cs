// Battle modes beyond the standard one (not in the web version): what each keeps track of,
// what it tells the view, and the hooks the simulation calls. Each mode's rules are in a file
// of their own; in the standard mode every hook does nothing.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

/// <summary>A beacon of the zone control mode: who holds it, and who is taking it.</summary>
public sealed class Beacon(double x, double y) : IPoint
{
    public double X { get; set; } = x;
    public double Y { get; set; } = y;
    /// <summary>Whose it is: it scores for that side's camp. Null: nobody's yet, or no longer.</summary>
    public Side? Holder;
    /// <summary>The side whose ships are taking it, or hold it, and how far they are, 0 to 1.</summary>
    public Side? Claim;
    public double Progress;
    /// <summary>Ships of two camps or more around it: nothing moves until one is left.</summary>
    public bool Contested;
}

/// <summary>
/// What the battle mode keeps track of, as plain data that a network snapshot can carry; the
/// fields of the other modes keep their defaults.
/// </summary>
public sealed class ModeState
{
    public BattleMode Kind;
    /// <summary>Survival: waves sent so far, and the last one beaten (every Errant down).</summary>
    public int Wave, Cleared;
    /// <summary>Survival: world time the next wave comes.</summary>
    public double NextWave = double.PositiveInfinity;
    /// <summary>Survival: each seat's score and what made it.</summary>
    public Dictionary<Side, SurvivalTally> Tallies = [];
    /// <summary>Survival: how long the team held, once it is over; 0 until then.</summary>
    public double Held;
    /// <summary>Survival: the bosses still flying, by entity id (the host's business, not the view's).</summary>
    public HashSet<int> BossIds = [];
    /// <summary>Zones: the score that wins.</summary>
    public int ZoneTarget;
    public List<Beacon> Beacons = [];
    /// <summary>Zones: points of each side; a team's score is the sum of its sides'.</summary>
    public Dictionary<Side, double> Scores = [];
    /// <summary>Assault: world time the defenders must hold out until.</summary>
    public double Deadline = double.PositiveInfinity;
    /// <summary>Regicide: each side's flagship still flying, by entity id.</summary>
    public Dictionary<Side, int> Flagships = [];
    /// <summary>Regicide, after sudden death: the hull and the shields each flagship is held down to, never mended again; colossus hunt, the colossus's, from the start (the host's business, not the view's).</summary>
    public Dictionary<int, double> Worn = [], WornShields = [];
    /// <summary>Regicide: the ships each AI keeps around its flagship (the AI's own business, not the view's).</summary>
    public Dictionary<Side, List<int>> Escorts = [];
    /// <summary>Colossus hunt: the camp that struck the quarry down, once it falls; the win is decided from it (the host's business, not the view's).</summary>
    public Side? Hunter;
    /// <summary>Convoy: the transport, by entity id; -1 without one. Its deadline is Deadline.</summary>
    public int Convoy = -1;
    /// <summary>Convoy: where it delivers, and how far along it is, 0 to 1.</summary>
    public double GoalX, GoalY, Progress;
    /// <summary>Convoy: what it does at the moment.</summary>
    public ConvoyRun Run;
    /// <summary>Convoy: where it set out from, and whether it reached the goal (the host's business, not the view's).</summary>
    public double FromX, FromY;
    public bool Delivered;
}

/// <summary>Survival: wave `Wave` comes in at (X, Y), with a boss of that class or none.</summary>
public sealed record WaveIncoming(int Wave, double X, double Y, ShipClass? Boss) : SimEvent;
/// <summary>Survival: no Errant left, up to wave `Wave`, beaten `Ahead` seconds before the next one was due.</summary>
public sealed record WaveCleared(int Wave, int Ahead = 0) : SimEvent;
/// <summary>Zones: beacon number `Beacon` is `Side`'s now.</summary>
public sealed record BeaconTaken(int Beacon, Side Side) : SimEvent;
/// <summary>Zones: `Side` lost beacon number `Beacon`, which is nobody's now.</summary>
public sealed record BeaconLost(int Beacon, Side Side) : SimEvent;
/// <summary>Regicide: `Side`'s flagship fell at (X, Y); everything of that side blows up with it.</summary>
public sealed record FlagshipLost(Side Side, double X, double Y) : SimEvent;
/// <summary>Assault: `Left` seconds before the defenders have held. Regicide: `Left` seconds before sudden death, 0 when it falls.</summary>
public sealed record ClockWarning(double Left) : SimEvent;

public static class Modes
{
    /// <summary>
    /// The optional raid colossus only in the modes it does not upset: it would sit on a beacon, in
    /// the attackers' way, or among the waves. The colossus hunt has its own, so it is not a toggle there.
    /// </summary>
    public static bool AllowsRaid(BattleMode mode) => mode is BattleMode.Standard or BattleMode.Regicide;

    /// <summary>The mode that always has a colossus, where the raid puts it, as its prey: the colossus hunt.</summary>
    public static bool Quarry(BattleMode mode) => mode == BattleMode.ColossusHunt;

    /// <summary>A neutral colossus is in play, optional (a raid) or mandatory (the hunt): the AI treats it the same way, and both need the Errants' side.</summary>
    public static bool AnyColossus(BattleMode mode) => AllowsRaid(mode) || Quarry(mode);

    /// <summary>Whether the set-up calls for the Errants' side (3): survival's waves, the hunt's colossus, or a raid turned on.</summary>
    public static bool UsesErrant(SkirmishOptions o) => o.Mode == BattleMode.Survival || Quarry(o.Mode) || (o.Raid && AllowsRaid(o.Mode)) || (o.Events && AllowsEvents(o.Mode));

    public static bool AllowsEvents(BattleMode mode) => mode is BattleMode.Standard or BattleMode.Regicide or BattleMode.ColossusHunt;

    /// <summary>Whether sides earn credits: from their station, their mines and the ships they bring down. Not in attrition.</summary>
    public static bool HasEconomy(BattleMode mode) => mode != BattleMode.Attrition;

    /// <summary>The modes played as a defense (team 1) against an attack (team 2), each down its side of the map.</summary>
    public static bool TwoSided(BattleMode mode) => mode is BattleMode.Assault or BattleMode.Convoy;

    /// <summary>Modes where a side holds out against what comes at it, against the clock or wave after wave: too short for a dear station level to pay.</summary>
    public static bool HoldsOut(BattleMode mode) => TwoSided(mode) || mode == BattleMode.Survival;

    /// <summary>The level a seat's station starts at.</summary>
    public static int StartLevel(SkirmishOptions o, Slot s) => o.Mode switch
    {
        BattleMode.Assault => Assault.StartLevel(s),
        BattleMode.Convoy => Convoys.StartLevel,
        _ => 1,
    };

    /// <summary>A mode's own pace for one of its ships, × its top speed: the convoy's transport crawls (Convoys.Pace).</summary>
    public static double Pace(World world, Entity e) => world.Script is { } script ? script.Pace(e) : world.Mode.Kind == BattleMode.Convoy && e.Id == world.Mode.Convoy ? Convoys.Pace : 1;

    /// <summary>Last of a skirmish's making, once stations, labs and raid are in place.</summary>
    public static void Setup(World world, SkirmishOptions o)
    {
        world.Mode.Kind = o.Mode;
        switch (o.Mode)
        {
            case BattleMode.Survival: Survival.Setup(world); break;
            case BattleMode.Zones: ZoneControl.Setup(world, o.ZoneTarget); break;
            case BattleMode.Assault: Assault.Setup(world, o.AssaultMinutes); break;
            case BattleMode.Regicide: Regicide.Setup(world); break;
            case BattleMode.ColossusHunt: ColossusHunt.Setup(world); break;
            case BattleMode.Convoy: Convoys.Setup(world, o.AssaultMinutes); break;
            case BattleMode.Attrition: Attrition.Setup(world); break;
        }
    }

    /// <summary>Every step, once the dead are removed and before the victory check; nothing more once the battle is decided.</summary>
    public static void Update(World world, double dt)
    {
        if (world.Winner is not null) return;
        if (world.Script is { } script)
        {
            script.Update(dt);
            return;
        }
        switch (world.Mode.Kind)
        {
            case BattleMode.Survival: Survival.Update(world, dt); break;
            case BattleMode.Zones: ZoneControl.Update(world, dt); break;
            case BattleMode.Assault: Assault.Update(world, dt); break;
            case BattleMode.Regicide: Regicide.Update(world, dt); break;
            case BattleMode.ColossusHunt: ColossusHunt.Update(world); break;
            case BattleMode.Convoy: Convoys.Update(world, dt); break;
            case BattleMode.Attrition: Attrition.Update(world); break;
        }
    }

    /// <summary>
    /// Asked first by the victory check: true when the mode decided the battle, or has rules
    /// of its own in place of the last station standing (survival, regicide).
    /// </summary>
    public static bool Decide(World world) => world.Script is not null || world.Mode.Kind switch
    {
        BattleMode.Survival => Survival.Decide(world),
        BattleMode.Zones => ZoneControl.Decide(world),
        BattleMode.Assault => Assault.Decide(world),
        BattleMode.Regicide => Regicide.Decide(world),
        BattleMode.ColossusHunt => ColossusHunt.Decide(world),
        BattleMode.Convoy => Convoys.Decide(world),
        _ => false,
    };

    /// <summary>
    /// Whether a side and all its allies are out of the battle, before it is over: no station
    /// left among them, or in regicide no flagship.
    /// </summary>
    public static bool Out(World world, Side side)
    {
        if (world.Mode.Kind == BattleMode.Regicide) return !world.Mode.Flagships.Keys.Any(s => Allies(world, s, side));
        foreach (var f in world.Factions.Values) if (f.StationId is not null && Allies(world, f.Id, side)) return false;
        return true;
    }

    internal static void Win(World world, Side side)
    {
        world.Winner = side;
        world.Events.Add(new Victory(side, TeamOf(world, side)));
    }

    /// <summary>
    /// What the skirmish AI sends its waves at, given the nearest foe station: none for assault
    /// defenders, who hold; in regicide, the nearest foe flagship once no foe station is left or
    /// the battle drags on; in the colossus hunt, the colossus while it stands (its kill is the win);
    /// in a convoy, none: the defense holds and the escort keeps by the transport (Convoys.Think).
    /// </summary>
    public static Entity? WaveTarget(World world, FactionState f, Entity? enemy) => world.Mode.Kind switch
    {
        BattleMode.Regicide => world.Time >= Regicide.AllIn ? Regicide.Prey(world, f) ?? enemy : enemy ?? Regicide.Prey(world, f),
        BattleMode.Assault when f.Team == Assault.Defenders => null,
        BattleMode.ColossusHunt => ColossusHunt.Colossus(world) ?? enemy,
        BattleMode.Convoy => null,
        _ => enemy,
    };

    /// <summary>
    /// A ship everyone knows the place of, in sight or not: regicide's flagships, the hunt's
    /// colossus, the convoy's transport. Out of sight, a replica gets it by its place and its hull (Snapshot).
    /// </summary>
    public static bool Known(World world, Entity e) =>
        e.Kind == EntityKind.Ship && (Happenings.Known(world, e) || world.Mode.Flagships.ContainsValue(e.Id) || e.Id == world.Mode.Convoy
            || (Quarry(world.Mode.Kind) && e.Type == "colossus" && e.Race == Faction.Errant));

    /// <summary>Ships the mode's AI keeps for itself, out of the standard AI's errands (waves, escorts): a flagship and its escort, the convoy's transport.</summary>
    public static bool Kept(World world, Entity e)
    {
        if (world.Script is { } script) return script.Kept(e);
        var m = world.Mode;
        if (m.Kind == BattleMode.Convoy) return e.Id == m.Convoy;
        return m.Kind == BattleMode.Regicide
            && ((m.Flagships.TryGetValue(e.Side, out var id) && id == e.Id) || (m.Escorts.TryGetValue(e.Side, out var escort) && escort.Contains(e.Id)));
    }

    /// <summary>A ship whose loss loses the battle (a flagship, the convoy's transport): out of guns, it is not thrown at a foe unless told to.</summary>
    public static bool Precious(World world, Entity e) => Happenings.Known(world, e) || world.Mode.Flagships.ContainsValue(e.Id) || e.Id == world.Mode.Convoy;

    /// <summary>A ship or structure down, before it leaves the world: what the mode counts of it.</summary>
    public static void Downed(World world, Entity e)
    {
        Happenings.Downed(world, e);
        if (world.Mode.Kind == BattleMode.Survival) Survival.Downed(world, e);
        else if (world.Mode.Kind == BattleMode.ColossusHunt) ColossusHunt.Downed(world, e);
    }

    /// <summary>After each of its thoughts, what a skirmish AI does for the mode.</summary>
    public static void Think(World world, FactionState f)
    {
        Happenings.Think(world, f);
        switch (world.Mode.Kind)
        {
            case BattleMode.Survival: Survival.Think(world, f); break;
            case BattleMode.Zones: ZoneControl.Think(world, f); break;
            case BattleMode.Assault: Assault.Think(world, f); break;
            case BattleMode.Regicide: Regicide.Think(world, f); break;
            case BattleMode.Convoy: Convoys.Think(world, f); break;
        }
    }

    /// <summary>The idle warships an AI may send for the mode.</summary>
    internal static List<int> Idle(World world, FactionState f, Func<Entity, bool>? keep = null) =>
        Ai.Warships(world, f).Where(e => e.Order is null && (keep is null || keep(e))).Select(e => e.Id).ToList();
}
