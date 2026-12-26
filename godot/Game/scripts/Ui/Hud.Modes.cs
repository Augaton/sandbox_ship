// The battle HUD's mode panel (not in the web version), at the top center: the wave and its
// countdown in survival, each camp's score and the beacons in zone control, the clock and the
// player's role in an assault, the flagships still flying in regicide, who holds a skirmish's
// free port. Also each mode's line
// on the end screen.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    /// <summary>Where the panel starts, under the top bar.</summary>
    const int ModeTop = 60;

    PanelContainer? modePanel;
    VBoxContainer modeLines = null!;
    double modeTimer;

    /// <summary>Beacons are named by letter, in the order of the mode state.</summary>
    public static string BeaconName(int i) => ((char)('A' + i)).ToString();

    /// <summary>"12:05"</summary>
    static string Clock(double seconds)
    {
        var s = (int)Math.Ceiling(Math.Max(0, seconds));
        return $"{s / 60}:{s % 60:00}";
    }

    void BuildModes()
    {
        if (World.Mode.Kind == BattleMode.Standard && FreePorts.Of(World) is null) return;
        modePanel = Ignore(Plate(14, 6));
        modePanel.AnchorLeft = modePanel.AnchorRight = 0.5f;
        modePanel.GrowHorizontal = Control.GrowDirection.Both;
        modePanel.OffsetTop = ModeTop;
        modeLines = Column(4);
        modePanel.AddChild(modeLines);
        root.AddChild(modePanel);
    }

    void TickModes(double delta)
    {
        if (modePanel is null) return;
        // The piloting banner makes room below the panel.
        var below = ModeTop + modePanel.Size.Y + 6;
        var banner = pilotBanner.GetParent<Control>();
        if (banner.OffsetTop != below) banner.OffsetTop = below;
        modeTimer -= delta;
        if (modeTimer > 0) return;
        modeTimer = RefreshMs;
        Sync(modeLines, ModeParts());
        // Back to the width of its content, centered, when a line gets shorter.
        modePanel.OffsetLeft = modePanel.OffsetRight = 0;
    }

    /// <summary>The camps of the battle, the Errants aside: a team, or a side alone, its sides in the order they joined.</summary>
    List<List<Side>> Camps()
    {
        var camps = new List<List<Side>>();
        foreach (var f in World.Factions.Values)
        {
            if (f.Race == Faction.Errant) continue;
            if (camps.Find(c => Worlds.Allies(World, c[0], f.Id)) is { } camp) camp.Add(f.Id);
            else camps.Add([f.Id]);
        }
        return camps;
    }

    /// <summary>How long the objective shows open at the start of a battle, in milliseconds: then it folds to its title.</summary>
    const double ObjectiveLife = 9000;

    PanelContainer? objective;
    Label objectiveTitle = null!, objectiveText = null!;
    Button objectiveToggle = null!;
    /// <summary>When the objective folds by itself; 0 once it has, or once the player has used its button.</summary>
    double objectiveEnd;

    /// <summary>
    /// At the start of a battle set up in a lobby: how to win it, under the mode panel, open for a few seconds, then folded to
    /// its title with a button to read it again (the text is made anew when it opens: a deadline counts down). None in the
    /// campaign, the tutorial, the sandbox, a replay or for a spectator, nor in a battle joined late.
    /// </summary>
    void BuildObjective()
    {
        var o = scene.Opts;
        if (campaign is not null || sandbox || o.Tutorial || o.Replay is not null || o.Net is { Watching: true } || World.Time > 5) return;
        objective = Ignore(Plate(14, 8));
        objective.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        var lines = Column(4);
        var head = lines.Add(Row(12));
        head.AddChild(Header("Objectif"));
        objectiveTitle = head.Add(Text("", Palette.Accent, 16, bold: true));
        head.AddChild(Ignore(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }));
        objectiveToggle = head.Add(Button("Réduire", () =>
        {
            objectiveEnd = 0;
            ShowObjective(!objectiveText.Visible);
        }, "Objectif : le lire ou le replier", 32));
        objectiveText = lines.Add(Text("", wrap: true));
        objectiveText.CustomMinimumSize = new Vector2(Math.Min(560, Screen.X - 64), 0);
        objective.AddChild(lines);
        pilotBanner.GetParent().AddChild(objective);
        ShowObjective(true);
        objectiveEnd = BattleScreen.Now + ObjectiveLife;
    }

    void ShowObjective(bool open)
    {
        var (title, text) = Objective();
        objectiveTitle.Text = title;
        if (open) objectiveText.Text = text;
        objectiveText.Visible = open;
        objectiveToggle.Text = open ? "Réduire" : "Afficher";
    }

    /// <summary>The objective folds once read; it folds at once when a dialog opens over it.</summary>
    void FoldObjective()
    {
        if (objective is null || objectiveEnd == 0 || (modal is null && BattleScreen.Now < objectiveEnd)) return;
        objectiveEnd = 0;
        ShowObjective(false);
    }

    /// <summary>The mode's way to win, as the player plays it: in an assault, its role.</summary>
    (string Title, string Text) Objective()
    {
        var m = World.Mode;
        return m.Kind switch
        {
            BattleMode.Survival => ("Survie", "Tenez ensemble contre les vagues d'Errants, de plus en plus fortes : la première arrive dans "
                + $"{Names.Duration(Math.Max(0, m.NextWave - World.Time))}. La partie dure tant qu'une station tient."),
            BattleMode.Zones => ("Contrôle de zone", $"Tiens les balises avec tes vaisseaux pour marquer des points : le premier camp à {m.ZoneTarget} points gagne, s'il garde une station. Une balise démasque les vaisseaux camouflés."),
            BattleMode.Assault => Worlds.TeamOf(World, Player) == Assault.Defenders
                ? ("Assaut : tu défends", $"Garde au moins une station de la forteresse jusqu'à la fin du temps, dans {Names.Duration(m.Deadline - World.Time)}.")
                : ("Assaut : tu attaques", $"Détruis toutes les stations de la forteresse avant la fin du temps, dans {Names.Duration(m.Deadline - World.Time)}."),
            BattleMode.Regicide => ("Régicide", "Ton vaisseau amiral porte la couronne : s'il tombe, tu as perdu. Abats ceux des autres pour gagner."),
            BattleMode.Convoy => Worlds.TeamOf(World, Player) == Convoys.Defenders
                ? ("Convoi : tu défends", $"Abats le transporteur ennemi avant qu'il n'arrive devant ta station, ou tiens jusqu'à la fin du temps, dans {Names.Duration(m.Deadline - World.Time)}.")
                : ("Convoi : tu escortes", $"Mène le transporteur devant la station ennemie avant la fin du temps, dans {Names.Duration(m.Deadline - World.Time)}. Il n'avance qu'avec tes vaisseaux autour de lui, et s'arrête dès qu'un ennemi l'approche."),
            BattleMode.Attrition => ("Attrition", "Ni revenu ni construction : des renforts gratuits arrivent chaque minute, de plus en plus lourds. Détruis les stations ennemies : le dernier camp à en garder une gagne."),
            BattleMode.ColossusHunt => ("Chasse au Colosse", "Abats le Colosse neutre, loin des stations, avant les autres camps : il ne se répare jamais, et le coup fatal fait la victoire. Détruire toutes les stations ennemies gagne aussi."),
            _ when FreePorts.Of(World) is not null => ("Escarmouche", "Détruis les stations ennemies : le dernier camp à en garder une gagne. "
                + "Au centre, tiens le Port franc avec tes vaisseaux : tes mercenaires coûtent moitié moins."),
            _ => ("Escarmouche", "Détruis les stations ennemies : le dernier camp à en garder une gagne."),
        };
    }

    static Part Heading(string mode, string detail) => SpansPart(14, (mode, Palette.Accent, true), (detail, Palette.Muted, false));

    List<Part> ModeParts()
    {
        var m = World.Mode;
        var now = World.Time;
        var parts = new List<Part>();
        switch (m.Kind)
        {
            case BattleMode.Standard when FreePorts.Of(World) is { } port:
                parts.Add(PortPart(port));
                break;
            case BattleMode.Survival:
                parts.AddRange(SurvivalParts(now));
                break;
            case BattleMode.Zones:
                parts.Add(Heading("Contrôle de zone", $"premier à {m.ZoneTarget} points"));
                foreach (var camp in Camps())
                {
                    var score = ZoneControl.Score(World, camp[0]);
                    parts.Add(CampBar(camp, score / m.ZoneTarget, $"{Math.Floor(score)} / {m.ZoneTarget}"));
                }
                parts.Add(BeaconsPart());
                break;
            case BattleMode.Assault:
            {
                var defending = Worlds.TeamOf(World, Player) == Assault.Defenders;
                parts.Add(Heading("Assaut", defending ? "tu défends la forteresse" : "tu attaques la forteresse"));
                var left = m.Deadline - now;
                parts.Add(SpansPart(22, (Clock(left), left < 60 ? Palette.Danger : Palette.Text, true),
                    (defending ? "à tenir" : "pour la détruire", Palette.Muted, false)));
                break;
            }
            case BattleMode.Regicide:
                parts.Add(Heading("Régicide", "vaisseaux amiraux"));
                foreach (var f in World.Factions.Values)
                {
                    if (f.Race == Faction.Errant) continue;
                    var flag = m.Flagships.TryGetValue(f.Id, out var id) ? World.Entities.Get(id) : null;
                    var state = flag is null ? "perdu" : $"coque {Percent(flag.Hull / flag.MaxHull)}";
                    parts.Add(FlagshipLine(f.Id, state, flag is not null));
                }
                break;
            case BattleMode.ColossusHunt:
            {
                parts.Add(Heading("Chasse au Colosse", "abats-le le premier"));
                var boss = ColossusHunt.Colossus(World);
                parts.Add(boss is null
                    ? SpansPart(16, ("Colosse abattu", Palette.Ok, true))
                    : SpansPart(16, ($"Colosse : coque {Percent(boss.Hull / boss.MaxHull)}", boss.Hull < boss.MaxHull * 0.3 ? Palette.Danger : Palette.Text, true)));
                break;
            }
            case BattleMode.Convoy:
            {
                var defending = Worlds.TeamOf(World, Player) == Convoys.Defenders;
                parts.Add(Heading("Convoi", defending ? "arrête le transporteur" : "escorte le transporteur"));
                var (state, color) = Convoys.Transport(World) is null ? ("abattu", Palette.Danger) : m.Run switch
                {
                    ConvoyRun.Moving => ("en route", Palette.Ok),
                    ConvoyRun.Contested => ("bloqué au contact", Palette.Danger),
                    _ => ("à l'arrêt, sans escorte", Palette.Muted),
                };
                parts.Add(SpansPart(16, ($"Parcours {Percent(m.Progress)}", Palette.Text, true), (state, color, false)));
                var left = m.Deadline - now;
                parts.Add(SpansPart(22, (Clock(left), left < 60 ? Palette.Danger : Palette.Text, true),
                    (defending ? "à tenir" : "pour arriver", Palette.Muted, false)));
                break;
            }
            case BattleMode.Attrition:
                parts.Add(Heading("Attrition", "sans revenu"));
                parts.Add(SpansPart(22, (Clock(m.NextWave - now), Palette.Text, true), ($"avant les renforts {m.Wave + 1}", Palette.Muted, false)));
                break;
        }
        return parts;
    }

    /// <summary>The free port: whose it is, how far along its capture is, and what it brings while it is the player's camp's.</summary>
    Part PortPart(Beacon port)
    {
        string Of(Side s) => s == Player ? "à toi" : Worlds.Allies(World, s, Player) ? "à ton allié" : $"aux {Factions.Defs[Worlds.RaceOf(World, s)].Name}";
        var (state, color) = port switch
        {
            { Contested: true } => ("disputé", Palette.Danger),
            { Holder: Side h } when port.Progress < 1 => ($"{Of(h)}, attaqué", Palette.Danger),
            { Holder: Side h } => (Of(h), Worlds.Allies(World, h, Player) ? Palette.Ok : Palette.Of(World, h)),
            { Claim: Side c } => ($"en prise {Percent(port.Progress)}", Palette.Of(World, c)),
            _ => ("à prendre", Palette.Text),
        };
        return SpansPart(14, ("Port franc", Palette.Accent, true), (state, color, true),
            ($"mercenaires : {FreePorts.PremiumOf(World, Player):0.##} fois le prix", Palette.Muted, false));
    }

    /// <summary>A camp's emblems, its score as a bar in its color, and the score.</summary>
    Part CampBar(List<Side> camp, double ratio, string label)
    {
        var mine = camp.Exists(s => s == Player);
        return new($"camp:{string.Join(",", camp)}", () =>
        {
            var row = Row(8);
            foreach (var s in camp) row.AddChild(Emblem(s));
            var color = Palette.Of(World, camp[0]);
            var bar = new ProgressBar
            {
                ShowPercentage = false, MaxValue = 1, Step = 0, CustomMinimumSize = new Vector2(180, 10),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            var fill = UiTheme.Box(color, color, pad: 0);
            fill.SetContentMarginAll(0);
            var back = UiTheme.Box(Palette.Bg, Palette.Line, pad: 0);
            back.SetContentMarginAll(0);
            bar.AddThemeStyleboxOverride("fill", fill);
            bar.AddThemeStyleboxOverride("background", back);
            row.AddChild(bar);
            row.AddChild(Text("", mine ? Palette.Text : Palette.Muted, 14, bold: mine));
            return row;
        }, n =>
        {
            n.GetChild<ProgressBar>(camp.Count).Value = Math.Clamp(ratio, 0, 1);
            n.GetChild<Label>(camp.Count + 1).Text = label;
        });
    }

    /// <summary>Each beacon's letter in its holder's color, marked while it is contested.</summary>
    Part BeaconsPart()
    {
        var beacons = World.Mode.Beacons;
        return new($"beacons:{beacons.Count}", () =>
        {
            var row = Row(14);
            row.AddChild(Text("Balises", Palette.Muted, 14));
            for (var i = 0; i < beacons.Count; i++)
            {
                var cell = Row(4);
                cell.AddChild(Ignore(new ColorRect { CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }));
                cell.AddChild(Text(BeaconName(i), Palette.Text, 14, bold: true));
                row.AddChild(cell);
            }
            return row;
        }, n =>
        {
            for (var i = 0; i < beacons.Count; i++)
            {
                var b = beacons[i];
                var cell = n.GetChild(i + 1);
                cell.GetChild<ColorRect>(0).Color = b.Holder is Side h ? Palette.Of(World, h) : Palette.Line;
                var label = cell.GetChild<Label>(1);
                label.Text = BeaconName(i) + (b.Contested ? " !" : b.Holder is null && b.Claim is not null ? $" {Percent(b.Progress)}" : "");
                Paint(label, b.Contested ? Palette.Danger : Palette.Text);
            }
        });
    }

    /// <summary>A side's emblem and name, and how its flagship fares.</summary>
    Part FlagshipLine(Side side, string state, bool flying) => new($"flag:{side}", () =>
    {
        var row = Row(8);
        row.AddChild(Emblem(side));
        row.AddChild(Text(Factions.Defs[Worlds.RaceOf(World, side)].Name, side == Player ? Palette.Text : Palette.Muted, 14, bold: side == Player));
        row.AddChild(Text("", Palette.Text, 14));
        return row;
    }, n =>
    {
        var label = n.GetChild<Label>(2);
        label.Text = state;
        Paint(label, flying ? Palette.Ok : Palette.Danger);
    });

    /// <summary>What the end screen says happened, in the battle's mode; the winner may not be known yet after a defeat.</summary>
    string EndText(bool won)
    {
        if (scene.GaveUp && !won) return "Tu as abandonné la bataille.";
        var m = World.Mode;
        var winner = World.Winner;
        string Who(Side s) => $"Les {Factions.Defs[Worlds.RaceOf(World, s)].Name}";
        switch (m.Kind)
        {
            case BattleMode.Survival:
                return $"Les Errants ont détruit les stations à la vague {m.Wave} : {m.Cleared} repoussée{(m.Cleared > 1 ? "s" : "")}, tenu {Names.Duration(m.Held > 0 ? m.Held : World.Time)}.";
            case BattleMode.Zones when winner is Side w && ZoneControl.Score(World, w) >= m.ZoneTarget:
                return won ? $"{m.ZoneTarget} points atteints : les balises sont à toi." : $"{Who(w)} atteignent {m.ZoneTarget} points.";
            case BattleMode.Assault:
            {
                var defending = Worlds.TeamOf(World, Player) == Assault.Defenders;
                var held = World.Time >= m.Deadline;
                if (defending) return won ? held ? "La forteresse a tenu jusqu'au bout." : "La tête de pont ennemie est détruite." : "La forteresse est tombée.";
                return won ? "La forteresse est tombée." : held ? "Le temps est écoulé : la forteresse a tenu." : "Ta tête de pont est détruite.";
            }
            case BattleMode.Regicide:
                return won ? "Le dernier vaisseau amiral ennemi est abattu." : "Ton vaisseau amiral est détruit.";
            case BattleMode.Convoy:
            {
                var defending = Worlds.TeamOf(World, Player) == Convoys.Defenders;
                var t = Convoys.Transport(World);
                if (t is not null && Math.Sqrt((t.X - m.GoalX) * (t.X - m.GoalX) + (t.Y - m.GoalY) * (t.Y - m.GoalY)) <= Convoys.Arrive)
                    return defending ? "Le convoi ennemi est arrivé devant ta station." : "Le convoi est arrivé.";
                if (t is null && m.Convoy >= 0) return defending ? "Le transporteur ennemi est abattu." : "Ton transporteur est abattu.";
                if (World.Time >= m.Deadline) return "Le temps est écoulé : le convoi n'est pas arrivé.";
                break;
            }
            case BattleMode.ColossusHunt when ColossusHunt.Colossus(World) is null:
                return won ? "Tu as abattu le Colosse." : winner is Side w3 ? $"{Who(w3)} ont abattu le Colosse." : "Le Colosse est abattu.";
        }
        return won ? "La station ennemie est détruite." : "Ta station est détruite.";
    }
}
