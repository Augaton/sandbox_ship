// The keys the player may change: an InputMap action each, made at the start from the defaults
// below and the player's own choices (Settings.Keys). The battle and the galaxy ask the actions,
// never the keys; the controls lists name the keys the actions really have (Label, Movement).
using Godot;

namespace SandboxShip.Core;

public static class Bindings
{
    /// <summary>Where a command is used: two commands used in the same place may not share a key.</summary>
    [Flags]
    public enum Where { Battle = 1, Galaxy = 2, Both = Battle | Galaxy }

    /// <summary>
    /// A key and its modifiers: the key as printed on it (Key), or by its place on the keyboard
    /// (Physical), as the view's keys are: ZQSD on AZERTY, WASD on QWERTY.
    /// </summary>
    public readonly record struct Combo(Key Key, bool Physical = false, bool Ctrl = false, bool Shift = false, bool Alt = false)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Modified => Ctrl || Shift || Alt;
    }

    /// <summary>What a command is about: the controls screen lists them under these.</summary>
    public enum Topic { View, Game, Orders, Selection, Panes }

    /// <summary>A command with a key of the player's choice; the alternates (arrows, keypad) stay beside it whatever it is.</summary>
    public sealed record Binding(string Id, string Name, Where Where, Topic Topic, Combo Default, params Combo[] Alternates);

    public const string PanUp = "pan_up", PanDown = "pan_down", PanLeft = "pan_left", PanRight = "pan_right",
        ZoomIn = "zoom_in", ZoomOut = "zoom_out", Pause = "pause", Stop = "stop",
        SelectAll = "select_all", SelectCombat = "select_combat", AttackMove = "attack_move", Patrol = "patrol", Guard = "guard", Bombard = "bombard", Stance = "stance",
        Ability = "ability", Pilot = "pilot", CenterSelection = "center_selection",
        CenterStation = "center_station", LastAlert = "last_alert", Idle = "idle", Build = "build", Mute = "mute",
        QuickSave = "quick_save", QuickLoad = "quick_load",
        Overview = "overview", Fleets = "fleets", Empire = "empire", Log = "log", Diplomacy = "diplomacy", SendOne = "send_one", EmptyQueue = "empty_queue";

    static Combo Phys(Key k) => new(k, Physical: true);

    /// <summary>Every command with a key to change, in the order the controls screen lists them.</summary>
    public static readonly IReadOnlyList<Binding> All =
    [
        new(PanUp, "Vue vers le haut ; en pilotant, avancer", Where.Both, Topic.View, Phys(Key.W), new Combo(Key.Up)),
        new(PanLeft, "Vue vers la gauche ; en pilotant, tourner", Where.Both, Topic.View, Phys(Key.A), new Combo(Key.Left)),
        new(PanDown, "Vue vers le bas ; en pilotant, reculer", Where.Both, Topic.View, Phys(Key.S), new Combo(Key.Down)),
        new(PanRight, "Vue vers la droite ; en pilotant, tourner", Where.Both, Topic.View, Phys(Key.D), new Combo(Key.Right)),
        new(ZoomIn, "Zoom avant", Where.Both, Topic.View, new Combo(Key.Equal), new Combo(Key.Plus), new Combo(Key.KpAdd)),
        // By its place, beside the zoom in key: on AZERTY, the key printed - is the sixth group's.
        new(ZoomOut, "Zoom arrière", Where.Both, Topic.View, Phys(Key.Minus), new Combo(Key.Minus), new Combo(Key.KpSubtract)),
        new(Pause, "Pause", Where.Both, Topic.Game, new Combo(Key.Space)),
        new(Stop, "Stop ; sur la carte, arrêter la flotte en route", Where.Both, Topic.Orders, new Combo(Key.X)),
        new(SelectAll, "Tous tes vaisseaux", Where.Battle, Topic.Selection, new Combo(Key.A, Ctrl: true)),
        new(SelectCombat, "Tes vaisseaux de combat (sans éclaireurs ni soutiens)", Where.Battle, Topic.Selection, new Combo(Key.A, Ctrl: true, Shift: true)),
        new(AttackMove, "Attaque-mouvement, puis clic", Where.Battle, Topic.Orders, new Combo(Key.F)),
        new(Patrol, "Patrouille, puis clic (Maj + clics : plusieurs points)", Where.Battle, Topic.Orders, new Combo(Key.R)),
        new(Guard, "Garder ou escorter, puis clic sur un allié", Where.Battle, Topic.Orders, new Combo(Key.G)),
        // T beside R and G, the other orders aimed with a click; B is the production's.
        new(Bombard, "Bombarder une zone (artillerie), puis clic", Where.Battle, Topic.Orders, new Combo(Key.T)),
        new(Stance, "Posture suivante : agressive, défensive, tenir, passive", Where.Battle, Topic.Orders, new Combo(Key.V)),
        new(Ability, "Capacité des vaisseaux sélectionnés", Where.Battle, Topic.Orders, new Combo(Key.E)),
        new(Pilot, "Piloter le vaisseau sélectionné", Where.Battle, Topic.Orders, new Combo(Key.P)),
        new(CenterSelection, "Centrer la vue sur la sélection", Where.Battle, Topic.View, new Combo(Key.C)),
        new(CenterStation, "Centrer la vue sur la station", Where.Battle, Topic.View, new Combo(Key.H)),
        new(LastAlert, "Aller à la dernière alerte", Where.Both, Topic.View, new Combo(Key.Backspace)),
        new(Idle, "Inactif suivant : vaisseau en bataille (Maj : tous), flotte sur la carte", Where.Both, Topic.Selection, new Combo(Key.I)),
        new(Build, "Ouvrir ou replier la production", Where.Battle, Topic.Game, new Combo(Key.B)),
        new(Mute, "Couper ou rétablir le son", Where.Battle, Topic.Game, new Combo(Key.M)),
        // Function keys, never a place on the keyboard: no layout moves them. F1 to F4 (camera bookmarks) are fixed, and the controls screen refuses them.
        new(QuickSave, "Sauvegarde rapide (bataille seule)", Where.Battle, Topic.Game, new Combo(Key.F5)),
        new(QuickLoad, "Chargement rapide (bataille seule, avec confirmation)", Where.Battle, Topic.Game, new Combo(Key.F9)),
        new(Overview, "Revoir toute la galaxie", Where.Galaxy, Topic.View, new Combo(Key.H), new Combo(Key.Home)),
        new(Fleets, "Volet des flottes", Where.Galaxy, Topic.Panes, new Combo(Key.F)),
        new(Empire, "Empire", Where.Galaxy, Topic.Panes, new Combo(Key.E)),
        new(Log, "Journal", Where.Galaxy, Topic.Panes, new Combo(Key.J)),
        new(Diplomacy, "Diplomatie", Where.Galaxy, Topic.Panes, new Combo(Key.T)),
        // Not Q: on AZERTY the key printed Q is the view's left key (by its place), which this check would not see.
        new(EmptyQueue, "Planète à file de construction vide suivante", Where.Galaxy, Topic.Selection, new Combo(Key.B)),
        new(SendOne, "Envoyer un seul vaisseau (maintenir, puis clic droit)", Where.Galaxy, Topic.Orders, new Combo(Key.V)),
    ];

    static readonly Dictionary<string, Binding> byId = All.ToDictionary(b => b.Id);

    public static Binding Find(string id) => byId[id];

    /// <summary>The key a command has now: the player's, or its default.</summary>
    public static Combo Of(string id) => Settings.Current.Keys.TryGetValue(id, out var c) ? c : byId[id].Default;

    /// <summary>Makes every action as the settings have it; at the start, and again after a change.</summary>
    public static void Apply()
    {
        foreach (var b in All)
        {
            if (!InputMap.HasAction(b.Id)) InputMap.AddAction(b.Id);
            InputMap.ActionEraseEvents(b.Id);
            InputMap.ActionAddEvent(b.Id, Event(Of(b.Id)));
            foreach (var alt in b.Alternates) InputMap.ActionAddEvent(b.Id, Event(alt));
        }
    }

    static InputEventKey Event(Combo c) => new()
    {
        Keycode = c.Physical ? Key.None : c.Key, PhysicalKeycode = c.Physical ? c.Key : Key.None,
        CtrlPressed = c.Ctrl, ShiftPressed = c.Shift, AltPressed = c.Alt,
    };

    /// <summary>The player changed keys: what names one (a button's tooltip) says the new one.</summary>
    public static event Action? Changed;

    /// <summary>Gives a command a new key, kept in the settings unless it is the default.</summary>
    public static void Set(string id, Combo c)
    {
        if (c == byId[id].Default) Settings.Current.Keys.Remove(id);
        else Settings.Current.Keys[id] = c;
        Keep();
    }

    /// <summary>The player's own keys all at once, by command: none, every command back to its default.</summary>
    public static void SetAll(IReadOnlyDictionary<string, Combo> keys)
    {
        Settings.Current.Keys = new(keys);
        Keep();
    }

    static void Keep()
    {
        Settings.Current.Save();
        Apply();
        Changed?.Invoke();
    }

    /// <summary>The other commands used in the same place that `id`'s key also triggers.</summary>
    public static IEnumerable<Binding> Conflicts(string id)
    {
        var mine = byId[id];
        var key = Of(id);
        return All.Where(o => o.Id != id && (o.Where & mine.Where) != 0 && (Of(o.Id) == key || o.Alternates.Contains(key)));
    }

    /// <summary>
    /// Whether `ev` presses `id`'s key: with exactly its modifiers when it has some (Ctrl + A is not
    /// A), with any otherwise (Maj + I is still I). Held keys repeat, as before.
    /// </summary>
    public static bool Pressed(InputEvent ev, string id) => ev.IsActionPressed(id, true, Of(id).Modified);

    /// <summary>Whether `id`'s key, or one of its alternates, is held down.</summary>
    public static bool Held(string id) => Input.IsActionPressed(id) && !Typing;

    /// <summary>A line of text (the chat) has the keyboard: what is typed there moves no view and flies no ship.</summary>
    static bool Typing => ((SceneTree)Engine.GetMainLoop()).Root.GuiGetFocusOwner() is LineEdit;

    static readonly Dictionary<Key, string> Names = new()
    {
        [Key.Space] = "Espace", [Key.Backspace] = "Retour arrière", [Key.Escape] = "Échap", [Key.Enter] = "Entrée",
        [Key.KpEnter] = "Entrée du pavé", [Key.Tab] = "Tab", [Key.Home] = "Début", [Key.End] = "Fin", [Key.Delete] = "Suppr",
        [Key.Insert] = "Inser", [Key.Pageup] = "Page préc.", [Key.Pagedown] = "Page suiv.", [Key.Up] = "Haut", [Key.Down] = "Bas",
        [Key.Left] = "Gauche", [Key.Right] = "Droite", [Key.Equal] = "+", [Key.Plus] = "+", [Key.Minus] = "-", [Key.Parenright] = ")",
        [Key.KpAdd] = "+ du pavé", [Key.KpSubtract] = "- du pavé", [Key.Capslock] = "Verr. maj.",
    };

    /// <summary>
    /// The key at a place, on the player's layout. Under X11 the engine takes the place right of M for the
    /// keypad's comma: what M's own place prints tells it apart, a QWERTY or QWERTZ from an AZERTY.
    /// </summary>
    public static Key Printed(Key place)
    {
        var key = DisplayServer.KeyboardGetKeycodeFromPhysical(place);
        if (place != Key.Comma || key != Key.KpPeriod) return key;
        return DisplayServer.KeyboardGetKeycodeFromPhysical(Key.M) switch { Key.M => Key.Comma, Key.Comma => Key.Semicolon, _ => key };
    }

    /// <summary>A key as the player's keyboard prints it: a physical key under its letter on this layout.</summary>
    public static string KeyName(Combo c)
    {
        var key = c.Physical ? Printed(c.Key) : c.Key;
        var name = Names.TryGetValue(key, out var n) ? n : Sign(key) ?? OS.GetKeycodeString(key);
        return (c.Ctrl ? "Ctrl + " : "") + (c.Alt ? "Alt + " : "") + (c.Shift ? "Maj + " : "") + name;
    }

    /// <summary>The keys no command may take: 1 to 9 recall the groups, F1 to F4 the view's bookmarks. By their place.</summary>
    public static bool Reserved(Key place) => place is >= Key.Key1 and <= Key.Key9 or >= Key.F1 and <= Key.F4;

    /// <summary>What a key prints, by its place, for the keyboard drawn on the controls screen: a letter or a sign, else its name.</summary>
    public static string CapName(Key place)
    {
        if (place is >= Key.Key0 and <= Key.Key9) return ((int)(place - Key.Key0)).ToString();
        if (CapNames.TryGetValue(place, out var name)) return name;
        var printed = place == Key.Comma ? Printed(place) : DisplayServer.KeyboardGetLabelFromPhysical(place);
        if (Names.TryGetValue(printed, out name)) return name;
        return Sign(printed) ?? (place < Key.Special ? "" : OS.GetKeycodeString(place));
    }

    /// <summary>What a key prints: its code is that character. None past them, where come the keys that print nothing.</summary>
    static string? Sign(Key key) => key is > Key.Space and < Key.Special ? char.ConvertFromUtf32((int)key).ToUpperInvariant() : null;

    /// <summary>Short names for the keys that print nothing, narrower than their name in the lists.</summary>
    static readonly Dictionary<Key, string> CapNames = new()
    {
        [Key.None] = "", [Key.Capslock] = "Verr.", [Key.Shift] = "Maj", [Key.Ctrl] = "Ctrl", [Key.Alt] = "Alt", [Key.Meta] = "", [Key.Menu] = "",
    };

    /// <summary>The key of a command, as the controls lists, the help and the tutorial show it: "E", "Ctrl + A", "Espace".</summary>
    public static string Label(string id) => KeyName(Of(id));

    /// <summary>The four view keys together: "ZQSD" when they are single letters, else listed up, left, down, right.</summary>
    public static string Movement()
    {
        string[] keys = [Label(PanUp), Label(PanLeft), Label(PanDown), Label(PanRight)];
        return keys.All(k => k.Length == 1) ? string.Concat(keys) : string.Join(", ", keys);
    }
}
