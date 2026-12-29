using Xunit;

namespace SandboxShip.Sim.Tests;

public class RenderPaceTests
{
    static readonly double Budget = RenderPace.Budget(0);

    static int Play(RenderPace pace, double native, int frames, double least = 0)
    {
        var (changes, was) = (0, pace.Share);
        for (var i = 0; i < frames; i++)
        {
            pace.Frame(least + native * pace.Share * pace.Share, Budget);
            if (pace.Share != was) changes++;
            was = pace.Share;
        }
        return changes;
    }

    [Fact]
    public void A_fast_card_keeps_the_full_resolution()
    {
        var pace = new RenderPace();
        Assert.Equal(0, Play(pace, 8, 6000));
        Assert.Equal(1, pace.Share);
    }

    [Theory]
    [InlineData(18)]
    [InlineData(25)]
    [InlineData(40)]
    public void A_slow_card_settles_within_the_budget(double native)
    {
        var pace = new RenderPace();
        Play(pace, native, 600);
        Assert.InRange(native * pace.Share * pace.Share, 0, Budget);
        Assert.Equal(0, Play(pace, native, 6000));
    }

    [Fact]
    public void A_card_too_slow_stops_at_the_lowest()
    {
        var pace = new RenderPace();
        Play(pace, 200, 600);
        Assert.Equal(RenderPace.Shares[^1], pace.Share);
    }

    [Fact]
    public void The_resolution_comes_back_once_the_battle_calms_down()
    {
        var pace = new RenderPace();
        Play(pace, 60, 600);
        Assert.True(pace.Share < 1);
        Play(pace, 5, 3000);
        Assert.Equal(1, pace.Share);
    }

    [Fact]
    public void It_does_not_go_up_and_down_for_ever()
    {
        var pace = new RenderPace();
        var changes = 0;
        for (var i = 0; i < 36000; i++)
        {
            var was = pace.Share;
            pace.Frame(was == 1 ? 17 : 6, Budget);
            if (pace.Share != was) changes++;
        }
        Assert.InRange(changes, 1, 50);
    }

    [Fact]
    public void A_card_that_cannot_be_measured_gets_a_fixed_share()
    {
        var pace = new RenderPace();
        for (var i = 0; i < 600; i++) pace.Frame(0, Budget);
        Assert.Equal(0.67, pace.Share);
        pace.Reset();
        Assert.Equal(1, pace.Share);
    }

    [Fact]
    public void A_broken_measure_changes_nothing()
    {
        var pace = new RenderPace();
        for (var i = 0; i < 600; i++) pace.Frame(i % 2 == 0 ? double.NaN : -1, Budget);
        Assert.Equal(1, pace.Share);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(144, 60)]
    [InlineData(30, 30)]
    public void It_aims_for_sixty_or_the_players_cap(int cap, double fps) => Assert.Equal(1000 / fps, RenderPace.Budget(cap), 6);
}
