// The engines' jets of the smooth drawing (Sim/Plume.cs).
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class PlumeTests
{
    const int W = 32, H = 48, Frames = 4;

    /// <summary>Two square blue flames of five columns, from row 20 on; with `spark`, a pixel lower down between them.</summary>
    static (byte[] Strip, int[] Tops) Flames(bool spark = false)
    {
        var strip = new byte[W * Frames * H * 4];
        var tops = Enumerable.Repeat(-1, W).ToArray();
        void Dot(int x, int y)
        {
            for (var f = 0; f < Frames; f++) new byte[] { 40, 90, 220, 255 }.CopyTo(strip, (y * W * Frames + f * W + x) * 4);
            tops[x] = tops[x] < 0 ? y : Math.Min(tops[x], y);
        }
        for (var y = 20; y < 26; y++)
            foreach (var x in new[] { 8, 9, 10, 11, 12, 14, 15, 16, 17, 18 }) Dot(x, y);
        if (spark) Dot(13, 29);
        return (strip, tops);
    }

    static ReadOnlySpan<byte> At(byte[] strip, int f, int x, int y) => strip.AsSpan((y * W * Frames + f * W + x) * 4, 4);

    [Fact]
    public void A_jet_is_white_hot_at_its_nozzle_and_thins_out_in_its_own_color()
    {
        var (strip, tops) = Flames();
        var made = Plume.Build(strip, W, H, Frames, tops);
        Assert.Equal(strip.Length, made.Length);
        for (var f = 0; f < Frames; f++)
        {
            var root = At(made, f, 10, 20).ToArray();
            Assert.True(root[3] > 240 && root[0] > 150, $"frame {f} starts at {string.Join(' ', root)}");
            for (var y = 21; y < H; y++) Assert.True(At(made, f, 10, y)[3] <= At(made, f, 10, y - 1)[3], $"frame {f} thickens at row {y}");
            var last = Enumerable.Range(20, H - 20).Last(y => At(made, f, 10, y)[3] > 0);
            Assert.InRange(last, 26, H - 2);
            Assert.True(At(made, f, 10, last)[2] > 2 * At(made, f, 10, last)[0], "its end is blue");
        }
    }

    [Fact]
    public void Nothing_reaches_the_edge_of_a_frame_and_the_strip_flickers()
    {
        var (strip, tops) = Flames();
        var made = Plume.Build(strip, W, H, Frames, tops);
        for (var f = 0; f < Frames; f++)
        {
            for (var y = 0; y < H; y++) Assert.True(At(made, f, 0, y)[3] == 0 && At(made, f, W - 1, y)[3] == 0);
            for (var x = 0; x < W; x++) Assert.Equal(0, At(made, f, x, H - 1)[3]);
        }
        Assert.Contains(Enumerable.Range(20, 20), y => At(made, 0, 10, y)[3] != At(made, 1, 10, y)[3]);
    }

    [Fact]
    public void A_stray_spark_does_not_weld_two_nozzles_into_one()
    {
        var (alone, tops) = Flames();
        var (sparked, sparkedTops) = Flames(true);
        int Between(byte[] strip, int[] t) => At(Plume.Build(strip, W, H, Frames, t), 0, 13, 27)[3];
        Assert.Equal(Between(alone, tops), Between(sparked, sparkedTops));
    }
}
