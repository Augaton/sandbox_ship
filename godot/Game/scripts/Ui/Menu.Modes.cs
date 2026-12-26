// The choice of a mode, over the whole window: the modes in a list on the left, the one picked
// played out behind by the game's own ships (Ui/ModeStage.cs), and under that scene what it is
// about, how it is won, and its buttons: its lobby (Menu.Lobby.cs), or the game at once with the
// settings of the last one. After the mockup of 2026-12-26.
using System.Globalization;
using Godot;
using SandboxShip.Core;
using SandboxShip.Network;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Menu
{
    /// <summary>
    /// An entry of the new game's list: its name and what is to be done in a few words, how many
    /// play it (in the list, and in full), then what shows once picked: what it is about, its facts,
    /// what its button says and does, its scene; its mode if it has a lobby.
    /// </summary>
    sealed record Choice(string Key, string Name, string Goal, string About, string Count, string Players, (string, string, Color?)[] Facts, string Cta, Action Open, Func<ModeScene> Scene, LobbyMode? Mode);

    /// <summary>The entry picked.</summary>
    string? peek;
    readonly Dictionary<string, Button> choiceRows = [];
    VBoxContainer? choiceDetail;
    Tween? choiceFade;

    /// <summary>From this width on, the modes have room for larger titles and margins.</summary>
    const float Roomy = 1400;
    /// <summary>What the text under the scene and the footer take of the window's height; what a group's title takes in the list, and the gap over it.</summary>
    const float TextRoom = 322;
    const int GroupHead = 22, GroupGap = 12;

    Choice ModeChoice(LobbyMode m)
    {
        var (_, name, about) = Modes.First(x => x.Mode == m);
        // The lobby kept for it says its numbers: the score to reach, the time to hold.
        var kept = hosting ? null : lobbies.GetValueOrDefault(m);
        var l = kept ?? Lobby.Create(m, 1);
        const string Alone = "Être le dernier camp à garder une station.", Free = "Libres, ou chacun pour soi.";
        var (goal, win, note, teams) = m switch
        {
            LobbyMode.Campaign => ("Conquérir la galaxie", l.Control ? "Éliminer les rivaux, ou tenir deux tiers de la galaxie." : "Éliminer les rivaux.",
                "Tes vaisseaux gardent leurs dégâts d'une bataille à l'autre.", Free),
            LobbyMode.Survival => ("Tenir contre les vagues", "Tenir le plus longtemps possible : la partie dure tant qu'une station tient.",
                $"La première vague arrive après {(int)Survival.Grace / 60} min {(int)Survival.Grace % 60}, un boss toutes les {Survival.BossEvery} vagues.", "Tous ensemble contre les vagues."),
            LobbyMode.Zones => ("Tenir les balises", $"Atteindre {l.ZoneTarget} points le premier, en gardant une station.",
                $"Une balise se prend en {ZoneControl.CaptureTime:0} secondes et démasque les vaisseaux camouflés.", Free),
            LobbyMode.Assault => ("Prendre ou tenir la forteresse", $"Équipe 1 : garder une station pendant {l.AssaultMinutes} minutes. Équipe 2 : toutes les détruire avant.",
                "La forteresse part avec une station de niveau 4 et trois plateformes.", "Défense contre attaque."),
            LobbyMode.Regicide => ("Abattre les vaisseaux amiraux", "Abattre les vaisseaux amiraux ennemis. Le tien porte la couronne.",
                $"Après {Regicide.SuddenDeath / 60:0} minutes, mort subite : les amiraux ne se réparent plus.", Free),
            LobbyMode.ColossusHunt => ("Porter le coup fatal au Colosse", "Porter le coup fatal. Détruire toutes les stations ennemies gagne aussi.", "Le Colosse ne se répare jamais.", Free),
            LobbyMode.Convoy => ("Escorter ou arrêter le transport", $"Équipe 1 : abattre le transporteur, ou tenir {l.AssaultMinutes} minutes. Équipe 2 : le mener à bon port.",
                "Il n'avance qu'escorté, et s'arrête dès qu'un ennemi l'approche.", "Défense contre escorte."),
            LobbyMode.Attrition => ("Se battre sans rien construire", Alone, "Les renforts sont les mêmes pour tous, et de plus en plus lourds.", Free),
            LobbyMode.Sandbox => ("Essayer ce que tu veux", null, null, Free),
            _ => ("Détruire les stations ennemies", Alone, "Un Colosse neutre peut rôder loin des stations : l'abattre rapporte.", Free),
        };
        var facts = new List<(string, string, Color?)>();
        if (win is not null) facts.Add(("But", win, null));
        if (note is not null) facts.Add(("À savoir", note, null));
        facts.Add(("Équipes", teams, null));
        if (!hosting) facts.Add(("Réglages", kept is not null ? Summary(l, false) : $"{Summary(l, false)} (par défaut)", null));
        return new Choice($"mode:{m}", name, goal, about, $"{Lobby.MinPlayers(m)}-{Lobby.MaxSeats}", Players(m), [.. facts], "Choisir ce mode",
            () => OpenLobby(m), () => ModeScenes.Of(m), m);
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
            Titled(online ? "Héberger en ligne" : "Héberger en local", parent: "Multijoueur");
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
                new Choice("tutorial", "Didacticiel", "Apprendre à se battre", "Une bataille guidée, une chose à la fois : sélectionner, produire, attaquer.", "1", "1 joueur", [],
                    "Lancer le didacticiel", () => Main.Instance.StartBattle(Tutorial.Options()), ModeScenes.FirstBattle, null),
                new Choice("campaign-tutorial", "Didacticiel de campagne", "Apprendre la carte galactique", "La galaxie pas à pas : flottes, renforts, diplomatie. Ne touche pas à tes sauvegardes.", "1", "1 joueur", [],
                    "Lancer le didacticiel", Main.Instance.StartCampaignTutorial, ModeScenes.FirstCampaign, null),
                ModeChoice(LobbyMode.Sandbox),
            ]));
        }
        var all = groups.SelectMany(g => g.Items).ToList();
        // A newcomer is shown the tutorial; the others, the mode they played last, or the skirmish.
        if (all.All(c => c.Key != peek))
        {
            peek = lobbies.ContainsKey(mode) ? $"mode:{mode}" : !hosting && PlayerProfile.Current.Stats.Battles == 0 ? "tutorial" : $"mode:{LobbyMode.Skirmish}";
        }

        // The list takes the height the window leaves it, its rows on two lines if they can be.
        var window = root.Size;
        var (listWidth, gap) = window.X >= Roomy ? (344, 56) : (312, 36);
        var host = hosting ? HostBox() : null;
        var free = window.Y - PadTop - PadBottom - header.GetCombinedMinimumSize().Y - 2 * 18 - 40
            - groups.Count * GroupHead - (groups.Count - 1) * GroupGap - (host is null ? 0 : host.GetCombinedMinimumSize().Y + GroupGap);
        var row = Math.Clamp((int)(free / all.Count), 34, 52);
        var (list, side) = Panes(listWidth, null, gap);
        // Nothing but text in both: smoothed, or letters lose a row of pixels at a scale that is not whole (125 % at 1080p).
        list.TextureFilter = side.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        list.AddThemeConstantOverride("separation", GroupGap);
        choiceRows.Clear();
        foreach (var (name, items) in groups)
        {
            var group = new VBoxContainer();
            group.AddThemeConstantOverride("separation", 0);
            var head = UiTheme.Text(name, Palette.Muted, 13);
            head.CustomMinimumSize = new Vector2(0, GroupHead);
            group.AddChild(Spaced(head, 0, 0, 15));
            foreach (var c in items) group.AddChild(ChoiceEntry(c, row));
            list.AddChild(group);
        }
        if (host is not null) list.AddChild(host);

        var sill = window.Y - TextRoom;
        var wall = PadX + listWidth;
        stage.Lay(new Rect2(wall + 24, 20, window.X - wall - 44, sill - 32), wall, sill);
        side.AddChild(Spacer());
        choiceDetail = new VBoxContainer();
        choiceDetail.AddThemeConstantOverride("separation", 18);
        side.AddChild(choiceDetail);
        ShowChoice(all.First(c => c.Key == peek));
        Footer(("↑", null), ("↓", "parcourir"), ("Entrée", "choisir"), ("Échap", "retour"));
        first = choiceRows.GetValueOrDefault(peek!) ?? first;
    }

    /// <summary>Hosting: who sees the game, and its password, under the modes.</summary>
    Control HostBox()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(PasswordField("Mot de passe de la partie, facultatif", hostPassword, "aucun : ouverte à tous", text => hostPassword = text, true));
        box.AddChild(UiTheme.Text(online ? "Tous les joueurs la voient, en ligne." : "Ton réseau la voit dans sa liste.", Palette.Muted, 13));
        return Spaced(box, 0, 0, 15);
    }

    /// <summary>
    /// An entry of the list: its name over what is to be done, if the row is high enough, and how many
    /// play it. A click or the arrows pick it; a double click, or Entrée on the one picked, opens it.
    /// </summary>
    Button ChoiceEntry(Choice c, int height)
    {
        var b = Btn("", () => Choose(c), c.Key == peek ? ItemOn : Item, c.Key);
        b.CustomMinimumSize = new Vector2(0, height);
        b.AccessibilityName = $"{c.Name}, {c.Players} : {c.About}";
        var cells = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        cells.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        cells.OffsetLeft = 15;
        cells.OffsetRight = -12;
        cells.AddThemeConstantOverride("separation", 8);
        var words = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        words.AddThemeConstantOverride("separation", 0);
        words.AddChild(Line(c.Name, Palette.Text, UiTheme.FontSize));
        if (height >= 40) words.AddChild(Line(c.Goal, Palette.Muted, 12));
        cells.AddChild(words);
        var count = UiTheme.Text(c.Count, Palette.Muted, 12);
        count.VerticalAlignment = VerticalAlignment.Center;
        count.SizeFlagsVertical = Control.SizeFlags.Fill;
        cells.AddChild(count);
        b.AddChild(cells);
        b.FocusEntered += () =>
        {
            if (viaKeys) Peek(c);
        };
        b.GuiInput += e =>
        {
            if (e is InputEventMouseButton { DoubleClick: true, ButtonIndex: MouseButton.Left }) Callable.From(c.Open).CallDeferred();
        };
        choiceRows[c.Key] = b;
        return b;

        // A name too long for the row, in another language, ends in an ellipsis rather than widening the list.
        static Label Line(string text, Color color, int size)
        {
            var l = UiTheme.Text(text, color, size);
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            return l;
        }
    }

    void Choose(Choice c)
    {
        if (peek == c.Key && viaKeys) c.Open();
        else Peek(c);
    }

    void Peek(Choice c)
    {
        if (peek == c.Key) return;
        peek = c.Key;
        foreach (var (key, row) in choiceRows) row.ThemeTypeVariation = key == c.Key ? ItemOn : Item;
        ShowChoice(c);
        choiceFade?.Kill();
        choiceDetail!.Modulate = Colors.White;
        if (Settings.Current.ReduceMotion) return;
        choiceDetail.Modulate = Colors.White with { A = 0 };
        choiceFade = CreateTween();
        choiceFade.TweenProperty(choiceDetail, "modulate:a", 1.0, Rise);
    }

    /// <summary>The entry picked: its scene, then under it who plays, its name, what it is about, its facts beside, and its buttons.</summary>
    void ShowChoice(Choice c)
    {
        if (choiceDetail is null || !IsInstanceValid(choiceDetail)) return;
        foreach (var child in choiceDetail.GetChildren())
        {
            choiceDetail.RemoveChild(child);
            child.QueueFree();
        }
        stage.Play(c.Scene());
        var roomy = root.Size.X >= Roomy;
        var halves = new HBoxContainer();
        halves.AddThemeConstantOverride("separation", roomy ? 56 : 32);
        var what = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        what.AddThemeConstantOverride("separation", 2);
        what.AddChild(UiTheme.Text(c.Players, Palette.Accent, 14));
        var name = UiTheme.Text(c.Name, size: roomy ? 36 : 28);
        name.AddThemeFontOverride("font", Bold);
        what.AddChild(name);
        var about = Paragraph(c.About, Palette.Text, 16);
        about.CustomMinimumSize = new Vector2(c.Facts.Length > 0 ? 300 : 600, 0);
        if (c.Facts.Length == 0) about.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        what.AddChild(Spaced(about, 6, 0));
        halves.AddChild(what);
        if (c.Facts.Length > 0)
        {
            var facts = Facts(c.Facts, 84);
            facts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            facts.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
            facts.SizeFlagsStretchRatio = 1.25f;
            halves.AddChild(facts);
        }
        choiceDetail.AddChild(halves);
        if (hosting && hostError is not null) choiceDetail.AddChild(Paragraph(hostError, Palette.Danger, 14));
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        actions.AddChild(Btn(c.Cta, c.Open, Primary, "act:choose"));
        if (c.Mode is { } m && !hosting) actions.AddChild(Btn("Lancer avec ces réglages", () => LaunchNow(m), key: "act:now"));
        choiceDetail.AddChild(actions);
    }

    /// <summary>Starts a mode at once with the settings its lobby was left with; a lobby that is not ready to start is shown instead.</summary>
    void LaunchNow(LobbyMode m)
    {
        mode = m;
        if (!lobbies.ContainsKey(m)) lobbies[m] = Lobby.Create(m, NewSeed());
        if (Current.Problems().Count > 0) OpenLobby(m);
        else Launch();
    }

    /// <summary>The campaign the host saved over the network, to host again; null without one.</summary>
    Choice? ResumeChoice()
    {
        if (GalaxySave.Info(Campaign.GalaxyScreen.NetSavePath) is not { } save) return null;
        var when = DateTimeOffset.FromUnixTimeMilliseconds(save.SavedAt).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var goal = $"{Factions.Defs[save.Race].Name}, {save.Planets} planète{(save.Planets > 1 ? "s" : "")}";
        var what = $"{Factions.Defs[save.Race].Name}, {save.Planets} planète{(save.Planets > 1 ? "s" : "")}{(save.Others.Length > 0 ? $", avec {save.Others}" : "")}, le {when}";
        return new Choice("resume", "Reprendre la campagne", goal, "Chacun reprend sa place en rejoignant sous le même nom.", "", "Campagne sauvegardée", [("Partie", what, null)],
            "Reprendre la campagne", HostResume, () => ModeScenes.Of(LobbyMode.Campaign), null);
    }
}
