// Gameplay definitions only: no Godot, no sprite paths. Port of src/data/units.ts; the
// order of every list matters, the AI draws from them with the shared random generator.
namespace SandboxShip.Sim.Data;

public enum Faction
{
    Klaed, Nairan, Nautolan,
    // Not playable, not in the web version: the neutral guardians of raid sites.
    Errant,
    Orghast, Vahri, Aelith, Xyrr, Mekhane,
}

/// <summary>Damage multipliers are keyed by the size class of the target.</summary>
public enum SizeClass { Small, Medium, Large, Structure }

/// <summary>
/// The web version's four, then this version's: a beam that holds on its target (no projectile),
/// swarm missiles, and ion bolts that tear down shields.
/// </summary>
public enum WeaponKind { Bullet, Laser, Torpedo, Ray, Beam, Missile, Ion }

public enum ShipClass
{
    Scout, Fighter, Bomber, Support, Torpedo, Frigate, Battlecruiser,
    // Not in the web version: a tank and a carrier.
    Bulwark, Carrier,
    Dreadnought, Titan,
    // Not in the web version: the tier above the titan, and the neutral raid boss nobody builds.
    Leviathan, Colossus,
    // Not in the web version either: a siege gun against defenses, an escort against craft and
    // missiles, a jammer, and a cruiser the enemy only sees up close or when it fires. Last, so
    // that the classes before them keep their numbers.
    Artillery, Corvette, Jammer, Stealth,
    // Not in the web version: the pod a rescued elite's crew gets out in (Rescues.cs), never built.
    EscapePod,
    // Not in the web version: the ancients' sentinel, one to a camp, built in a campaign after its study (Ancients.cs).
    Sentinel,
    // Not in the web version: no gun, an armored prow, it charges what it is sent at (Movement.Ram, Collisions.cs).
    Rammer,
    Interceptor, Brood,
}

/// <summary>What sets a faction apart. Multipliers apply to everything it fields.</summary>
public sealed record FactionTrait(
    string Name, string Description,
    double Damage = 1, double Shield = 1, double Hull = 1, double Speed = 1,
    // Ship prices.
    double Cost = 1,
    // Share of max hull a ship repairs by itself each second.
    double HullRegen = 0,
    double Range = 1, double BuildTime = 1, double Recharge = 1, double Bounty = 1,
    BuildableType? Building = null);

public sealed record FactionDef(string Name, uint Color, FactionTrait Trait);

/// <summary>Damage against each size class; 1 where nothing is said.</summary>
public sealed record SizeMult(double Small = 1, double Medium = 1, double Large = 1, double Structure = 1)
{
    public static readonly SizeMult None = new();

    public double Of(SizeClass size) => size switch
    {
        SizeClass.Small => Small,
        SizeClass.Medium => Medium,
        SizeClass.Large => Large,
        _ => Structure,
    };
}

/// <summary>
/// A weapon. A beam's Damage is per second. Not in the web version: a burst of `Burst` shots
/// `BurstGap` seconds apart, Cooldown being the reload after it; point defense, which shoots
/// down torpedoes and missiles in flight; how hard it hits shields and hulls (ion bolts); and
/// how far it shells a spot on the ground, seen or not (the Bombard order, Combat.Shell), 0 for
/// a weapon that only fires at what it sees.
/// </summary>
public sealed record WeaponDef(
    WeaponKind Kind, double Range, double Damage, double Cooldown, double ProjectileSpeed,
    bool Homing = false, SizeMult? Mult = null,
    int Burst = 1, double BurstGap = 0, bool PointDefense = false, double ShieldMult = 1, double HullMult = 1, double AreaRange = 0)
{
    public SizeMult Multipliers => Mult ?? SizeMult.None;

    /// <summary>A single heavy round that hits hulls harder than shields: the railgun's (Weapons.Rail), told from flak and the burst cannon by it.</summary>
    public bool IsRail => Kind == WeaponKind.Bullet && Burst == 1 && !PointDefense && HullMult > ShieldMult;

    /// <summary>A salvo of rockets that fly straight, unlike the swarm's homing missiles: the rocket launcher's (Weapons.Rockets).</summary>
    public bool IsRocket => Kind == WeaponKind.Missile && !Homing;
}

public sealed record RepairDef(double Range, double Rate);

public sealed record ShipDef(
    ShipClass Id, string Name, SizeClass Size,
    double Hull, double Shield, double ShieldRegen, double Speed, double Accel, double TurnRate, double Radius,
    // Hangar craft are free and have no cost or build time; nor has the escape pod, never built.
    bool FromHangar, double Cost, double BuildTime, int MinStationLevel,
    // Weapons of ships without hardpoints; ships with hardpoints carry theirs on their turrets.
    IReadOnlyList<WeaponDef> Weapons,
    RepairDef? Repair = null,
    // Destructible parts: turrets, engines, shield generator, hangar.
    IReadOnlyList<HardpointSlot>? Hardpoints = null,
    AbilityId? Ability = null,
    // More abilities, for the biggest ships (not in the web version).
    IReadOnlyList<AbilityId>? Extra = null,
    // Ships delivered per order; cost and build time are for the whole squadron.
    int? Squad = null,
    // At most this many at a time per faction, counting those being built.
    int? Limit = null,
    // Half the width of a long hull, a capsule along its heading (Radius long either side of its
    // middle); 0 for a round one. Not in the web version.
    double Beam = 0,
    // Built only in a campaign, once its study is done (GalaxyAncients.cs): never in a battle's yards, never hired.
    bool Antique = false,
    // A ship made to ram (Movement.Ram), with no gun: what its blows do bow first is multiplied by
    // this, what they cost it divided by it (Collisions.Hit); 0 for every other ship.
    double Prow = 0,
    Faction? Race = null)
{
    public bool Unique => Limit is not null;

    /// <summary>How far its weapons shell a spot (WeaponDef.AreaRange): what the Bombard order takes; 0 for a ship that cannot.</summary>
    public double AreaRange
    {
        get
        {
            var r = 0.0;
            for (var i = 0; i < Weapons.Count; i++) r = Math.Max(r, Weapons[i].AreaRange);
            return r;
        }
    }

    /// <summary>Why one more cannot be ordered, once the limit is reached.</summary>
    public string LimitReason => Limit == 1
        // The Sentinel's name is feminine: "Un seul Sentinelle" would read wrong.
        ? Antique ? $"{Name} : une seule à la fois" : $"Un seul {Name} à la fois"
        : $"{Name} : {Limit} au plus à la fois";
}

