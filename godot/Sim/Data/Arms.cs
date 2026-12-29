namespace SandboxShip.Sim.Data;

public enum ArmTarget { Single, Area, Self }

public sealed record ArmDef(AbilityId Id, ArmTarget Aim, double Damage, double Charge, double Flight = 0, double Structure = 1);

public static class Arms
{
    public const string Part = "arm";
    public const double Lost = 8, Reach = 1.25;
    public const double SiphonShare = 0.5;
    public const double TowTime = 6, TowGap = 60;
    public const int Refractions = 3, WingSize = 12;
    public const double RefractionReach = 380, RefractionShare = 0.7;
    public const double AegisTaken = 0.25;
    public const double SwarmTime = 14, SwarmSpeed = 420, SwarmReach = 700, SwarmBite = 60;
    public const double WingLife = 30, WingForce = 3, WingReach = 1200;

    static readonly ArmDef[] All =
    [
        new(AbilityId.AnvilGun, ArmTarget.Single, 3600, 2.5),
        new(AbilityId.Aegis, ArmTarget.Self, 0, 0),
        new(AbilityId.SiphonDart, ArmTarget.Single, 2600, 2),
        new(AbilityId.RockThrower, ArmTarget.Area, 2300, 2.8, Flight: 1.3, Structure: 1.6),
        new(AbilityId.Harpoon, ArmTarget.Single, 3200, 1.5),
        new(AbilityId.Prism, ArmTarget.Single, 1200, 2.2),
        new(AbilityId.Mosquitoes, ArmTarget.Single, 220, 1.5),
        new(AbilityId.Wing, ArmTarget.Self, 0, 0),
    ];

    static readonly Dictionary<AbilityId, ArmDef> Defs = All.ToDictionary(a => a.Id);

    public static bool Is(AbilityId id) => Defs.ContainsKey(id);

    public static ArmDef Of(AbilityId id) => Defs[id];

    public static AbilityId? For(Faction race) => race switch
    {
        Faction.Klaed => AbilityId.AnvilGun,
        Faction.Nairan => AbilityId.Aegis,
        Faction.Nautolan => AbilityId.SiphonDart,
        Faction.Orghast => AbilityId.RockThrower,
        Faction.Vahri => AbilityId.Harpoon,
        Faction.Aelith => AbilityId.Prism,
        Faction.Xyrr => AbilityId.Mosquitoes,
        Faction.Mekhane => AbilityId.Wing,
        _ => null,
    };

    public static Faction RaceOf(AbilityId id) => Factions.All.First(f => For(f) == id);

    public static bool Carries(ShipClass cls) => cls is ShipClass.Titan or ShipClass.Leviathan or ShipClass.Colossus;

    static readonly Dictionary<(Faction, ShipClass), HardpointSlot> Slots = new()
    {
        [(Faction.Klaed, ShipClass.Titan)] = Slot(ShipClass.Titan, 26, 94),
        [(Faction.Klaed, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, 92, 128),
        [(Faction.Klaed, ShipClass.Colossus)] = Slot(ShipClass.Colossus, 168, 164),
        [(Faction.Nairan, ShipClass.Titan)] = Slot(ShipClass.Titan, -48, 0),
        [(Faction.Nairan, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, -50, 0, 32),
        [(Faction.Nairan, ShipClass.Colossus)] = Slot(ShipClass.Colossus, -36, 0, 40),
        [(Faction.Nautolan, ShipClass.Titan)] = Slot(ShipClass.Titan, 205, 0),
        [(Faction.Nautolan, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, 280, 0),
        [(Faction.Nautolan, ShipClass.Colossus)] = Slot(ShipClass.Colossus, 335, 0),
        [(Faction.Orghast, ShipClass.Titan)] = Slot(ShipClass.Titan, -100, -100),
        [(Faction.Orghast, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, -120, -146),
        [(Faction.Orghast, ShipClass.Colossus)] = Slot(ShipClass.Colossus, -150, -182),
        [(Faction.Vahri, ShipClass.Titan)] = Slot(ShipClass.Titan, 90, -68),
        [(Faction.Vahri, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, 160, -94),
        [(Faction.Vahri, ShipClass.Colossus)] = Slot(ShipClass.Colossus, 216, -136),
        [(Faction.Aelith, ShipClass.Titan)] = Slot(ShipClass.Titan, 90, 68),
        [(Faction.Aelith, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, 160, 94),
        [(Faction.Aelith, ShipClass.Colossus)] = Slot(ShipClass.Colossus, 216, 136),
        [(Faction.Xyrr, ShipClass.Titan)] = Slot(ShipClass.Titan, -205, 0),
        [(Faction.Xyrr, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, -285, 0),
        [(Faction.Xyrr, ShipClass.Colossus)] = Slot(ShipClass.Colossus, -350, 0),
        [(Faction.Mekhane, ShipClass.Titan)] = Slot(ShipClass.Titan, 10, -98),
        [(Faction.Mekhane, ShipClass.Leviathan)] = Slot(ShipClass.Leviathan, 40, -140),
        [(Faction.Mekhane, ShipClass.Colossus)] = Slot(ShipClass.Colossus, 40, -180),
    };

    static HardpointSlot Slot(ShipClass cls, double x, double y, double? radius = null)
    {
        var (hull, size) = cls switch { ShipClass.Titan => (2000, 34.0), ShipClass.Leviathan => (2800, 42.0), _ => (3600, 50.0) };
        return new(HardpointRole.Arm, x, y, Hull: hull, Radius: radius ?? size);
    }

    public static double Rest(Faction race) => race == Faction.Xyrr ? Math.PI : 0;

    public static bool Turns(AbilityId id) => id is not (AbilityId.Mosquitoes or AbilityId.Aegis or AbilityId.Wing);

    public static double Power(ShipClass cls) => cls switch { ShipClass.Leviathan => 1.5, ShipClass.Colossus => 2, _ => 1 };

    public static HardpointSlot? SlotOf(Faction race, ShipClass cls) => Slots.GetValueOrDefault((race, cls));

    public static AbilityId? AbilityOf(Faction race, ShipClass cls) => Carries(cls) ? For(race) : null;

    public static IEnumerable<AbilityId> Abilities(Faction race, ShipClass cls)
    {
        var def = Ships.Defs[cls];
        if (def.Ability is AbilityId first) yield return first;
        foreach (var id in def.Extra ?? []) yield return id;
        if (AbilityOf(race, cls) is AbilityId arm) yield return arm;
    }
}
