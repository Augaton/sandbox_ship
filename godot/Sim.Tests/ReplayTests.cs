// Replays, a feature of this version only: a battle recorded from its options and its commands,
// written to a file and read back, plays again to the very same state, AIs included.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class ReplayTests
{
    static readonly Side Player = Faction.Klaed;

    /// <summary>A small battle of `mode` where every side plays on the AI, the player's too, so that a lot happens.</summary>
    static SkirmishOptions Options(BattleMode mode, int seed) => new()
    {
        Mode = mode, Seed = seed, Size = MapSize.Small, Raid = mode != BattleMode.Assault, AssaultMinutes = 2, ZoneTarget = 60,
        Slots = mode switch
        {
            BattleMode.Assault => [new(Faction.Klaed, Faction.Klaed, Assault.Defenders, Difficulty.Normal), new(Faction.Nairan, Faction.Nairan, Assault.Attackers, Difficulty.Hard)],
            BattleMode.Standard => [new(Faction.Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Faction.Nairan, Faction.Nairan, 0, Difficulty.Normal), new(Faction.Nautolan, Faction.Nautolan, 0, Difficulty.Hard)],
            _ => [new(Faction.Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Faction.Nairan, Faction.Nairan, 0, Difficulty.Hard)],
        },
    };

    static int[] Ships(World w) => [.. w.Entities.Where(e => e.Side == Player && e.Kind == EntityKind.Ship).Select(e => e.Id)];

    /// <summary>What the player does on top of its AI, as its screen would send it between two steps.</summary>
    static void Play(World w)
    {
        Command? c = w.StepCount switch
        {
            0 => new Command.SetAutoAbilities(true),
            60 => new Command.EnqueueShip(ShipClass.Frigate, 2),
            120 => w.Fields.OrderBy(f => Dist(f, StationOf(w, Player)!)).Select(f => new Command.PlaceStructure(BuildableType.Mine, f.X, f.Y)).FirstOrDefault(),
            900 => new Command.Move(Ships(w), w.Width / 2, w.Height / 2, true),
            1500 => w.Entities.FirstOrDefault(e => e.Side == Player && e.Abilities.Count > 0) is { } caster
                ? new Command.UseAbility(caster.Id, caster.Abilities[0].Id, new Aim(caster.X + 200, caster.Y)) : null,
            2400 => new Command.Stop(Ships(w)),
            3000 => w.Entities.FirstOrDefault(e => e.Side != Player && e.Kind == EntityKind.Ship && Vision.IsVisible(w, Player, e)) is { } foe
                ? new Command.Attack(Ships(w), foe.Id) : null,
            _ => null,
        };
        if (c is not null) Commands.Apply(w, Player, c);
    }

    /// <summary>Plays `steps` steps with the player's commands, recording, then the replay of it written and read back.</summary>
    static (World Recorded, Replay Replay) Record(SkirmishOptions o, int steps, Action<World>? play = null, bool sandbox = false)
    {
        var w = Scenario.CreateSkirmish(o);
        w.SandboxTools = sandbox;
        Assert.True(Replays.Record(w));
        for (var i = 0; i < steps; i++)
        {
            (play ?? Play)(w);
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        var replay = Replays.Of(w, Player, "test", 1_700_000_000_000)!;
        using var file = new MemoryStream();
        Replays.Write(file, replay);
        file.Position = 0;
        return (w, Replays.Read(file));
    }

    [Theory]
    [InlineData(BattleMode.Standard, 7)]
    [InlineData(BattleMode.Standard, 42)]
    [InlineData(BattleMode.Survival, 3)]
    [InlineData(BattleMode.Zones, 11)]
    [InlineData(BattleMode.Assault, 5)]
    [InlineData(BattleMode.Regicide, 9)]
    public void A_battle_played_again_from_its_file_ends_exactly_as_recorded(BattleMode mode, int seed)
    {
        var (recorded, replay) = Record(Options(mode, seed), 4800);
        Assert.NotEmpty(replay.Commands);
        var player = new ReplayPlayer(replay);
        while (!player.Over) player.Step();
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(recorded), Replays.Digest(player.World));
        Assert.Equal(recorded.Entities.Count, player.World.Entities.Count);
        Assert.Equal(recorded.Winner, player.World.Winner);
    }

    [Fact]
    public void The_sandbox_s_tools_are_played_again_too()
    {
        var o = new SkirmishOptions { Seed = 21, Size = MapSize.Small, Credits = 50000, Fog = false, Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] };
        void Play(World w)
        {
            Command? c = w.StepCount switch
            {
                0 => new Command.Spawn(Faction.Nairan, "dreadnought", 1500, 1500, 0),
                10 => new Command.Spawn(Faction.Klaed, "battlecruiser", 1700, 1500, Math.PI),
                20 => new Command.SetAI(Faction.Nairan, Difficulty.Hard),
                400 => new Command.GrantCredits(5000),
                900 => new Command.Destroy([.. w.Entities.Where(e => e.Side == Faction.Nairan && e.Kind == EntityKind.Ship).Take(1).Select(e => e.Id)]),
                _ => null,
            };
            if (c is not null) Commands.Apply(w, Player, c);
        }
        var (recorded, replay) = Record(o, 1800, Play, sandbox: true);
        Assert.True(replay.SandboxTools);
        var player = new ReplayPlayer(replay);
        player.SkipTo(long.MaxValue);
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(recorded), Replays.Digest(player.World));
    }

    /// <summary>A replay's bytes as format 5 wrote them, given how many its commands take, count included: without the free port, the options' last byte.</summary>
    static byte[] Format5(byte[] bytes, int commands)
    {
        var old = bytes[..^(commands + 1)].Concat(bytes[^commands..]).ToArray();
        BitConverter.GetBytes(5).CopyTo(old, 4);
        return old;
    }

    [Fact]
    public void A_replay_from_before_the_free_port_reads_without_any()
    {
        var o = Options(BattleMode.Standard, 3);
        o.FreePort = true;
        var w = Scenario.CreateSkirmish(o);
        Assert.True(Replays.Record(w));
        using var file = new MemoryStream();
        Replays.Write(file, Replays.Of(w, Player, "test", 1)!);
        Assert.True(Replays.Read(new MemoryStream(file.ToArray())).Options.FreePort);
        // No command: their count alone, four bytes.
        var old = Replays.Read(new MemoryStream(Format5(file.ToArray(), 4)));
        Assert.False(old.Options.FreePort);
        Assert.Equal((3, 0), (old.Options.Seed, old.CommandCount));
    }

    /// <summary>
    /// A replay's bytes as format 4 wrote them: without whether it was played as the sandbox, right
    /// after its tools; the free port's byte (format 6) is the caller's to drop.
    /// </summary>
    static byte[] Format4(byte[] bytes)
    {
        // Magic, format, commands' version, the version "test", when, length, digest, player, winner, tools.
        var mode = 4 + 4 + 4 + 1 + "test".Length + 8 + 8 + 4 + 4 + 4 + 1;
        var old = bytes[..mode].Concat(bytes[(mode + 1)..]).ToArray();
        BitConverter.GetBytes(4).CopyTo(old, 4);
        return old;
    }

    [Fact]
    public void A_replay_says_whether_it_was_played_as_the_sandbox_even_one_written_before_it_said_so()
    {
        // Every battle played alone has the sandbox's tools: what the replay was played as is said apart.
        var skirmish = Options(BattleMode.Standard, 3);
        var sandbox = new SkirmishOptions { Seed = 3, Size = MapSize.Small, Credits = 50000, Fog = false, Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] };
        var survival = new SkirmishOptions { Mode = BattleMode.Survival, Seed = 3, Size = MapSize.Small, Slots = [new(Faction.Klaed, Faction.Klaed, 1)] };
        foreach (var (o, played) in new[] { (skirmish, false), (sandbox, true), (survival, false) })
        {
            var w = Scenario.CreateSkirmish(o);
            w.SandboxTools = true;
            Assert.True(Replays.Record(w));
            Steps.StepWorld(w);
            using var file = new MemoryStream();
            Replays.Write(file, Replays.Of(w, Player, "test", 1, played)!);
            var bytes = file.ToArray();
            var back = Replays.Read(new MemoryStream(bytes));
            Assert.True(back.SandboxTools);
            Assert.Equal(played, back.Sandbox);
            // Format 4 wrote the tools alone: the sandbox is the battle whose seats were all off the AI.
            var read = Replays.Read(new MemoryStream(Format4(Format5(bytes, 4))));
            Assert.Equal(played, read.Sandbox);
            Assert.Equal(back.CommandCount, read.CommandCount);
        }
    }

    [Fact]
    public void Orders_given_while_paused_replay_at_the_same_step()
    {
        // A pause runs no step, so several orders can land on one StepCount (active pause). They are
        // logged there and the replay applies them at that step, to the very same state.
        void Play(World w)
        {
            if (w.StepCount != 600) return;
            var ships = Ships(w);
            if (ships.Length == 0) return;
            Commands.Apply(w, Player, new Command.Move(ships, w.Width / 2, w.Height / 2, true));
            Commands.Apply(w, Player, new Command.SetStance(ships, Stance.Defensive));
            Commands.Apply(w, Player, new Command.Move([ships[0]], w.Width / 3, w.Height / 3, true));
        }
        var (recorded, replay) = Record(Options(BattleMode.Standard, 7), 2400, Play);
        Assert.True(replay.Commands.Count(c => c.Step == 600) >= 3);
        var player = new ReplayPlayer(replay);
        player.SkipTo(long.MaxValue);
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(recorded), Replays.Digest(player.World));
    }

    [Fact]
    public void A_replay_that_no_longer_plays_the_same_says_so()
    {
        var (_, replay) = Record(Options(BattleMode.Standard, 7), 2400);
        // A command left out, as a change of rules would lose one: the end is no longer the one recorded.
        var altered = new Replay
        {
            Options = replay.Options, Player = replay.Player, Length = replay.Length, Digest = replay.Digest,
            Commands = [.. replay.Commands.Where(c => c.Command is not Command.EnqueueShip)],
        };
        var player = new ReplayPlayer(altered);
        player.SkipTo(long.MaxValue);
        Assert.False(player.Faithful);
    }

    [Fact]
    public void Its_header_tells_what_the_list_shows_without_reading_the_commands()
    {
        var (recorded, replay) = Record(Options(BattleMode.Zones, 11), 600);
        using var file = new MemoryStream();
        Replays.Write(file, replay);
        file.Position = 0;
        var header = Replays.Read(file, headerOnly: true);
        Assert.Empty(header.Commands);
        Assert.Equal(replay.Commands.Count, header.CommandCount);
        Assert.Equal((600L, "test", BattleMode.Zones, 11, 60), (header.Length, header.Version, header.Options.Mode, header.Options.Seed, header.Options.ZoneTarget));
        Assert.Equal(recorded.Origin!.Slots, header.Options.Slots);
        Assert.Equal(10, header.Seconds, 6);
    }

    [Fact]
    public void A_survival_replay_keeps_its_waves_strength_and_a_format_3_file_has_the_usual_ones()
    {
        byte[] Bytes(int strength)
        {
            var o = Options(BattleMode.Survival, 5);
            o.WaveStrength = strength;
            var (_, replay) = Record(o, 30);
            using var file = new MemoryStream();
            Replays.Write(file, replay);
            return file.ToArray();
        }
        var fierce = Bytes(140);
        Assert.Equal(140, Replays.Read(new MemoryStream(fierce)).Options.WaveStrength);
        // The same battle at the usual strength differs only by it, the options' last field but the
        // free port's byte (format 6): without them and under format 3, the file is one of that
        // version, whose waves were the usual.
        var usual = Bytes(100);
        var at = Enumerable.Range(0, usual.Length).First(i => usual[i] != fierce[i]);
        var format3 = Format4(usual[..at].Concat(usual[(at + 5)..]).ToArray());
        BitConverter.GetBytes(3).CopyTo(format3, 4);
        var old = Replays.Read(new MemoryStream(format3));
        Assert.Equal((100, BattleMode.Survival, 5), (old.Options.WaveStrength, old.Options.Mode, old.Options.Seed));
        Assert.Equal(Replays.Read(new MemoryStream(usual)).Commands.Count, old.Commands.Count);
    }

    [Fact]
    public void Only_a_world_made_from_options_is_recorded_and_a_stranger_file_is_refused()
    {
        Assert.False(Replays.Record(CreateWorld(2000, 2000)));
        Assert.Throws<InvalidDataException>(() => Replays.Read(new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12])));
        var (_, replay) = Record(Options(BattleMode.Standard, 7), 60);
        using var file = new MemoryStream();
        Replays.Write(file, replay);
        var bytes = file.ToArray();
        // Another layout of the file: the format's version, right after the four first bytes.
        bytes[4]++;
        Assert.Throws<InvalidDataException>(() => Replays.Read(new MemoryStream(bytes)));
    }

    [Fact]
    public void A_forged_list_of_ids_is_kept_short_and_plays_again_the_same()
    {
        var foreign = 0;
        var (recorded, replay) = Record(Options(BattleMode.Standard, 7), 1200, w =>
        {
            if (w.StepCount != 600) return;
            var own = Ships(w);
            foreign = w.Entities.First(e => e.Side != Player).Id;
            int[] flood = [.. Enumerable.Repeat(own, 5000).SelectMany(ids => ids), 999_999, 999_998];
            Assert.True(Commands.Apply(w, Player, new Command.Move(flood, w.Width / 2, w.Height / 2)).Ok);
            Assert.False(Commands.Apply(w, Player, new Command.Stop([.. flood, foreign, foreign])).Ok);
            Commands.Apply(w, Player, new Command.UpgradeStructures([StationOf(w, Player)!.Id, StationOf(w, Player)!.Id, foreign]));
        });
        Assert.Collection(replay.Commands,
            c => Assert.Equal(((Command.Move)c.Command).Ships.Distinct(), ((Command.Move)c.Command).Ships),
            c => Assert.Equal([foreign], ((Command.Stop)c.Command).Ships),
            c => Assert.Single(((Command.UpgradeStructures)c.Command).Structures));
        Assert.True(((Command.Move)replay.Commands[0].Command).Ships.Length < 100);
        var player = new ReplayPlayer(replay);
        while (!player.Over) player.Step();
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(recorded), Replays.Digest(player.World));
    }

    [Fact]
    public void A_sandbox_tool_refused_outside_the_sandbox_is_not_kept()
    {
        var w = Scenario.CreateSkirmish(Options(BattleMode.Standard, 7));
        Replays.Record(w);
        Assert.False(Commands.Apply(w, Player, new Command.Spawn(Faction.Klaed, new string('x', 4000), 0, 0, 0)).Ok);
        Assert.False(Commands.Apply(w, Player, new Command.Destroy(new int[60000])).Ok);
        Assert.Empty(w.Log!.Commands);
    }
}
