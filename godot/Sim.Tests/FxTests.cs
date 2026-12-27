// What the battle view's lighting and fire are made of: a sprite's relief, the sheet of flames and smoke.
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class FxTests
{
    /// <summary>A grey square of `side` pixels in the middle of a clear sprite of 40.</summary>
    static byte[] Square(int side)
    {
        var rgba = new byte[40 * 40 * 4];
        var from = (40 - side) / 2;
        for (var y = from; y < from + side; y++)
            for (var x = from; x < from + side; x++) new byte[] { 120, 120, 120, 255 }.CopyTo(rgba, (y * 40 + x) * 4);
        return rgba;
    }

    static ReadOnlySpan<byte> At(byte[] relief, int x, int y) => relief.AsSpan((y * 40 + x) * 4, 4);

    [Fact]
    public void A_hull_is_flat_in_its_middle_and_faces_out_at_its_edges()
    {
        var r = Relief.Build(Square(28), 40, 40, false, 1);
        Assert.InRange(At(r, 20, 20)[0], 126, 129);
        Assert.InRange(At(r, 20, 20)[1], 126, 129);
        Assert.True(At(r, 7, 20)[0] < 90, "the left edge faces left");
        Assert.True(At(r, 32, 20)[0] > 165, "the right edge faces right");
        Assert.True(At(r, 20, 7)[1] < 90, "the top edge faces up");
        Assert.True(At(r, 20, 32)[1] > 165, "the bottom edge faces down");
    }

    [Fact]
    public void Nothing_drawn_is_left_as_it_is()
    {
        var r = Relief.Build(Square(28), 40, 40, true, 1);
        Assert.Equal(Relief.Flat, At(r, 1, 1).ToArray());
        Assert.All(Relief.Build(new byte[40 * 40 * 4], 40, 40, true, 1).Chunk(4), p => Assert.Equal(Relief.Flat, p));
    }

    /// <summary>A sprite drawn lit from the sun already shows it on its upper left: only the difference is added once it turns.</summary>
    [Fact]
    public void A_hull_drawn_lit_says_so()
    {
        var lit = Relief.Build(Square(28), 40, 40, true, 1);
        Assert.True(At(lit, 7, 20)[2] > At(lit, 32, 20)[2] + 60);
        var above = Relief.Build(Square(28), 40, 40, false, 1);
        Assert.InRange(At(above, 7, 20)[2] - At(above, 32, 20)[2], -2, 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.37)]
    public void A_hull_burnt_by_a_third_has_a_third_of_its_plating_burnt(double seed)
    {
        var r = Relief.Build(Square(28), 40, 40, false, 5);
        var hull = r.Chunk(4).Where(p => p[3] != 255).ToList();
        Assert.Equal(28 * 28, hull.Count);
        Assert.InRange(hull.Count(p => Relief.Turn(p[3], seed) < 1 / 3.0) / (double)hull.Count, 0.3, 0.37);
    }

    /// <summary>The share of a picture of the sheet that is drawn, and whether its border is clear.</summary>
    static (double Share, bool Clear) Picture(byte[] sheet, bool soft, int column, int row)
    {
        var fine = soft ? FxFrames.Fineness : 1;
        var cell = FxFrames.Cell * fine;
        var (drawn, clear) = (0, true);
        for (var y = 0; y < cell; y++)
        {
            for (var x = 0; x < cell; x++)
            {
                if (sheet[((row * cell + y) * FxFrames.Width * fine + column * cell + x) * 4 + 3] == 0) continue;
                drawn++;
                if (x == 0 || y == 0 || x == cell - 1 || y == cell - 1) clear = false;
            }
        }
        return (drawn / (double)(cell * cell), clear);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Smoke_and_fire_swell_then_die_out_within_their_picture(bool soft)
    {
        var sheet = FxFrames.Sheet(soft);
        var fine = soft ? FxFrames.Fineness : 1;
        Assert.Equal(FxFrames.Width * fine * FxFrames.Height * fine * 4, sheet.Length);
        Assert.Equal(sheet, FxFrames.Sheet(soft));
        for (var row = 0; row < FxFrames.FlameRow; row++)
        {
            var shares = Enumerable.Range(0, FxFrames.Frames).Select(f => Picture(sheet, soft, f, row)).ToList();
            Assert.All(shares, s => Assert.True(s.Clear, $"row {row} is cut by its picture's edge"));
            Assert.True(shares[0].Share > 0.05, $"row {row} starts with something: {shares[0].Share}");
            Assert.True(shares.Max(s => s.Share) > 0.2, $"row {row} swells: {shares.Max(s => s.Share)}");
            Assert.True(shares[^1].Share < shares.Max(s => s.Share) * 0.6, $"row {row} thins out: {shares[^1].Share}");
        }
        for (var f = 0; f < FxFrames.Frames; f++) Assert.InRange(Picture(sheet, soft, f, FxFrames.ShardRow).Share, 0.01, 0.5);
    }

    /// <summary>Few tones in pixels, many once soft: what tells one from the other.</summary>
    [Fact]
    public void Soft_smoke_and_fire_fade_where_pixels_step()
    {
        static int Tones(byte[] sheet) => sheet.Chunk(4).Select(p => p[3]).Distinct().Count();
        Assert.InRange(Tones(FxFrames.Sheet(false)), 2, 12);
        Assert.InRange(Tones(FxFrames.Sheet(true)), 60, 256);
    }
}
