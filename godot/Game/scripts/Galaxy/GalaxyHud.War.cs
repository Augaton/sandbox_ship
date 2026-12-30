using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    bool claimOpen;

    static (string Word, Color Color) WarWord(double score) => score switch
    {
        >= Galaxies.VassalScore => ("Tu l'écrases", Palette.Ok),
        >= Galaxies.WarEdge => ("Tu domines", Palette.Ok),
        > -Galaxies.WarEdge => ("Indécise", Palette.Text),
        > -Galaxies.VassalScore => ("Elle domine", Palette.Danger),
        _ => ("Elle t'écrase", Palette.Danger),
    };

    static string WarHint(double score, bool ai, bool peace) => !ai ? "Batailles gagnées et planètes prises font monter le score."
        : score >= Galaxies.VassalScore ? "Elle peut devenir ton vassal, si sa flotte est bien plus faible."
        : score >= Galaxies.WarEdge && !peace ? $"Elle signera une trêve et cédera des planètes, pas encore la paix. Vassalité à {Signed(Galaxies.VassalScore)}."
        : score >= Galaxies.WarEdge ? $"Elle acceptera la paix et cédera des planètes. Vassalité à {Signed(Galaxies.VassalScore)}."
        : score > -Galaxies.WarEdge ? $"À {Signed(Galaxies.WarEdge)}, elle cédera des planètes pour arrêter la guerre."
        : "Elle vendra la paix plus cher.";

    Part WarScorePart(Side r)
    {
        var ai = G.Factions[r].AI is not null;
        return new Part($"warscore:{r}:{ai}", () =>
        {
            var plate = Plate(12, 10, Palette.Danger);
            var col = Column(6);
            plate.AddChild(col);
            var head = Row(8);
            var title = Header("Guerre");
            title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Text("", size: 14, bold: true));
            head.AddChild(Readout("", size: 20));
            col.AddChild(head);
            col.AddChild(Gauge(ai ? [(float)Galaxies.WarEdge, (float)Galaxies.VassalScore] : []));
            col.AddChild(Text("", Palette.Muted, 12, wrap: true));
            col.AddChild(Text("", Palette.Accent, 13, wrap: true));
            col.AddChild(Text("", Palette.Danger, 13, wrap: true));
            return plate;
        }, c =>
        {
            var col = c.GetChild(0);
            var score = Galaxies.WarScore(G, Player, r);
            var (text, color) = WarWord(score);
            var word = col.GetChild(0).GetChild<Label>(1);
            word.Text = text;
            Paint(word, color);
            var number = col.GetChild(0).GetChild<Label>(2);
            number.Text = Signed(score);
            Paint(number, color);
            SetGauge(col.GetChild<Control>(1), score);
            col.GetChild<Label>(2).Text = WarHint(score, ai, PreviewOf(r)?.Peace is null or DealWhy.Yes or DealWhy.Stronger);
            var (mine, hers) = (col.GetChild<Label>(3), col.GetChild<Label>(4));
            var (claim, coveted) = (Galaxies.ClaimOf(G, Player, r), Galaxies.ClaimOf(G, r, Player));
            mine.Visible = claim is not null;
            hers.Visible = coveted is not null;
            if (claim is int a) mine.Text = Galaxies.ClaimRipens(G, Player, r) is var left and > 0 ? $"Tu revendiques {PlanetName(a)}, valable dans {Left(left)}" : $"Tu revendiques {PlanetName(a)}";
            if (coveted is int b) hers.Text = $"Elle revendique {PlanetName(b)}";
        });
    }

    Part ClaimPart(Side r)
    {
        var claim = Galaxies.ClaimOf(G, Player, r);
        var wait = Galaxies.ClaimWait(G, Player, r);
        var targets = G.Planets.Where(p => p.Owner == r && Galaxies.CanClaim(G, Player, r, p.Id).Ok).OrderByDescending(p => p.Income).Take(8).Select(p => p.Id).ToList();
        var open = claimOpen && targets.Count > 0;
        return new Part($"claim:{r}:{open}:{(open ? string.Join(",", targets) : "")}", () =>
        {
            var col = Column(6);
            var b = Option("Revendiquer une planète", () =>
            {
                claimOpen = !claimOpen;
                RefreshDiplomacy();
            }, $"Prise au moins {Left(Galaxies.ClaimTime)} après l'annonce, elle compte double au score de guerre ; si tu domines, elle peut aussi te la céder par traité");
            Outline(b, open ? Palette.Accent : null, false);
            col.AddChild(b);
            if (!open) return col;
            var list = Flow(6);
            foreach (var id in targets)
            {
                list.AddChild(Small(PlanetName(id), () =>
                {
                    claimOpen = false;
                    var result = scene.Sink.Send(new GalaxyCommand.Claim(r, id));
                    if (!result.Ok) Notify(result.Reason);
                    RefreshSoon();
                }, $"Revenu {N(G.Planets[id].Income)}/s"));
            }
            col.AddChild(list);
            return col;
        }, c =>
        {
            var b = c.GetChild<LabelButton>(0);
            b.Disabled = targets.Count == 0;
            var (text, color) = targets.Count > 0 ? (claim is int now ? $"en cours : {PlanetName(now)}" : "compte double au score de guerre", Palette.Accent)
                : wait > 0 ? ($"nouvelle revendication dans {Left(wait)}", Palette.Muted) : ("aucune planète à tes frontières", Palette.Muted);
            Hint(b, text, color);
        });
    }

    string? WarNews(DiploNews n)
    {
        var who = NameOf(n.B);
        return n.Kind switch
        {
            NewsKind.Claimed => $"Tu revendiques {PlanetName(n.Planet)}, tenue par {who}.",
            NewsKind.Coveted => $"{who} revendique {PlanetName(n.Planet)} : défends-la.",
            NewsKind.ClaimTaken => $"Revendication satisfaite : {PlanetName(n.Planet)} est à toi.",
            NewsKind.ClaimLost => $"{who} a pris {PlanetName(n.Planet)}, qu'elle revendiquait.",
            NewsKind.VassalFreed => $"Tu libères {who} : {Minutes(Galaxies.TruceTime)} de trêve, et sa confiance monte.",
            NewsKind.VassalRevolt => $"{who} se révolte : {Minutes(Galaxies.NoticeTime)} de trêve, puis la guerre.",
            _ => null,
        };
    }

    string TreatyTitle(Side from) => Galaxies.WarScore(G, Player, from) > 0 ? $"{NameOf(from)} demande la paix" : $"{NameOf(from)} dicte sa paix";

    internal void DevWar(Side r, string view)
    {
        G.Offers.Clear();
        G.Talks.Clear();
        DevGoods(r);
        var wanted = G.Planets.First(p => p.Owner == r && Galaxies.CanLay(G, Player, r, p.Id).Ok);
        G.Wars.Clear();
        G.Wars.Add(new War { A = Player, B = r, Score = view == "vassal" ? 84 : 58, ClaimA = wanted.Id, ClaimB = G.Planets.FirstOrDefault(p => p.Owner == Player && Galaxies.CanLay(G, Player, r, p.Id).Ok)?.Id });
        foreach (var f in G.Fleets.Values.Where(f => f.Side == r).ToList()) G.Fleets.Remove(f.Id);
        Galaxies.AddShipsAt(G, Player, G.Planets.First(p => p.Owner == Player).Id, new ShipCounts { [ShipClass.Battlecruiser] = 20 });
        G.Truces.RemoveAll(t => t.A != Player && t.B != Player);
        G.DiploChanges++;
        if (view == "sue")
        {
            CloseDiplomacy();
            Galaxies.DevTreaty(G, r, Player, new Bargain(900, [wanted.Id], [], [DealKind.Peace]));
            return;
        }
        OpenDiplomacy(r);
        if (view == "war") return;
        ShowTable();
        laidAccords.Add(view == "vassal" ? DealKind.Vassal : DealKind.Peace);
        if (view == "treaty") laidPlanets.Add(wanted.Id);
        RefreshDiplomacy();
    }
}
