// Parallax layers behind the battle, on their own canvas layer so that zoom leaves them nearly alone.
// The battle's backdrop takes its turn (Sim/Backdrops.cs): Today's sky is a port of
// src/scenes/BackgroundScene.ts; the others are composed from the layers of Foozle's Void Environment
// pack (assets/backdrops, cut from the pack), as the backdrop workshop drew them.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;

namespace SandboxShip.Battle;

public partial class Backdrop(BackdropKind kind, int seed, Vector2 mapMiddle) : CanvasLayer
{
    /// <summary>On-screen size of Today's planet, in pixels.</summary>
    const double PlanetSize = 190;

    // ---- What the composed skies are made of. The pack's ground is three flat colors (the solid layer,
    // and two shadow layers drawn in one color each, only their alpha changing) and its big stars one
    // hue in three shades: any palette fits them without redrawing a pixel.

    sealed record Paint(Color Ground, Color Light, Color Dark, Color? Star, bool Grey = false);

    static readonly Dictionary<BackdropPalette, Paint> Paints = new()
    {
        [BackdropPalette.Origin] = new(new("#2e222f"), new("#3d243f"), new("#24222f"), null),
        [BackdropPalette.Night] = new(new("#0c1324"), new("#203763"), new("#060a14"), new("#a8c8ff")),
        [BackdropPalette.Ember] = new(new("#1a0f0d"), new("#432016"), new("#0e0707"), new("#ff9a4a")),
        [BackdropPalette.Abyss] = new(new("#081719"), new("#15403d"), new("#030b0c"), new("#5fe0c8")),
        [BackdropPalette.Ash] = new(new("#14161b"), new("#2a2f39"), new("#0a0b0e"), new("#c8ccd4"), true),
        [BackdropPalette.Aubergine] = new(new("#191120"), new("#36203f"), new("#0e0a13"), new("#ff7fb0")),
    };

    /// <summary>How a tiled layer is painted: in the palette's light or dark shadow color, or as stars (grey in an ashen palette).</summary>
    enum Coat { Light, Dark, Stars }

    /// <summary>
    /// The tiled layers, far to near, each turned by the layout's angle: parallax, size against
    /// TileScale, frames (each its own picture, `-0` to `-8`: a region repeats a whole texture), how it
    /// is painted. The shadows' pictures hold four tiles, every other one mirrored: the 640×360 tile
    /// then stops reading as wallpaper, and the block still repeats without a seam.
    /// </summary>
    static readonly (string File, double Factor, double Size, int Frames, Coat Coat)[] Tiles =
    [
        ("fz-shadows", 0.012, 1, 1, Coat.Light),
        ("fz-shadows2", 0.025, 1.5, 1, Coat.Dark),
        ("fz-stars", 0.05, 1, Frames, Coat.Stars),
        ("fz-stars2", 0.09, 1.5, 1, Coat.Stars),
    ];

    const double TileScale = 2;
    /// <summary>Frames in the pack's animated strips (the stars and every piece), and how many a second they show.</summary>
    const int Frames = 9;
    const double Fps = 6;

    /// <summary>
    /// The single pieces, each cut to the box all its frames fit in: their middle within that box,
    /// and whether they are one hue that a palette's star color replaces.
    /// </summary>
    static readonly Dictionary<string, (Vector2 Middle, bool Hue)> Shapes = new()
    {
        ["fz-bigstar"] = (new(148, 148), true),
        ["fz-bigstar2"] = (new(91, 90), true),
        ["fz-hole"] = (new(46, 46), false),
        ["fz-rotary"] = (new(54.5f, 38.5f), false),
        ["fz-rotary2"] = (new(13.5f, 17.5f), false),
    };

    /// <summary>
    /// Where pieces stand, from the middle of a 1280×800 view (stretched with the view): near its
    /// edges, never behind the middle of the fight. The layout's Spot says which one comes first.
    /// </summary>
    static readonly Vector2[] Spots = [new(470, -250), new(-480, 250), new(-470, -240), new(480, 245), new(40, -320), new(-560, 20)];
    static readonly Vector2 Reference = new(1280, 800);

    /// <summary>A piece in a recipe: its parallax, its spot after the layout's, its scale, whether the palette's star color tints it, its offset from the spot.</summary>
    sealed record Piece(string File, double Factor, int Spot, double Scale, bool StarTint, Vector2 Offset = default);

