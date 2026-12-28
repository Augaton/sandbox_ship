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

    public static readonly IReadOnlyDictionary<ShipClass, HardpointSlot> Slots = new Dictionary<ShipClass, HardpointSlot>
    {
        [ShipClass.Titan] = new(HardpointRole.Arm, 26, 94, Hull: 2000, Radius: 34),
        [ShipClass.Leviathan] = new(HardpointRole.Arm, 92, 128, Hull: 2800, Radius: 42),
        [ShipClass.Colossus] = new(HardpointRole.Arm, 168, 164, Hull: 3600, Radius: 50),
    };

    public static double Power(ShipClass cls) => cls switch { ShipClass.Leviathan => 1.5, ShipClass.Colossus => 2, _ => 1 };

    public static HardpointSlot? SlotOf(Faction race, ShipClass cls) => For(race) is null ? null : Slots.GetValueOrDefault(cls);

    public static AbilityId? AbilityOf(Faction race, ShipClass cls) => Slots.ContainsKey(cls) ? For(race) : null;

    public static IEnumerable<AbilityId> Abilities(Faction race, ShipClass cls)
    {
        var def = Ships.Defs[cls];
        if (def.Ability is AbilityId first) yield return first;
        foreach (var id in def.Extra ?? []) yield return id;
        if (AbilityOf(race, cls) is AbilityId arm) yield return arm;
    }
}
