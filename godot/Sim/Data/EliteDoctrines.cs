// Elite doctrines (not in the web version): at rank 3 (Veterans.cs) a ship may take one of the two
// doctrines of its family, once and for good, the offensive one or the defensive one. The player
// chooses in the selection panel (Command.ChooseEliteDoctrine), an AI at once, by its personality.
// Neither the colossus nor the heroes have any. A campaign fleet keeps its ranks, not its doctrines:
// an elite brought back into a battle chooses again.
namespace SandboxShip.Sim.Data;

/// <summary>Numbered as saves and snapshots keep them: new ones go at the end.</summary>
public enum EliteDoctrine
{
    None,
    // Lines, frigate to leviathan.
    Gunner, Plating,
    // Light ships: scout, fighter, bomber, corvette.
    Tracker, Duelist,
    // Fire support: torpedo boat, artillery, stealth cruiser, jammer.
    Volleys, Spyglass,
    // Support.
    Mechanics, Armored,
    // Bulwark.
    Bastion, Anchored,
    // Carrier.
    FlightDeck, Escort,
}

/// <summary>A doctrine as the panel shows it: its name and what it does.</summary>
public sealed record EliteDoctrineDef(EliteDoctrine Id, string Name, string Effect);

public static class EliteDoctrines
{
    /// <summary>
    /// What each does: reach, damage taken, top speed, damage against small ships, rate of fire,
    /// sight, repairs, shield, seconds more of taunt, damage taken stopped, launch pace, craft hulls.
    /// </summary>
    public const double GunnerReach = 1.1, PlatingTaken = 0.85, TrackerSpeed = 1.15, DuelistSmall = 1.2, VolleysPace = 1.15, SpyglassSight = 1.25,
        MechanicsRepair = 1.3, ArmoredShield = 1.25, BastionTaunt = 3, AnchoredTaken = 0.75, FlightDeckPace = 1.3, EscortHull = 1.2;

    /// <summary>Below this speed an anchored bulwark is stopped.</summary>
    public const double AnchoredSpeed = 5;

    static string More(double m) => $"+{Js.Round((m - 1) * 100)} %";
    static string Less(double m) => $"−{Js.Round((1 - m) * 100)} %";

    public static readonly IReadOnlyDictionary<EliteDoctrine, EliteDoctrineDef> Defs = new Dictionary<EliteDoctrine, EliteDoctrineDef>
    {
        [EliteDoctrine.Gunner] = new(EliteDoctrine.Gunner, "Canonnier", $"Portée {More(GunnerReach)}"),
        [EliteDoctrine.Plating] = new(EliteDoctrine.Plating, "Cuirasse", $"Dégâts reçus {Less(PlatingTaken)}"),
        [EliteDoctrine.Tracker] = new(EliteDoctrine.Tracker, "Traqueur", $"Vitesse {More(TrackerSpeed)}"),
        [EliteDoctrine.Duelist] = new(EliteDoctrine.Duelist, "Duelliste", $"Dégâts contre les petits {More(DuelistSmall)}"),
        [EliteDoctrine.Volleys] = new(EliteDoctrine.Volleys, "Salves", $"Cadence {More(VolleysPace)}"),
        [EliteDoctrine.Spyglass] = new(EliteDoctrine.Spyglass, "Longue-vue", $"Vision {More(SpyglassSight)}"),
        [EliteDoctrine.Mechanics] = new(EliteDoctrine.Mechanics, "Mécanos", $"Réparation {More(MechanicsRepair)}"),
        [EliteDoctrine.Armored] = new(EliteDoctrine.Armored, "Blindés", $"Bouclier {More(ArmoredShield)}"),
        [EliteDoctrine.Bastion] = new(EliteDoctrine.Bastion, "Bastion", $"Provocation +{BastionTaunt} s"),
        [EliteDoctrine.Anchored] = new(EliteDoctrine.Anchored, "Ancré", $"Dégâts reçus {Less(AnchoredTaken)} à l'arrêt"),
        [EliteDoctrine.FlightDeck] = new(EliteDoctrine.FlightDeck, "Pont d'envol", $"Appareils lancés {Js.Round((FlightDeckPace - 1) * 100)} % plus vite"),
        [EliteDoctrine.Escort] = new(EliteDoctrine.Escort, "Escorte", $"Appareils {More(EscortHull)} de coque"),
    };

    /// <summary>The two doctrines a class may take, the offensive one first; none for the colossus.</summary>
    public static (EliteDoctrine Offense, EliteDoctrine Defense)? Of(ShipClass c) => c switch
    {
        ShipClass.Frigate or ShipClass.Battlecruiser or ShipClass.Dreadnought or ShipClass.Titan or ShipClass.Leviathan or ShipClass.Sentinel => (EliteDoctrine.Gunner, EliteDoctrine.Plating),
        ShipClass.Scout or ShipClass.Fighter or ShipClass.Bomber or ShipClass.Corvette or ShipClass.Interceptor => (EliteDoctrine.Tracker, EliteDoctrine.Duelist),
        ShipClass.Torpedo or ShipClass.Artillery or ShipClass.Stealth or ShipClass.Jammer => (EliteDoctrine.Volleys, EliteDoctrine.Spyglass),
        // Faster, it hits harder.
        ShipClass.Rammer => (EliteDoctrine.Tracker, EliteDoctrine.Plating),
        ShipClass.Support => (EliteDoctrine.Mechanics, EliteDoctrine.Armored),
        ShipClass.Bulwark => (EliteDoctrine.Bastion, EliteDoctrine.Anchored),
        ShipClass.Carrier or ShipClass.Brood => (EliteDoctrine.FlightDeck, EliteDoctrine.Escort),
        _ => null,
    };
}
