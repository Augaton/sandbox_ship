// When the battle view leaves the ships' turrets out (Game/scripts/Battle/Crowd.cs, compiled here
// without Godot): past a crowd of ships on screen, and back only once it has thinned out well
// below that, so that a count hovering about one line never makes them flicker.
using SandboxShip.Battle;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class CrowdTests
{
    [Fact]
    public void The_turrets_go_past_the_crowd_and_come_back_only_well_below_it()
    {
        Assert.True(Crowd.Show < Crowd.Hide);
        Assert.False(Crowd.Dense(false, Crowd.Hide));
        Assert.True(Crowd.Dense(false, Crowd.Hide + 1));
        // Between the two lines, it stays as it was.
        Assert.True(Crowd.Dense(true, Crowd.Hide));
        Assert.True(Crowd.Dense(true, Crowd.Show));
        Assert.False(Crowd.Dense(false, Crowd.Show));
        Assert.False(Crowd.Dense(true, Crowd.Show - 1));
    }

    [Fact]
    public void A_count_hovering_about_the_line_changes_nothing_after_the_first_crossing()
    {
        // The ships on screen frame after frame, wavering by a few around the line, then thinning out.
        int[] counts = [Crowd.Hide - 2, Crowd.Hide + 1, Crowd.Hide - 3, Crowd.Hide + 2, Crowd.Hide - 6, Crowd.Show + 1, Crowd.Show, Crowd.Show - 1, Crowd.Show + 5];
        var dense = false;
        var changes = 0;
        foreach (var n in counts)
        {
            var now = Crowd.Dense(dense, n);
            if (now != dense) changes++;
            dense = now;
        }
        // Once in, past Hide; once out, under Show; a few more ships after that bring nothing back.
        Assert.Equal(2, changes);
        Assert.False(dense);
    }
}
