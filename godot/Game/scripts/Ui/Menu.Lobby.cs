// The new game's screens: the modes as a list beside the one pointed at, then the lobby of the one
// picked (its seats, the rules, the map) that starts the game. The lobby is Sim's (Lobby): the menu
// shows it, changes it and keeps the last one of each mode in user://lobby.json.
using System.Globalization;
using System.Text.Json;
using Godot;
using SandboxShip.Core;
using SandboxShip.Network;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;

namespace SandboxShip.Ui;

public partial class Menu
{
    /// <summary>Each mode: its name and what it is about, in two lines at most.</summary>
    static readonly (LobbyMode Mode, string Name, string Description)[] Modes =
    [
        (LobbyMode.Campaign, "Campagne galactique", "Conquiers une galaxie planète après planète. Chaque rencontre se joue en bataille, ou se résout seule."),
        (LobbyMode.Skirmish, "Escarmouche", "Une seule bataille : chacun sa station, le dernier à en garder une gagne."),
        (LobbyMode.Survival, "Survie", "Tous ensemble contre des vagues d'Errants, de plus en plus fortes."),
        (LobbyMode.Zones, "Contrôle de zone", "Tiens les balises pour marquer des points : le premier à l'objectif gagne."),
        (LobbyMode.Assault, "Assaut", "L'équipe 1 défend sa forteresse, l'équipe 2 doit la prendre à temps."),
        (LobbyMode.Regicide, "Régicide", "Chacun son vaisseau amiral : le perdre, c'est perdre la partie."),
        (LobbyMode.ColossusHunt, "Chasse au Colosse", "Un Colosse neutre attend loin des stations : le premier camp à l'abattre gagne."),
        (LobbyMode.Convoy, "Convoi", "L'équipe 2 escorte un transporteur jusqu'à la station de l'équipe 1, qui doit l'arrêter à temps."),
        (LobbyMode.Attrition, "Attrition", "Ni revenu ni construction : des renforts gratuits arrivent chaque minute. Chaque perte compte."),
        (LobbyMode.Sandbox, "Bac à sable", "IA coupée, 50 000 crédits : place ce que tu veux, où tu veux."),
    ];

    /// <summary>The names of Lobby.Colors, in its order: the races' three, then the players' six.</summary>
    static readonly string[] ColorNames = ["Rouge", "Bleu", "Vert", "Violet", "Cyan", "Rose", "Citron", "Argent", "Lavande"];

    const string LobbyPath = "user://lobby.json";

    /// <summary>Each mode's lobby, as last left; the one shown is Current, unless a game over the network is (Menu.Network.cs).</summary>
    readonly Dictionary<LobbyMode, Lobby> lobbies = [];
    LobbyMode mode;
    Lobby Current => Session.Current?.Room?.Lobby ?? lobbies[mode];

    static string Players(LobbyMode m) => $"{Lobby.MinPlayers(m)} à {Lobby.MaxSeats} {(m == LobbyMode.Sandbox ? "camps" : "joueurs")}";

    /// <summary>
    /// The lobbies left last time, each on a new map (a new seed). None in a capture run (--shot),
    /// which leaves the player's files alone; none either from a file that does not hold together.
    /// </summary>
    static List<Lobby> Remembered()
    {
        if (Dev.Shot is not null || !Godot.FileAccess.FileExists(LobbyPath)) return [];
        List<Lobby>? read;
        try
        {
            read = JsonSerializer.Deserialize<List<Lobby>>(Godot.FileAccess.GetFileAsString(LobbyPath), Lobby.Json);
        }
        catch (JsonException)
        {
            return [];
        }
        var sane = (read ?? []).Where(l => l is not null && l.Sane()).ToList();
        foreach (var l in sane)
        {
            l.Seed = NewSeed();
            l.Fit();
        }
        return sane;
    }

    /// <summary>Keeps every mode's lobby for next time; a capture run writes nothing.</summary>
    void Remember()
    {
        if (Dev.Shot is not null) return;
        using var f = Godot.FileAccess.Open(LobbyPath, Godot.FileAccess.ModeFlags.Write);
        // Without a writable user folder, the lobbies last for this session only.
        f?.StoreString(JsonSerializer.Serialize(lobbies.Values.ToList(), Lobby.Json));
    }

    /// <summary>Checking the lobby (--menu=lobby-MODE): its bots added up to --seats, then the --teams in seat order.</summary>
    void DevLobby(LobbyMode m)
    {
        mode = m;
        var l = lobbies[m] = Lobby.Create(m, NewSeed());
        while (l.Seats.Count < Dev.Seats && l.AddBot() is not null) { }
        if (Dev.Terrain is { } terrain) l.Terrain = terrain;
        for (var i = 0; i < Math.Min(Dev.Teams.Length, l.Seats.Count); i++) l.SetTeam(l.Seats[i], Dev.Teams[i]);
    }

    void OpenLobby(LobbyMode m)
    {
        if (hosting && !HostLobby(m)) return;
        mode = m;
        peek = $"mode:{m}";
        if (!lobbies.ContainsKey(m)) lobbies[m] = Lobby.Create(m, NewSeed());
        Show(Screen.Lobby);
    }

    void Launch()
    {
        if (Current.Problems().Count > 0) return;
        if (Session.Current is { } net)
        {
            net.Launch();
            return;
        }
        Remember();
        Main.Instance.Start(Current);
    }

    // The modes.

    /// <summary>
    /// An entry of the new game's list: what it is called and what it is about, how many play it
    /// (in the list, and in full over its picture), how its teams go, what its button says and
    /// does, its picture (a sprite, or the galaxy's planet turning), its mode if it has a lobby.
    /// </summary>
    sealed record Choice(string Key, string Name, string About, string Count, string Players, string? Teams, string Cta, Action Open, string? Art, bool Planet, LobbyMode? Mode);

    /// <summary>The entry shown on the right: the one pointed at or focused last.</summary>
    string? peek;
    readonly Dictionary<string, Button> choiceRows = [];
    VBoxContainer? choiceDetail;

    Choice ModeChoice(LobbyMode m)
    {
        var (_, name, about) = Modes.First(x => x.Mode == m);
        var teams = m switch
        {
            LobbyMode.Survival => "tous ensemble contre les vagues",
            LobbyMode.Assault => "défense contre attaque",
            LobbyMode.Convoy => "défense contre escorte",
            _ => "libres, ou chacun pour soi",
        };
        return new Choice($"mode:{m}", name, about, $"{Lobby.MinPlayers(m)}-{Lobby.MaxSeats}", Players(m), teams, "Choisir ce mode",
            () => OpenLobby(m), ModeArt(m), m == LobbyMode.Campaign, m);
    }

    /// <summary>
    /// The modes, grouped: the campaign, the battles, then the training (the tutorials and the
    /// sandbox). Hosting: every mode but the sandbox, whose tools are for a game played alone; and
    /// the campaign saved over the network, to resume with its players.
    /// </summary>
    void ModesScreen()
    {
        var groups = new List<(string Name, List<Choice> Items)>();
        if (hosting)
        {
            Titled(online ? "Héberger en ligne" : "Héberger en local", online
                ? "Choisis le mode : ta partie s'affiche chez tous les joueurs, par le serveur en ligne."
                : "Choisis le mode : les joueurs te rejoignent dans son salon.", "Multijoueur");
            body.AddChild(PasswordField("Mot de passe de la partie, facultatif", hostPassword, "aucun : qui la voit peut la rejoindre", text => hostPassword = text));
            groups.Add(("Campagne", ResumeChoice() is { } resume ? [ModeChoice(LobbyMode.Campaign), resume] : [ModeChoice(LobbyMode.Campaign)]));
        }
        else
        {
            Titled("Nouvelle partie");
            groups.Add(("Campagne", [ModeChoice(LobbyMode.Campaign)]));
        }
        groups.Add(("Bataille", [.. Modes.Where(m => m.Mode is not (LobbyMode.Campaign or LobbyMode.Sandbox)).Select(m => ModeChoice(m.Mode))]));
        if (!hosting)
        {
            groups.Add(("Entraînement", [
                new Choice("tutorial", "Didacticiel", "Une bataille guidée, une chose à la fois : sélectionner, produire, attaquer.", "1", "1 joueur", null,
                    "Lancer le didacticiel", () => Main.Instance.StartBattle(Tutorial.Options()), Assets.ShipSprite(Faction.Nautolan, ShipClass.Scout), false, null),
                new Choice("campaign-tutorial", "Didacticiel de campagne", "La galaxie pas à pas : flottes, renforts, diplomatie. Ne touche pas à tes sauvegardes.", "1", "1 joueur", null,
                    "Lancer le didacticiel", Main.Instance.StartCampaignTutorial, null, true, null),
                ModeChoice(LobbyMode.Sandbox),
            ]));
        }
        var all = groups.SelectMany(g => g.Items).ToList();
        // A newcomer is shown the tutorial; the others, the mode they played last, or the skirmish.
        if (all.All(c => c.Key != peek))
        {
            peek = lobbies.ContainsKey(mode) ? $"mode:{mode}" : !hosting && PlayerProfile.Current.Stats.Battles == 0 ? "tutorial" : $"mode:{LobbyMode.Skirmish}";
        }
        var (list, detail) = Panes(330, null, 40);
        list.AddThemeConstantOverride("separation", 16);
        choiceRows.Clear();
        foreach (var (name, items) in groups)
        {
            var group = new VBoxContainer();
            group.AddThemeConstantOverride("separation", 0);
            group.AddChild(Spaced(UiTheme.Text(name, Palette.Muted, 13), 0, 4, 15));
            foreach (var c in items) group.AddChild(ChoiceEntry(c));
            list.AddChild(group);
        }
        choiceDetail = detail;
        detail.AddThemeConstantOverride("separation", 14);
        ShowChoice(all.First(c => c.Key == peek));
        if (hosting && hostError is not null) body.AddChild(Paragraph(hostError, Palette.Danger, 14));
        Footer(("↑", null), ("↓", "parcourir"), ("Entrée", "choisir"), ("Échap", "retour"));
        first = choiceRows.GetValueOrDefault(peek!) ?? first;
    }

