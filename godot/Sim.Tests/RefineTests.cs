// A hull's pixel art made smooth (Sim/Refine.cs).
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class RefineTests
{
    const int Side = 40, Fine = Side * Refine.Fineness;

    static readonly byte[] Plate = [150, 60, 50, 255], Black = [0, 0, 0, 255];

    /// <summary>A sprite of 40 × 40 whose pixels are what `at` says, clear where it says nothing.</summary>
    static byte[] Sprite(Func<int, int, byte[]?> at)
    {
        var rgba = new byte[Side * Side * 4];
        for (var i = 0; i < Side * Side; i++) at(i % Side, i / Side)?.CopyTo(rgba, i * 4);
        return rgba;
    }

    static (byte[] Color, byte[] Facing) Build(byte[] rgba, bool lit = false) => Refine.Build(rgba, Side, Side, lit, 3);

    static bool In(int v, int from, int to) => v >= from && v <= to;

    [Fact]
    public void Nothing_drawn_gives_nothing()
    {
        var (color, facing) = Build(Sprite((_, _) => null));
        Assert.All(color, b => Assert.Equal(0, b));
        Assert.All(facing, b => Assert.Equal(128, b));
    }

    /// <summary>The hull keeps its place and its size, less the black line round it.</summary>
    [Fact]
    public void The_black_outline_goes_and_the_plating_stays()
    {
        var (color, _) = Build(Sprite((x, y) => !In(x, 9, 30) || !In(y, 9, 30) ? null : In(x, 10, 29) && In(y, 10, 29) ? Plate : Black));
        for (var i = 0; i < Fine * Fine; i++)
        {
            var (x, y) = (i % Fine / Refine.Fineness, i / Fine / Refine.Fineness);
            var alpha = color[i * 4 + 3];
            if (In(x, 13, 26) && In(y, 13, 26)) Assert.Equal(255, alpha);
            if (!In(x, 9, 30) || !In(y, 9, 30)) Assert.Equal(0, alpha);
            if (alpha == 0) continue;
            Assert.True(color[i * 4] > color[i * 4 + 1] && color[i * 4] > 25, "the plate's red, never the line's black");
        }
    }

    /// <summary>
    /// One pixel out every four rows, as a hull's flank goes: where the fine contour lies strays
    /// from the straight line far less than the sprite's stairs do.
    /// </summary>
    [Fact]
    public void Stairs_become_a_slope()
    {
        var (color, _) = Build(Sprite((x, y) => In(x, 4, 14 + y / 4) && In(y, 2, 37) ? Plate : null));
        double most = 0;
        for (var y = 10 * Refine.Fineness; y < 30 * Refine.Fineness; y++)
        {
            var edge = Enumerable.Range(20, Fine - 20).Sum(x => color[(y * Fine + x) * 4 + 3] / 255.0) / Refine.Fineness + 20.0 / Refine.Fineness;
            var line = 15 + ((y + 0.5) / Refine.Fineness - 2) / 4 + 0.125;
            most = Math.Max(most, Math.Abs(edge - line));
        }
        // The stairs themselves stray by half a pixel.
        Assert.InRange(most, 0, 0.3);
    }

    /// <summary>A mast one pixel wide is not smoothed away.</summary>
    [Fact]
    public void Thin_parts_stay()
    {
        var (color, _) = Build(Sprite((x, y) => (In(x, 10, 30) && In(y, 20, 35)) || (x == 20 && In(y, 5, 20)) ? Plate : null));
        for (var y = 7; y < 19; y++)
            Assert.True(color[((y * Refine.Fineness) * Fine + 20 * Refine.Fineness) * 4 + 3] > 100, $"the mast at row {y}");
    }

    /// <summary>A black line between two plates: darker than them, but no longer black, and sunk.</summary>
    [Fact]
    public void Lines_within_become_grooves()
    {
        var (color, facing) = Build(Sprite((x, y) => !In(x, 5, 34) || !In(y, 5, 34) ? null : x == 20 ? Black : Plate));
        int At(int x) => color[(20 * Refine.Fineness * Fine + x) * 4];
        var line = At(20 * Refine.Fineness);
        Assert.InRange(line, 30, At(14 * Refine.Fineness) - 25);
        int Across(int x) => facing[(20 * Refine.Fineness * Fine + x) * 2];
        Assert.True(Across(20 * Refine.Fineness - 1) > Across(20 * Refine.Fineness + 2), "its sides face each other");
    }

    [Fact]
    public void The_same_sprite_is_drawn_the_same()
    {
        var sprite = Sprite((x, y) => (x - 20) * (x - 20) + (y - 20) * (y - 20) < 200 ? Plate : null);
        var (a, b) = (Build(sprite, true), Build(sprite, true));
        Assert.Equal(a.Color, b.Color);
        Assert.Equal(a.Facing, b.Facing);
    }
}
