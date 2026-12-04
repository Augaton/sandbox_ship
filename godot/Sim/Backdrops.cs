// The battle backdrops, in turn (not in the web version): the game's first sky, five skies composed
// from the layers of Foozle's Void Environment pack, then one that the battle's seed composes. Each
// battle takes the next one. Here, which sky and where its parts stand; Game/scripts/Battle/Backdrop.cs
// draws it, and Game/scripts/Core/Settings.cs keeps the turn between sessions.
namespace SandboxShip.Sim;

/// <summary>
/// The backdrops in the order they take turns, by the letters of the workshop that chose them:
/// A Today, G Void, H Hole, I Pair, J Planet, K Ash, L Seeded.
/// </summary>
public enum BackdropKind { Today, Void, Hole, Pair, Planet, Ash, Seeded }

/// <summary>The colors a composed sky is painted in: the pack's own (Origin), or one of five others.</summary>
public enum BackdropPalette { Origin, Night, Ember, Abyss, Ash, Aubergine }

/// <summary>
/// What a seed decides in a composed sky: each tiled layer's angle in radians, far to near (shadows,
/// shadows 2, stars, stars 2), its starting point in the tile's pixels, and the spot the pieces start from.
/// </summary>
public sealed record BackdropLayout(double[] Angles, (double X, double Y)[] Shifts, int Spot);

/// <summary>A composed sky: its recipe (Void to Ash, never Today or Seeded), its colors and its layout.</summary>
public sealed record BackdropComposition(BackdropKind Recipe, BackdropPalette Palette, BackdropLayout Layout);

public static class Backdrops
{
    /// <summary>The letters of the backdrops, in turn order: the one of BackdropKind k is Letters[(int)k].</summary>
    public const string Letters = "AGHIJKL";

    /// <summary>Where the spots the pieces stand on are counted from: as many as Backdrop.cs offers.</summary>
    public const int Spots = 6;

    const int Count = 7;
    static readonly BackdropKind[] Recipes = [BackdropKind.Void, BackdropKind.Hole, BackdropKind.Pair, BackdropKind.Planet, BackdropKind.Ash];

    /// <summary>The backdrop of this turn; any number is a turn, a negative or a large one included.</summary>
    public static BackdropKind At(int turn) => (BackdropKind)Mod(turn, Count);

    /// <summary>The turn after this one, always within 0 to 6.</summary>
    public static int Next(int turn) => (Mod(turn, Count) + 1) % Count;

    /// <summary>The backdrop of a letter, either case; null for any other text.</summary>
    public static BackdropKind? FromLetter(string text) =>
        text.Length == 1 && Letters.IndexOf(char.ToUpperInvariant(text[0])) is var i and >= 0 ? (BackdropKind)i : null;

    /// <summary>
    /// The sky a backdrop draws in a battle of this seed: null for Today, which composes nothing. Seeded
    /// takes its recipe and its colors from the seed; the others keep their own colors.
    /// </summary>
    public static BackdropComposition? Compose(BackdropKind kind, int seed)
    {
        if (kind == BackdropKind.Today) return null;
        var recipe = kind == BackdropKind.Seeded ? Recipes[Mod(unchecked(seed - 1), Recipes.Length)] : kind;
        var palette = kind == BackdropKind.Seeded
            ? (BackdropPalette)((int)(Draws(unchecked(7 * seed + 3))() * 6) % 6)
            : recipe switch
            {
                BackdropKind.Void => BackdropPalette.Origin,
                BackdropKind.Hole => BackdropPalette.Night,
                BackdropKind.Pair => BackdropPalette.Ember,
                BackdropKind.Planet => BackdropPalette.Abyss,
                _ => BackdropPalette.Ash,
            };
        return new(recipe, palette, Layout(seed));
    }

    /// <summary>
    /// The layout of a seed: four angles within ±35°, four starting points within two tiles of
    /// 640×360, then the pieces' first spot, drawn in that order.
    /// </summary>
    public static BackdropLayout Layout(int seed)
    {
        var next = Draws(unchecked(1000 + seed));
        var angles = new double[4];
        for (var i = 0; i < 4; i++) angles[i] = (next() - 0.5) * 70 * Math.PI / 180;
        var shifts = new (double, double)[4];
        for (var i = 0; i < 4; i++) shifts[i] = (next() * 640 * 2, next() * 360 * 2);
        return new(angles, shifts, (int)(next() * Spots));
    }

    /// <summary>
    /// Draws in [0, 1) from a well-mixed seed, as the workshop drew them: fed seeds in a row, the plain
    /// multiplicative generator would give values in a row. Integer arithmetic only, so every machine
    /// draws the same.
    /// </summary>
    public static Func<double> Draws(int seed)
    {
        var h = unchecked((uint)seed ^ 0x9e3779b9u);
        h = unchecked(h * 0x85ebca6bu);
        h = unchecked((h ^ (h >> 13)) * 0xc2b2ae35u);
        h ^= h >> 16;
        long x = h % 2147483646 + 1;
        return () => (x = x * 16807 % 2147483647) / 2147483647.0;
    }

    static int Mod(int a, int m) => (a % m + m) % m;
}
