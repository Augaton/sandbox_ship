using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class PlatesTests
{
    [Fact]
    public void The_sheet_is_the_same_each_time_and_lies_flat_on_the_whole()
    {
        var sheet = Plates.Build(5);
        Assert.Equal(Plates.Side * Plates.Side * 4, sheet.Length);
        Assert.Equal(sheet, Plates.Build(5));
        for (var channel = 0; channel < 2; channel++)
        {
            var mean = Enumerable.Range(0, Plates.Side * Plates.Side).Average(i => (double)sheet[i * 4 + channel]);
            Assert.InRange(mean, 126, 130);
        }
    }

    [Fact]
    public void Plates_have_seams()
    {
        var sheet = Plates.Build(5);
        var dark = Enumerable.Range(0, Plates.Side * Plates.Side).Count(i => sheet[i * 4 + 2] < 60);
        Assert.InRange(dark / (double)(Plates.Side * Plates.Side), 0.02, 0.25);
    }
}
