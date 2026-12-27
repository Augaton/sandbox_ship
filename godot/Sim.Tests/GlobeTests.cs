// The planet's map (Sim/Globe.cs).
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class GlobeTests
{
    static readonly byte[] Map = Globe.Map();

    static ReadOnlySpan<byte> At(int x, int y) => Map.AsSpan((y * Globe.Width + x) * 4, 4);

    /// <summary>Its left edge joins its right one: they differ no more than two columns side by side do.</summary>
    [Fact]
    public void The_map_closes_on_itself()
    {
        double Apart(int a, int b) => Enumerable.Range(0, Globe.Height).Average(y => Math.Abs(At(a, y)[0] - At(b, y)[0]) + Math.Abs(At(a, y)[2] - At(b, y)[2]) + Math.Abs(At(a, y)[3] - At(b, y)[3]));
        var usual = Enumerable.Range(0, 32).Average(i => Apart(i * 32, i * 32 + 1));
        Assert.InRange(Apart(Globe.Width - 1, 0), 0, usual * 2.5);
    }

    [Fact]
    public void It_has_seas_land_ice_and_clouds()
    {
        double sea = 0, clouds = 0, all = 0;
        for (var y = 0; y < Globe.Height; y++)
        {
            // Rows weigh what they cover of the ball.
            var weight = Math.Cos(((y + 0.5) / Globe.Height - 0.5) * Math.PI);
            for (var x = 0; x < Globe.Width; x++)
            {
                var p = At(x, y);
                all += weight;
                if (p[2] > p[0] * 1.5) sea += weight;
                if (p[3] > 128) clouds += weight;
            }
        }
        Assert.InRange(sea / all, 0.45, 0.8);
        Assert.InRange(clouds / all, 0.1, 0.5);
        foreach (var pole in new[] { 2, Globe.Height - 3 })
            for (var x = 0; x < Globe.Width; x += 64) Assert.True(At(x, pole)[0] > 200, $"ice at the pole, row {pole}");
    }

    [Fact]
    public void The_same_every_time() => Assert.Equal(Map, Globe.Map());
}
