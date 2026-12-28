// Stations, their parts, and what can be built around them. Port of src/data/structures.ts.
namespace SandboxShip.Sim.Data;

// Market (not in the web version): the trade doctrine's docks, last so that the older numbers stay.
public enum HardpointRole { Turret, HeavyTurret, Hangar, Shield, Shipyard, Engine, Market, Arm }

public enum BuildableType
{
    Platform, Mine, Outpost, RepairDock, IonCannon,
    // Not in the web version: research needs one; the endgame weapon.
    Lab, StarLance,
    Wall, Spire, Relay,
}

public sealed record Squadron(ShipClass Cls, int Size);

/// <summary>Squadrons launched in turn, one per interval, up to a cap of craft alive at once.</summary>
public sealed record HangarDef(IReadOnlyList<Squadron> Squadrons, int Cap, double Interval);

public sealed record HardpointDef(HardpointRole Role, string Name, double Hull, double Radius, IReadOnlyList<WeaponDef> Weapons, HangarDef? Hangar = null);

/// <summary>
/// Where a part sits on its parent, with the parent at angle 0: x forward, y to starboard.
/// The overrides are for the smaller parts of ships.
/// </summary>
public sealed record HardpointSlot(
    HardpointRole Role, double X, double Y,
    double? Hull = null, double? Radius = null, IReadOnlyList<WeaponDef>? Weapons = null, HangarDef? Hangar = null);

public sealed record StationLevel(
    double Income, double Hull, double Shield, double ShieldRegen,
    // Cost and time to reach this level (unused for level 1).
    double UpgradeCost, double UpgradeTime,
    // Hardpoints added when this level is reached.
    IReadOnlyList<HardpointSlot> Hardpoints);

/// <summary>
/// What a platform or an outpost becomes at its next level. Not in the web version: a level may
/// need a station level, widen the building and give it destructible parts (the bastion).
/// </summary>
public sealed record TierDef(double Cost, double Time, double Hull, double Shield,
    IReadOnlyList<WeaponDef>? Weapons = null, HangarDef? Hangar = null, double? Zone = null,
    int MinStationLevel = 1, double? Radius = null, IReadOnlyList<HardpointSlot>? Hardpoints = null,
    // A mine's income, a dock's repair, a laboratory's research speed (×) at this level.
    double? Income = null, RepairDef? Repair = null, double? Research = null);

public sealed record BuildableDef(
    BuildableType Id, string Name, double Hull, double Shield, double ShieldRegen, double Radius,
    double Cost, double BuildTime, int MinStationLevel, IReadOnlyList<WeaponDef> Weapons,
    // Credits per second once built.
    double Income = 0,
    HangarDef? Hangar = null,
    // Repairs every friendly ship in range.
    RepairDef? Repair = null,
    // Can also be built next to one of the faction's mines, not only near its station.
    bool NearMines = false,
    // Construction radius around it, like the station's: an outpost opens a new build area.
    double? Zone = null,
    // Levels 2 and 3, bought one after the other.
    IReadOnlyList<TierDef>? Tiers = null,
    // An ability of its own, charging from the moment it is built.
    AbilityId? Ability = null,
    Faction? Race = null);

public static class Hardpoints
{
    public static readonly IReadOnlyDictionary<HardpointRole, HardpointDef> Defs = new Dictionary<HardpointRole, HardpointDef>
    {
        [HardpointRole.Turret] = new(HardpointRole.Turret, "Tourelle", 400, 14, [Weapons.Laser with { Range = 420, Damage = 12, Cooldown = 1 }]),
        [HardpointRole.HeavyTurret] = new(HardpointRole.HeavyTurret, "Tourelle lourde", 700, 18, [Weapons.Laser with { Range = 520, Damage = 30, Cooldown = 2 }]),
        [HardpointRole.Hangar] = new(HardpointRole.Hangar, "Hangar", 600, 20, [],
            new([new(ShipClass.Fighter, 3), new(ShipClass.Bomber, 2)], Cap: 8, Interval: 20)),
        // While one stands, the station or ship it belongs to has shields.
        [HardpointRole.Shield] = new(HardpointRole.Shield, "Générateur de bouclier", 500, 16, []),
        // While alive, the faction can build ships.
        [HardpointRole.Shipyard] = new(HardpointRole.Shipyard, "Chantier naval", 800, 22, []),
        // The trade doctrine's mark on the station: nothing but a part to bring down.
        [HardpointRole.Market] = new(HardpointRole.Market, "Docks marchands", 600, 20, []),
        // Each engine lost slows its ship down.
        [HardpointRole.Engine] = new(HardpointRole.Engine, "Réacteur", 300, 9, []),
        [HardpointRole.Arm] = new(HardpointRole.Arm, "Atout de race", 2000, 34, []),
    };
}

