// Colossus hunt (not in the web version): a neutral colossus, frailer than a raid's and never
// mending, stands where the raid puts it; the camp that lands the killing blow wins at once, and
// the standard rules still hold until then.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class ColossusHuntTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static World Hunt(bool raid = true, List<Slot>? slots = null) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        // The raid turned on must not bring a second colossus.
        Mode = BattleMode.ColossusHunt, Seed = 9, Size = MapSize.Large, Raid = raid,
        Slots = slots ?? [new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan), new(Nautolan, Faction.Nautolan)],
    });

    static Entity Colossus(World w) => ColossusHunt.Colossus(w)!;

    [Fact]
    public void One_frail_colossus_stands_on_the_Errants_side_and_the_camps_have_their_guards()
    {
        var w = Hunt();
        var c = Assert.Single(w.Entities, e => e.Type == "colossus");
        Assert.Equal((Side)Faction.Errant, c.Side);
        var raid = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Seed = 9, Size = MapSize.Large, Raid = true,
            Slots = [new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan), new(Nautolan, Faction.Nautolan)],
        }).Entities.First(e => e.Type == "colossus");
        Assert.Equal(raid.MaxHull * ColossusHunt.Frailty, c.MaxHull, 6);
        Assert.Equal((c.MaxHull, c.MaxShield), (c.Hull, c.Shield));
        // Every camp builds and fights as in a skirmish: its two guard platforms are there.
        foreach (var side in new[] { Klaed, Nairan, Nautolan })
            Assert.Equal(2, w.Entities.Count(e => e.Side == side && e.Type == "platform"));
    }

    [Fact]
    public void The_side_of_the_seat_3_is_the_Errants()
    {
        var o = new SkirmishOptions { Mode = BattleMode.ColossusHunt, Slots = [new(Klaed, Faction.Klaed), new(Faction.Errant, Faction.Nairan)] };
        Assert.False(Scenario.Check(o).Ok);
    }

    [Fact]
    public void The_killing_blow_wins_for_its_team()
    {
        var w = Hunt(slots: [new(Klaed, Faction.Klaed, 1), new(Nairan, Faction.Nairan, 2), new(Nautolan, Faction.Nautolan, 1)]);
        var c = Colossus(w);
        c.LastHitBy = Nautolan;
        c.Hull = 0;
        Steps.StepWorld(w);
        Assert.Equal(Nautolan, w.Winner);
        Assert.Contains(w.Events, e => e is Victory v && v.Side == Nautolan && v.Team == 1);
        Assert.Null(ColossusHunt.Colossus(w));
    }

    [Fact]
    public void A_colossus_fallen_to_no_one_decides_nothing()
    {
        var w = Hunt();
        var c = Colossus(w);
        c.LastHitBy = null;
        c.Hull = 0;
        Steps.Run(w, 1);
        Assert.Null(w.Winner);
        Assert.Null(w.Mode.Hunter);
    }

    [Fact]
    public void Wiping_out_every_rival_camp_still_wins()
    {
        var w = Hunt(slots: [new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan)]);
        var station = StationOf(w, Nairan)!;
        foreach (var e in ChildrenOf(w, station.Id).Prepend(station)) e.Hull = 0;
        Steps.Run(w, 1);
        Assert.Equal(Klaed, w.Winner);
        Assert.NotNull(ColossusHunt.Colossus(w));
    }

    [Fact]
    public void The_colossus_never_mends()
    {
        var w = Hunt();
        var c = Colossus(w);
        c.Hull = c.MaxHull / 2;
        c.Shield = 0;
        // The step of the blow keeps what it regenerated, as for a hit taken in play; nothing after.
        Steps.StepWorld(w);
        var (hull, shield) = (c.Hull, c.Shield);
        Expect.Less(shield, 1);
        Steps.Run(w, 30);
        Assert.Equal((hull, shield), (c.Hull, c.Shield));
    }

    [Fact]
    public void The_AI_sends_its_waves_at_the_colossus_while_it_stands()
    {
        var w = Hunt(slots: [new(Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Nairan, Faction.Nairan, 0, Difficulty.Normal)]);
        var f = w.Factions[Klaed];
        var enemy = StationOf(w, Nairan);
        Assert.Same(Colossus(w), Modes.WaveTarget(w, f, enemy));
        Colossus(w).Hull = 0;
        Steps.StepWorld(w);
        Assert.Same(enemy, Modes.WaveTarget(w, f, enemy));
    }
}