    /// <summary>The recipes: how light the sky stays (a dark veil over the rest) and its pieces. Planet adds the pack's planet.</summary>
    static readonly Dictionary<BackdropKind, (double Light, Piece[] Pieces)> Recipes = new()
    {
        [BackdropKind.Void] = (0.8, [new("fz-bigstar", 0.02, 0, 2, true), new("fz-rotary", 0.05, 1, 2, false)]),
        [BackdropKind.Hole] = (1, [new("fz-hole", 0.015, 0, 5, false), new("fz-bigstar2", 0.03, 1, 1.25, true)]),
        [BackdropKind.Pair] = (1, [new("fz-bigstar", 0.02, 0, 2.5, true), new("fz-bigstar2", 0.022, 0, 1.6, true, new(-150, 110)), new("fz-rotary2", 0.05, 2, 3, false)]),
        [BackdropKind.Planet] = (1, [new("fz-rotary", 0.05, 0, 2, false)]),
        [BackdropKind.Ash] = (1, []),
    };

    /// <summary>The pack's planet in the Planet recipe: parallax, spot after the layout's, on-screen size in pixels.</summary>
    const double PlanetFactor = 0.03, BigPlanetSize = 384;
    const int PlanetSpot = 1;

    /// <summary>How a layer or a piece is recolored: as drawn, in a hue, in grey, or its alpha painted in one color.</summary>
    const int AsDrawn = 0, Hue = 1, Grey = 2, Mask = 3;

    /// <summary>
    /// The one shader of the composed skies, on layers and pieces alike: a texel, recolored as the
    /// workshop's canvas did (W3C compositing, painted over the texel then cut to its alpha), then
    /// darkened toward the veil, which the blending carries through as a veil drawn over all would
    /// be. The layers' turning, scaling and tiling stay in their vertices: computed for each pixel of
    /// four full-view layers, they cost a weak graphics chip (HD 620) 2.5 ms a frame at 1920×1080.
    /// </summary>
    const string LookCode = """
        shader_type canvas_item;
        uniform int look;
        uniform vec3 tint;
        uniform float light = 1.0;
        uniform vec3 veil;
        float lum(vec3 c) { return dot(c, vec3(0.3, 0.59, 0.11)); }
        // The 'color' blend: the hue and saturation of c, the luminosity l.
        vec3 set_lum(vec3 c, float l) {
            c += l - lum(c);
            float m = lum(c);
            float lo = min(min(c.r, c.g), c.b);
            float hi = max(max(c.r, c.g), c.b);
            if (lo < 0.0) c = m + (c - m) * m / (m - lo);
            if (hi > 1.0) c = m + (c - m) * (1.0 - m) / (hi - m);
            return c;
        }
        void fragment() {
            vec4 c = texture(TEXTURE, UV);
            if (look == 3) c.rgb = tint;
            else if (look != 0) {
                // 1: the texel's shades in the hue of tint; 2: in grey (a 'saturation' blend with mid grey).
                vec3 over = look == 1 ? tint : vec3(128.0 / 255.0);
                vec3 blend = look == 1 ? set_lum(tint, lum(c.rgb)) : vec3(lum(c.rgb));
                c.rgb = mix(over, blend, c.a);
            }
            COLOR = vec4(mix(veil, c.rgb, light), c.a);
        }
        """;

    /// <summary>The color a sky less than fully light darkens toward.</summary>
    static readonly Color Veil = new(3 / 255f, 4 / 255f, 10 / 255f);

    // ---- Today's sky.
    readonly List<(Sprite2D Sprite, double Factor, float TileScale)> layers = [];
    Sprite2D? decor;
    Node2D? planet;

    // ---- A composed sky: its parts, far to near.

    /// <summary>A part of a composed sky and how it follows the camera: (camera off the map's middle, zoom, view size, frame).</summary>
    readonly record struct Part(CanvasItem Node, Action<Vector2, float, Vector2, int> Place);

    readonly List<Part> parts = [];
    double time;

    public override void _Ready()
    {
        Layer = -1;
        if (Backdrops.Compose(kind, seed) is { } c) Compose(c);
        else Today();
    }

    public override void _Process(double delta) => time += delta;

