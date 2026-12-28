// Active abilities: one per ship class and one per hero, used by the player or, when
// automatic, by the faction itself. Port of src/data/abilities.ts.
namespace SandboxShip.Sim.Data;

public enum AbilityId
{
    Sprint, Repair, Salvo, Overcharge, Barrage, Broadside, Spinal,
    // Not in the web version: the bulwark's and the carrier's.
    Taunt, Launch,
    // Heroes only: one each.
    OrbitalStrike, HuntMark, FieldTurret,
    ShieldDome, Cloak, Emp,
    Swarm, Spores, Graft,
    // Not in the web version: the star lance's blow, the jammer's, the citadel's.
    StarLance, Jam, SiegeShield,
    Flares, Saturation, Charge,
    AnvilGun, IonSpear, SiphonDart, RockThrower, Harpoon, Prism, Broodcast, Resonator,
}

/// <summary>What the player picks to use it: nothing, a spot on the map, or an enemy.</summary>
public enum AbilityTarget { Self, Point, Enemy }

public sealed record AbilityDef(
    AbilityId Id, string Name, string Description, double Cooldown,
    // Seconds the effect lasts; 0 for an instant effect.
    double Duration,
    AbilityTarget Target,
    // Color of its marks on the battlefield.
    uint Color,
    // How far from the ship a point or an enemy may be picked.
    double? Range = null,
    // Radius of the area it covers.
    double? Radius = null);

public static class Abilities
{
    const uint Gold = 0xe8a13a;
    const uint Red = 0xe05a4a;
    const uint Green = 0x6fd08c;
    const uint Blue = 0x5aa9e6;
    const uint Star = 0xfff2d0;

    /// <summary>Admirals' passive command: allies this close deal more damage and fly faster.</summary>
    public const double CommandRadius = 500;
    /// <summary>Seconds that abilities' effects last on their targets.</summary>
    public const double Marked = 12, Stunned = 4, Corroded = 8, Taunted = 8, Jammed = 10;
    /// <summary>Share of their reach jammed weapons keep.</summary>
    public const double JamReach = 0.6;
    /// <summary>Delay before the spinal beam fires, and before an orbital strike lands.</summary>
    public const double SpinalCharge = 2, OrbitalDelay = 2.5;
    /// <summary>Seconds a ship holds its heading once its spinal beam fires: as long as the beam shows.</summary>
    public const double SpinalHold = 0.8;
    /// <summary>The star lance's blow: seconds of warning, seen by all, then its damage over its whole radius.</summary>
    public const double StarLanceDelay = 5, StarLanceDamage = 9000;
    /// <summary>
    /// Share of a blow from the sky (orbital strike, spinal beam, star lance) that each part caught
    /// in it takes, the ship or structure it is on taking the whole of it once.
    /// </summary>
    public const double PartShare = 0.25;
    public const int SaturationShells = 6;
    public const double SaturationShare = 0.4;
    public const double ChargeTaken = 0.7, ChargeBlow = 1.25;

