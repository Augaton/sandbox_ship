using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    const int TablePlanets = 12;
    static readonly DealKind[] TableKinds = [DealKind.Truce, DealKind.Peace, DealKind.Alliance, DealKind.Trade, DealKind.Vision];

    readonly HashSet<int> laidPlanets = [];
    readonly HashSet<TechId> laidTechs = [];
    readonly HashSet<DealKind> laidAccords = [];
    Side? laidTarget;
    double laidCredits;
    VBoxContainer tableGive = null!, tableShare = null!, tableTake = null!, tableHead = null!, tableVerdict = null!;
    (string Key, double At, Dictionary<string, BargainTerm> Values, BargainView? View, Result Can)? judged;

    void ClearTable()
    {
        laidPlanets.Clear();
        laidTechs.Clear();
        laidAccords.Clear();
        (laidTarget, laidCredits, judged) = (null, 0, null);
    }

    Bargain Laid() => new(laidCredits, [.. laidPlanets], [.. laidTechs], [.. laidAccords], laidTarget);

    Control BuildTable()
    {
        var page = Column(12);
        page.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        page.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        tableHead = Column(0);
        page.AddChild(tableHead);
        var row = Row(12);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        page.AddChild(row);
        VBoxContainer Side(string title, Color color)
        {
            var plate = Plate(12, 10);
            plate.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            plate.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            var col = Column(8);
            plate.AddChild(col);
            var head = Header(title, 17);
            head.AddThemeColorOverride("font_color", color);
            col.AddChild(head);
            var list = Column(4);
            var scroll = Scroll(list);
            scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            col.AddChild(scroll);
            row.AddChild(plate);
            return list;
        }
        tableGive = Side("Tu donnes", Palette.Ok);
        tableShare = Side("Accords", Palette.Accent);
        tableTake = Side("Tu demandes", Palette.Danger);
        tableVerdict = Column(0);
        page.AddChild(tableVerdict);
        return page;
    }

    void RefreshTable(Side r)
    {
        var them = G.Factions[r];
        if (them.AI is null || them.Eliminated || G.Tutorial)
        {
            Sync(tableHead, [TextPart(them.Eliminated ? "Ce camp a été éliminé." : them.AI is null ? "Avec un joueur, passe par l'audience : il répond lui-même à chaque offre."
                : "La table de négociation s'ouvre dans une vraie campagne.", Palette.Muted)]);
            foreach (var box in new[] { tableGive, tableShare, tableTake, tableVerdict }) Sync(box, []);
            return;
        }
        var me = G.Factions[Player];
        List<int> Best(Side owner) => [.. G.Planets.Where(p => p.Owner == owner && Galaxies.CanLay(G, Player, r, p.Id).Ok)
            .OrderByDescending(p => laidPlanets.Contains(p.Id)).ThenByDescending(p => Galaxies.PlanetValue(G, p)).Take(TablePlanets).Select(p => p.Id)];
        var (mine, theirs) = (Best(Player), Best(r));
        var techs = Techs.All.Where(t => Galaxies.CanLay(G, Player, r, t).Ok).ToList();
        var targets = G.Factions.Values.Where(t => !t.Eliminated && t.Id != r && t.Id != Player && Galaxies.CanPropose(G, Player, r, DealKind.JointWar, target: t.Id, settled: true).Ok)
            .Select(t => t.Id).ToList();
        laidPlanets.RemoveWhere(p => !mine.Contains(p) && !theirs.Contains(p));
        laidTechs.RemoveWhere(t => !techs.Contains(t));
        laidAccords.RemoveWhere(k => k != DealKind.JointWar && !Galaxies.CanPropose(G, Player, r, k, settled: true).Ok);
        if (laidTarget is Side aim && !targets.Contains(aim)) Aim(null);
        laidCredits = Math.Min(laidCredits, Math.Floor(me.Credits));
        var (values, view, can) = Judge(r, mine, theirs, techs, targets);
        Sync(tableHead, [TableHeadPart(r, view is null ? FeelingOf(r) : FeelingOf(view.Why))]);
        Sync(tableGive, [CreditsPart(1), .. ItemParts(r, "Tes planètes", mine, "Tes connaissances", [.. techs.Where(t => me.Research[t] > them.Research[t])], values)]);
        Sync(tableTake, [CreditsPart(-1), .. ItemParts(r, "Ses planètes", theirs, "Ses connaissances", [.. techs.Where(t => me.Research[t] < them.Research[t])], values)]);
        Sync(tableShare, AccordParts(r, targets, values));
        Sync(tableVerdict, [VerdictPart(r, view, can)]);
    }

    (Dictionary<string, BargainTerm> Values, BargainView? View, Result Can) Judge(Side r, List<int> mine, List<int> theirs, List<TechId> techs, List<Side> targets)
    {
        var laid = Laid();
        var key = $"{r}:{laidCredits}:{string.Join(",", laid.Planets)}:{string.Join(",", laid.Techs)}:{string.Join(",", laid.Accords)}:{laidTarget}:{G.DiploChanges}:{Math.Floor(G.Factions[Player].Credits / 50)}:"
            + $"{string.Join(",", mine)}:{string.Join(",", theirs)}:{string.Join(",", techs)}:{string.Join(",", targets)}";
        if (judged is { } j && j.Key == key && G.Time >= j.At && G.Time - j.At < 2) return (j.Values, j.View, j.Can);
        var accords = TableKinds.Where(k => Galaxies.CanPropose(G, Player, r, k, settled: true).Ok).ToArray();
        var values = new Dictionary<string, BargainTerm>();
        void Look(Bargain b)
        {
            foreach (var t in GalaxyAi.Weigh(G, r, Player, b).Terms) values[$"{t.Kind}:{t.Id}"] = t;
        }
        Look(new Bargain(0, [], [.. techs], []));
        foreach (var p in mine.Concat(theirs)) Look(new Bargain(0, [p], [], []));
        foreach (var a in accords) Look(new Bargain(0, [], [], [a]));
        foreach (var t in targets) Look(new Bargain(0, [], [], [DealKind.JointWar], t));
        var can = Galaxies.CanBargain(G, Player, r, laid);
        var view = can.Ok ? GalaxyAi.Weigh(G, r, Player, laid) : null;
        judged = (key, G.Time, values, view, can);
        return (values, view, can);
    }

    Part TableHeadPart(Side r, Feeling feeling) => new($"tablehead:{r}", () =>
    {
        var row = Row(12);
        row.AddChild(Envoy.Thumb(G.Factions[r].Race, Palette.Of(G, r), 80));
        var col = Column(2);
        col.Alignment = BoxContainer.AlignmentMode.Center;
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        col.AddChild(Heading($"Marché avec {NameOf(r)}", r, 20));
        col.AddChild(Text("", Palette.Muted, 13, wrap: true));
        row.AddChild(col);
        return row;
    }, c =>
    {
        Envoy.Show(c.GetChild<Control>(0), feeling);
        c.GetChild(1).GetChild<Label>(1).Text = Galaxies.AtWar(G, Player, r) && !Laid().BringsPeace
            ? "Vous êtes en guerre : le marché doit comprendre une trêve, une paix ou une alliance." : "Tout passe d'un bloc, ou rien. Chaque chiffre est ce que le terme vaut à ses yeux.";
    });

    Part CreditsPart(int sign) => new($"credits:{sign}", () =>
    {
        var col = Column(4);
        var line = Row(8);
        var name = Text("Crédits", Palette.Text, 14);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        line.AddChild(name);
        line.AddChild(Readout("", Palette.Accent, 18));
        col.AddChild(line);
        var steps = Row(4);
        foreach (var by in new[] { -500, -50, 50, 500 })
        {
            var b = Small(by > 0 ? $"+{by}" : $"−{-by}", () =>
            {
                laidCredits = Math.Clamp(laidCredits + sign * by, -Galaxies.MaxTribute, Math.Min(Galaxies.MaxTribute, Math.Floor(G.Factions[Player].Credits)));
                RefreshDiplomacy();
            });
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            steps.AddChild(b);
        }
        col.AddChild(steps);
        return col;
    }, c =>
    {
        var amount = Math.Max(0, laidCredits * sign);
        c.GetChild(0).GetChild<Label>(1).Text = N(Js.Round(amount));
        foreach (var k in new[] { 0, 1 }) c.GetChild(1).GetChild<Button>(k).Disabled = amount <= 0;
    });

    List<Part> ItemParts(Side r, string planetsTitle, List<int> planets, string techsTitle, List<TechId> techs, Dictionary<string, BargainTerm> values)
    {
        var parts = new List<Part> { SectionPart(planetsTitle) };
        if (planets.Count == 0) parts.Add(TextPart("Aucune : une capitale ne se cède pas.", Palette.Muted, 13));
        foreach (var id in planets)
        {
            parts.Add(LaidPart($"planet:{id}", PlanetName(id), $"Revenu {N(G.Planets[id].Income)}/s", laidPlanets.Contains(id), values.GetValueOrDefault($"{DealKind.Planet}:{id}"), () =>
            {
                if (!laidPlanets.Remove(id) && laidPlanets.Count < Bargain.MaxPlanets) laidPlanets.Add(id);
            }));
        }
        parts.Add(SectionPart(techsTitle));
        if (techs.Count == 0) parts.Add(TextPart("Aucune avance à transmettre.", Palette.Muted, 13));
        foreach (var t in techs)
        {
            var level = Math.Min(G.Factions[Player].Research[t], G.Factions[r].Research[t]) + 1;
            parts.Add(LaidPart($"tech:{t}:{level}", $"{Techs.Defs[t].Name} {level}", "", laidTechs.Contains(t), values.GetValueOrDefault($"{DealKind.Tech}:{(int)t}"), () =>
            {
                if (!laidTechs.Remove(t)) laidTechs.Add(t);
            }));
        }
        return parts;
    }

    List<Part> AccordParts(Side r, List<Side> targets, Dictionary<string, BargainTerm> values)
    {
        var parts = new List<Part>();
        foreach (var kind in TableKinds)
        {
            var can = Galaxies.CanPropose(G, Player, r, kind, settled: true);
            var name = kind switch
            {
                DealKind.Truce => $"Trêve de {Minutes(Galaxies.TruceTime)}",
                DealKind.Peace => "Paix durable",
                DealKind.Alliance => "Alliance",
                DealKind.Trade => "Accord commercial",
                _ => "Vision partagée",
            };
            parts.Add(LaidPart($"accord:{kind}", name, can.Ok ? "" : can.Reason, laidAccords.Contains(kind), values.GetValueOrDefault($"{kind}:-1"), () => Lay(kind), !can.Ok));
        }
        foreach (var t in targets)
        {
            parts.Add(LaidPart($"war:{t}", $"Guerre commune contre {NameOf(t)}", "", laidTarget == t, values.GetValueOrDefault($"{DealKind.JointWar}:{t.Id}"), () => Aim(laidTarget == t ? null : t)));
        }
        return parts;
    }

    void Lay(DealKind kind)
    {
        if (laidAccords.Remove(kind)) return;
        if (kind == DealKind.Alliance) laidAccords.RemoveWhere(k => k is DealKind.Truce or DealKind.Peace or DealKind.Vision);
        else if (kind is DealKind.Truce or DealKind.Peace) laidAccords.RemoveWhere(k => k is DealKind.Truce or DealKind.Peace or DealKind.Alliance);
        else if (kind == DealKind.Vision) laidAccords.Remove(DealKind.Alliance);
        laidAccords.Add(kind);
    }

    void Aim(Side? target)
    {
        laidTarget = target;
        if (target is null) laidAccords.Remove(DealKind.JointWar);
        else laidAccords.Add(DealKind.JointWar);
    }

    Part LaidPart(string key, string name, string note, bool on, BargainTerm term, Action toggle, bool off = false)
    {
        var refused = term.Why != DealWhy.Yes;
        return new Part($"laid:{key}:{on}:{off}:{refused}:{note.Length > 0}", () =>
        {
            var b = new LabelButton(false, 10, 4) { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MinSize = new Vector2(0, 34), Disabled = off };
            var label = b.Add(name, on ? Palette.Accent : Palette.Text, 14);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            b.Add("", Palette.Muted, 13);
            Outline(b, on ? Palette.Accent : null, false);
            b.Pressed += () =>
            {
                toggle();
                RefreshDiplomacy();
            };
            b.Paint();
            return b;
        }, c =>
        {
            var b = (LabelButton)c;
            b.Line(0).Text = on ? $"✓ {name}" : name;
            b.TooltipText = refused ? GalaxyAi.Reason(term.Why) : note;
            var (text, color) = off ? ("", Palette.Muted) : refused ? ("refus", Palette.Danger)
                : term.Value == 0 ? ("d'accord", Palette.Ok) : (Signed(term.Value), term.Value > 0 ? Palette.Ok : Palette.Danger);
            b.Line(1).Text = text;
            b.SetColor(1, color);
            b.Paint();
        });
    }

    Part VerdictPart(Side r, BargainView? view, Result can) => new($"verdict:{r}", () =>
    {
        var plate = Plate(14, 10);
        var row = Row(14);
        plate.AddChild(row);
        var col = Column(6);
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(col);
        col.AddChild(Own(Text("", size: 15, bold: true, wrap: true)));
        col.AddChild(Gauge([]));
        var buttons = Row(8);
        buttons.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(buttons);
        buttons.AddChild(Small("Vider", () =>
        {
            ClearTable();
            RefreshDiplomacy();
        }));
        buttons.AddChild(Small("Équilibrer", () => Even(r), "Règle les crédits au plus juste pour qu'elle accepte"));
        buttons.AddChild(Small("Proposer", () => Offer(r), primary: true));
        return plate;
    }, c =>
    {
        var row = c.GetChild(0);
        var words = row.GetChild(0).GetChild<Label>(0);
        var (text, color) = view is null ? (Laid().Empty ? "Pose des termes de chaque côté de la table." : can.Reason, Palette.Muted)
            : view.Accepted ? (view.Goodwill >= Galaxies.CreditsPerTrust ? "Marché accepté, et elle t'en saura gré." : "Marché accepté.", Palette.Ok)
            : view.Why == DealWhy.Unbalanced ? ($"Il lui manque {N(Math.Ceiling(-view.Balance))} crédits.", Palette.Accent)
            : ($"Refus : {GalaxyAi.Reason(view.Why)}.", Palette.Danger);
        words.Text = Lang.T(text);
        Paint(words, color);
        var scale = view is null ? 1 : Math.Max(200, view.Terms.Sum(t => Math.Abs(t.Value)));
        SetGauge(row.GetChild(0).GetChild<Control>(1), view is null ? 0 : view.Balance / scale * 100);
        var buttons = row.GetChild(1);
        buttons.GetChild<Button>(0).Disabled = Laid().Empty;
        buttons.GetChild<Button>(1).Disabled = view is null || view.Why is not (DealWhy.Yes or DealWhy.Unbalanced or DealWhy.NoMeans) || Math.Abs(view.Balance) < 10;
        buttons.GetChild<Button>(2).Disabled = view is not { Accepted: true };
    });

    void Even(Side r)
    {
        if (!Galaxies.CanBargain(G, Player, r, Laid()).Ok) return;
        var gap = -GalaxyAi.Weigh(G, r, Player, Laid()).Balance;
        laidCredits = Math.Clamp(laidCredits + Math.Ceiling(gap / 10) * 10, -Galaxies.MaxTribute, Math.Min(Galaxies.MaxTribute, Math.Floor(G.Factions[Player].Credits)));
        if (laidCredits < 0 && GalaxyAi.Weigh(G, r, Player, Laid()).Why == DealWhy.NoMeans) laidCredits = Math.Min(0, -Math.Floor(GalaxyAi.PursesOf(G, r) / 10) * 10);
        RefreshDiplomacy();
    }

    void Offer(Side r)
    {
        var laid = Laid();
        var can = Galaxies.CanBargain(G, Player, r, laid);
        if (!can.Ok)
        {
            Notify(can.Reason);
            return;
        }
        Talk(r, new TalkLine(Player, Terms(r, laid)));
        awaiting.Add(r);
        var result = scene.Sink.Send(new GalaxyCommand.ProposeBargain(r, laid));
        if (result.Ok) ClearTable();
        ShowTab(DiploTab.Talk);
        RefreshSoon();
    }

    string Terms(Side r, Bargain b)
    {
        var (give, take, share) = (new List<string>(), new List<string>(), new List<string>());
        if (b.Credits != 0) (b.Credits > 0 ? give : take).Add(Credits(Math.Abs(b.Credits), false));
        foreach (var p in b.Planets) (G.Planets[p].Owner == Player ? give : take).Add(PlanetName(p));
        foreach (var t in b.Techs) (G.Factions[Player].Research[t] > G.Factions[r].Research[t] ? give : take).Add(Techs.Defs[t].Name);
        foreach (var a in b.Accords) share.Add(Noun(a));
        var said = new List<string>();
        if (give.Count > 0) said.Add($"Je donne : {string.Join(", ", give)}");
        if (take.Count > 0) said.Add($"Je demande : {string.Join(", ", take)}");
        if (share.Count > 0) said.Add($"Entre nous : {string.Join(", ", share)}");
        return string.Join(". ", said.Select(Lang.T)) + ".";
    }

    string Bargained(Side from, Side to, double amount, int tech)
    {
        if (tech >= 0)
        {
            var name = Techs.Defs[(TechId)tech].Name;
            return from == Player ? $"Tu transmets {name} à {NameOf(to)}" : to == Player ? $"{NameOf(from)} te transmet {name}" : $"{NameOf(from)} transmet {name} à {NameOf(to)}";
        }
        if (amount <= 0) return $"Marché conclu avec {NameOf(from == Player ? to : from)}";
        return from == Player ? $"Marché conclu : tu verses {Credits(amount, false)} à {NameOf(to)}" : $"Marché conclu : {NameOf(from)} te verse {Credits(amount, false)}";
    }

    internal void DevTable(Side r)
    {
        G.Offers.Clear();
        (G.Factions[Player].Credits, G.Factions[r].Credits) = (9000, 4000);
        foreach (var (planet, k) in G.Planets.Where(p => p.Owner is null || p.Owner == Galaxies.Independent).Take(6).ToList().Select((p, k) => (p, k)))
        {
            foreach (var f in Galaxies.FleetsAt(G, planet.Id).ToList()) G.Fleets.Remove(f.Id);
            planet.Owner = k % 2 == 0 ? Player : r;
        }
        foreach (var (t, k) in Techs.All.Take(5).Select((t, k) => (t, k))) G.Factions[k % 2 == 0 ? Player : r].Research[t]++;
        OpenDiplomacy(r);
        ShowTable();
        foreach (var kind in new[] { DealKind.Truce, DealKind.Trade }) laidAccords.Add(kind);
        foreach (var t in Techs.All.Where(t => Galaxies.CanLay(G, Player, r, t).Ok).Take(2)) laidTechs.Add(t);
        laidPlanets.Add(G.Planets.First(p => p.Owner == Player && Galaxies.CanLay(G, Player, r, p.Id).Ok).Id);
        RefreshDiplomacy();
        if (Dev.DealsView == "bargain")
        {
            Even(r);
            Offer(r);
        }
    }
}
