using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;

namespace SandboxShip.Battle;

public partial class Backdrop(BackdropKind kind, int seed, Vector2 mapMiddle, bool bare = false, bool clearLeft = false) : CanvasLayer
{
    static readonly Vector2[] Spots = [new(420, -190), new(-450, 230), new(-430, -200), new(440, 215), new(120, -290), new(-540, 20)];
    static readonly Vector2 Reference = new(1280, 800);

    readonly record struct Part(CanvasItem Node, Action<Vector2, float, Vector2> Place);

    readonly List<Part> parts = [];

    public override void _Ready()
    {
        Layer = -1;
        var c = Backdrops.Compose(kind, seed);
        var layout = c?.Layout ?? Backdrops.Layout(seed);
        var recipe = c?.Recipe ?? BackdropKind.Today;
        var paint = bare ? Cosmos.Paints[BackdropPalette.Night] with { Light = 0.85f, Density = 1.15f } : c is null ? Cosmos.Dawn : Cosmos.Paints[c.Palette];
        Tiled(Cosmos.Nebula(paint, seed), 0.02, layout.Shifts[0], null);
        Tiled(Cosmos.Stars(paint, seed + 1, 34, 0.3f), 0.035, layout.Shifts[1], Cosmos.Twinkle(34, Pulse));
        if (!bare) Bodies(recipe, paint, layout.Spot);
        Tiled(Cosmos.Nebula(paint, seed + 2, wisps: true), 0.06, layout.Shifts[2], null);
        Tiled(Cosmos.Stars(paint, seed + 3, 22, 0.24f), 0.1, layout.Shifts[3], Cosmos.Twinkle(22, Pulse));
    }

    static float Pulse => Settings.Current.ReduceMotion ? 0 : 0.45f;

    Vector2 sunAt = new(-430, -200);

    void Bodies(BackdropKind recipe, SkyPaint paint, int spot)
    {
        switch (recipe)
        {
            case BackdropKind.Today:
                Sun(paint.Hot.Lerp(paint.Star, 0.4f), 620, 0.05f, 0.022, new(-430, -200));
                Globe(PlanetKind.Terran, 105, 0.045, new(400, -170));
                Globe(PlanetKind.Barren, 20, 0.06, new(235, -255));
                break;
            case BackdropKind.Void:
                Sun(paint.Star, 460, 0.045f, 0.022, Spots[spot % Spots.Length]);
                Globe(PlanetKind.Gas, 92, 0.045, Spots[(spot + 1) % Spots.Length], true, paint.Hot);
                break;
            case BackdropKind.Hole:
                sunAt = Spots[spot % Spots.Length];
                Body(Cosmos.Hole(new Color("#ffb060"), paint.Body, 560, seed), 560, 0.025, Spots[spot % Spots.Length]);
                Globe(PlanetKind.Ice, 44, 0.05, Spots[(spot + 1) % Spots.Length]);
                break;
            case BackdropKind.Pair:
                Sun(new Color("#a8c8ff"), 380, 0.05f, 0.024, Spots[spot % Spots.Length] + new Vector2(-150, 105));
                Sun(paint.Hot, 760, 0.075f, 0.02, Spots[spot % Spots.Length]);
                Globe(PlanetKind.Lava, 72, 0.05, Spots[(spot + 2) % Spots.Length]);
                break;
            case BackdropKind.Planet:
                Sun(paint.Star, 380, 0.04f, 0.02, Spots[spot % Spots.Length]);
                Globe(PlanetKind.Gas, 165, 0.035, Spots[(spot + 1) % Spots.Length], true);
                Globe(PlanetKind.Ocean, 34, 0.055, Spots[(spot + 1) % Spots.Length] * new Vector2(0.35f, 1.2f));
                break;
            default:
                Sun(paint.Star, 340, 0.035f, 0.02, Spots[spot % Spots.Length]);
                Globe(PlanetKind.Barren, 135, 0.035, Spots[(spot + 1) % Spots.Length]);
                Globe(PlanetKind.Desert, 30, 0.055, Spots[(spot + 2) % Spots.Length]);
                break;
        }
    }

    void Sun(Color tint, float size, float core, double factor, Vector2 at)
    {
        sunAt = at;
        Body(Cosmos.Sun(tint, size, core, seed), size, factor, at);
    }

    void Body(Sprite2D s, float size, double factor, Vector2 at)
    {
        if (clearLeft && at.X < 0)
        {
            s.Free();
            return;
        }
        AddChild(s);
        parts.Add(new Part(s, (shift, zoom, view) =>
        {
            var z = LayerZoom(zoom, factor) * Fit(view);
            s.Position = OnLayer(at * view / Reference, shift, factor, LayerZoom(zoom, factor), view);
            s.Scale = Vector2.One * (float)(size * z);
        }));
    }

    void Globe(PlanetKind look, double radius, double factor, Vector2 at, bool ringed = false, Color? hue = null)
    {
        var p = new PlanetGlobe(look, seed, ringed, hue);
        p.Size(radius);
        p.LitFrom((sunAt - at).Normalized() * 0.86f);
        Body(p, p.Scale.X, factor, at);
    }

    static double Fit(Vector2 view) => Math.Max(1, view.Y / 900);

    static double LayerZoom(float zoom, double factor) => Math.Pow(zoom, Math.Sqrt(factor));

    static Vector2 OnLayer(Vector2 at, Vector2 shift, double factor, double z, Vector2 view) =>
        view / 2 + (at - shift * (float)factor) * (float)z;

    void Tiled(SubViewport picture, double factor, (double X, double Y) start, Material? material)
    {
        AddChild(picture);
        var s = new Sprite2D { Texture = picture.GetTexture(), RegionEnabled = true, TextureFilter = Cosmos.Filter, TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled, Material = material };
        AddChild(s);
        var origin = new Vector2((float)start.X, (float)start.Y);
        parts.Add(new Part(s, (shift, zoom, view) =>
        {
            var texel = Math.Max(2, (int)Math.Ceiling(view.X / Cosmos.Tile)) * Cosmos.Tile / (float)picture.Size.X;
            var scale = (float)(LayerZoom(zoom, factor) * texel);
            var side = view / scale;
            s.Position = view / 2;
            s.Scale = new Vector2(scale, scale);
            s.RegionRect = new Rect2(origin * picture.Size.X / Cosmos.Tile + shift * (float)(factor / texel) - side / 2, side);
        }));
    }

    public void Sync(Vector2 center, float zoom)
    {
        var view = GetViewport().GetVisibleRect().Size;
        var shift = center - mapMiddle;
        foreach (var p in parts) p.Place(shift, zoom, view);
    }
}
