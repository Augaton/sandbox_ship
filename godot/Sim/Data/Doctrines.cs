// A station's doctrine (not in the web version): at level 3, each side picks once for the battle
// what its base is for. A fortress holds, an arsenal turns out ships, a trading post pays. Its part
// on the station (Station.DoctrineSlot) shows the choice to everyone.
namespace SandboxShip.Sim.Data;

public enum StationDoctrine { None, Fortress, Arsenal, Trade }

public sealed record StationDoctrineDef(StationDoctrine Id, string Name, string Effect, string Part, HardpointRole Role);

public static class StationDoctrines
{
    /// <summary>The station level from which a doctrine may be picked.</summary>
    public const int MinStationLevel = 3;

    /// <summary>Fortress: the station's shield and its regeneration, its own guns' reach, the price of platforms.</summary>
    public const double FortressShield = 1.5, FortressRegen = 2, FortressRange = 1.15, FortressPlatformCost = 0.75;
    /// <summary>Arsenal: ship building time, and the price of large ships.</summary>
    public const double ArsenalBuildTime = 0.8, ArsenalLargeCost = 0.9;
    /// <summary>Trading post: credits a second added to the station's, mines' income, the share of a ship's value paid for bringing it down.</summary>
    public const double TradeIncome = 5, TradeMines = 1.25, TradeBounty = 0.3;

    public static readonly IReadOnlyList<StationDoctrine> All = [StationDoctrine.Fortress, StationDoctrine.Arsenal, StationDoctrine.Trade];

    public static readonly IReadOnlyDictionary<StationDoctrine, StationDoctrineDef> Defs = new Dictionary<StationDoctrine, StationDoctrineDef>
    {
        [StationDoctrine.Fortress] = new(StationDoctrine.Fortress, "Forteresse",
            "Bouclier de la station +50 %, régénération ×2, portée de ses tourelles +15 %, plateformes −25 % de coût",
            "Un générateur de bouclier de plus", HardpointRole.Shield),
        [StationDoctrine.Arsenal] = new(StationDoctrine.Arsenal, "Arsenal",
            "Vaisseaux construits 20 % plus vite, grands vaisseaux −10 % de coût",
            "Un second chantier naval : la production tient si le premier tombe", HardpointRole.Shipyard),
        [StationDoctrine.Trade] = new(StationDoctrine.Trade, "Comptoir",
            "Revenu de la station +5 cr/s, mines +25 %, primes de destruction 30 % au lieu de 20 %",
            "Des docks marchands", HardpointRole.Market),
    };
}
