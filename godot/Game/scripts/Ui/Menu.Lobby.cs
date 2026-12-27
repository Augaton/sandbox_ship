// The new game's screens: the modes as a list beside the one pointed at, then the lobby of the one
// picked (its seats, the map, the card of one seat, the rules) that starts the game. The lobby is
// Sim's (Lobby): the menu shows it, changes it and keeps the last one of each mode in
// user://lobby.json. Its look is in Menu.LobbyLook.cs, the seat's card in Menu.Seat.cs.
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
    /// The lobbies left last time, each on a new map (a new seed), without the seats nobody played,
    /// which a game played alone no longer has. None in a capture run (--shot), which leaves the
    /// player's files alone; none either from a file that does not hold together.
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
            foreach (var idle in l.Seats.Where(s => !s.Plays).ToList()) l.Remove(idle);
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

    /// <summary>The seat whose card shows, by id (-1: the player's own); whether the next one picked exchanges its start with it.</summary>
    int seatShown = -1;
    bool swapping;
    /// <summary>The map's plate; the lists that scroll by themselves, and where they were; the room the chat takes (ChatBox).</summary>
    Control? mapPlate;
    ScrollContainer? seatList, ruleList;
    Control? chatRoom;
    (int Seats, int Rules) lobbyAt;
    /// <summary>The window's room the lobby shown was laid out for.</summary>
    (bool Wide, bool Low) lobbyRoom;

    /// <summary>The seats' column; what the chat keeps under them at least; the map's plate; the names of the rules.</summary>
    const float SeatsWidth = 340, ChatRoom = 116, MapWidth = 400, RuleName = 116;
    /// <summary>The map's height: a short window keeps the room the rules need under it.</summary>
    float MapHeight => lobbyRoom.Low ? 242 : 258;

    /// <summary>Whether the seats stand beside the map and the rules, or over them in a narrow window; whether it is a short one, whose rules stand closer.</summary>
    (bool Wide, bool Low) LobbyRoom => (WidthOf(Screen.Lobby) >= Wide, root.Size.Y < 760);

    /// <summary>
    /// The lobby: its players by team on the left, over the chat of a game over the network; on the
    /// right the map, where each seat's start is a button, beside the card of the seat shown, then
    /// the rules, each with what the choice made does.
    /// </summary>
    void LobbyScreen()
    {
        var l = Current;
        var shown = ShownSeat(l);
        lobbyRoom = LobbyRoom;
        LobbyHeader(l);

        VBoxContainer left, right;
        if (lobbyRoom.Wide) (left, right) = Panes(SeatsWidth, null, 16);
        else
        {
            (left, right) = (new VBoxContainer(), new VBoxContainer());
            body.AddChild(left);
            body.AddChild(right);
        }
        left.AddThemeConstantOverride("separation", 10);
        PlayersPane(l, shown, left);

        right.AddThemeConstantOverride("separation", lobbyRoom.Low ? 4 : 16);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 16);
        top.AddChild(MapPane(l, shown));
        top.AddChild(SeatCard(l, shown));
        // A resumed campaign keeps its own map and rules.
        var parts = l.Resumed ? new Control[] { top } : [top, RulesPane(l)];
        var stack = right;
        if (lobbyRoom.Wide)
        {
            stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", lobbyRoom.Low ? 4 : 16);
            right.AddChild(ruleList = Rolling(stack));
            ruleList.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        }
        foreach (var part in parts) stack.AddChild(part);

        var problems = l.Problems();
        var line = Lines(problems.Count > 0 ? problems[0] : Summary(l, false), problems.Count > 0 ? Palette.Danger : Palette.Text, 18);
        // A wrapped label needs a width to measure its height by, or it counts one letter a line.
        line.CustomMinimumSize = new Vector2(280, 0);
        line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        line.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        footer.AddChild(line);
        footer.AddChild(Plain(Session.Current is not { } net ? "Retour" : net.Hosting ? "Fermer la partie" : "Quitter", Back, "act:leave", 48, Large));
        if (ReadyButton(l) is { } ready) footer.AddChild(ready);
        if (!Leads) return;
        var go = Plain("Lancer la partie", Launch, "act:launch", 48, LargeOn);
        Sfx.Confirms(go);
        go.Disabled = problems.Count > 0;
        go.TooltipText = string.Join("\n", problems);
        footer.AddChild(go);
        // Ready to go as it is: Entrée launches it.
        if (!go.Disabled) first = go;
    }

    /// <summary>A list that scrolls when it is too long, without a frame of its own.</summary>
    static ScrollContainer Rolling(Control content)
    {
        var s = HudKit.Scroll(content);
        s.FollowFocus = true;
        return s;
    }

    /// <summary>Over the network, the seats take the height they need, short of what the chat keeps.</summary>
    void FitSeats()
    {
        if (seatList is null || chatRoom is null || !lobbyRoom.Wide) return;
        var over = seatList.GetIndex() * 10 + seatList.GetParent().GetChildren().OfType<Control>().TakeWhile(c => c != seatList).Sum(c => c.Size.Y);
        HudKit.Fit(seatList, scroll.Size.Y - over - 10 - ChatRoom);
    }

    /// <summary>The window resized: the lobby is laid out anew when it no longer has the room it was made for.</summary>
    void LobbyResized()
    {
        if (screen == Screen.Lobby && lobbyRoom != LobbyRoom) Rebuild(lastKey);
    }

    /// <summary>The trail, the mode's name with the list of the others, and what it is about; over the network, how the game is reached, and who may come.</summary>
    void LobbyHeader(Lobby l)
    {
        var (_, name, description) = Modes.First(m => m.Mode == l.Mode);
        // None of it is the screen's first button: the seats or the launch button are.
        var keep = first;
        header.AddChild(Trail(name, Session.Current is not null || hosting ? "Multijoueur" : "Nouvelle partie", UiTheme.FontSize));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        var title = Head(name, 34);
        title.AddThemeColorOverride("font_color", Colors.White);
        row.AddChild(title);
        if (Session.Current is null)
        {
            Button change = null!;
            change = Plain("Changer de mode", () => OpenModeList(change, l.Mode), "act:mode", 32);
            row.AddChild(change);
        }
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        if (Session.Current is { Room: not null } net && Leads)
        {
            void Switch(string key, string label, string tip, bool on, Func<LobbySettings, bool, LobbySettings> with)
            {
                var pair = new HBoxContainer();
                pair.AddThemeConstantOverride("separation", 8);
                pair.AddChild(UiTheme.Text(label, size: 16));
                pair.AddChild(Choices(key, label, [new Pickable("Non", tip), new Pickable("Oui", tip)], on ? 1 : 0, null, i => Set(s => with(s, i == 1))));
                row.AddChild(pair);
            }
            // A battle may be watched by those without a seat.
            if (l.Mode != LobbyMode.Campaign)
            {
                Switch("spectators", "Spectateurs", "On peut entrer sans place pour regarder la bataille.", l.Spectators, (s, on) => s with { Spectators = on });
            }
            // Online, the host may offer the direct link, off by default: it shows addresses.
            if (net is { Hosting: true, Online: true })
            {
                Switch("direct", "Liaison directe", "Chacun voit alors l'adresse IP de l'autre : toi celle de ces joueurs, eux la tienne. "
                    + "Sans elle, tout passe par le serveur en ligne, qui ne donne l'adresse de personne.", l.Direct, (s, on) => s with { Direct = on });
            }
        }
        header.AddChild(row);
        var note = Lines(NetTitle() ?? description, size: 16);
        note.CustomMinimumSize = new Vector2(280, 0);
        header.AddChild(note);
        first = keep;
    }

    /// <summary>The modes over the lobby, in two columns: another one opens its own lobby, as last left.</summary>
    void OpenModeList(Button from, LobbyMode current)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 4);
        grid.AddThemeConstantOverride("v_separation", 4);
        var all = new List<Button>();
        foreach (var (m, name, about) in Modes)
        {
            var b = Plain(name, () =>
            {
                ClosePopover(false);
                Remember();
                OpenLobby(m);
            }, $"act:mode:{m}", 40, m == current ? Lit : null);
            b.CustomMinimumSize = new Vector2(306, 40);
            b.Alignment = HorizontalAlignment.Left;
            b.AddThemeFontSizeOverride("font_size", 17);
            b.TooltipText = b.AccessibilityDescription = about;
            grid.AddChild(b);
            all.Add(b);
        }
        Ring(all, 2);
        OpenPopover(from, grid, all[Modes.ToList().FindIndex(m => m.Mode == current)]);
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

    // The players.

    void PlayersPane(Lobby l, Seat shown, VBoxContainer pane)
    {
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 10);
        head.AddChild(Head("Joueurs"));
        var count = UiTheme.Text($"{l.Seats.Count} sur {Lobby.MaxSeats}", Palette.Muted);
        count.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(count);
        pane.AddChild(head);
        if (Leads && !l.TeamsLocked && !l.TwoSided && !l.Resumed)
        {
            int[] splits = [0, 2, 3];
            string[] names = ["Chacun pour soi", "2 équipes", "3 équipes"];
            pane.AddChild(Choices("split", "Répartition en équipes", [.. splits.Select((n, i) => l.SplitInto(n) is { Count: > 0 } ? new Pickable(names[i])
                : new Pickable(names[i], $"Il faut au moins {n} places.", true))], Array.IndexOf(splits, l.Split ?? -1), null, i =>
            {
                foreach (var (seat, team) in l.SplitInto(splits[i])) if (seat.Team != team) Edit(new LobbyRequest.SetTeam(seat.Id, team));
            }, fill: true));
        }

        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 10);
        // The teams first, then those who play for themselves.
        foreach (var camp in l.Seats.GroupBy(s => s.Team).OrderBy(g => g.Key == 0 ? int.MaxValue : g.Key))
        {
            var group = new VBoxContainer();
            group.AddThemeConstantOverride("separation", 4);
            group.AddChild(UiTheme.Text(CampName(l, camp.Key), UiTheme.Header));
            foreach (var seat in camp) group.AddChild(SeatEntry(l, seat, seat == shown));
            list.AddChild(group);
        }
        if (Leads && !l.Resumed)
        {
            var actions = new HBoxContainer();
            actions.AddThemeConstantOverride("separation", 12);
            var add = Plain("Ajouter un bot", () =>
            {
                var had = l.Seats.Count;
                Edit(new LobbyRequest.AddBot());
                if (l.Seats.Count > had) (seatShown, swapping) = (l.Seats[^1].Id, false);
                // Full now: the focus goes to the seat just added.
                Rebuild(l.CanAdd ? "act:add" : $"seat:{l.Seats[^1].Id}");
            }, "act:add");
            add.Disabled = !l.CanAdd;
            actions.AddChild(add);
            var free = Lobby.MaxSeats - l.Seats.Count;
            var room = UiTheme.Text(free == 0 ? "Les six places sont prises." : free == 1 ? "Encore 1 place." : $"Encore {free} places.", Palette.Muted);
            room.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            actions.AddChild(room);
            list.AddChild(actions);
        }
        if (Session.Current?.Room?.Members.Where(m => m.Watches).Select(m => m.Name).ToList() is { Count: > 0 } watchers)
        {
            list.AddChild(Lines($"Spectateurs : {string.Join(", ", watchers)}"));
        }
        if (l.Resumed)
        {
            list.AddChild(Lines("Campagne reprise : chacun retrouve sa place, sa race et son équipe. Une place réservée attend son joueur, "
                + "qui rejoint sous le même nom ; l'hôte peut la donner à un bot."));
        }
        if (l.Mode == LobbyMode.Survival) list.AddChild(RecordsSection(l.Seats.Count));

        var talks = Session.Current is { Room: not null };
        if (lobbyRoom.Wide)
        {
            pane.AddChild(seatList = Rolling(list));
            if (!talks) seatList.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        }
        else pane.AddChild(list);
        if (!talks) return;
        // The chat stands here, but is not a part of the screen: rebuilt, it would lose the line being written (Menu.Network.cs).
        chatRoom = new Control { CustomMinimumSize = new Vector2(0, ChatRoom), SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        pane.AddChild(chatRoom);
    }

    /// <summary>A team as the lobby calls it: by its side in an assault or a convoy, else by its number; 0, those who play for themselves.</summary>
    static string CampName(Lobby l, int team) => l.Mode switch
    {
        LobbyMode.Survival => "Ensemble",
        LobbyMode.Assault => team == 1 ? "Défense" : "Attaque",
        LobbyMode.Convoy => team == 1 ? "Défense" : "Escorte",
        _ => team == 0 ? "Chacun pour soi" : $"Équipe {team}",
    };

    /// <summary>
    /// A seat in the list: its number on its color, its race's scout, who takes it and as what, a
    /// bot's level or whether a player is ready. A click shows its card, or exchanges the starts.
    /// </summary>
    Button SeatEntry(Lobby l, Seat seat, bool on)
    {
        var n = l.Seats.IndexOf(seat) + 1;
        var (key, plays, who, race) = ($"seat:{seat.Id}", seat.Plays, SeatWho(seat), Factions.Defs[seat.Race].Name);
        var state = seat.Kind switch
        {
            SeatKind.Bot => Worlds.Difficulties[seat.Difficulty].Name.ToLowerInvariant(),
            SeatKind.Human when Session.Current is null => "",
            SeatKind.Human => seat.Peer == Lobby.Host ? "hôte" : seat.Ready ? "prêt" : "en attente",
            SeatKind.Open when plays => "absent",
            _ => "",
        };
        var b = Btn("", () => PickSeat(seat.Id, key), on ? SeatLineOn : plays ? SeatLine : SeatLineOff, key);
        b.CustomMinimumSize = new Vector2(0, 44);
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // The start to exchange with is one that is played from.
        b.Disabled = swapping && !plays;
        b.AccessibilityName = $"Place {n} : {who}{(plays ? $", {race}" : "")}{(state.Length > 0 ? $", {state}" : "")}";
        if (!plays && !on) b.Draw += () =>
        {
            var (w, h) = (b.Size.X - 0.5f, b.Size.Y - 0.5f);
            Vector2[] corners = [new(0.5f, 0.5f), new(w, 0.5f), new(w, h), new(0.5f, h)];
            for (var i = 0; i < 4; i++) b.DrawDashedLine(corners[i], corners[(i + 1) % 4], UiTheme.FaceEdge, 1, 5);
        };

        var cells = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        cells.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        cells.OffsetLeft = 8;
        cells.OffsetRight = -12;
        cells.AddThemeConstantOverride("separation", 10);
        cells.AddChild(Badge(n, SeatColor(l, seat), SideOf(l, seat)));
        cells.AddChild(plays ? Scout(seat.Race, new Vector2(36, 36)) : new Control { CustomMinimumSize = new Vector2(36, 36), MouseFilter = Control.MouseFilterEnum.Ignore });
        var words = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", -4);
        var name = UiTheme.Text(who, plays ? Palette.Text : Palette.Muted, 17);
        name.ClipText = true;
        if (Named(seat)) name.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        words.AddChild(name);
        var how = seat.Personality is { } p ? Personalities.Defs[p].Name.ToLowerInvariant() : "au hasard";
        var sub = UiTheme.Text(!plays ? seat.Kind == SeatKind.Closed ? "Ne joue pas" : "Pour qui rejoint la partie" : seat.Kind == SeatKind.Bot ? $"{race}, {how}" : race, Palette.Muted);
        sub.ClipText = true;
        words.AddChild(sub);
        cells.AddChild(words);
        if (state.Length > 0)
        {
            var ready = seat.Kind == SeatKind.Human && seat.Peer != Lobby.Host && seat.Ready;
            var side = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            side.AddThemeConstantOverride("separation", 6);
            if (ready) side.AddChild(Tick(Palette.Ok));
            var word = UiTheme.Text(state, ready ? Palette.Ok : Palette.Muted, 16);
            word.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            side.AddChild(word);
            cells.AddChild(side);
        }
        b.AddChild(cells);
        return b;
    }

    /// <summary>A seat picked, in the list or on the map: its card shows, or, waited for, it exchanges its start with the one shown.</summary>
    void PickSeat(int id, string key)
    {
        var from = ShownSeat(Current).Id;
        if (swapping && id != from)
        {
            Edit(new LobbyRequest.Swap(from, id));
            seatShown = from;
        }
        else seatShown = id;
        swapping = false;
        Rebuild(key);
    }

    // The map.

    /// <summary>
    /// The map as the game will start on it, each seat's station or capital a button at its number
    /// and in its color; under it the seed, a new map, and the exchange of two starts. The host's
    /// to set, the others see it. A resumed campaign goes on with the save's.
    /// </summary>
    Control MapPane(Lobby l, Seat shown)
    {
        var pane = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        pane.AddThemeConstantOverride("separation", 8);
        mapPlate = new Control { CustomMinimumSize = new Vector2(MapWidth, MapHeight), ClipContents = true, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Pass };
        var plate = mapPlate;
        plate.Draw += () => plate.DrawRect(new Rect2(Vector2.Zero, plate.Size), MapGround);
        pane.AddChild(plate);
        if (l.Resumed)
        {
            var kept = Lines("La galaxie, les camps et la partie de la campagne sauvegardée par l'hôte, là où elle s'était arrêtée.", size: 16);
            kept.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            (kept.OffsetLeft, kept.OffsetRight) = (40, -40);
            kept.HorizontalAlignment = HorizontalAlignment.Center;
            kept.VerticalAlignment = VerticalAlignment.Center;
            plate.AddChild(kept);
            plate.AddChild(PlateEdge());
            return pane;
        }
        FillMap(l, shown);
        if (!Leads)
        {
            pane.AddChild(UiTheme.Text($"Graine {l.Seed}, choisie par l'hôte", Palette.Muted));
            return pane;
        }
        pane.AddChild(SeedRow(l, shown));
        return pane;
    }

    /// <summary>The frame over the map: the plate's two cut corners, and its steel edge.</summary>
    static Control PlateEdge()
    {
        var edge = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        edge.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        edge.Draw += () =>
        {
            const float Cut = UiTheme.PlateCut;
            var (w, h) = (edge.Size.X, edge.Size.Y);
            edge.DrawColoredPolygon([new(0, 0), new(Cut, 0), new(0, Cut)], PanelTone);
            edge.DrawColoredPolygon([new(w, h), new(w - Cut, h), new(w, h - Cut)], PanelTone);
            (w, h) = (w - 0.5f, h - 0.5f);
            edge.DrawPolyline([new(Cut, 0.5f), new(w, 0.5f), new(w, h - Cut), new(w - Cut, h), new(0.5f, h), new(0.5f, Cut), new(Cut, 0.5f)], UiTheme.Steel, 1);
        };
        return edge;
    }

    /// <summary>Draws the map in its plate and puts the starts on it: with the screen, and at each figure typed in the seed.</summary>
    void FillMap(Lobby l, Seat shown)
    {
        if (mapPlate is null) return;
        foreach (var child in mapPlate.GetChildren())
        {
            mapPlate.RemoveChild(child);
            child.QueueFree();
        }
        var battle = l.Mode != LobbyMode.Campaign;
        var map = LobbyMap.Of(l);
        var room = new Vector2(MapWidth, MapHeight);
        var size = map.Size * Math.Min(room.X / map.Size.X, room.Y / map.Size.Y);
        var canvas = new Control
        {
            Position = (room - size) / 2, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore,
            AccessibilityName = battle ? "Aperçu de la carte : chaque place a sa station, à son numéro et à sa couleur"
                : "Aperçu de la galaxie : chaque place a sa capitale, à son numéro et à sa couleur",
        };
        var starts = map.Starts.ConvertAll(s => (s.Seat, At: s.At * size));
        canvas.Draw += () =>
        {
            map.Draw(canvas);
            // Allies hold hands.
            foreach (var team in starts.Where(s => s.Seat.Team > 0).GroupBy(s => s.Seat.Team))
                foreach (var (a, b) in team.Zip(team.Skip(1))) canvas.DrawDashedLine(a.At, b.At, Palette.Text with { A = 0.6f }, 2, 5);
        };
        mapPlate.AddChild(canvas);
        mapPlate.AddChild(PlateEdge());
        const float Box = 36;
        foreach (var (seat, at) in starts)
        {
            var (n, key) = (l.Seats.IndexOf(seat) + 1, $"start:{seat.Id}");
            var b = Btn("", () => PickSeat(seat.Id, key), Bare, key);
            b.CustomMinimumSize = b.Size = new Vector2(Box, Box);
            b.Position = (canvas.Position + at - new Vector2(Box, Box) / 2).Clamp(Vector2.Zero, room - new Vector2(Box, Box)).Round();
            b.AccessibilityName = battle ? $"Station de la place {n}" : $"Capitale de la place {n}";
            var badge = Badge(n, SeatColor(l, seat), SideOf(l, seat), 28, !battle, seat == shown);
            badge.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            b.AddChild(badge);
            mapPlate.AddChild(b);
        }
    }

    /// <summary>
    /// What the lobby's map shows, before launching: its size, how it is drawn, and where each seat
    /// that plays starts, as a share of its size.
    /// </summary>
    sealed record LobbyMap(Vector2 Size, Action<Control> Draw, List<(Seat Seat, Vector2 At)> Starts)
    {
        public static LobbyMap Of(Lobby l)
        {
            var playing = l.Playing.ToList();
            if (l.Mode == LobbyMode.Campaign)
            {
                var layout = l.Layout();
                var size = new Vector2((float)layout.W, (float)layout.H);
                Vector2 At(PlanetDef p) => new Vector2((float)p.X, (float)p.Y) / size;
                return new(size, g =>
                {
                    foreach (var lane in layout.Lanes) g.DrawLine(At(layout.Planets[lane.A]) * g.Size, At(layout.Planets[lane.B]) * g.Size, LaneColor, 1, true);
                    foreach (var p in layout.Planets) g.DrawCircle(At(p) * g.Size, 4, Palette.Muted, true, -1, true);
                }, [.. playing.Zip(layout.Capitals, (s, c) => (s, At(layout.Planets[c])))]);
            }
            var o = l.Skirmish();
            var (w, h) = (Scenario.MapSizes[o.Size].W, Scenario.MapSizes[o.Size].H);
            var field = new Vector2((float)w, (float)h);
            // A mode's rules refuse to make a battle that does not hold together yet (a hosted lobby
            // waiting for its second player): no map until it does, as CreateSkirmish would throw.
            if (o.Mode != BattleMode.Standard && !Scenario.Check(o).Ok) return new(field, _ => { }, []);
            var world = Scenario.CreateSkirmish(o);
            return new(field, g => DrawField(g, world), [.. playing.Select((s, i) => (Seat: s, Station: Worlds.StationOf(world, Lobby.SideOf(i))))
                .Where(s => s.Station is not null).Select(s => (s.Seat, new Vector2((float)s.Station!.X, (float)s.Station.Y) / field))]);
        }
    }

    /// <summary>The map's seed, to type in or to draw again (a new map), and the exchange of two starts.</summary>
    HBoxContainer SeedRow(Lobby l, Seat shown)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var label = UiTheme.Text("Graine", Palette.Muted);
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(label);
        var input = new LineEdit
        {
            Text = l.Seed.ToString(CultureInfo.InvariantCulture), MaxLength = 6, Editable = l.Map != MapKind.Classic,
            CustomMinimumSize = new Vector2(74, 34), AccessibilityName = "Graine", TooltipText = "La même graine redonne la même carte.",
        };
        input.AddThemeFontOverride("font", UiTheme.Readout);
        input.TextChanged += text =>
        {
            var digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text)
            {
                input.Text = digits;
                input.CaretColumn = digits.Length;
            }
            Set(s => s with { Seed = Math.Max(1, int.TryParse(digits, out var v) ? v : 1) });
            FillMap(Current, ShownSeat(Current));
        };
        row.AddChild(input);
        var reroll = Plain("Nouvelle carte", () => Pick("act:reroll", () => Set(s => s with { Seed = NewSeed(), Map = MapKind.Random })), "act:reroll");
        reroll.TooltipText = "Une nouvelle graine, sur une carte aléatoire";
        reroll.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        row.AddChild(reroll);
        var swap = Plain(swapping ? "Choisis l'autre place" : "Échanger le départ", () => Pick("act:swap", () =>
        {
            seatShown = shown.Id;
            swapping = !swapping;
        }), "act:swap", variation: swapping ? Lit : null);
        swap.Disabled = !shown.Plays || l.Playing.Count() < 2;
        swap.TooltipText = l.Mode == LobbyMode.Campaign ? "L'ordre des places donne les capitales : les deux premières sont les plus éloignées."
            : l.TwoSided ? "La place choisie prend le départ d'une autre, et son camp avec." : "La place choisie prend le départ d'une autre, qui prend le sien.";
        row.AddChild(swap);
        return row;
    }

    // The rules.

    /// <summary>A rule's row: its name, its choices (two for the map: size and type), and what the one made does.</summary>
    sealed record Rule(string Name, List<Control> Sets, string About);

    /// <summary>
    /// The map's size and type, then the mode's own rules, a row each. Those changed from the usual
    /// ones are in amber, counted at the top, where "Par défaut" takes them all back.
    /// </summary>
    Control RulesPane(Lobby l)
    {
        var usual = LobbySettings.Usual(l);
        var now = LobbySettings.Of(l);
        var changed = 0;
        var rules = new List<Rule>();
        PanelContainer Row<T>(string key, string name, IEnumerable<(T Value, string Label)> items, Func<LobbySettings, T> of, Func<LobbySettings, T, LobbySettings> with,
            Func<T, string>? tip = null, Func<T, bool>? off = null) where T : struct
        {
            var all = items.ToList();
            int At(LobbySettings s) => all.FindIndex(x => x.Value.Equals(of(s)));
            if (At(now) != At(usual)) changed++;
            return Choices(key, name, [.. all.Select(x => new Pickable(x.Label, tip?.Invoke(x.Value), off?.Invoke(x.Value) ?? false))], At(now), At(usual),
                i => Set(s => with(s, all[i].Value)), Leads);
        }
        void Add(string name, string about, params Control[] sets) => rules.Add(new Rule(name, [.. sets], about));
        (bool, string)[] yesNo = [(false, "Non"), (true, "Oui")];

        var galaxy = l.Mode == LobbyMode.Campaign;
        // The classic galaxy has its own size; the classic battlefield comes in all of them.
        var own = galaxy && l.Map == MapKind.Classic;
        Add(galaxy ? "Galaxie" : "Carte", "",
            Row("size", "Taille", Scenario.MapSizes.Where(s => !galaxy || GalaxyGen.Offers(s.Key)).Select(s => (s.Key, s.Value.Name)),
                s => galaxy ? GalaxyGen.Fit(s.Size) : s.Size, (s, v) => s with { Size = v }, own ? _ => "La galaxie classique a sa taille." : null, _ => own),
            Row("map", "Type", [(MapKind.Random, "Aléatoire"), (MapKind.Classic, l.ClassicAllowed ? "Classique" : "Classique (à deux)")],
                s => s.Map, (s, v) => s with { Map = v }, off: v => v == MapKind.Classic && !l.ClassicAllowed));
        if (l.Mode == LobbyMode.Zones)
        {
            Add("Objectif", "Le premier camp à ce score gagne.",
                Row("zone", "Objectif", Lobby.ZoneTargets.Select(v => (v, $"{v} points")), s => s.ZoneTarget, (s, v) => s with { ZoneTarget = v }));
        }
        if (l.TwoSided)
        {
            var name = l.Mode == LobbyMode.Convoy ? "Durée du convoi" : "Durée de l'assaut";
            Add(name, "La défense gagne si elle tient jusque-là.",
                Row("assault", name, Lobby.AssaultLengths.Select(v => (v, $"{v} min")), s => s.AssaultMinutes, (s, v) => s with { AssaultMinutes = v }));
        }
        if (l.Mode == LobbyMode.Survival)
        {
            Add("Vagues", l.WaveStrength == 100 ? "La partie compte pour les records." : "Les records ne comptent que les parties aux vagues normales.",
                Row("waves", "Vagues", Lobby.WaveStrengths.Select(v => (v, WavesName(v))), s => s.WaveStrength, (s, v) => s with { WaveStrength = v }));
        }
        if (l.Mode == LobbyMode.Attrition)
        {
            Add("Renforts", "Gratuits, chaque minute.",
                Row("waves", "Renforts", Lobby.WaveStrengths.Select(v => (v, ReinforcementsName(v))), s => s.WaveStrength, (s, v) => s with { WaveStrength = v }));
        }
        if (l.HasTerrain)
        {
            Add("Terrain", l.Terrain == TerrainDensity.None ? "Rien entre les stations." : "Nébuleuses, astéroïdes, mines et puits : les mêmes autour de chaque place.",
                Row("terrain", "Terrain", [(TerrainDensity.None, "Aucun"), (TerrainDensity.Light, "Léger"), (TerrainDensity.Dense, "Dense")], s => s.Terrain, (s, v) => s with { Terrain = v }));
        }
        if (l.HasCredits)
        {
            Add("Crédits de départ", "Pour chaque camp.",
                Row("credits", "Crédits de départ", Lobby.StartCredits.Select(v => (v, HudKit.N(v))), s => s.Credits, (s, v) => s with { Credits = v }));
        }
        if (l.HasRaid)
        {
            Add("Raid", l.Raid ? $"Un Colosse neutre garde un coin de la carte : {Raids.Bounty:0} crédits à qui l'abat." : "Pas de Colosse neutre sur la carte.",
                Row("raid", "Raid", yesNo, s => s.Raid, (s, v) => s with { Raid = v }));
        }
        if (l.HasFog)
        {
            Add("Brouillard", l.Fog ? "Tu ne vois que ce que voient tes vaisseaux et tes bâtiments." : "Toute la carte est visible.",
                Row("fog", "Brouillard de guerre", yesNo, s => s.Fog, (s, v) => s with { Fog = v }));
        }
        if (galaxy) CampaignRules();

        var pane = new VBoxContainer();
        pane.AddThemeConstantOverride("separation", 0);
        var head = new HBoxContainer { CustomMinimumSize = new Vector2(0, lobbyRoom.Low ? 28 : 32) };
        head.AddThemeConstantOverride("separation", 12);
        head.AddChild(Head("Règles"));
        var count = UiTheme.Text(!Leads ? "Choisies par l'hôte" : changed == 0 ? "Toutes par défaut" : changed == 1 ? "1 réglage changé, en ambre" : $"{changed} réglages changés, en ambre", Palette.Muted);
        count.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        count.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        head.AddChild(count);
        if (Leads && changed > 0)
        {
            var reset = Plain("Par défaut", () => Pick("size:1", () => Set(_ => usual)), "act:usual", 28);
            reset.TooltipText = "Remet la carte et les règles habituelles du mode ; la graine reste.";
            head.AddChild(reset);
        }
        pane.AddChild(head);
        foreach (var rule in rules)
        {
            pane.AddChild(new ColorRect { Color = Palette.Hex(0x1f2a39), CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, lobbyRoom.Low ? 32 : 39) };
            row.AddThemeConstantOverride("separation", 12);
            var name = UiTheme.Text(rule.Name, size: 16);
            name.CustomMinimumSize = new Vector2(RuleName, 0);
            name.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(name);
            foreach (var set in rule.Sets) row.AddChild(set);
            if (rule.About.Length > 0)
            {
                var about = Lines(rule.About);
                about.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                about.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                row.AddChild(about);
            }
            pane.AddChild(row);
        }
        return pane;

        // The campaign's: what each choice made does in a line, the rest told on its buttons.
        void CampaignRules()
        {
            Add("Paix de départ", l.Peace == 0 ? "Les attaques sont permises dès le début." : "Aucune attaque entre grands camps pendant ce temps.",
                Row("peace", "Paix de départ", CampaignSetup.PeaceMinutes.Order().Select(v => (v, v == 0 ? "Aucune" : $"{v} min")), s => s.Peace, (s, v) => s with { Peace = v },
                    _ => "Aucune attaque entre grands camps pendant ce temps. Les planètes libres sont tenues par des indépendants à vaincre, "
                        + "et chaque capitale relève ses plateformes."));
            FleetCap[] caps = [FleetCap.Low, FleetCap.Normal, FleetCap.High];
            Add("Plafond de flotte", l.FleetCap switch
            {
                FleetCap.Low => "Points par camp. Pour une petite machine.",
                FleetCap.High => "Points par camp. Pour une grosse machine.",
                _ => "Points par camp ; passé le plafond, plus de production.",
            }, Row("fleetcap", "Plafond de flotte", caps.Select(v => (v, FleetCapName(v))), s => s.FleetCap, (s, v) => s with { FleetCap = v },
                cap => $"Chaque camp possède au plus {Reserves.CapPoints(cap)} points de flotte sur la carte, vaisseaux en file compris (une frégate 2, "
                    + "un croiseur 4, un cuirassé 6, un Titan 12 ; les petits appareils par escouade : un bombardier, un tiers de point) ; passé le plafond, "
                    + "les chantiers ne produisent plus. Toute la flotte d'une planète se bat. "
                    + cap switch { FleetCap.Low => "Pour une petite machine.", FleetCap.High => "Pour une grosse machine.", _ => "" }));
            Add("Victoire", l.Control ? $"Tenir les deux tiers des planètes pendant {HudKit.N(Galaxies.ControlTime / 60)} min gagne aussi." : "La dernière équipe qui a encore des planètes gagne.",
                Row("control", "Victoire", [(true, "Contrôle"), (false, "Élimination")], s => s.Control, (s, v) => s with { Control = v }, control => control
                    ? $"Une équipe qui tient les deux tiers des planètes pendant {HudKit.N(Galaxies.ControlTime / 60)} minutes gagne, comme celle qui élimine toutes les autres. Les alliances signées en jeu ne comptent pas."
                    : "La campagne ne finit que lorsqu'une seule équipe a encore des planètes."));
            Add("Nomades", l.Nomads switch
            {
                NomadLevel.Off => "Ni camp ni caravane.",
                NomadLevel.Few => "Des camps neutres entre les capitales, une caravane, un raid parfois.",
                _ => "Plus de camps, des raids fréquents, des mercenaires à engager.",
            }, Row("nomads", "Nomades", [(NomadLevel.Off, "Absents"), (NomadLevel.Few, "Rares"), (NomadLevel.Many, "Nombreux")], s => s.Nomads, (s, v) => s with { Nomads = v },
                level => level switch
                {
                    NomadLevel.Off => "Pas de nomades : ni camp ni caravane.",
                    NomadLevel.Few => "Un camp nomade des Errants tient une planète entre chaque capitale et son plus proche rival : trois frégates et un soutien, "
                        + "qui ne bougent jamais. Les prendre est facultatif. Une caravane nomade traverse parfois la carte : à couler pour sa prime. De temps en temps, un camp lance une petite bande contre la planète voisine : "
                        + "crédits, production et flotte isolée en jeu, butin à qui la repousse.",
                    _ => "Jusqu'à deux camps nomades entre chaque capitale et son plus proche rival, la caravane, et en plus : un camp lance une petite bande toutes les deux minutes environ "
                        + "contre la planète voisine (celle du joueur ou d'une IA, la plus proche) : crédits et production en jeu, butin à qui la repousse ; des mercenaires campent près d'un camp, à engager contre des crédits.",
                }));
        }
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

    /// <summary>The lanes between planets, a little bluer than the panel's lines.</summary>
    static readonly Color LaneColor = Palette.Hex(0x34405a);

    /// <summary>The color a slot shows, its side's when colors are adapted.</summary>
    static Color SlotColor(Slot s) => Palette.Hex(Palette.SideRgb(s.Side, s.Color ?? Worlds.DefaultColor(s.Side, s.Race)));

    /// <summary>A battlefield as it starts: its fields and terrain, each slot's station at `label` and in its color.</summary>
    static void DrawBattleMap(Control g, World world, IReadOnlyList<Slot> slots, Func<int, string> label)
    {
        Ground(g);
        DrawField(g, world);
        for (var k = 0; k < slots.Count; k++)
        {
            if (Worlds.StationOf(world, slots[k].Side) is not { } e) continue;
            Mark(g, new Vector2((float)(e.X / world.Width), (float)(e.Y / world.Height)) * g.Size, slots[k].Side, SlotColor(slots[k]), label(k));
        }
        Edge(g);
    }

    /// <summary>What a battlefield holds besides its stations: its asteroid fields and terrain; in gold, the neutral colossus and the beacons to hold.</summary>
    static void DrawField(Control g, World world)
    {
        var (sx, sy) = (g.Size.X / world.Width, g.Size.Y / world.Height);
        foreach (var f in world.Fields)
        {
            g.DrawCircle(new Vector2((float)(f.X * sx), (float)(f.Y * sy)), (float)Math.Max(2, f.Radius * sx), Palette.Line, true, -1, true);
        }
        Battle.BattleScreen.DrawTerrainMap(g, world.Terrain, sx, sy);
        void Gem(double x, double y, float r)
        {
            var at = new Vector2((float)(x * sx), (float)(y * sy));
            g.DrawColoredPolygon([at + new Vector2(0, -r), at + new Vector2(r, 0), at + new Vector2(0, r), at + new Vector2(-r, 0)], Palette.Of(Faction.Errant));
        }
        foreach (var b in world.Mode.Beacons) Gem(b.X, b.Y, 7);
        foreach (var e in world.Entities) if (e.Kind == EntityKind.Ship && e.Side == Faction.Errant && e.Cls == ShipClass.Colossus) Gem(e.X, e.Y, 8);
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

    /// <summary>A station's mark on a map: a square, its side's shape with adapted colors; its number beside it.</summary>
    static void Mark(Control g, Vector2 at, Side side, Color color, string text)
    {
        if (Palette.Marked) Draw.Mark(g, side, at.X, at.Y, 6, color, 1);
        else g.DrawRect(new Rect2(at.X - 5, at.Y - 5, 10, 10), color);
        var pos = new Vector2(Math.Min(at.X + 8, g.Size.X - 10), Math.Max(at.Y - 4, 12));
        g.DrawStringOutline(Bold, pos, text, HorizontalAlignment.Left, -1, 13, 4, Palette.Bg);
        g.DrawString(Bold, pos, text, HorizontalAlignment.Left, -1, 13, color);
    }
}
