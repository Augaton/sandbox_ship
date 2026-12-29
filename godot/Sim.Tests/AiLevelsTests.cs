// What a battle AI decides, and what each level of difficulty decides differently: it goes on
// producing whatever it cannot have, it defends all it owns, and Easy, Normal and Hard differ by
// what they do, not only by what they earn.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class AiLevelsTests
{
    static readonly Side Player = Lobby.SideOf(0), Bot = Lobby.SideOf(1);

    /// <summary>A passive player against an AI of this level.</summary>
    static World Game(int seed, Difficulty level = Difficulty.Normal, Personality personality = Personality.Balanced, Faction race = Faction.Klaed) =>
        Scenario.CreateSkirmish(new SkirmishOptions
        {
            Slots = [new(Player, race), new(Bot, race, 0, level, null, personality)],
            Seed = seed,
        });

    static void RaiseStation(World w, Side side, int level)
    {
        var st = StationOf(w, side)!;
        while (st.Level < level)
        {
            var next = Station.Levels[st.Level];
            st.Level++;
            AddHardpoints(w, st, next.Hardpoints);
        }
    }

    /// <summary>A fleet of this class parked around a spot, holding fire: only there to be seen.</summary>
    static List<Entity> Parked(World w, Side side, ShipClass cls, int n, double x, double y)
    {
        var ships = new List<Entity>();
        for (var i = 0; i < n; i++)
        {
            var e = SpawnShip(w, side, cls, x + i % 4 * 90, y + i / 4 * 90);
            e.Stance = Stance.Passive;
            e.Hull = e.MaxHull = 1e6;
            ships.Add(e);
        }
        return ships;
    }

    /// <summary>A built mine on the nearest field at least this far from its station.</summary>
    static Entity FarMine(World w, Side side, double beyond)
    {
        var st = StationOf(w, side)!;
        var far = w.Fields.Where(fl => Dist(fl, st) > beyond && fl.MineId is null).OrderBy(fl => Dist(fl, st)).First();
        var m = SpawnStructure(w, side, BuildableType.Mine, far.X, far.Y);
        far.MineId = m.Id;
        m.FieldId = far.Id;
        return m;
    }

    static (Entity Station, double Bearing) Home(World w)
    {
        var st = StationOf(w, Bot)!;
        var enemy = StationOf(w, Player)!;
        return (st, Math.Atan2(enemy.Y - st.Y, enemy.X - st.X));
    }

    // It goes on producing.

    [Fact]
    public void Outmatched_with_every_place_around_its_station_taken_it_goes_on_building_ships()
    {
        var w = Game(1);
        var f = w.Factions[Bot];
        RaiseStation(w, Bot, 3);
        var (st, b) = Home(w);
        f.Credits = 20000;
        foreach (var fl in w.Fields.OrderBy(fl => Dist(fl, st)).Take(4))
        {
            var m = SpawnStructure(w, Bot, BuildableType.Mine, fl.X, fl.Y);
            fl.MineId = m.Id;
            m.FieldId = fl.Id;
        }
        foreach (var turn in new[] { -0.8, 0.0, 0.8 })
            SpawnStructure(w, Bot, BuildableType.Platform, st.X + Math.Cos(b + turn) * 350, st.Y + Math.Sin(b + turn) * 350);
        for (var i = 0; i < 3; i++) SpawnShip(w, Bot, ShipClass.Frigate, st.X + Math.Cos(b) * 220 + i * 70, st.Y + Math.Sin(b) * 220);
        // Far enough not to count as a threat, near enough to be seen by the station.
        Parked(w, Player, ShipClass.Frigate, 12, st.X + Math.Cos(b) * 1050, st.Y + Math.Sin(b) * 1050);
        Run(w, 120, 1.0 / 30);
        // It used to ask for a platform it had no way to place, at every thought, and nothing else: its credits stayed
        // where they were. How many ships they make depends on the classes it draws, one dreadnought or a dozen scouts.
        Expect.Greater(f.Stats.Built, 0);
        Expect.Less(f.Credits, 5000);
    }

    /// <summary>An outmatched AI that has part of its next station level and part of a hero set aside, two minutes on: the least its savings were.</summary>
    static (World W, FactionState F, double Least) OutmatchedWithSavings(BattleMode mode = BattleMode.Standard, Personality personality = Personality.Balanced)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Mode = mode,
            Slots = [new(Player, Faction.Klaed, Assault.Attackers), new(Bot, Faction.Klaed, Assault.Defenders, Difficulty.Normal, null, personality)],
            Seed = 1,
        });
        var f = w.Factions[Bot];
        var ai = f.AI!;
        RaiseStation(w, Bot, 3);
        var (st, b) = Home(w);
        foreach (var fl in w.Fields.Where(fl => fl.MineId is null).OrderBy(fl => Dist(fl, st)).Take(4))
        {
            var m = SpawnStructure(w, Bot, BuildableType.Mine, fl.X, fl.Y);
            fl.MineId = m.Id;
            m.FieldId = fl.Id;
        }
        // Far enough not to count as a threat, near enough to be seen by the station.
        Parked(w, Player, ShipClass.Frigate, 30, st.X + Math.Cos(b) * 1050, st.Y + Math.Sin(b) * 1050);
        Run(w, 5, 1.0 / 30);
        ai.Saved = 4000;
        ai.Big = new AIGoal(GoalKind.Hero, Hero: new HeroId(Faction.Klaed, HeroRole.Admiral));
        ai.BigSaved = 1500;
        f.Credits = 5500;
        var least = double.PositiveInfinity;
        for (var t = 0; t < 120; t++)
        {
            Run(w, 1, 1.0 / 30);
            least = Math.Min(least, ai.Saved + ai.BigSaved);
        }
        return (w, f, least);
    }

    [Fact]
    public void Outmatched_it_arms_with_what_comes_in_and_keeps_its_savings()
    {
        var (w, f, least) = OutmatchedWithSavings();
        // It used to spend them on its defense, and to start over once out of danger.
        Expect.GreaterOrEqual(least, 5500);
        // It armed all the same.
        Expect.Greater(f.Stats.Built + w.Entities.Count(e => e.Side == Bot && e.Type == "platform"), 0);
    }

    [Fact]
    public void Outmatched_in_an_assault_it_spends_its_savings_on_its_defense()
    {
        // A quarter of an hour to hold: what it keeps for later is lost with the station.
        Expect.Less(OutmatchedWithSavings(BattleMode.Assault).Least, 3000);
    }

    [Fact]
    public void Outmatched_the_defensive_one_digs_in_with_its_savings()
    {
        var (w, _, least) = OutmatchedWithSavings(personality: Personality.Defensive);
        Expect.Less(least, 3000);
        Expect.Greater(w.Entities.Count(e => e.Side == Bot && e.Type == "platform"), 0);
    }

    [Theory]
    [InlineData(Difficulty.Normal, true)]
    [InlineData(Difficulty.Easy, false)]
    public void Unthreatened_with_a_level_4_station_it_puts_most_of_its_income_aside_for_a_titan(Difficulty level, bool most)
    {
        var w = Game(1, level);
        var f = w.Factions[Bot];
        RaiseStation(w, Bot, 4);
        f.Credits = 1000;
        f.AI!.Saved = f.AI.BigSaved = 0;
        f.AI.Big = new AIGoal(GoalKind.Ship, Cls: ShipClass.Titan);
        f.AI.WaveValue = 1e9;
        var before = f.Stats.Earned;
        Run(w, 60, 1.0 / 30);
        var earned = f.Stats.Earned - before;
        if (most) Expect.Greater(f.AI.BigSaved, earned * 0.6);
        else Expect.Less(f.AI.BigSaved, earned * 0.6);
    }

    [Fact]
    public void A_place_it_cannot_find_leaves_that_kind_of_goal_alone_for_a_while()
    {
        var w = Game(2);
        var f = w.Factions[Bot];
        var st = StationOf(w, Bot)!;
        foreach (var turn in new[] { 0, 2, 4 }) SpawnStructure(w, Bot, BuildableType.Platform, st.X + Math.Cos(turn) * 300, st.Y + Math.Sin(turn) * 300);
        f.Credits = 5000;
        f.AI!.Goal = new AIGoal(GoalKind.Platform);
        // Every zone full: no spot anywhere.
        foreach (var fl in w.Fields) fl.MineId = -1;
        Assert.Equal(0, Structures.RoomIn(w, Bot, new Circle(st.X, st.Y, Station.ConstructionRadius)));
        Run(w, 3, 1.0 / 30);
        Assert.True(f.AI.Goal?.Kind != GoalKind.Platform);
        Expect.Greater(f.AI.GaveUp[GoalKind.Platform], w.Time);
    }

    [Fact]
    public void A_hero_too_dear_is_saved_for_while_the_shipyard_goes_on_working_and_is_bought_in_the_end()
    {
        var w = Game(3);
        var f = w.Factions[Bot];
        RaiseStation(w, Bot, 3);
        var admiral = new HeroId(Faction.Klaed, HeroRole.Admiral);
        f.Credits = 3000;
        f.AI!.WaveValue = 1e9;
        f.AI.Big = new AIGoal(GoalKind.Hero, Hero: admiral);
        Run(w, 90, 1.0 / 30);
        // It used to wait for the whole price, with nothing else bought.
        Expect.Greater(f.Stats.Built, 2);
        Expect.Greater(f.AI.BigSaved, 0);
        Assert.DoesNotContain(w.Entities, e => e.Hero == admiral);
        // By now, with a fleet around it, a titan may have taken the hero's place (Ai.Capital):
        // with one of its own, the hero is what it saves for.
        var st = StationOf(w, Bot)!;
        SpawnShip(w, Bot, ShipClass.Titan, st.X - 600, st.Y).Stance = Stance.Hold;
        f.AI.Big = new AIGoal(GoalKind.Hero, Hero: admiral);
        // The savings make the price in the end, ships or no ships.
        f.AI.BigSaved = Heroes.Defs[admiral].Cost;
        f.AI.Saved = 0;
        f.Credits = Heroes.Defs[admiral].Cost + 100;
        f.Queue.Clear();
        // A dreadnought goes to the reserve, and the AI calls it in by hyperspace.
        Run(w, Heroes.Defs[admiral].BuildTime + 5 + Reserves.JumpTime + 3, 1.0 / 30);
        Assert.Contains(w.Entities, e => e.Hero == admiral && e.Side == Bot);
        Assert.False(f.AI.Big?.Hero == admiral);
    }

    [Fact]
    public void A_hero_counts_for_what_it_costs_in_what_the_AI_weighs()
    {
        var w = Game(4);
        var f = w.Factions[Bot];
        var (st, b) = Home(w);
        var id = new HeroId(Faction.Klaed, HeroRole.Admiral);
        var hero = SpawnHero(w, Player, id, st.X + Math.Cos(b) * 1050, st.Y + Math.Sin(b) * 1050, b + Math.PI);
        hero.Stance = Stance.Passive;
        Run(w, 3, 1.0 / 30);
        Assert.Equal(Heroes.Defs[id].Cost, f.AI!.Intel.Army);
    }

    // It defends all it owns.

    static (World W, FactionState F, Entity Mine, List<Entity> Home, List<Entity> Raid) RaidOnAMine(int seed, Difficulty level, int raiders = 3)
    {
        var w = Game(seed, level);
        var f = w.Factions[Bot];
        var st = StationOf(w, Bot)!;
        f.AI!.WaveValue = 1e9;
        f.AI.NextRaid = f.AI.NextScout = 1e9;
        var mine = FarMine(w, Bot, 1200);
        var home = Enumerable.Range(0, 6).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 300 + i * 70, st.Y)).ToList();
        Run(w, 5, 1.0 / 30);
        var a = Math.Atan2(st.Y - mine.Y, st.X - mine.X);
        var raid = Enumerable.Range(0, raiders).Select(i => SpawnShip(w, Player, ShipClass.Frigate, mine.X - Math.Cos(a) * 200 + i * 70, mine.Y - Math.Sin(a) * 200)).ToList();
        Movement.IssueAttack(w, raid.Select(e => e.Id), mine.Id);
        return (w, f, mine, home, raid);
    }

    [Fact]
    public void The_home_fleet_answers_a_raid_on_a_far_mine_and_comes_back()
    {
        var (w, f, _, home, raid) = RaidOnAMine(1, Difficulty.Normal);
        var st = StationOf(w, Bot)!;
        var closest = double.PositiveInfinity;
        for (var t = 0; t < 120; t++)
        {
            Run(w, 1, 1.0 / 30);
            foreach (var e in home)
            {
                foreach (var r in raid) if (w.Entities.Has(e.Id) && w.Entities.Has(r.Id)) closest = Math.Min(closest, Dist(e, r));
            }
        }
        Expect.Less(closest, 400);
        Assert.Equal(0, raid.Count(e => w.Entities.Has(e.Id)));
        Run(w, 60, 1.0 / 30);
        // Those that were sent are back around the rally point.
        foreach (var e in home.Where(e => w.Entities.Has(e.Id))) Expect.Less(Dist(e, st), Station.ConstructionRadius * 2 + 50);
        Assert.True(f.AI!.LastThreat >= 0);
    }

    [Fact]
    public void Too_strong_a_foe_by_a_far_mine_draws_no_fleet_out()
    {
        var w = Game(2);
        var f = w.Factions[Bot];
        f.AI!.WaveValue = 1e9;
        var st = StationOf(w, Bot)!;
        var mine = FarMine(w, Bot, 1200);
        var home = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 300 + i * 70, st.Y)).ToList();
        // The mine sees it, it comes no closer.
        Parked(w, Player, ShipClass.Bulwark, 8, mine.X + 300, mine.Y);
        Run(w, 30, 1.0 / 30);
        foreach (var e in home) Assert.False(e.Order?.Type == OrderType.AttackMove);
    }

    // Past its all-in.

    [Fact]
    public void Past_its_all_in_it_goes_with_less_when_it_sees_little_to_stop_it()
    {
        bool Goes(int bulwarks)
        {
            var w = Game(6);
            var f = w.Factions[Bot];
            var (st, b) = Home(w);
            f.AI!.WaveValue = 1e9;
            Parked(w, Player, ShipClass.Bulwark, bulwarks, st.X + Math.Cos(b) * 1000, st.Y + Math.Sin(b) * 1000);
            Run(w, 2, 1.0 / 30);
            // Worth more than a reinforcement, less than the whole army it waits for.
            var ships = Enumerable.Range(0, 6).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 200 + i * 40, st.Y)).ToList();
            f.AI.WaveValue = 12000;
            w.Time = Personalities.Defs[Personality.Balanced].AllInTime;
            Run(w, 3, 1.0 / 30);
            return ships.Exists(e => e.Order?.Type == OrderType.AttackMove);
        }
        Assert.True(Goes(0));
        Assert.False(Goes(3));
    }

    // Its waves.

    [Fact]
    public void Siege_guns_on_a_wave_shell_the_platforms_they_know_from_out_of_their_reach()
    {
        var w = Game(7);
        var f = w.Factions[Bot];
        f.AI!.WaveValue = 1e9;
        var st = StationOf(w, Bot)!;
        var enemy = StationOf(w, Player)!;
        var platforms = w.Entities.Where(e => e.Side == Player && e.Type == "platform").ToList();
        Assert.Equal(2, platforms.Count);
        var b = Math.Atan2(enemy.Y - st.Y, enemy.X - st.X);
        // Six siege guns already on their way, halfway there.
        var mid = Dist(st, enemy) / 2;
        var guns = Enumerable.Range(0, 6).Select(i => SpawnShip(w, Bot, ShipClass.Artillery, st.X + Math.Cos(b) * mid + i % 3 * 60, st.Y + Math.Sin(b) * mid + i / 3 * 60, b)).ToList();
        foreach (var e in guns) e.Stance = Stance.Aggressive;
        Movement.IssueMove(w, guns.Select(e => e.Id), enemy.X, enemy.Y, true);
        var nearest = double.PositiveInfinity;
        for (var t = 0; t < 240 && platforms.Exists(p => w.Entities.Has(p.Id)); t++)
        {
            Run(w, 1, 1.0 / 30);
            foreach (var e in guns)
                foreach (var p in platforms)
                    if (w.Entities.Has(e.Id) && w.Entities.Has(p.Id)) nearest = Math.Min(nearest, Gap(p, e.X, e.Y) - e.Radius);
        }
        // Both platforms down, no gun lost, none ever within a platform's reach.
        Assert.DoesNotContain(platforms, p => w.Entities.Has(p.Id));
        Assert.All(guns, e => Assert.True(w.Entities.Has(e.Id)));
        Expect.Greater(nearest, platforms[0].Range);
    }

    /// <summary>A mine of the player's in the open, halfway between the stations, that the bot has seen; and a wave of the bot's at its rally point, worth a wave.</summary>
    static (World W, Entity Mine, List<Entity> Wave) WaveAndAMineInTheOpen(Difficulty level, Faction race = Faction.Nairan)
    {
        var w = Game(7, level, race: race);
        var st = StationOf(w, Bot)!;
        var enemy = StationOf(w, Player)!;
        var mid = new Point((st.X + enemy.X) / 2, (st.Y + enemy.Y) / 2);
        var field = w.Fields.Where(fl => fl.MineId is null).OrderBy(fl => Dist(fl, mid)).First();
        var mine = SpawnStructure(w, Player, BuildableType.Mine, field.X, field.Y);
        field.MineId = mine.Id;
        mine.FieldId = field.Id;
        if (!w.Seen.TryGetValue(Bot, out var seen)) w.Seen[Bot] = seen = [];
        seen.Add(mine.Id);
        var f = w.Factions[Bot];
        f.AI!.WaveValue = 1500;
        var wave = Enumerable.Range(0, 4).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, f.RallyX + i % 2 * 70, f.RallyY + i / 2 * 70)).ToList();
        return (w, mine, wave);
    }

    [Fact]
    public void A_Nairan_wave_takes_a_mine_no_gun_watches_on_its_way_then_goes_on_to_the_station()
    {
        var (w, mine, wave) = WaveAndAMineInTheOpen(Difficulty.Normal);
        var enemy = StationOf(w, Player)!;
        Expect.Less(Dist(mine, StationOf(w, Bot)!), Dist(StationOf(w, Bot)!, enemy));
        Run(w, 3, 1.0 / 30);
        Assert.All(wave, e =>
        {
            Assert.Equal(OrderType.AttackMove, e.Order?.Type);
            Expect.Less(Hypot(e.Order!.X - mine.X, e.Order.Y - mine.Y), 300);
        });
        // Down before they get there: once they have nothing left to do there, on to the station.
        mine.Hull = 0;
        for (var t = 0; t < 120 && !wave.TrueForAll(e => e.Order is { } o && Hypot(o.X - enemy.X, o.Y - enemy.Y) < 400); t++) Run(w, 1, 1.0 / 30);
        Assert.All(wave, e => Expect.Less(Hypot(e.Order!.X - enemy.X, e.Order.Y - enemy.Y), 400));
    }

    [Theory]
    [InlineData(Difficulty.Easy, Faction.Nairan)]
    [InlineData(Difficulty.Normal, Faction.Klaed)]
    [InlineData(Difficulty.Normal, Faction.Nautolan)]
    public void Easy_and_the_other_races_go_straight_for_the_station_past_a_mine_in_the_open(Difficulty level, Faction race)
    {
        var (w, _, wave) = WaveAndAMineInTheOpen(level, race);
        var enemy = StationOf(w, Player)!;
        Run(w, 3, 1.0 / 30);
        Assert.All(wave, e => Expect.Less(Hypot(e.Order!.X - enemy.X, e.Order.Y - enemy.Y), 400));
    }

    // Easy.

    [Fact]
    public void Easy_leaves_a_far_mine_to_its_fate()
    {
        var (w, _, mine, home, raid) = RaidOnAMine(1, Difficulty.Easy);
        Run(w, 60, 1.0 / 30);
        Assert.False(w.Entities.Has(mine.Id));
        foreach (var e in home) Assert.NotEqual(OrderType.AttackMove, e.Order?.Type);
        Assert.Equal(3, raid.Count(e => w.Entities.Has(e.Id)));
    }

    [Fact]
    public void Easy_answers_a_threat_at_home_late()
    {
        double Answer(Difficulty level)
        {
            var w = Game(5, level);
            var f = w.Factions[Bot];
            f.AI!.WaveValue = 1e9;
            var st = StationOf(w, Bot)!;
            var home = Enumerable.Range(0, 4).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 300 + i * 70, st.Y)).ToList();
            Run(w, 3, 1.0 / 30);
            Parked(w, Player, ShipClass.Scout, 1, st.X - 500, st.Y);
            var start = w.Time;
            while (w.Time - start < 60 && !home.Exists(e => e.Order?.Type == OrderType.AttackMove)) Run(w, 0.5, 1.0 / 30);
            return w.Time - start;
        }
        Expect.Less(Answer(Difficulty.Normal), 3);
        Expect.Greater(Answer(Difficulty.Easy), Difficulties[Difficulty.Easy].Reaction - 1);
    }

    [Fact]
    public void Easy_builds_the_same_fleet_whatever_it_saw_and_Normal_does_not()
    {
        double Share(Difficulty level, ShipClass cls, Action<Intel> seen)
        {
            var w = Game(5, level);
            var f = w.Factions[Bot];
            var st = StationOf(w, Bot)!;
            RaiseStation(w, Bot, 3);
            seen(f.AI!.Intel);
            var n = 0;
            for (var i = 0; i < 2000; i++) if (Ai.PickShip(w, f, st) == cls) n++;
            return n / 2000.0;
        }
        void BigHulls(Intel i) => i.Large = 6;
        Assert.InRange(Share(Difficulty.Easy, ShipClass.Torpedo, BigHulls) - Share(Difficulty.Easy, ShipClass.Torpedo, _ => { }), -0.03, 0.03);
        Expect.Greater(Share(Difficulty.Normal, ShipClass.Torpedo, BigHulls), Share(Difficulty.Normal, ShipClass.Torpedo, _ => { }) + 0.1);
    }

    [Fact]
    public void Easy_sends_its_wave_at_a_stronger_foe_and_Normal_holds_it_back()
    {
        bool Sent(Difficulty level)
        {
            var w = Game(6, level);
            var f = w.Factions[Bot];
            var (st, b) = Home(w);
            f.AI!.WaveValue = 1e9;
            var ships = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 200 + i * 70, st.Y)).ToList();
            Parked(w, Player, ShipClass.Bulwark, 4, st.X + Math.Cos(b) * 1000, st.Y + Math.Sin(b) * 1000);
            Run(w, 3, 1.0 / 30);
            f.AI.WaveValue = 1000;
            Run(w, 6, 1.0 / 30);
            return ships.Exists(e => e.Order?.Type == OrderType.AttackMove);
        }
        Assert.True(Sent(Difficulty.Easy));
        Assert.False(Sent(Difficulty.Normal));
    }

    [Fact]
    public void Easy_lets_most_of_its_chances_to_use_an_ability_go_by()
    {
        int Uses(Difficulty level)
        {
            var w = Game(7, level);
            w.Factions[Bot].AI!.WaveValue = 1e9;
            var used = 0;
            var st = StationOf(w, Bot)!;
            var ship = SpawnShip(w, Bot, ShipClass.Frigate, st.X - 2000, st.Y);
            var foe = SpawnShip(w, Player, ShipClass.Frigate, st.X - 2300, st.Y);
            foreach (var e in new[] { ship, foe })
            {
                e.Stance = Stance.Hold;
                e.Hull = e.MaxHull = 1e7;
                foreach (var part in ChildrenOf(w, e.Id)) part.Hull = part.MaxHull = 1e7;
            }
            for (var t = 0; t < 600; t++)
            {
                // Its shields low: what the ability is for.
                ship.Shield = 0;
                Run(w, 1, 1.0 / 30);
                used += w.Events.OfType<AbilityUsed>().Count(u => u.EntityId == ship.Id);
                w.Events.Clear();
            }
            return used;
        }
        var normal = Uses(Difficulty.Normal);
        Expect.Greater(normal, 8);
        Expect.Less(Uses(Difficulty.Easy), normal * 0.7);
    }

    // Hard.

    [Fact]
    public void Hard_goes_by_what_most_of_the_enemy_fleet_is()
    {
        double Share(Difficulty level, ShipClass cls, Action<Intel> seen)
        {
            var w = Game(5, level);
            var f = w.Factions[Bot];
            var st = StationOf(w, Bot)!;
            RaiseStation(w, Bot, 3);
            seen(f.AI!.Intel);
            var n = 0;
            for (var i = 0; i < 2000; i++) if (Ai.PickShip(w, f, st) == cls) n++;
            return n / 2000.0;
        }
        // Big hulls: more torpedoes than Normal would.
        Expect.Greater(Share(Difficulty.Hard, ShipClass.Torpedo, i => i.Large = 8), Share(Difficulty.Normal, ShipClass.Torpedo, i => i.Large = 8) + 0.03);
        // Swarms: almost no torpedoes, of no use against them.
        Expect.Less(Share(Difficulty.Hard, ShipClass.Torpedo, i => i.Small = 12), Share(Difficulty.Normal, ShipClass.Torpedo, i => i.Small = 12) * 0.5);
        Expect.Greater(Share(Difficulty.Hard, ShipClass.Frigate, i => i.Small = 12), Share(Difficulty.Normal, ShipClass.Frigate, i => i.Small = 12) + 0.03);
    }

    /// <summary>An AI's frigates idle at home, a foe's mine it has seen, nothing around it.</summary>
    static (World W, FactionState F, Entity Mine, List<Entity> Ships) MineInSight(Difficulty level)
    {
        var w = Game(9, level);
        var f = w.Factions[Bot];
        f.AI!.WaveValue = 1e9;
        var st = StationOf(w, Bot)!;
        var mine = FarMine(w, Player, 1200);
        var ships = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, st.X + 200 + i * 70, st.Y)).ToList();
        // Its scout looks at the mine.
        var scout = SpawnShip(w, Bot, ShipClass.Scout, mine.X + 200, mine.Y);
        scout.Stance = Stance.Hold;
        return (w, f, mine, ships);
    }

    [Fact]
    public void Hard_raids_a_mine_it_has_seen_with_nothing_around_it()
    {
        var (w, _, mine, ships) = MineInSight(Difficulty.Hard);
        Run(w, 5, 1.0 / 30);
        var raiders = ships.Where(e => e.Order?.Type == OrderType.AttackMove).ToList();
        Assert.NotEmpty(raiders);
        Assert.All(raiders, e => Expect.Less(Hypot(e.Order!.X - mine.X, e.Order.Y - mine.Y), 300));
        var (n, _, _, others) = MineInSight(Difficulty.Normal);
        Run(n, 5, 1.0 / 30);
        Assert.DoesNotContain(others, e => e.Order?.Type == OrderType.AttackMove);
    }

    [Fact]
    public void Hard_sends_what_a_raid_calls_for_and_Normal_its_whole_fleet()
    {
        int Answering(Difficulty level)
        {
            var (w, _, _, home, _) = RaidOnAMine(1, level, raiders: 1);
            Run(w, 3, 1.0 / 30);
            return home.Count(e => e.Order?.Type == OrderType.AttackMove);
        }
        Assert.Equal(2, Answering(Difficulty.Hard));
        Assert.Equal(6, Answering(Difficulty.Normal));
    }

    [Fact]
    public void Hard_leaves_alone_a_mine_a_platform_watches_over()
    {
        var (w, _, mine, ships) = MineInSight(Difficulty.Hard);
        SpawnStructure(w, Player, BuildableType.Platform, mine.X - 200, mine.Y);
        Run(w, 5, 1.0 / 30);
        Assert.DoesNotContain(ships, e => e.Order?.Type == OrderType.AttackMove);
    }

    [Fact]
    public void Hard_calls_a_losing_wave_home_and_Normal_lets_it_die()
    {
        bool Recalled(Difficulty level)
        {
            var w = Game(10, level);
            var f = w.Factions[Bot];
            var st = StationOf(w, Bot)!;
            f.AI!.WaveValue = 1e9;
            var enemy = StationOf(w, Player)!;
            var wave = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Bot, ShipClass.Frigate, (st.X + enemy.X) / 2 + i * 70, (st.Y + enemy.Y) / 2)).ToList();
            Parked(w, Player, ShipClass.Dreadnought, 4, (st.X + enemy.X) / 2 - 500, (st.Y + enemy.Y) / 2);
            foreach (var e in wave) e.Stance = Stance.Aggressive;
            Movement.IssueMove(w, wave.Select(e => e.Id), enemy.X, enemy.Y, true);
            Run(w, 3, 1.0 / 30);
            return wave.TrueForAll(e => e.Order?.Type == OrderType.Move);
        }
        Assert.True(Recalled(Difficulty.Hard));
        Assert.False(Recalled(Difficulty.Normal));
    }

    [Fact]
    public void Hard_aims_at_the_guns_of_big_ships_where_Normal_shoots_any_part()
    {
        bool AtGun(Difficulty level)
        {
            var w = Game(11, level);
            w.Factions[Bot].AI!.WaveValue = 1e9;
            var st = StationOf(w, Bot)!;
            var x = st.X - 2000;
            var cruiser = SpawnShip(w, Bot, ShipClass.Battlecruiser, x, 2000);
            cruiser.Stance = Stance.Hold;
            cruiser.Hull = cruiser.MaxHull = 1e6;
            var big = SpawnShip(w, Player, ShipClass.Dreadnought, x + 300, 2000, Math.PI);
            big.Stance = Stance.Passive;
            foreach (var p in ChildrenOf(w, big.Id).Prepend(big)) p.Hull = p.MaxHull = 1e6;
            // Its shield down: what the guns are aimed at once it gives way.
            big.Shield = big.MaxShield = 0;
            Run(w, 2, 1.0 / 30);
            var gunnery = ChildrenOf(w, cruiser.Id).Where(p => p.Weapons.Count > 0 && p.Weapons[0].Def != Weapons.Flak).ToList();
            return gunnery.TrueForAll(p => w.Entities.Get(p.TargetId) is { Kind: EntityKind.Hardpoint } t && t.Weapons.Count > 0);
        }
        Assert.True(AtGun(Difficulty.Hard));
        Assert.False(AtGun(Difficulty.Normal));
    }

    [Fact]
    public void The_higher_the_level_the_more_it_researches()
    {
        int Levels(Difficulty level) => Enumerable.Range(1, 6).Sum(seed =>
        {
            var w = Game(seed * 7, level);
            w.Factions[Bot].AI!.WaveValue = 1e9;
            // Twelve minutes: Normal researches first thing too since 2026-11-24, and Hard's
            // higher odds tell over more choices (at eight, 17 levels for Normal, 16 for Hard).
            // Eighteen since 2026-12-26: a level costs and takes half as much again.
            Run(w, 18 * 60, 1.0 / 30);
            return Techs.All.Sum(t => w.Factions[Bot].Research[t]);
        });
        var (easy, normal, hard) = (Levels(Difficulty.Easy), Levels(Difficulty.Normal), Levels(Difficulty.Hard));
        Expect.Greater(normal, easy);
        Expect.Greater(hard, normal);
    }

    [Fact]
    public void Normal_researches_weapons_armor_shields_and_mining_first_and_Easy_spreads_its_research()
    {
        // Those four at the first level, the station at the second: what comes next?
        TechId Next(Difficulty level)
        {
            var w = Game(6, level);
            var f = w.Factions[Bot];
            RaiseStation(w, Bot, 2);
            f.AI!.WaveValue = 1e9;
            foreach (var t in new[] { TechId.Weapons, TechId.Armor, TechId.Shields, TechId.Mining }) f.Research[t] = 1;
            // Never short of credits: Easy, slow to research, could spend them all on its fleet first.
            for (; f.Researching is null && w.Time < 20 * 60; Run(w, 1, 1.0 / 30)) f.Credits = 20000;
            return f.Researching!.Tech;
        }
        // The combat techs and mining up to what the station allows, the rest after.
        Assert.Equal(TechId.Weapons, Next(Difficulty.Normal));
        Assert.Equal(TechId.Weapons, Next(Difficulty.Hard));
        // Easy goes on taking the least researched, engines before a second level of weapons.
        Assert.Equal(TechId.Engines, Next(Difficulty.Easy));
    }

    [Fact]
    public void At_station_level_four_Normal_saves_for_a_titan_before_a_hero_and_builds_it_and_Easy_does_not()
    {
        (World W, FactionState F) Saving(Difficulty level)
        {
            var w = Game(3, level);
            var f = w.Factions[Bot];
            RaiseStation(w, Bot, 4);
            var st = StationOf(w, Bot)!;
            for (var i = 0; i < 8; i++) SpawnShip(w, Bot, ShipClass.Frigate, st.X + 200 + i % 4 * 70, st.Y + i / 4 * 70);
            f.AI!.WaveValue = 1e9;
            f.Credits = 5000;
            f.AI.Big = new AIGoal(GoalKind.Hero, Hero: new HeroId(Faction.Klaed, HeroRole.Admiral));
            Run(w, 60, 1.0 / 30);
            return (w, f);
        }
        var (normal, n) = Saving(Difficulty.Normal);
        Assert.Equal(new AIGoal(GoalKind.Ship, Cls: ShipClass.Titan), n.AI!.Big);
        // What it saved for the hero goes on to the titan, and the titan comes once paid for.
        n.Credits += Ships.Cost(ShipClass.Titan, Faction.Klaed);
        Run(normal, 60, 1.0 / 30);
        Assert.Equal(1, Structures.InService(normal, Bot, ShipClass.Titan));
        Assert.Null(n.AI.Big);
        // Easy goes on saving for its hero.
        var (_, e) = Saving(Difficulty.Easy);
        Assert.Equal(GoalKind.Hero, e.AI!.Big?.Kind);
    }

    [Fact]
    public void Every_level_says_what_it_does()
    {
        foreach (var d in Enum.GetValues<Difficulty>()) Assert.False(string.IsNullOrWhiteSpace(Difficulties[d].Description));
        // In the campaign, whose AI decides alike at every level, the income stays what sets them apart.
        Assert.True(Difficulties[Difficulty.Easy].Income < Difficulties[Difficulty.Normal].Income);
        Assert.True(Difficulties[Difficulty.Hard].Income > Difficulties[Difficulty.Normal].Income);
        // In battle, Hard wins by what it decides: it earns no more than Normal.
        Assert.Equal(Difficulties[Difficulty.Normal].BattleIncome, Difficulties[Difficulty.Hard].BattleIncome);
    }

    // Personalities.

    /// <summary>The Kla'ed AI with this personality, `minutes` against a player who does nothing: what it holds in the end.</summary>
    static (int Mines, int Outposts, int TopTier) Plays(Personality personality, int seed, double minutes)
    {
        var w = Game(seed, personality: personality);
        var (mines, outposts, tier) = (0, 0, 0);
        // The platforms every station starts with do not count: what it builds and raises does.
        var given = w.Entities.Where(e => e.Type == "platform").Select(e => e.Id).ToHashSet();
        for (var t = 0; t < minutes * 60 && w.Winner is null; t++)
        {
            Run(w, 1, 1.0 / 30);
            w.Events.Clear();
            mines = Math.Max(mines, w.Entities.Count(e => e.Side == Bot && e.Type == "mine"));
            outposts = Math.Max(outposts, w.Entities.Count(e => e.Side == Bot && e.Type == "outpost"));
            tier = Math.Max(tier, w.Entities.Where(e => e.Side == Bot && e.Type == "platform" && !given.Contains(e.Id)).Select(e => e.Level).DefaultIfEmpty(0).Max());
        }
        return (mines, outposts, tier);
    }

    [Fact]
    public void The_thrifty_AI_works_more_mines_than_the_others_and_the_defensive_one_raises_its_platforms()
    {
        var thrifty = Plays(Personality.Economic, 4, 12);
        var balanced = Plays(Personality.Balanced, 4, 12);
        var aggressive = Plays(Personality.Aggressive, 4, 12);
        // Its platforms first, dearer than they were, then their levels: a longer game. Another seed: on the fourth, at the
        // prices of 2026-12-26, it wins before it raises one; on four of six it does within twelve minutes.
        var defensive = Plays(Personality.Defensive, 8, 16);
        Expect.Greater(thrifty.Mines, balanced.Mines);
        Expect.Less(aggressive.Mines, balanced.Mines + 0.5);
        // With no use for one more mine, no outpost.
        Assert.Equal(0, aggressive.Outposts);
        Expect.Greater(defensive.TopTier, 1);
        Assert.True(aggressive.TopTier <= 1);
    }

    [Fact]
    public void Middle_hulls_call_for_burst_cannons()
    {
        var w = Game(5);
        var f = w.Factions[Bot];
        var st = StationOf(w, Bot)!;
        RaiseStation(w, Bot, 3);
        double Share(ShipClass cls)
        {
            var n = 0;
            for (var i = 0; i < 2000; i++) if (Ai.PickShip(w, f, st) == cls) n++;
            return n / 2000.0;
        }
        var before = Share(ShipClass.Battlecruiser);
        f.AI!.Intel.Medium = 6;
        Expect.Greater(Share(ShipClass.Battlecruiser), before + 0.08);
    }
}
