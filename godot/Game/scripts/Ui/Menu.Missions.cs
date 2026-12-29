using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Menu
{
    const double BriefLinger = 1.8, BriefLetter = 0.055;

    public string? Briefed { get; init; }

    static Difficulty missionLevel = Difficulty.Normal;
    string? mission;
    int briefLine;
    double briefLeft;
    readonly Dictionary<Warlord, Envoy.Live> briefFaces = [];
    Label? briefName, briefWords, briefCount;
    Button? briefNext;

    static ProfileStats Record => PlayerProfile.Current.Stats;

    static Color TintOf(Warlord who) => Palette.Hex(Factions.Defs[Missions.RaceOf(who)].Color);

    Choice MissionsChoice()
    {
        var done = Missions.All.Count(m => Record.Missions.ContainsKey(m.Id));
        return new Choice("missions", "Missions", "Suivre les chefs de guerre",
            "Quatre batailles qui racontent une histoire. Les chefs de guerre te parlent avant et pendant le combat.", "1", "1 joueur",
            [("Histoire", Missions.Operation, null), ("But", "Remplir les objectifs de chaque mission.", null), ("Avancée", $"{done} sur {Missions.All.Count}", done == Missions.All.Count ? Palette.Ok : null)],
            "Voir les missions", () => Open(Screen.Missions, "new"), ModeScenes.Story, null);
    }

    string StateOf(MissionDef m, int index) => !Missions.Open(Record, index) ? "Verrouillée"
        : Record.Missions.TryGetValue(m.Id, out var level) ? $"Gagnée : {Worlds.Difficulties[(Difficulty)level].Name}" : "Pas encore gagnée";

    void MissionsScreen()
    {
        Titled("Missions", Missions.Operation, "Nouvelle partie");
        if (mission is null || Missions.IndexOf(mission) < 0)
        {
            var next = Missions.All.FirstOrDefault(m => !Record.Missions.ContainsKey(m.Id)) ?? Missions.All[0];
            mission = Missions.Find(Briefed ?? Dev.Mission)?.Id ?? next.Id;
        }
        var (list, detail) = Panes(290, null, 32);
        list.AddThemeConstantOverride("separation", 0);
        for (var i = 0; i < Missions.All.Count; i++)
        {
            var m = Missions.All[i];
            var (open, won, state) = (Missions.Open(Record, i), Record.Missions.ContainsKey(m.Id), StateOf(m, i));
            var number = i + 1;
            list.AddChild(Rich($"mission:{m.Id}", m.Id == mission ? ListRowOn : ListRow, () => PickMission(m), $"{Lang.T(m.Name)}, {Lang.T(state)}", col =>
            {
                col.AddThemeConstantOverride("separation", 1);
                col.AddChild(UiTheme.Text($"Mission {number}", open ? Palette.Accent : Palette.Muted, 12));
                var name = UiTheme.Text(m.Name, open ? Palette.Text : Palette.Muted);
                name.AddThemeFontOverride("font", Bold);
                name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                col.AddChild(name);
                col.AddChild(Small(state, won ? Palette.Ok : null));
            }, 9, 12));
            list.AddChild(new ColorRect { Color = Palette.Line with { A = 0.6f }, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
        }
        detail.AddThemeConstantOverride("separation", 14);
        Brief(detail, Missions.Find(mission)!, Missions.IndexOf(mission));
        Footer(("↑", null), ("↓", "parcourir"), ("Échap", "retour"));
        first = keyed.GetValueOrDefault("act:launch") is { Disabled: false } launch ? launch : keyed.GetValueOrDefault($"mission:{mission}") ?? first;
    }

    void PickMission(MissionDef m)
    {
        if (mission == m.Id) return;
        (mission, briefLine) = (m.Id, 0);
        Rebuild($"mission:{m.Id}");
    }

    void Brief(VBoxContainer detail, MissionDef m, int index)
    {
        briefFaces.Clear();
        (briefName, briefWords, briefCount, briefNext) = (null, null, null, null);
        var open = Missions.Open(Record, index);
        if (open) detail.AddChild(BriefStage(m));
        var title = UiTheme.Text(m.Name, size: 24);
        title.AddThemeFontOverride("font", Bold);
        detail.AddChild(title);
        detail.AddChild(Paragraph(m.About, Palette.Text, 15));
        var goals = new VBoxContainer();
        goals.AddThemeConstantOverride("separation", 2);
        foreach (var goal in m.Goals)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(UiTheme.Text("•", Palette.Accent, 14));
            var text = Paragraph(goal, Palette.Text, 14);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(text);
            goals.AddChild(row);
        }
        detail.AddChild(Section("Objectifs", goals));
        if (!open)
        {
            detail.AddChild(Paragraph($"Gagne d'abord « {Lang.T(Missions.All[index - 1].Name)} ».", Palette.Muted, 14));
            return;
        }
        var levels = Flow();
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            var key = $"level:{level}";
            var b = Btn(Worlds.Difficulties[level].Name, () => PickLevel(level), level == missionLevel ? On : Seg, key);
            b.CustomMinimumSize = new Vector2(0, 34);
            levels.AddChild(b);
        }
        detail.AddChild(Labelled("Difficulté", levels));
        var actions = new HBoxContainer();
        actions.AddChild(Btn("Lancer la mission", () => Main.Instance.StartBattle(BattleOptions.Of(m, missionLevel)), Primary, "act:launch"));
        detail.AddChild(Spaced(actions, 4, 0));
    }

    void PickLevel(Difficulty level)
    {
        if (missionLevel == level) return;
        missionLevel = level;
        foreach (var l in Enum.GetValues<Difficulty>())
            if (keyed.GetValueOrDefault($"level:{l}") is { } b) b.ThemeTypeVariation = l == level ? On : Seg;
    }

    Control BriefStage(MissionDef m)
    {
        var height = (int)Math.Clamp(root.Size.Y * 0.3f, 210, 240);
        var stage = new Control { CustomMinimumSize = new Vector2(0, height), ClipContents = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var who in m.Brief.Select(l => l.Who).Distinct())
        {
            var face = Envoy.Live.Of(Missions.RaceOf(who), TintOf(who), new Vector2I(height * 3, height));
            face.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            face.Visible = false;
            stage.AddChild(face);
            briefFaces[who] = face;
        }
        var over = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        over.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        over.AnchorLeft = 0.41f;
        foreach (var side in new[] { "left", "right", "top", "bottom" }) over.AddThemeConstantOverride($"margin_{side}", 14);
        stage.AddChild(over);
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        over.AddChild(column);
        briefName = UiTheme.Text("", size: 24);
        briefName.AddThemeFontOverride("font", UiTheme.HeaderFace);
        column.AddChild(briefName);
        briefWords = Paragraph("", Palette.Text, 16);
        briefWords.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        briefWords.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        briefWords.AddThemeConstantOverride("outline_size", 5);
        briefWords.AddThemeColorOverride("font_outline_color", Palette.Bg);
        column.AddChild(briefWords);
        var foot = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foot.AddThemeConstantOverride("separation", 12);
        briefNext = Btn("Suite", NextLine, Seg, "act:next");
        briefNext.CustomMinimumSize = new Vector2(96, 34);
        foot.AddChild(briefNext);
        briefCount = UiTheme.Text("", Palette.Muted, 13);
        foot.AddChild(briefCount);
        column.AddChild(foot);
        briefLine = Math.Min(briefLine, m.Brief.Count - 1);
        SayLine(m);
        return stage;
    }

    void SayLine(MissionDef m)
    {
        var line = m.Brief[briefLine];
        foreach (var (who, face) in briefFaces) face.Visible = who == line.Who;
        briefName!.Text = Missions.NameOf(line.Who);
        briefName.AddThemeColorOverride("font_color", TintOf(line.Who));
        briefWords!.Text = Lang.T(line.Text);
        briefCount!.Text = $"{briefLine + 1}/{m.Brief.Count}";
        briefNext!.Text = briefLine + 1 < m.Brief.Count ? "Suite" : "Réécouter";
        briefLeft = BriefLinger + briefWords.Text.Length * BriefLetter;
        Transmission.Speak(briefFaces[line.Who], briefWords, line);
    }

    void NextLine()
    {
        if (screen != Screen.Missions || Missions.Find(mission) is not { } m || briefWords is null) return;
        briefLine = (briefLine + 1) % m.Brief.Count;
        SayLine(m);
    }

    void BriefTick(double delta)
    {
        if (screen != Screen.Missions || briefWords is null || Settings.Current.ReduceMotion || Missions.Find(mission) is not { } m || briefLine + 1 >= m.Brief.Count) return;
        if ((briefLeft -= delta) <= 0) NextLine();
    }
}