public static class Station
{
    public const string Name = "Station spatiale";
    public const double Radius = 90;
    public const double ConstructionRadius = 650;
    public static readonly IReadOnlyList<WeaponDef> Weapons = [Data.Weapons.Flak];

    public static readonly IReadOnlyList<StationLevel> Levels =
    [
        new(Income: 6, Hull: 4500, Shield: 1500, ShieldRegen: 5, UpgradeCost: 0, UpgradeTime: 0, Hardpoints:
        [
            new(HardpointRole.Shipyard, 0, -100),
            new(HardpointRole.Hangar, 0, 100),
            new(HardpointRole.Shield, -70, 0),
            new(HardpointRole.Turret, 75, -70),
            new(HardpointRole.Turret, 75, 70),
        ]),
        // Upgrades cost far more than in the web version, for longer games where each level is
        // an event, and every level is sturdier so that a station holds while its owner saves up.
        // Dearer again by half and more on 2026-12-26, for each level to last. Level 4 (not in the web version) unlocks the titan.
        new(Income: 8, Hull: 6500, Shield: 2200, ShieldRegen: 7, UpgradeCost: 6000, UpgradeTime: 90, Hardpoints:
        [
            new(HardpointRole.Turret, -75, -70),
            new(HardpointRole.Turret, -75, 70),
            new(HardpointRole.Hangar, 105, 0),
        ]),
        new(Income: 10, Hull: 9000, Shield: 3000, ShieldRegen: 10, UpgradeCost: 14000, UpgradeTime: 150, Hardpoints:
        [
            new(HardpointRole.HeavyTurret, 0, -150),
            new(HardpointRole.HeavyTurret, 0, 150),
        ]),
        new(Income: 14, Hull: 13000, Shield: 4200, ShieldRegen: 14, UpgradeCost: 22000, UpgradeTime: 210, Hardpoints:
        [
            new(HardpointRole.HeavyTurret, -150, 0),
            new(HardpointRole.HeavyTurret, 150, 0),
            new(HardpointRole.Shield, 70, 0),
        ]),
        // Level 5, the citadel (not in the web version): the leviathan, the colossus, the star
        // lance and the last research level wait for it, each at a price that keeps them apart,
        // and its siege shield (Ability) holds the base a while.
        new(Income: 18, Hull: 18000, Shield: 6000, ShieldRegen: 18, UpgradeCost: 50000, UpgradeTime: 270, Hardpoints:
        [
            new(HardpointRole.HeavyTurret, 106, -106),
            new(HardpointRole.HeavyTurret, -106, 106),
        ]),
    ];

    /// <summary>The level whose ability the station gains, and that ability.</summary>
    public const int SiegeLevel = 5;
    public const AbilityId SiegeAbility = AbilityId.SiegeShield;
    /// <summary>Where a doctrine's part goes on the station (with the station at angle 0): a corner no level fills.</summary>
    public static readonly HardpointSlot DoctrineSlot = new(HardpointRole.Shield, 106, 106);
}

