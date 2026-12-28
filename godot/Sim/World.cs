// The battle state and its building blocks. Port of src/sim/world.ts: same fields, same
// rules, same order of iteration, so that a seed plays out the same way in both versions.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public enum EntityKind { Ship, Structure, Hardpoint }

public enum OrderType { Move, AttackMove, Attack, Patrol, Guard, Bombard }

/// <summary>
/// An order; `Group` is set when several ships got it together, to move as one fleet. A patrol
/// goes round its `Route` for good, fighting what it meets, (X, Y) the point `Leg` it heads for;
/// a guard keeps by entity TargetId, at (X, Y) in its frame (x forward); a bombardment shells
/// the spot (X, Y) for good, from within its ship's area reach (Combat.Shell). Patrols, guards
/// and bombardments are not in the web version. `Slack`: how much further from the point the
/// ship counts as arrived, for a spot in a crowd rather than one to reach exactly (the rally point).
/// </summary>
public sealed record Order(OrderType Type, double X = 0, double Y = 0, int TargetId = 0, MoveGroup? Group = null,
    IReadOnlyList<Point>? Route = null, int Leg = 0, double Slack = 0)
{
    public static Order Move(double x, double y, MoveGroup? group = null) => new(OrderType.Move, x, y, Group: group);
    public static Order AttackMove(double x, double y, MoveGroup? group = null) => new(OrderType.AttackMove, x, y, Group: group);
    public static Order Attack(int targetId, MoveGroup? group = null) => new(OrderType.Attack, TargetId: targetId, Group: group);
    public static Order Patrol(IReadOnlyList<Point> route, int leg = 0, MoveGroup? group = null) =>
        new(OrderType.Patrol, route[leg].X, route[leg].Y, Group: group, Route: route, Leg: leg);
    public static Order Guard(int wardId, double slotX, double slotY) => new(OrderType.Guard, slotX, slotY, wardId);
    public static Order Bombard(double x, double y) => new(OrderType.Bombard, x, y);
}

/// <summary>How a ship fights on its own, when no order says otherwise (not in the web version).</summary>
public enum Stance
{
    /// <summary>Fights back and comes back: chases what comes near its post, never far from it. The default.</summary>
    Defensive,
    /// <summary>Goes for foes from further, after them as far as they go, and stays where the fight took it.</summary>
    Aggressive,
    /// <summary>Never moves for a fight: shoots what comes within reach.</summary>
    Hold,
    /// <summary>Never shoots unless ordered to attack: scouts that must not give themselves away.</summary>
    Passive,
}

/// <summary>
/// Ships ordered together travel together: at the pace of the slowest, those left behind
/// catching up at full speed. Not in the web version.
/// </summary>
public sealed class MoveGroup(double pace, double dirX, double dirY)
{
    /// <summary>Cruise speed of the slowest ship.</summary>
    public readonly double Pace = pace;
    /// <summary>Direction of travel, for moves: progress is measured along it.</summary>
    public readonly double DirX = dirX, DirY = dirY;
    /// <summary>Least distance any member has left, as of World.Time == At.</summary>
    public double Lead;
    public double At = double.NaN;
}

public interface IPoint
{
    double X { get; }
    double Y { get; }
}

public readonly record struct Point(double X, double Y) : IPoint;

