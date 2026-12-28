// Port of the functions of src/sim/world.ts.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class Worlds
{
    /// <summary>The three levels of AI: what each decides, not only what it earns (see DifficultyDef).</summary>
    public static readonly IReadOnlyDictionary<Difficulty, DifficultyDef> Difficulties = new Dictionary<Difficulty, DifficultyDef>
    {
        [Difficulty.Easy] = new("Facile", "Réagit tard, défend sa seule station, attaque sans compter, cherche peu et oublie souvent ses capacités.",
            Income: 0.75, Think: 2.5, BattleIncome: 0.75, Reaction: 15, AbilityUse: 0.4, Research: 0.5, HomeOnly: true, Adapts: false, WeighsOdds: false, Sharp: false),
        [Difficulty.Normal] = new("Normale", "Défend tout ce qu'elle possède, répond à ce qu'elle voit et attaque quand elle se sent la plus forte.",
            Income: 1, Think: 1.5, BattleIncome: 1, Reaction: 0, AbilityUse: 1, Research: 1, HomeOnly: false, Adapts: true, WeighsOdds: true, Sharp: false),
        [Difficulty.Hard] = new("Difficile", "Vise armes et moteurs, pille tes mines, se replie quand elle perd, adapte sa flotte et pousse ses recherches.",
            // Its edge in the campaign is its play, no more its income: at equal income it wins 85 % of
            // its duels with the normal one, 83 % at 1.15, 88 % at 1.35 (DifficultyBalanceTests, 48 games).
            Income: 1.15, Think: 0.9, BattleIncome: 1, Reaction: 0, AbilityUse: 1, Research: 1.75, HomeOnly: false, Adapts: true, WeighsOdds: true, Sharp: true),
    };

    public static World CreateWorld(double width, double height, int seed = 1) => new() { Width = width, Height = height, Seed = seed };

    /// <summary>Deterministic random number in [0, 1) (mulberry32).</summary>
    public static double Rand(World world) => Rng.Mulberry32(ref world.Seed);

    /// <summary>
    /// The AI's draws, their own stream: one more or one less in its choices does not shift the shells, the
    /// interceptions and the waves of the same battle.
    /// </summary>
    public static double AiRand(World world)
    {
        if (world.AiSeed == 0) world.AiSeed = world.Seed ^ 0x2C1B3C6D;
        return Rng.Mulberry32(ref world.AiSeed);
    }

    public static AIState NewAI(Difficulty difficulty = Difficulty.Normal, Personality personality = Personality.Balanced) => new(difficulty, personality);

    /// <summary>A race joins on its own side (see Side), alone in no team, in its own color.</summary>
    public static FactionState AddFaction(World world, Faction race, double credits, bool ai = false, Difficulty difficulty = Difficulty.Normal) =>
        AddSide(world, race, race, credits, ai: ai, difficulty: difficulty);

    /// <summary>
    /// A side joins, of any race, in a team (0: alone) and a color (null: DefaultColor). The
    /// Errants join no team: they are everyone's foes.
    /// </summary>
    public static FactionState AddSide(World world, Side side, Faction race, double credits, int team = 0, uint? color = null,
        bool ai = false, Difficulty difficulty = Difficulty.Normal, Personality personality = Personality.Balanced)
    {
        var f = new FactionState
        {
            Id = side, Race = race, Team = race == Faction.Errant ? 0 : team, Color = color ?? DefaultColor(side, race),
            Credits = credits, AutoAbilities = ai,
            RallyX = world.Width / 2, RallyY = world.Height / 2,
            AI = ai ? NewAI(difficulty, personality) : null,
        };
        world.Factions[side] = f;
        return f;
    }

    /// <summary>
    /// A side's color unless told otherwise: its race's for the first sides (0 to 3) and for the
    /// Errants, then the player colors in turn from side 4 on.
    /// </summary>
    public static uint DefaultColor(Side side, Faction race) =>
        race == Faction.Errant || side.Id < 4 ? Factions.Defs[race].Color : Factions.PlayerColors[(side.Id - 4) % Factions.PlayerColors.Count];

    /// <summary>A side's race: the one it joined with; a side that never joined is its own race's.</summary>
    public static Faction RaceOf(World world, Side side) => world.Factions.TryGetValue(side, out var f) ? f.Race : OwnRace(side);

    /// <summary>
    /// The race a side stands for by its number, 0 to 3; any other one that never joined (only a
    /// broken snapshot could name it) passes for the Errants rather than for a race that is none.
    /// </summary>
    public static Faction OwnRace(Side side) => side.Id is >= 0 and <= (int)Faction.Errant ? (Faction)side.Id : Faction.Errant;

    /// <summary>A side's team: 0 (alone) for a side that never joined.</summary>
    public static int TeamOf(World world, Side side) => world.Factions.TryGetValue(side, out var f) ? f.Team : 0;

    /// <summary>The same side, or two sides of the same team other than 0: they help and never hurt each other.</summary>
    public static bool Allies(World world, Side a, Side b) => a == b || (TeamOf(world, a) is var t && t != 0 && t == TeamOf(world, b));

    /// <summary>Sides that fight each other: any two that are not allies. The Errants are everyone's foes.</summary>
    public static bool Foes(World world, Side a, Side b) => !Allies(world, a, b);

    /// <summary>Whether `side` won the battle: its own victory or its team's.</summary>
    public static bool Won(World world, Side side) => world.Winner is Side w && Allies(world, w, side);

    public static AsteroidField AddField(World world, double x, double y, double radius)
    {
        var field = new AsteroidField(world.NextId++, x, y, radius);
        world.Fields.Add(field);
        return field;
    }

    static Entity BaseEntity(World world, EntityKind kind, string type, Side side, double x, double y) =>
        new() { Id = world.NextId++, Kind = kind, Type = type, Side = side, Race = RaceOf(world, side), X = x, Y = y, GuardX = x, GuardY = y };

    public static int ResearchLevel(World world, Side side, TechId tech) =>
        world.Factions.TryGetValue(side, out var f) ? f.Research[tech] : 0;

    /// <summary>Hull multiplier of a side: its race's trait and its armor research.</summary>
    public static double HullMult(World world, Side side) =>
        Factions.Trait(RaceOf(world, side)).Hull * (1 + Techs.ArmorBonus * ResearchLevel(world, side, TechId.Armor) + (world.Factions.TryGetValue(side, out var f) ? f.HullBonus : 0));

    /// <summary>Shield multiplier of a side: its race's trait and its shield research.</summary>
    public static double ShieldMult(World world, Side side) =>
        Factions.Trait(RaceOf(world, side)).Shield * (1 + Techs.ShieldsBonus * ResearchLevel(world, side, TechId.Shields));

    static void ScaleDefenses(World world, Entity e)
    {
        var h = HullMult(world, e.Side);
        var s = ShieldMult(world, e.Side);
        e.Hull *= h;
        e.MaxHull *= h;
        e.Shield *= s;
        e.MaxShield *= s;
        e.ShieldRegen *= s;
    }

    /// <summary>A finished armor or shield research upgrades what the side already fields.</summary>
    public static void RescaleForResearch(World world, Side side, TechId tech, double before)
    {
        if (tech != TechId.Armor && tech != TechId.Shields) return;
        var after = tech == TechId.Armor ? HullMult(world, side) : ShieldMult(world, side);
        var ratio = after / before;
        foreach (var e in world.Entities)
        {
            if (e.Side != side) continue;
            if (tech == TechId.Armor)
            {
                e.Hull *= ratio;
                e.MaxHull *= ratio;
            }
            else
            {
                e.Shield *= ratio;
                e.MaxShield *= ratio;
                e.ShieldRegen *= ratio;
            }
        }
    }

    public static List<WeaponState> Armed(IEnumerable<WeaponDef> defs) => defs.Select(d => new WeaponState(d)).ToList();

    static HangarState? HangarOf(HangarDef? def) => def is null ? null : new HangarState(def);

    public static Entity SpawnShip(World world, Side side, ShipClass cls, double x, double y, double angle = 0)
    {
        var def = Ships.Defs[cls];
        var e = BaseEntity(world, EntityKind.Ship, Ids.Of(cls), side, x, y);
        e.Angle = angle;
        e.Radius = def.Radius;
        e.Size = def.Size;
        e.Hull = e.MaxHull = def.Hull;
        e.Shield = e.MaxShield = def.Shield;
        e.ShieldRegen = def.ShieldRegen;
        e.Weapons = Armed(def.Weapons);
        e.Range = Weapons.MaxRange(def.Weapons) * Factions.Trait(e.Race).Range;
        e.Retarget = Rand(world) * 0.5;
        if (def.Ability is not null) e.Abilities = [.. Data.Arms.Abilities(e.Race, cls).Select(x => new AbilityState(x))];
        ScaleDefenses(world, e);
        world.Entities.Add(e);
        if (def.Hardpoints is not null) AddHardpoints(world, e, def.Hardpoints);
        if (Data.Arms.SlotOf(e.Race, cls) is { } arm) AddHardpoints(world, e, [arm]);
        // Made to ram: out of guns from the start, it looks for its prey as far as guns would.
        if (def.Prow > 0) (e.Guns, e.Range) = (0, Movement.RamReach);
        return e;
    }

    /// <summary>A hero: its base ship, much tougher, with the hero's own ability.</summary>
    public static Entity SpawnHero(World world, Side side, HeroId id, double x, double y, double angle = 0)
    {
        var def = Heroes.Defs[id];
        var e = SpawnShip(world, side, def.Base, x, y, angle);
        e.Hero = id;
        foreach (var part in ChildrenOf(world, e.Id).Prepend(e))
        {
            part.Hull *= def.Hull;
            part.MaxHull *= def.Hull;
        }
        e.Shield *= def.Shield;
        e.MaxShield *= def.Shield;
        e.ShieldRegen *= def.Shield;
        e.Abilities = [new AbilityState(def.Ability)];
        return e;
    }

    /// <summary>Spawns a station already upgraded to `level`, with the hardpoints of every level up to it.</summary>
    public static Entity SpawnStation(World world, Side side, double x, double y, int level = 1)
    {
        var lvl = Station.Levels[level - 1];
        var e = BaseEntity(world, EntityKind.Structure, "station", side, x, y);
        e.Radius = Station.Radius;
        e.Level = level;
        e.Hull = e.MaxHull = lvl.Hull;
        e.Shield = e.MaxShield = lvl.Shield;
        e.ShieldRegen = lvl.ShieldRegen;
        e.Weapons = Armed(Station.Weapons);
        e.Range = Weapons.MaxRange(Station.Weapons) * Factions.Trait(e.Race).Range;
        ScaleDefenses(world, e);
        world.Entities.Add(e);
        for (var i = 0; i < level; i++) AddHardpoints(world, e, Station.Levels[i].Hardpoints);
        if (level >= Station.SiegeLevel) Structures.GrantSiegeShield(e);
        if (world.Factions.TryGetValue(side, out var f))
        {
            f.StationId = e.Id;
            f.HadStation = true;
            // Default rally point: in front of the station, towards the map center.
            var a = Math.Atan2(world.Height / 2 - y, world.Width / 2 - x);
            f.RallyX = x + Math.Cos(a) * 320;
            f.RallyY = y + Math.Sin(a) * 320;
        }
        return e;
    }

    /// <summary>Attaches destructible parts to a station or a ship. Ship parts take the ship's size class.</summary>
    public static void AddHardpoints(World world, Entity parent, IEnumerable<HardpointSlot> slots)
    {
        foreach (var slot in slots)
        {
            var def = Hardpoints.Defs[slot.Role];
            var weapons = slot.Weapons ?? def.Weapons;
            var hull = slot.Hull ?? def.Hull;
            var e = BaseEntity(world, EntityKind.Hardpoint, Ids.Of(slot.Role), parent.Side, parent.X, parent.Y);
            e.Radius = slot.Radius ?? def.Radius;
            e.Hull = e.MaxHull = hull;
            e.Size = parent.Kind == EntityKind.Ship ? parent.Size : SizeClass.Structure;
            e.Weapons = Armed(weapons);
            e.Range = Weapons.MaxRange(weapons) * Factions.Trait(e.Race).Range;
            e.ParentId = parent.Id;
            e.Ox = slot.X;
            e.Oy = slot.Y;
            e.Hangar = HangarOf(slot.Hangar ?? def.Hangar);
            e.Retarget = Rand(world) * 0.5;
            PlaceOnParent(e, parent);
            ScaleDefenses(world, e);
            world.Entities.Add(e);
            if (slot.Role == HardpointRole.Engine)
            {
                parent.Engines = (parent.Engines ?? 0) + 1;
                parent.MaxEngines++;
            }
            if (slot.Role == HardpointRole.Shield) parent.ShieldGens = (parent.ShieldGens ?? 0) + 1;
            if (Arms(e, parent)) parent.Guns = (parent.Guns ?? 0) + 1;
            Structures.ArmStationPart(world, e);
            // A ship engages from as far as its longest-reaching turret.
            if (parent.Kind == EntityKind.Ship) parent.Range = Math.Max(parent.Range, e.Range);
        }
    }

    /// <summary>Whether a part is one its ship fights with (Entity.Guns): a turret, and a carrier's hangar, whose craft are its weapon.</summary>
    static bool Arms(Entity part, Entity ship) =>
        ship.Kind == EntityKind.Ship && (part.Weapons.Count > 0 || (part.Hangar is not null && ship.Cls is ShipClass.Carrier or ShipClass.Brood));

    static void PlaceOnParent(Entity e, Entity p)
    {
        var c = Math.Cos(p.Angle);
        var s = Math.Sin(p.Angle);
        e.X = p.X + e.Ox * c - e.Oy * s;
        e.Y = p.Y + e.Ox * s + e.Oy * c;
        e.Angle = p.Angle;
    }

    /// <summary>Keeps ship parts in place on their moving, turning ship.</summary>
    public static void AttachHardpoints(World world)
    {
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Hardpoint || e.ParentId is null) continue;
            var p = world.Entities.Get(e.ParentId);
            if (p?.Kind == EntityKind.Ship) PlaceOnParent(e, p);
        }
    }

    /// <summary>Spawns a buildable structure; `built: false` starts it as a construction site.</summary>
    public static Entity SpawnStructure(World world, Side side, BuildableType type, double x, double y, bool built = true)
    {
        var def = Buildables.Defs[type];
        var e = BaseEntity(world, EntityKind.Structure, Ids.Of(type), side, x, y);
        e.Radius = def.Radius;
        e.Hull = built ? def.Hull : def.Hull * 0.1;
        e.MaxHull = def.Hull;
        e.Shield = built ? def.Shield : 0;
        e.MaxShield = def.Shield;
        e.ShieldRegen = def.ShieldRegen;
        e.Weapons = Armed(def.Weapons);
        e.Range = Weapons.MaxRange(def.Weapons) * Factions.Trait(e.Race).Range;
        e.Build = built ? 1 : 0;
        e.BuildTime = def.BuildTime;
        e.Level = 1;
        e.Hangar = HangarOf(def.Hangar);
        e.Income = def.Income;
        e.Retarget = Rand(world) * 0.5;
        // Its ability starts charging once it is built.
        if (def.Ability is AbilityId a) e.Abilities = [new AbilityState(a) { Cooldown = Abilities.Defs[a].Cooldown }];
        ScaleDefenses(world, e);
        world.Entities.Add(e);
        return e;
    }

    public static double Dist<TA, TB>(TA a, TB b) where TA : IPoint where TB : IPoint => Hypot(a.X - b.X, a.Y - b.Y);

    public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

    /// <summary>
    /// The point of an entity's keel nearest to (x, y). A long hull (Beam > 0) is a capsule whose
    /// keel runs Radius - Beam either side of its middle along its heading; anything round is its middle.
    /// </summary>
    public static (double X, double Y) Keel(Entity e, double x, double y)
    {
        var beam = e.Beam;
        if (beam <= 0) return (e.X, e.Y);
        // A replica's radius comes over the network: one shorter than the beam makes no keel, never an inverted range.
        var half = Math.Max(0, e.Radius - beam);
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        var t = Math.Clamp((x - e.X) * c + (y - e.Y) * s, -half, half);
        return (e.X + c * t, e.Y + s * t);
    }

    /// <summary>How far (x, y) lies from an entity's hull, round or long: negative inside.</summary>
    public static double Gap(Entity t, double x, double y)
    {
        if (t.Beam <= 0) return Hypot(x - t.X, y - t.Y) - t.Radius;
        var (kx, ky) = Keel(t, x, y);
        return Hypot(x - kx, y - ky) - t.Beam;
    }

    public static List<Entity> ChildrenOf(World world, int parentId)
    {
        var out_ = new List<Entity>();
        foreach (var e in world.Entities) if (e.ParentId == parentId) out_.Add(e);
        return out_;
    }

    public static bool HasHardpoint(World world, int stationId, HardpointRole role)
    {
        var type = Ids.Of(role);
        foreach (var e in world.Entities) if (e.ParentId == stationId && e.Type == type) return true;
        return false;
    }

    public static Entity? StationOf(World world, Side side) =>
        world.Factions.TryGetValue(side, out var f) ? world.Entities.Get(f.StationId) : null;

    /// <summary>Shields absorb damage first; the rest goes to the hull. A ship's shields cover its parts too.</summary>
    /// <summary>
    /// Damage goes to the shields first, then what they could not take to the hull. Not in the
    /// web version: the shields take `shieldMult` times the blow and the hull `hullMult` times what
    /// gets through (an ion bolt: twice to the shields, a fifth to the hull).
    /// </summary>
    public static void ApplyDamage(Entity target, double amount, Entity? shieldOf = null, double shieldMult = 1, double hullMult = 1)
    {
        shieldOf ??= target;
        var absorbed = Math.Min(shieldOf.Shield, amount * shieldMult);
        shieldOf.Shield -= absorbed;
        target.Hull -= (amount - absorbed / shieldMult) * hullMult;
        // A shield knocked down stays down a while before it comes back (not in the web version).
        if (absorbed > 0 && shieldOf.Shield <= 0) shieldOf.ShieldDown = ShieldBreak(shieldOf.Size);
    }

    /// <summary>Seconds a knocked-down shield stays down: longer on bigger hulls.</summary>
    public static double ShieldBreak(SizeClass size) => size switch
    {
        SizeClass.Small => 3,
        SizeClass.Medium => 4,
        _ => 6,
    };

    /// <summary>Share of a ship's value paid to whoever shoots it down (not in the web version).</summary>
    public const double KillShare = 0.2;

    /// <summary>What shooting a ship down pays. The raid's colossus pays its own bounty instead (Raids.Reward).</summary>
    public static double BountyOf(Entity e) =>
        e.Race == Faction.Errant && e.Cls == ShipClass.Colossus ? 0
            : Js.Round(KillShare * (e.Hero is HeroId h ? Heroes.Defs[h].Cost : Ships.UnitValue(e.Cls)));

    /// <summary>
    /// Removes destroyed entities. Hardpoints die with what they are attached to, and a lost
    /// engine or shield generator weakens its parent.
    /// </summary>
    public static void RemoveDead(World world)
    {
        List<Entity>? dead = null;
        foreach (var e in world.Entities) if (e.Hull <= 0) (dead ??= []).Add(e);
        if (dead is null) return;
        for (var i = 0; i < dead.Count; i++)
        {
            var e = dead[i];
            if (!world.Entities.Remove(e.Id)) continue;
            // A pod is no warship: no loss, no kill, nothing for the mode (Rescues.cs).
            if (e.Kind != EntityKind.Hardpoint && !e.Launched && !e.Pod)
            {
                if (e.Kind == EntityKind.Ship && world.Factions.TryGetValue(e.Side, out var own)) own.Stats.Lost++;
                if (e.LastHitBy is Side by && by != e.Side && world.Factions.TryGetValue(by, out var killer))
                {
                    killer.Stats.Kills++;
                    world.History?.Credit(world, e, by);
                }
                if (e.Kind == EntityKind.Ship) world.History?.Lost(e);
                Modes.Downed(world, e);
            }
            // A ship shot down pays its killer, hangar craft included; not where the mode has no economy.
            if (e.Kind == EntityKind.Ship && e.LastHitBy is Side hunter && hunter != e.Side && Modes.HasEconomy(world.Mode.Kind)
                && world.Factions.TryGetValue(hunter, out var paid))
            {
                // A trading post's share is larger (StationDoctrines.TradeBounty).
                var bounty = paid.Doctrine == StationDoctrine.Trade ? Js.Round(BountyOf(e) * StationDoctrines.TradeBounty / KillShare) : BountyOf(e);
                if (Factions.Trait(paid.Race).Bounty is var share && share != 1) bounty = Js.Round(bounty * share);
                paid.Credits += bounty;
                paid.Bounties += bounty;
                paid.Stats.Earned += bounty;
            }
            world.Events.Add(new Destroyed(e.Id, e.Kind, e.Type, e.Side, e.X, e.Y, e.Radius));
            // An elite's crew gets out in a pod; a pod shot down takes its crew with it.
            if (e.Pod) world.Events.Add(new CrewNews(e.Id, e.Side, e.Crew, CrewFate.Lost));
            else if (Rescues.Ejects(world, e)) Rescues.Eject(world, e);
            // The raid's bounty is for the Errants' colossus, not for one a faction built.
            if (e.Type == "colossus" && e.Race == Faction.Errant) Raids.Reward(world, e);
            if (e.Hero is HeroId hero && world.Factions.TryGetValue(e.Side, out var hf)) hf.HeroCooldowns[hero] = Heroes.Defs[hero].Respawn;
            var parent = world.Entities.Get(e.ParentId);
            // A station's parts come back, and a bastion's turrets.
            if (parent?.Kind == EntityKind.Structure) parent.Rebuild.Add(new Rebuild(Ids.Role(e.Type), e.Ox, e.Oy));
            if (parent is not null && e.Type == "engine" && parent.Engines > 0) parent.Engines--;
            if (parent is not null && e.Type == "shield" && parent.ShieldGens > 0) parent.ShieldGens--;
            if (parent is not null && parent.Guns > 0 && Arms(e, parent)) parent.Guns--;
            dead.AddRange(ChildrenOf(world, e.Id));
            if (e.Type == "station" && world.Factions.TryGetValue(e.Side, out var sf) && sf.StationId == e.Id)
            {
                sf.StationId = null;
                sf.Queue = [];
                sf.BuildQueue = [];
            }
            if (e.FieldId is int fieldId)
            {
                var field = world.Fields.Find(fl => fl.Id == fieldId);
                if (field is not null) field.MineId = null;
            }
        }
    }

    /// <summary>
    /// The last camp holding a station wins, once at least two camps had one. A camp is a team,
    /// or a side alone: a team wins together, whichever of its sides still holds a station. The
    /// winner is the first of them to have joined. A battle mode may decide first (Modes.Decide).
    /// </summary>
    public static void CheckVictory(World world)
    {
        if (world.Winner is not null || Modes.Decide(world)) return;
        // Counted in place: this runs every step. Two camps or more show as a side outside the first one's.
        FactionState? contender = null, alive = null;
        bool contenders = false, rivals = false;
        foreach (var f in world.Factions.Values)
        {
            if (!f.HadStation) continue;
            if (contender is null) contender = f;
            else contenders |= !SameCamp(contender, f);
            if (f.StationId is null) continue;
            if (alive is null) alive = f;
            else rivals |= !SameCamp(alive, f);
        }
        if (contenders && alive is not null && !rivals)
        {
            world.Winner = alive.Id;
            world.Events.Add(new Victory(alive.Id, alive.Team));
        }
    }

    static bool SameCamp(FactionState a, FactionState b) => a.Id == b.Id || (a.Team != 0 && a.Team == b.Team);
}
