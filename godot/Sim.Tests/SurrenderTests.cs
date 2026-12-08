// Giving up a battle (Command.Surrender, a feature of this version only): the issuer's side loses all it has
// and the mode names the winner; its allies fight on. Only its own side, once, in a battle that is not decided,
// not in a campaign battle. Played again from its replay, it comes to the same state.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class SurrenderTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static World Make(BattleMode mode, params (Side Side, Faction Race, int Team)[] seats) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        Mode = mode, Seed = 9, Size = MapSize.Small, AssaultMinutes = 15, ZoneTarget = 60, Raid = mode == BattleMode.ColossusHunt,
        Slots = [.. seats.Select(s => new Slot(s.Side, s.Race, s.Team))],
    });

    static int Count(World w, Side side) => w.Entities.Count(e => e.Side == side);

    /// <summary>`side` gives up: the command, then a few steps for the dead to go and the mode to judge.</summary>
    static Result GiveUp(World w, Side side)
    {
        var r = Commands.Apply(w, side, new Command.Surrender());
        Steps.Run(w, 1);
        return r;
    }

    [Theory]
    [InlineData(BattleMode.Standard)]
    [InlineData(BattleMode.Zones)]
    [InlineData(BattleMode.Regicide)]
    [InlineData(BattleMode.ColossusHunt)]
    [InlineData(BattleMode.Attrition)]
    public void In_a_duel_the_other_side_wins(BattleMode mode)
    {
        var w = Make(mode, (Klaed, Faction.Klaed, 0), (Nairan, Faction.Nairan, 0));
        Steps.Run(w, 2);
        Assert.Null(w.Winner);
        Assert.True(GiveUp(w, Nairan).Ok);
        Assert.Equal(Klaed, w.Winner);
        Assert.Equal(0, Count(w, Nairan));
        Assert.Contains(w.Events, e => e is Victory v && v.Side == Klaed);
        // Nobody killed anything: no kill, no bounty.
        Assert.Equal(0, w.Factions[Klaed].Stats.Kills);
        Assert.Equal(0, w.Factions[Klaed].Bounties);
    }

    [Fact]
    public void In_an_assault_either_camp_may_give_up()
    {
        var teams = new[] { (Klaed, Faction.Klaed, Assault.Defenders), (Nairan, Faction.Nairan, Assault.Attackers) };
        var attackers = Make(BattleMode.Assault, teams);
        Assert.True(GiveUp(attackers, Nairan).Ok);
        Assert.Equal(Klaed, attackers.Winner);
        var defenders = Make(BattleMode.Assault, teams);
        Assert.True(GiveUp(defenders, Klaed).Ok);
        Assert.Equal(Nairan, defenders.Winner);
    }

    [Fact]
    public void In_a_convoy_the_escort_giving_up_loses_the_transport_and_the_defense_giving_up_lets_it_through()
    {
        var teams = new[] { (Klaed, Faction.Klaed, Convoys.Defenders), (Nairan, Faction.Nairan, Convoys.Escorts) };
        var escort = Make(BattleMode.Convoy, teams);
        Assert.True(GiveUp(escort, Nairan).Ok);
        Assert.Equal(Klaed, escort.Winner);
        var defense = Make(BattleMode.Convoy, teams);
        Assert.True(GiveUp(defense, Klaed).Ok);
        Assert.Equal(Nairan, defense.Winner);
    }

    [Fact]
    public void In_a_survival_game_the_Errants_win_once_every_seat_has_given_up()
    {
        var w = Make(BattleMode.Survival, (Klaed, Faction.Klaed, 1), (Nairan, Faction.Nairan, 1));
        Steps.Run(w, 2);
        Assert.True(GiveUp(w, Nairan).Ok);
        Assert.Null(w.Winner);
        Assert.NotEqual(0, Count(w, Klaed));
        Assert.True(GiveUp(w, Klaed).Ok);
        Assert.Equal(Faction.Errant, w.Winner);
    }

    [Fact]
    public void In_a_regicide_the_flagship_goes_with_the_side_and_its_allies_play_on()
    {
        var w = Make(BattleMode.Regicide, (Klaed, Faction.Klaed, 1), (Nairan, Faction.Nairan, 1), (Nautolan, Faction.Nautolan, 2));
        Assert.True(GiveUp(w, Nairan).Ok);
        Assert.Null(w.Winner);
        Assert.Equal([Klaed, Nautolan], w.Mode.Flagships.Keys.OrderBy(s => s.Id));
        Assert.True(GiveUp(w, Nautolan).Ok);
        Assert.Equal(Klaed, w.Winner);
    }

    [Fact]
    public void Only_the_side_that_gives_up_goes_and_the_battle_goes_on_while_two_camps_stand()
    {
        var w = Make(BattleMode.Standard, (Klaed, Faction.Klaed, 1), (Nairan, Faction.Nairan, 1), (Nautolan, Faction.Nautolan, 2));
        var ally = Count(w, Nairan);
        Assert.True(GiveUp(w, Klaed).Ok);
        Assert.Equal((0, ally), (Count(w, Klaed), Count(w, Nairan)));
        Assert.Null(w.Winner);
        Assert.True(GiveUp(w, Nautolan).Ok);
        Assert.Equal(Nairan, w.Winner);
        // Three free sides: the last one standing wins.
        var free = Make(BattleMode.Standard, (Klaed, Faction.Klaed, 0), (Nairan, Faction.Nairan, 0), (Nautolan, Faction.Nautolan, 0));
        Assert.True(GiveUp(free, Nairan).Ok);
        Assert.Null(free.Winner);
        Assert.True(GiveUp(free, Klaed).Ok);
        Assert.Equal(Nautolan, free.Winner);
    }

    [Fact]
    public void The_reserve_and_ships_in_hyperspace_go_too()
    {
        var w = Make(BattleMode.Standard, (Klaed, Faction.Klaed, 0), (Nairan, Faction.Nairan, 0));
        w.Factions[Nairan].Reserve.Add(new ReserveShip(ShipClass.Leviathan, null));
        w.Jumps.Add(new Jump { Side = Nairan });
        Assert.True(GiveUp(w, Nairan).Ok);
        Assert.Empty(w.Factions[Nairan].Reserve);
        Assert.Empty(w.Jumps);
        Assert.Equal(Klaed, w.Winner);
    }

    [Fact]
    public void It_is_refused_once_decided_twice_for_a_side_with_nothing_left_for_strangers_and_in_a_campaign_battle()
    {
        var w = Make(BattleMode.Standard, (Klaed, Faction.Klaed, 0), (Nairan, Faction.Nairan, 0), (Nautolan, Faction.Nautolan, 0));
        // Twice in one step: the second finds the side already gone, and is not kept in the log.
        Replays.Record(w);
        Assert.True(Commands.Apply(w, Nairan, new Command.Surrender()).Ok);
        Assert.False(Commands.Apply(w, Nairan, new Command.Surrender()).Ok);
        Assert.Single(w.Log!.Commands);
        Steps.Run(w, 1);
        Assert.Equal("Ton camp n'a plus rien", Commands.Apply(w, Nairan, new Command.Surrender()).Reason);
        // The Errants' side and sides that are not in the battle have none to give up.
        Assert.False(Commands.Apply(w, Faction.Errant, new Command.Surrender()).Ok);
        Assert.False(Commands.Apply(w, new Side(9), new Command.Surrender()).Ok);
        Assert.Equal((Klaed, Nautolan), (StationOf(w, Klaed)?.Side, StationOf(w, Nautolan)?.Side));
        // Decided: nothing more.
        Assert.True(GiveUp(w, Klaed).Ok);
        Assert.Equal(Nautolan, w.Winner);
        Assert.Equal("La bataille est décidée", Commands.Apply(w, Nautolan, new Command.Surrender()).Reason);
        Assert.NotEqual(0, Count(w, Nautolan));
        // A campaign battle has the retreat, not this.
        var campaign = Battle.CreatePlanetBattle(
            new BattleSide { Side = Klaed, Ships = new() { [ShipClass.Frigate] = 2 } }, new BattleSide { Side = Nairan, Ships = new() { [ShipClass.Frigate] = 2 } },
            PlanetDefense.None with { Station = 1 });
        Assert.Null(campaign.Origin);
        Assert.False(Commands.Apply(campaign, Nairan, new Command.Surrender()).Ok);
        Assert.NotEqual(0, Count(campaign, Nairan));
    }

    /// <summary>Every seat on the AI, the player's too: a lot happens before and after the player gives up.</summary>
    static SkirmishOptions Busy(BattleMode mode) => new()
    {
        Mode = mode, Seed = 4, Size = MapSize.Small, AssaultMinutes = 2, ZoneTarget = 60,
        Slots = [new(Klaed, Faction.Klaed, mode == BattleMode.Assault ? Assault.Defenders : 0, Difficulty.Normal), new(Nairan, Faction.Nairan, mode == BattleMode.Assault ? Assault.Attackers : 0, Difficulty.Hard)],
    };

    static (World World, Replay Replay) Played(SkirmishOptions o, long surrenderAt, int steps)
    {
        var w = Scenario.CreateSkirmish(o);
        Assert.True(Replays.Record(w));
        for (var i = 0; i < steps; i++)
        {
            if (w.StepCount == surrenderAt) Commands.Apply(w, Klaed, new Command.Surrender());
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        using var file = new MemoryStream();
        Replays.Write(file, Replays.Of(w, Klaed, "test", 1_700_000_000_000)!);
        file.Position = 0;
        return (w, Replays.Read(file));
    }

    [Theory]
    [InlineData(BattleMode.Standard)]
    [InlineData(BattleMode.Zones)]
    [InlineData(BattleMode.Assault)]
    public void Giving_up_is_deterministic_and_a_replay_plays_it_again_to_the_same_state(BattleMode mode)
    {
        var (first, replay) = Played(Busy(mode), 900, 1500);
        var (second, _) = Played(Busy(mode), 900, 1500);
        Assert.Equal(Replays.Digest(first), Replays.Digest(second));
        Assert.Equal(Nairan, first.Winner);
        Assert.Contains(replay.Commands, c => c.Command is Command.Surrender);
        var player = new ReplayPlayer(replay);
        player.SkipTo(long.MaxValue);
        Assert.True(player.Faithful);
        Assert.Equal(Replays.Digest(first), Replays.Digest(player.World));
        Assert.Equal(Nairan, player.World.Winner);
    }

    [Fact]
    public void A_replay_of_the_version_before_still_reads()
    {
        var (_, replay) = Played(Busy(BattleMode.Standard), 900, 1000);
        using var file = new MemoryStream();
        Replays.Write(file, replay);
        var bytes = file.ToArray();
        // Magic, then format, then the commands' version: this version's 8 as 7, a replay written before Surrender.
        BitConverter.GetBytes(Commands.WireVersion - 1).CopyTo(bytes, 8);
        Assert.Equal(replay.Length, Replays.Read(new MemoryStream(bytes)).Length);
        BitConverter.GetBytes(Commands.WireVersion + 1).CopyTo(bytes, 8);
        Assert.Throws<InvalidDataException>(() => Replays.Read(new MemoryStream(bytes)));
    }
}
