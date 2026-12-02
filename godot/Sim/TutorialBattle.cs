// The guided first battle (Game/scripts/Ui/Tutorial.cs): Kla'ed against Nairan on the small classic
// map, no fog, nobody playing the other side, a few ships in front of the player's station and no
// platform on either side. Its world and what each command teaches are here, out of the screen, so
// that a test plays its steps through (TutorialTests). Not in the web version.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class TutorialBattle
{
    public const Faction Race = Faction.Klaed, Foe = Faction.Nairan;
    /// <summary>Credits to start with: enough for a mine, a frigate and a few more.</summary>
    public const double Credits = 5000;
    public const int Seed = 1;
    public const MapKind Map = MapKind.Classic;
    public const MapSize Size = MapSize.Small;

    /// <summary>The player, and a foe no AI plays: it only defends its station.</summary>
    public static Slot[] Slots() => [new Slot(Race, Race), new Slot(Foe, Foe)];

    /// <summary>The battle as the screen sets it up: the skirmish of these settings, then the player's few ships.</summary>
    public static World Create()
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Slots = [.. Slots()], Credits = Credits, Seed = Seed, Map = Map, Size = Size, Fog = false });
        Fleet(w, Race);
        return w;
    }

    /// <summary>A few ships in front of the station, between it and the middle of the map.</summary>
    public static void Fleet(World w, Side side)
    {
        if (Worlds.StationOf(w, side) is not { } station) return;
        // Without the platforms every station starts with: its few ships are to win this battle.
        foreach (var p in w.Entities.Where(e => e.Type == "platform").ToList()) w.Entities.Remove(p.Id);
        var toward = Math.Atan2(w.Height / 2 - station.Y, w.Width / 2 - station.X);
        (ShipClass Cls, double Ahead, double Across)[] fleet =
        [
            (ShipClass.Battlecruiser, 320, 0), (ShipClass.Frigate, 260, -120), (ShipClass.Frigate, 260, 120),
            (ShipClass.Frigate, 400, -120), (ShipClass.Frigate, 400, 120), (ShipClass.Scout, 470, 0),
        ];
        foreach (var (cls, ahead, across) in fleet)
        {
            var x = station.X + Math.Cos(toward) * ahead - Math.Sin(toward) * across;
            var y = station.Y + Math.Sin(toward) * ahead + Math.Cos(toward) * across;
            Worlds.SpawnShip(w, side, cls, x, y, toward);
        }
    }

    /// <summary>What a command the simulation took teaches, by the name its step waits for; null for nothing.</summary>
    public static string? Taught(Command c) => c switch
    {
        Command.SetStance => "stance",
        Command.Patrol or Command.Guard or Command.Bombard or Command.Move { Queued: true } or Command.Attack { Queued: true } => "orders",
        Command.Move m => m.AttackMove ? "attack" : "move",
        Command.Attack => "attack",
        Command.PlaceStructure { Type: BuildableType.Mine } => "mine",
        Command.EnqueueShip { Cls: ShipClass.Frigate } => "frigate",
        Command.Deploy => "deploy",
        Command.UseAbility => "ability",
        _ => null,
    };

    /// <summary>
    /// What the ability key teaches, pressed with these ships to fire it: the ability's step when one of
    /// them has an ability, ready or not. The player's ships use theirs by themselves by default
    /// (Command.SetAutoAbilities): a frigate's has often gone off in the attack before, and is recharging
    /// when the step asks for it. The key was the right move; no command goes, nothing being ready.
    /// </summary>
    public static string? TaughtByKey(IEnumerable<Entity> casters) => casters.Any(e => e.Abilities.Count > 0) ? "ability" : null;
}
