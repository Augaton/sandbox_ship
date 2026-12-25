// Shelling a spot, an order of this version only (Command.Bombard): a ship whose guns reach a spot
// (the artillery's, ShipDef.AreaRange) shells it, seen or not, from within that reach; each shell
// lands off the spot by more the further it was fired from, and bursts on every foe about it. The
// AI shells the defenses it knows but no longer sees; the order travels on the wire and in replays.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class BombardTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static World NewWorld(bool fog = false)
    {
        var w = CreateWorld(6000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        w.Fog = fog;
        return w;
    }

    /// <summary>A ship that fires at nothing on its own: there only to be hit.</summary>
    static Entity Passive(Entity e)
    {
        e.Stance = Stance.Passive;
        return e;
    }

    static double Health(Entity e) => e.Hull + e.Shield;

    /// <summary>Steps until a shell bursts, `seconds` at most; the burst and the events of its step.</summary>
    static (Strike? Burst, List<SimEvent> Events) UntilBurst(World w, double seconds = 10)
    {
        for (var t = 0.0; t < seconds; t += Steps.Step)
        {
            w.Events.Clear();
            Steps.StepWorld(w);
            if (w.Events.OfType<StrikeLanded>().FirstOrDefault(s => s.Strike.Kind == StrikeKind.Shell) is { } landed) return (landed.Strike, [.. w.Events]);
        }
        return (null, []);
    }

    [Fact]
    public void Only_the_artillery_shells_spots_from_1300_further_than_its_gun()
    {
        Assert.Equal([ShipClass.Artillery], Ships.All.Where(c => Ships.Defs[c].AreaRange > 0));
        Assert.Equal(1300, Ships.Defs[ShipClass.Artillery].AreaRange);
        Assert.Equal(950, Weapons.MaxRange(Ships.Defs[ShipClass.Artillery].Weapons));
    }

    [Fact]
    public void A_shell_lands_off_its_spot_by_more_the_further_it_was_fired_from_and_alike_for_a_seed()
    {
        double[] Offsets(World w, double d) => [.. Enumerable.Range(0, 4000).Select(_ => Combat.Impact(w, 0, 0, d, 0)).Select(p => Hypot(p.X - d, p.Y))];
        var w = CreateWorld(100, 100, seed: 7);
        var (near, gun, far) = (Offsets(w, 0), Offsets(w, 950), Offsets(w, 1300));
        // Point-blank, on the spot.
        Assert.All(near, o => Assert.Equal(0, o));
        foreach (var (offsets, d) in new[] { (gun, 950.0), (far, 1300.0) })
        {
            // Within 15.5 % of the distance (147 from the gun's reach, 200 from the area reach), alike over the disc: two thirds of it on average.
            var r = Combat.ShellSpread * d;
            Assert.All(offsets, o => Assert.True(o <= r + 1e-9, $"{o} > {r}"));
            Expect.Greater(offsets.Max(), r * 0.99);
            Expect.Close(2.0 / 3, offsets.Average() / r, 1);
        }
        Expect.Close(147.25, Combat.ShellSpread * 950);
        Expect.Close(201.5, Combat.ShellSpread * 1300);
        Expect.Greater(far.Average(), gun.Average() * 1.3);
        // The world's generator: the same seed, the same shells.
        var again = CreateWorld(100, 100, seed: 7);
        Offsets(again, 0);
        Assert.Equal(gun, Offsets(again, 950));
    }

    [Fact]
    public void A_burst_hurts_every_foe_in_its_blast_by_its_size_and_spares_its_side_and_its_allies()
    {
        var w = CreateWorld(6000, 4000);
        var ally = new Side(4);
        AddSide(w, Klaed, Faction.Klaed, 0, team: 1);
        AddSide(w, ally, Faction.Nautolan, 0, team: 1);
        AddFaction(w, Faction.Nairan, 0);
        // A gun 120 from the spot: its shells land within 19 of it, the blast reaches 70 from there.
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 2880, 2000);
        var lab = SpawnStructure(w, Nairan, BuildableType.Lab, 3000, 2045);
        var foe = Passive(SpawnShip(w, Nairan, ShipClass.Artillery, 3045, 1985));
        var own = Passive(SpawnShip(w, Klaed, ShipClass.Artillery, 2955, 1985));
        var friend = Passive(SpawnShip(w, ally, ShipClass.Artillery, 3000, 1950));
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], 3000, 2000)).Ok);
        gun.Weapons[0].Cooldown = 0;
        var (labWas, foeWas, ownWas, friendWas) = (Health(lab), Health(foe), Health(own), Health(friend));
        var (burst, _) = UntilBurst(w, 2);
        Assert.NotNull(burst);
        Expect.Less(Hypot(burst.X - 3000, burst.Y - 2000), Combat.ShellSpread * 120 + 1e-9);
        Assert.Equal(Combat.ShellBlast, burst.Radius);
        // 240 damage, Kla'ed weapons and their trait; ×1.5 on a building, ×0.5 on a medium ship. A step of shield
        // coming back after it is all the room left.
        var hit = 240 * Factions.Trait(Faction.Klaed).Damage;
        Assert.InRange(labWas - Health(lab), hit * 1.5 - 0.5, hit * 1.5);
        Assert.InRange(foeWas - Health(foe), hit * 0.5 - 0.5, hit * 0.5);
        Assert.Equal(ownWas, Health(own));
        Assert.Equal(friendWas, Health(friend));
        // Its gun learns from it, as from any shot.
        Expect.Greater(gun.Xp, 0);
        Assert.Equal(gun.Id, lab.ShooterId);
    }

    [Fact]
    public void It_shells_blind_into_the_fog_and_its_side_sees_the_burst_but_not_what_it_hits()
    {
        var w = NewWorld(fog: true);
        AddFaction(w, Faction.Nautolan, 0);
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 1500, 2000);
        // 900 away, out of its sight of 800.
        var lab = SpawnStructure(w, Nairan, BuildableType.Lab, 2400, 2000);
        var far = Passive(SpawnShip(w, Nautolan, ShipClass.Scout, 5800, 200));
        Steps.StepWorld(w);
        Assert.False(Vision.IsVisible(w, Klaed, lab));
        // Not to be attacked unseen, but to be shelled.
        Assert.False(Commands.Apply(w, Klaed, new Command.Attack([gun.Id], lab.Id)).Ok);
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], lab.X, lab.Y)).Ok);
        gun.Weapons[0].Cooldown = 0;
        var was = Health(lab);
        Strike? burst = null;
        List<SimEvent> events = [];
        for (var shells = 0; shells < 10 && Health(lab) == was; shells++) (burst, events) = UntilBurst(w);
        Assert.NotNull(burst);
        Expect.Less(Health(lab), was);
        Assert.False(Vision.IsVisible(w, Klaed, lab));
        // Its side sees the burst in the fog, its gun's order, and nothing of the lab; the lab's side sees
        // the burst; a side that sees nothing there sees nothing of it.
        foreach (var (viewer, hears) in new[] { (Klaed, true), (Nairan, true), (Nautolan, false) })
        {
            var replica = new World();
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms)) Snapshot.Write(w, viewer, bw, events);
            Snapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica);
            Assert.Equal(hears, replica.Events.Any(e => e is StrikeLanded { Strike.Kind: StrikeKind.Shell }));
            if (viewer != Klaed) continue;
            Assert.Null(replica.Entities.Get(lab.Id));
            Assert.DoesNotContain(replica.Events, e => e is Hit);
            Assert.Equal(OrderType.Bombard, replica.Entities.Get(gun.Id)!.Order?.Type);
            Assert.Equal((lab.X, lab.Y), (replica.Entities.Get(gun.Id)!.Order!.X, replica.Entities.Get(gun.Id)!.Order!.Y));
        }
        Assert.True(w.Entities.Has(far.Id));
    }

    [Fact]
    public void Out_of_reach_it_comes_within_its_area_reach_then_holds_and_shells_from_there()
    {
        var w = NewWorld();
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 500, 2000);
        var spot = new Point(2500, 2000);
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], spot.X, spot.Y)).Ok);
        var shells = new List<double>();
        var seen = new HashSet<int>();
        for (var t = 0.0; t < 40; t += Steps.Step)
        {
            Steps.StepWorld(w);
            foreach (var p in w.Projectiles)
            {
                if (p.Blast > 0 && seen.Add(p.Id)) shells.Add(Dist(gun, spot));
            }
        }
        // It closed in to 1 300, no nearer than its room for stopping, and stopped there.
        var d = Dist(gun, spot);
        Assert.InRange(d, 1300 - 30, 1300);
        Expect.Less(gun.Speed, 1);
        Assert.Equal(OrderType.Bombard, gun.Order?.Type);
        // Shells from within its reach only, one a reload once there.
        Assert.InRange(shells.Count, 2, 6);
        Assert.All(shells, at => Assert.True(at <= 1300, $"{at}"));
    }

    [Fact]
    public void It_lasts_until_another_order_picks_no_target_meanwhile_and_queues_with_shift()
    {
        var w = NewWorld();
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 500, 2000);
        // A lab in sight and in reach of its gun: a target it would take, were it not shelling a spot.
        var lab = SpawnStructure(w, Nairan, BuildableType.Lab, 1300, 2000);
        // Shots fired over `seconds`: at the spot, and at the lab.
        (int Spot, int Lab) Shots(double seconds)
        {
            var (spot, atLab, seen) = (0, 0, new HashSet<int>());
            for (var t = 0.0; t < seconds; t += Steps.Step)
            {
                Steps.StepWorld(w);
                foreach (var p in w.Projectiles)
                {
                    if (p.From != gun.Id || !seen.Add(p.Id)) continue;
                    if (p.Blast > 0) spot++;
                    else if (p.TargetId == lab.Id) atLab++;
                }
            }
            return (spot, atLab);
        }
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], 1500, 3000)).Ok);
        gun.Weapons[0].Cooldown = 0;
        var (spot, atLab) = Shots(15);
        Assert.Equal(OrderType.Bombard, gun.Order?.Type);
        Assert.Null(gun.TargetId);
        Expect.Greater(spot, 1);
        Assert.Equal(0, atLab);
        // Stopped: no more shells at the spot, the lab is its target again.
        Assert.True(Commands.Apply(w, Klaed, new Command.Stop([gun.Id])).Ok);
        Assert.Null(gun.Order);
        (spot, atLab) = Shots(15);
        Assert.Equal(lab.Id, gun.TargetId);
        Assert.Equal(0, spot);
        Expect.Greater(atLab, 1);
        // A move ends it as well; with Shift, it waits for the move to be done.
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], 1500, 3000)).Ok);
        Assert.True(Commands.Apply(w, Klaed, new Command.Move([gun.Id], 400, 2000)).Ok);
        Assert.Equal(OrderType.Move, gun.Order?.Type);
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], 1500, 3000, Queued: true)).Ok);
        Assert.Equal(OrderType.Move, gun.Order?.Type);
        Assert.Equal([OrderType.Bombard], gun.Queue!.Select(o => o.Type));
        for (var t = 0; t < 30 * 60 && gun.Order?.Type == OrderType.Move; t++) Steps.StepWorld(w);
        Assert.Equal(OrderType.Bombard, gun.Order?.Type);
        Expect.Less(Hypot(gun.X - 400, gun.Y - 2000), 40);
    }

    [Fact]
    public void Only_the_issuer_s_ships_that_shell_spots_take_it()
    {
        var w = NewWorld();
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 500, 2000);
        var frigate = SpawnShip(w, Klaed, ShipClass.Frigate, 600, 2200);
        var theirs = SpawnShip(w, Nairan, ShipClass.Artillery, 5000, 2000);
        var refused = Commands.Apply(w, Klaed, new Command.Bombard([frigate.Id], 1500, 2000));
        Assert.False(refused.Ok);
        Assert.Equal("Aucun vaisseau de la sélection ne bombarde de zone", refused.Reason);
        Assert.Null(frigate.Order);
        Assert.False(Commands.Apply(w, Klaed, new Command.Bombard([theirs.Id], 1500, 2000)).Ok);
        Assert.False(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], double.NaN, 2000)).Ok);
        Assert.Null(theirs.Order);
        Assert.Null(gun.Order);
        // A mixed selection: the gun takes it, the frigate goes on as it was.
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([frigate.Id, gun.Id], 1500, 2000)).Ok);
        Assert.Equal(OrderType.Bombard, gun.Order?.Type);
        Assert.Null(frigate.Order);
        // Off the map, the spot is brought back on it.
        Assert.True(Commands.Apply(w, Klaed, new Command.Bombard([gun.Id], -500, 1e7)).Ok);
        Assert.Equal((0.0, w.Height), (gun.Order!.X, gun.Order.Y));
    }

    [Fact]
    public void The_ai_shells_blind_a_defense_it_knows_but_no_longer_sees_and_fires_as_ever_at_one_in_sight()
    {
        Side player = Lobby.SideOf(0), bot = Lobby.SideOf(1);
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Slots = [new(player, Faction.Klaed), new(bot, Faction.Klaed, 0, Difficulty.Normal)], Seed = 7 });
        Assert.True(w.Fog);
        var f = w.Factions[bot];
        f.AI!.WaveValue = 1e9;
        var home = StationOf(w, bot)!;
        var enemy = StationOf(w, player)!;
        var platform = w.Entities.Where(e => e.Side == player && e.Type == "platform").MinBy(e => Dist(e, home))!;
        // Seen once, out of sight now: remembered where it stood.
        if (!w.Seen.TryGetValue(bot, out var seen)) w.Seen[bot] = seen = [];
        seen.Add(platform.Id);
        // A siege gun of a wave, 1 000 from it on its way: within its area reach, out of its sight of 800.
        var b = Math.Atan2(home.Y - platform.Y, home.X - platform.X);
        var gun = SpawnShip(w, bot, ShipClass.Artillery, platform.X + Math.Cos(b) * 1000, platform.Y + Math.Sin(b) * 1000, b + Math.PI);
        gun.Stance = Stance.Aggressive;
        Movement.IssueMove(w, [gun.Id], enemy.X, enemy.Y, true);
        Steps.Run(w, 5, 1.0 / 30);
        Assert.False(Vision.IsVisible(w, bot, platform));
        Assert.Equal(OrderType.Bombard, gun.Order?.Type);
        Assert.Equal((platform.X, platform.Y), (gun.Order!.X, gun.Order.Y));
        var was = Health(platform);
        for (var t = 0; t < 90 && w.Entities.Has(platform.Id) && Health(platform) >= was; t++) Steps.Run(w, 1, 1.0 / 30);
        Assert.True(!w.Entities.Has(platform.Id) || Health(platform) < was);
        // In sight again (a scout of its own beside it): no longer blind, it takes its spot and fires as ever.
        if (!w.Entities.Has(platform.Id)) return;
        Passive(SpawnShip(w, bot, ShipClass.Scout, platform.X + Math.Cos(b) * 900 - Math.Sin(b) * 80, platform.Y + Math.Sin(b) * 900 + Math.Cos(b) * 80));
        Steps.Run(w, 5, 1.0 / 30);
        Assert.True(Vision.IsVisible(w, bot, platform));
        Assert.NotEqual(OrderType.Bombard, gun.Order?.Type);
    }

    [Fact]
    public void It_goes_on_the_wire_field_for_field()
    {
        var c = new Command.Bombard([3, 70000], 1234.5, -0.25, true);
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms)) Commands.Write(bw, c);
        var back = Assert.IsType<Command.Bombard>(Commands.ReadCommand(new BinaryReader(new MemoryStream(ms.ToArray()))));
        Assert.Equal(c.Ships, back.Ships);
        Assert.Equal((c.X, c.Y, c.Queued), (back.X, back.Y, back.Queued));
    }

    [Fact]
    public void A_replay_plays_a_bombardment_again()
    {
        var o = new SkirmishOptions { Seed = 5, Size = MapSize.Small, Credits = 50000, Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] };
        var w = Scenario.CreateSkirmish(o);
        w.SandboxTools = true;
        Assert.True(Replays.Record(w));
        var home = StationOf(w, Klaed)!;
        var (lx, ly) = (home.X + (w.Width / 2 - home.X) * 0.6, w.Height / 2);
        var bursts = 0;
        for (var i = 0; i < 40 * 60; i++)
        {
            Command? c = i switch
            {
                0 => new Command.Spawn(Faction.Nairan, "lab", lx, ly, 0),
                1 => new Command.Spawn(Faction.Klaed, "artillery", lx - 1500, ly, 0),
                2 => new Command.Bombard([.. w.Entities.Where(e => e.Side == Klaed && e.Kind == EntityKind.Ship && e.Cls == ShipClass.Artillery).Select(e => e.Id)], lx, ly),
                _ => null,
            };
            if (c is not null) Assert.True(Commands.Apply(w, Klaed, c).Ok);
            Steps.StepWorld(w);
            bursts += w.Events.Count(e => e is StrikeLanded { Strike.Kind: StrikeKind.Shell });
            w.Events.Clear();
        }
        Expect.Greater(bursts, 2);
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
