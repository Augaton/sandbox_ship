// The military academy in the planet panel: the line of the fleet section that opens the formation menu (or, while
// a formation lasts, shows how far it is and stops it), and the menu itself, a dialog like the battle prompt's.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    Label? trainLabel;

    static Texture2D? academyIcon;

    /// <summary>
    /// The academy's button picture, drawn here: the rank 2 insignia (two gold chevrons on a dark plate), the mark of the ranks it gives,
    /// at the size of the buildings' pictures (Assets.IconSize); the academy has no hull of its own to draw in battle.
    /// </summary>
    static Texture2D AcademyIcon()
    {
        if (academyIcon is not null) return academyIcon;
        const int n = Assets.IconSize;
        var gold = Insignia.Gold;
        var image = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        image.Fill(Palette.Hex(0x121620));
        for (var i = 0; i < n; i++)
        {
            for (var t = 0; t < 2; t++)
            {
                image.SetPixel(i, t, gold);
                image.SetPixel(i, n - 1 - t, gold);
                image.SetPixel(t, i, gold);
                image.SetPixel(n - 1 - t, i, gold);
            }
        }
        for (var chevron = 0; chevron < 2; chevron++)
        {
            for (var x = 6; x < n - 6; x++)
            {
                var y = 8 + 9 * chevron + (int)(Math.Abs(x - (n - 1) / 2.0) * 0.7);
                for (var t = 0; t < 3; t++) image.SetPixel(x, y + t, gold);
            }
        }
        return academyIcon = ImageTexture.CreateFromImage(image);
    }

    /// <summary>
    /// Under "Ta flotte", at a planet with an academy: the button of the formation menu; while a formation lasts, its progress and a
    /// button that stops it (the price comes back).
    /// </summary>
    void RenderTraining(Planet p, Fleet own)
    {
        var id = own.Id;
        if (own.Training is not null)
        {
            var row = HudKit.Row(6);
            trainLabel = Text("", Palette.Accent, wrap: true);
            row.AddChild(trainLabel);
            var stop = Btn("Interrompre", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.StopTraining(id));
                Toast(r.Ok ? "Formation interrompue : crédits rendus" : r.Reason);
                RefreshSoon();
            });
            stop.TooltipText = "Arrête la formation : aucun rang gagné, le prix payé revient dans la caisse.";
            row.AddChild(stop);
            body.AddChild(row);
            UpdateTrainingLine(own);
            return;
        }
        var open = Btn("Formation", () => ShowAcademy(id));
        open.TooltipText = $"Académie militaire niveau {p.Academy} : chaque vaisseau de la flotte monte d'un rang, jusqu'au rang {Galaxies.TrainReach(p.Academy)}. "
            + "La flotte reste sur la planète pendant la formation.";
        open.AccessibilityName = "Formation de la flotte";
        body.AddChild(open);
    }

    void UpdateTrainingLine(Fleet? own)
    {
        if (trainLabel is null || !IsInstanceValid(trainLabel) || own?.Training is not { } t) return;
        trainLabel.Text = $"Formation : {HudKit.Percent(1 - t.Remaining / Math.Max(t.Total, 1))}, encore {N(Math.Ceiling(t.Remaining))} s";
    }

    /// <summary>The formation menu: what it would do to the fleet docked here, what it costs, and the button that starts it.</summary>
    void ShowAcademy(int fleetId)
    {
        var g = G;
        if (!g.Fleets.TryGetValue(fleetId, out var fleet) || fleet.At is not int at) return;
        var p = g.Planets[at];
        var plan = Galaxies.PlanTraining(g, fleet, p);
        var can = Galaxies.CanTrain(g, Player, fleetId);
        var (panel, box) = Dialog();
        box.AddChild(Heading($"Formation · {p.Name}", Player, 22));
        box.AddChild(HudKit.Para($"Académie militaire niveau {p.Academy} : chaque vaisseau de la flotte monte d'un rang, jusqu'au rang {Galaxies.TrainReach(p.Academy)}, "
            + $"{Galaxies.TrainRoom(p.Academy)} points de vaisseaux à la fois. Les rangs 3 et élite se gagnent au combat.", Palette.Muted, max: 420));
        box.AddChild(HudKit.Para("La flotte reste sur la planète et ne peut pas partir. Une bataille ici interrompt la formation : aucun rang gagné, le prix payé revient.",
            Palette.Muted, max: 420));
        var dl = HudKit.Ignore(new GridContainer { Columns = 2 });
        dl.AddThemeConstantOverride("h_separation", 16);
        dl.AddThemeConstantOverride("v_separation", 4);
        void Item(string term, string value, Color? color = null)
        {
            dl.AddChild(Text(term, Palette.Accent));
            dl.AddChild(HudKit.Para(value, color, max: 300));
        }
        Item("Ta flotte", DescribeShips(fleet.Ships, fleet.Heroes));
        if (fleet.Ranks.Total() > 0)
        {
            dl.AddChild(Text("Dont vétérans", Palette.Accent));
            dl.AddChild(RankIcons(fleet.Ranks.Total));
        }
        if (plan is { Ships: > 0 })
        {
            for (var rank = 1; rank <= Galaxies.TrainReach(p.Academy); rank++)
            {
                var part = new ShipCounts();
                foreach (var c in ShipyardClasses) if (plan.Promote.Of(c, rank) > 0) part[c] = plan.Promote.Of(c, rank);
                if (part.Count == 0) continue;
                Item($"Vers le rang {rank}", DescribeShips(part));
            }
            Item("Points formés", $"{N(Math.Round(plan.Weight / (double)Galaxies.Grain, 1))} sur {Galaxies.TrainRoom(p.Academy)}");
            Item("Durée", $"{N(plan.Time)} s");
            var credits = g.Factions[Player].Credits;
            Item("Prix", $"{N(plan.Cost)} crédits", credits >= plan.Cost ? null : Palette.Danger);
        }
        box.AddChild(dl);
        if (plan is { Cut: true })
        {
            box.AddChild(HudKit.Para(p.Academy < Galaxies.AcademyLevels
                ? "L'académie ne forme pas toute la flotte à la fois : les recrues d'abord. Un niveau de plus en prend davantage."
                : "L'académie ne forme pas toute la flotte à la fois : les recrues d'abord. Détache une partie de la flotte pour former le reste ensuite.", Palette.Accent, max: 420));
        }
        if (!can.Ok) box.AddChild(HudKit.Para(can.Reason, Palette.Danger, max: 420));
        var start = Btn(plan is { Ships: > 0 } ? $"Lancer la formation ({N(plan.Cost)} cr)" : "Lancer la formation", () =>
        {
            var r = scene.Sink.Send(new GalaxyCommand.Train(fleetId));
            if (!r.Ok) Toast(r.Reason);
            CloseModal();
            RefreshSoon();
        }, primary: true);
        start.Disabled = !can.Ok;
        box.AddChild(Actions(Btn("Fermer", CloseModal), start));
        OpenModal(panel);
    }
}
