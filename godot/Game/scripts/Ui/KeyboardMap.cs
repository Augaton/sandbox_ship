// A keyboard drawn on the controls screen (KeysEditor): the keys taken in amber, those that never
// change (the groups, the view's bookmarks) lighter, one that two commands share in red. The keys
// are placed as on a full keyboard and named as the player's own prints them, AZERTY or another.
// It repeats the list under it, which the keyboard and screen readers use.
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public sealed partial class KeyboardMap : Control
{
    /// <summary>A key by its place, and its width in ordinary keys; none: the lower half of a tall Entrée.</summary>
    readonly record struct Cap(Key Place, float Wide = 1);

    static Cap[] Letters(Cap first, Key[] keys, params Cap[] last) => [first, .. keys.Select(k => new Cap(k)), .. last];

    /// <summary>Every row 15 ordinary keys wide.</summary>
    static readonly Cap[][] Board =
    [
        Letters(new(Key.Escape, 3), [Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11, Key.F12]),
        Letters(new(Key.Quoteleft), [Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9, Key.Key0, Key.Minus, Key.Equal], new Cap(Key.Backspace, 2)),
        Letters(new(Key.Tab, 1.5f), [Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.Bracketleft, Key.Bracketright], new Cap(Key.Enter, 1.5f)),
        Letters(new(Key.Capslock, 1.75f), [Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.Semicolon, Key.Apostrophe, Key.Backslash], new Cap(Key.None, 1.25f)),
        Letters(new(Key.Shift, 1.25f), [Key.Section, Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period, Key.Slash], new Cap(Key.Shift, 2.75f)),
        [new(Key.Ctrl, 1.5f), new(Key.Meta, 1.25f), new(Key.Alt, 1.25f), new(Key.Space, 7), new(Key.Alt, 1.25f), new(Key.Menu, 1.25f), new(Key.Ctrl, 1.5f)],
    ];

    const float Tall = 28, Gap = 4, Units = 15;

    Bindings.Where where = Bindings.Where.Battle;
    string? lit;
    /// <summary>Each key's place on screen, what it prints and the commands it gives here, made again when the keys or the width change.</summary>
    readonly List<(Rect2 Box, string Label, bool Fixed, List<Bindings.Binding> Uses)> caps = [];

    /// <summary>A click on a key taken: its command (the first, if several).</summary>
    public event Action<string>? Picked;

    public KeyboardMap()
    {
        CustomMinimumSize = new Vector2(600, Board.Length * (Tall + Gap) - Gap);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
        // Its letters are drawn by hand: smoothed as the labels are (UiTheme.SmoothText).
        TextureFilter = TextureFilterEnum.Linear;
        Resized += Lay;
    }

    /// <summary>The keys as they are now, in a battle or on the galaxy map; `command`'s own stands out.</summary>
    public void Show(Bindings.Where place, string? command)
    {
        (where, lit) = (place, command);
        Lay();
    }

    void Lay()
    {
        caps.Clear();
        var here = Bindings.All.Where(b => (b.Where & where) != 0).ToList();
        for (var row = 0; row < Board.Length; row++)
        {
            var x = 0f;
            foreach (var cap in Board[row])
            {
                // The gaps are taken out of the keys: every row ends at the same place.
                var unit = (Size.X + Gap) / Units;
                var box = new Rect2(x, row * (Tall + Gap), cap.Wide * unit - Gap, Tall);
                x += cap.Wide * unit;
                var printed = cap.Place == Key.None ? Key.None : Bindings.Printed(cap.Place);
                var uses = here.Where(b => Bindings.Of(b.Id) is var c && c.Key == (c.Physical ? cap.Place : printed) && c.Key != Key.None).ToList();
                caps.Add((box, Bindings.CapName(cap.Place), Bindings.Reserved(cap.Place) || cap.Place == Key.Escape, uses));
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var (box, label, held, uses) in caps)
        {
            var clash = uses.Any(b => Bindings.Conflicts(b.Id).Any());
            var on = uses.Any(b => b.Id == lit);
            var tone = clash ? Palette.Danger : Palette.Accent;
            var (fill, edge, ink) = on ? (tone, tone, Palette.Bg)
                : uses.Count > 0 ? (tone with { A = 0.13f }, tone, tone)
                : held ? (Palette.Line, Palette.Line, Palette.Text)
                : (Palette.Bg with { A = 0.6f }, Palette.Line, Palette.Muted);
            DrawStyleBox(UiTheme.Box(fill, edge), box);
            if (label.Length > 0)
                DrawString(uses.Count > 0 ? Menu.Bold : UiTheme.Mono, box.Position + new Vector2(2, Tall / 2 + 4), Lang.T(label), HorizontalAlignment.Center, box.Size.X - 4, 12, ink);
        }
    }

    (Rect2 Box, string Label, bool Fixed, List<Bindings.Binding> Uses)? At(Vector2 at) => caps.FirstOrDefault(c => c.Box.HasPoint(at)) is { Uses: not null } cap ? cap : null;

    public override void _GuiInput(InputEvent ev)
    {
        if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click || At(click.Position) is not { Uses.Count: > 0 } cap) return;
        AcceptEvent();
        Picked?.Invoke(cap.Uses[0].Id);
    }

    public override string _GetTooltip(Vector2 at) => At(at) switch
    {
        { Uses.Count: > 0 } cap => string.Join("\n", cap.Uses.Select(b => $"{Lang.T(Bindings.Label(b.Id))} : {Lang.T(b.Name)}")),
        { Fixed: true } cap when cap.Label is "F1" or "F2" or "F3" or "F4" => Lang.T("Signet de la vue, fixe"),
        { Fixed: true } cap when cap.Label.Length == 1 => Lang.T("Groupe de vaisseaux, fixe"),
        _ => "",
    };
}
