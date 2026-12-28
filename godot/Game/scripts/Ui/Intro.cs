using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public partial class Intro : CanvasLayer
{
    const double Dark = 0.7, In = 0.8, Out = 0.5, Gap = 0.3, Reveal = 1.6, Rest = 1.2, Leave = 1.8, Hold = 1.0;
    const float Wide = 2.39f, Title = 0.52f;

    readonly TaskCompletionSource done = new(), still = new();
    readonly List<Control> cards = [];
    Control root = null!, title = null!, night = null!;
    Vista vista = null!;
    Wordmark mark = null!;
    Label prompt = null!, status = null!, tagline = null!;
    Control bar = null!;
    ColorRect top = null!, bottom = null!;
    Tween? film, pulse;
    float unit = 1, matte;
    bool loaded, ready, passed, titled, named, over, open;

    public Task Done => done.Task;
    public Task Still => still.Task;

    static bool Calm => Settings.Current.ReduceMotion;

    public override void _Ready()
    {
        Layer = 110;
        var size = GetViewport().GetVisibleRect().Size;
        unit = Math.Max(0.6f, Math.Min(size.X / 1280, size.Y / 720));
        root = Full(new Control { Theme = UiTheme.Get(), MouseFilter = Control.MouseFilterEnum.Stop });
        AddChild(root);
        night = Full(new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore });
        root.AddChild(night);
        vista = Full(new Vista { Dawn = 0, Bright = 0 });
        root.AddChild(vista);
        top = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        bottom = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(top);
        root.AddChild(bottom);
        MakeTitle();
        root.Resized += Place;
        matte = 1;
        Place();
        Play();
    }

    static T Full<T>(T c) where T : Control
    {
        c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return c;
    }

    int Px(float v) => Math.Max(9, (int)MathF.Round(v * unit));

    void Place()
    {
        var size = root.Size;
        var strip = MathF.Max(0, (size.Y - size.X / Wide) / 2) * matte;
        (top.Position, top.Size) = (Vector2.Zero, new Vector2(size.X, strip));
        (bottom.Position, bottom.Size) = (new Vector2(0, size.Y - strip), new Vector2(size.X, strip + 1));
        mark.Sized(size.X * Title);
        mark.Position = new Vector2((size.X - mark.Size.X) / 2, size.Y * 0.36f - mark.Size.Y / 2);
        mark.PivotOffset = mark.Size / 2;
        Row(tagline, mark.Position.Y + mark.Size.Y + 2 * unit);
        Row(prompt, size.Y * 0.585f);
        Row(status, size.Y * 0.585f);
        bar.Size = new Vector2(260 * unit, Math.Max(2, 2 * unit));
        bar.Position = new Vector2((size.X - bar.Size.X) / 2, size.Y * 0.585f - 12 * unit);

        void Row(Control c, float y)
        {
            c.Position = new Vector2(0, y);
            c.Size = new Vector2(size.X, c.GetCombinedMinimumSize().Y);
        }
    }

    void Play()
    {
        var names = Credits.Opening;
        Add(Maker(), 1.6);
        Add(Engine(), 1.2);
        Add(Names(names[0], 0.09f), 1.7);
        Add(Names(names[1], 0.56f), 1.7);

        film = CreateTween();
        film.TweenMethod(Callable.From<float>(v => vista.Bright = v), 0f, 1f, 2.4).SetTrans(Tween.TransitionType.Sine);
        var at = Dark;
        for (var i = 0; i < cards.Count; i++)
        {
            var (card, hold) = (cards[i], holds[i]);
            var label = $"intro-{i + 1}";
            film.Parallel().TweenProperty(card, "modulate:a", 1.0, In).SetDelay(at).SetTrans(Tween.TransitionType.Sine);
            if (!Calm) film.Parallel().TweenMethod(Callable.From<float>(v => Slide(card, v)), 0f, 1f, In + hold + Out).SetDelay(at);
            film.Parallel().TweenCallback(Callable.From(() => Main.Instance.Snap(label, 1))).SetDelay(at + In + hold * 0.6);
            film.Parallel().TweenProperty(card, "modulate:a", 0.0, Out).SetDelay(at + In + hold).SetTrans(Tween.TransitionType.Sine);
            at += In + hold + Out + Gap;
        }
        film.Parallel().TweenMethod(Callable.From<float>(v => vista.Dawn = v), 0f, 0.62f, at).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        film.TweenCallback(Callable.From(() => ShowTitle(0.62f)));
    }

    readonly List<double> holds = [];

    void Add(Control card, double hold)
    {
        card.Modulate = Colors.Transparent;
        cards.Add(card);
        holds.Add(hold);
        root.AddChild(Full(card));
        Slide(card, Calm ? 0.5f : 0);
    }

    void Slide(Control card, float t)
    {
        var eased = (1 - MathF.Exp(-7 * t)) * 0.9f + 0.1f * t;
        foreach (var part in card.FindChildren("*", "Control", true, false).OfType<Control>())
        {
            if (!part.HasMeta("way")) continue;
            part.GetChild<Control>(0).Position = new Vector2((1 - eased) * part.GetMeta("way").AsSingle() * unit, 0);
        }
    }

    Control Moving(Control c, float way)
    {
        var holder = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = c.GetCombinedMinimumSize() };
        holder.SetMeta("way", way);
        holder.AddChild(c);
        c.MinimumSizeChanged += Fit;
        c.Ready += Fit;
        return holder;

        void Fit() => holder.CustomMinimumSize = c.GetCombinedMinimumSize();
    }

    Label Text(string text, float size, Color color, Font? font = null, bool upper = true)
    {
        var l = UiTheme.Text(text, color, Px(size));
        l.AddThemeFontOverride("font", font ?? UiTheme.TextFace);
        l.Uppercase = upper;
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f));
        l.AddThemeConstantOverride("shadow_outline_size", Px(5));
        l.AddThemeConstantOverride("shadow_offset_x", 0);
        l.AddThemeConstantOverride("shadow_offset_y", 0);
        return l;
    }

    Font Spread(Font face, float spacing) => new FontVariation { BaseFont = face, SpacingGlyph = (int)MathF.Round(spacing * unit) };

    static Control Anchored(Control column, float x, float y)
    {
        var card = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        (column.AnchorLeft, column.AnchorRight, column.AnchorTop, column.AnchorBottom) = (x, x, y, y);
        column.GrowHorizontal = x == 0.5f ? Control.GrowDirection.Both : Control.GrowDirection.End;
        column.GrowVertical = Control.GrowDirection.Both;
        card.AddChild(column);
        return card;
    }

    VBoxContainer Column(float gap)
    {
        var c = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        c.AddThemeConstantOverride("separation", (int)(gap * unit));
        return c;
    }

    Control Maker()
    {
        var column = Column(6);
        var name = new Wordmark("AUGATON").Sized(430 * unit);
        name.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        column.AddChild(name);
        var line = Text("présente", 19, Palette.Text, Spread(UiTheme.TextFace, 9));
        line.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(line);
        return Anchored(column, 0.5f, 0.42f);
    }

    Control Engine()
    {
        var column = Column(10);
        column.AddChild(Moving(Text("Propulsé par", 17, Palette.Accent, Spread(UiTheme.TextFace, 4)), -26));
        var logo = GD.Load<Texture2D>("res://assets/credits/godot-logo.svg");
        var tall = 92 * unit;
        column.AddChild(Moving(new TextureRect
        {
            Texture = logo, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(tall * logo.GetWidth() / logo.GetHeight(), tall),
            Size = new Vector2(tall * logo.GetWidth() / logo.GetHeight(), tall), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = Control.MouseFilterEnum.Ignore, AccessibilityName = "Godot Engine",
        }, 26));
        column.AddChild(Moving(Text("C# et .NET", 17, Palette.Muted, upper: false), -26));
        return Anchored(column, 0.58f, 0.36f);
    }

    Control Names(IReadOnlyList<Credits.Line> lines, float x)
    {
        var column = Column(22);
        foreach (var line in lines)
        {
            var block = Column(-4);
            block.AddChild(Moving(Text(line.Role, 17, Palette.Accent, Spread(UiTheme.TextFace, 4)), -26));
            block.AddChild(Moving(Text(line.Name, 50, Colors.White, Spread(UiTheme.TitleFace, 3)), 26));
            block.AddChild(Moving(Text(line.Work, 17, Palette.Text with { A = 0.75f }, upper: false), -26));
            column.AddChild(block);
        }
        return Anchored(column, x, 0.38f);
    }

    void MakeTitle()
    {
        title = Full(new Control { MouseFilter = Control.MouseFilterEnum.Ignore });
        root.AddChild(title);
        mark = new Wordmark { Shown = 0 };
        title.AddChild(mark);
        tagline = Line("Stratégie spatiale en temps réel", 20, Palette.Text, 7);
        prompt = Line("Appuie sur une touche", 18, Palette.Text, 5);
        status = Line("Forge de la flotte", 15, Palette.Muted, 3);
        bar = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(Vector2.Zero, bar.Size), Colors.White with { A = 0.18f });
            bar.DrawRect(new Rect2(0, 0, bar.Size.X * (float)Math.Clamp(Render.Assets.Progress, 0, 1), bar.Size.Y), Palette.Accent);
        };
        title.AddChild(bar);

        Label Line(string text, float size, Color color, float spacing)
        {
            var l = Text(text, size, color, Spread(UiTheme.TextFace, spacing));
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.Modulate = Colors.Transparent;
            title.AddChild(l);
            return l;
        }
    }

    void ShowTitle(float dawn)
    {
        if (titled) return;
        titled = true;
        film?.Kill();
        Sfx.Play(Sound.Horn, gain: 0.6);
        film = CreateTween();
        film.TweenMethod(Callable.From<float>(v => vista.Dawn = v), dawn, 1f, Reveal * 1.6).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        film.Parallel().TweenMethod(Callable.From<float>(v => mark.Shown = v), 0f, 1f, Reveal).SetDelay(0.2).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        film.Parallel().TweenMethod(Callable.From<float>(v => mark.Halo = v), 0f, 0.4f, Reveal).SetDelay(0.5);
        film.Parallel().TweenMethod(Callable.From<float>(Open), matte, 0f, Reveal).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        film.Parallel().TweenProperty(tagline, "modulate:a", 1.0, 0.9).SetDelay(1.1);
        if (!Calm)
        {
            film.Parallel().TweenProperty(mark, "scale", Vector2.One, Reveal * 1.6).From(Vector2.One * 1.06f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            film.Parallel().TweenMethod(Callable.From<float>(v => mark.Shine = v), -0.2f, 1.2f, 1.5).SetDelay(1.3);
        }
        film.TweenCallback(Callable.From(() =>
        {
            named = true;
            Invite();
            Pause();
        }));
        film.TweenInterval(Rest / 2);
        film.TweenCallback(Callable.From(() => Main.Instance.Snap("intro-titre", 1)));
        film.TweenInterval(Rest / 2);
        film.TweenCallback(Callable.From(() =>
        {
            if (Dev.Intro) passed = true;
            Settle();
        }));
    }

    void Open(float v)
    {
        matte = v;
        Place();
    }

    void Invite()
    {
        if (!named || over) return;
        pulse?.Kill();
        pulse = CreateTween();
        if (!ready)
        {
            pulse.TweenProperty(status, "modulate:a", 1.0, 0.5);
            pulse.Parallel().TweenProperty(bar, "modulate:a", 1.0, 0.5);
            return;
        }
        pulse.TweenProperty(status, "modulate:a", 0.0, 0.3);
        pulse.Parallel().TweenProperty(bar, "modulate:a", 0.0, 0.3);
        pulse.Parallel().TweenProperty(prompt, "modulate:a", 1.0, 0.8).SetDelay(0.4);
        if (Calm) return;
        pulse.TweenCallback(Callable.From(() =>
        {
            pulse = CreateTween().SetLoops();
            pulse.TweenProperty(prompt, "modulate:a", 0.35, 1.1).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            pulse.TweenProperty(prompt, "modulate:a", 1.0, 1.1).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }));
    }

    public void Loaded()
    {
        loaded = true;
        Pause();
    }

    void Pause()
    {
        if (loaded && (named || passed)) still.TrySetResult();
    }

    public void Prepared()
    {
        ready = true;
        Invite();
        Settle();
    }

    public override void _Process(double delta)
    {
        if (named && !ready) bar.QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (open || e is not (InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true })) return;
        GetViewport().SetInputAsHandled();
        if (passed) return;
        passed = true;
        if (!titled)
        {
            film?.Kill();
            foreach (var card in cards) CreateTween().TweenProperty(card, "modulate:a", 0.0, 0.2);
            CreateTween().TweenMethod(Callable.From<float>(v => vista.Bright = v), 0.6f, 1f, 0.5);
            if (!loaded) ShowTitle(0.62f);
        }
        else Sfx.Play(Sound.Confirm);
        Pause();
        Settle();
    }

    void Settle()
    {
        if (over || !ready || !passed) return;
        over = true;
        pulse?.Kill();
        foreach (var part in new CanvasItem[] { prompt, status, bar }) CreateTween().TweenProperty(part, "modulate:a", 0.0, 0.2);
        done.TrySetResult();
    }

    public void Lift(Menu? menu)
    {
        film?.Kill();
        film = CreateTween();
        var goal = menu?.Arrive(Calm ? 0 : Hold);
        if (Calm || goal is null)
        {
            Release();
            film.TweenProperty(root, "modulate:a", 0.0, Hold).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            film.TweenCallback(Callable.From(QueueFree));
            return;
        }
        root.Resized -= Place;
        var glides = titled;
        var (shown, halo, strip) = (mark.Shown, mark.Halo, matte);
        var from = new Rect2(mark.Position + mark.PivotOffset * (Vector2.One - mark.Scale), mark.Size * mark.Scale);
        mark.Scale = Vector2.One;
        mark.Shine = -1;
        if (glides) goal.Visible = false;
        film.SetParallel();
        film.TweenCallback(Callable.From(Release)).SetDelay(Hold);
        film.TweenProperty(tagline, "modulate:a", 0.0, 0.35);
        film.TweenMethod(Callable.From<float>(Travel), 0f, 1f, Leave);
        film.Chain().TweenCallback(Callable.From(() =>
        {
            if (IsInstanceValid(goal)) goal.Visible = true;
            QueueFree();
        }));

        void Travel(float t)
        {
            if (strip > 0) Open(strip * (1 - Ease(t / 0.6f)));
            vista.Leave = Ease(t);
            night.Visible = false;
            vista.Modulate = Colors.White with { A = 1 - Ease((t - 0.12f) / 0.7f) };
            if (!glides || !IsInstanceValid(goal)) return;
            var way = Ease(t / 0.8f);
            var to = goal.GetGlobalRect();
            mark.Sized(Mathf.Lerp(from.Size.X, to.Size.X, way));
            mark.Position = from.Position.Lerp(to.Position, way);
            mark.Shown = Mathf.Lerp(shown, 1, Ease(t * 3));
            mark.Halo = halo * (1 - way);
        }

        static float Ease(float t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * t * (t * (t * 6 - 15) + 10);
        }
    }

    void Release()
    {
        open = true;
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
    }
}