public static class Factions
{
    /// <summary>The playable factions; the Errants are neutral and only guard raid sites.</summary>
    public static readonly IReadOnlyList<Faction> All = [Faction.Klaed, Faction.Nairan, Faction.Nautolan, Faction.Orghast, Faction.Vahri, Faction.Aelith, Faction.Xyrr, Faction.Mekhane];

    public static readonly IReadOnlyList<Faction> Founders = [Faction.Klaed, Faction.Nairan, Faction.Nautolan];

    public static readonly IReadOnlyDictionary<Faction, FactionDef> Defs = new Dictionary<Faction, FactionDef>
    {
        // +17 % and −10 %, down from +22 % on 2026-12-27 (+10 % and −15 % in the web version). First +15 %: the Kla'ed won a quarter
        // of the zone control games and a third of the regicides, where holding on decides. Then the
        // unit prices and powers of 2026-12-24 took them under half the skirmishes; ten points more
        // damage are worth about nine more wins in a hundred, ten more shields nothing measurable.
        [Faction.Klaed] = new("Kla'ed", 0xe0563b, new("Assaut", "Armes +17 %, boucliers −10 %. Vaisseau exclusif : Éperonneur", Damage: 1.17, Shield: 0.9)),
        [Faction.Nairan] = new("Nairan", 0x4fa3e0, new("Technologie", "Boucliers +50 %. Vaisseaux exclusifs : Brouilleur, Croiseur furtif", Shield: 1.5)),
        [Faction.Nautolan] = new("Nautolan", 0x7bd36a, new(
            "Biomécanique", "Les coques se régénèrent (0,7 % par seconde), vaisseaux 10 % moins chers. Vaisseau exclusif : Rempart",
            Cost: 0.9, HullRegen: 0.007)),
        [Faction.Errant] = new("Errants", 0xd6b25a, new("Gardiens",
            "Neutres, ils gardent leur site et frappent quiconque s'en approche. Coques et boucliers +20 %, vaisseaux 20 % plus lents",
            Shield: 1.2, Hull: 1.2, Speed: 0.8)),
        [Faction.Orghast] = new("Orghast", 0xdfe3ea, new("Forteresse", "Coques +24 %, vaisseaux 5 % plus lents. Bâtiment exclusif : Mur-rempart",
            Hull: 1.24, Speed: 0.95, Building: BuildableType.Wall)),
        [Faction.Vahri] = new("Vahri", 0x3fd6d0, new("Course", "Vaisseaux 15 % plus rapides, dégâts +4 %, primes de destruction +60 %. Vaisseau exclusif : Intercepteur",
            Speed: 1.15, Damage: 1.04, Bounty: 1.6)),
        [Faction.Aelith] = new("Aelith", 0xf06aae, new("Cristal", "Portée des armes +15 %, dégâts +8 %. Bâtiment exclusif : Aiguille de cristal",
            Range: 1.15, Damage: 1.08, Building: BuildableType.Spire)),
        [Faction.Xyrr] = new("Xyrr", 0xd4f05a, new("Essaim", "Vaisseaux construits 30 % plus vite et 12 % moins chers, dégâts +7 %, coques −2 %. Vaisseau exclusif : Couveuse",
            Hull: 0.98, Damage: 1.07, Cost: 0.88, BuildTime: 0.7)),
        [Faction.Mekhane] = new("Mékhane", 0x9a6cf0, new("Synchronie", "Capacités rechargées 30 % plus vite, boucliers +30 %. Bâtiment exclusif : Relais",
            Shield: 1.3, Recharge: 0.7, Building: BuildableType.Relay)),
    };

    static readonly FactionTrait[] Traits = [.. Enum.GetValues<Faction>().Select(f => Defs[f].Trait)];

    public static FactionTrait Trait(Faction f) => Traits[(int)f];

    /// <summary>
    /// Colors of the sides past the races' own (see Worlds.DefaultColor): violet, cyan, pink,
    /// yellow-green, silver, lavender. Far enough from the races' colors, from each other and
    /// from the dark map to tell apart; none near the Errants' gold.
    /// </summary>
    public static readonly IReadOnlyList<uint> PlayerColors = [0x9a6cf0, 0x3fd6d0, 0xf06aae, 0xd4f05a, 0xdfe3ea, 0xc8a8ff];
}

public static class Weapons
{
    /// <summary>Quick light guns, against small craft; they shoot torpedoes and missiles down too (not in the web version).</summary>
    public static readonly WeaponDef Flak = new(WeaponKind.Bullet, 260, 4, 0.35, 700,
        Mult: new SizeMult(Small: 2, Medium: 0.6, Large: 0.3, Structure: 0.3), PointDefense: true);
    public static readonly WeaponDef Laser = new(WeaponKind.Laser, 400, 16, 1.2, 900, Mult: new SizeMult(Small: 0.4));
    public static readonly WeaponDef Torpedo = new(WeaponKind.Torpedo, 420, 45, 4, 320, Homing: true,
        Mult: new SizeMult(Small: 0.15, Large: 1.6, Structure: 1.6));

    // Not in the web version.

    /// <summary>A beam that holds on its target while it stays in reach: it never misses; damage per second.</summary>
    public static readonly WeaponDef Beam = new(WeaponKind.Beam, 340, 12, 0, 0, Mult: new SizeMult(Small: 0.6, Structure: 0.8));
    /// <summary>A burst cannon: six heavy rounds in half a second, then a long reload.</summary>
    public static readonly WeaponDef Burst = new(WeaponKind.Bullet, 380, 10, 3.4, 850, Burst: 6, BurstGap: 0.1,
        Mult: new SizeMult(Small: 0.5, Medium: 1.2));
    /// <summary>Swarm missiles: a salvo of small homing missiles, deadly to small craft, then a long reload.</summary>
    // 9 damage and 4 s (7 and 5 at first): at equal cost a titan did no better against small
    // craft with its swarms than with the lasers they replaced, and far worse against the rest.
    public static readonly WeaponDef Swarm = new(WeaponKind.Missile, 420, 9, 4, 420, Homing: true, Burst: 6, BurstGap: 0.08,
        Mult: new SizeMult(Small: 2, Medium: 0.8, Large: 0.4, Structure: 0.3));
    /// <summary>Ion bolts: twice their damage to shields, a scratch on the hull; they open the way for the rest.</summary>
    public static readonly WeaponDef Ion = new(WeaponKind.Ion, 440, 20, 1.6, 800, ShieldMult: 2, HullMult: 0.2);