public static class Buildables
{
    /// <summary>Radius around a built mine where platforms and repair docks may go.</summary>
    public const double MineZone = 350;
    /// <summary>Outside every build area, a mine or an outpost needs one of the faction's ships this close...</summary>
    public const double HoldRange = 400;
    /// <summary>...and no enemy ship or gun this close.</summary>
    public const double DangerRange = 600;
    public const int MaxQueue = 8;
    public const double RelayRadius = 600, RelayPace = 1.5;
    /// <summary>A station's lost parts come back on their own: seconds to rebuild one, once left alone this long.</summary>
    public const double RebuildTime = 90;
    public const double RebuildQuiet = 20;
    /// <summary>Defense platforms each build area holds at most (not in the web version).</summary>
    public const int StationPlatforms = 3, OutpostPlatforms = 2, MinePlatforms = 1;
    /// <summary>
    /// An outpost stands at least this far from the faction's station and from its other
    /// outposts (not in the web version): their build areas, 750 across at the last level, then
    /// never overlap, and an outpost holds new ground instead of thickening the old.
    /// </summary>
    public const double OutpostSpacing = 1500;

    public static readonly IReadOnlyList<BuildableType> All = Enum.GetValues<BuildableType>();

    public static double Reach(Faction race, BuildableType type)
    {
        var def = Defs[type];
        if (type == BuildableType.Relay) return RelayRadius;
        if (def.Zone is double zone) return zone;
        if (def.Repair is { } repair) return repair.Range;
        return Weapons.MaxRange(def.Weapons) * Factions.Trait(race).Range;
    }

    public static bool Builds(Faction race, BuildableType type) => Defs[type].Race is not Faction only || only == race;

    /// <summary>The ion cannon's bolt: it tears down shields, three times its damage.</summary>
    static readonly WeaponDef IonBolt = new(WeaponKind.Ray, 900, 90, 5, 1200, Mult: new SizeMult(Small: 0.1, Medium: 0.8), ShieldMult: 3);

