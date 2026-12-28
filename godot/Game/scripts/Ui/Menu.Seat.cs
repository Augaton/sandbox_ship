// The card of the seat shown in the lobby: who takes it and how a bot there plays, its race, its
// team, its color. The seat's own player and the one who leads may change it (Sim's LobbyRules has
// the last word); for the others it only tells.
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
    const float CardWidth = 284;

    /// <summary>The seat this machine's player sits at.</summary>
    bool Yours(Seat seat) => seat.Kind == SeatKind.Human && seat.Peer == Me;

    /// <summary>The seat whose card shows: the one picked, else the player's own.</summary>
    Seat ShownSeat(Lobby l) => l.Seats.Find(s => s.Id == seatShown) ?? l.Seats.Find(Yours) ?? l.Seats[0];

    /// <summary>The side a seat will play; null when nobody plays it.</summary>
    static Side? SideOf(Lobby l, Seat seat) => seat.Plays ? Lobby.SideOf(l.Playing.ToList().IndexOf(seat)) : null;

    /// <summary>The color a seat will show in the game, its side's with adapted colors; grey when nobody plays it.</summary>
    static Color SeatColor(Lobby l, Seat seat) => Palette.Hex(SideOf(l, seat) is { } side ? Palette.SideRgb(side, seat.Color) : 0x5b6880);

    /// <summary>The color a player shows in a lobby, by peer; grey without a seat.</summary>
    public static Color PlayerColor(Lobby l, int? peer) => l.Seats.Find(s => s.Kind == SeatKind.Human && s.Peer == peer) is { } seat ? SeatColor(l, seat) : Palette.Muted;

    /// <summary>Who takes a seat, in a word or by name.</summary>
    string SeatWho(Seat seat) => seat.Kind switch
    {
        SeatKind.Human => Yours(seat) ? "Toi" : Session.Current?.Room?.NameOf(seat.Peer) ?? "Joueur",
        SeatKind.Bot => "Bot",
        SeatKind.Open => seat.Reserved ?? "Place libre",
        _ => "Fermée",
    };

    /// <summary>Whether SeatWho gives a player's name, which nothing translates.</summary>
    bool Named(Seat seat) => seat.Kind == SeatKind.Human && !Yours(seat) || seat.Reserved is not null && seat.Kind == SeatKind.Open;

    /// <summary>Why a seat that plays cannot be changed from here; null when it can.</summary>
    string? SeatLocked(Lobby l, Seat seat) =>
        l.Resumed ? "Campagne reprise : chacun garde sa place, sa race, sa couleur et son équipe."
        : !Mine(seat) ? "Réglée par l'hôte ou par son joueur."
        : null;

    Control SeatCard(Lobby l, Seat seat)
    {
        var n = l.Seats.IndexOf(seat) + 1;
        var key = $"seat:{seat.Id}";
        var plate = HudKit.Plate(12, 11, Palette.Accent);
        plate.MouseFilter = Control.MouseFilterEnum.Pass;
        plate.CustomMinimumSize = new Vector2(CardWidth, 0);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 6);
        plate.AddChild(col);

        var top = new HBoxContainer { CustomMinimumSize = new Vector2(0, 30) };
        top.AddThemeConstantOverride("separation", 10);
        top.AddChild(Badge(n, SeatColor(l, seat), SideOf(l, seat), 26));
        var title = Head($"Place {n}", 20);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        top.AddChild(title);
        // Your own seat stays: without a seat "Toi" the game does not start (Lobby.Problems), and a
        // server refuses it to any player but its host.
        if (Leads && !l.Resumed && !Yours(seat) && l.Seats.Count > 1)
        {
            // Once it is gone, the seat that takes its place shows, or the one before.
            var next = n < l.Seats.Count ? l.Seats[n] : l.Seats[n - 2];
            var remove = Plain("Retirer", () =>
            {
                (seatShown, swapping) = (next.Id, false);
                Pick($"seat:{next.Id}", () => Edit(new LobbyRequest.Remove(seat.Id)));
            }, $"{key}:remove", 30);
            remove.AccessibilityName = $"Retirer la place {n}";
            top.AddChild(remove);
        }
        col.AddChild(top);

        // Resumed, the host only gives a player's seat to a bot, or keeps it for them.
        if (Leads && (!l.Resumed || seat.Reserved is not null && seat.Kind != SeatKind.Human)) col.AddChild(Field("Joueur", KindDrop(l, seat, key, n), 84));
        else
        {
            var who = UiTheme.Text(SeatWho(seat), size: 17);
            if (Named(seat)) who.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
            col.AddChild(Field("Joueur", who, 84));
        }
        if (seat.Kind == SeatKind.Bot) col.AddChild(Field("Personnalité", PersonalityDrop(l, seat, key, n), 84));

        if (!seat.Plays)
        {
            col.AddChild(Lines(seat.Kind == SeatKind.Closed ? "Personne ne prend cette place." : "La place attend un joueur. Il choisira sa race et sa couleur.", size: 16));
            // Without the host's rights, a player may still move to an open seat.
            if (seat.Kind == SeatKind.Open && !Leads && l.Seats.Exists(Yours))
            {
                var claim = Plain("Prendre cette place", () => Pick(key, () => Edit(new LobbyRequest.SetKind(seat.Id, SeatKind.Human))), $"{key}:claim");
                claim.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                col.AddChild(claim);
            }
            return plate;
        }
        var why = SeatLocked(l, seat);
        col.AddChild(RaceRow(seat, key, n, why));
        col.AddChild(Lines(why ?? Factions.Defs[seat.Race].Trait.Description, size: 14));
        col.AddChild(Field("Équipe", TeamChoices(l, seat, key, n, why), 58));
        col.AddChild(Palette.Marked ? Lines("Avec les couleurs adaptées, chaque place a la sienne (Options, Accessibilité).", size: 14) : ColorRow(l, seat, key, n, why));
        return plate;
    }

    /// <summary>The races, four a row, each its emblem and its name; the one played lit.</summary>
    GridContainer RaceRow(Seat seat, string key, int n, string? why)
    {
        var row = new GridContainer { Columns = 4 };
        row.AddThemeConstantOverride("h_separation", 6);
        row.AddThemeConstantOverride("v_separation", 6);
        foreach (var race in Factions.All)
        {
            var def = Factions.Defs[race];
            var (r, k) = (race, $"{key}:race:{race}");
            var b = Btn("", () => Pick(k, () => Edit(new LobbyRequest.SetRace(seat.Id, r))), race == seat.Race ? RaceOn : RaceOff, k);
            b.CustomMinimumSize = new Vector2(0, 52);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Disabled = why is not null;
            b.AccessibilityName = $"Race de la place {n} : {def.Name}";
            b.TooltipText = b.AccessibilityDescription = $"{def.Trait.Name} : {def.Trait.Description}";
            var cells = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            cells.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            cells.AddThemeConstantOverride("separation", -1);
            cells.AddChild(Picture(Logos.Emblem(race, 2), new Vector2(40, 30)));
            var name = UiTheme.Text(def.Name);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            cells.AddChild(name);
            b.AddChild(cells);
            row.AddChild(b);
        }
        return row;
    }

    /// <summary>The seat's team: alone or one of three, the two sides of an assault or a convoy, or survival's one team.</summary>
    Control TeamChoices(Lobby l, Seat seat, string key, int n, string? why)
    {
        var teams = l.TeamsLocked ? [1] : l.TwoSided ? new[] { 1, 2 } : [0, 1, 2, 3];
        var items = teams.Select(t => t == 0 ? new Pickable("Seul", "Sans allié : contre tous les autres.", why is not null)
            : l.TeamsLocked || l.TwoSided ? new Pickable(CampName(l, t), l.TeamsLocked ? "En survie, tout le monde fait équipe contre les vagues." : null, l.TeamsLocked || why is not null)
            : new Pickable(t.ToString(System.Globalization.CultureInfo.InvariantCulture), null, why is not null, $"Équipe {t}")).ToList();
        return Choices($"{key}:team", $"Équipe de la place {n}", items, Array.IndexOf(teams, seat.Team), null, i => Edit(new LobbyRequest.SetTeam(seat.Id, teams[i])), fill: true);
    }

    /// <summary>The nine colors, those other seats took faded; the seat's own ringed.</summary>
    HBoxContainer ColorRow(Lobby l, Seat seat, string key, int n, string? why)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        for (var i = 0; i < Lobby.Colors.Count; i++)
        {
            var (color, k) = (Lobby.Colors[i], $"{key}:color:{i}");
            var (on, free) = (color == seat.Color, l.ColorFree(seat, color));
            var b = Btn("", () => Pick(k, () => Edit(new LobbyRequest.SetColor(seat.Id, color))), Bare, k);
            b.CustomMinimumSize = new Vector2(28, 28);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Disabled = !free || why is not null;
            b.AccessibilityName = $"Couleur de la place {n} : {ColorNames[i]}";
            b.TooltipText = free ? ColorNames[i] : $"{ColorNames[i]} : déjà prise";
            b.Draw += () =>
            {
                var mid = (b.Size / 2).Floor();
                void Square(float r, Color c) => b.DrawRect(new Rect2(mid - new Vector2(r, r), new Vector2(r, r) * 2), c);
                if (on) Square(13, Colors.White);
                if (on) Square(11, UiTheme.Ink with { A = 1 });
                Square(on ? 9 : 10, Palette.Hex(color) with { A = free && (why is null || on) ? 1 : 0.32f });
            };
            row.AddChild(b);
        }
        return row;
    }

    /// <summary>
    /// Who takes the seat, for the one who leads: they, a bot at one of the difficulties and, over
    /// the network, a remote player (free until one sits there, then by name) or nobody.
    /// </summary>
    OptionButton KindDrop(Lobby l, Seat seat, string key, int n)
    {
        var net = Session.Current?.Room;
        var remote = seat.Kind == SeatKind.Human && !Yours(seat);
        var choices = new List<(string Label, LobbyRequest.SetKind Ask, bool On, string? Tip)>();
        if (!l.Resumed) choices.Add(("Toi", new(seat.Id, SeatKind.Human), Yours(seat), "Tu t'assois à cette place."));
        foreach (var d in Enum.GetValues<Difficulty>())
        {
            choices.Add(($"Bot, {Worlds.Difficulties[d].Name.ToLowerInvariant()}", new(seat.Id, SeatKind.Bot, d), seat.Kind == SeatKind.Bot && seat.Difficulty == d,
                Worlds.Difficulties[d].Description));
        }
        if (net is not null)
        {
            var free = seat.Reserved is { } name ? $"Réservée à {name}" : "Joueur distant";
            choices.Add((remote ? net.NameOf(seat.Peer) : free, new(seat.Id, SeatKind.Open), remote || seat.Kind == SeatKind.Open,
                "Une place libre pour qui rejoint ; un joueur qui part la libère."));
            if (!l.Resumed) choices.Add(("Fermée", new(seat.Id, SeatKind.Closed), seat.Kind == SeatKind.Closed, "Personne ne prend cette place."));
        }
        var drop = Drop($"{key}:kind", $"Place {n}", choices.Select(c => c.Label), choices.FindIndex(c => c.On), i =>
        {
            var ask = choices[i].Ask;
            var left = net is null && ask.Kind == SeatKind.Human ? l.Seats.Find(Yours) : null;
            Edit(ask);
            // Alone, the seat you leave goes to a bot: nobody will come to take it.
            if (left is not null) Edit(new LobbyRequest.SetKind(left.Id, SeatKind.Bot, left.Difficulty));
        });
        for (var i = 0; i < choices.Count; i++) if (choices[i].Tip is { } tip) drop.SetItemTooltip(i, tip);
        if (seat.Kind == SeatKind.Bot) drop.TooltipText = Worlds.Difficulties[seat.Difficulty].Description;
        return drop;
    }

    /// <summary>
    /// How a bot plays: drawn at random by default (from the seed, when the game starts), or one
    /// of the personalities, each item telling what it does. A resumed campaign's bots keep theirs.
    /// </summary>
    OptionButton PersonalityDrop(Lobby l, Seat seat, string key, int n)
    {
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

    /// <summary>
    /// A choice among several, as a compact drop-down list: `pick` gets the index chosen, then the
    /// screen is rebuilt with the focus back on it. Its width is its column's, a long item cut short.
    /// </summary>
    OptionButton Drop(string key, string name, IEnumerable<string> items, int selected, Action<int> pick)
    {
        var drop = new OptionButton
        {
            CustomMinimumSize = new Vector2(0, 32), FocusMode = Control.FocusModeEnum.All, MouseFilter = Control.MouseFilterEnum.Pass,
            AccessibilityName = name, FitToLongestItem = false, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        foreach (var item in items) drop.AddItem(item);
        drop.Selected = selected;
        drop.ItemSelected += at => Callable.From(() => Pick(key, () => pick((int)at))).CallDeferred();
        first ??= drop;
        keyed[key] = drop;
        return drop;
    }
}