    /// <summary>
    /// A railgun: one heavy slug, very fast and far-reaching, that breaks hulls and does little to
    /// shields, the ion cannon's opposite. Not in the web version; the capital ships carry it
    /// (Ships.Defs), in the damage and reach of their tier.
    /// </summary>
    public static readonly WeaponDef Rail = new(WeaponKind.Bullet, 560, 20, 3, 1500,
        Mult: new SizeMult(Small: 0.15, Medium: 0.9, Large: 1.2), ShieldMult: 0.6, HullMult: 1.4);
    /// <summary>A torpedo tube for a capital ship's turret: the torpedo, heavier and slower to reload. Point defense can still bring its torpedoes down.</summary>
    public static readonly WeaponDef TorpedoTube = Torpedo with { Range = 480, Damage = 15, Cooldown = 5 };
    /// <summary>Rockets: four to a salvo, unguided and quick, for medium and large ships; point defense can shoot them down. The swarm's missiles, small and homing, are for craft.</summary>
    public static readonly WeaponDef Rockets = new(WeaponKind.Missile, 440, 6, 4.5, 520, Burst: 4, BurstGap: 0.12,
        Mult: new SizeMult(Small: 0.55, Structure: 0.7));

    public static double MaxRange(IEnumerable<WeaponDef> weapons) => weapons.Aggregate(0.0, (m, w) => Math.Max(m, w.Range));

    /// <summary>
    /// Bullets faster than this come from a burst cannon (850), slower ones from flak and light guns
    /// (700 at most): the view tells their sound apart by it, all a player over the network knows of
    /// a shot. A test keeps the weapons on either side of it.
    /// </summary>
    public const double BurstRoundSpeed = 800;

    /// <summary>The same for a railgun's slug (1500): faster than this, a bullet is a rail's.</summary>
    public const double RailRoundSpeed = 1200;
}

public static class Ships
{
    /// <summary>A weapon of the base kinds, in the reach and damage of the ship that carries it.</summary>
    static WeaponDef Tune(WeaponDef w, double range, double damage) => w with { Range = range, Damage = damage };

    static readonly WeaponDef DreadnoughtRay = new(WeaponKind.Ray, 560, 60, 2.5, 1100, Mult: new SizeMult(Small: 0.2));
    static readonly WeaponDef TitanRay = new(WeaponKind.Ray, 600, 70, 2.5, 1100, Mult: new SizeMult(Small: 0.2));
    static readonly WeaponDef LeviathanRay = new(WeaponKind.Ray, 700, 90, 2.5, 1100, Mult: new SizeMult(Small: 0.2));
    static readonly WeaponDef ColossusRay = new(WeaponKind.Ray, 800, 110, 2.5, 1200, Mult: new SizeMult(Small: 0.25));
    static readonly WeaponDef AncientRay = new(WeaponKind.Ray, 720, 100, 2.5, 1150, Mult: new SizeMult(Small: 0.2));
    /// <summary>A carrier's hangar: fighters and bombers in turn, many and often.</summary>
    static readonly HangarDef CarrierHangar = new([new(ShipClass.Fighter, 4), new(ShipClass.Bomber, 3)], Cap: 10, Interval: 14);
    /// <summary>
    /// Siege shells: slow, long-reaching, hard for point defense to bring down (Combat.Toughness); they crack
    /// defenses and big hulls, and barely touch small craft. They also shell a spot further than the gun reaches,
    /// blind if need be. At 120 damage, as easy to shoot down as a torpedo, a mixed fleet lost by bringing them,
    /// sieges included: point defense stopped 56 to 81 % of them (plan/equilibrage.md, 2026-12-25).
    /// </summary>
    static readonly WeaponDef SiegeShell = new(WeaponKind.Torpedo, 950, 240, 6, 380,
        Mult: new SizeMult(Small: 0.1, Medium: 0.5, Large: 1, Structure: 1.5), AreaRange: 1300);


    public static readonly IReadOnlyList<ShipClass> All = Enum.GetValues<ShipClass>();

    /// <summary>
    /// What the four capital classes are worth against the numbers written below: hull, shield, the damage of every weapon and the hull
    /// of every part, all together. Found by an automatic search over eleven classes (2026-12-24) for each to keep about half the value
    /// of its fleet against the others at equal credits; the six cheaper classes were tuned by price in the same search, the Carrier by
    /// its hangars. Read through <see cref="PowerOf"/>.
    /// </summary>
    static readonly IReadOnlyDictionary<ShipClass, double> Power = new Dictionary<ShipClass, double>
    {
        [ShipClass.Battlecruiser] = 1.15,
        [ShipClass.Dreadnought] = 1.2,
        [ShipClass.Titan] = 2.6,
        [ShipClass.Leviathan] = 1.95,
    };

    /// <summary>How much stronger than the numbers in the table a class is made: 1 for all but the four above.</summary>
    public static double PowerOf(ShipClass cls) => Power.GetValueOrDefault(cls, 1.0);

    static IReadOnlyList<WeaponDef> Powered(IReadOnlyList<WeaponDef> ws, double k) => [.. ws.Select(w => w with { Damage = w.Damage * k })];

    static ShipDef Powered(ShipDef d, double k) => d with
    {
        Hull = d.Hull * k,
        Shield = d.Shield * k,
        Weapons = Powered(d.Weapons, k),
        Hardpoints = d.Hardpoints is null ? null : [.. d.Hardpoints.Select(h => h with { Hull = h.Hull * k, Weapons = h.Weapons is null ? null : Powered(h.Weapons, k) })],
    };

    static Dictionary<ShipClass, ShipDef> Powered(Dictionary<ShipClass, ShipDef> defs)
    {
        foreach (var (cls, k) in Power) defs[cls] = Powered(defs[cls], k);
        return defs;
    }