    public static readonly IReadOnlyDictionary<BuildableType, BuildableDef> Defs = new Dictionary<BuildableType, BuildableDef>
    {
        // Built to last (not in the web version: 900 hull for 400 cr, 2 000 at its last level):
        // a defense holds while its owner gathers a fleet, and costs what a few ships would.
        [BuildableType.Platform] = new(BuildableType.Platform, "Plateforme de défense", Hull: 2000, Shield: 500, ShieldRegen: 6, Radius: 22,
            Cost: 750, BuildTime: 25, MinStationLevel: 1,
            Weapons: [Weapons.Laser with { Range = 450, Damage = 14 }, Weapons.Flak],
            NearMines: true,
            Tiers:
            [
                new(1350, 40, 3500, 900, [Weapons.Laser with { Range = 470, Damage = 20 }, Weapons.Flak]),
                new(2250, 55, 6000, 1500, [Weapons.Laser with { Range = 500, Damage = 24 }, Weapons.Laser with { Range = 500, Damage = 24 }, Weapons.Flak]),
                // The bastion: a great deck carrying four turrets of its own, destructible and
                // rebuilt like the station's, two heavy ones fore and aft, two light ones abeam.
                new(4500, 75, 10000, 2500, [Weapons.Laser with { Range = 520, Damage = 26 }, Weapons.Laser with { Range = 520, Damage = 26 }, Weapons.Flak],
                    MinStationLevel: 3, Radius: 34, Hardpoints:
                    [
                        new(HardpointRole.HeavyTurret, 38, 0),
                        new(HardpointRole.HeavyTurret, -38, 0),
                        new(HardpointRole.Turret, 0, -36),
                        new(HardpointRole.Turret, 0, 36),
                    ]),
            ]),
        // Levels 2 and 3 (not in the web version): money spent where it stands rather than on new
        // ground, and a mine worth defending, and hunting.
        [BuildableType.Mine] = new(BuildableType.Mine, "Mine d'astéroïdes", Hull: 700, Shield: 0, ShieldRegen: 0, Radius: 26,
            Cost: 650, BuildTime: 30, MinStationLevel: 1, Weapons: [], Income: 8,
            Tiers:
            [
                new(900, 40, 1100, 0, Income: 11),
                new(1500, 55, 1500, 0, [Weapons.Flak], MinStationLevel: 2, Income: 14),
            ]),
        [BuildableType.Outpost] = new(BuildableType.Outpost, "Avant-poste", Hull: 1000, Shield: 300, ShieldRegen: 5, Radius: 30,
            Cost: 900, BuildTime: 30, MinStationLevel: 1, Weapons: [Weapons.Flak], Zone: 450,
            Tiers:
            [
                new(750, 30, 1500, 450, [Weapons.Flak, Weapons.Laser with { Range = 450, Damage = 14 }], Zone: 600),
                new(1200, 45, 2200, 650, [Weapons.Flak, Weapons.Laser with { Range = 480, Damage = 18 }, Weapons.Laser with { Range = 480, Damage = 18 }], Zone: 750),
            ]),
        [BuildableType.RepairDock] = new(BuildableType.RepairDock, "Dock de réparation", Hull: 900, Shield: 200, ShieldRegen: 5, Radius: 30,
            Cost: 750, BuildTime: 25, MinStationLevel: 1, Weapons: [], Repair: new(280, 15), NearMines: true,
            Tiers: [new(1050, 40, 1300, 300, Repair: new(380, 22))]),
        [BuildableType.IonCannon] = new(BuildableType.IonCannon, "Canon ionique", Hull: 1400, Shield: 400, ShieldRegen: 8, Radius: 26,
            Cost: 1900, BuildTime: 45, MinStationLevel: 3,
            // Its bolts tear down shields, three times their damage: at 18 damage a second on hulls
            // and nothing else, it was a dear and weaker platform of a longer reach.
            Weapons: [IonBolt],
            // A little farther, never as far as artillery (950): siege guns stay the answer to defenses.
            Tiers: [new(3000, 70, 1900, 550, [IonBolt with { Range = 940, Cooldown = 4 }], MinStationLevel: 4)]),
        // Research goes on only while one stands; a skirmish gives one beside each station.
        [BuildableType.Lab] = new(BuildableType.Lab, "Laboratoire", Hull: 1200, Shield: 400, ShieldRegen: 5, Radius: 34,
            Cost: 1000, BuildTime: 40, MinStationLevel: 1, Weapons: [],
            Tiers:
            [
                new(1800, 60, 1600, 550, MinStationLevel: 2, Research: 1.2),
                new(3750, 90, 2200, 750, MinStationLevel: 3, Research: 1.35),
            ]),
        // The endgame weapon (not in the web version): one per faction, at the price of a fleet,
        // striking anywhere on the map every four minutes. Bring it down to stop it.
        [BuildableType.StarLance] = new(BuildableType.StarLance, "Lance stellaire", Hull: 8000, Shield: 3000, ShieldRegen: 15, Radius: 52,
            Cost: 50000, BuildTime: 300, MinStationLevel: Station.SiegeLevel, Weapons: [], Ability: AbilityId.StarLance),
        [BuildableType.Wall] = new(BuildableType.Wall, "Mur-rempart", Hull: 2600, Shield: 600, ShieldRegen: 8, Radius: 34,
            Cost: 750, BuildTime: 28, MinStationLevel: 1, Weapons: [], NearMines: true,
            Tiers: [new(1500, 45, 4800, 1000, MinStationLevel: 2)], Ability: AbilityId.Taunt, Race: Faction.Orghast),
        [BuildableType.Spire] = new(BuildableType.Spire, "Aiguille de cristal", Hull: 1100, Shield: 500, ShieldRegen: 6, Radius: 26,
            Cost: 1300, BuildTime: 32, MinStationLevel: 2, Weapons: [Weapons.Beam with { Range = 700, Damage = 26 }],
            Tiers: [new(2400, 55, 1600, 750, [Weapons.Beam with { Range = 800, Damage = 40 }], MinStationLevel: 3)], Race: Faction.Aelith),
        [BuildableType.Relay] = new(BuildableType.Relay, "Relais", Hull: 1200, Shield: 500, ShieldRegen: 6, Radius: 28,
            Cost: 900, BuildTime: 28, MinStationLevel: 1, Weapons: [Weapons.Flak], NearMines: true, Race: Faction.Mekhane),
    };
}
