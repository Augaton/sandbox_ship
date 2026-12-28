// The stage behind the choice of a mode: a starry sky over the whole window, the scene of the mode
// picked (Ui/ModeScenes.cs) scaled to the room the list and the text leave it, the veils they are
// read on, then the scene's words, clear of the veils. It covers the fight behind the menu.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public sealed partial class ModeStage : Control
{
    /// <summary>Seconds between two drawings of the scene: ships, routes and shots need no more to look alive.</summary>
    const double Beat = 0.05;
    const double FadeIn = 0.28;
    /// <summary>How far the veils fade out: past the list, over the text.</summary>
    const float ListFade = 150, TextFade = 90;

    static readonly PlanetKind[] Kinds = [PlanetKind.Terran, PlanetKind.Desert, PlanetKind.Lava, PlanetKind.Gas, PlanetKind.Ice, PlanetKind.Ocean];
    const float PlanetRadius = 34;
    static readonly SkyPaint Paint = Cosmos.Paints[BackdropPalette.Night] with { Light = 0.9f };
    readonly SubViewport nebula = Cosmos.Nebula(Paint, 11), stars = Cosmos.Stars(Paint, 12, 34, 0.3f);

    /// <summary>The scene: what lies under it, on `ground`, with the planets that turn by themselves (PlanetGlobe), then the ships.</summary>
    readonly Control ground, picture, veils, words;
    /// <summary>The planets of the scene and their pieces.</summary>
    readonly List<(PlanetGlobe Ball, ScenePiece Piece)> balls = [];
    ModeScene? scene;
    /// <summary>Where the scene goes, the list's right edge, the text's top.</summary>
    Rect2 room;
    float wall, sill;
    double beat;
    Tween? fading, lifting;

    public ModeStage()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = Cosmos.Filter;
        TextureRepeat = TextureRepeatEnum.Enabled;
        ClipContents = true;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(nebula);
        AddChild(stars);
        ground = Layer(DrawGround);
        picture = Layer(DrawScene);
        veils = Layer(DrawVeils);
        words = Layer(DrawWords);
        words.TextureFilter = TextureFilterEnum.Linear;
    }

    Control Layer(Action draw)
    {
        var c = new Control { MouseFilter = MouseFilterEnum.Ignore };
        c.SetAnchorsPreset(LayoutPreset.FullRect);
        c.Draw += draw;
        AddChild(c);
        return c;
    }

    /// <summary>Whether it hides all that is behind.</summary>
    public bool Covers => Visible && Modulate.A >= 1;

    /// <summary>The room the screen leaves: the scene's, the list's right edge and the text's top, which the veils go by.</summary>
    public void Lay(Rect2 room, float wall, float sill)
    {
        (this.room, this.wall, this.sill) = (room, wall, sill);
        veils.QueueRedraw();
        Redraw();
    }

    /// <summary>Puts a scene on, fading in; at once with calmer motion asked for.</summary>
    public void Play(ModeScene next)
    {
        scene = next;
        picture.TextureFilter = Assets.Filter(Assets.ShipLook(Faction.Nairan, ShipClass.Frigate).Layers[0].Key);
        Planets(next);
        Redraw();
        fading?.Kill();
        ground.Modulate = picture.Modulate = words.Modulate = Colors.White;
        if (Settings.Current.ReduceMotion || !IsInsideTree()) return;
        ground.Modulate = picture.Modulate = words.Modulate = Colors.White with { A = 0 };
        fading = CreateTween().SetParallel();
        foreach (var part in new[] { ground, picture, words }) fading.TweenProperty(part, "modulate:a", 1.0, FadeIn);
    }

    /// <summary>The planets of a scene as balls that turn, each of its kind.</summary>
    void Planets(ModeScene next)
    {
        foreach (var (ball, _) in balls) ball.QueueFree();
        balls.Clear();
        for (var i = 0; i < next.Pieces.Length; i++)
        {
            if (next.Pieces[i] is not { Kind: PieceKind.Planet } p) continue;
            var ball = new PlanetGlobe(Kinds[p.Tint], i * 5 + 2, Kinds[p.Tint] == PlanetKind.Gas);
            ground.AddChild(ball);
            balls.Add((ball, p));
        }
    }

    void Redraw()
    {
        ground.QueueRedraw();
        picture.QueueRedraw();
        words.QueueRedraw();
    }

    /// <summary>Comes over the fight, or leaves it to be seen.</summary>
    public void Raise(bool up, double seconds)
    {
        lifting?.Kill();
        if (seconds <= 0)
        {
            Modulate = Colors.White;
            Visible = up;
            return;
        }
        if (up == Visible && (!up || Modulate.A >= 1)) return;
        if (!Visible) Modulate = Colors.White with { A = 0 };
        Visible = true;
        lifting = CreateTween();
        lifting.TweenProperty(this, "modulate:a", up ? 1.0 : 0.0, seconds);
        if (!up) lifting.TweenCallback(Callable.From(Hide));
    }

    public override void _Process(double delta)
    {
        if (!Visible || Settings.Current.ReduceMotion || (beat += delta) < Beat) return;
        beat = 0;
        ground.QueueRedraw();
        picture.QueueRedraw();
    }

    // The sky.

    public override void _Draw()
    {
        var wide = Math.Max(2, (int)Math.Ceiling(Size.X / Cosmos.Tile)) * Cosmos.Tile;
        foreach (var layer in new[] { nebula, stars })
        {
            var scale = wide / (float)layer.Size.X;
            DrawSetTransform(Vector2.Zero, 0, new Vector2(scale, scale));
            DrawTextureRect(layer.GetTexture(), new Rect2(Vector2.Zero, Size / scale), true);
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // The scene.

    static Color Ink(SceneInk ink) => ink switch
    {
        SceneInk.You => Palette.Of(Faction.Nairan),
        SceneInk.Foe => Palette.Of(Faction.Klaed),
        SceneInk.Wild => Palette.Of(Faction.Errant),
        SceneInk.Order => Palette.Accent,
        _ => Palette.Hex(0x4a5a74),
    };

    /// <summary>The scene's size against the space it is laid out in; 0 without room for it.</summary>
    float Fit => Math.Max(0, Math.Min(room.Size.X / ModeScenes.Width, room.Size.Y / ModeScenes.Height));

    /// <summary>Where a point of the scene is on the screen, the scene in the middle of its room.</summary>
    Vector2 At(float x, float y) => (room.Position + (room.Size - new Vector2(ModeScenes.Width, ModeScenes.Height) * Fit) / 2).Round() + new Vector2(x, y) * Fit;

    static double Clock => Settings.Current.ReduceMotion ? 0 : Time.GetTicksMsec() / 1000.0;

    /// <summary>What lies under the ships, and where the planets go.</summary>
    void DrawGround()
    {
        var k = Fit;
        foreach (var (ball, p) in balls)
        {
            (ball.Visible, ball.Position) = (k > 0, At(p.X, p.Y));
            if (k > 0) ball.Size(PlanetRadius * p.Scale * k, 1.5);
        }
        if (scene is null || k <= 0) return;
        for (var i = 0; i < scene.Marks.Length; i++) if (scene.Marks[i].Kind is not (MarkKind.Crown or MarkKind.Box)) Under(scene.Marks[i], k, Clock, i);
    }

    void DrawScene()
    {
        var k = Fit;
        if (scene is null || k <= 0) return;
        for (var i = 0; i < scene.Pieces.Length; i++) if (scene.Pieces[i].Kind != PieceKind.Planet) Piece(scene.Pieces[i], k, Clock, i);
        picture.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        foreach (var m in scene.Marks)
        {
            if (m.Kind == MarkKind.Crown) Crown(At(m.X, m.Y), Math.Max(2, MathF.Round(4.5f * k)), Ink(m.Ink));
            else if (m.Kind == MarkKind.Box) picture.DrawRect(new Rect2(At(m.X, m.Y), new Vector2(m.A, m.B) * k), Ink(m.Ink), false, 2);
        }
    }

    void DrawWords()
    {
        if (scene is null || Fit <= 0) return;
        foreach (var tag in scene.Tags) Word(tag, At(tag.X, tag.Y), Fit > 0.7f ? 15 : 13);
    }

    void Piece(ScenePiece p, float k, double t, int i)
    {
        if (!Assets.Has(p.Key)) return;
        // Whole pixels, or the sprite would shimmer.
        var lift = p.Kind == PieceKind.Ship ? (float)Math.Round(-2 + 2 * Math.Cos((t / 6 + i % 3 / 3.0) * Math.Tau)) : 0;
        if (p.Hull is var (race, cls))
        {
            var unit = ModeScenes.Length(cls) * p.Scale * k / (2 * Ships.Defs[cls].Radius * Assets.ShipLook(race, cls).Layers[0].Size);
            ShipArt.Draw(picture, race, cls, At(p.X, p.Y) + new Vector2(0, lift), unit, Mathf.DegToRad(p.Turn - 90), p.Kind != PieceKind.Wreck, p.Kind == PieceKind.Ghost ? 0.5f : 1, p.Kind == PieceKind.Wreck ? 0.32f : 1);
            return;
        }
        var tex = Assets.Frame(p.Key);
        var size = tex.GetSize();
        picture.DrawSetTransform(At(p.X, p.Y), Mathf.DegToRad(p.Turn), new Vector2(p.Scale * k, p.Scale * k));
        picture.DrawTextureRect(tex, new Rect2(-size / 2, size), false);
        if (p.Station is not var (side, level) || Assets.StationLook(side, level) is not { } look) return;
        var world = Assets.OpaqueSize(p.Key) * p.Scale * k / (2 * Station.Radius * look.Layers[0].Size);
        ShipArt.Parts(picture, side, Station.Levels.Take(level).SelectMany(l => l.Hardpoints), At(p.X, p.Y), world, outward: true);
    }

    /// <summary>What lies under the ships.</summary>
    void Under(SceneMark m, float k, double t, int i)
    {
        var color = Ink(m.Ink);
        var from = At(m.X, m.Y);
        var to = At(m.A, m.B);
        switch (m.Kind)
        {
            case MarkKind.Lane:
                ground.DrawLine(from, to, color, 2);
                break;
            case MarkKind.Route or MarkKind.Trail:
                Dashes(from, to, color, (float)(t * 20 % 14));
                if (m.Kind == MarkKind.Trail) break;
                var back = (from - to).Normalized() * 11;
                ground.DrawPolyline([to + back.Rotated(0.5f), to, to + back.Rotated(-0.5f)], color, 2);
                break;
            case MarkKind.Shot:
                // A bolt that flies from the gun to its target, then a rest, each shot in its turn; halfway, with calmer motion asked for.
                var u = Settings.Current.ReduceMotion ? 0.5f : (float)((t / 1.1 + i * 0.37) % 1) / 0.7f;
                if (u > 1) break;
                var way = to - from;
                var bolt = way.Normalized() * Math.Min(way.Length(), 26 * k);
                var tip = from + (way - bolt) * u;
                ground.DrawLine(tip, tip + bolt, color.Lightened(0.45f), 3);
                break;
            case MarkKind.Streak:
                var none = color with { A = 0 };
                ground.DrawPolylineColors([from, to], [none, color.Lightened(0.3f) with { A = 0.7f }], 3);
                break;
            case MarkKind.Ring:
                ground.DrawArc(from, m.A * k, 0, Mathf.Tau, 64, color, 2, true);
                break;
            case MarkKind.Zone:
                // As a beacon in battle (BattleScreen.DrawBeacons).
                ground.DrawCircle(from, m.A * k, color with { A = 0.1f });
                ground.DrawArc(from, m.A * k, 0, Mathf.Tau, 96, color with { A = 0.8f }, 2, true);
                ground.DrawArc(from, 26 * k, 0, Mathf.Tau, 32, color with { A = 0.9f }, 3, true);
                Text(ground, m.Text, from, k > 0.7f ? 20 : 15, Palette.Text);
                break;
        }
    }

    /// <summary>A dashed line that runs toward its end, `phase` pixels on.</summary>
    void Dashes(Vector2 from, Vector2 to, Color color, float phase)
    {
        const float Dash = 9, Step = 14;
        var length = from.DistanceTo(to);
        var way = (to - from).Normalized();
        for (var d = phase - Step; d < length; d += Step)
        {
            var (a, b) = (Math.Max(0, d), Math.Min(length, d + Dash));
            if (b > a) ground.DrawLine(from + way * a, from + way * b, color, 2);
        }
    }

    /// <summary>The crown a flagship wears in battle, seen from afar, within its dark rim.</summary>
    void Crown(Vector2 middle, float dot, Color color)
    {
        var rows = BattleScreen.BigCrownPixels;
        var corner = (middle - new Vector2(rows[0].Length, rows.Length) * dot / 2).Round();
        foreach (var (grown, paint) in new[] { (dot / 2, Palette.Bg), (0, color) })
        {
            for (var y = 0; y < rows.Length; y++)
                for (var x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '#') picture.DrawRect(new Rect2(corner + new Vector2(x, y) * dot, new Vector2(dot, dot)).Grow(grown), paint);
        }
    }

    void Word(SceneTag tag, Vector2 at, int size)
    {
        var text = Lang.T(tag.Text);
        var half = UiTheme.Mono.GetStringSize(text, HorizontalAlignment.Left, -1, size) / 2 + new Vector2(6, 2);
        // Near an edge, the whole word stays in sight.
        at.X = Math.Clamp(at.X, Math.Min(room.Position.X + half.X, room.End.X - half.X), room.End.X - half.X);
        words.DrawRect(new Rect2((at - half).Round(), (half * 2).Round()), Palette.Bg with { A = 0.72f });
        Text(words, text, at, size, Ink(tag.Ink).Lightened(0.25f));
    }

    static void Text(Control on, string text, Vector2 middle, int size, Color color)
    {
        var font = UiTheme.Mono;
        var w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var at = new Vector2(middle.X - w / 2, middle.Y + (font.GetAscent(size) - font.GetDescent(size)) / 2).Round();
        on.DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
    }

    // The veils.

    /// <summary>The dark the list and the text are read on, fading into the scene.</summary>
    void DrawVeils()
    {
        var size = veils.Size;
        Color dark = Palette.Bg with { A = 0.94f }, clear = Palette.Bg with { A = 0 };
        veils.DrawRect(new Rect2(0, 0, wall, size.Y), dark);
        veils.DrawPolygon([new(wall, 0), new(wall + ListFade, 0), new(wall + ListFade, size.Y), new(wall, size.Y)], [dark, clear, clear, dark]);
        veils.DrawRect(new Rect2(0, sill, size.X, size.Y - sill), dark);
        veils.DrawPolygon([new(0, sill - TextFade), new(size.X, sill - TextFade), new(size.X, sill), new(0, sill)], [clear, clear, dark, dark]);
    }
}
