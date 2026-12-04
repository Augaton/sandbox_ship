// The battle backdrops in turn (Backdrops.cs): the order and its wrap, the letters, what the seed
// composes, and the very draws of the workshop that chose the skies (its JavaScript gave the numbers).
using Xunit;

namespace SandboxShip.Sim.Tests;

public class BackdropTests
{
    [Fact]
    public void TurnsGoThroughTheSevenAndStartAgain()
    {
        BackdropKind[] order = [BackdropKind.Today, BackdropKind.Void, BackdropKind.Hole, BackdropKind.Pair, BackdropKind.Planet, BackdropKind.Ash, BackdropKind.Seeded];
        var turn = 0;
        foreach (var expected in order.Concat(order))
        {
            Assert.Equal(expected, Backdrops.At(turn));
            turn = Backdrops.Next(turn);
            Assert.InRange(turn, 0, 6);
        }
        Assert.Equal(0, turn);
    }

    [Theory]
    [InlineData(-1, BackdropKind.Seeded)]
    [InlineData(7, BackdropKind.Today)]
    [InlineData(int.MaxValue, BackdropKind.Void)]
    [InlineData(int.MinValue, BackdropKind.Ash)]
    public void AnyNumberIsATurn(int turn, BackdropKind expected)
    {
        Assert.Equal(expected, Backdrops.At(turn));
        Assert.InRange(Backdrops.Next(turn), 0, 6);
    }

    [Theory]
    [InlineData("A", BackdropKind.Today)]
    [InlineData("g", BackdropKind.Void)]
    [InlineData("H", BackdropKind.Hole)]
    [InlineData("I", BackdropKind.Pair)]
    [InlineData("J", BackdropKind.Planet)]
    [InlineData("K", BackdropKind.Ash)]
    [InlineData("l", BackdropKind.Seeded)]
    public void LettersNameTheBackdrops(string letter, BackdropKind expected) => Assert.Equal(expected, Backdrops.FromLetter(letter));

    [Theory]
    [InlineData("")]
    [InlineData("B")]
    [InlineData("GH")]
    [InlineData("1")]
    public void OtherTextNamesNone(string text) => Assert.Null(Backdrops.FromLetter(text));

    [Fact]
    public void TodayComposesNothing() => Assert.Null(Backdrops.Compose(BackdropKind.Today, 5));

    [Theory]
    [InlineData(BackdropKind.Void, BackdropPalette.Origin)]
    [InlineData(BackdropKind.Hole, BackdropPalette.Night)]
    [InlineData(BackdropKind.Pair, BackdropPalette.Ember)]
    [InlineData(BackdropKind.Planet, BackdropPalette.Abyss)]
    [InlineData(BackdropKind.Ash, BackdropPalette.Ash)]
    public void FixedSkiesKeepTheirRecipeAndColors(BackdropKind kind, BackdropPalette palette)
    {
        foreach (var seed in new[] { 1, 2, 77, -3, 999_999_999 })
        {
            var c = Backdrops.Compose(kind, seed)!;
            Assert.Equal(kind, c.Recipe);
            Assert.Equal(palette, c.Palette);
        }
    }

    [Fact]
    public void TheSeedPicksARecipeInTurnAndAlwaysAComposedOne()
    {
        BackdropKind[] recipes = [BackdropKind.Void, BackdropKind.Hole, BackdropKind.Pair, BackdropKind.Planet, BackdropKind.Ash];
        for (var seed = 1; seed <= 10; seed++) Assert.Equal(recipes[(seed - 1) % 5], Backdrops.Compose(BackdropKind.Seeded, seed)!.Recipe);
        foreach (var seed in new[] { 0, -1, -12, int.MinValue, int.MaxValue })
        {
            Assert.Contains(Backdrops.Compose(BackdropKind.Seeded, seed)!.Recipe, recipes);
        }
    }

    [Fact]
    public void ASeedAlwaysComposesTheSameSky()
    {
        var a = Backdrops.Compose(BackdropKind.Seeded, 4242)!;
        var b = Backdrops.Compose(BackdropKind.Seeded, 4242)!;
        Assert.Equal(a.Recipe, b.Recipe);
        Assert.Equal(a.Palette, b.Palette);
        Assert.Equal(a.Layout.Angles, b.Layout.Angles);
        Assert.Equal(a.Layout.Shifts, b.Layout.Shifts);
        Assert.Equal(a.Layout.Spot, b.Layout.Spot);
    }

    [Fact]
    public void SeedsSpreadOverTheColorsAndSpots()
    {
        var palettes = new HashSet<BackdropPalette>();
        var spots = new HashSet<int>();
        for (var seed = 1; seed <= 200; seed++)
        {
            var c = Backdrops.Compose(BackdropKind.Seeded, seed)!;
            palettes.Add(c.Palette);
            spots.Add(c.Layout.Spot);
            Assert.All(c.Layout.Angles, a => Assert.InRange(a, -35 * Math.PI / 180, 35 * Math.PI / 180));
            Assert.All(c.Layout.Shifts, s => { Assert.InRange(s.X, 0, 1280); Assert.InRange(s.Y, 0, 720); });
        }
        Assert.Equal(6, palettes.Count);
        Assert.Equal(Backdrops.Spots, spots.Count);
    }

    /// <summary>The workshop's layoutOf and paletteOf, run by node on these seeds.</summary>
    [Theory]
    [InlineData(1, -0.247135821923, 0.271860687842, -0.109401158506, -0.00090403595, 81.194979586, 92.262322312, 391.271061483, 412.160823016, 0, 4)]
    [InlineData(7, -0.289137755243, 0.505582739146, 0.1936334902, -0.291919327037, 830.118479519, 608.222969607, 565.431953336, 278.347340021, 2, 0)]
    [InlineData(12, -0.50234832488, 0.411026110661, 0.4517283353, 0.364951059055, 36.24267401, 635.974923296, 1206.91754755, 283.062186708, 3, 2)]
    [InlineData(123456789, 0.569651813172, -0.563719533497, 0.085644965256, 0.236429870692, 1278.388901948, 608.779711709, 15.736340888, 450.383231216, 1, 3)]
    [InlineData(-5, 0.57489764804, -0.361567206245, 0.027354235675, 0.371979870521, 923.753459288, 227.46951464, 786.066123613, 300.003506346, 5, 0)]
    [InlineData(1000000000, -0.261649997774, -0.543528046387, -0.197103609502, -0.609043383821, 80.300116576, 272.283355944, 117.134564573, 22.852567333, 2, 1)]
    public void DrawsAsTheWorkshopDid(int seed, double a0, double a1, double a2, double a3, double x0, double y0, double x3, double y3, int spot, int palette)
    {
        var c = Backdrops.Compose(BackdropKind.Seeded, seed)!;
        double[] angles = [a0, a1, a2, a3];
        for (var i = 0; i < 4; i++) Assert.Equal(angles[i], c.Layout.Angles[i], 1e-11);
        Assert.Equal(x0, c.Layout.Shifts[0].X, 1e-8);
        Assert.Equal(y0, c.Layout.Shifts[0].Y, 1e-8);
        Assert.Equal(x3, c.Layout.Shifts[3].X, 1e-8);
        Assert.Equal(y3, c.Layout.Shifts[3].Y, 1e-8);
        Assert.Equal(spot, c.Layout.Spot);
        Assert.Equal((BackdropPalette)palette, c.Palette);
    }
}
