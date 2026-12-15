// The ancient researches of the campaign (not in the web version): what the ruins give (fragments),
// and what an Institute makes of them. Three branches, seven studies; each eats fragments, credits and
// time. Everything a designer may want to tune lives here, in one place, in "turns" of AncientTurn
// seconds of galaxy time: the maquette the rule comes from counted in turns.
namespace SandboxShip.Sim.Data;

/// <summary>What a ruin holds: part of a weapon, of a hull or of a core.</summary>
public enum Fragment { Weapon, Hull, Core }

public enum AncientBranch { Weapons, Ship, Tech }

/// <summary>
/// The studies, in the order of their branches. Written by number on the wire and in snapshots: new ones go at the end.
/// </summary>
public enum AncientTech { Resonance, FirstLance, Cataclysm, SentinelPlans, SentinelShip, Alloys, StableCore }

/// <summary>A study: what it costs in fragments (by kind), credits and turns, and the study it needs done first, in its branch.</summary>
public sealed record AncientDef(AncientTech Id, AncientBranch Branch, string Name, string Effect, int Weapon, int Hull, int Core, double Credits, int Turns, AncientTech? Needs = null)
{
    public int Of(Fragment kind) => kind switch { Fragment.Weapon => Weapon, Fragment.Hull => Hull, _ => Core };

    /// <summary>Fragments in all.</summary>
    public int Total => Weapon + Hull + Core;

    /// <summary>Whether the study is a weapon, fired at a planet.</summary>
    public bool IsWeapon => Id is AncientTech.FirstLance or AncientTech.Cataclysm;
}

public static class Ancients
{
    /// <summary>
    /// Seconds of galaxy time in a turn: the unit of the maquette (a probe takes one, a study three to seven, a weapon
    /// recharges in six, mistrust falls by one). At 20 s a dig, three turns, takes a minute.
    /// </summary>
    public const double Turn = 20;

    /// <summary>Fragment names, as the player reads them.</summary>
    public static string Name(Fragment kind) => kind switch { Fragment.Weapon => "arme", Fragment.Hull => "coque", _ => "noyau" };

    public static string Plural(Fragment kind) => kind switch { Fragment.Weapon => "armes", Fragment.Hull => "coques", _ => "noyaux" };

    public static string Name(AncientBranch branch) => branch switch
    {
        AncientBranch.Weapons => "Armes de destruction",
        AncientBranch.Ship => "Vaisseau antique",
        _ => "Technologies",
    };

    public static readonly IReadOnlyList<AncientTech> All = Enum.GetValues<AncientTech>();

    // Fragments scarce (a galaxy holds a handful of ruins) and credits dear: a study is a project, as a Lance stellaire is.
    public static readonly IReadOnlyDictionary<AncientTech, AncientDef> Defs = new Dictionary<AncientTech, AncientDef>
    {
        [AncientTech.Resonance] = new(AncientTech.Resonance, AncientBranch.Weapons, "Résonance",
            "Les sentinelles te laissent approcher : garde des ruines −20 %.", Weapon: 1, Hull: 0, Core: 0, Credits: 1000, Turns: 3),
        [AncientTech.FirstLance] = new(AncientTech.FirstLance, AncientBranch.Weapons, "Lance du Premier Âge",
            "Frappe orbitale : détruit les défenses d'une planète ennemie et la moitié de sa garnison. Recharge 2 min.",
            Weapon: 2, Hull: 0, Core: 1, Credits: 3000, Turns: 5, Needs: AncientTech.Resonance),
        [AncientTech.Cataclysm] = new(AncientTech.Cataclysm, AncientBranch.Weapons, "Cataclysme",
            "Détruit toute la flotte d'une planète ennemie et baisse sa station d'un niveau. Les autres camps s'en souviennent.",
            Weapon: 3, Hull: 0, Core: 2, Credits: 8000, Turns: 7, Needs: AncientTech.FirstLance),
        [AncientTech.SentinelPlans] = new(AncientTech.SentinelPlans, AncientBranch.Ship, "Plans de la Sentinelle",
            "Déchiffre les plans de la coque antique.", Weapon: 0, Hull: 2, Core: 0, Credits: 2000, Turns: 4),
        [AncientTech.SentinelShip] = new(AncientTech.SentinelShip, AncientBranch.Ship, "Sentinelle ancienne",
            "Débloque un vaisseau unique, très puissant, à construire dans un chantier de niveau 3.",
            Weapon: 0, Hull: 2, Core: 1, Credits: 5000, Turns: 6, Needs: AncientTech.SentinelPlans),
        [AncientTech.Alloys] = new(AncientTech.Alloys, AncientBranch.Tech, "Alliages anciens",
            "Blindage de tous tes vaisseaux +15 %.", Weapon: 0, Hull: 1, Core: 0, Credits: 1200, Turns: 3),
        [AncientTech.StableCore] = new(AncientTech.StableCore, AncientBranch.Tech, "Noyau stable",
            "Un niveau de recherche de boucliers gratuit.", Weapon: 0, Hull: 0, Core: 1, Credits: 1800, Turns: 4, Needs: AncientTech.Alloys),
    };

    /// <summary>The studies of a branch, in order.</summary>
    public static IEnumerable<AncientDef> Of(AncientBranch branch) => All.Select(t => Defs[t]).Where(d => d.Branch == branch);

    // The ruins.

    /// <summary>The guard of a ruin by what it holds, in points of fleet (a frigate is 2), before the variation of its site.</summary>
    public static int BaseGuard(Fragment kind) => kind switch { Fragment.Weapon => 8, Fragment.Hull => 14, _ => 20 };

    /// <summary>Points a ruin's guard may add, drawn when the galaxy is made: 0, +4 or +10.</summary>
    public static readonly IReadOnlyList<int> GuardSteps = [0, 4, 10];

    /// <summary>The guard falls by this share for a side that studied the Resonance.</summary>
    public const double ResonanceCut = 0.2;

    /// <summary>A fleet must stay this long on a ruin to dig it, in turns; one twice as strong as the guard brings home a second fragment.</summary>
    public const int DigTurns = 3;
    public const double DoubleGuard = 2;

    /// <summary>Credits and turns of a probe: from afar, it tells the guard and the fragment of a ruin.</summary>
    public const double ProbeCost = 150;
    public const int ProbeTurns = 1;

    /// <summary>The ruins in a galaxy: a fifth of its planets, three at least (the existing ruins count among them).</summary>
    public static int SiteCount(int planets) => Math.Max(3, planets / 5);

    // The institute.

    /// <summary>Price, time and station level of the Institute, a building of the ground that stays with its planet.</summary>
    public const double InstituteCost = 5000, InstituteTime = 90;
    public const int InstituteStation = 2;

    // The weapons.

    /// <summary>Seconds a weapon takes to charge again after a shot, and the lanes it reaches from the Institute's planet.</summary>
    public const double LanceRecharge = 6 * Turn, CataclysmRecharge = 6 * Turn;
    public const int Reach = 3;

    /// <summary>The mistrust of the other camps a shot adds to the shooter's, 0 to 100; it falls by one a turn.</summary>
    public const double LanceMistrust = 15, CataclysmMistrust = 40, MistrustMax = 100;

    /// <summary>The mistrust at which the AIs refuse any truce.</summary>
    public const double Dreaded = 60;

    /// <summary>The share of that mistrust that sinks every AI's trust in the shooter.</summary>
    public const double TrustShare = 0.5;

    /// <summary>The station level a yard needs to build the Sentinel (its price and points are its class's: Ships.Defs, Reserves.Points).</summary>
    public const int SentinelStation = 3;
}
