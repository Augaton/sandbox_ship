// The battle HUD's dialogs: pause menu, options, controls, confirmations and the end of a
// battle with each faction's record. One at a time, over a dimmed battlefield. Port of the
// dialogs of src/ui/hud.ts.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    Control? modal;
    /// <summary>Run when the open dialog closes: resume the game, or go back to the pause menu.</summary>
    Action? onModalClose;
    /// <summary>The pause menu paused the game, and resumes it when it closes.</summary>
    bool menuPaused;
    /// <summary>The open dialog's scrolled body, kept as tall as the screen allows, less its buttons under it.</summary>
    ScrollContainer? modalScroll;
    Control? modalActions;

    /// <summary>Opens a dialog in place of the open one; `onClose` runs when it is closed.</summary>
    void OpenModal(Control content, Action? onClose = null)
    {
        // From one dialog to the next, the shade stays: only the panel changes.
        var shaded = modal is not null;
        DropModal();
        // The menus' look: their buttons fade as the main menu's do.
        var m = new Control { MouseFilter = Control.MouseFilterEnum.Stop, Theme = Menu.Look };
        Sfx.HoverSounds(m);
        m.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var shade = Ignore(new ColorRect { Color = Palette.Bg with { A = 0.7f } });
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        m.AddChild(shade);
        var center = Ignore(new CenterContainer());
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(content);
        m.AddChild(center);
        root.AddChild(m);
        if (!shaded)
        {
            FadeIn(shade);
            Sfx.Play(Sound.Open);
        }
        FadeIn(center);
        modal = m;
        // A dialog's body is scrolled, or (Dialog) scrolled with its buttons pinned under it.
        var first = content.GetChildCount() > 0 ? content.GetChild(0) : null;
        var pinned = first is not null && first.HasMeta(ActionsMeta);
        modalScroll = pinned ? first!.GetChild(0) as ScrollContainer : first as ScrollContainer;
        modalActions = pinned ? first!.GetChild<Control>(1) : null;
        onModalClose = onClose;
    }

    /// <summary>
    /// The dialog panel: a heading, then its parts 16 pixels apart, scrolled if the screen is too
    /// short; its buttons, when they come last, under the scroll, in view however long the parts.
    /// </summary>
    PanelContainer Dialog(string title, params Control[] parts)
    {
        var p = Panel(24, 24);
        var body = Column(16);
        body.AddChild(Text(title, size: 22, bold: true));
        var actions = parts.Length > 0 && parts[^1].HasMeta(ActionsMeta) ? parts[^1] : null;
        foreach (var c in parts) if (c != actions) body.AddChild(c);
        if (actions is null)
        {
            p.AddChild(Scroll(body));
            return p;
        }
        var frame = Column(16);
        frame.SetMeta(ActionsMeta, true);
        frame.AddChild(Scroll(body));
        frame.AddChild(actions);
        p.AddChild(frame);
        return p;
    }

    /// <summary>Marks a row of dialog buttons, and a dialog body that holds one under its scroll.</summary>
    const string ActionsMeta = "actions";

    /// <summary>A row of dialog buttons.</summary>
    static HBoxContainer Actions(params Button[] buttons)
    {
        var row = Row(8);
        row.SetMeta(ActionsMeta, true);
        foreach (var b in buttons) row.AddChild(b);
        return row;
    }

    /// <summary>Takes the open dialog away without running its `onClose`.</summary>
    void DropModal()
    {
        if (modal is null) return;
        // Hidden now, freed at the end of the frame: the button being pressed may be in it.
        modal.Visible = false;
        modal.QueueFree();
        modal = null;
        modalScroll = null;
        modalActions = null;
    }

    void CloseModal()
    {
        if (modal is not null) Sfx.Play(Sound.Close);
        DropModal();
        var then = onModalClose;
        onModalClose = null;
        then?.Invoke();
    }

    /// <summary>Escape closes the open dialog; false when there was none.</summary>
    public bool Escape()
    {
        if (modal is null) return false;
        CloseModal();
        return true;
    }

    /// <summary>
    /// The menu (GameMenu), Échap's or the Menu button's. Alone, the game pauses behind it, as it was when it opens; over the
    /// network, it goes on (the one who pauses it pauses it for all).
    /// </summary>
    public void PauseMenu()
    {
        var net = scene.Opts.Net;
        if (net is null && !scene.Paused)
        {
            scene.TogglePause();
            menuPaused = true;
        }
        var inCampaign = campaign is not null;
        var back = PauseMenu;
        var retreat = inCampaign && scene.Opts.Campaign?.Attacker == Player;
        var hunted = scene.Opts.Campaign?.NoRetreat == true;
        var mode = inCampaign ? "Campagne" : scene.Opts.Mission is { } mission ? mission.Name : World.Origin is { } o ? ReplayStore.Mode(o, scene.Opts.Mode == Battle.GameMode.Sandbox) : "Bataille";
        List<GameMenu.Entry> game = [], leave = [];
        string? saveOff = null;
        if (net is not null) saveOff = "Pas de sauvegarde d'une partie en réseau.";
        else if (!scene.CanSave) saveOff = inCampaign ? "La campagne se sauvegarde depuis la carte galactique." : World.Winner is not null ? "La bataille est décidée." : "Cette bataille ne se sauvegarde pas.";
        // Taking a quick save up needs none of the battle's own state: it is open after a defeat too.
        string? loadOff = null;
        var quick = net is null ? scene.QuickSlot(out loadOff) : null;
        if (net is null)
        {
            game.Add(new("Sauvegarde rapide", $"Garde la bataille dans son emplacement rapide, sans nom ; touche {Bindings.Label(Bindings.QuickSave)}.",
                QuickSave, saveOff));
            game.Add(new("Chargement rapide", quick?.Info is { } i ? $"Reprend la sauvegarde rapide ({ReplayStore.Clock(i.Seconds)} de bataille), après confirmation ; touche {Bindings.Label(Bindings.QuickLoad)}."
                    : "Reprend la sauvegarde rapide ; touche " + Bindings.Label(Bindings.QuickLoad) + ".",
                () => QuickLoad(back), loadOff));
            game.Add(new("Recommencer", "La bataille repart du début, sur la même carte.",
                () => Confirm("Recommencer ?", "La bataille repart du début, sur la même carte.", "Recommencer", () => scene.Restart(), back),
                inCampaign ? "Pas en campagne : une bataille s'y joue une fois." : null));
        }
        else
        {
            var session = net.Session;
            game.Add(new("Retour au salon", "Ramène tous les joueurs au salon, la bataille finie.", session.BackToLobby,
                !session.Leads ? "Réservé à l'hôte, ou au chef du serveur." : World.Winner is null ? "Quand la bataille est décidée." : null));
            if (inCampaign)
                game.Add(new("Retour à la carte", "Quitte la bataille que tu regardes pour la carte galactique.", scene.StopWatching, net.Watching ? null : "Tu commandes cette bataille."));
        }
        if (SandboxTools)
            game.Add(new("Outils du bac à sable", "Ouvre ou ferme le panneau qui place des vaisseaux et des bâtiments, et donne des crédits.", () =>
            {
                sandboxPanel!.Visible = !sandboxPanel.Visible;
                CloseModal();
            }));
        var watching = net?.Watching == true;
        if (inCampaign)
        {
            leave.Add(new("Retraite", "L'attaquant se replie : ses vaisseaux rentrent à leur planète.", scene.Retreat,
                !retreat ? "Seul l'attaquant peut se replier." : hunted ? "Un détachement repéré ne peut pas se replier : le combat décide." : null));
            leave.Add(new("Laisser l'IA finir", "La bataille continue seule ; tu retrouves la carte galactique.", scene.Delegate, watching ? "Tu regardes cette bataille." : null));
        }
        // Listed in a campaign battle too, greyed with its reason (SurrenderOff): there, the retreat and the AI are the ways out.
        var about = net is null ? "Ton camp perd la bataille : tous tes vaisseaux et tes bâtiments sont perdus, puis l'écran de fin s'ouvre."
            : "Ton camp perd la bataille : tous tes vaisseaux et tes bâtiments sont perdus. Les autres joueurs continuent selon les règles du mode.";
        leave.Add(new("Abandonner la partie", about, () => Confirm("Abandonner la partie ?", about, "Abandonner", scene.Surrender, back), scene.SurrenderOff, true));
        if (net is not null)
            leave.Add(new("Quitter la partie", net.Session.Hosting ? "La partie s'arrête pour tous les joueurs." : "L'IA prend ta place jusqu'à la fin.", () => ConfirmLeave(back), null, true));
        else if (!inCampaign)
            leave.Add(new("Menu principal", scene.SavesOnLeaving ? "La bataille est sauvegardée en partant : « Continuer », au menu, la reprend." : "La bataille en cours sera perdue.",
                () => Confirm("Quitter la partie ?",
                    scene.SavesOnLeaving ? "La bataille est sauvegardée en partant : « Continuer », au menu, la reprend." : "La bataille en cours sera perdue.",
                    "Quitter", scene.ToMenu, back), null, true));
        List<(string, string)> keys = [("Échap", "reprendre")];
        if (net is null) keys.AddRange([(Bindings.Label(Bindings.QuickSave), "sauvegarde rapide"), (Bindings.Label(Bindings.QuickLoad), "chargement rapide")]);
        else keys.Add((Bindings.Label(Bindings.Pause), "pause pour tous"));
        var spec = new GameMenu.Spec(net is null ? "Pause" : "Menu",
            $"{(inCampaign ? "Bataille de campagne" : "Bataille")} en cours depuis {Names.Duration(World.Time)}{(mode == "Bataille" ? "" : " · " + Lang.T(mode))} · {(net is null ? "solo" : "réseau")}",
            net is null ? null : "Le jeu ne s'arrête pas pendant ce menu : " + Bindings.Label(Bindings.Pause) + " le met en pause pour tous.",
            CloseModal, new GameMenu.Save(scene.DefaultSaveName, scene.CanSave && net is null ? scene.SaveAs : null, saveOff),
            game, [new("Commandes", "Les touches et les règles du champ de bataille.", () => ShowHelp(back)),
                new("Codex", "Qui bat qui : chaque classe, ses armes et ses contres.", () => ShowCodex(back))],
            leave, true, Toast, keys, net is null);
        OpenModal(GameMenu.Panel(spec), net is not null ? null : () =>
        {
            if (!menuPaused) return;
            menuPaused = false;
            if (scene.Paused) scene.TogglePause();
        });
    }

    /// <summary>F5: the battle's quick save, over the last. Not over the network.</summary>
    public void QuickSave()
    {
        if (scene.Opts.Net is not null) return;
        Toast(!scene.CanSave ? "Cette bataille ne se sauvegarde pas" : scene.QuickSave() ? "Sauvegarde rapide faite" : "Sauvegarde impossible");
    }

    /// <summary>F9: the quick save taken up in this battle's place, once the player has said yes; `back` runs if they do not. Not over the network.</summary>
    public void QuickLoad(Action? back = null)
    {
        if (scene.Opts.Net is not null) return;
        if (scene.QuickSlot(out var problem) is not { } slot)
        {
            Toast(problem!);
            return;
        }
        var i = slot.Info!;
        Confirm("Charger la sauvegarde rapide ?",
            $"La bataille revient à la sauvegarde rapide ({ReplayStore.Clock(i.Seconds)} de bataille). "
            + (scene.SavesOnLeaving ? "L'état actuel reste dans la sauvegarde automatique : « Continuer », au menu, le reprend." : "L'état actuel sera perdu."),
            "Charger", () =>
            {
                if (!scene.QuickLoad(slot, out var why)) Toast(why ?? BattleSaves.Unreadable);
            }, back ?? (menuPaused ? PauseMenu : null));
    }

    /// <summary>The codex (Codex.cs) in the player's race; `back` runs when it is closed, `open` names what it shows first.</summary>
    public void ShowCodex(Action? back = null, string? open = null) => OpenModal(Codex.Panel(Race, CloseModal, open), back);
    /// <summary>
    /// The battle saved under a name of the player's (the one offered says what and when), kept beside
    /// the automatic one: "Charger une partie", in the menu, takes it up again.
    /// </summary>
    void SaveBattle(Action back)
    {
        var name = new LineEdit { Text = scene.DefaultSaveName(), MaxLength = BattleSaves.MaxName, CustomMinimumSize = new Vector2(380, 40), AccessibilityName = "Nom de la sauvegarde" };
        void Save()
        {
            var ok = scene.SaveAs(name.Text);
            Toast(ok ? $"Sauvegardée : {(name.Text.Trim().Length > 0 ? name.Text.Trim() : scene.DefaultSaveName())}" : "Sauvegarde impossible");
            if (ok) CloseModal();
        }
        name.TextSubmitted += _ => Save();
        OpenModal(Dialog("Sauvegarder la bataille",
            Para("« Charger une partie », au menu, la reprend telle qu'elle est. Quitter la bataille la sauvegarde aussi, d'elle-même.", Palette.Muted, max: 460),
            name, Actions(Button("Annuler", CloseModal), Primary(Button("Sauvegarder", Save)))), back);
        name.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Each faction's record: built, lost, destroyed, damage dealt, credits earned.</summary>
    Control StatsTable()
    {
        var box = Column(16);
        box.AddChild(Para($"Durée : {Names.Duration(World.Time)}", Palette.Muted));
        // What a side spent comes from the battle's history, its last sample.
        var history = World.History is { Times.Count: > 0 } h ? h : null;
        var rows = World.Factions.Values.Where(f => Ranked(f.Id)).Select(f =>
        {
            var s = f.Stats;
            var color = f.Id == Player ? Palette.Accent : Palette.Text;
            var values = new[] { s.Built, s.Lost, s.Kills, Js.Round(s.Damage), Js.Round(s.Earned) }.Select(v => N(v));
            if (history is not null) values = values.Append(history.Sides.TryGetValue(f.Id, out var points) ? N(Js.Round(points[^1].Spent)) : "-");
            return (Who(f.Id, color), color, values);
        });
        string[] heads = ["Faction", "Construits", "Perdus", "Détruits", "Dégâts", "Crédits gagnés"];
        box.AddChild(Table(history is not null ? [.. heads, "Dépensés"] : heads, rows));
        return box;
    }

    /// <summary>A side as a table names it: its emblem, then its race in `color`.</summary>
    Control Who(Side side, Color color)
    {
        var who = Row(8);
        who.AddChild(Emblem(side));
        who.AddChild(Text(Galaxies.SideName(World, side), color, 14));
        return who;
    }

    /// <summary>A table of the end screens: a heading row, then a line per row, its first cell as given and its numbers to the right, in its color.</summary>
    static GridContainer Table(string[] heads, IEnumerable<(Control First, Color Color, IEnumerable<string> Values)> rows)
    {
        var grid = Ignore(new GridContainer { Columns = heads.Length });
        grid.AddThemeConstantOverride("h_separation", 0);
        grid.AddThemeConstantOverride("v_separation", 0);
        var line = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Palette.Line, BorderWidthBottom = 1 };
        line.ContentMarginLeft = line.ContentMarginRight = 10;
        line.ContentMarginTop = line.ContentMarginBottom = 4;
        void Cell(Control content)
        {
            var c = Ignore(new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            c.AddThemeStyleboxOverride("panel", line);
            c.AddChild(content);
            grid.AddChild(c);
        }
        static Label Number(string text, Color color)
        {
            var l = Text(text, color, 14);
            l.HorizontalAlignment = HorizontalAlignment.Right;
            return l;
        }
        for (var i = 0; i < heads.Length; i++) Cell(i == 0 ? Text(heads[i], Palette.Muted, 14) : Number(heads[i], Palette.Muted));
        foreach (var (first, color, values) in rows)
        {
            Cell(first);
            foreach (var v in values) Cell(Number(v, color));
        }
        return grid;
    }

    /// <summary>The end screen's title: a survival game comes to its end, there is no winning it.</summary>
    string EndTitle(bool won) => World.Mode.Kind == BattleMode.Survival ? "Fin de la survie" : won ? "Victoire" : "Défaite";

    /// <summary>The end screen's table: a survival game's scoreboard, else each faction's record; the battle over time under it.</summary>
    Control EndTable() => WithCharts(World.Mode.Kind == BattleMode.Survival ? SurvivalEnd() : StatsTable());

    public void ShowEnd(bool won)
    {
        // A battle played here takes its last sample now; a player's comes from the host (Message.Record).
        if (scene.Opts.Net is null) World.History?.Close(World);
        PlayerProfile.BattleEnded(scene, won);
        scene.Ended();
        Music.Sting(won);
        if (scene.Opts.Net is not null)
        {
            NetEnd(won);
            return;
        }
        if (scene.Opts.Tutorial)
        {
            OpenModal(Dialog(won ? "Didacticiel terminé" : EndTitle(won), Para(EndText(won), max: 672), Para(won ? Tutorial.Conclusion : "Recommence quand tu veux.", max: 672), EndTable(),
                Actions(Primary(Button("Menu", scene.ToMenu)), Button("Recommencer le didacticiel", () => scene.Restart()), Button("Continuer à regarder", CloseModal))));
            return;
        }
        if (scene.Opts.Mission is { } mission && World.Script is { } run)
        {
            ShowMissionEnd(won, mission, run);
            return;
        }
        var again = Primary(Button("Rejouer la même carte", () => scene.Restart()));
        var reroll = Button("Nouvelle carte", () => scene.Restart(true));
        var menu = Button("Menu", scene.ToMenu);
        var close = Button("Continuer à regarder", CloseModal);
        OpenModal(Dialog(EndTitle(won), Para(EndText(won), max: 672), EndTable(), Actions(again, reroll, menu, close)));
    }

    /// <summary>
    /// End of a campaign battle: the only way on is back to the galaxy map. `watched`: who won, for
    /// one who only watched it. `toll`: what it costs the side and the planet, when known by now.
    /// </summary>
    public void ShowBattleEnd(bool won, Action onBack, string? watched = null, IReadOnlyList<string>? toll = null)
    {
        if (watched is null) PlayerProfile.BattleEnded(scene, won);
        if (scene.Opts.Net is null) World.History?.Close(World);
        var back = Primary(Button("Retour à la carte", onBack));
        var parts = new List<Control> { Para($"{watched ?? (won ? "La bataille est gagnée." : "La bataille est perdue.")} Les survivants regagnent la carte galactique.", max: 672) };
        if (toll is { Count: > 0 })
        {
            var lines = Column(0);
            foreach (var line in toll) lines.AddChild(Para(line, max: 672));
            parts.Add(lines);
        }
        parts.Add(WithCharts(StatsTable()));
        parts.Add(Actions(back));
        OpenModal(Dialog(watched is not null ? "Bataille terminée" : won ? "Victoire" : "Défaite", [.. parts]));
    }

    /// <summary>Asks before an action that loses progress; `back` runs if the player changes their mind.</summary>
    void Confirm(string title, string text, string action, Action onYes, Action? back = null)
    {
        var no = Button("Annuler", CloseModal);
        var yes = Primary(Button(action, () =>
        {
            onModalClose = null;
            CloseModal();
            onYes();
        }));
        OpenModal(Dialog(title, Para(text), Actions(no, yes)), back);
    }


    static string[] HelpNotes =>
    [
        "[b]Menu.[/b] Échap ouvre le menu de la partie : sauvegarde, réglages, aide et « Quitter la partie… ». En solo, il suspend la bataille, et " +
            $"{Bindings.Label(Bindings.QuickSave)} / {Bindings.Label(Bindings.QuickLoad)} sauvegardent et rechargent en un geste. Dans « Quitter la partie… », « Abandonner la partie » donne la bataille perdue ; " +
            "il manque en campagne (on y bat en retraite), en bac à sable, au didacticiel et en rediffusion.",
        "[b]Capacités.[/b] Chaque classe de vaisseau et chaque héros en a une. Son icône, en bas de l'écran, montre si elle est prête, active ou en recharge ; survole-la pour lire ce qu'elle fait. " +
        $"{Bindings.Label(Bindings.Ability)} (ou un clic sur l'icône) la déclenche ; certaines se visent d'un clic. Tes vaisseaux s'en servent seuls quand c'est utile : l'icône en forme de boucle, au survol de la sélection, coupe ou rétablit cela pour toutes, un clic droit sur une capacité pour elle seule. Sur le champ de bataille, un anneau coloré montre une capacité active, et son nom s'affiche quand elle part.",
        "[b]Réserve.[/b] Chaque vaisseau construit attend en réserve, son icône à droite de la minicarte. Glisse-le sur la carte, près de tes bâtiments ou de tes vaisseaux de ligne, loin des bâtiments ennemis : " +
        "il arrive par l'hyperespace. Une escadrille arrive d'un bloc ; un clic droit sur son icône les envoie tous au point de ralliement (clic droit sur la carte, station sélectionnée).",
        "[b]Construction.[/b] Les trois icônes en bas à droite ouvrent les vaisseaux, les bâtiments et la recherche ; un clic sur ta station aussi. On construit autour de la station et des avant-postes. Un avant-poste se pose loin de la base, à 1 500 au moins de ta station et de tes autres avant-postes, là où un de tes vaisseaux tient la position, hors combat ; il ouvre une nouvelle zone de construction. " +
        "Plateformes et docks se construisent aussi près de tes mines. Pour améliorer un bâtiment, sélectionne-le, ou clique sur le niveau affiché à côté de son bouton dans les bâtiments : chaque bâtiment s'améliore en même temps que les autres, sans file d'attente. " +
        "Au niveau 4 (station niveau 3), une plateforme devient un bastion à quatre tourelles.",
        "[b]Collisions.[/b] Deux vaisseaux ennemis qui se percutent s'abîment tous les deux, d'autant plus qu'ils sont lourds et rapides ; les alliés s'écartent sans dommage. " +
        "Un vaisseau qui a perdu toutes ses tourelles fonce sur l'ennemi, moteurs à fond, et l'éperonne. L'Éperonneur, sans arme, est fait pour cela : sa proue frappe plus fort et le protège, mais seulement de face. " +
        "Pour le garder, donne-lui un ordre de déplacement, ou la posture « Tenir » ou « Passive ».",
        "Détruire les points d'attache d'une station la désarme : chantier naval, hangar, générateur de bouclier, tourelles. Le brouillard de guerre cache ce que tes unités ne voient pas, l'IA comprise. " +
        "Les héros et le Titan sont uniques ; un héros détruit se reconstruit après un délai.",
    ];

    void ShowHelp(Action? back = null)
    {
        var parts = new List<Control> { Controls.List(Controls.Battle) };
        foreach (var note in HelpNotes)
        {
            var p = new RichTextLabel { BbcodeEnabled = true, Text = note, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
            p.AddThemeColorOverride("default_color", Palette.Muted);
            p.AddThemeFontOverride("bold_font", Bold);
            parts.Add(p);
        }
        parts.Add(Actions(Primary(Button("Fermer", CloseModal))));
        OpenModal(Dialog("Commandes", [.. parts]), back);
    }
}
