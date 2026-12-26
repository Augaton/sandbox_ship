// How many frames a second each way of following the screen leaves (Sim/FramePace.cs).
using Xunit;

namespace SandboxShip.Sim.Tests;

public class FramePaceTests
{
    [Theory]
    [InlineData(60, 59)]
    [InlineData(144, 138)]
    [InlineData(240, 224)]
    [InlineData(-1, 59)] // unknown to the system
    public void A_variable_screen_is_kept_just_under_its_rate(double refresh, int cap) => Assert.Equal(cap, FramePace.Cap(FrameSync.Variable, 30, refresh));

    [Theory]
    [InlineData(FrameSync.Off, 120)]
    [InlineData(FrameSync.Fast, 120)]
    [InlineData(FrameSync.On, 0)]
    [InlineData(FrameSync.Adaptive, 0)]
    public void The_players_cap_holds_only_where_the_screen_sets_no_pace(FrameSync sync, int cap) => Assert.Equal(cap, FramePace.Cap(sync, 120, 144));

    [Fact]
    public void An_older_file_keeps_its_vertical_sync()
    {
        Assert.Equal(FrameSync.On, FramePace.Read(true, null));
        Assert.Equal(FrameSync.Off, FramePace.Read(false, null));
        Assert.Equal(FrameSync.Variable, FramePace.Read(false, FrameSync.Variable));
        Assert.Equal(FrameSync.On, FramePace.Read(true, (FrameSync)42));
    }
}
