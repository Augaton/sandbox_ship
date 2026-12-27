// The shots of the smooth drawing (Sim/Bolts.cs).
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class BoltsTests
{
    const int W = 9, H = 24, Frames = 3, K = Bolts.Fineness, Fw = (W + 2 * Bolts.Margin) * K, Fh = (H + 2 * Bolts.Margin) * K;

    static byte[] Strip(Action<Action<int, int, int, int>> draw)
    {
        var strip = new byte[W * Frames * H * 4];
        draw((f, x, y, rgb) => new byte[] { (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255 }.CopyTo(strip, (y * W * Frames + f * W + x) * 4));
        return strip;
    }

    /// <summary>A torpedo: a grey body of three columns in a black outline, rows 4 to 15, a green flame under it, a gleam beside it in one frame.</summary>
    static byte[] Torpedo() => Strip(dot =>
    {
        for (var f = 0; f < Frames; f++)
        {
            for (var y = 4; y < 16; y++)
                for (var x = 2; x <= 6; x++) dot(f, x, y, x is 2 or 6 ? 0x000000 : 0x82718c);
            for (var y = 16; y < 21; y++)
                for (var x = 3; x <= 5; x++) dot(f, x, y, 0x30e1b9);
        }
        dot(1, 8, 9, 0xffffff);
    });

    static byte[] Bolt() => Strip(dot =>
    {
        for (var f = 0; f < Frames; f++)
            for (var y = 6; y < 16; y++)
                for (var x = 3; x <= 5; x++) dot(f, x, y, 0xf79617);
    });

    /// <summary>A pixel of the strip's own scale, in a frame: its first fine one.</summary>
    static ReadOnlySpan<byte> At(byte[] made, int f, int x, int y) =>
        made.AsSpan((((y + Bolts.Margin) * K) * Fw * Frames + f * Fw + (x + Bolts.Margin) * K) * 4, 4);

    [Theory]
    [InlineData(BoltShape.Drop)]
    [InlineData(BoltShape.Ray)]
    [InlineData(BoltShape.Torpedo)]
    public void A_shot_stays_within_its_frame_and_moves(BoltShape shape)
    {
        var strip = shape == BoltShape.Torpedo ? Torpedo() : Bolt();
        var made = Bolts.Build(strip, W, H, Frames, shape, 1);
        Assert.Equal(Fw * Frames * Fh * 4, made.Length);
        Assert.Equal(made, Bolts.Build(strip, W, H, Frames, shape, 1));
        for (var f = 0; f < Frames; f++)
        {
            for (var y = 0; y < Fh; y++)
                Assert.True(made[(y * Fw * Frames + f * Fw) * 4 + 3] <= 2 && made[(y * Fw * Frames + f * Fw + Fw - 1) * 4 + 3] <= 2, $"frame {f} is cut at row {y}");
            for (var x = 0; x < Fw; x++)
                Assert.True(made[(f * Fw + x) * 4 + 3] <= 2 && made[((Fh - 1) * Fw * Frames + f * Fw + x) * 4 + 3] <= 2, $"frame {f} is cut at column {x}");
        }
        byte[] Frame(int f) => [.. Enumerable.Range(0, Fh).SelectMany(y => made.AsSpan((y * Fw * Frames + f * Fw) * 4, Fw * 4).ToArray())];
        Assert.NotEqual(Frame(0), Frame(1));
    }

    [Fact]
    public void A_bolt_is_white_at_its_heart_and_of_its_color_round_it()
    {
        var made = Bolts.Build(Bolt(), W, H, Frames, BoltShape.Drop, 1);
        var heart = At(made, 0, 4, 8).ToArray();
        Assert.True(heart[3] > 230 && heart[2] > 150, $"its heart: {string.Join(' ', heart)}");
        var glow = At(made, 0, 1, 8).ToArray();
        Assert.True(glow[3] is > 5 and < 150 && glow[0] > 2 * glow[2], $"its glow: {string.Join(' ', glow)}");
    }

    [Fact]
    public void A_torpedo_keeps_its_body_over_a_jet_and_loses_its_outline_and_its_gleam()
    {
        var made = Bolts.Build(Torpedo(), W, H, Frames, BoltShape.Torpedo, 1);
        for (var f = 0; f < Frames; f++)
        {
            var body = At(made, f, 4, 9).ToArray();
            Assert.True(body[3] > 240 && Math.Abs(body[0] - body[2]) < 40, $"frame {f}, its body: {string.Join(' ', body)}");
            var jet = At(made, f, 4, 17).ToArray();
            Assert.True(jet[3] > 60 && jet[1] > jet[0], $"frame {f}, its jet: {string.Join(' ', jet)}");
            Assert.True(At(made, f, 1, 9)[3] < 40, "its outline went");
            Assert.True(At(made, f, 8, 9)[3] == 0, "its gleam went");
        }
    }
}