    public static readonly IReadOnlyDictionary<ShipClass, ShipDef> Defs = Powered(new Dictionary<ShipClass, ShipDef>
    {
        [ShipClass.Scout] = new(ShipClass.Scout, "Éclaireur", SizeClass.Small,
            Hull: 60, Shield: 20, ShieldRegen: 2, Speed: 230, Accel: 300, TurnRate: 4, Radius: 10,
            FromHangar: false, Cost: 380, BuildTime: 10, MinStationLevel: 1,
            Weapons: [new(WeaponKind.Bullet, 220, 4, 0.4, 650)],
            Ability: AbilityId.Sprint, Squad: 3),
        // Hangars launch them, and here (not in the web version) the shipyard builds them too.
        [ShipClass.Fighter] = new(ShipClass.Fighter, "Chasseur", SizeClass.Small,
            Hull: 40, Shield: 0, ShieldRegen: 0, Speed: 260, Accel: 360, TurnRate: 5, Radius: 9,
            FromHangar: false, Cost: 360, BuildTime: 10, MinStationLevel: 1, Squad: 4,
            Weapons: [new(WeaponKind.Bullet, 200, 3, 0.3, 700, Mult: new SizeMult(Small: 1.5, Medium: 0.5, Large: 0.3, Structure: 0.2))]),
        // Cheap because it dies fast, about three torpedoes after it comes in reach: at 480 credits a mixed fleet lost
        // by bringing them, against big hulls too, and a sturdier hull did not help (plan/equilibrage.md, 2026-12-25).
        [ShipClass.Bomber] = new(ShipClass.Bomber, "Bombardier", SizeClass.Small,
            Hull: 70, Shield: 0, ShieldRegen: 0, Speed: 190, Accel: 260, TurnRate: 3.5, Radius: 12,
            FromHangar: false, Cost: 450, BuildTime: 15, MinStationLevel: 1,
            Weapons: [Weapons.Torpedo with { Range = 260, Damage = 30, Cooldown = 5.8, Burst = 2, BurstGap = 0.2, Mult = new SizeMult(Small: 0.2, Large: 1.5, Structure: 1.8) }],
            Squad: 3),
        [ShipClass.Support] = new(ShipClass.Support, "Soutien", SizeClass.Medium,
            Hull: 220, Shield: 80, ShieldRegen: 4, Speed: 120, Accel: 120, TurnRate: 2, Radius: 18,
            FromHangar: false, Cost: 500, BuildTime: 12, MinStationLevel: 1,
            Weapons: [Weapons.Flak with { Damage = 3 }],
            Repair: new(220, 10), Ability: AbilityId.Repair),
        [ShipClass.Torpedo] = new(ShipClass.Torpedo, "Torpilleur", SizeClass.Medium,
            Hull: 300, Shield: 100, ShieldRegen: 4, Speed: 110, Accel: 110, TurnRate: 1.8, Radius: 18,
            FromHangar: false, Cost: 410, BuildTime: 14, MinStationLevel: 2,
            Weapons: [Weapons.Torpedo], Ability: AbilityId.Salvo),
        [ShipClass.Frigate] = new(ShipClass.Frigate, "Frégate", SizeClass.Medium,
            Hull: 600, Shield: 250, ShieldRegen: 3, Speed: 90, Accel: 80, TurnRate: 1.2, Radius: 26,
            FromHangar: false, Cost: 860, BuildTime: 16, MinStationLevel: 1,
            Weapons: [Weapons.Flak],
            Hardpoints: [
                // A beam in this version, a laser in the web one.
                new(HardpointRole.Turret, 10, 0, Hull: 200, Radius: 7, Weapons: [Weapons.Beam]),
                new(HardpointRole.Shield, -12, 0, Hull: 220, Radius: 7),
            ],
            Ability: AbilityId.Overcharge),
        // 1 800 credits rather than 2 000: for the same money it did less damage than frigates and was hardly sturdier. Lower still,
        // it pushes the frigate and the bulwark out of a mixed fleet (plan/equilibrage.md, 2026-12-25).
        [ShipClass.Battlecruiser] = new(ShipClass.Battlecruiser, "Croiseur", SizeClass.Large,
            Hull: 1100, Shield: 600, ShieldRegen: 5, Speed: 65, Accel: 50, TurnRate: 0.7, Radius: 40,
            FromHangar: false, Cost: 2250, BuildTime: 34, MinStationLevel: 2,
            Weapons: [],
            Hardpoints: [
                // A railgun on the bow, lasers and rocket launchers down the hull, flak aft: more, smaller turrets than the web version's three.
                new(HardpointRole.Turret, 30, 0, Hull: 135, Radius: 5.5, Weapons: [Tune(Weapons.Rail, 450, 16)]),
                new(HardpointRole.Turret, 17, -7, Hull: 135, Radius: 5.5, Weapons: [Tune(Weapons.Laser, 420, 10)]),
                new(HardpointRole.Turret, 17, 7, Hull: 135, Radius: 5.5, Weapons: [Tune(Weapons.Laser, 420, 10)]),
                new(HardpointRole.Turret, 4, -10.5, Hull: 135, Radius: 5.5, Weapons: [Tune(Weapons.Rockets, 400, 8)]),
                new(HardpointRole.Turret, 4, 10.5, Hull: 135, Radius: 5.5, Weapons: [Tune(Weapons.Rockets, 400, 8)]),
                new(HardpointRole.Turret, -8, 0, Hull: 135, Radius: 5.5, Weapons: [Weapons.Flak]),
                new(HardpointRole.Shield, -24, 0, Hull: 350, Radius: 8),
                new(HardpointRole.Engine, -42, -12),
                new(HardpointRole.Engine, -42, 12),
            ],
            Ability: AbilityId.Barrage),
        // A tank: tougher than a dreadnought for less than half its price, one light gun, and it draws the enemy's fire.
        [ShipClass.Bulwark] = new(ShipClass.Bulwark, "Rempart", SizeClass.Large,
            Hull: 4800, Shield: 2700, ShieldRegen: 12, Speed: 55, Accel: 40, TurnRate: 0.6, Radius: 50,
            FromHangar: false, Cost: 2000, BuildTime: 40, MinStationLevel: 2,
            Weapons: [Weapons.Flak],
            Ability: AbilityId.Taunt, Race: Faction.Nautolan),
        // A carrier: next to no guns, but two big hangars that keep launching. Its price followed the battlecruiser's down,
        // 3 600 to 3 200 (plan/equilibrage.md, 2026-12-25).
        [ShipClass.Carrier] = new(ShipClass.Carrier, "Transporteur", SizeClass.Large,
            Hull: 1600, Shield: 700, ShieldRegen: 6, Speed: 50, Accel: 40, TurnRate: 0.55, Radius: 52,
            FromHangar: false, Cost: 4000, BuildTime: 50, MinStationLevel: 2,
            Weapons: [],
            // Flak on the flight deck's bow, the hangars' mouths at the bows of the two hangar hulls,
            // the shield generator on the island.
            Hardpoints: [
                new(HardpointRole.Turret, 50, 0, Hull: 250, Radius: 8, Weapons: [Weapons.Flak]),
                new(HardpointRole.Hangar, 32, -28, Hull: 450, Radius: 10, Hangar: CarrierHangar with { Cap = 7, Interval = 26 }),
                new(HardpointRole.Hangar, 32, 28, Hull: 450, Radius: 10, Hangar: CarrierHangar with { Cap = 7, Interval = 26 }),
                new(HardpointRole.Shield, -35, 0, Hull: 350, Radius: 8),
                new(HardpointRole.Engine, -55, -28),
                new(HardpointRole.Engine, -55, 28),
            ],
            Ability: AbilityId.Launch),
        // A fifth bigger than in the web version (radius 56), its parts moved and grown with it. 3 600 credits rather than
        // 4 800, then 4 500 when every ship rose by a quarter: the price of two battlecruisers, a third more hull and less fire than they have. Its damage was left alone,
        // the admirals and the survival boss are made from it (plan/equilibrage.md, 2026-12-26).
        [ShipClass.Dreadnought] = new(ShipClass.Dreadnought, "Cuirassé", SizeClass.Large,
            Hull: 2800, Shield: 1500, ShieldRegen: 8, Speed: 45, Accel: 35, TurnRate: 0.45, Radius: 68,
            FromHangar: false, Cost: 4500, BuildTime: 60, MinStationLevel: 3,
            Weapons: [],
            Hardpoints: [
                // The heavy ray on the bow; a railgun, rockets, torpedo tubes and ion cannons down the flanks, flak aft.
                new(HardpointRole.HeavyTurret, 41, 0, Hull: 400, Radius: 13, Weapons: [DreadnoughtRay]),
                new(HardpointRole.Turret, 30, -19, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.Rockets, 440, 5)]),
                new(HardpointRole.Turret, 30, 19, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.Rockets, 440, 5)]),
                new(HardpointRole.Turret, 19, 0, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.Rail, 500, 17)]),
                new(HardpointRole.Turret, 12, -20, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.TorpedoTube, 480, 13)]),
                new(HardpointRole.Turret, 12, 20, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.TorpedoTube, 480, 13)]),
                new(HardpointRole.Turret, -6, -20, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.Ion, 440, 10)]),
                new(HardpointRole.Turret, -6, 20, Hull: 115, Radius: 7, Weapons: [Tune(Weapons.Ion, 440, 10)]),
                new(HardpointRole.Turret, -22, -22, Hull: 115, Radius: 7, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, -22, 22, Hull: 115, Radius: 7, Weapons: [Weapons.Flak]),
                new(HardpointRole.Hangar, -10, 0, Hull: 400, Radius: 12, Hangar: new([new(ShipClass.Fighter, 3)], Cap: 6, Interval: 25)),
                new(HardpointRole.Shield, -39, 0, Hull: 350, Radius: 11),
                new(HardpointRole.Engine, -70, -19),
                new(HardpointRole.Engine, -70, 19),
            ],
            Ability: AbilityId.Broadside, Extra: [AbilityId.Overcharge]),
        [ShipClass.Titan] = new(ShipClass.Titan, "Titan", SizeClass.Large,
            Hull: 6600, Shield: 3850, ShieldRegen: 12, Speed: 32, Accel: 25, TurnRate: 0.3, Radius: 170,
            FromHangar: false, Cost: 22000, BuildTime: 150, MinStationLevel: 4,
            // Flak in the hull: fewer parts on screen, the hull's drawing shows through.
            Weapons: [Weapons.Flak, Weapons.Flak],
            // Long and narrow in this version (a capsule, radius 84 and round in the web one).
            Hardpoints: [
                // The two rays down the keel with a railgun between them; torpedo tubes ahead of the middle; on the side hulls aft, lasers, rockets, burst cannons, ion cannons and swarm missiles.
                new(HardpointRole.HeavyTurret, 150, 0, Hull: 500, Radius: 17, Weapons: [TitanRay]),
                new(HardpointRole.Turret, 121, 0, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Rail, 540, 13)]),
                new(HardpointRole.HeavyTurret, 93, 0, Hull: 500, Radius: 17, Weapons: [TitanRay]),
                new(HardpointRole.Turret, 65, 0, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Rail, 540, 13)]),
                new(HardpointRole.Turret, 34, -26, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 480, 10)]),
                new(HardpointRole.Turret, 34, 26, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 480, 10)]),
                new(HardpointRole.Turret, -17, -62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Laser, 470, 5)]),
                new(HardpointRole.Turret, -17, 62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Laser, 470, 5)]),
                new(HardpointRole.Turret, -47, -62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Rockets, 460, 4)]),
                new(HardpointRole.Turret, -47, 62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Rockets, 460, 4)]),
                new(HardpointRole.Turret, -77, -62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Burst, 450, 3)]),
                new(HardpointRole.Turret, -77, 62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Burst, 450, 3)]),
                new(HardpointRole.Turret, -107, -62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Ion, 440, 6)]),
                new(HardpointRole.Turret, -107, 62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Ion, 440, 6)]),
                new(HardpointRole.Turret, -136, -62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Swarm, 420, 8)]),
                new(HardpointRole.Turret, -136, 62, Hull: 100, Radius: 11, Weapons: [Tune(Weapons.Swarm, 420, 8)]),
                new(HardpointRole.Hangar, -112, 0, Hull: 500, Radius: 14, Hangar: new([new(ShipClass.Fighter, 3), new(ShipClass.Bomber, 2)], Cap: 8, Interval: 20)),
                new(HardpointRole.Shield, -157, -20, Hull: 400, Radius: 12),
                new(HardpointRole.Shield, -157, 20, Hull: 400, Radius: 12),
                new(HardpointRole.Engine, -189, -62),
                new(HardpointRole.Engine, -205, 0),
                new(HardpointRole.Engine, -189, 62),
            ],
            Ability: AbilityId.Spinal, Extra: [AbilityId.Broadside, AbilityId.Launch], Limit: 2, Beam: 78),
        // The tier above the titan: three dreadnought hulls in one, heavy guns, two hangars,
        // and a shield dome over the fleet around it.
        // A true capital ship: a long, narrow hull bristling with guns along its whole length, a
        // spinal battery forward, broadsides down both flanks, slow to get going and slower to turn.
        [ShipClass.Leviathan] = new(ShipClass.Leviathan, "Léviathan", SizeClass.Large,
            Hull: 13800, Shield: 8000, ShieldRegen: 20, Speed: 19, Accel: 11, TurnRate: 0.11, Radius: 236,
            FromHangar: false, Cost: 55000, BuildTime: 360, MinStationLevel: 5,
            Weapons: [Weapons.Flak, Weapons.Flak, Weapons.Flak],
            Hardpoints: [
                // The spinal battery down the keel with railguns between its rays; torpedo tubes, rocket launchers, lasers, burst cannons and swarm missiles along both flank hulls; flak at both ends, against craft.
                new(HardpointRole.Turret, 251, -38, Hull: 110, Radius: 11, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, 251, 38, Hull: 110, Radius: 11, Weapons: [Weapons.Flak]),
                new(HardpointRole.HeavyTurret, 204, 0, Hull: 700, Radius: 20, Weapons: [LeviathanRay]),
                new(HardpointRole.Turret, 172, 0, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rail, 630, 24)]),
                new(HardpointRole.HeavyTurret, 141, 0, Hull: 700, Radius: 20, Weapons: [LeviathanRay]),
                new(HardpointRole.Turret, 109, 0, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rail, 630, 24)]),
                new(HardpointRole.HeavyTurret, 77, 0, Hull: 700, Radius: 20, Weapons: [LeviathanRay]),
                new(HardpointRole.Turret, 45, 0, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rail, 630, 24)]),
                new(HardpointRole.Turret, 41, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 520, 28)]),
                new(HardpointRole.Turret, 41, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 520, 28)]),
                new(HardpointRole.Turret, 11, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 520, 28)]),
                new(HardpointRole.Turret, 11, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.TorpedoTube, 520, 28)]),
                new(HardpointRole.Turret, -6, -38, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -6, 38, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -18, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rockets, 480, 8)]),
                new(HardpointRole.Turret, -18, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rockets, 480, 8)]),
                new(HardpointRole.Turret, -48, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rockets, 480, 8)]),
                new(HardpointRole.Turret, -48, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rockets, 480, 8)]),
                new(HardpointRole.Turret, -77, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -77, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -96, 0, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Rail, 630, 24)]),
                new(HardpointRole.Turret, -107, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -107, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -136, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Swarm, 420, 6)]),
                new(HardpointRole.Turret, -136, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Swarm, 420, 6)]),
                new(HardpointRole.HeavyTurret, -152, 0, Hull: 700, Radius: 20, Weapons: [LeviathanRay]),
                new(HardpointRole.Turret, -166, -100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Burst, 450, 6)]),
                new(HardpointRole.Turret, -166, 100, Hull: 150, Radius: 11, Weapons: [Tune(Weapons.Burst, 450, 6)]),
                new(HardpointRole.Turret, -199, -100, Hull: 110, Radius: 11, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, -199, 100, Hull: 110, Radius: 11, Weapons: [Weapons.Flak]),
                new(HardpointRole.Hangar, -45, -58, Hull: 600, Radius: 15, Hangar: CarrierHangar with { Interval = 16 }),
                new(HardpointRole.Hangar, -45, 58, Hull: 600, Radius: 15, Hangar: CarrierHangar with { Interval = 16 }),
                new(HardpointRole.Shield, 20, 0, Hull: 500, Radius: 14),
                new(HardpointRole.Shield, -214, -40, Hull: 500, Radius: 14),
                new(HardpointRole.Shield, -214, 40, Hull: 500, Radius: 14),
                new(HardpointRole.Engine, -292, 0),
                new(HardpointRole.Engine, -251, -100),
                new(HardpointRole.Engine, -251, 100),
            ],
            Ability: AbilityId.ShieldDome, Extra: [AbilityId.OrbitalStrike, AbilityId.Emp, AbilityId.Launch], Limit: 1, Beam: 112),
        // The ultimate ship, at the price of a whole fleet; the Errants' one is a raid boss,
        // guarding a corner of the map for whoever can bring it down. Its four shield generators
        // are the way in: with them gone, its shields are gone.
        [ShipClass.Colossus] = new(ShipClass.Colossus, "Colosse", SizeClass.Large,
            Hull: 33000, Shield: 17500, ShieldRegen: 25, Speed: 16, Accel: 12, TurnRate: 0.15, Radius: 290,
            FromHangar: false, Cost: 100000, BuildTime: 540, MinStationLevel: 5,
            Weapons: [Weapons.Flak, Weapons.Flak, Weapons.Flak, Weapons.Flak],
            // A trimaran: a keel between two outer hulls, hangars by the keel, its four shield
            // generators fore and aft (the raid boss's way in).
            Hardpoints: [
                // Rays on the fork, the keel and the outer hulls; railguns on the keel and the fork's prongs; torpedo tubes, rockets, lasers and burst cannons down the outer hulls; flak astern.
                new(HardpointRole.HeavyTurret, 271, -74, Hull: 900, Radius: 23, Weapons: [ColossusRay]),
                new(HardpointRole.HeavyTurret, 271, 74, Hull: 900, Radius: 23, Weapons: [ColossusRay]),
                new(HardpointRole.Turret, 216, -74, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rail, 720, 17)]),
                new(HardpointRole.Turret, 216, 74, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rail, 720, 17)]),
                new(HardpointRole.HeavyTurret, 180, 0, Hull: 900, Radius: 23, Weapons: [ColossusRay]),
                new(HardpointRole.Turret, 129, 0, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rail, 720, 17)]),
                new(HardpointRole.Turret, 112, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.TorpedoTube, 560, 24)]),
                new(HardpointRole.Turret, 112, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.TorpedoTube, 560, 24)]),
                new(HardpointRole.Turret, 80, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.TorpedoTube, 560, 24)]),
                new(HardpointRole.Turret, 80, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.TorpedoTube, 560, 24)]),
                new(HardpointRole.Turret, 53, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rockets, 520, 6)]),
                new(HardpointRole.Turret, 53, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rockets, 520, 6)]),
                new(HardpointRole.Turret, 47, 0, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rail, 720, 17)]),
                new(HardpointRole.HeavyTurret, 16, -128, Hull: 900, Radius: 23, Weapons: [ColossusRay]),
                new(HardpointRole.HeavyTurret, 16, 128, Hull: 900, Radius: 23, Weapons: [ColossusRay]),
                new(HardpointRole.Turret, -21, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rockets, 520, 6)]),
                new(HardpointRole.Turret, -21, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Rockets, 520, 6)]),
                new(HardpointRole.Turret, -53, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Laser, 520, 7)]),
                new(HardpointRole.Turret, -53, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Laser, 520, 7)]),
                new(HardpointRole.Turret, -82, 0, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Burst, 450, 5)]),
                new(HardpointRole.Turret, -92, -128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Laser, 520, 7)]),
                new(HardpointRole.Turret, -92, 128, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Laser, 520, 7)]),
                new(HardpointRole.Turret, -163, 0, Hull: 140, Radius: 13, Weapons: [Tune(Weapons.Laser, 520, 7)]),
                new(HardpointRole.Turret, -228, 0, Hull: 120, Radius: 13, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, -248, -128, Hull: 120, Radius: 13, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, -248, 128, Hull: 120, Radius: 13, Weapons: [Weapons.Flak]),
                new(HardpointRole.Hangar, -163, -48, Hull: 800, Radius: 18, Hangar: CarrierHangar with { Cap = 12, Interval = 18 }),
                new(HardpointRole.Hangar, -163, 48, Hull: 800, Radius: 18, Hangar: CarrierHangar with { Cap = 12, Interval = 18 }),
                new(HardpointRole.Shield, -295, -42, Hull: 1200, Radius: 18),
                new(HardpointRole.Shield, -295, 42, Hull: 1200, Radius: 18),
                new(HardpointRole.Shield, 78, -42, Hull: 1200, Radius: 18),
                new(HardpointRole.Shield, 78, 42, Hull: 1200, Radius: 18),
                new(HardpointRole.Engine, -317, -128),
                new(HardpointRole.Engine, -351, -28),
                new(HardpointRole.Engine, -351, 28),
                new(HardpointRole.Engine, -317, 128),
            ],
            Ability: AbilityId.Emp, Extra: [AbilityId.OrbitalStrike, AbilityId.ShieldDome, AbilityId.Launch], Limit: 1, Beam: 140),
        // The four classes added together (not in the web version).
        // Outranges every defense but the ion cannon, at the price of being helpless up close.
        [ShipClass.Artillery] = new(ShipClass.Artillery, "Artillerie", SizeClass.Medium,
            Hull: 500, Shield: 150, ShieldRegen: 3, Speed: 60, Accel: 50, TurnRate: 0.9, Radius: 26,
            FromHangar: false, Cost: 1380, BuildTime: 28, MinStationLevel: 2,
            Weapons: [SiegeShell], Ability: AbilityId.Saturation),
        // Two to an order, quick, flak and point defense: the fleet's screen against craft, torpedoes and shells.
        [ShipClass.Corvette] = new(ShipClass.Corvette, "Corvette", SizeClass.Small,
            Hull: 220, Shield: 80, ShieldRegen: 3, Speed: 190, Accel: 220, TurnRate: 3, Radius: 14,
            FromHangar: false, Cost: 725, BuildTime: 14, MinStationLevel: 1,
            Weapons: [Weapons.Flak with { Range = 300, Damage = 5 }, Weapons.Flak with { Range = 300, Damage = 5 }],
            Ability: AbilityId.Flares, Squad: 2),
        // Hardly armed: its jamming cuts the enemy's reach and stops its shields recharging.
        [ShipClass.Jammer] = new(ShipClass.Jammer, "Brouilleur", SizeClass.Medium,
            Hull: 320, Shield: 180, ShieldRegen: 4, Speed: 115, Accel: 110, TurnRate: 1.8, Radius: 20,
            FromHangar: false, Cost: 1130, BuildTime: 22, MinStationLevel: 2,
            Weapons: [Weapons.Ion with { Range = 400, Damage = 10 }], Ability: AbilityId.Jam, Race: Faction.Nairan),
        // Unseen by the enemy beyond a short reach until it fires (Vision.cs); it hunts mines and outposts.
        [ShipClass.Stealth] = new(ShipClass.Stealth, "Croiseur furtif", SizeClass.Medium,
            Hull: 550, Shield: 250, ShieldRegen: 4, Speed: 140, Accel: 120, TurnRate: 1.4, Radius: 24,
            FromHangar: false, Cost: 1630, BuildTime: 26, MinStationLevel: 2,
            Weapons: [Weapons.Burst with { Range = 360, Damage = 12, Mult = new SizeMult(Small: 0.5, Medium: 1.2, Structure: 1.6) }],
            Ability: AbilityId.Cloak, Race: Faction.Nairan),
        // An elite's crew getting out of its wreck (Rescues.cs): quick, unarmed, never built. No warship:
        // it is left out of what counts ships (victory, objectives, the fleet cap, estimates, statistics).
        [ShipClass.EscapePod] = new(ShipClass.EscapePod, "Capsule de sauvetage", SizeClass.Small,
            Hull: 60, Shield: 0, ShieldRegen: 0, Speed: 210, Accel: 320, TurnRate: 4.5, Radius: 9,
            FromHangar: true, Cost: 0, BuildTime: 0, MinStationLevel: 1,
            Weapons: []),
        // The ancients' sentinel, a broad hull of dark stone plates round a glowing core: three ancient rays (one at the
        // bow, two ahead of the flanks), four beams, four lasers and two ion cannons on the plates, flak aft, two shield
        // generators, and a dome over the fleet around it. Between the Titan and the Leviathan, for a price that is a
        // fleet's, one to a camp.
        [ShipClass.Sentinel] = new(ShipClass.Sentinel, "Sentinelle ancienne", SizeClass.Large,
            Hull: 9000, Shield: 6000, ShieldRegen: 18, Speed: 28, Accel: 18, TurnRate: 0.28, Radius: 130,
            FromHangar: false, Cost: 42000, BuildTime: 300, MinStationLevel: Ancients.SentinelStation,
            Weapons: [Weapons.Flak, Weapons.Flak],
            Hardpoints: [
                // Three ancient rays, beams and lasers on the plates, ion cannons and flak: the ancients' own, no rails, rockets or torpedoes.
                new(HardpointRole.HeavyTurret, 95, 0, Hull: 600, Radius: 13, Weapons: [AncientRay]),
                new(HardpointRole.Turret, 62, -32, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Beam, 380, 7)]),
                new(HardpointRole.Turret, 62, 32, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Beam, 380, 7)]),
                new(HardpointRole.Turret, 50, -46, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, 50, 46, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.HeavyTurret, 30, -62, Hull: 600, Radius: 13, Weapons: [AncientRay]),
                new(HardpointRole.HeavyTurret, 30, 62, Hull: 600, Radius: 13, Weapons: [AncientRay]),
                new(HardpointRole.Turret, -10, -88, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Beam, 380, 7)]),
                new(HardpointRole.Turret, -10, 88, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Beam, 380, 7)]),
                new(HardpointRole.Turret, -36, -44, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Ion, 440, 11)]),
                new(HardpointRole.Turret, -36, 44, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Ion, 440, 11)]),
                new(HardpointRole.Turret, -62, -72, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -62, 72, Hull: 165, Radius: 8, Weapons: [Tune(Weapons.Laser, 480, 8)]),
                new(HardpointRole.Turret, -92, -30, Hull: 120, Radius: 8, Weapons: [Weapons.Flak]),
                new(HardpointRole.Turret, -92, 30, Hull: 120, Radius: 8, Weapons: [Weapons.Flak]),
                new(HardpointRole.Shield, -30, -24, Hull: 450, Radius: 10),
                new(HardpointRole.Shield, -30, 24, Hull: 450, Radius: 10),
                new(HardpointRole.Engine, -122, -50),
                new(HardpointRole.Engine, -128, 0),
                new(HardpointRole.Engine, -122, 50),
            ],
            Ability: AbilityId.ShieldDome, Extra: [AbilityId.Overcharge], Limit: 1, Antique: true),
        // No gun at all: a wedge of armor before a bank of engines. It charges at twice its speed and crushes what
        // it hits, big hulls first; craft fly over it. Its shield is there to get it as far as the blow.
        [ShipClass.Rammer] = new(ShipClass.Rammer, "Éperonneur", SizeClass.Medium,
            Hull: 1000, Shield: 300, ShieldRegen: 4, Speed: 95, Accel: 90, TurnRate: 1.3, Radius: 28,
            FromHangar: false, Cost: 1500, BuildTime: 24, MinStationLevel: 2,
            Weapons: [], Ability: AbilityId.Charge, Prow: 1.4, Race: Faction.Klaed),
        [ShipClass.Interceptor] = new(ShipClass.Interceptor, "Intercepteur", SizeClass.Small,
            Hull: 80, Shield: 30, ShieldRegen: 2, Speed: 220, Accel: 300, TurnRate: 4, Radius: 11,
            FromHangar: false, Cost: 560, BuildTime: 14, MinStationLevel: 1,
            Weapons: [Weapons.Rockets with { Range = 280, Damage = 6 }],
            Ability: AbilityId.Sprint, Squad: 3, Race: Faction.Vahri),
        [ShipClass.Brood] = new(ShipClass.Brood, "Couveuse", SizeClass.Medium,
            Hull: 750, Shield: 200, ShieldRegen: 4, Speed: 80, Accel: 70, TurnRate: 1.1, Radius: 30,
            FromHangar: false, Cost: 2100, BuildTime: 26, MinStationLevel: 1,
            Weapons: [Weapons.Flak],
            Hardpoints: [
                new(HardpointRole.Hangar, 2, 0, Hull: 300, Radius: 9, Hangar: new([new(ShipClass.Fighter, 3)], Cap: 6, Interval: 18)),
            ],
            Ability: AbilityId.Launch, Race: Faction.Xyrr),
    });

    /// <summary>Every class but the escape pod: what the codex, the gallery and the sandbox list, what fights.</summary>
    public static readonly IReadOnlyList<ShipClass> Warships = [.. All.Where(c => c != ShipClass.EscapePod)];

    public static bool Builds(Faction race, ShipClass cls) => Defs[cls].Race is not Faction only || only == race;

    public static Result CanBuild(Faction race, ShipClass cls) =>
        Builds(race, cls) ? Result.OK : Result.Fail($"Réservé aux {Factions.Defs[Defs[cls].Race!.Value].Name}");

    /// <summary>Price of one order (a ship, or a squadron) for a faction, after its trait.</summary>
    public static double Cost(ShipClass cls, Faction faction) => Js.Round(Defs[cls].Cost * Factions.Trait(faction).Cost);

    /// <summary>Price of a single ship: bounties, scores, losses. For strength estimates, see <see cref="Weight"/>.</summary>
    public static double UnitValue(ShipClass cls) => Defs[cls].Cost / (Defs[cls].Squad ?? 1);

    /// <summary>
    /// What a single ship weighs in a fight, for the budget of a wave (survival, attrition) and the strength
    /// of a fleet (Battle.FleetValue): its price times its power, since a class made stronger at the same price is worth that much more in a fight.
    /// </summary>
    public static double Weight(ShipClass cls) => FightValue(cls) * PowerOf(cls);

    /// <summary>The price of a single ship for its strength alone: its own, but for the four biggest, priced above it (<see cref="FightPrice"/>).</summary>
    public static double FightValue(ShipClass cls) => FightPrice.GetValueOrDefault(cls, UnitValue(cls));

    /// <summary>
    /// What the ships priced to be rare would cost for their strength alone: their prices of before 2026-12-26 and the quarter every
    /// ship took that day. Weighed at what they cost, the AI would take a Titan for two, and the waves would hold half as many.
    /// </summary>
    static readonly IReadOnlyDictionary<ShipClass, double> FightPrice = new Dictionary<ShipClass, double>
    {
        [ShipClass.Titan] = 17500,
        [ShipClass.Leviathan] = 40000,
        [ShipClass.Colossus] = 75000,
        [ShipClass.Sentinel] = 30000,
    };

    /// <summary>Display name of an order: "3× Éclaireur" for a squadron.</summary>
    public static string OrderName(ShipClass cls) =>
        Defs[cls].Squad is int squad ? $"{squad}× {Defs[cls].Name}" : Defs[cls].Name;
}
