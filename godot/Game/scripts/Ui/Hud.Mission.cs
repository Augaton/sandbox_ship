using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    Transmission? transmission;
    VBoxContainer? goalLines;

    public float? TransmissionBottom => transmission?.Bottom;

    bool Unbuilt => World.Script is not null && Worlds.StationOf(World, Player) is null;

    void BuildTransmission()
    {
        if (scene.Opts.Mission is not { } mission) return;
        var cast = Enum.GetValues<Warlord>().Where(w => mission.Races.Contains(Missions.RaceOf(w)));
        transmission = new Transmission(cast, who => Palette.Of(World, (Side)Missions.RaceOf(who))) { Position = new Vector2(8, ToastTop) };
        root.AddChild(transmission);
    }

    public void Say(MissionLine line) => transmission?.Say(line);

    public void GoalsChanged()
    {
        if (objective is null || goalLines is null) return;
        ShowObjective(true);
        objectiveEnd = BattleScreen.Now + ObjectiveLife;
    }

    static Part GoalPart(MissionGoal g)
    {
        var (mark, color) = g.State switch
        {
            GoalState.Done => ("✓", Palette.Ok),
            GoalState.Failed => ("✗", Palette.Danger),
            _ => ("•", Palette.Accent),
        };
        List<(string, Color, bool)> spans = [(mark, color, true), (g.Text, g.State == GoalState.Open ? Palette.Text : Palette.Muted, false)];
        if (g.Total > 0) spans.Add(($"{g.Count}/{g.Total}", color, true));
        if (g.Optional) spans.Add(("(facultatif)", Palette.Muted, false));
        return SpansPart(14, [.. spans]);
    }

    void ShowMissionEnd(bool won, MissionDef mission, MissionRun run)
    {
        var parts = new List<Control>();
        if (run.LastWord is { } last)
        {
            var tint = Palette.Of(World, (Side)Missions.RaceOf(last.Who));
            var row = Row(16);
            var face = Envoy.Live.Of(Missions.RaceOf(last.Who), tint, new Vector2I(132, 132));
            face.CustomMinimumSize = new Vector2(132, 132);
            row.AddChild(face);
            var column = Column(4);
            column.Alignment = BoxContainer.AlignmentMode.Center;
            column.AddChild(Text(Missions.NameOf(last.Who), tint, 14, bold: true));
            var words = Text(Lang.T(last.Text), size: 16, wrap: true);
            words.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
            words.CustomMinimumSize = new Vector2(460, 0);
            column.AddChild(words);
            row.AddChild(column);
            parts.Add(row);
            Transmission.Speak(face, words, last);
        }
        var goals = Column(2);
        Sync(goals, [.. run.Goals.Select(GoalPart)]);
        parts.Add(goals);
        parts.Add(WithCharts(StatsTable()));
        var at = Missions.IndexOf(mission.Id);
        var next = won && at + 1 < Missions.All.Count ? Missions.All[at + 1] : null;
        var again = Button("Recommencer", () => scene.Restart());
        var list = Button("Missions", () => Main.Instance.ShowMissions(mission.Id));
        var menu = Button("Menu", scene.ToMenu);
        parts.Add(next is not null ? Actions(Primary(Button("Mission suivante", () => Main.Instance.ShowMissions(next.Id))), again, menu)
            : won ? Actions(Primary(list), again, menu) : Actions(Primary(again), list, menu));
        OpenModal(Dialog(won ? "Mission accomplie" : "Mission échouée", [.. parts]));
    }
}