    public static readonly IReadOnlyDictionary<AbilityId, AbilityDef> Defs = new Dictionary<AbilityId, AbilityDef>
    {
        [AbilityId.Sprint] = new(AbilityId.Sprint, "Postcombustion", "Vitesse doublée pendant 5 s.", 20, 5, AbilityTarget.Self, Blue),
        [AbilityId.Repair] = new(AbilityId.Repair, "Réparation d'urgence", "Répare de 25 % les alliés proches.", 40, 0, AbilityTarget.Self, Green, Radius: 260),
        [AbilityId.Salvo] = new(AbilityId.Salvo, "Salve", "Cadence de tir triplée pendant 6 s.", 30, 6, AbilityTarget.Self, Gold),
        [AbilityId.Overcharge] = new(AbilityId.Overcharge, "Surcharge des boucliers", "Boucliers pleins, recharge ×4 pendant 8 s.", 35, 8, AbilityTarget.Self, Blue),
        [AbilityId.Barrage] = new(AbilityId.Barrage, "Tir de barrage", "Dégâts +50 % pendant 8 s.", 40, 8, AbilityTarget.Self, Red),
        [AbilityId.Broadside] = new(AbilityId.Broadside, "Bordée", "Toutes les tourelles rechargées, dégâts ×2 pendant 5 s.", 45, 5, AbilityTarget.Self, Red),
        [AbilityId.Spinal] = new(AbilityId.Spinal, "Rayon spinal",
            "Le vaisseau s'arrête et tourne sa proue vers le point visé. Après 2 s de charge au moins, un rayon de 1200 de long part de la proue et frappe tout ce qui est sur sa ligne (900 dégâts).", 50, 0, AbilityTarget.Point, Gold, Range: 1200),
        [AbilityId.Taunt] = new(AbilityId.Taunt, "Provocation",
            "Les ennemis à 650 ou moins le prennent pour cible pendant 8 s (sauf ordre d'attaque explicite).", 30, 8, AbilityTarget.Self, Red, Radius: 650),
        [AbilityId.Launch] = new(AbilityId.Launch, "Catapultes",
            "Ses hangars lancent trois fois plus vite pendant 12 s.", 40, 12, AbilityTarget.Self, Blue),
        [AbilityId.OrbitalStrike] = new(AbilityId.OrbitalStrike, "Bombardement orbital",
            "Après 2,5 s, une zone explose : 650 dégâts à tous les ennemis dedans. Le délai laisse le temps de fuir.", 45, 0, AbilityTarget.Point, Red, Range: 1000, Radius: 220),
        [AbilityId.HuntMark] = new(AbilityId.HuntMark, "Marque du chasseur", "La cible subit +50 % de dégâts de toutes parts pendant 12 s.", 25, 0, AbilityTarget.Enemy, Red, Range: 700),
        [AbilityId.FieldTurret] = new(AbilityId.FieldTurret, "Tourelle de campagne", "Déploie une plateforme de défense armée pendant 45 s.", 50, 0, AbilityTarget.Point, Gold, Range: 300),
        [AbilityId.ShieldDome] = new(AbilityId.ShieldDome, "Dôme de bouclier", "Les alliés sous le dôme subissent 50 % de dégâts en moins pendant 10 s.", 50, 10, AbilityTarget.Self, Blue, Radius: 380),
        [AbilityId.Cloak] = new(AbilityId.Cloak, "Camouflage", "Invisible et intouchable pendant 8 s, dégâts ×2 en embuscade.", 30, 8, AbilityTarget.Self, Blue),
        [AbilityId.Emp] = new(AbilityId.Emp, "Impulsion IEM", "Les ennemis proches perdent leurs boucliers et restent paralysés 4 s.", 45, 0, AbilityTarget.Self, Blue, Radius: 350),
        [AbilityId.Swarm] = new(AbilityId.Swarm, "Essaim", "Lâche 8 chasseurs organiques qui vivent 30 s.", 50, 0, AbilityTarget.Self, Green),
        [AbilityId.Spores] = new(AbilityId.Spores, "Spores corrosives", "Ronge la coque de la cible, à travers les boucliers, pendant 8 s.", 30, 0, AbilityTarget.Enemy, Green, Range: 600),
        [AbilityId.Graft] = new(AbilityId.Graft, "Greffe", "Les alliés proches régénèrent 3 % de leur coque par seconde pendant 10 s.", 50, 10, AbilityTarget.Self, Green, Radius: 420),
        [AbilityId.StarLance] = new(AbilityId.StarLance, "Frappe stellaire",
            "Après 5 s d'alerte visible de tous, un rayon venu des étoiles frappe n'importe quel point de la carte : 9 000 dégâts dans un grand rayon.",
            240, 0, AbilityTarget.Point, Star, Range: 1e6, Radius: 420),
        [AbilityId.Jam] = new(AbilityId.Jam, "Brouillage",
            "Dans la zone, les ennemis, bâtiments compris, perdent 40 % de leur portée et leurs boucliers ne se rechargent plus pendant 10 s.",
            35, 0, AbilityTarget.Point, Blue, Range: 700, Radius: 320),
        // The citadel's (station level 5): the shield dome's rule over the whole base.
        [AbilityId.SiegeShield] = new(AbilityId.SiegeShield, "Bouclier de siège",
            "La station et ses bâtiments à moins de 650 encaissent 50 % de dégâts en moins pendant 20 s.", 180, 20, AbilityTarget.Self, Blue, Radius: 650),
        [AbilityId.Flares] = new(AbilityId.Flares, "Leurres",
            "Détruit en vol les torpilles, missiles et obus ennemis à 380 ou moins.", 24, 0, AbilityTarget.Self, Gold, Radius: 380),
        [AbilityId.Saturation] = new(AbilityId.Saturation, "Tir de saturation",
            "Six obus à 40 % de puissance s'abattent l'un après l'autre dans la zone visée. La défense antimissile peut les arrêter.", 40, 0, AbilityTarget.Point, Red, Range: 950, Radius: 200),
        [AbilityId.Charge] = new(AbilityId.Charge, "Charge blindée",
            "Pendant 6 s, il encaisse 30 % de dégâts en moins et ses chocs font 25 % de dégâts en plus.", 35, 6, AbilityTarget.Self, Red),
        [AbilityId.AnvilGun] = new(AbilityId.AnvilGun, "Canon Enclume",
            "Après 2,5 s de charge, un obus énorme frappe une seule cible : 3 600 dégâts.", 60, 0, AbilityTarget.Enemy, Red, Range: 1000),
        [AbilityId.IonSpear] = new(AbilityId.IonSpear, "Lance ionique",
            "Après 2,5 s de charge, un trait de 1 200 de long vide jusqu'à 4 500 de bouclier à tous les ennemis de la ligne et les paralyse 3 s.", 60, 0, AbilityTarget.Point, Blue, Range: 1200),
        [AbilityId.SiphonDart] = new(AbilityId.SiphonDart, "Dard siphon",
            "Traverse les boucliers d'un vaisseau : 2 000 dégâts à la coque, dont la moitié répare le tireur.", 60, 0, AbilityTarget.Enemy, Green, Range: 850),
        [AbilityId.RockThrower] = new(AbilityId.RockThrower, "Catapulte à astéroïdes",
            "Un rocher s'écrase après 2,8 s : 2 600 dégâts à tous les ennemis de la zone, 60 % de plus aux bâtiments.", 60, 0, AbilityTarget.Point, Gold, Range: 1300, Radius: 240),
        [AbilityId.Harpoon] = new(AbilityId.Harpoon, "Harpon",
            "2 800 dégâts à un vaisseau, puis le câble le tire vers le tireur pendant 6 s.", 60, 0, AbilityTarget.Enemy, Gold, Range: 950),
        [AbilityId.Prism] = new(AbilityId.Prism, "Prisme",
            "Un rayon de 1 400 dégâts rebondit sur trois autres ennemis proches, 30 % plus faible à chaque fois.", 60, 0, AbilityTarget.Enemy, Blue, Range: 950),
        [AbilityId.Broodcast] = new(AbilityId.Broodcast, "Ruche de flanc",
            "Lâche 24 missiles vivants de 145 dégâts sur la cible et ses voisins. La défense antimissile peut les arrêter.", 60, 0, AbilityTarget.Enemy, Green, Range: 950),
        [AbilityId.Resonator] = new(AbilityId.Resonator, "Canon à résonance",
            "Trois ondes frappent la même zone : 800, 1 200 puis 1 800 dégâts. S'en éloigner à temps évite les dernières.", 60, 0, AbilityTarget.Point, Blue, Range: 1050, Radius: 190),
    };

    public const ulong AllMask = (1ul << 32) - 1;

    public static ulong Bit(AbilityId id) => 1ul << (int)id;
}