    /// <summary>An entry of the list: its name, how many play it on the right; pointed at or focused, it shows on the right; pressed, it opens.</summary>
    Button ChoiceEntry(Choice c)
    {
        var b = Btn("", c.Open, c.Key == peek ? ItemOn : Item, c.Key);
        b.CustomMinimumSize = new Vector2(0, 38);
        b.AccessibilityName = $"{c.Name}, {c.Players} : {c.About}";
        var cells = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        cells.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        cells.OffsetLeft = 15;
        cells.OffsetRight = -12;
        var name = UiTheme.Text(c.Name);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.VerticalAlignment = VerticalAlignment.Center;
        cells.AddChild(name);
        var count = UiTheme.Text(c.Count, Palette.Muted, 12);
        count.VerticalAlignment = VerticalAlignment.Center;
        cells.AddChild(count);
        b.AddChild(cells);
        b.MouseEntered += () => Peek(c);
        b.FocusEntered += () => Peek(c);
        choiceRows[c.Key] = b;
        return b;
    }

    void Peek(Choice c)
    {
        if (peek == c.Key) return;
        peek = c.Key;
        foreach (var (key, row) in choiceRows) row.ThemeTypeVariation = key == c.Key ? ItemOn : Item;
        ShowChoice(c);
    }

    /// <summary>The entry shown: its picture with how many play it, its name, what it is about, how its teams and its lobby go, and its button.</summary>
    void ShowChoice(Choice c)
    {
        if (choiceDetail is null || !IsInstanceValid(choiceDetail)) return;
        foreach (var child in choiceDetail.GetChildren())
        {
            choiceDetail.RemoveChild(child);
            child.QueueFree();
        }
        choiceDetail.AddChild(new Scene(c.Art, c.Planet, c.Players, c.Key.GetHashCode()));
        var name = UiTheme.Text(c.Name, size: 26);
        name.AddThemeFontOverride("font", Bold);
        choiceDetail.AddChild(name);
        choiceDetail.AddChild(Measure(Paragraph(c.About, Palette.Text, 16)));
        var facts = new List<(string, string, Color?)>();
        if (c.Teams is not null) facts.Add(("Équipes", c.Teams, null));
        if (c.Mode is { } m && !hosting)
        {
            facts.Add(("Salon", lobbies.TryGetValue(m, out var kept) ? Summary(kept, false) : $"{Summary(Lobby.Create(m, 1), false)} (par défaut)", null));
        }
        if (facts.Count > 0) choiceDetail.AddChild(Facts(facts, 90));
        var go = Btn(c.Cta, c.Open, Primary, "act:choose");
        go.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        choiceDetail.AddChild(Spaced(go, 4, 0));
    }

    /// <summary>
    /// An entry's picture: space with its stars, the sprite large in the middle, floating, or the
    /// galaxy's planet turning; how many play it in the bottom left corner.
    /// </summary>
    sealed partial class Scene : Control
    {
        const float Height = 300;
        readonly Texture2D? sprite;
        readonly int scale;
        readonly Spin? planet;
        readonly (Vector2 At, float Size, float Alpha)[] stars;
        /// <summary>How high the ship floats, in whole pixels: the scene is drawn again only when it changes, a few times a second.</summary>
        int lift;

        public Scene(string? art, bool turning, string players, int seed)
        {
            CustomMinimumSize = new Vector2(0, Height);
            ClipContents = true;
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.Nearest;
            var rng = new Random(seed);
            stars = [.. Enumerable.Range(0, 120).Select(_ => (new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()), rng.NextDouble() < 0.15 ? 2f : 1f, 0.15f + 0.6f * (float)rng.NextDouble()))];
            if (turning)
            {
                planet = new Spin(Assets.Planet, 192, 14);
                planet.SetAnchorsPreset(LayoutPreset.Center);
                planet.OffsetLeft = planet.OffsetTop = -96;
                planet.OffsetRight = planet.OffsetBottom = 96;
                AddChild(planet);
            }
            else if (art is not null && Assets.Has(art))
            {
                sprite = Assets.Frame(art);
                var big = Math.Max(sprite.GetSize().X, sprite.GetSize().Y);
                scale = Math.Max(1, (int)(256 / big));
            }
            var badge = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            var box = Flat(Palette.Bg with { A = 0.85f }, Palette.Line, 8, 2);
            badge.AddThemeStyleboxOverride("panel", box);
            badge.AddChild(UiTheme.Text(players, Palette.Accent, 13));
            badge.SetAnchorsPreset(LayoutPreset.BottomLeft);
            badge.GrowVertical = GrowDirection.Begin;
            badge.OffsetLeft = badge.OffsetRight = 14;
            badge.OffsetTop = badge.OffsetBottom = -12;
            AddChild(badge);
        }

