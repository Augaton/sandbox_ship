// Elite doctrines, a rule of this version only (EliteDoctrines.cs): at rank 3 a ship takes one of its
// family's two, once and for good, by an order the host checks, or at once by its AI's personality;
// what each does; and how they travel in snapshots, replays and saves.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class EliteDoctrineTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    static World NewWorld()
    {
        var w = CreateWorld(4000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    static Entity Elite(World w, Side side, ShipClass cls, double x = 500, double y = 500)
    {
        var s = SpawnShip(w, side, cls, x, y);
        Veterans.Promote(w, s, Veterans.MaxRank, news: false);
        return s;
    }

    static Result Choose(World w, Side issuer, EliteDoctrine d, params Entity[] ships) =>
        Commands.Apply(w, issuer, new Command.ChooseEliteDoctrine([.. ships.Select(s => s.Id)], d));

    [Fact]
    public void Each_family_has_its_two_and_the_colossus_none()
    {
        Assert.Equal((EliteDoctrine.Gunner, EliteDoctrine.Plating), EliteDoctrines.Of(ShipClass.Leviathan));
        Assert.Equal((EliteDoctrine.Tracker, EliteDoctrine.Duelist), EliteDoctrines.Of(ShipClass.Corvette));
        Assert.Equal((EliteDoctrine.Volleys, EliteDoctrine.Spyglass), EliteDoctrines.Of(ShipClass.Jammer));
        Assert.Equal((EliteDoctrine.Mechanics, EliteDoctrine.Armored), EliteDoctrines.Of(ShipClass.Support));
        Assert.Equal((EliteDoctrine.Bastion, EliteDoctrine.Anchored), EliteDoctrines.Of(ShipClass.Bulwark));
        Assert.Equal((EliteDoctrine.FlightDeck, EliteDoctrine.Escort), EliteDoctrines.Of(ShipClass.Carrier));
        Assert.Null(EliteDoctrines.Of(ShipClass.Colossus));
        // Every class but the colossus (and the escape pod, no warship) has a family, and every doctrine a name and an effect.
        Assert.All(Ships.Warships.Where(c => c != ShipClass.Colossus), c => Assert.NotNull(EliteDoctrines.Of(c)));
        Assert.Equal(Enum.GetValues<EliteDoctrine>().Length - 1, EliteDoctrines.Defs.Count);
    }

    [Fact]
    public void The_host_gives_a_doctrine_only_to_its_own_elites_once_and_of_their_family()
    {
        var w = NewWorld();
        var frigate = Elite(w, Klaed, ShipClass.Frigate);
        var cruiser = Elite(w, Klaed, ShipClass.Battlecruiser, 600, 500);
        var veteran = SpawnShip(w, Klaed, ShipClass.Frigate, 700, 500);
        Veterans.Promote(w, veteran, 2, news: false);
        var foe = Elite(w, Nairan, ShipClass.Frigate, 900, 500);
        var hero = SpawnHero(w, Klaed, new HeroId(Faction.Klaed, HeroRole.Admiral), 500, 900);
        Veterans.Promote(w, hero, Veterans.MaxRank, news: false);
        Assert.Equal("Pas sous tes ordres", Choose(w, Klaed, EliteDoctrine.Gunner, foe).Reason);
        Assert.Equal("Pas sous tes ordres", Choose(w, Klaed, EliteDoctrine.Gunner, frigate, foe).Reason);
        Assert.Equal("Seul un élite prend une doctrine", Choose(w, Klaed, EliteDoctrine.Gunner, veteran).Reason);
        Assert.Equal("Pas une doctrine de sa famille", Choose(w, Klaed, EliteDoctrine.Tracker, frigate).Reason);
        Assert.Equal("Pas une doctrine de sa famille", Choose(w, Klaed, EliteDoctrine.Gunner, hero).Reason);
        Assert.False(Choose(w, Klaed, EliteDoctrine.None, frigate).Ok);
        Assert.False(Choose(w, Klaed, (EliteDoctrine)99, frigate).Ok);
        Assert.All(new[] { frigate, cruiser, veteran, foe, hero }, s => Assert.Equal(EliteDoctrine.None, s.Doctrine));
        // Several of a family at once, the veteran among them left out; then for good.
        Assert.True(Choose(w, Klaed, EliteDoctrine.Plating, frigate, cruiser, veteran).Ok);
        Assert.Equal((EliteDoctrine.Plating, EliteDoctrine.Plating, EliteDoctrine.None), (frigate.Doctrine, cruiser.Doctrine, veteran.Doctrine));
        Assert.Equal("Doctrine déjà choisie", Choose(w, Klaed, EliteDoctrine.Gunner, frigate).Reason);
        Assert.Equal(EliteDoctrine.Plating, frigate.Doctrine);
    }

    [Fact]
    public void An_ai_s_elite_takes_its_doctrine_at_once_by_the_ai_s_personality()
    {
        foreach (var (personality, offensive) in new[] { (Personality.Aggressive, true), (Personality.Technological, true), (Personality.Balanced, true),
            (Personality.Defensive, false), (Personality.Economic, false) })
        {
            var w = NewWorld();
            w.Factions[Nairan].AI = NewAI(personality: personality);
            var bulwark = SpawnShip(w, Nairan, ShipClass.Bulwark, 500, 500);
            Veterans.Promote(w, bulwark, 2);
            Assert.Equal(EliteDoctrine.None, bulwark.Doctrine);
            Veterans.Promote(w, bulwark, 3);
            Assert.Equal(offensive ? EliteDoctrine.Bastion : EliteDoctrine.Anchored, bulwark.Doctrine);
        }
        // Not the player's elites, nor the colossus.
        var v = NewWorld();
        var mine = Elite(v, Klaed, ShipClass.Frigate);
        Assert.Equal(EliteDoctrine.None, mine.Doctrine);
        v.Factions[Nairan].AI = NewAI();
        var colossus = Elite(v, Nairan, ShipClass.Colossus, 2000, 2000);
        Assert.Equal(EliteDoctrine.None, colossus.Doctrine);
    }

    [Fact]
    public void In_a_campaign_battle_an_elite_brought_back_chooses_again_its_ai_at_once()
    {
        var attacker = new BattleSide { Side = Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 3 }, Ranks = new RankCounts() };
        attacker.Ranks.Add(ShipClass.Frigate, 3, 2);
        var defender = new BattleSide { Side = Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 2 } };
        var w = Battle.CreatePlanetBattle(attacker, defender, PlanetDefense.None);
        var elites = w.Entities.Where(e => e.Side == Klaed && e.Rank == Veterans.MaxRank).ToList();
        Assert.Equal(2, elites.Count);
        // Ranks come back, doctrines do not: none until its side's battle AI runs.
        Assert.All(elites, e => Assert.Equal(EliteDoctrine.None, e.Doctrine));
        Steps.StepWorld(w);
        Battle.UpdateBattleAI(w, [Klaed], 1);
        Assert.All(elites, e => Assert.Equal(EliteDoctrine.Gunner, e.Doctrine));
    }

    [Fact]
    public void A_campaign_ai_s_personality_reaches_its_battles()
    {
        // A defensive campaign AI attacks a planet: its battle AI takes the defensive doctrine, its foe the offensive one.
        var g = Galaxies.CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        g.Player = Faction.Nautolan;
        var west = GalaxyMap.Capitals[0];
        var kaldra = GalaxyMap.Planets.ToList().FindIndex(p => p.Name == "Kaldra");
        g.Planets[kaldra].Owner = Faction.Nairan;
        g.Planets[kaldra].Station = 1;
        Galaxies.SendFleet(g, Galaxies.FleetsAt(g, west, Faction.Klaed)[0].Id, kaldra);
        g.Factions[Klaed].AI = new GalaxyAIState { Personality = Personality.Defensive };
        for (var i = 0; i < 12 * 60 && g.Battles.Count == 0; i++) Galaxies.StepGalaxy(g);
        var w = g.Battles.Single().World;
        Assert.Equal((Personality.Defensive, Personality.Balanced), (w.Factions[Klaed].Personality, w.Factions[Nairan].Personality));
        var ours = Elite(w, Klaed, ShipClass.Frigate, 2000, 1300);
        var theirs = Elite(w, Nairan, ShipClass.Frigate, 2000, 200);
        Steps.StepWorld(w);
        Battle.UpdateBattleAI(w, [Klaed, Nairan], 1);
        Assert.Equal((EliteDoctrine.Plating, EliteDoctrine.Gunner), (ours.Doctrine, theirs.Doctrine));
    }

    [Fact]
    public void Lines_reach_further_or_take_less_and_an_anchored_bulwark_takes_less_stopped()
    {
        var w = NewWorld();
        var gunner = Elite(w, Klaed, ShipClass.Battlecruiser);
        var turret = ChildrenOf(w, gunner.Id).First(p => p.Weapons.Count > 0);
        var (range, reach) = (gunner.Range, turret.Range);
        Veterans.Doctrine(w, gunner, EliteDoctrine.Gunner);
        Expect.Close(range * EliteDoctrines.GunnerReach, gunner.Range, 9);
        Expect.Close(reach * EliteDoctrines.GunnerReach, turret.Range, 9);
        var plated = Elite(w, Klaed, ShipClass.Frigate, 500, 900);
        var taken = DamageTaken(w, plated);
        Veterans.Doctrine(w, plated, EliteDoctrine.Plating);
        Expect.Close(taken * EliteDoctrines.PlatingTaken, DamageTaken(w, plated), 9);
        var bulwark = Elite(w, Klaed, ShipClass.Bulwark, 900, 900);
        Veterans.Doctrine(w, bulwark, EliteDoctrine.Anchored);
        bulwark.Speed = 0;
        Expect.Close(taken * EliteDoctrines.AnchoredTaken, DamageTaken(w, bulwark), 9);
        bulwark.Speed = 40;
        Expect.Close(taken, DamageTaken(w, bulwark), 9);
        // Taken back down (a measure), the gunner loses what its doctrine gave.
        Veterans.Promote(w, gunner, 0);
        Assert.Equal(EliteDoctrine.None, gunner.Doctrine);
        Expect.Close(range, gunner.Range, 9);
    }

    [Fact]
    public void Light_ships_go_faster_and_support_fire_sees_further()
    {
        var w = NewWorld();
        var scout = Elite(w, Klaed, ShipClass.Scout);
        var speed = Movement.CruiseSpeed(w, scout);
        Veterans.Doctrine(w, scout, EliteDoctrine.Tracker);
        Expect.Close(speed * EliteDoctrines.TrackerSpeed, Movement.CruiseSpeed(w, scout), 9);
        var artillery = Elite(w, Klaed, ShipClass.Artillery, 500, 900);
        var sight = Vision.VisionOf(artillery);
        Veterans.Doctrine(w, artillery, EliteDoctrine.Spyglass);
        Expect.Close(sight * EliteDoctrines.SpyglassSight, Vision.VisionOf(artillery), 9);
    }

    /// <summary>The damage of the first shot `shooter` fires at `target`, the two alone on the field.</summary>
    static double FirstShot(ShipClass cls, EliteDoctrine d, ShipClass at)
    {
        var w = NewWorld();
        var shooter = Elite(w, Klaed, cls);
        Veterans.Doctrine(w, shooter, d);
        var target = SpawnShip(w, Nairan, at, 650, 500);
        target.Stance = Stance.Passive;
        for (var i = 0; i < 600 && w.Projectiles.Count == 0; i++) Steps.StepWorld(w);
        return Assert.Single(w.Projectiles, p => p.From == shooter.Id || w.Entities.Get(p.From)?.ParentId == shooter.Id).Damage;
    }

    [Fact]
    public void A_duelist_hits_small_ships_harder_and_only_them()
    {
        Expect.Close(FirstShot(ShipClass.Fighter, EliteDoctrine.None, ShipClass.Scout) * EliteDoctrines.DuelistSmall,
            FirstShot(ShipClass.Fighter, EliteDoctrine.Duelist, ShipClass.Scout), 9);
        Expect.Close(FirstShot(ShipClass.Fighter, EliteDoctrine.None, ShipClass.Frigate), FirstShot(ShipClass.Fighter, EliteDoctrine.Duelist, ShipClass.Frigate), 9);
    }

    [Fact]
    public void Volleys_fire_more_often()
    {
        int Shots(EliteDoctrine d)
        {
            var w = NewWorld();
            var torpedo = Elite(w, Klaed, ShipClass.Torpedo);
            Veterans.Doctrine(w, torpedo, d);
            // A target that launches no craft: a titan's fighters would kill the torpedo ship before the count means anything.
            var target = SpawnShip(w, Nairan, ShipClass.Bulwark, 800, 500);
            target.Stance = Stance.Passive;
            var shots = new HashSet<int>();
            for (var i = 0; i < 60 * 60; i++)
            {
                Steps.StepWorld(w);
                foreach (var p in w.Projectiles) if (p.From == torpedo.Id) shots.Add(p.Id);
            }
            return shots.Count;
        }
        var (plain, volleys) = (Shots(EliteDoctrine.None), Shots(EliteDoctrine.Volleys));
        Assert.InRange(volleys / (double)plain, 1.08, 1.25);
    }

    [Fact]
    public void Supports_mend_faster_or_shield_better()
    {
        var w = NewWorld();
        var support = Elite(w, Klaed, ShipClass.Support);
        var ally = SpawnShip(w, Klaed, ShipClass.Frigate, 600, 500);
        ally.Hull = ally.MaxHull / 2;
        w.Grid.Rebuild(w.Entities);
        Combat.UpdateRepair(w, 1);
        var plain = ally.Hull - ally.MaxHull / 2;
        ally.Hull = ally.MaxHull / 2;
        Veterans.Doctrine(w, support, EliteDoctrine.Mechanics);
        Combat.UpdateRepair(w, 1);
        Expect.Close(plain * EliteDoctrines.MechanicsRepair, ally.Hull - ally.MaxHull / 2, 9);
        var armored = Elite(w, Klaed, ShipClass.Support, 900, 900);
        var (shield, max) = (armored.Shield, armored.MaxShield);
        Veterans.Doctrine(w, armored, EliteDoctrine.Armored);
        Expect.Close(max * EliteDoctrines.ArmoredShield, armored.MaxShield, 9);
        Expect.Close(shield * EliteDoctrines.ArmoredShield, armored.Shield, 9);
    }

    [Fact]
    public void A_bastion_taunts_longer()
    {
        var w = NewWorld();
        var bulwark = Elite(w, Klaed, ShipClass.Bulwark);
        Veterans.Doctrine(w, bulwark, EliteDoctrine.Bastion);
        var foe = SpawnShip(w, Nairan, ShipClass.Frigate, 800, 500);
        Assert.True(UseAbility(w, bulwark, AbilityId.Taunt, null).Ok);
        Expect.Close(Abilities.Defs[AbilityId.Taunt].Duration + EliteDoctrines.BastionTaunt, bulwark.Abilities.Single(a => a.Id == AbilityId.Taunt).Active, 9);
        Expect.Close(Abilities.Taunted + EliteDoctrines.BastionTaunt, foe.Effects.Taunted, 9);
    }

    [Fact]
    public void A_carrier_launches_faster_or_its_craft_are_tougher()
    {
        // Seconds between its first launch and its second, and a craft of the first.
        double Second(EliteDoctrine d, out Entity craft)
        {
            var w = NewWorld();
            var carrier = Elite(w, Klaed, ShipClass.Carrier);
            Veterans.Doctrine(w, carrier, d);
            while (!w.Entities.Any(e => e.Launched) && w.Time < 120) Steps.StepWorld(w);
            var (first, at) = (w.Entities.Count(e => e.Launched), w.Time);
            craft = w.Entities.First(e => e.Launched);
            while (w.Entities.Count(e => e.Launched) == first && w.Time < 240) Steps.StepWorld(w);
            return w.Time - at;
        }
        var plain = Second(EliteDoctrine.None, out var rookie);
        Expect.Close(plain / EliteDoctrines.FlightDeckPace, Second(EliteDoctrine.FlightDeck, out _), 1);
        Second(EliteDoctrine.Escort, out var escort);
        Expect.Close(rookie.MaxHull * EliteDoctrines.EscortHull, escort.MaxHull, 9);
        Expect.Close(escort.MaxHull, escort.Hull, 9);
    }
}
