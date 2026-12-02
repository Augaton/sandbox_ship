// Rescued crews, a rule of this version only (Rescues.cs): the crew of an elite shot down gets out
// in an escape pod that makes for its station or carrier; taken aboard, it makes a rank 2 of the
// next ship of its class to come in, and in a campaign goes back with the fleet's veterans. A pod
// counts for nothing a warship counts for, and travels in snapshots and replays.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class RescueTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    static World NewWorld()
    {
        var w = CreateWorld(5000, 3000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    static Entity Ranked(World w, Side side, ShipClass cls, double x, double y, int rank = Veterans.MaxRank)
    {
        var s = SpawnShip(w, side, cls, x, y);
        Veterans.Promote(w, s, rank, news: false);
        return s;
    }

    /// <summary>Destroys `e` as a step would: its crew gets out now, if it does.</summary>
    static void Down(World w, Entity e)
    {
        e.Hull = 0;
        RemoveDead(w);
    }

    static List<Entity> Pods(World w) => [.. w.Entities.Where(e => e.Pod)];

    /// <summary>Steps until `done` or `seconds` have gone by; true if done.</summary>
    static bool RunUntil(World w, Func<bool> done, double seconds)
    {
        for (var i = 0; i < seconds / Steps.Step; i++)
        {
            if (done()) return true;
            Steps.StepWorld(w);
        }
        return done();
    }

    [Fact]
    public void Only_an_elite_of_a_faction_s_gets_its_crew_out()
    {
        var w = NewWorld();
        var station = SpawnStation(w, Klaed, 500, 1500);
        var elite = Ranked(w, Klaed, ShipClass.Battlecruiser, 2500, 1500);
        Down(w, elite);
        var pod = Assert.Single(Pods(w));
        Assert.Equal((Klaed, ShipClass.Battlecruiser, 0), (pod.Side, pod.Crew, pod.Rank));
        // It makes for its station at once, thrown clear of the wreck that way, and picks no target.
        Assert.Equal((OrderType.Guard, station.Id), (pod.Order!.Type, pod.Order.TargetId));
        Assert.Equal(Stance.Passive, pod.Stance);
        Assert.True(pod.KnockX < 0);
        Assert.Contains(w.Events, e => e is CrewNews { Fate: CrewFate.Ejected, Crew: ShipClass.Battlecruiser } c && c.Id == pod.Id && c.Side == Klaed);
        // Not a veteran below elite, a hero, a craft from a hangar, the colossus, nor a side of no faction.
        var hero = SpawnHero(w, Klaed, new HeroId(Faction.Klaed, HeroRole.Admiral), 2600, 1700);
        Veterans.Promote(w, hero, Veterans.MaxRank, news: false);
        var craft = Ranked(w, Klaed, ShipClass.Fighter, 2600, 1800);
        craft.Launched = true;
        foreach (var e in new[] { Ranked(w, Klaed, ShipClass.Frigate, 2600, 1600, 2), hero, craft, Ranked(w, Klaed, ShipClass.Colossus, 3500, 1500),
            Ranked(w, new Side(5), ShipClass.Frigate, 2600, 2000) })
            Down(w, e);
        Assert.Single(Pods(w));
        // A pod shot down is lost with its crew, and gets no pod out.
        w.Events.Clear();
        Down(w, pod);
        Assert.Empty(Pods(w));
        Assert.Contains(w.Events, e => e is CrewNews { Fate: CrewFate.Lost, Crew: ShipClass.Battlecruiser } c && c.Id == pod.Id);
    }

    [Fact]
    public void A_pod_reaches_its_station_and_its_crew_boards_the_next_ship_of_its_class_built()
    {
        var w = NewWorld();
        var f = w.Factions[Klaed];
        SpawnStation(w, Klaed, 600, 1500);
        Down(w, Ranked(w, Klaed, ShipClass.Frigate, 2400, 1500));
        Assert.True(RunUntil(w, () => Pods(w).Count == 0, 20));
        Assert.Equal(1, f.Crews.Of(ShipClass.Frigate, Rescues.CrewRank));
        Assert.Contains(w.Events, e => e is CrewNews { Fate: CrewFate.Rescued, Crew: ShipClass.Frigate } c && c.Side == Klaed);
        // Two frigates built and called in: the first comes out at rank 2, the second a rookie.
        f.Credits = 100_000;
        Assert.True(Structures.EnqueueShip(w, Klaed, ShipClass.Frigate).Ok);
        Assert.True(Structures.EnqueueShip(w, Klaed, ShipClass.Frigate).Ok);
        Assert.True(RunUntil(w, () => f.Reserve.Count == 2, 60));
        Reserves.CallAll(w, Klaed);
        Assert.True(RunUntil(w, () => w.Jumps.Count == 0 && f.Reserve.Count == 0, 10));
        var frigates = w.Entities.Where(e => e.Side == Klaed && e.Kind == EntityKind.Ship && e.Cls == ShipClass.Frigate).ToList();
        Assert.Equal([Rescues.CrewRank, 0], frigates.Select(e => e.Rank).OrderDescending());
        Assert.Empty(f.Crews);
        // Without news: the crew's toast told already.
        Assert.DoesNotContain(w.Events, e => e is Promoted);
    }

    [Fact]
    public void A_carrier_takes_a_pod_aboard_and_a_pod_with_nowhere_to_go_waits_for_one()
    {
        var w = NewWorld();
        var f = w.Factions[Klaed];
        Down(w, Ranked(w, Klaed, ShipClass.Corvette, 2500, 1500));
        var pod = Assert.Single(Pods(w));
        Assert.Null(pod.Order);
        Steps.Run(w, 3);
        Assert.Null(pod.Order);
        // A carrier comes: within a second the pod makes for it, and is taken aboard.
        var carrier = SpawnShip(w, Klaed, ShipClass.Carrier, 1200, 600);
        Steps.Run(w, 1);
        Assert.Equal(carrier.Id, pod.Order!.TargetId);
        Assert.True(RunUntil(w, () => Pods(w).Count == 0, 20));
        Assert.Equal(1, f.Crews.Of(ShipClass.Corvette, Rescues.CrewRank));
        // A foe's station takes none.
        SpawnStation(w, Nairan, 4000, 1500);
        Down(w, Ranked(w, Klaed, ShipClass.Corvette, 3800, 1500));
        Assert.Equal(carrier.Id, Assert.Single(Pods(w)).Order!.TargetId);
    }

    [Fact]
    public void A_crew_raises_the_next_ship_called_from_the_reserve_only_if_it_was_lower()
    {
        var w = NewWorld();
        var f = w.Factions[Klaed];
        SpawnStation(w, Klaed, 600, 1500);
        // A campaign fleet's reserve: its best frigate an elite, the other a rookie; one crew waiting.
        f.Reserve.AddRange([new ReserveShip(ShipClass.Frigate), new ReserveShip(ShipClass.Frigate)]);
        f.ReserveRanks.Add(ShipClass.Frigate, Veterans.MaxRank);
        f.Crews.Add(ShipClass.Frigate, Rescues.CrewRank);
        Reserves.CallAll(w, Klaed);
        Assert.True(RunUntil(w, () => w.Jumps.Count == 0 && f.Reserve.Count == 0, 10));
        var ships = w.Entities.Where(e => e.Side == Klaed && e.Kind == EntityKind.Ship && !e.Launched).ToList();
        Assert.Equal([Veterans.MaxRank, Rescues.CrewRank], ships.Select(e => e.Rank).OrderDescending());
        Assert.Empty(f.Crews);
    }

    [Fact]
    public void In_a_campaign_crews_waiting_and_pods_flying_go_back_with_the_fleet_s_veterans()
    {
        var attacker = new BattleSide { Side = Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 3, [ShipClass.Scout] = 2 } };
        attacker.Ranks.Add(ShipClass.Frigate, Veterans.MaxRank);
        var w = Battle.CreatePlanetBattle(attacker, new BattleSide { Side = Nairan, Ships = new ShipCounts { [ShipClass.Scout] = 1 } }, PlanetDefense.None);
        var f = w.Factions[Klaed];
        Down(w, w.Entities.First(e => e.Side == Klaed && e.Rank == Veterans.MaxRank));
        var pod = Assert.Single(Pods(w));
        // Two frigates left, the pod no ship of the fleet's.
        Assert.Equal(2, Battle.Survivors(w, Klaed).Of(ShipClass.Frigate));
        Assert.Equal(0, Battle.Survivors(w, Klaed).Of(ShipClass.EscapePod));
        Assert.Equal(1, Veterans.Survivors(w, Klaed).Of(ShipClass.Frigate, Rescues.CrewRank));
        // A crew rescued meanwhile, then one more than there are frigates: never more veterans than ships.
        f.Crews.Add(ShipClass.Frigate, Rescues.CrewRank);
        Assert.Equal(2, Veterans.Survivors(w, Klaed).Of(ShipClass.Frigate, Rescues.CrewRank));
        f.Crews.Add(ShipClass.Frigate, Rescues.CrewRank);
        Assert.Equal(2, Veterans.Survivors(w, Klaed).Of(ShipClass.Frigate));
        // A crew of a class the fleet has none of left goes nowhere.
        f.Crews.Add(ShipClass.Battlecruiser, Rescues.CrewRank);
        Assert.Equal(0, Veterans.Survivors(w, Klaed).Of(ShipClass.Battlecruiser));
        // The pod shot down: its crew is lost.
        f.Crews.Clear();
        Down(w, pod);
        Assert.Equal(0, Veterans.Survivors(w, Klaed).Of(ShipClass.Frigate));
    }

    [Fact]
    public void A_pod_is_no_warship_victory_fleet_cap_experience_statistics()
    {
        // A campaign battle: the attacker left with nothing but a pod is beaten.
        var attacker = new BattleSide { Side = Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 1 } };
        attacker.Ranks.Add(ShipClass.Frigate, Veterans.MaxRank);
        var w = Battle.CreatePlanetBattle(attacker, new BattleSide { Side = Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 1 } },
            PlanetDefense.None);
        var frigate = w.Entities.First(e => e.Side == Klaed && e.Kind == EntityKind.Ship);
        Assert.Null(Battle.Outcome(w, Klaed, Nairan));
        var used = Reserves.Used(w, Klaed);
        Down(w, frigate);
        var pod = Assert.Single(Pods(w));
        Assert.Equal(BattleResult.Defender, Battle.Outcome(w, Klaed, Nairan));
        // It takes no room under the fleet cap, and weighs nothing in the outlook.
        Assert.Equal(used - Reserves.Points(ShipClass.Frigate), Reserves.Used(w, Klaed));
        Assert.Equal(0, Battle.Power(w, Klaed, Nairan));
        // Downing it teaches nothing, and counts as neither a kill nor a loss.
        var hunter = w.Entities.First(e => e.Side == Nairan && e.Kind == EntityKind.Ship);
        var (lost, kills, damage) = (w.Factions[Klaed].Stats.Lost, w.Factions[Nairan].Stats.Kills, w.Factions[Nairan].Stats.Damage);
        AbilitySystem.Hurt(w, pod, 1000, Nairan, by: hunter);
        RemoveDead(w);
        Assert.Empty(Pods(w));
        Assert.Equal(0, hunter.Xp);
        Assert.Equal((lost, kills, damage), (w.Factions[Klaed].Stats.Lost, w.Factions[Nairan].Stats.Kills, w.Factions[Nairan].Stats.Damage));
    }

    [Fact]
    public void A_pod_is_never_built_nor_spawned_and_stays_passive()
    {
        var w = NewWorld();
        w.SandboxTools = true;
        SpawnStation(w, Klaed, 600, 1500);
        w.Factions[Klaed].Credits = 100_000;
        Assert.False(Commands.Apply(w, Klaed, new Command.Spawn(Faction.Klaed, Ids.Of(ShipClass.EscapePod), 900, 900, 0)).Ok);
        Assert.False(Structures.EnqueueShip(w, Klaed, ShipClass.EscapePod).Ok);
        Assert.Empty(Pods(w));
        // Made aggressive with the fleet around it, it would go for what its haven fights.
        var frigate = SpawnShip(w, Klaed, ShipClass.Frigate, 2000, 1500);
        Down(w, Ranked(w, Klaed, ShipClass.Scout, 2400, 1500));
        var pod = Assert.Single(Pods(w));
        Assert.True(Commands.Apply(w, Klaed, new Command.SetStance([pod.Id, frigate.Id], Stance.Aggressive)).Ok);
        Assert.Equal((Stance.Passive, Stance.Aggressive), (pod.Stance, frigate.Stance));
    }

    [Fact]
    public void Fire_turns_to_a_pod_only_with_nothing_better_in_reach()
    {
        var w = NewWorld();
        var corvette = SpawnShip(w, Nairan, ShipClass.Corvette, 2000, 1500);
        var frigate = SpawnShip(w, Klaed, ShipClass.Frigate, 2200, 1500);
        Down(w, Ranked(w, Klaed, ShipClass.Scout, 2150, 1500));
        var pod = Assert.Single(Pods(w));
        pod.Order = null;
        // Flak, made for small craft: the frigate all the same, the pod once it is alone.
        Steps.StepWorld(w);
        Combat.UpdateTargeting(w, 1);
        Assert.Equal(frigate.Id, corvette.TargetId);
        frigate.Hull = 0;
        RemoveDead(w);
        w.Grid.Rebuild(w.Entities);
        Combat.UpdateTargeting(w, 1);
        Assert.Equal(pod.Id, corvette.TargetId);
        // Out of its guns' reach, though within what it would close in on: a pod is not chased.
        (pod.X, pod.Y) = (corvette.X + corvette.Range + 60, corvette.Y);
        w.Grid.Rebuild(w.Entities);
        Combat.UpdateTargeting(w, 1);
        Assert.Null(corvette.TargetId);
    }

    [Fact]
    public void A_pod_s_crew_reaches_whoever_sees_it_and_its_news_its_side_only()
    {
        var w = NewWorld();
        SpawnStation(w, Klaed, 600, 1500);
        SpawnStation(w, Nairan, 4400, 1500);
        SpawnShip(w, Nairan, ShipClass.Frigate, 2700, 1500, Math.PI);
        Steps.StepWorld(w);
        w.Events.Clear();
        Down(w, Ranked(w, Klaed, ShipClass.Battlecruiser, 2400, 1500));
        var pod = Assert.Single(Pods(w));
        foreach (var (viewer, hears) in new[] { (Klaed, true), (Nairan, false) })
        {
            var replica = new World();
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms)) Snapshot.Write(w, viewer, bw, w.Events);
            var bytes = ms.ToArray();
            Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica);
            var seen = replica.Entities.Get(pod.Id)!;
            Assert.True(seen.Pod);
            Assert.Equal(ShipClass.Battlecruiser, seen.Crew);
            Assert.Equal(hears, replica.Events.Any(e => e is CrewNews { Fate: CrewFate.Ejected, Crew: ShipClass.Battlecruiser }));
            using var again = new MemoryStream();
            using (var bw = new BinaryWriter(again)) Snapshot.Write(replica, viewer, bw, replica.Events);
            Assert.Equal(bytes, again.ToArray());
        }
    }

    [Fact]
    public void A_replay_plays_a_pod_and_its_crew_again()
    {
        // A sandbox battle: a bomber of the player's grows elite on an unarmed laboratory, is destroyed, its
        // pod makes for home, and the next bomber called in comes out at rank 2.
        var o = new SkirmishOptions { Seed = 5, Size = MapSize.Small, Credits = 50000, Fog = false, Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] };
        var w = Scenario.CreateSkirmish(o);
        w.SandboxTools = true;
        Assert.True(Replays.Record(w));
        var home = StationOf(w, Klaed)!;
        var (lx, ly) = (home.X + (w.Width / 2 - home.X) * 0.5, w.Height / 2);
        var news = new List<CrewNews>();
        bool downed = false, called = false;
        for (var i = 0; i < 9000; i++)
        {
            Command? c = null;
            if (i == 0) c = new Command.Spawn(Faction.Nairan, "lab", lx, ly, 0);
            else if (i == 1) c = new Command.Spawn(Faction.Klaed, "bomber", lx - 200, ly, 0);
            else if (!downed && w.Entities.FirstOrDefault(e => e.Side == Klaed && e.Rank == Veterans.MaxRank) is { } elite)
            {
                c = new Command.Destroy([elite.Id]);
                downed = true;
            }
            else if (downed && !called && w.Factions[Klaed].Crews.Count > 0)
            {
                c = new Command.EnqueueShip(ShipClass.Bomber, 1);
                called = true;
            }
            else if (called && w.Factions[Klaed].Reserve.Count > 0)
            {
                var (x, y) = Reserves.Around(home.X, home.Y, 150).First(p => Reserves.CanDeploy(w, Klaed, new ReserveShip(ShipClass.Bomber), p.X, p.Y).Ok);
                c = new Command.Deploy(ShipClass.Bomber, null, x, y);
            }
            if (c is not null) Commands.Apply(w, Klaed, c);
            Steps.StepWorld(w);
            news.AddRange(w.Events.OfType<CrewNews>());
            w.Events.Clear();
        }
        Assert.Equal([CrewFate.Ejected, CrewFate.Rescued], news.Select(n => n.Fate));
        Assert.Contains(w.Entities, e => e.Side == Klaed && e.Kind == EntityKind.Ship && e.Cls == ShipClass.Bomber && e.Rank == Rescues.CrewRank);
        var replay = Replays.Of(w, Klaed, "test", 1_700_000_000_000)!;
        using var file = new MemoryStream();
        Replays.Write(file, replay);
        file.Position = 0;
        var player = new ReplayPlayer(Replays.Read(file));
        player.SkipTo(long.MaxValue);
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(w), Replays.Digest(player.World));
    }
}