    void Today()
    {
        foreach (var (key, factor) in Assets.BackdropTiles)
        {
            var tex = Assets.Frame(key);
            // Small pixel-art layers are doubled so that their stars do not look like dust.
            var scale = tex.GetWidth() < 512 ? 2f : 1f;
            var s = new Sprite2D
            {
                Texture = tex, Centered = false, RegionEnabled = true, TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
                Scale = new Vector2(scale, scale),
            };
            AddChild(s);
            layers.Add((s, factor, scale));
        }
        if (Assets.BackdropDecor is string d)
        {
            decor = new Sprite2D { Texture = Assets.Frame(d), Scale = new Vector2(0.6f, 0.6f), Modulate = new Color(1, 1, 1, 0.45f) };
            AddChild(decor);
        }
        var key2 = Assets.Planet;
        var size = (float)(PlanetSize / Assets.OpaqueSize(key2));
        if (Assets.Frames(key2) > 1)
        {
            var a = new AnimatedSprite2D { SpriteFrames = Assets.Anim(key2, true, 8), Scale = new Vector2(size, size) };
            a.Play();
            planet = a;
        }
        else planet = new Sprite2D { Texture = Assets.Frame(key2), Scale = new Vector2(size, size) };
        AddChild(planet);
    }

    /// <summary>
    /// The sky far to near: its ground, then layers and pieces in order of parallax (a layer before a
    /// piece at the same parallax). A sky less than fully light darkens each of them toward the veil.
    /// </summary>
    void Compose(BackdropComposition c)
    {
        var paint = Paints[c.Palette];
        var (light, pieces) = Recipes[c.Recipe];
        var shader = new Shader { Code = LookCode };
        // A flat color under all, which lets the pointer through to the battle.
        var ground = new ColorRect { Color = Veil.Lerp(paint.Ground, (float)light), MouseFilter = Control.MouseFilterEnum.Ignore };
        Add(new Part(ground, (_, _, view, _) => ground.Size = view));
        // A tile's index, or -1 with the piece, or -1 without one for the pack's planet.
        var items = Enumerable.Range(0, Tiles.Length).Select(i => (Tiles[i].Factor, Tile: i, Piece: (Piece?)null))
            .Concat(pieces.Select(p => (p.Factor, Tile: -1, Piece: (Piece?)p)))
            .Concat(c.Recipe == BackdropKind.Planet ? [(PlanetFactor, -1, null)] : Array.Empty<(double, int, Piece?)>())
            .OrderBy(x => x.Item1);
        foreach (var (_, tile, p) in items)
        {
            Add(tile >= 0 ? Tiled(shader, tile, c.Layout, paint, light) : p is not null ? Single(shader, p, c.Layout, paint, light) : BigPlanet(shader, c.Layout, light));
        }
    }

    void Add(Part p)
    {
        AddChild(p.Node);
        parts.Add(p);
    }

    static Texture2D Picture(string file) => GD.Load<Texture2D>($"res://assets/backdrops/{file}.png");

    /// <summary>How much a layer at this parallax follows the battle's zoom: the farther, the less.</summary>
    static double LayerZoom(float zoom, double factor) => Math.Pow(zoom, Math.Sqrt(factor));

    /// <summary>Where a point `at` from the view's middle on a layer stands on screen, the camera `shift` off the map's middle.</summary>
    static Vector2 OnLayer(Vector2 at, Vector2 shift, double factor, double z, Vector2 view) =>
        view / 2 + (at - shift * (float)factor) * (float)z;

    static Vector2 Spot(int i, Vector2 view) => Spots[i % Spots.Length] * view / Reference;