        public override void _Process(double delta)
        {
            if (sprite is null || Settings.Current.ReduceMotion) return;
            var now = (int)Mathf.Round(-3 + 3 * Math.Cos(Time.GetTicksMsec() / 1000.0 * Math.Tau / 5));
            if (now == lift) return;
            lift = now;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var size = Size;
            Color top = new(0.055f, 0.07f, 0.11f), bottom = new(0.035f, 0.043f, 0.063f);
            DrawPolygon([Vector2.Zero, new(size.X, 0), size, new(0, size.Y)], [top, top, bottom, bottom]);
            foreach (var (at, s, a) in stars) DrawRect(new Rect2((at * size).Floor(), new Vector2(s, s)), new Color(0.85f, 0.88f, 0.95f, a));
            // A faint light in the middle, under the ship.
            var mid = size / 2;
            for (var r = 170f; r > 40; r -= 26) DrawCircle(mid, r, new Color(0.11f, 0.14f, 0.21f, 0.16f));
            if (sprite is not null)
            {
                var drawn = sprite.GetSize() * scale;
                var at = ((size - drawn) / 2).Floor() + new Vector2(0, Settings.Current.ReduceMotion ? 0 : lift);
                DrawTextureRect(sprite, new Rect2(at + new Vector2(0, 10), drawn), false, new Color(0.02f, 0.024f, 0.04f, 0.6f));
                DrawTextureRect(sprite, new Rect2(at, drawn), false);
            }
            DrawRect(new Rect2(0.5f, 0.5f, size.X - 1, size.Y - 1), Palette.Line, false, 1);
        }
    }

    /// <summary>The campaign the host saved over the network, to host again; null without one.</summary>
    Choice? ResumeChoice()
    {
        if (GalaxySave.Info(Campaign.GalaxyScreen.NetSavePath) is not { } save) return null;
        var when = DateTimeOffset.FromUnixTimeMilliseconds(save.SavedAt).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var about = $"{Factions.Defs[save.Race].Name}, {save.Planets} planète{(save.Planets > 1 ? "s" : "")}{(save.Others.Length > 0 ? $", avec {save.Others}" : "")}, le {when}";
        return new Choice("resume", "Reprendre la campagne", $"{about}. Chacun reprend sa place en rejoignant sous le même nom.", "", "Campagne sauvegardée", null,
            "Reprendre la campagne", HostResume, null, true, null);
    }

    /// <summary>The picture of a mode: a ship that says the mode, an asteroid for the sandbox (the campaign turns the galaxy's planet).</summary>
    static string? ModeArt(LobbyMode mode) => mode switch
    {
        LobbyMode.Skirmish => Assets.ShipSprite(Faction.Klaed, ShipClass.Frigate),
        LobbyMode.Survival => Assets.ShipSprite(Faction.Nautolan, ShipClass.Bomber),
        LobbyMode.Zones => Assets.ShipSprite(Faction.Nairan, ShipClass.Scout),
        LobbyMode.Assault => Assets.ShipSprite(Faction.Klaed, ShipClass.Battlecruiser),
        LobbyMode.Regicide => Assets.ShipSprite(Faction.Nairan, ShipClass.Dreadnought),
        // An Errant's bronze and gold: the colossus itself is too long a hull for the picture.
        LobbyMode.ColossusHunt => Assets.ShipSprite(Faction.Errant, ShipClass.Dreadnought),
        LobbyMode.Convoy => Assets.ShipSprite(Faction.Nautolan, ShipClass.Carrier),
        LobbyMode.Attrition => Assets.ShipSprite(Faction.Klaed, ShipClass.Dreadnought),
        LobbyMode.Sandbox => Assets.Asteroids.FirstOrDefault(),
        _ => null,
    };

    // The lobby.

    /// <summary>The seats' columns: number (with the side's mark beside it, adapted colors on), who, a bot's personality, race, team, color, and the remove button.</summary>
    static float[] SeatColumns => [Palette.Marked ? 40 : 22, 150, 136, 130, 132, 40, 34];

    void LobbyScreen()
    {
        var l = Current;
        var (_, name, description) = Modes.First(m => m.Mode == l.Mode);
        Titled(name, NetTitle() ?? description, Session.Current is not null || hosting ? "Multijoueur" : "Nouvelle partie");
        var (left, right) = Panes(null, 300, 32);
        left.AddThemeConstantOverride("separation", 22);
        right.AddThemeConstantOverride("separation", 16);

        var players = new VBoxContainer();
        players.AddThemeConstantOverride("separation", 4);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 10);
        head.AddChild(Heading("Joueurs"));
        var count = UiTheme.Text($"{l.Seats.Count} sur {Lobby.MaxSeats}", Palette.Muted, 13);
        count.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(count);
        players.AddChild(Spaced(head, 0, 2));
        players.AddChild(SeatHeads());
        for (var i = 0; i < l.Seats.Count; i++) players.AddChild(SeatRow(l, l.Seats[i], i + 1));
        players.AddChild(Spaced(SeatActions(l), 4, 0));
        left.AddChild(players);
        if (Session.Current?.Room?.Members.Where(m => m.Watches).Select(m => m.Name).ToList() is { Count: > 0 } watchers)
        {
            left.AddChild(Note($"Spectateurs : {string.Join(", ", watchers)}"));
        }
        // The map and the rules are the host's to set: the others see them. A resumed campaign keeps its own.
        if (RulesSection(l) is { } rules) left.AddChild(Locked(rules));
        if (l.Resumed) right.AddChild(Section("Galaxie", Note("La galaxie, les camps et la partie de la campagne sauvegardée par l'hôte, là où elle s'était arrêtée.")));
        else right.AddChild(Locked(MapPane(l)));
        if (l.Mode == LobbyMode.Survival) left.AddChild(RecordsSection(l.Seats.Count));

        var problems = l.Problems();
        var line = Paragraph(problems.Count > 0 ? problems[0] : Summary(l), problems.Count > 0 ? Palette.Danger : Palette.Muted, 15);
        // A wrapped label needs a width to measure its height by, or it counts one letter a line.
        line.CustomMinimumSize = new Vector2(280, 0);
        line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        line.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        footer.AddChild(line);
        footer.AddChild(Btn(Session.Current is not { } net ? "Retour" : net.Hosting ? "Fermer la partie" : "Quitter", Back));
        if (ReadyButton(l) is { } ready) footer.AddChild(ready);
        if (!Leads) return;
        var go = Btn("Lancer la partie", Launch, Primary, "act:launch");
        go.Disabled = problems.Count > 0;
        go.TooltipText = string.Join("\n", problems);
        footer.AddChild(go);
        // Ready to go as it is: Entrée launches it.
        if (!go.Disabled) first = go;
    }

    /// <summary>The seats' column names, over their rows.</summary>
    static Control SeatHeads()
    {
        var heads = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        heads.AddThemeConstantOverride("separation", 6);
        string[] names = ["", "Place", "Personnalité", "Race", "Équipe", "Couleur", ""];
        var widths = SeatColumns;
        for (var i = 0; i < names.Length; i++)
        {
            var l = UiTheme.Text(names[i], Palette.Muted, 12);
            l.CustomMinimumSize = new Vector2(widths[i], 0);
            heads.AddChild(l);
        }
        return Spaced(heads, 0, 0, 12);
    }

    /// <summary>
    /// A seat, as a row lined on its left in the color it will play: number, who, a bot's
    /// personality, race, team, color, and the button that takes it away.
    /// </summary>
    Control SeatRow(Lobby l, Seat seat, int n)
    {
        var key = $"seat:{seat.Id}";
        var plays = seat.Plays;
        // The side the seat will play, and the color it will show there: with adapted colors, its side's.
        Side? side = plays ? Lobby.SideOf(l.Playing.ToList().IndexOf(seat)) : null;
        var shown = side is { } s ? Palette.SideRgb(s, seat.Color) : seat.Color;
        var widths = SeatColumns;

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Flat(new Color(18 / 255f, 22 / 255f, 32 / 255f, 0.92f), Palette.Line, 0, 0, 0));
        var lined = new HBoxContainer();
        lined.AddThemeConstantOverride("separation", 0);
        lined.AddChild(new ColorRect { Color = plays ? Palette.Hex(shown) : Palette.Line, CustomMinimumSize = new Vector2(3, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        var pad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        pad.AddThemeConstantOverride("margin_left", 8);
        pad.AddThemeConstantOverride("margin_right", 8);
        pad.AddThemeConstantOverride("margin_top", 5);
        pad.AddThemeConstantOverride("margin_bottom", 5);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        pad.AddChild(row);
        lined.AddChild(pad);
        panel.AddChild(lined);
        T Cell<T>(T c, int column) where T : Control
        {
            c.CustomMinimumSize = new Vector2(widths[column], Math.Max(c.CustomMinimumSize.Y, 34));
            c.SizeFlagsHorizontal = Control.SizeFlags.Fill;
            c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(c);
            return c;
        }

        var number = UiTheme.Text(n.ToString(CultureInfo.InvariantCulture), plays ? Palette.Hex(shown) : Palette.Muted, 17);
        number.AddThemeFontOverride("font", Bold);
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.VerticalAlignment = VerticalAlignment.Center;
        if (Palette.Marked && side is { } marked)
        {
            var cell = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 2);
            cell.AddChild(number);
            cell.AddChild(SideMark(marked, Palette.Hex(shown)));
            Cell(cell, 0);
        }
        else Cell(number, 0);

        Cell(KindDrop(l, seat, key, n), 1);
        Cell(PersonalityDrop(l, seat, key, n), 2);
        Cell(RacePick(l, seat, key, n), 3);
        Cell(TeamChips(l, seat, key, n), 4);
        Cell(ColorPick(l, seat, key, n, shown), 5);

        // Once it is gone, the focus goes to the seat that takes its place, or to the one before.
        var at = l.Seats.IndexOf(seat);
        var next = at + 1 < l.Seats.Count ? l.Seats[at + 1] : at > 0 ? l.Seats[at - 1] : null;
        var remove = Btn("×", () => Pick(next is null ? "act:add" : $"seat:{next.Id}:remove", () => Edit(new LobbyRequest.Remove(seat.Id))), key: $"{key}:remove");
        // Your own seat stays: without a seat "Toi" the game does not start (Lobby.Problems), and a
        // server refuses it to any player but its host. Its list still gives it to a bot.
        var yours = seat.Kind == SeatKind.Human && seat.Peer == Me;
        remove.Disabled = yours || l.Seats.Count <= 1 || !Leads || l.Resumed;
        remove.TooltipText = yours ? "Ta place reste : la partie ne se lance pas sans une place « Toi »." : "Retirer la place";
        remove.AccessibilityName = $"Retirer la place {n}";
        Cell(remove, 6);
        return panel;
    }

    /// <summary>Why a seat's race, color or team cannot be changed from here; null when it can.</summary>
    string? SeatLocked(Lobby l, Seat seat) =>
        l.Resumed ? "Campagne reprise : chacun garde sa place, sa race, sa couleur et son équipe."
        : !seat.Plays ? "Cette place ne joue pas : « Toi » ou « Bot », dans sa liste, la fait jouer."
        : !Mine(seat) ? "Seul l'hôte, ou le joueur de cette place, la règle."
        : null;

    /// <summary>The seat's race, its scout and its name in its color: a click opens the three races, each with what sets it apart.</summary>
    Button RacePick(Lobby l, Seat seat, string key, int n)
    {
        var def = Factions.Defs[seat.Race];
        var b = Btn("", () => { }, Picker, $"{key}:race");
        b.AccessibilityName = $"Race de la place {n} : {def.Name}";
        b.TooltipText = $"{def.Trait.Name} : {def.Trait.Description}";
        b.Disabled = SeatLocked(l, seat) is not null;
        if (SeatLocked(l, seat) is { } why) b.TooltipText += $"\n{why}";
        var cells = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        cells.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        cells.OffsetLeft = 4;
        cells.OffsetRight = -8;
        cells.AddThemeConstantOverride("separation", 8);
        var icon = Ship(seat.Race, 28, ShipClass.Scout);
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        cells.AddChild(icon);
        var name = UiTheme.Text(def.Name, Palette.Hex(def.Color), 14);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.VerticalAlignment = VerticalAlignment.Center;
        name.ClipText = true;
        cells.AddChild(name);
        var chevron = UiTheme.Text("▾", Palette.Muted, 12);
        chevron.VerticalAlignment = VerticalAlignment.Center;
        cells.AddChild(chevron);
        b.AddChild(cells);
        b.Pressed += () => Callable.From(() => OpenRaces(seat, b, n, key)).CallDeferred();
        return b;
    }

    /// <summary>The three races over the lobby, each with its scout, its name in its color and its trait; the seat's own lit.</summary>
    void OpenRaces(Seat seat, Button from, int n, string key)
    {
        var list = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
        list.AddThemeConstantOverride("separation", 2);
        var options = new List<Button>();
        Button? on = null;
        foreach (var race in Factions.All)
        {
            var def = Factions.Defs[race];
            var r = race;
            var option = (MarginContainer)Rich($"{key}:race:{race}", race == seat.Race ? OptionOn : Option, () =>
            {
                ClosePopover(false);
                Pick($"{key}:race", () => Edit(new LobbyRequest.SetRace(seat.Id, r)));
            }, $"{def.Name} : {def.Trait.Name}, {def.Trait.Description}", col => { }, 6, 8);
            var button = (Button)option.GetChild(0);
            // The pad's column holds a row: the scout on its dark square, then the name and the trait.
            var col = (VBoxContainer)option.GetChild(1).GetChild(0);
            var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 10);
            var square = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            square.AddThemeStyleboxOverride("panel", Flat(new Color(11 / 255f, 14 / 255f, 21 / 255f), null, 0, 0, 0, 0, 0, 0));
            square.AddChild(Ship(race, 40, ShipClass.Scout));
            line.AddChild(square);
            var words = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            words.AddThemeConstantOverride("separation", 0);
            var title = UiTheme.Text(def.Name, Palette.Hex(def.Color));
            title.AddThemeFontOverride("font", Bold);
            words.AddChild(title);
            var trait = Small($"{def.Trait.Name} : {def.Trait.Description}");
            trait.AddThemeFontSizeOverride("font_size", 12);
            trait.CustomMinimumSize = new Vector2(280, 0);
            words.AddChild(trait);
            line.AddChild(words);
            col.AddChild(line);
            list.AddChild(option);
            options.Add(button);
            if (race == seat.Race) on = button;
        }
        Ring(options, 1);
        OpenPopover(from, list, on ?? options[0]);
    }

    /// <summary>The seat's team as chips: none or one of three, or the two sides of an assault or a convoy, or survival's one team.</summary>
    Control TeamChips(Lobby l, Seat seat, string key, int n)
    {
        var (teams, labels, names) = l.Mode switch
        {
            LobbyMode.Survival => (new[] { 1 }, new[] { "Ensemble" }, new[] { "Ensemble" }),
            LobbyMode.Assault => (new[] { 1, 2 }, new[] { "Défense", "Attaque" }, new[] { "Défense", "Attaque" }),
            LobbyMode.Convoy => (new[] { 1, 2 }, new[] { "Défense", "Escorte" }, new[] { "Défense", "Escorte" }),
            _ => (new[] { 0, 1, 2, 3 }, new[] { "—", "1", "2", "3" }, new[] { "Aucune", "Équipe 1", "Équipe 2", "Équipe 3" }),
        };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 3);
        var locked = l.TeamsLocked || SeatLocked(l, seat) is not null;
        for (var i = 0; i < teams.Length; i++)
        {
            var team = teams[i];
            var b = Btn(labels[i], () => Pick($"{key}:team:{team}", () => Edit(new LobbyRequest.SetTeam(seat.Id, team))), seat.Team == team ? On : Seg, $"{key}:team:{team}");
            b.CustomMinimumSize = new Vector2(0, 34);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeFontSizeOverride("font_size", 13);
            b.AccessibilityName = $"Équipe de la place {n} : {names[i]}";
            b.Disabled = locked && seat.Team != team;
            // Its own team stays lit, but takes no click.
            if (locked && seat.Team == team) b.MouseFilter = Control.MouseFilterEnum.Ignore;
            if (l.TeamsLocked) b.TooltipText = "En survie, tout le monde fait équipe contre les vagues.";
            else if (locked && SeatLocked(l, seat) is { } why) b.TooltipText = why;
            else if (i > 0 || l.Mode is LobbyMode.Assault or LobbyMode.Convoy) b.TooltipText = names[i];
            row.AddChild(b);
        }
        return row;
    }

    /// <summary>The seat's color as a swatch: a click opens the nine, those other seats took greyed out.</summary>
    Button ColorPick(Lobby l, Seat seat, string key, int n, uint shown)
    {
        var b = Btn("", () => { }, Picker, $"{key}:color");
        var square = new ColorRect { Color = Palette.Hex(shown), CustomMinimumSize = new Vector2(18, 18), MouseFilter = Control.MouseFilterEnum.Ignore };
        square.SetAnchorsPreset(Control.LayoutPreset.Center);
        square.OffsetLeft = square.OffsetTop = -9;
        square.OffsetRight = square.OffsetBottom = 9;
        b.AddChild(square);
        if (Palette.Marked)
        {
            // Nothing to choose: the swatch shows the color the seat gets, not the one it would have.
            b.Disabled = true;
            b.AccessibilityName = $"Couleur de la place {n} : adaptée";
            b.TooltipText = "Avec les couleurs adaptées, chaque place a la sienne (Options, Accessibilité).";
            return b;
        }
        var at = Lobby.Colors.ToList().IndexOf(seat.Color);
        b.AccessibilityName = $"Couleur de la place {n} : {(at >= 0 ? ColorNames[at] : "")}";
        b.TooltipText = at >= 0 ? ColorNames[at] : "";
        b.Disabled = SeatLocked(l, seat) is not null;
        if (SeatLocked(l, seat) is { } why) b.TooltipText += $"\n{why}";
        b.Pressed += () => Callable.From(() => OpenColors(l, seat, b, key)).CallDeferred();
        return b;
    }

    /// <summary>The nine colors over the lobby, three by three, the seat's own outlined.</summary>
    void OpenColors(Lobby l, Seat seat, Button from, string key)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        var colors = Lobby.Colors;
        var swatches = new List<Button>();
        Button? on = null;
        for (var i = 0; i < colors.Count; i++)
        {
            var color = colors[i];
            var free = l.ColorFree(seat, color);
            var b = Btn("", () =>
            {
                ClosePopover(false);
                Pick($"{key}:color", () => Edit(new LobbyRequest.SetColor(seat.Id, color)));
            }, color == seat.Color ? SwatchOn : Swatch, $"{key}:color:{i}");
            b.CustomMinimumSize = new Vector2(32, 32);
            b.AccessibilityName = ColorNames[i];
            b.TooltipText = free ? ColorNames[i] : $"{ColorNames[i]} : déjà prise";
            b.Disabled = !free && color != seat.Color;
            var square = new ColorRect { Color = Palette.Hex(color) with { A = b.Disabled ? 0.35f : 1 }, MouseFilter = Control.MouseFilterEnum.Ignore };
            square.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            square.OffsetLeft = square.OffsetTop = 6;
            square.OffsetRight = square.OffsetBottom = -6;
            b.AddChild(square);
            grid.AddChild(b);
            swatches.Add(b);
            if (color == seat.Color) on = b;
        }
        Ring(swatches, 3);
        OpenPopover(from, grid, on ?? swatches[0], true);
    }

    /// <summary>
    /// The keys stay in a choice open over the screen: from its last button down to its first,
    /// along `columns`, and from its last column right back to its first.
    /// </summary>
    static void Ring(List<Button> buttons, int columns)
    {
        var count = buttons.Count;
        for (var i = 0; i < count; i++)
        {
            var b = buttons[i];
            var up = i - columns >= 0 ? i - columns : i + (count - 1 - i) / columns * columns;
            var down = i + columns < count ? i + columns : i % columns;
            var left = i % columns > 0 ? i - 1 : Math.Min(count - 1, i + columns - 1);
            var right = i % columns < columns - 1 && i + 1 < count ? i + 1 : i - i % columns;
            b.FocusNeighborTop = b.GetPathTo(buttons[up]);
            b.FocusNeighborBottom = b.GetPathTo(buttons[down]);
            b.FocusNeighborLeft = b.GetPathTo(buttons[left]);
            b.FocusNeighborRight = b.GetPathTo(buttons[right]);
            b.FocusNext = b.GetPathTo(buttons[(i + 1) % count]);
            b.FocusPrevious = b.GetPathTo(buttons[(i + count - 1) % count]);
        }
    }

    /// <summary>
    /// Who takes the seat: you (leaving your seat open), a bot at one of the difficulties, a
    /// remote player, or nobody. Over the network, a remote player's seat is free until one
    /// sits there, then shows its name, ready or not. Without the host's rights, a player can
    /// only take an open seat.
    /// </summary>
    OptionButton KindDrop(Lobby l, Seat seat, string key, int n)
    {
        var mine = seat.Kind == SeatKind.Human && seat.Peer == Me;
        var remote = seat.Kind == SeatKind.Human && !mine;
        var net = Session.Current?.Room;
        var choices = new List<(string Label, LobbyRequest? Ask, bool On)> { ("Toi", new LobbyRequest.SetKind(seat.Id, SeatKind.Human), mine) };
        foreach (var d in Enum.GetValues<Difficulty>())
        {
            choices.Add(($"Bot · {Worlds.Difficulties[d].Name}", new LobbyRequest.SetKind(seat.Id, SeatKind.Bot, d), seat.Kind == SeatKind.Bot && seat.Difficulty == d));
        }
        var far = choices.Count;
        if (net is not null)
        {
            // A resumed campaign keeps a seat for each player who played it, by name.
            var free = seat.Reserved is { } name ? $"Réservée à {name} · absent" : "Joueur distant · libre";
            var who = !remote ? free : $"{net.NameOf(seat.Peer)} · {(seat.Peer == Lobby.Host ? "hôte" : seat.Ready ? "prêt" : "en attente")}";
            choices.Add((who, new LobbyRequest.SetKind(seat.Id, SeatKind.Open), remote || seat.Kind == SeatKind.Open));
        }
        else
        {
            choices.Add((remote ? $"Joueur distant · {(seat.Ready ? "prêt" : "en attente")}" : "Joueur distant", null, remote));
            choices.Add(("Ouvert", new LobbyRequest.SetKind(seat.Id, SeatKind.Open), seat.Kind == SeatKind.Open));
        }
        if (!l.Resumed) choices.Add(("Fermé", new LobbyRequest.SetKind(seat.Id, SeatKind.Closed), seat.Kind == SeatKind.Closed));
        var drop = Drop($"{key}:kind", $"Place {n}", choices.Select(c => c.Label), choices.FindIndex(c => c.On), i =>
        {
            if (choices[i].Ask is { } ask) Edit(ask);
        });
        var claim = !Leads && seat.Kind == SeatKind.Open && !l.Resumed;
        for (var i = 0; i < choices.Count; i++)
        {
            // Resumed, the host only gives a player's seat to a bot, or keeps it for them.
            var kept = l.Resumed && (seat.Reserved is null || i == 0);
            if (choices[i].Ask is null || !Leads && !(claim && i == 0) || kept) drop.SetItemDisabled(i, !choices[i].On);
        }
        if (net is null) drop.SetItemTooltip(far, "Pour jouer à plusieurs : « Multijoueur », au menu principal.");
        // Each level says how it plays, in the list and on the seat a bot holds.
        foreach (var d in Enum.GetValues<Difficulty>()) drop.SetItemTooltip(1 + (int)d, Worlds.Difficulties[d].Description);
        if (seat.Kind == SeatKind.Bot) drop.TooltipText = Worlds.Difficulties[seat.Difficulty].Description;
        drop.Disabled = !Leads && !claim;
        if (claim) drop.TooltipText = "Choisis « Toi » pour prendre cette place.";
        return drop;
    }

    /// <summary>
    /// How a bot plays: drawn at random by default (from the seed, when the game starts), or one
    /// of the personalities, each item telling what it does. A resumed campaign's bots keep theirs.
    /// </summary>
    OptionButton PersonalityDrop(Lobby l, Seat seat, string key, int n)
    {
        var bot = seat.Kind == SeatKind.Bot;
        if (!bot)
        {
            var none = Drop($"{key}:personality", $"Personnalité de la place {n}", ["—"], 0, _ => { });
            none.Disabled = true;
            return none;
        }
        var all = Personalities.All;
        var labels = all.Select(p => Personalities.Defs[p].Name).Prepend("Au hasard");
        var at = seat.Personality is { } chosen ? all.ToList().IndexOf(chosen) + 1 : 0;
        var drop = Drop($"{key}:personality", $"Personnalité de la place {n}", labels, at,
            i => Edit(new LobbyRequest.SetPersonality(seat.Id, i == 0 ? null : all[i - 1])));
        drop.SetItemTooltip(0, "Agressive, défensive, économe ou technologique, tirée au lancement de la partie.");
        for (var i = 0; i < all.Count; i++) drop.SetItemTooltip(i + 1, Personalities.Defs[all[i]].Description);
        drop.Disabled = !Leads || l.Resumed;
        drop.TooltipText = l.Resumed ? "Campagne reprise : chaque bot garde sa personnalité."
            : at == 0 ? "Tirée au lancement de la partie." : Personalities.Defs[all[at - 1]].Description;
        return drop;
    }

    Control SeatActions(Lobby l)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        var add = Btn("Ajouter un bot", () =>
        {
            var count = l.Seats.Count;
            Edit(new LobbyRequest.AddBot());
            var added = l.Seats.Count > count ? l.Seats[^1] : null;
            // Full now: the focus goes to the seat just added.
            Rebuild(l.CanAdd || added is null ? "act:add" : $"seat:{added.Id}:kind");
        }, key: "act:add");
        add.Disabled = !l.CanAdd || !Leads || l.Resumed;
        add.TooltipText = l.Resumed ? "Campagne reprise : les places sont celles de la sauvegarde."
            : !Leads ? "Seul l'hôte ajoute des places."
            : !l.CanAdd ? $"Les {Lobby.MaxSeats} places sont prises." : "";
        add.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        row.AddChild(add);
        var remote = Session.Current is null ? "" : " « Joueur distant » : une place libre pour qui rejoint ; un joueur qui part la libère.";
        var note = Small(l.Resumed ? "Campagne reprise : chacun retrouve sa place, sa race et son équipe. Une place réservée attend son joueur, "
            + "qui rejoint sous le même nom ; l'hôte peut la donner à un bot." : SeatsNote(l) + remote);
        note.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        note.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        note.CustomMinimumSize = new Vector2(200, 0);
        row.AddChild(note);
        return row;
    }

    static string SeatsNote(Lobby l)
    {
        var note = l.Mode switch
        {
            LobbyMode.Campaign => "L'ordre des places donne les capitales : les deux premières sont les plus éloignées.",
            LobbyMode.Survival => "Tout le monde fait équipe contre les vagues d'Errants.",
            LobbyMode.Assault => "Défense : tenir la forteresse jusqu'au bout. Attaque : la prendre avant.",
            LobbyMode.Convoy => "Escorte : mener le transporteur devant la station adverse. Défense : l'abattre, ou tenir jusqu'au bout.",
            LobbyMode.Sandbox => "IA coupée au départ : le panneau du bac à sable la rallume à la difficulté choisie.",
            _ => "Une équipe : des alliés qui gagnent ensemble. L'ordre des places donne les positions de départ.",
        };
        return l.Seats.Exists(s => !s.Plays) ? $"{note} Les places ouvertes ou fermées ne jouent pas." : note;
    }

    static readonly (TerrainDensity Value, string Label)[] TerrainNames = [(TerrainDensity.None, "Aucun"), (TerrainDensity.Light, "Léger"), (TerrainDensity.Dense, "Dense")];

    /// <summary>The map's preview's width; its height follows the map's.</summary>
    const float PreviewWidth = 300;

    /// <summary>
    /// The map, on the right: its preview, its seed with a button for a new map, then its size,
    /// its type and its terrain, each as chips; a note says what holds them back, if anything does.
    /// </summary>
    Control MapPane(Lobby l)
    {
        var battle = l.Mode != LobbyMode.Campaign;
        var pane = new VBoxContainer();
        pane.AddThemeConstantOverride("separation", 16);
        var (mapW, mapH) = battle ? (Scenario.MapSizes[l.Size].W, Scenario.MapSizes[l.Size].H) : (l.Layout().W, l.Layout().H);
        preview = new Control
        {
            CustomMinimumSize = new Vector2(PreviewWidth, (float)Math.Round(PreviewWidth * mapH / mapW)),
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin, ClipContents = true,
            AccessibilityName = battle ? "Aperçu de la carte : chaque place a sa station, à son numéro et à sa couleur"
                : "Aperçu de la galaxie : chaque place a sa capitale, à son numéro et à sa couleur",
        };
        var canvas = preview;
        canvas.Draw += () => DrawPreview(canvas, l);
        var map = new VBoxContainer();
        map.AddThemeConstantOverride("separation", 8);
        map.AddChild(canvas);
        map.AddChild(SeedRow(l));
        pane.AddChild(map);

        var classic = l.Map == MapKind.Classic && !battle;
        pane.AddChild(Labelled(battle ? "Taille de la carte" : "Taille de la galaxie",
            Group("size", Scenario.MapSizes.Where(s => battle || GalaxyGen.Offers(s.Key)).Select(s => (s.Key, s.Value.Name)),
                battle ? l.Size : GalaxyGen.Fit(l.Size), v => Set(s => s with { Size = v }), _ => classic)));
        pane.AddChild(Labelled("Type", Group("map", [(MapKind.Random, "Aléatoire"), (MapKind.Classic, "Classique")], l.Map,
            v => Set(s => s with { Map = v }), v => v == MapKind.Classic && !l.ClassicAllowed)));
        if (l.HasTerrain) pane.AddChild(Labelled("Terrain", Group("terrain", TerrainNames, l.Terrain, v => Set(s => s with { Terrain = v }))));
        var why = !l.ClassicAllowed ? "La carte classique est faite pour deux." : classic ? "La galaxie classique a sa taille." : null;
        var terrain = l.HasTerrain && l.Terrain != TerrainDensity.None
            ? "Nébuleuses, astéroïdes, mines et puits gravitationnels : chaque place a le même terrain autour d'elle." : null;
        // A label a sentence: each is translated whole, which two sentences in one text are not.
        var notes = new VBoxContainer();
        notes.AddThemeConstantOverride("separation", 4);
        foreach (var line in new[] { "La même graine redonne la même carte.", why, terrain })
        {
            if (line is null) continue;
            var note = Small(line);
            // A wrapped label needs a width to measure its height by: the preview's.
            note.CustomMinimumSize = new Vector2(PreviewWidth, 0);
            notes.AddChild(note);
        }
        pane.AddChild(notes);
        return pane;
    }

    /// <summary>The map's seed, to type in or to draw again (a new map), under its preview.</summary>
    Control SeedRow(Lobby l)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var label = UiTheme.Text("Graine", Palette.Muted, 13);
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(label);
        var input = new LineEdit
        {
            Text = l.Seed.ToString(CultureInfo.InvariantCulture), MaxLength = 6, Editable = l.Map != MapKind.Classic,
            CustomMinimumSize = new Vector2(84, 34), AccessibilityName = "Graine",
        };
        input.AddThemeFontSizeOverride("font_size", 13);
        input.TextChanged += text =>
        {
            var digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text)
            {
                input.Text = digits;
                input.CaretColumn = digits.Length;
            }
            Set(s => s with { Seed = Math.Max(1, int.TryParse(digits, out var v) ? v : 1) });
            preview?.QueueRedraw();
        };
        row.AddChild(input);
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var reroll = Btn("Nouvelle carte", () => Pick("act:reroll", () => Set(s => s with { Seed = NewSeed(), Map = MapKind.Random })), key: "act:reroll");
        reroll.CustomMinimumSize = new Vector2(0, 34);
        reroll.TooltipText = "Une nouvelle graine, sur une carte aléatoire";
        row.AddChild(reroll);
        return row;
    }

    /// <summary>
    /// The mode's own settings (the campaign's opening peace among them) in two columns of chips,
    /// then the raid and the fog where they apply; over the network, the spectators, and online
    /// the direct link. None for the sandbox played alone.
    /// </summary>
    Control? RulesSection(Lobby l)
    {
        var cells = new List<Control>();
        void Rule(string label, Control chips, string? hint = null)
        {
            var cell = Labelled(label, chips);
            cell.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (hint is not null)
            {
                var h = Small(hint);
                h.AddThemeFontSizeOverride("font_size", 12);
                h.CustomMinimumSize = new Vector2(200, 0);
                cell.AddChild(h);
            }
            cells.Add(cell);
        }
        if (l.Mode == LobbyMode.Zones)
        {
            Rule("Objectif", Group("zone", Lobby.ZoneTargets.Select(v => (v, $"{v} points")), l.ZoneTarget, v => Set(s => s with { ZoneTarget = v })));
        }
        if (l.TwoSided)
        {
            Rule(l.Mode == LobbyMode.Convoy ? "Durée du convoi" : "Durée de l'assaut", Group("assault", Lobby.AssaultLengths.Select(v => (v, $"{v} min")), l.AssaultMinutes,
                v => Set(s => s with { AssaultMinutes = v })));
        }
        if (l.HasCredits)
        {
            Rule("Crédits de départ", Group("credits", Lobby.StartCredits.Select(v => (v, HudKit.N(v))), l.Credits, v => Set(s => s with { Credits = v })));
        }
        if (l.Mode == LobbyMode.Survival)
        {
            Rule("Vagues", Group("waves", Lobby.WaveStrengths.Select(v => (v, WavesName(v))), l.WaveStrength, v => Set(s => s with { WaveStrength = v })),
                l.WaveStrength != 100 ? "Les records ne comptent que les parties aux vagues normales." : null);
        }
        if (l.Mode == LobbyMode.Attrition)
        {
            Rule("Renforts", Group("waves", Lobby.WaveStrengths.Select(v => (v, ReinforcementsName(v))), l.WaveStrength, v => Set(s => s with { WaveStrength = v })));
        }
        // The campaign's two settings say in one line what they do; the rest is told on their buttons.
        if (l.Mode == LobbyMode.Campaign && !l.Resumed)
        {
            var peace = Group("peace", CampaignSetup.PeaceMinutes.Order().Select(v => (v, v == 0 ? "Aucune" : $"{v} min")), l.Peace,
                v => Set(s => s with { Peace = v }));
            Told(peace, _ => "Aucune attaque entre grands camps pendant ce temps. Les planètes libres sont tenues par des indépendants à vaincre, "
                + "et chaque capitale relève ses plateformes.");
            Rule("Paix de départ", peace, "Aucune attaque entre grands camps pendant ce temps.");
            FleetCap[] caps = [FleetCap.Low, FleetCap.Normal, FleetCap.High];
            var cap = Group("fleetcap", caps.Select(v => (v, FleetCapName(v))), l.FleetCap, v => Set(s => s with { FleetCap = v }));
            Told(cap, i => $"Chaque camp possède au plus {Reserves.CapPoints(caps[i])} points de flotte sur la carte, vaisseaux en file compris (une frégate 2, "
                + "un croiseur 4, un cuirassé 6, un Titan 12 ; les petits appareils par escouade : un bombardier, un tiers de point) ; passé le plafond, "
                + "les chantiers ne produisent plus. Toute la flotte d'une planète se bat. "
                + caps[i] switch { FleetCap.Low => "Pour une petite machine.", FleetCap.High => "Pour une grosse machine.", _ => "" });
            Rule("Plafond de flotte", cap, "Points de flotte par camp sur la carte ; passé le plafond, plus de production.");
            var nomads = Group("nomads", [(NomadLevel.Off, "Absents"), (NomadLevel.Few, "Rares"), (NomadLevel.Many, "Nombreux")], l.Nomads, v => Set(s => s with { Nomads = v }));
            Told(nomads, i => (NomadLevel)i switch
            {
                NomadLevel.Off => "Pas de nomades : ni camp ni caravane.",
                NomadLevel.Few => "Un camp nomade des Errants tient une planète entre chaque capitale et son plus proche rival : trois frégates et un soutien, "
                    + "qui ne bougent jamais. Les prendre est facultatif. Une caravane nomade traverse parfois la carte : à couler pour sa prime. De temps en temps, un camp lance une petite bande contre la planète voisine : "
                    + "crédits, production et flotte isolée en jeu, butin à qui la repousse.",
                _ => "Jusqu'à deux camps nomades entre chaque capitale et son plus proche rival, la caravane, et en plus : un camp lance une petite bande toutes les deux minutes environ "
                    + "contre la planète voisine (celle du joueur ou d'une IA, la plus proche) : crédits et production en jeu, butin à qui la repousse ; des mercenaires campent près d'un camp, à engager contre des crédits.",
            });
            var victory = Group("control", [(true, "Contrôle"), (false, "Élimination")], l.Control, v => Set(s => s with { Control = v }));
            Told(victory, i => i == 0
                ? $"Une équipe qui tient les deux tiers des planètes pendant {HudKit.N(Galaxies.ControlTime / 60)} minutes gagne, comme celle qui élimine toutes les autres. Les alliances signées en jeu ne comptent pas."
                : "La campagne ne finit que lorsqu'une seule équipe a encore des planètes.");
            Rule("Victoire", victory, $"Contrôle : tenir les deux tiers des planètes pendant {HudKit.N(Galaxies.ControlTime / 60)} min gagne aussi.");
            Rule("Nomades", nomads, "Camps neutres entre les capitales, caravanes, raids et mercenaires.");
        }
        var checks = new List<Control>();
        if (l.HasRaid)
        {
            var raid = Toggle("check:raid", $"Raid : un Colosse neutre ({Raids.Bounty:0} crédits à qui l'abat)", l.Raid, on => Set(s => s with { Raid = on }));
            raid.TooltipText = raid.AccessibilityDescription = $"Un Colosse neutre garde un coin de la carte : {Raids.Bounty:0} crédits au premier qui l'abat.";
            checks.Add(raid);
        }
        if (l.HasFreePort)
        {
            var port = Toggle("check:port", "Port franc : une station neutre à tenir au centre de la carte", l.FreePort, on => Set(s => s with { FreePort = on }));
            port.TooltipText = port.AccessibilityDescription = "Le camp dont les vaisseaux la tiennent engage ses mercenaires à "
                + $"{FreePorts.Premium:0.##} fois le prix d'un vaisseau construit, au lieu de {Structures.MercenaryPremium:0.##}.";
            checks.Add(port);
        }
        if (l.HasFog) checks.Add(Toggle("check:fog", "Brouillard de guerre", l.Fog, on => Set(s => s with { Fog = on })));
        // Over the network, a battle may be watched by those without a seat.
        if (Session.Current is { Room: not null } && l.Mode != LobbyMode.Campaign)
        {
            checks.Add(Toggle("check:spectators", "Spectateurs : on peut entrer sans place pour regarder la bataille", l.Spectators,
                on => Set(s => s with { Spectators = on })));
        }
        // Online, the host may offer the direct link, off by default: it shows addresses.
        if (Session.Current is { Room: not null, Online: true })
        {
            var direct = Toggle("check:direct", "Liaison directe : les joueurs qui l'acceptent passent sans le serveur en ligne", l.Direct,
                on => Set(s => s with { Direct = on }));
            direct.TooltipText = "Chacun voit alors l'adresse IP de l'autre : toi celle de ces joueurs, eux la tienne. "
                + "Sans elle, tout passe par le serveur en ligne, qui ne donne l'adresse de personne.";
            checks.Add(direct);
        }
        if (cells.Count == 0 && checks.Count == 0) return null;
        var section = new VBoxContainer();
        section.AddThemeConstantOverride("separation", 12);
        section.AddChild(Heading("Règles"));
        if (cells.Count > 0)
        {
            var grid = new GridContainer { Columns = 2 };
            grid.AddThemeConstantOverride("h_separation", 24);
            grid.AddThemeConstantOverride("v_separation", 16);
            foreach (var cell in cells) grid.AddChild(cell);
            section.AddChild(grid);
        }
        if (checks.Count > 0)
        {
            var column = new VBoxContainer();
            column.AddThemeConstantOverride("separation", 0);
            foreach (var check in checks) column.AddChild(check);
            section.AddChild(column);
        }
        return section;
    }

    /// <summary>What each button of a group does beyond its label: its tooltip, and what a screen reader says of it.</summary>
    static void Told(Container group, Func<int, string> what)
    {
        for (var i = 0; i < group.GetChildCount(); i++)
        {
            var b = group.GetChild<Button>(i);
            b.TooltipText = b.AccessibilityDescription = what(i);
        }
    }

    /// <summary>A check box of the lobby: once toggled, the screen is rebuilt (its summary with it), the focus back on it.</summary>
    CheckBox Toggle(string key, string text, bool on, Action<bool> set)
    {
        var check = HudKit.Check(text, on, v => Callable.From(() => Pick(key, () => set(v))).CallDeferred());
        check.FocusMode = Control.FocusModeEnum.All;
        check.MouseFilter = Control.MouseFilterEnum.Pass;
        check.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        check.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        check.CustomMinimumSize = new Vector2(0, 32);
        first ??= check;
        keyed[key] = check;
        return check;
    }

    /// <summary>
    /// A choice among several, as a compact drop-down list: `pick` gets the index chosen, then the
    /// screen is rebuilt with the focus back on it. Its width is its column's, a long item cut short.
    /// </summary>
    OptionButton Drop(string key, string name, IEnumerable<string> items, int selected, Action<int> pick, Func<int, Texture2D>? icon = null)
    {
        var drop = new OptionButton
        {
            CustomMinimumSize = new Vector2(0, 34), FocusMode = Control.FocusModeEnum.All, MouseFilter = Control.MouseFilterEnum.Pass,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AccessibilityName = name, FitToLongestItem = false, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        drop.AddThemeFontSizeOverride("font_size", 13);
        var i = 0;
        foreach (var item in items)
        {
            if (icon is not null) drop.AddIconItem(icon(i), item);
            else drop.AddItem(item);
            i++;
        }
        drop.Selected = selected;
        drop.ItemSelected += at => Callable.From(() => Pick(key, () => pick((int)at))).CallDeferred();
        first ??= drop;
        keyed[key] = drop;
        return drop;
    }

    /// <summary>A side's mark, small, beside its seat's number: the shape it wears in battle with adapted colors.</summary>
    static Control SideMark(Side side, Color color)
    {
        var mark = new Control { CustomMinimumSize = new Vector2(14, 14), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        mark.Draw += () => Draw.Mark(mark, side, 7, 7, 5, color, 1);
        return mark;
    }

    /// <summary>A waves' strength as the lobby names it.</summary>
    static string WavesName(int strength) => strength switch
    {
        < 100 => $"Douces ({strength} %)",
        100 => "Normales",
        _ => $"Féroces ({strength} %)",
    };

    /// <summary>The strength of attrition's reinforcements, as the lobby names it.</summary>
    static string ReinforcementsName(int strength) => strength switch
    {
        < 100 => $"Légers ({strength} %)",
        100 => "Normaux",
        _ => $"Lourds ({strength} %)",
    };

    /// <summary>A fleet cap as the lobby names it, with its points.</summary>
    static string FleetCapName(FleetCap cap) => cap switch
    {
        FleetCap.Low => $"Faible ({Reserves.CapPoints(cap)})",
        FleetCap.High => $"Élevé ({Reserves.CapPoints(cap)})",
        _ => $"Normal ({Reserves.CapPoints(cap)})",
    };

    /// <summary>The game the lobby makes, in one line beside the launch button; `named`: after the mode's name.</summary>
    static string Summary(Lobby l, bool named = true)
    {
        var playing = l.Playing.ToList();
        if (l.Resumed) return $"Campagne reprise : {Camps(playing)}";
        static string Count(int n, string word) => $"{n} {word}{(n > 1 ? "s" : "")}";
        var who = l.Mode switch
        {
            LobbyMode.Survival => $"{Count(playing.Count, "joueur")} contre les vagues",
            LobbyMode.Assault => $"{Count(playing.Count(s => s.Team == 1), "défenseur")} contre {Count(playing.Count(s => s.Team == 2), "attaquant")}, {l.AssaultMinutes} min",
            LobbyMode.Convoy => $"{Count(playing.Count(s => s.Team == 1), "défenseur")} contre {Count(playing.Count(s => s.Team == 2), "escorte")}, {l.AssaultMinutes} min",
            _ => Camps(playing),
        };
        var size = Scenario.MapSizes[l.Mode == LobbyMode.Campaign ? GalaxyGen.Fit(l.Size) : l.Size].Name.ToLowerInvariant();
        var where = l.Mode == LobbyMode.Campaign
            ? l.Map == MapKind.Classic ? "galaxie classique" : $"galaxie {size}"
            : l.Map == MapKind.Classic ? $"carte {size} classique" : $"carte {size}";
        var more = new List<string>();
        if (l.Mode == LobbyMode.Zones) more.Add($"objectif {l.ZoneTarget}");
        if (l.HasCredits && l.Credits != (int)Scenario.StartCredits) more.Add($"{HudKit.N(l.Credits)} crédits");
        if (l.Mode == LobbyMode.Survival && l.WaveStrength != 100) more.Add($"vagues à {l.WaveStrength} %");
        if (l.Mode == LobbyMode.Attrition && l.WaveStrength != 100) more.Add($"renforts à {l.WaveStrength} %");
        if (l.Mode == LobbyMode.Campaign && !l.Resumed) more.Add(l.Peace == 0 ? "sans paix de départ" : $"{l.Peace} min de paix");
        if (l.Mode == LobbyMode.Campaign && !l.Resumed && l.Nomads != NomadLevel.Off) more.Add(l.Nomads == NomadLevel.Many ? "nomades nombreux" : "nomades");
        if (l.Mode == LobbyMode.Campaign && !l.Resumed && !l.Control) more.Add("par élimination");
        if (l.Mode == LobbyMode.Campaign && !l.Resumed && l.FleetCap != FleetCap.Normal) more.Add(l.FleetCap == FleetCap.Low ? "flottes réduites" : "flottes élargies");
        if (l.HasRaid && l.Raid) more.Add("raid");
        if (l.HasFreePort && l.FreePort) more.Add("port franc");
        if (l.HasFog && !l.Fog) more.Add("sans brouillard");
        if (l.HasTerrain && l.Terrain != TerrainDensity.Light) more.Add(l.Terrain == TerrainDensity.None ? "sans terrain" : "terrain dense");
        if (l.Mode == LobbyMode.Sandbox) more.Add("IA coupée");
        var rest = $"{who}, {where}{string.Concat(more.Select(m => $", {m}"))}";
        return named ? $"{Modes.First(m => m.Mode == l.Mode).Name} : {rest}" : rest;
    }

    /// <summary>The camps at war, by size ("2 contre 2"); everyone alone past two: "4 joueurs, chacun pour soi".</summary>
    static string Camps(List<Seat> playing)
    {
        var sizes = playing.GroupBy(s => s.Team == 0 ? -1 - s.Id : s.Team).Select(g => g.Count()).ToList();
        return sizes.Count > 2 && sizes.TrueForAll(n => n == 1) ? $"{playing.Count} joueurs, chacun pour soi" : string.Join(" contre ", sizes);
    }

    // The maps: the lobby's, before launching, and a save's.

    /// <summary>
    /// The map the lobby gives, before launching: the galaxy (planets, lanes, each seat's capital)
    /// or the battlefield (each seat's station, the asteroid fields, the raid's colossus), every
    /// seat at its number and in its color.
    /// </summary>
    static void DrawPreview(Control g, Lobby l)
    {
        var slots = l.Slots();
        var playing = l.Playing.ToList();
        string Number(int k) => (l.Seats.IndexOf(playing[k]) + 1).ToString(CultureInfo.InvariantCulture);
        if (l.Mode == LobbyMode.Campaign)
        {
            var layout = l.Layout();
            var (sx, sy) = (g.Size.X / layout.W, g.Size.Y / layout.H);
            Vector2 At(PlanetDef p) => new((float)(p.X * sx), (float)(p.Y * sy));
            Ground(g);
            foreach (var lane in layout.Lanes) g.DrawLine(At(layout.Planets[lane.A]), At(layout.Planets[lane.B]), LaneColor, 1, true);
            foreach (var p in layout.Planets) g.DrawCircle(At(p), 3.5f, Palette.Muted, true, -1, true);
            for (var k = 0; k < Math.Min(slots.Count, layout.Capitals.Count); k++) Mark(g, At(layout.Planets[layout.Capitals[k]]), slots[k].Side, SlotColor(slots[k]), Number(k), true);
            Edge(g);
            return;
        }
        // A mode's rules refuse to make a battle that does not hold together yet (a hosted lobby
        // waiting for its second player): no map until it does, as CreateSkirmish would throw.
        var o = l.Skirmish();
        if (o.Mode != BattleMode.Standard && !Scenario.Check(o).Ok)
        {
            Ground(g);
            Edge(g);
            return;
        }
        DrawBattleMap(g, Scenario.CreateSkirmish(o), slots, Number);
    }

    /// <summary>The lanes between planets, a little bluer than the panel's lines.</summary>
    static readonly Color LaneColor = Palette.Hex(0x34405a);

    /// <summary>The color a slot shows, its side's when colors are adapted.</summary>
    static Color SlotColor(Slot s) => Palette.Hex(Palette.SideRgb(s.Side, s.Color ?? Worlds.DefaultColor(s.Side, s.Race)));

    /// <summary>A battlefield: its asteroid fields and terrain, each slot's station at `label` and in its color, the raid's colossus and the free port in gold.</summary>
    static void DrawBattleMap(Control g, World world, IReadOnlyList<Slot> slots, Func<int, string> label)
    {
        Ground(g);
        var (w, h) = (g.Size.X, g.Size.Y);
        var (sx, sy) = (w / world.Width, h / world.Height);
        foreach (var f in world.Fields)
        {
            g.DrawCircle(new Vector2((float)(f.X * sx), (float)(f.Y * sy)), (float)Math.Max(2, f.Radius * sx), Palette.Line, true, -1, true);
        }
        Battle.BattleScreen.DrawTerrainMap(g, world.Terrain, sx, sy);
        foreach (var e in world.Entities)
        {
            var at = new Vector2((float)(e.X * sx), (float)(e.Y * sy));
            if (e.Type == "station" && slots.ToList().FindIndex(s => s.Side == e.Side) is var k and >= 0) Mark(g, at, slots[k].Side, SlotColor(slots[k]), label(k), false);
            // The raid's colossus: a gold diamond.
            if (e.Kind == EntityKind.Ship && e.Side == Faction.Errant && e.Cls == ShipClass.Colossus)
            {
                g.DrawColoredPolygon([at + new Vector2(0, -6), at + new Vector2(6, 0), at + new Vector2(0, 6), at + new Vector2(-6, 0)], Palette.Of(Faction.Errant));
            }
        }
        // The free port: a gold ring.
        if (FreePorts.Of(world) is { } port) g.DrawArc(new Vector2((float)(port.X * sx), (float)(port.Y * sy)), 6, 0, Mathf.Tau, 24, Palette.Of(Faction.Errant), 2, true);
        Edge(g);
    }

    /// <summary>A saved galaxy: its lanes, its planets in their owners' colors (grey when free), each capital marked.</summary>
    static void DrawSavedGalaxy(Control g, Galaxy galaxy)
    {
        Ground(g);
        var (sx, sy) = (g.Size.X / galaxy.W, g.Size.Y / galaxy.H);
        Vector2 At(Planet p) => new((float)(p.X * sx), (float)(p.Y * sy));
        foreach (var lane in galaxy.Lanes) g.DrawLine(At(galaxy.Planets[lane.A]), At(galaxy.Planets[lane.B]), LaneColor, 1, true);
        foreach (var p in galaxy.Planets)
        {
            var owner = p.Owner is { } side && galaxy.Factions.TryGetValue(side, out var f) ? Palette.Hex(Palette.SideRgb(side, f.Color)) : (Color?)null;
            g.DrawCircle(At(p), owner is null ? 3 : 4.5f, owner ?? Palette.Muted with { A = 0.7f }, true, -1, true);
        }
        Edge(g);
    }

    /// <summary>A map's ground: the background, lighter toward the middle.</summary>
    static void Ground(Control g)
    {
        var (w, h) = (g.Size.X, g.Size.Y);
        g.DrawRect(new Rect2(0, 0, w, h), new Color(11 / 255f, 14 / 255f, 21 / 255f));
        var mid = new Vector2(w / 2, h / 2);
        var reach = Math.Max(w, h) * 0.6f;
        for (var i = 0; i < 6; i++) g.DrawCircle(mid, reach * (1 - i / 7f), new Color(20 / 255f, 26 / 255f, 40 / 255f, 0.22f), true, -1, true);
    }

    static void Edge(Control g) => g.DrawRect(new Rect2(0.5f, 0.5f, g.Size.X - 1, g.Size.Y - 1), Palette.Line, false, 1);

    /// <summary>A seat's mark on a map: a disc for a capital, a square for a station, its shape with adapted colors; its number beside it.</summary>
    static void Mark(Control g, Vector2 at, Side side, Color color, string text, bool capital)
    {
        if (Palette.Marked) Draw.Mark(g, side, at.X, at.Y, 6, color, 1);
        else if (capital) g.DrawCircle(at, 6, color, true, -1, true);
        else g.DrawRect(new Rect2(at.X - 5, at.Y - 5, 10, 10), color);
        var pos = new Vector2(Math.Min(at.X + 8, g.Size.X - 10), Math.Max(at.Y - 4, 12));
        g.DrawStringOutline(Bold, pos, text, HorizontalAlignment.Left, -1, 13, 4, Palette.Bg);
        g.DrawString(Bold, pos, text, HorizontalAlignment.Left, -1, 13, color);
    }
}
