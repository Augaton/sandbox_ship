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
    static readonly DealKind[] TableKinds = [DealKind.Truce, DealKind.Peace, DealKind.Alliance, DealKind.Trade, DealKind.Vision, DealKind.Vassal];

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
        if (them.Eliminated || G.Tutorial)
        {
            Sync(tableHead, [TextPart(them.Eliminated ? "Ce camp a été éliminé." : "La table de négociation s'ouvre dans une vraie campagne.", Palette.Muted)]);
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
        if (them.AI is null)
        {
            Sync(tableHead, [TableHeadPart(r, FeelingOf(r))]);
            Sync(tableGive, [CreditsPart(1), .. ItemParts(r, "Tes planètes", mine, "Tes connaissances", [.. techs.Where(t => me.Research[t] > them.Research[t])], [])]);
            Sync(tableTake, [CreditsPart(-1), .. ItemParts(r, "Ses planètes", theirs, "Ses connaissances", [.. techs.Where(t => me.Research[t] < them.Research[t])], [])]);
            Sync(tableShare, AccordParts(r, targets, []));
            Sync(tableVerdict, [PlayerVerdictPart(r)]);
            return;
        }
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
        DealKind[] ending = !Galaxies.AtWar(G, Player, r) ? [] : laid.BringsPeace ? [.. laid.Accords.Where(k => new Bargain(0, [], [], [k]).BringsPeace)] : [DealKind.Truce];
        foreach (var p in mine.Concat(theirs)) Look(new Bargain(0, [p], [], ending));
        foreach (var a in accords) Look(new Bargain(0, [], [], [a]));
        foreach (var t in targets) Look(new Bargain(0, [], [], [DealKind.JointWar], t));
        var can = Galaxies.CanBargain(G, Player, r, laid);
        var view = can.Ok ? GalaxyAi.Weigh(G, r, Player, laid) : null;
        foreach (var t in view?.Terms ?? []) if (t.Kind == DealKind.Planet) values[$"{t.Kind}:{t.Id}"] = t;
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
            ? "Vous êtes en guerre : le marché doit comprendre une trêve, une paix ou une alliance."
            : Galaxies.AtWar(G, Player, r) && Galaxies.WarScore(G, Player, r) > 0 && G.Factions[r].AI is not null ? "Tu gagnes la guerre : ton avantage paie une partie du traité, et la trêve n'en donne que la moitié."
            : G.Factions[r].AI is null ? "Tout passe d'un bloc, ou rien. Un joueur juge lui-même : il accepte, refuse ou propose autre chose." : "Tout passe d'un bloc, ou rien. Chaque chiffre est ce que le terme vaut à ses yeux.";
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
        var person = G.Factions[r].AI is null;
        var parts = new List<Part> { SectionPart(planetsTitle) };
        if (planets.Count == 0) parts.Add(TextPart("Aucune : une capitale ne se cède pas.", Palette.Muted, 13));
        foreach (var id in planets)
        {
            parts.Add(LaidPart($"planet:{id}", PlanetName(id), $"Revenu {N(G.Planets[id].Income)}/s", laidPlanets.Contains(id), values.GetValueOrDefault($"{DealKind.Planet}:{id}"), () =>
            {
                if (!laidPlanets.Remove(id) && laidPlanets.Count < Bargain.MaxPlanets) laidPlanets.Add(id);
            }, worth: person ? Galaxies.PlanetValue(G, G.Planets[id]) : null));
        }
        parts.Add(SectionPart(techsTitle));
        if (techs.Count == 0) parts.Add(TextPart("Aucune avance à transmettre.", Palette.Muted, 13));
        foreach (var t in techs)
        {
            var level = Math.Min(G.Factions[Player].Research[t], G.Factions[r].Research[t]) + 1;
            parts.Add(LaidPart($"tech:{t}:{level}", $"{Techs.Defs[t].Name} {level}", "", laidTechs.Contains(t), values.GetValueOrDefault($"{DealKind.Tech}:{(int)t}"), () =>
            {
                if (!laidTechs.Remove(t)) laidTechs.Add(t);
            }, worth: person ? Galaxies.TechValue(level - 1, t) : null));
        }
        return parts;
    }

    List<Part> AccordParts(Side r, List<Side> targets, Dictionary<string, BargainTerm> values)
    {
        var person = G.Factions[r].AI is null;
        var parts = new List<Part>();
        foreach (var kind in TableKinds)
        {
            if (kind == DealKind.Vassal && (person || !Galaxies.AtWar(G, Player, r))) continue;
            var can = Galaxies.CanPropose(G, Player, r, kind, settled: true);
            var name = kind switch
            {
                DealKind.Truce => $"Trêve de {Minutes(Galaxies.TruceTime)}",
                DealKind.Peace => "Paix durable",
                DealKind.Alliance => "Alliance",
                DealKind.Trade => "Accord commercial",
                DealKind.Vassal => "Vassalité",
                _ => "Vision partagée",
            };
            parts.Add(LaidPart($"accord:{kind}", name, can.Ok ? kind == DealKind.Vassal ? $"Un allié qui te verse {HudKit.Percent(Galaxies.VassalShare)} de son revenu" : "" : can.Reason, laidAccords.Contains(kind), values.GetValueOrDefault($"{kind}:-1"), () => Lay(kind), !can.Ok, person ? 0 : null));
        }
        foreach (var t in targets)
        {
            parts.Add(LaidPart($"war:{t}", $"Guerre commune contre {NameOf(t)}", "", laidTarget == t, values.GetValueOrDefault($"{DealKind.JointWar}:{t.Id}"), () => Aim(laidTarget == t ? null : t), worth: person ? 0 : null));
        }
        return parts;
    }

    void Lay(DealKind kind)
    {
        if (laidAccords.Remove(kind)) return;
        if (kind == DealKind.Alliance) laidAccords.RemoveWhere(k => k is DealKind.Truce or DealKind.Peace or DealKind.Vision or DealKind.Vassal);
        else if (kind == DealKind.Vassal) laidAccords.RemoveWhere(k => k is DealKind.Truce or DealKind.Peace or DealKind.Vision or DealKind.Alliance);
        else if (kind is DealKind.Truce or DealKind.Peace) laidAccords.RemoveWhere(k => k is DealKind.Truce or DealKind.Peace or DealKind.Alliance or DealKind.Vassal);
        else if (kind == DealKind.Vision) laidAccords.RemoveWhere(k => k is DealKind.Alliance or DealKind.Vassal);
        laidAccords.Add(kind);
    }

    void Aim(Side? target)
    {
        laidTarget = target;
        if (target is null) laidAccords.Remove(DealKind.JointWar);
        else laidAccords.Add(DealKind.JointWar);
    }

    Part LaidPart(string key, string name, string note, bool on, BargainTerm term, Action toggle, bool off = false, double? worth = null)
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
            b.Line(0).Text = on ? $"✓ {Lang.T(name)}" : name;
            b.TooltipText = refused ? GalaxyAi.Reason(term.Why) : note;
            var (text, color) = worth is double about ? (about > 0 ? $"vaut {N(Js.Round(about))}" : "", Palette.Muted) : off ? ("", Palette.Muted) : refused ? ("refus", Palette.Danger)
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
        words.Text = Lang.T(text) + (view is { WarWeight: > 0 } ? " " + Lang.T($"Poids de la guerre : {Signed(view.WarWeight)}.") : "");
        Paint(words, color);
        var scale = view is null ? 1 : Math.Max(200, view.WarWeight + view.Terms.Sum(t => Math.Abs(t.Value)));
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
        var person = G.Factions[r].AI is null;
        if (!person) awaiting.Add(r);
        var result = scene.Sink.Send(new GalaxyCommand.ProposeBargain(r, laid));
        if (result.Ok) ClearTable();
        if (result.Ok && person) Notify($"Offre faite à {NameOf(r)} : réponse sous {Left(Galaxies.BargainTime)}");
        ShowTab(DiploTab.Talk);
        RefreshSoon();
    }

    string Terms(Side r, Bargain b)
    {
        var (give, take, share) = (new List<string>(), new List<string>(), new List<string>());
        if (b.Credits != 0) (b.Credits > 0 ? give : take).Add(Credits(Math.Abs(b.Credits), false));
        foreach (var p in b.Planets) (G.Planets[p].Owner == Player ? give : take).Add(PlanetName(p));
        foreach (var t in b.Techs) (G.Factions[Player].Research[t] > G.Factions[r].Research[t] ? give : take).Add(Techs.Defs[t].Name);
        foreach (var a in b.Accords) share.Add(AccordName(b, a));
        var said = new List<string>();
        if (give.Count > 0) said.Add($"Je donne : {string.Join(", ", give)}");
        if (take.Count > 0) said.Add($"Je demande : {string.Join(", ", take)}");
        if (share.Count > 0) said.Add($"Entre nous : {string.Join(", ", share)}");
        return string.Join(". ", said.Select(Lang.T)) + ".";
    }

    string AccordName(Bargain b, DealKind kind) => kind == DealKind.JointWar && b.Target is Side t ? $"la guerre commune contre {NameOf(t)}" : Noun(kind);

    string Heard(Side from, Bargain b, DealOffer? live = null)
    {
        bool Theirs(int p) => live is null ? G.Planets[p].Owner == from : Galaxies.Gives(live, p);
        bool Teaches(TechId t) => live is null ? G.Factions[from].Research[t] > G.Factions[Player].Research[t] : Galaxies.Gives(live, t);
        var (get, give) = (new List<string>(), new List<string>());
        if (b.Credits != 0) (b.Credits > 0 ? get : give).Add(Credits(Math.Abs(b.Credits), false));
        foreach (var p in b.Planets) (Theirs(p) ? get : give).Add(PlanetName(p));
        foreach (var t in b.Techs) (Teaches(t) ? get : give).Add(Techs.Defs[t].Name);
        var said = new List<string>();
        if (get.Count > 0) said.Add($"Tu reçois : {string.Join(", ", get)}");
        if (give.Count > 0) said.Add($"Tu donnes : {string.Join(", ", give)}");
        if (b.Accords.Length > 0) said.Add($"Entre vous : {string.Join(", ", b.Accords.Select(a => AccordName(b, a)))}");
        return string.Join("\n", said.Select(Lang.T));
    }

    string Closed(BargainClosed b) => b.From == Player
        ? b.Withdrawn ? "Tu retires ton marché" : $"{NameOf(b.To)} n'a pas répondu : ton marché ne tient plus"
        : b.Withdrawn ? $"{NameOf(b.From)} retire son marché" : $"Le marché de {NameOf(b.From)} ne tient plus";

    void ShowBargain(Side from, Bargain terms)
    {
        var (p, box) = Dialog();
        box.AddChild(Heading($"{NameOf(from)} propose un marché", from, 22));
        var heard = Heard(from, terms);
        box.AddChild(Own(HudKit.Para(heard), heard));
        box.AddChild(HudKit.Para($"L'offre tient {Left(Galaxies.BargainTime)} ; l'écran Diplomatie ({Bindings.Label(Bindings.Diplomacy)}) la garde jusque-là.", Palette.Muted));
        box.AddChild(Actions(Btn("Examiner", () =>
        {
            CloseModal();
            OpenDiplomacy(from);
        }, primary: true), Btn("Plus tard", CloseModal)));
        OpenModal(p);
    }

    void BargainLine(VBoxContainer col, TalkLine line, DealOffered o, DealOffer? live)
    {
        col.AddChild(Text(o.Counter ? $"{NameOf(o.From)} propose autre chose" : G.Factions[o.From].AI is not null ? TreatyTitle(o.From) : OfferTitle(o), Palette.Text, 14, bold: true, wrap: true));
        col.AddChild(Own(Text("", Palette.Muted, 13, wrap: true), live?.Terms is { } terms ? Heard(o.From, terms, live) : line.Text));
        if (live is null) return;
        var answers = Row(8);
        var yes = Small("Accepter", () => AnswerBargain(live, true), primary: true);
        yes.Name = "yes";
        answers.AddChild(yes);
        answers.AddChild(Small("Refuser", () => AnswerBargain(live, false)));
        answers.AddChild(Small("Modifier", () => Reshape(live), "Reprend ses termes sur la table, pour lui proposer autre chose"));
        var left = Text("", Palette.Muted, 13);
        left.Name = "left";
        answers.AddChild(left);
        col.AddChild(answers);
    }

    void RefreshBargainLine(Control c, DealOffer live)
    {
        if (Galaxies.BargainOf(G, live.From, Player) is not { } now || now.Id != live.Id) return;
        ((Label)c.FindChild("left", true, false)).Text = $"encore {Left(now.Remaining)}";
        var can = Galaxies.CanTake(G, now);
        var yes = (Button)c.FindChild("yes", true, false);
        yes.Disabled = !can.Ok;
        yes.TooltipText = can.Reason;
    }

    void AnswerBargain(DealOffer live, bool yes)
    {
        var r = scene.Sink.Send(new GalaxyCommand.AnswerBargain(live.From, live.Id, yes));
        if (r.Ok) Talk(live.From, new TalkLine(Player, yes ? "J'accepte le marché." : "Je refuse le marché."));
        else Notify(r.Reason);
        RefreshSoon();
    }

    void Reshape(DealOffer live)
    {
        ClearTable();
        var b = live.Terms!;
        laidCredits = -b.Credits;
        laidPlanets.UnionWith(b.Planets);
        laidTechs.UnionWith(b.Techs);
        laidAccords.UnionWith(b.Accords);
        laidTarget = b.Target;
        ShowTable();
    }

    void Withdraw(Side r)
    {
        var result = scene.Sink.Send(new GalaxyCommand.WithdrawBargain(r));
        if (!result.Ok) Notify(result.Reason);
        RefreshSoon();
    }

    Part WithdrawPart(Side r) => new($"withdraw:{r}", () =>
    {
        var b = Small("Retirer ton marché", () => Withdraw(r));
        b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return b;
    });

    Part PlayerVerdictPart(Side r)
    {
        var waiting = Galaxies.BargainOf(G, Player, r) is not null;
        var asked = Galaxies.BargainOf(G, r, Player) is not null;
        return new Part($"playerverdict:{r}:{waiting}:{asked}", () =>
        {
            var plate = Plate(14, 10);
            var row = Row(14);
            plate.AddChild(row);
            var words = Text("", size: 15, bold: true, wrap: true);
            words.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(words);
            if (waiting)
            {
                row.AddChild(Small("Retirer", () => Withdraw(r), primary: true));
                return plate;
            }
            row.AddChild(Small("Vider", () =>
            {
                ClearTable();
                RefreshDiplomacy();
            }));
            row.AddChild(Small("Proposer", () => Offer(r), primary: true));
            return plate;
        }, c =>
        {
            var row = c.GetChild(0);
            var words = row.GetChild<Label>(0);
            if (Galaxies.BargainOf(G, Player, r) is { } mine)
            {
                words.Text = $"{NameOf(r)} examine ton marché : encore {Left(mine.Remaining)}";
                Paint(words, Palette.Accent);
                return;
            }
            var laid = Laid();
            var can = Galaxies.CanBargain(G, Player, r, laid);
            words.Text = laid.Empty ? "Pose des termes de chaque côté de la table." : !can.Ok ? can.Reason
                : asked ? $"Prêt : ton marché remplacera celui de {NameOf(r)}." : $"Prêt : {NameOf(r)} aura {Left(Galaxies.BargainTime)} pour répondre.";
            Paint(words, can.Ok ? Palette.Ok : Palette.Muted);
            row.GetChild<Button>(1).Disabled = laid.Empty;
            row.GetChild<Button>(2).Disabled = !can.Ok;
        });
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

    internal void DevPlayer(Side r, string view)
    {
        G.Factions[r].AI = null;
        G.Truces.Add(new Truce { A = Player, B = r, Remaining = Galaxies.TruceTime });
        DevGoods(r);
        var goods = G.Planets.Where(p => (p.Owner == Player || p.Owner == r) && Galaxies.CanLay(G, Player, r, p.Id).Ok).ToList();
        int[] planets = [goods.First(p => p.Owner == Player).Id, goods.First(p => p.Owner == r).Id];
        var techs = Techs.All.Where(t => Galaxies.CanLay(G, Player, r, t).Ok).Take(2).ToArray();
        Galaxies.ProposeBargain(G, r, Player, new Bargain(600, planets, techs, [DealKind.Peace, DealKind.Trade]));
        if (view == "offer")
        {
            CloseDiplomacy();
            return;
        }
        OpenDiplomacy(r);
        if (view == "reshape") Reshape(Galaxies.BargainOf(G, r, Player)!);
    }

    internal void DevTable(Side r)
    {
        DevGoods(r);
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

    void DevGoods(Side r)
    {
        G.Offers.Clear();
        (G.Factions[Player].Credits, G.Factions[r].Credits) = (9000, 4000);
        foreach (var (planet, k) in G.Planets.Where(p => p.Owner is null || p.Owner == Galaxies.Independent).Take(6).ToList().Select((p, k) => (p, k)))
        {
            foreach (var f in Galaxies.FleetsAt(G, planet.Id).ToList()) G.Fleets.Remove(f.Id);
            planet.Owner = k % 2 == 0 ? Player : r;
        }
        foreach (var (t, k) in Techs.All.Take(5).Select((t, k) => (t, k))) G.Factions[k % 2 == 0 ? Player : r].Research[t]++;
    }
}