/// <summary>
/// Who owns an entity, a fleet or a planet, and who fights whom: a seat in the game. Its race
/// (Faction) is apart: two sides may share one. Each race has a side of its own, its number:
/// Kla'ed 0, Nairan 1, Nautolan 2, the Errants 3; a race converts to it, so code that names a
/// race where an owner is meant keeps meaning that race's side. More sides take ids from 4 on.
/// </summary>
public readonly record struct Side(int Id)
{
    public static implicit operator Side(Faction race) => new((int)race);

    public override string ToString() => Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// A seat at a game: its side, its race, its team (0: alone, at war with everyone), the AI's
/// difficulty (null for a human, or a side that only does what it is told), and its color, null
/// for the side's default.
/// </summary>
public sealed record Slot(Side Side, Faction Race, int Team = 0, Difficulty? AI = null, uint? Color = null, Personality Personality = Personality.Balanced);

public sealed class WeaponState(WeaponDef def)
{
    public WeaponDef Def { get; } = def;
    public double Cooldown = def.Cooldown;
    /// <summary>Shots left in the burst under way (not in the web version); a full burst after each reload.</summary>
    public int Shots = def.Burst;
}

public sealed class HangarState(HangarDef def)
{
    public HangarDef Def = def;
    public double Timer = 2;
    /// <summary>Index of the next squadron to launch in Def.Squadrons.</summary>
    public int Next;
    public readonly List<int> Launched = [];
}

public sealed class AbilityState(AbilityId id)
{
    public AbilityId Id = id;
    /// <summary>Seconds until it can be used again.</summary>
    public double Cooldown;
    /// <summary>Seconds the effect still lasts.</summary>
    public double Active;
}

/// <summary>What abilities leave on their targets: seconds left of each.</summary>
public sealed class Effects
{
    /// <summary>Takes more damage.</summary>
    public double Marked;
    /// <summary>Cannot move, fire or recharge its shields.</summary>
    public double Stunned;
    /// <summary>Loses hull every second, shields or not.</summary>
    public double Corroded;
    /// <summary>Can only target TauntedBy (not in the web version).</summary>
    public double Taunted;
    public int? TauntedBy;
    /// <summary>Jammed: its weapons reach less far, its shields do not recharge (not in the web version).</summary>
    public double Jammed;
    public double Towed;
    public int? TowedBy;
}

// Siege: the citadel's siege shield, which only the base takes (structures and their parts).
public enum ZoneKind { Command, Dome, Graft, Siege, Relay }

/// <summary>Areas that help the units of a side and its allies inside them, rebuilt every step.</summary>
public sealed record Zone(ZoneKind Kind, Side Side, double X, double Y, double R) : IPoint;

/// <summary>
/// `Stellar`: the star lance's blow, a blast as an orbital strike's, far bigger. `Shell`: a siege
/// shell bursting on the spot it was fired at (Combat.Shell), never waiting in World.Strikes.
/// </summary>
public enum StrikeKind { Orbital, Beam, Stellar, Shell, Arm }

/// <summary>A blow that lands after a delay: an orbital strike, or a spinal beam charging up.</summary>
public sealed class Strike
{
    public StrikeKind Kind;
    /// <summary>Whose blow: it spares that side and its allies.</summary>
    public Side Side;
    /// <summary>What called it down, credited with the damage while it stands (not in the web version).</summary>
    public int? By;
    /// <summary>Center of the blast, or start of the beam.</summary>
    public double X, Y;
    /// <summary>End of the beam; the center again for a blast.</summary>
    public double X2, Y2;
    /// <summary>Blast radius, or half the beam's width.</summary>
    public double Radius;
    public double Damage;
    /// <summary>Damage by the size of what it hurts: a shell's are its gun's; every one else's are 1.</summary>
    public SizeMult Mult = SizeMult.None;
    /// <summary>Seconds before it lands, out of Total.</summary>
    public double Delay, Total;
    /// <summary>
    /// A spinal beam's: the way its ship (By) must point for it to fire, its line going with the ship's
    /// keel until then (AbilitySystem.Carry). Null for a blow that stays where it was aimed.
    /// </summary>
    public double? Heading;
    public AbilityId Arm;
    public int? Mount, Target;
    public int Echo;

    public bool Line => Kind == StrikeKind.Beam || (Kind == StrikeKind.Arm && Arm == AbilityId.IonSpear);

    public bool Aimed => Kind == StrikeKind.Arm && Target is not null;
}

/// <summary>Controls of a ship flown by hand.</summary>
public sealed class Pilot
{
    /// <summary>-1 (reverse) to 1 (full ahead).</summary>
    public double Thrust;
    /// <summary>-1 (port) to 1 (starboard).</summary>
    public double Turn;
    public bool Firing;
    public double AimX, AimY;
}

public sealed record Rebuild(HardpointRole Role, double X, double Y)
{
    public double Timer = Buildables.RebuildTime;
}

public sealed class Entity : IPoint
{
    public int Id;
    public EntityKind Kind;
    /// <summary>The web version's name of the ship class, structure or part: "scout", "station", "heavyTurret".</summary>
    public string Type = "";
    /// <summary>Who owns it.</summary>
    public Side Side;
    /// <summary>Its side's race, set at spawn: traits, prices, heroes, looks.</summary>
    public Faction Race;
    public double X { get; set; }
    public double Y { get; set; }
    public double Angle, Speed, Radius = 10;
    /// <summary>A throw it was given (a ship out of hyperspace near a craft), in pixels a second: it carries it along and dies out.</summary>
    public double KnockX, KnockY;
    public SizeClass Size = SizeClass.Structure;
    public double Hull = 1, MaxHull = 1, Shield, MaxShield, ShieldRegen;
    public List<WeaponState> Weapons = [];
    public double Range;
    public int? TargetId;
    public double Retarget;
    public Order? Order;
    /// <summary>Orders given after this one (Shift): each starts once the one before it is done (not in the web version).</summary>
    public List<Order>? Queue;
    /// <summary>Where an idle ship holds position and returns after a chase.</summary>
    public double GuardX, GuardY;
    /// <summary>How it fights between orders (not in the web version).</summary>
    public Stance Stance;
    /// <summary>A veteran's experience, in its own worth of foes destroyed, and the rank it gave (Veterans.cs).</summary>
    public double Xp;
    public int Rank;
    /// <summary>An elite's doctrine, taken once and for good (EliteDoctrines.cs); none below rank 3.</summary>
    public EliteDoctrine Doctrine;
    /// <summary>An escape pod's: the class of the elite whose crew it carries (Rescues.cs).</summary>
    public ShipClass Crew;
    /// <summary>0..1; a structure only works once fully built.</summary>
    public double Build = 1;
    public double BuildTime;
    public int Level;
    public int? ParentId;
    public HangarState? Hangar;
    public double Income;
    public int? FieldId;
    /// <summary>For hardpoints: offset from the parent, in the parent's frame (x forward).</summary>
    public double Ox, Oy;
    /// <summary>Engine hardpoints still working, out of MaxEngines; null without engine hardpoints.</summary>
    public int? Engines;
    public int MaxEngines;
    /// <summary>Shield generators still standing; null when the shields need none.</summary>
    public int? ShieldGens;
    /// <summary>
    /// What it fights with, still standing: its armed turrets, a carrier's hangars with them; null for
    /// a ship whose guns are its own, which never runs out of them. At 0 it rams (Movement.Prey).
    /// </summary>
    public int? Guns;
    /// <summary>Out of guns, it charges a foe this step, its engines at full power (Movement.Ram).</summary>
    public bool Ramming;
    /// <summary>Set while the player flies this ship by hand.</summary>
    public Pilot? Pilot;
    /// <summary>Its abilities, its class's own first; big ships have several (not in the web version).</summary>
    public List<AbilityState> Abilities = [];
    /// <summary>The first ability: the web version had a single one.</summary>
    public AbilityState? Ability => Abilities.Count > 0 ? Abilities[0] : null;
    public HeroId? Hero;
    /// <summary>Launched by a hangar: free craft that never leave the battle.</summary>
    public bool Launched;
    /// <summary>
    /// For launched craft: the ship or structure they fly for, and their place beside it, in
    /// its frame (x forward). They escort it and go for what it fights. Not in the web version.
    /// </summary>
    public int? CarrierId;
    public double SlotX, SlotY;
    /// <summary>An AI ship falling back to be repaired.</summary>
    public bool Retreating;
    /// <summary>
    /// A ship of any side falling back by itself to what repairs it, MenderId, until mended (not
    /// in the web version; see Movement.Mend).
    /// </summary>
    public bool Mending;
    public int? MenderId;
    /// <summary>World time before which a wounded ship that found nothing to repair it does not look again.</summary>
    public double MendLook;
    /// <summary>A support ship in a fight: the ally it stays by (Movement.Attend), and when it looks again.</summary>
    public int? WardId;
    public double WardLook;
    public Effects Effects = new();
    /// <summary>Seconds before a shield knocked down to nothing starts to come back (not in the web version).</summary>
    public double ShieldDown;
    /// <summary>Seconds left for what an ability summoned (swarm craft, field turrets); null if it stays.</summary>
    public double? Expires;
    /// <summary>Side that hit it last: the kill is theirs.</summary>
    public Side? LastHitBy;
    /// <summary>
    /// The ship whose weapons or abilities dealt that last blow (Veterans.Shooter), null for a
    /// mine's or what was no ship's (not in the web version).
    /// </summary>
    public int? ShooterId;
    /// <summary>What it destroyed and what that was worth, as BattleHistory.Credit counts it, for the end screen (not in the web version).</summary>
    public int Kills;
    public double KilledValue;
    /// <summary>World time of the last hit it took.</summary>
    public double HitAt = double.NegativeInfinity;
    /// <summary>World time it last fired, its turrets' shots included: a stealth cruiser shows itself so (not in the web version).</summary>
    public double FiredAt = double.NegativeInfinity;
    /// <summary>Station parts lost and waiting to be rebuilt.</summary>
    public List<Rebuild> Rebuild = [];

    /// <summary>The ship class, for a ship. Looked up by name once: steering and repairs ask for it every step.</summary>
    public ShipClass Cls => cls ??= Ids.Ship(Type);
    ShipClass? cls;

    /// <summary>Half the width of a long hull (see ShipDef.Beam); 0 for anything round. Looked up once.</summary>
    public double Beam => beam ??= Kind == EntityKind.Ship ? Ships.Defs[Cls].Beam : 0;
    double? beam;

    /// <summary>Half its width: its beam for a long hull, else its radius.</summary>
    public double Girth => Beam > 0 ? Beam : Radius;

    /// <summary>
    /// How far its hull runs from its middle, as another meets it: a long hull's bow, where it is
    /// drawn (a sprite is 2.5 radii long); its radius for anything round.
    /// </summary>
    public double Bow => Beam > 0 ? Radius * 1.25 : Radius;

    /// <summary>An escape pod (Rescues.cs): no warship, left out of whatever counts ships.</summary>
    public bool Pod => Kind == EntityKind.Ship && Cls == ShipClass.EscapePod;
}

public sealed class Projectile : IPoint
{
    public int Id;
    public Side Side;
    public WeaponKind Kind;
    public double X { get; set; }
    public double Y { get; set; }
    public double Vx, Vy, Speed, Damage;
    public SizeMult Mult = SizeMult.None;
    public int TargetId;
    public bool Homing;
    public double Ttl;
    // Not in the web version.
    /// <summary>The entity that fired it, credited with the hit while it stands (Veterans.cs).</summary>
    public int From;
    /// <summary>How hard it hits shields and hulls: an ion bolt's are 2 and a fifth.</summary>
    public double ShieldMult = 1, HullMult = 1;
    /// <summary>What it takes to shoot it down in flight (torpedoes and missiles); 0 for what cannot be.</summary>
    public double Hp;
    /// <summary>Point defense damage already flying at it: no more is sent once it is enough.</summary>
    public double Aimed;
    /// <summary>For a point defense round: the torpedo or missile it flies at, instead of an entity.</summary>
    public Projectile? Prey;
    /// <summary>
    /// For a shell fired at a spot on the ground (the Bombard order), at no entity: its blast radius,
    /// and the spot (Gx, Gy) it bursts on once its time of flight, Ttl, is over. 0 for any other shot.
    /// </summary>
    public double Blast, Gx, Gy;
}

/// <summary>A beam weapon holding on its target this step, from entity From to entity To (not in the web version).</summary>
public readonly record struct BeamLine(int From, int To, Side Side);

public sealed class AsteroidField(int id, double x, double y, double radius) : IPoint
{
    public int Id = id;
    public double X { get; set; } = x;
    public double Y { get; set; } = y;
    public double Radius = radius;
    public int? MineId;
}

public enum QueueKind { Ship, Upgrade, Tier, Hero }

public sealed class QueueItem
{
    public QueueKind Kind;
    public ShipClass Cls;
    /// <summary>For a tier: the structure that goes up a level.</summary>
    public int TargetId;
    public HeroId Hero;
    public double Remaining, Total, Cost;
}

public enum GoalKind { Mine, Outpost, Upgrade, Platform, Structure, Research, Hero, Ship, Tier }

/// <summary>What the AI is after. `Target`: the structure to take a level up.</summary>
public sealed record AIGoal(GoalKind Kind, BuildableType Structure = default, TechId Tech = default, HeroId Hero = default, ShipClass Cls = default, int Target = 0);

public enum Difficulty { Easy, Normal, Hard }

/// <summary>
/// What a difficulty changes (Worlds.Difficulties). `Description`: one line for the lobby.
/// `Income`: the AI's income in the campaign, whose AI decides alike at every level;
/// `BattleIncome` in battle, where the levels differ by what they decide. `Think`: seconds between
/// two of its thoughts. In battle: `Reaction`, seconds before it answers a threat; `AbilityUse`,
/// the odds it takes a chance to use an ability; `Research`, how much more readily than its
/// personality's odds it starts a research; `HomeOnly`, it defends only around its station;
/// `Adapts`, its fleet answers what it saw of the enemy; `WeighsOdds`, it weighs its strength
/// against what it saw before sending a wave or digging in; `Sharp`, raids, a losing wave called
/// back, parts of big ships aimed at, a fleet that answers what most of the foe's is (Ai.cs,
/// Combat.cs).
/// </summary>
public sealed record DifficultyDef(
    string Name, string Description, double Income, double Think, double BattleIncome,
    double Reaction, double AbilityUse, double Research, bool HomeOnly, bool Adapts, bool WeighsOdds, bool Sharp);

/// <summary>What an AI remembers of its enemies' forces, fading over time.</summary>
public sealed class Intel
{
    public double Small, Medium, Large, Structures;
    /// <summary>Total cost of the enemy warships last seen.</summary>
    public double Army;
}

public sealed class AIState(Difficulty difficulty, Personality personality = Personality.Balanced)
{
    public double Timer;
    public AIGoal? Goal;
    /// <summary>Army value (sum of ship costs) needed before the next attack wave (3000 in the web version), × its personality's.</summary>
    public double WaveValue = 5600 * Personalities.Defs[personality].Wave;
    /// <summary>Credits set aside for the next station level, out of reach of other purchases (not in the web version).</summary>
    public double Saved;
    /// <summary>Whether the savings are out of reach now: always, but while it is outmatched in a mode where a side holds out, or defensive (Ai.Save).</summary>
    public bool Guarded;
    public Difficulty Difficulty = difficulty;
    /// <summary>How it plays (not in the web version): see Personalities.</summary>
    public Personality Personality = personality;
    /// <summary>When it last saw its home threatened, for a defensive AI's counter-attack (-1: never).</summary>
    public double LastThreat = -1;
    public Intel Intel = new();
    /// <summary>A purchase too dear for now, saved up for while the rest goes on being bought, and the credits put aside for it.</summary>
    public AIGoal? Big;
    public double BigSaved;
    /// <summary>When it started on its goal, and until when it leaves alone a kind of goal that could not be reached.</summary>
    public double GoalAt;
    public readonly Dictionary<GoalKind, double> GaveUp = [];
    /// <summary>When it first saw the threat it has not answered yet (-1: none).</summary>
    public double ThreatSeen = -1;
    /// <summary>Hard: no new wave before this time (one was just called back), no new raid, no new look around.</summary>
    public double NextWave, NextRaid, NextScout;
    /// <summary>Its siege guns holding a spot out of reach of a foe's defenses, shelling them (Ai.Siege).</summary>
    public readonly HashSet<int> Besiegers = [];
}

/// <summary>A faction's record over a battle, for the end screen.</summary>
public sealed class BattleStats
{
    public int Built, Lost, Kills;
    public double Damage, Earned;
}

/// <summary>A side in a battle: its race, team, color, economy and research.</summary>
public sealed class FactionState : IResearcher
{
    public Side Id;
    /// <summary>Its race: traits, ship prices, heroes, looks.</summary>
    public Faction Race;
    /// <summary>Sides of the same team, other than 0, are allies; team 0 is alone, at war with everyone.</summary>
    public int Team;
    /// <summary>What marks its units on screen (rings, chevrons, minimap), as 0xRRGGBB.</summary>
    public uint Color;
    public double Credits { get; set; }
    /// <summary>Credits earned by shooting ships down: in a campaign battle, they go back to the galaxy (not in the web version).</summary>
    public double Bounties;
    /// <summary>Ships being built, one at a time.</summary>
    public List<QueueItem> Queue = [];
    /// <summary>Station upgrades and structure levels, one at a time, alongside the ships.</summary>
    public List<QueueItem> BuildQueue = [];
    public ResearchLevels Research { get; set; } = new();
    public ResearchJob? Researching { get; set; }
    public List<ResearchJob> ResearchQueue { get; set; } = [];
    /// <summary>
    /// A share of hull on top of its armor research, from the ancient alloys of a campaign (Galaxies.HullBonusOf): they
    /// come with the galaxy side into its battles. None elsewhere.
    /// </summary>
    public double HullBonus;
    /// <summary>The faction uses its ships' abilities by itself.</summary>
    public bool AutoAbilities;
    public ulong ManualAbilities;
    /// <summary>Classes kept in production: one goes back in the queue as soon as none is in it.</summary>
    public List<ShipClass> Repeat = [];
    /// <summary>Large hulls built and waiting to be called in by hyperspace (Reserves.cs), in the order they were built.</summary>
    public List<ReserveShip> Reserve = [];
    /// <summary>
    /// In a campaign battle: the veterans among the ships of its reserve and in hyperspace, by
    /// class and rank, who come out with their rank, the best first; and the share of their hull
    /// those ships come with, after earlier battles, as the fleet's. None and whole elsewhere.
    /// </summary>
    public RankCounts ReserveRanks = [];
    public double ReserveCondition = 1;
    /// <summary>
    /// Crews of elites rescued by its pods (Rescues.cs), by class, at their rank: each makes the next
    /// ship of its class to come in a veteran of that rank.
    /// </summary>
    public RankCounts Crews = [];
    public BattleStats Stats = new();
    /// <summary>Seconds before each fallen hero can be built again.</summary>
    public Dictionary<HeroId, double> HeroCooldowns = [];
    public int? StationId;
    public bool HadStation;
    /// <summary>What its station is for, picked once from level 3 (StationDoctrines); none before.</summary>
    public StationDoctrine Doctrine;
    public double RallyX, RallyY;
    public AIState? AI;
    /// <summary>
    /// In a campaign battle: the personality of the campaign AI whose side it is (BattleSide), which
    /// its battle AI plays by there (Battle.UpdateBattleAI); elsewhere AI holds it.
    /// </summary>
    public Personality Personality;
}

public abstract record SimEvent;
public sealed record Destroyed(int Id, EntityKind Kind, string EntityType, Side Side, double X, double Y, double Radius) : SimEvent;
/// <summary>A shot landed on TargetId, of side `Side`; ShieldId is whose shield took it, if one did.</summary>
public sealed record Hit(double X, double Y, WeaponKind Kind, int TargetId, Side Side, int? ShieldId) : SimEvent;
/// <summary>Point defense of side `Side` shot a torpedo or a missile down at (X, Y) (not in the web version).</summary>
public sealed record Intercepted(double X, double Y, Side Side) : SimEvent;
/// <summary>The hulls of A and B, two foes, met at (X, Y); `Damage` is what the one hurt the most took (Collisions.cs, not in the web version).</summary>
public sealed record Collided(double X, double Y, int A, int B, double Damage) : SimEvent;
public sealed record Built(int Id) : SimEvent;
/// <summary>A ship left the shipyard (not in the web version: the view greets big ones).</summary>
public sealed record Delivered(int Id) : SimEvent;
public sealed record Researched(Side Side, TechId Tech) : SimEvent;
/// <summary>An ability was used, from (X, Y), aimed at (Tx, Ty).</summary>
public sealed record AbilityUsed(AbilityId Id, Side Side, int EntityId, double X, double Y, double Tx, double Ty) : SimEvent;
public sealed record StrikeLanded(Strike Strike) : SimEvent;
public sealed record Rebuilt(int Id, Side Side, HardpointRole Role) : SimEvent;
/// <summary>A ship of `Side` rose to veteran rank `Rank` (Veterans.cs, not in the web version).</summary>
public sealed record Promoted(int Id, Side Side, int Rank) : SimEvent;
/// <summary>What befell the crew of an elite of `Side` (Rescues.cs, not in the web version): out in pod `Id`, taken aboard, or lost with it.</summary>
public sealed record CrewNews(int Id, Side Side, ShipClass Crew, CrewFate Fate) : SimEvent;
public enum CrewFate { Ejected, Rescued, Lost }
/// <summary>`Side` won, with its team if it has one (0: alone): its allies won with it.</summary>
public sealed record Victory(Side Side, int Team) : SimEvent;
/// <summary>A raid boss fell to `Side`: its bounty, and the tech that gained a level, if any.</summary>
public sealed record RaidWon(Side Side, double Credits, TechId? Tech) : SimEvent;

public readonly record struct Result(bool Ok, string Reason = "")
{
    public static readonly Result OK = new(true);
    public static Result Fail(string reason) => new(false, reason);
}

/// <summary>
/// Entities by id, iterated in insertion order like a JavaScript Map: entities added while a
/// loop runs are visited by that loop, as they are in the web version.
/// </summary>
public sealed class EntityStore : IEnumerable<Entity>
{
    readonly List<Entity> order = [];
    readonly Dictionary<int, Entity> byId = [];

    public int Count => order.Count;

    public void Add(Entity e)
    {
        byId[e.Id] = e;
        order.Add(e);
    }

    public bool Remove(int id)
    {
        if (!byId.Remove(id, out var e)) return false;
        order.Remove(e);
        return true;
    }

    public Entity? Get(int? id) => id is int i && byId.TryGetValue(i, out var e) ? e : null;

    public bool Has(int id) => byId.ContainsKey(id);

    /// <summary>Whether the list and the index hold the same entities, each under its own id: a save read back must (BattleSaves).</summary>
    internal bool Consistent() => byId.Count == order.Count && order.TrueForAll(e => byId.TryGetValue(e.Id, out var same) && same == e);

    public Enumerator GetEnumerator() => new(order);
    IEnumerator<Entity> IEnumerable<Entity>.GetEnumerator() => GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Walks the live list by index: it sees what is appended meanwhile.</summary>
    public struct Enumerator(List<Entity> list) : IEnumerator<Entity>
    {
        int index = -1;
        public readonly Entity Current => list[index];
        readonly object System.Collections.IEnumerator.Current => Current;
        public bool MoveNext() => ++index < list.Count;
        public void Reset() => index = -1;
        public readonly void Dispose() { }
    }
}

public sealed class World
{
    public double Time;
    public double Width, Height;
    /// <summary>The sides a map may have, as a save or a host's snapshot is read: the camera's bounds and the backdrop's middle come from them.</summary>
    public const double MinSide = 1000, MaxSide = 50_000;
    public readonly EntityStore Entities = new();
    public List<Projectile> Projectiles = [];
    /// <summary>Beams holding on their targets this step (not in the web version).</summary>
    public List<BeamLine> Beams = [];
    /// <summary>Sides in the order they joined.</summary>
    public readonly Dictionary<Side, FactionState> Factions = [];
    public readonly List<AsteroidField> Fields = [];
    /// <summary>The battle's terrain (Terrain.cs), not in the web version: nebulae, belts, wells.</summary>
    public readonly List<TerrainPatch> Terrain = [];
    public readonly List<SimEvent> Events = [];
    public int NextId = 1;
    /// <summary>State of the mulberry32 generator.</summary>
    public int Seed;
    /// <summary>State of the AI's own generator (Worlds.AiRand); 0 until it is seeded from Seed.</summary>
    public int AiSeed;
    /// <summary>The side that won; its allies won with it (Worlds.Won).</summary>
    public Side? Winner;
    public List<Zone> Zones = [];
    public List<Strike> Strikes = [];
    /// <summary>Ships of the reserve in hyperspace towards their point (Reserves.cs), and the next one's id.</summary>
    public List<Jump> Jumps = [];
    public int NextJumpId = 1;
    /// <summary>World time of the last damage anyone dealt: a long quiet means a battle that cannot end.</summary>
    public double LastDamage;
    /// <summary>Fog of war: each side only sees and targets what its own units and its allies' see.</summary>
    public bool Fog;
    /// <summary>The sandbox's tools may be used: spawning, credits, fog, AI, destroying (Commands). Never in a campaign battle; a host decides.</summary>
    public bool SandboxTools;
    /// <summary>Enemy entities each side sees right now.</summary>
    public readonly Dictionary<Side, HashSet<int>> Visible = [];
    /// <summary>Enemy structures each side has seen at least once.</summary>
    public readonly Dictionary<Side, HashSet<int>> Seen = [];
    public double VisionTimer;
    /// <summary>Neighbour index, rebuilt every step.</summary>
    public readonly SpatialGrid Grid = new();
    /// <summary>Separation's own grid: structures and the ships that push (see Movement.Separate).</summary>
    public readonly SpatialGrid Heavies = new();
    /// <summary>The battle mode and what it keeps track of (see Modes).</summary>
    public ModeState Mode = new();
    public HappeningState? Happening;
    /// <summary>What targeting weighs, gathered once in a step that needs it (see Combat.Pressure).</summary>
    internal readonly Combat.Pressure Pressure = new();
    /// <summary>Steps run so far (not in the web version): a replay applies each command after as many steps as it first came.</summary>
    public long StepCount;
    /// <summary>What the world was made from, when Scenario.CreateSkirmish made it: a replay makes it again from there.</summary>
    public SkirmishOptions? Origin;
    /// <summary>The commands applied to the world, while they are kept for a replay (Replays.cs).</summary>
    public ReplayLog? Log;
    /// <summary>The battle over time, for its end screen (BattleHistory.cs); a player's copy is the host's, sent at the end. Null: none kept.</summary>
    public BattleHistory? History = new();
}

/// <summary>The web version's names of ship classes, structures and parts.</summary>
public static class Ids
{
    static string Camel(string s) => char.ToLowerInvariant(s[0]) + s[1..];

    static readonly Dictionary<string, ShipClass> ships = Enum.GetValues<ShipClass>().ToDictionary(c => Camel(c.ToString()));
    static readonly Dictionary<string, HardpointRole> roles = Enum.GetValues<HardpointRole>().ToDictionary(c => Camel(c.ToString()));
    static readonly Dictionary<string, BuildableType> buildables = Enum.GetValues<BuildableType>().ToDictionary(c => Camel(c.ToString()));

    public static string Of(ShipClass c) => Names<ShipClass>.Of[(int)c];
    public static string Of(HardpointRole r) => Names<HardpointRole>.Of[(int)r];
    public static string Of(BuildableType b) => Names<BuildableType>.Of[(int)b];

    public static ShipClass Ship(string type) => ships[type];
    public static bool IsShip(string type) => ships.ContainsKey(type);
    public static HardpointRole Role(string type) => roles[type];
    public static bool IsRole(string type) => roles.ContainsKey(type);
    public static bool IsBuildable(string type, out BuildableType b) => buildables.TryGetValue(type, out b);

    static class Names<T> where T : struct, Enum
    {
        public static readonly string[] Of = Enum.GetValues<T>().Select(v => Camel(v.ToString())).ToArray();
    }
}
