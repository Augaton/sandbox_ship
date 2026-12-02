// A hull's distance field (DistanceField.cs), along which the view draws its shield: distances
// right on either side of the edge, and the point of the shield's line a strike lands on, from
// inside the hull or from beyond it. A rule of this version only.
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class DistanceFieldTests
{
    /// <summary>An RGBA8 sprite `w`×`h`, opaque where `opaque` says.</summary>
    static byte[] Sprite(int w, int h, Func<int, int, bool> opaque)
    {
        var rgba = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                if (opaque(x, y)) rgba[(y * w + x) * 4 + 3] = 255;
            }
        }
        return rgba;
    }

    // One byte a pixel over 8 pixels either side: a step of 8 / 127.5.
    const double Quantum = 0.07;

    [Fact]
    public void Distances_grow_away_from_the_edge_negative_inside_and_held_at_the_margin()
    {
        var f = DistanceField.Build(Sprite(20, 20, (_, _) => true), 20, 20, 8);
        Assert.Equal((36, 36), (f.Width, f.Height));
        // The square covers pixels 8 to 27; the edge runs between 7 and 8.
        Assert.Equal(0.5, f.At(7, 18), Quantum);
        Assert.Equal(3.5, f.At(4, 18), Quantum);
        Assert.Equal(-0.5, f.At(8, 18), Quantum);
        Assert.Equal(-2.5, f.At(10, 18), Quantum);
        // Ten pixels deep, past the margin: held at -8. Past the field: +8.
        Assert.Equal(-8, f.At(18, 18), Quantum);
        Assert.Equal(8, f.At(-3, 18));
        Assert.Equal(8, f.At(double.NaN, 18));
    }

    [Fact]
    public void A_strike_inside_the_hull_or_beyond_it_lands_on_the_shield_line()
    {
        var f = DistanceField.Build(Sprite(20, 20, (_, _) => true), 20, 20, 8);
        // Two pixels out from the right edge (between 27 and 28): x = 27.5 + 2.
        var from = f.Toward(20, 18, 18, 18, 2);
        Assert.NotNull(from);
        Assert.Equal(29.5, from.Value.X, 0.1);
        Assert.Equal(18, from.Value.Y, 0.1);
        var beyond = f.Toward(34, 18, 18, 18, 2);
        Assert.NotNull(beyond);
        Assert.Equal(29.5, beyond.Value.X, 0.1);
        // From the centre itself: up, where a sprite's bow is; the top edge runs at 7.5.
        var centre = f.Toward(18, 18, 18, 18, 2);
        Assert.NotNull(centre);
        Assert.Equal(18, centre.Value.X, 0.1);
        Assert.Equal(5.5, centre.Value.Y, 0.1);
    }

    [Fact]
    public void Round_hulls_keep_their_shield_at_the_same_distance_all_round()
    {
        // Pixels within 12 of (14.5, 14.5) in a 30×30 sprite: in the field, about (22.5, 22.5). The
        // last pixels in sit 11.5 to 12 out, the edge half a pixel past them: the line 3 out, about 15.
        var f = DistanceField.Build(Sprite(30, 30, (x, y) => (x - 14.5) * (x - 14.5) + (y - 14.5) * (y - 14.5) <= 144), 30, 30, 8);
        for (var a = 0.0; a < Math.Tau; a += 0.4)
        {
            var hit = f.Toward(22.5 + Math.Cos(a) * 4, 22.5 + Math.Sin(a) * 4, 22.5, 22.5, 3);
            Assert.NotNull(hit);
            Assert.Equal(15, Math.Sqrt((hit.Value.X - 22.5) * (hit.Value.X - 22.5) + (hit.Value.Y - 22.5) * (hit.Value.Y - 22.5)), 0.45);
        }
    }

    [Fact]
    public void Nothing_drawn_that_way_or_a_point_that_is_not_a_number_gives_no_landing()
    {
        var empty = DistanceField.Build(new byte[10 * 10 * 4], 10, 10, 4);
        Assert.Null(empty.Toward(20, 9, 9, 9, 1));
        var f = DistanceField.Build(Sprite(10, 10, (_, _) => true), 10, 10, 4);
        Assert.Null(f.Toward(double.NaN, 9, 9, 9, 1));
        Assert.Null(f.Toward(9, 9, 9, 9, double.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => DistanceField.Build(new byte[3], 10, 10, 4));
    }
}