    /// <summary>
    /// A tiled layer: a sprite turned about the view's middle, wide enough to cover the view at any
    /// angle, its region repeating the tile so that `origin`, the tile pixel at the view's middle,
    /// follows the camera.
    /// </summary>
    Part Tiled(Shader shader, int i, BackdropLayout layout, Paint paint, double light)
    {
        var (file, factor, size, frames, coat) = Tiles[i];
        Texture2D[] pictures = frames > 1 ? [.. Enumerable.Range(0, frames).Select(f => Picture($"{file}-{f}"))] : [Picture(file)];
        var (look, tint) = coat switch
        {
            Coat.Light => (Mask, paint.Light),
            Coat.Dark => (Mask, paint.Dark),
            _ => (paint.Grey ? Grey : AsDrawn, Colors.Black),
        };
        var s = new Sprite2D
        {
            Texture = pictures[0], RegionEnabled = true, TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
            Rotation = (float)layout.Angles[i], Material = Look(shader, look, tint, light),
        };
        var (cos, sin) = (Math.Cos(layout.Angles[i]), Math.Sin(layout.Angles[i]));
        var (sx, sy) = layout.Shifts[i];
        var k = size * TileScale;
        var shown = 0;
        return new Part(s, (shift, zoom, view, frame) =>
        {
            var scale = (float)(LayerZoom(zoom, factor) * k);
            // The camera's offset in the turned layer, in the tile's pixels, plus the seed's starting point.
            var (dx, dy) = (shift.X * factor, shift.Y * factor);
            var origin = new Vector2((float)((dx * cos + dy * sin) / k + sx), (float)((-dx * sin + dy * cos) / k + sy));
            var side = view.Length() / scale;
            s.Position = view / 2;
            s.Scale = new Vector2(scale, scale);
            s.RegionRect = new Rect2(origin - new Vector2(side, side) / 2, side, side);
            if (frame != shown && frames > 1) s.Texture = pictures[shown = frame];
        });
    }

    /// <summary>The material of a layer or a piece recolored or darkened; null for one shown as drawn.</summary>
    static ShaderMaterial? Look(Shader shader, int look, Color tint, double light)
    {
        if (look == AsDrawn && light >= 1) return null;
        var m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("look", look);
        m.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
        m.SetShaderParameter("light", (float)light);
        m.SetShaderParameter("veil", new Vector3(Veil.R, Veil.G, Veil.B));
        return m;
    }

    Part Single(Shader shader, Piece p, BackdropLayout layout, Paint paint, double light)
    {
        var (middle, hue) = Shapes[p.File];
        var tex = Picture(p.File);
        var (w, h) = (tex.GetWidth() / Frames, tex.GetHeight());
        var star = p.StarTint ? paint.Star : null;
        var look = !hue ? AsDrawn : star is not null ? Hue : paint.Grey ? Grey : AsDrawn;
        var s = new Sprite2D
        {
            Texture = tex, Centered = false, RegionEnabled = true, Offset = -middle, Material = Look(shader, look, star ?? Colors.Black, light),
        };
        var spot = layout.Spot + p.Spot;
        return new Part(s, (shift, zoom, view, frame) =>
        {
            var z = LayerZoom(zoom, p.Factor);
            s.Position = OnLayer(Spot(spot, view) + p.Offset, shift, p.Factor, z, view);
            s.Scale = Vector2.One * (float)(p.Scale * z);
            s.RegionRect = new Rect2(frame * w, 0, w, h);
        });
    }

    Part BigPlanet(Shader shader, BackdropLayout layout, double light)
    {
        var key = Assets.Planet;
        var a = new AnimatedSprite2D { SpriteFrames = Assets.Anim(key, true, 8), Material = Look(shader, AsDrawn, Colors.Black, light) };
        if (!Settings.Current.ReduceMotion) a.Play();
        var size = BigPlanetSize / Assets.Frame(key).GetWidth();
        var spot = layout.Spot + PlanetSpot;
        return new Part(a, (shift, zoom, view, _) =>
        {
            var z = LayerZoom(zoom, PlanetFactor);
            a.Position = OnLayer(Spot(spot, view), shift, PlanetFactor, z, view);
            a.Scale = Vector2.One * (float)(size * z);
        });
    }

    /// <summary>
    /// Follows the battle camera: the middle of the view in the world, and its zoom. Today's sky only
    /// scrolls; a composed one also follows the zoom a little, the farther a layer the less, and its
    /// stars and pieces turn through their frames unless the player asked for calmer motion.
    /// </summary>
    public void Sync(Vector2 center, float zoom)
    {
        var view = GetViewport().GetVisibleRect().Size;
        if (parts.Count == 0)
        {
            var scroll = center - view / 2;
            foreach (var (s, factor, scale) in layers) s.RegionRect = new Rect2(scroll * (float)factor / scale, view / scale);
            decor?.SetPosition(new Vector2(view.X * 0.25f, view.Y * 0.6f) - scroll * 0.04f);
            planet?.Position = new Vector2(view.X * 0.7f, view.Y * 0.3f) - scroll * 0.08f;
            return;
        }
        var frame = Settings.Current.ReduceMotion ? 0 : (int)(time * Fps) % Frames;
        var shift = center - mapMiddle;
        foreach (var p in parts) p.Place(shift, zoom, view, frame);
    }
}
