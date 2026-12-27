using SandboxShip.Core;
using SandboxShip.Sim;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    IEnumerable<Part> HappeningParts()
    {
        if (World.Happening is not { } h || h.Kind == HappeningKind.None) yield break;
        var name = h.Kind switch
        {
            HappeningKind.Derelict => "Flotte à la dérive",
            HappeningKind.Cargo => "Cargo des Errants",
            _ => "Éruption stellaire",
        };
        var detail = h.Kind switch
        {
            HappeningKind.Cargo => $"{h.Value} crédits à qui l'abat",
            HappeningKind.Flare => h.Begun ? "boucliers coupés" : "les boucliers vont tomber",
            _ when h.Contested => "place disputée",
            _ when h.Claim is not null => $"saisie {Percent(h.Progress)}",
            _ => "à qui tient la place",
        };
        yield return Heading(name, detail);
        var color = h.Contested || h.Kind == HappeningKind.Flare ? Palette.Danger : Palette.Text;
        yield return SpansPart(18, (Clock(Happenings.Left(World)), color, true), (h.Begun && h.Kind == HappeningKind.Cargo ? "avant sa fuite" : h.Begun ? "avant la fin" : "avant le début", Palette.Muted, false));
    }
}
