// The keys to change, in the options: the keyboard as it is taken (KeyboardMap), then each command
// with its key drawn as a cap. A click on it, then the new key (with Ctrl, Maj or Alt if wanted),
// changes it; Échap or a click elsewhere keeps the old one. A key that another command of the same
// place already has is said, and the two can be swapped. Under them, the keys that never change.
using System.Globalization;
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public partial class KeysEditor : VBoxContainer
{
    static readonly (Bindings.Topic Topic, string Name)[] Topics =
    [
        (Bindings.Topic.View, "Vue"), (Bindings.Topic.Game, "Partie"), (Bindings.Topic.Orders, "Ordres"), (Bindings.Topic.Selection, "Sélection"), (Bindings.Topic.Panes, "Volets"),
    ];

    readonly Dictionary<string, (Button Key, Label Warning, PanelContainer Row)> rows = [];
    readonly KeyboardMap map = new();
    readonly Label notice = UiTheme.Text("", Palette.Muted, 13);
    readonly Button swap;
    readonly ScrollContainer scroll;
    readonly VBoxContainer list = HudKit.Column(8);
    readonly FocusModeEnum focus;
    readonly List<(Bindings.Where Where, Button Chip)> places = [];
    Bindings.Where where;
    string search = "";
    bool roomy;
    /// <summary>The command waiting for its new key, if any; the one the pointer or the keyboard is on.</summary>
    string? capturing, lit;
    /// <summary>The command that has the key just given to another, and the key that one had: what a swap gives it.</summary>
    (string Id, Bindings.Combo Old)? clash;

    /// <summary>A key was given, or all put back.</summary>
    public event Action? Changed;

    /// <summary>`only`: the keys of a battle, or of the galaxy map, in a game there; none, both, to choose from. `focusable`: as the options'.</summary>
    public KeysEditor(Bindings.Where? only, bool focusable)
    {
        focus = focusable ? FocusModeEnum.All : FocusModeEnum.None;
        where = only ?? Bindings.Where.Battle;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 10);

        var top = HudKit.Row(4);
        if (only is null)
        {
            foreach (var (place, text) in new[] { (Bindings.Where.Battle, "En bataille"), (Bindings.Where.Galaxy, "Sur la carte galactique") })
            {
                var chip = new Button { Text = text, CustomMinimumSize = new Vector2(0, 36), FocusMode = focus };
                chip.Pressed += () =>
                {
                    (where, lit) = (place, null);
                    Say("");
                    List();
                };
                places.Add((place, chip));
                top.AddChild(chip);
            }
        }
        top.AddChild(HudKit.Ignore(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        var find = new LineEdit { PlaceholderText = "Commande ou touche", CustomMinimumSize = new Vector2(240, 36), ClearButtonEnabled = true, AccessibilityName = "Chercher une commande ou une touche" };
        find.TextChanged += text =>
        {
            search = text.Trim();
            List();
        };
        top.AddChild(find);
        AddChild(top);
        map.Picked += id =>
        {
            lit = id;
            Refresh();
            Reveal(id);
        };
        AddChild(map);

        var said = HudKit.Row(12);
        said.CustomMinimumSize = new Vector2(0, 32);
        notice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        notice.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        said.AddChild(notice);
        swap = new Button { Text = "Échanger les deux", CustomMinimumSize = new Vector2(0, 32), FocusMode = focus, Visible = false };
        swap.Pressed += Swap;
        said.AddChild(swap);
        AddChild(said);

        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_right", 10);
        pad.AddChild(list);
        scroll = HudKit.Scroll(pad);
        scroll.FollowFocus = true;
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(scroll);
        List();
    }

    /// <summary>With room, the keyboard over the list and the list on two columns.</summary>
    public void Roomy(bool on)
    {
        map.Visible = on;
        if (roomy == on) return;
        roomy = on;
        Say("");
        List();
    }

    /// <summary>The commands of the place shown that the search keeps, by topic, then what no setting changes there.</summary>
    void List()
    {
        capturing = null;
        rows.Clear();
        foreach (var c in list.GetChildren())
        {
            list.RemoveChild(c);
            c.QueueFree();
        }
        foreach (var (place, chip) in places) chip.ThemeTypeVariation = place == where ? Menu.ChipOn : Menu.Chip;
        var columns = HudKit.Row(24);
        list.AddChild(columns);
        // The first two topics on the left, the others on the right: about as long.
        var sides = Enumerable.Range(0, roomy ? 2 : 1).Select(_ => HudKit.Column(0)).ToArray();
        foreach (var side in sides)
        {
            side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            columns.AddChild(side);
        }
        foreach (var ((topic, name), i) in Topics.Select((t, i) => (t, i)))
        {
            var found = Bindings.All.Where(b => b.Topic == topic && (b.Where & where) != 0 && Found(b)).ToList();
            if (found.Count == 0) continue;
            var side = sides[i < 2 ? 0 : ^1];
            var head = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            head.AddThemeConstantOverride("margin_top", side.GetChildCount() > 0 ? 16 : 0);
            head.AddThemeConstantOverride("margin_bottom", 2);
            head.AddThemeConstantOverride("margin_left", 8);
            head.AddChild(UiTheme.Text(name, Palette.Muted, 13));
            side.AddChild(head);
            foreach (var b in found) side.AddChild(Row(b));
        }
        if (rows.Count == 0) list.AddChild(HudKit.Para("Aucune commande ne correspond. Efface la recherche pour tout revoir.", Palette.Muted, 14));
        if (search.Length == 0)
        {
            list.AddChild(HudKit.Ignore(new Control { CustomMinimumSize = new Vector2(0, 8) }));
            list.AddChild(UiTheme.Text("Souris et touches fixes", Palette.Muted, 13));
            list.AddChild(Controls.List(where == Bindings.Where.Battle ? Controls.BattleFixed : Controls.GalaxyFixed, 280));
        }
        Refresh();
    }

    /// <summary>
    /// One character is a key: the commands on it, with Ctrl or without. More is a part of a command's
    /// name or of its key's, accents or not. Both as they read in the language shown.
    /// </summary>
    bool Found(Bindings.Binding b)
    {
        if (search.Length == 0) return true;
        var key = Lang.T(Bindings.Label(b.Id));
        if (search.Length == 1) return string.Equals(key.Split(" + ")[^1], search, StringComparison.CurrentCultureIgnoreCase);
        return new[] { Lang.T(b.Name), key }.Any(t => CultureInfo.InvariantCulture.CompareInfo.IndexOf(t, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
    }

    static StyleBoxFlat Face(Color bg) => new()
    {
        BgColor = bg, BorderColor = Palette.Line with { A = 0.7f }, BorderWidthBottom = 1, ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 4,
    };

    static readonly StyleBoxFlat Plain = Face(Colors.Transparent), Lit = Face(Palette.Raised);

    /// <summary>A command's name, and under it what else its key does, if anything; on the right, its key as a cap.</summary>
    PanelContainer Row(Bindings.Binding b)
    {
        var row = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        var line = HudKit.Row(12);
        row.AddChild(line);
        var words = HudKit.Column(0);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var name = UiTheme.Text(b.Name, size: 14);
        var warning = UiTheme.Text("", Palette.Danger, 12);
        foreach (var l in new[] { name, warning })
        {
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.CustomMinimumSize = new Vector2(160, 0);
            words.AddChild(l);
        }
        line.AddChild(words);
        // Passing the mouse on lets the wheel scroll the list over the caps.
        var key = new Button
        {
            ThemeTypeVariation = Menu.Cap, CustomMinimumSize = new Vector2(58, 32), FocusMode = focus, MouseFilter = MouseFilterEnum.Pass,
            AccessibilityName = b.Name, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        key.Pressed += () => Capture(b.Id);
        void Look()
        {
            if (lit == b.Id) return;
            lit = b.Id;
            Light();
        }
        row.MouseEntered += Look;
        key.FocusEntered += Look;
        line.AddChild(key);
        rows[b.Id] = (key, warning, row);
        return row;
    }

    void Say(string text, (string, Bindings.Combo)? with = null)
    {
        notice.Text = text.Length > 0 ? text : roomy ? "En ambre, les touches prises. Clique une touche de la liste, puis appuie sur la nouvelle." : "Clique une touche, puis appuie sur la nouvelle.";
        HudKit.Paint(notice, with is null ? Palette.Muted : Palette.Danger);
        clash = with;
        swap.Visible = with is not null;
    }

    void Capture(string id)
    {
        capturing = id;
        Say("Appuie sur la nouvelle touche ; Échap garde l'ancienne.");
        Refresh();
    }

    public override void _Input(InputEvent ev)
    {
        if (capturing is not { } id || !IsVisibleInTree()) return;
        // A click anywhere keeps the key as it was.
        if (ev is InputEventMouseButton { Pressed: true })
        {
            capturing = null;
            Say("");
            Refresh();
            return;
        }
        if (ev is not InputEventKey { Pressed: true, Echo: false } k) return;
        // The key is the menu's no more: Échap must not leave the screen.
        GetViewport().SetInputAsHandled();
        // A modifier alone waits for the key that goes with it.
        if (k.Keycode is Key.Ctrl or Key.Shift or Key.Alt or Key.Meta) return;
        capturing = null;
        if (k.Keycode == Key.Escape) Say("");
        else if (k.PhysicalKeycode is >= Key.Key1 and <= Key.Key9) Say("1 à 9 servent aux groupes : choisis une autre touche.");
        else if (Bindings.Reserved(k.Keycode) || Bindings.Reserved(k.PhysicalKeycode)) Say("F1 à F4 servent aux signets de la vue : choisis une autre touche.");
        else
        {
            // The view's keys go by their place on the keyboard, as their defaults do; the others by what is printed on them.
            var physical = Bindings.Find(id).Default.Physical || k.Keycode == Key.None;
            Give(id, new Bindings.Combo(physical ? k.PhysicalKeycode : k.Keycode, physical, k.CtrlPressed, k.ShiftPressed, k.AltPressed));
        }
        Refresh();
    }

    /// <summary>Gives a command its key, then says who else has it, and offers the swap if that is the key it goes by.</summary>
    void Give(string id, Bindings.Combo key)
    {
        var old = Bindings.Of(id);
        Bindings.Set(id, key);
        var others = Bindings.Conflicts(id).ToList();
        if (others.Count == 0) Say($"{Bindings.Find(id).Name} : {Bindings.Label(id)}.");
        else Say($"{Bindings.Label(id)} sert aussi à {string.Join(", ", others.Select(o => $"« {o.Name} »"))} : change l'une des deux.",
            others is [var other] && Bindings.Of(other.Id) == key && old != key ? (other.Id, old) : null);
        if (others.Count > 0) HudKit.Paint(notice, Palette.Danger);
        Changed?.Invoke();
        Reveal(id);
    }

    /// <summary>Scrolls to a command, once its row has the height its warning gives it.</summary>
    async void Reveal(string id)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(this) && rows.TryGetValue(id, out var row)) scroll.EnsureControlVisible(row.Row);
    }

    void Swap()
    {
        if (clash is not { } with) return;
        // The button goes with the conflict: the key given takes the keyboard from it.
        if (swap.HasFocus() && rows.TryGetValue(with.Id, out var row)) row.Key.GrabFocus(!swap.HasFocus(true));
        Give(with.Id, with.Old);
        lit = with.Id;
        Refresh();
    }

    /// <summary>The player's own keys all at once: none, or those they had.</summary>
    public void SetAll(IReadOnlyDictionary<string, Bindings.Combo> keys)
    {
        capturing = null;
        Bindings.SetAll(keys);
        Say("");
        Refresh();
        Changed?.Invoke();
    }

    /// <summary>Every button shows its key, or that it waits for one; a key two commands share shows in red, with the other command beside it.</summary>
    void Refresh()
    {
        if (notice.Text.Length == 0) Say("");
        foreach (var (id, (key, warning, _)) in rows)
        {
            var clash = Bindings.Conflicts(id).Select(o => o.Name).ToList();
            key.Text = id == capturing ? "Appuie sur une touche…" : Bindings.Label(id);
            key.ThemeTypeVariation = id == capturing ? Menu.CapWait : clash.Count > 0 ? Menu.CapClash : Menu.Cap;
            warning.Text = clash.Count == 0 ? "" : $"Aussi : {string.Join(", ", clash)}";
            warning.Visible = clash.Count > 0;
        }
        Light();
    }

    /// <summary>The command pointed at stands out, in the list and on the keyboard.</summary>
    void Light()
    {
        foreach (var (id, row) in rows) row.Row.AddThemeStyleboxOverride("panel", id == lit ? Lit : Plain);
        map.Show(where, lit);
    }
}
