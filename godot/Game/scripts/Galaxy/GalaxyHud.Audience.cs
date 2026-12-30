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
    const float InfoWidth = 300;
    string lastWords = "";
    readonly Dictionary<Side, (Feeling Feeling, Gesture Gesture)> reactions = [];
    (Side Rival, double At, List<(string Label, string Word, Color Color)> Lines)? balance;

    static LabelButton Option(string label, Action act, string tip = "")
    {
        var b = new LabelButton(true, 12, 6) { TooltipText = tip, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MinSize = new Vector2(0, 48) };
        b.Add(label, Palette.Text, 16).AddThemeFontOverride("font", UiTheme.ButtonFont);
        Own(b.Add("", Palette.Muted, 13, wrap: true));
        b.Pressed += act;
        return b;
    }

    static void Hint(LabelButton b, string text, Color color)
    {
        var line = b.Line(1);
        line.Text = Lower(Lang.T(text));
        line.Visible = text.Length > 0;
        b.SetColor(1, color);
        b.Paint();
    }

    static PanelContainer Veil(float alpha = 0.72f)
    {
        var p = Ignore(new PanelContainer());
        p.AddThemeStyleboxOverride("panel", UiTheme.Cut(UiTheme.Ink with { A = alpha }, UiTheme.Steel, UiTheme.PlateCut, 14, 10));
        return p;
    }

    Part ScenePart(Side r)
    {
        var f = G.Factions[r];
        return new Part($"scene:{r}:{f.AI is null}", () =>
        {
            lastWords = "";
            var stage = Envoy.Live.Of(f.Race, Palette.Of(G, r), new Vector2I(960, 280));
            stage.Name = "stage";
            var over = Ignore(new MarginContainer());
            over.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            over.AnchorLeft = 0.41f;
            foreach (var side in new[] { "left", "right", "top", "bottom" }) over.AddThemeConstantOverride($"margin_{side}", 12);
            stage.AddChild(over);
            var col = Column(8);
            col.Alignment = BoxContainer.AlignmentMode.Center;
            over.AddChild(col);
            var title = Row(10);
            title.AddChild(Emblem(r));
            var name = Text(NameOf(r), size: 24);
            name.AddThemeFontOverride("font", UiTheme.HeaderFace);
            title.AddChild(name);
            var standing = Text("", size: 14, bold: true);
            standing.Name = "standing";
            title.AddChild(standing);
            col.AddChild(title);
            var what = Text("", Palette.Muted, 13, wrap: true);
            what.Name = "what";
            col.AddChild(what);
            var plate = Veil();
            var words = Own(Text("", Palette.Text, 16, wrap: true));
            words.Name = "words";
            plate.AddChild(words);
            col.AddChild(plate);
            return stage;
        }, c =>
        {
            var height = Mathf.Clamp(root.Size.Y * 0.29f, 190, 330);
            if (c.CustomMinimumSize.Y != height) c.CustomMinimumSize = new Vector2(0, height);
            var stage = (Envoy.Live)c;
            stage.Mood(Galaxies.AtWar(G, Player, r), FeelingOf(r));
            if (reactions.Remove(r, out var felt)) stage.React(felt.Feeling, felt.Gesture);
            var standing = (Label)c.FindChild("standing", true, false);
            var (word, color) = f.Eliminated ? ("éliminée", Palette.Muted) : Standing(Player, r);
            standing.Text = word;
            Paint(standing, color);
            ((Label)c.FindChild("what", true, false)).Text = About(f);
            var words = (Label)c.FindChild("words", true, false);
            var said = Words(r);
            if (said == lastWords) return;
            lastWords = said;
            words.Text = said;
            stage.Speak(words, f.AI is not null && !f.Eliminated);
        });
    }

    Feeling FeelingOf(Side r)
    {
        if (G.Factions[r] is not { AI: not null, Eliminated: false }) return Feeling.Calm;
        if (Galaxies.AtWar(G, Player, r)) return Feeling.Anger;
        return GalaxyAi.Attitude(G, r, Player).Mood switch
        {
            Mood.Friendly or Mood.Warm => Feeling.Joy,
            Mood.Distrustful => Feeling.Doubt,
            Mood.Hostile => Feeling.Anger,
            _ => Feeling.Calm,
        };
    }

    static readonly DealWhy[] Fears = [DealWhy.NoMeans, DealWhy.Dreaded, DealWhy.Leader, DealWhy.Arming],
        Furies = [DealWhy.GrudgeTruce, DealWhy.Grudge, DealWhy.Stronger, DealWhy.WantsAll, DealWhy.NotAfraid, DealWhy.Sworn, DealWhy.Proud];

    static Feeling FeelingOf(DealWhy why) => why == DealWhy.Yes ? Feeling.Joy : Fears.Contains(why) ? Feeling.Worry : Furies.Contains(why) ? Feeling.Anger : Feeling.Doubt;

    void Feel(GalaxyEvent ev)
    {
        switch (ev)
        {
            case DealOffered { Kind: DealKind.Ultimatum or DealKind.Demand } o when o.To == Player: reactions[o.From] = (Feeling.Anger, Gesture.Lean); break;
            case DealOffered { Counter: true } o when o.To == Player: reactions[o.From] = (Feeling.Doubt, Gesture.Tilt); break;
            case DealOffered o when o.To == Player: reactions[o.From] = (Feeling.Joy, Gesture.Nod); break;
            case DealRefused r when r.From == Player:
                var why = Enum.GetValues<DealWhy>().FirstOrDefault(w => w != DealWhy.Yes && r.Reason.Length > 0 && GalaxyAi.Reason(w) == r.Reason, DealWhy.Price);
                reactions[r.To] = (FeelingOf(why), Gesture.Shake);
                break;
            case AiSaid s when s.To == Player:
                reactions[s.From] = s.What switch
                {
                    Remark.Threat or Remark.Defiant => (Feeling.Anger, Gesture.Lean),
                    Remark.Betrayed => (Feeling.Awe, Gesture.Startle),
                    Remark.Thanks or Remark.Grateful or Remark.Welcome => (Feeling.Joy, Gesture.Nod),
                    Remark.AskHelp => (Feeling.Worry, Gesture.Tilt),
                    Remark.Disappointed => (Feeling.Worry, Gesture.Shake),
                    _ => (Feeling.Doubt, Gesture.Tilt),
                };
                break;
            default:
                if (Galaxies.Entry(ev) is not { } e || (e.A != Player && e.B != Player)) break;
                var other = e.A == Player ? e.B : e.A;
                if (e.Kind == ChronicleKind.Broken) reactions[other] = e.By == Player ? (Feeling.Awe, Gesture.Startle) : (Feeling.Anger, Gesture.Lean);
                else if (e.Kind == ChronicleKind.Signed) reactions[other] = (Feeling.Joy, Gesture.Nod);
                break;
        }
    }

    string About(GalaxyFaction f)
    {
        var kind = f.AI is { } ai ? $"IA {Personalities.Defs[ai.Personality].Name.ToLowerInvariant()}, {Worlds.Difficulties[ai.Difficulty].Name.ToLowerInvariant()}" : "Joueur";
        return $"{kind} ; réputation {Signed(f.Reputation)} ({Repute(f.Reputation)})"
            + (f.Weariness >= 1 ? $" ; lassitude de guerre {N(Math.Round(f.Weariness))}, revenu −{HudKit.Percent(Galaxies.WearyCost * f.Weariness / Galaxies.WearyMax)}" : "")
            + (f.Ancient.Mistrust >= 1 ? $" ; méfiance des armes antiques {N(Math.Round(f.Ancient.Mistrust))}{(f.Ancient.Mistrust >= Ancients.Dreaded ? ", redoutée de tous" : "")}" : "");
    }

    string Words(Side r)
    {
        var f = G.Factions[r];
        if (f.Eliminated) return Lang.T("Ce camp a été éliminé.");
        if (G.Offers.FindLast(o => o.From == r && o.To == Player) is { } offer) return offer.Counter ? Quote(CounterText(Offered(offer))) : offer.Kind == DealKind.Bargain && f.AI is not null ? Lang.T(TreatyTitle(r)) : Lang.T(OfferTitle(Offered(offer)));
        if (f.AI is null) return Lang.T("Un joueur : il répond lui-même à tes offres, dans la minute.");
        if (G.Talks.GetValueOrDefault(r) is { Count: > 0 } lines && lines[^1] is { Offer: null, Text.Length: > 0 } last && last.Speaker == r) return Quote(last.Text);
        var (mood, cause, weight) = GalaxyAi.Attitude(G, r, Player);
        var tone = Galaxies.AtWar(G, Player, r) ? Tone.Hard : mood >= Mood.Warm ? Tone.Kind : mood <= Mood.Distrustful ? Tone.Hard : Tone.Even;
        return Quote(Voices.Of(f.Race, tone), Because(r, mood, cause, weight));
    }

    List<Part> InfoParts(Side r)
    {
        var f = G.Factions[r];
        if (f.Eliminated) return [];
        var parts = new List<Part>();
        if (!G.Tutorial && Galaxies.AtWar(G, Player, r)) parts.Add(WarScorePart(r));
        if (f.AI is not null) parts.Add(OpinionPart(r));
        parts.Add(BalancePart(r));
        parts.Add(Boxed("Accords en cours", AccordsPart(r)));
        if (f.AI is not null && !G.Tutorial) parts.Add(Boxed($"Mémoire des actes de {NameOf(r)}", ActsPart(r)));
        return parts;
    }

    static Part Boxed(string title, Part inner) => new($"boxed:{title}:{inner.Key}", () =>
    {
        var plate = Plate(12, 10);
        var col = Column(6);
        plate.AddChild(col);
        col.AddChild(Header(title));
        col.AddChild(inner.Make());
        return plate;
    }, c => inner.Update?.Invoke(c.GetChild(0).GetChild<Control>(1)));

    static string CauseName(TrustCause c) => c switch
    {
        TrustCause.Peace => "Paix tenue",
        TrustCause.Trade => "Commerce",
        TrustCause.Alliance => "Alliance",
        TrustCause.JointWar => "Guerre commune",
        TrustCause.Gifts => "Présents",
        TrustCause.Demands => "Tributs exigés",
        TrustCause.Attacks => "Attaques",
        TrustCause.Betrayal => "Parole trahie",
        TrustCause.Witness => "Trahisons vues",
        TrustCause.Help => "Aide apportée",
        TrustCause.Ultimatum => "Ultimatums",
        TrustCause.Ancient => "Armes antiques",
        TrustCause.Favor => "Services",
        TrustCause.Goal => "Objectifs communs",
        _ => "Messages",
    };

    List<(string Label, double Value)> OpinionOf(Side r)
    {
        var lines = new List<(string Label, double Value)>();
        var rest = Galaxies.TrustOf(G, r, Player);
        if (G.Factions[r].AI!.Why.GetValueOrDefault(Player) is { } why)
        {
            foreach (var (cause, v) in why)
            {
                if (Math.Abs(v) < 0.5) continue;
                lines.Add((CauseName(cause), v));
                rest -= v;
            }
        }
        lines.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));
        if (Math.Abs(rest) >= 0.5) lines.Add(("Premières impressions", rest));
        var word = G.Factions[Player].Reputation * Galaxies.ReputationWeight;
        if (Math.Abs(word) >= 0.5) lines.Add(("Ta parole", word));
        return lines;
    }

    static readonly (DealKind Kind, string Name)[] OpinionSteps = [(DealKind.Trade, "commerce"), (DealKind.Vision, "vision partagée"), (DealKind.Peace, "paix durable"), (DealKind.Alliance, "alliance")];

    bool Holds(Side r, DealKind kind) => Galaxies.Allied(G, Player, r) && kind != DealKind.Trade
        || (kind == DealKind.Peace ? Galaxies.TruceOf(G, Player, r) is { Lasting: true } : Galaxies.PactOf(G, kind, Player, r) is not null);

    Part OpinionPart(Side r)
    {
        var lines = OpinionOf(r);
        return new Part($"opinion:{r}:{string.Join(",", lines.Select(l => l.Label))}", () =>
        {
            var plate = Plate(12, 10);
            var col = Column(6);
            plate.AddChild(col);
            var head = Row(8);
            var title = Header("Opinion");
            title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(Text("", size: 14, bold: true));
            head.AddChild(Readout("", size: 20));
            col.AddChild(head);
            col.AddChild(Gauge([.. OpinionSteps.Select(s => (float)GalaxyAi.NeedOf(G, r, s.Kind))]));
            col.AddChild(Text("", Palette.Muted, 12, wrap: true));
            var list = Column(2);
            col.AddChild(list);
            foreach (var l in lines)
            {
                var row = Row(8);
                var name = Text(l.Label, Palette.Text, 13);
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                row.AddChild(name);
                row.AddChild(Text("", size: 13, bold: true));
                list.AddChild(row);
            }
            return plate;
        }, c =>
        {
            var col = c.GetChild(0);
            var total = Galaxies.Regard(G, r, Player);
            var mood = GalaxyAi.Attitude(G, r, Player).Mood;
            var tone = mood >= Mood.Warm ? Palette.Ok : mood <= Mood.Distrustful ? Palette.Danger : Palette.Text;
            var word = col.GetChild(0).GetChild<Label>(1);
            word.Text = MoodWord(mood);
            Paint(word, tone);
            var number = col.GetChild(0).GetChild<Label>(2);
            number.Text = Signed(total);
            Paint(number, tone);
            SetGauge(col.GetChild<Control>(1), total);
            var next = OpinionSteps.Where(s => !Holds(r, s.Kind)).Select(s => (s.Name, Need: GalaxyAi.NeedOf(G, r, s.Kind))).Where(s => s.Need > total).OrderBy(s => s.Need).FirstOrDefault();
            var step = col.GetChild<Label>(2);
            step.Text = next.Name is null ? "Tous les paliers d'accord sont atteints" : $"Prochain palier : {next.Name} à {Signed(Math.Ceiling(next.Need))}";
            for (var k = 0; k < lines.Count; k++)
            {
                var value = col.GetChild(3).GetChild(k).GetChild<Label>(1);
                value.Text = Signed(lines[k].Value);
                Paint(value, lines[k].Value > 0 ? Palette.Ok : Palette.Danger);
            }
        });
    }

    static readonly StringName GaugeValue = "value";

    static Control Gauge(float[] marks)
    {
        var bar = Ignore(new Control { CustomMinimumSize = new Vector2(0, 14), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        bar.Draw += () =>
        {
            var (w, h) = (bar.Size.X, bar.Size.Y);
            var mid = Mathf.Round(w / 2);
            var v = (float)Math.Clamp(bar.GetMeta(GaugeValue, 0.0).AsDouble() / 100, -1, 1) * mid;
            bar.DrawRect(new Rect2(0, 3, w, h - 6), Palette.Line);
            if (v != 0) bar.DrawRect(new Rect2(Math.Min(mid, mid + v), 3, Math.Abs(v), h - 6), v > 0 ? Palette.Ok : Palette.Danger);
            foreach (var m in marks) bar.DrawRect(new Rect2(Mathf.Round(mid + Math.Clamp(m / 100, -1, 1) * mid) - 1, 1, 2, h - 2), Palette.Accent);
            bar.DrawRect(new Rect2(mid - 1, 0, 2, h), Palette.Muted);
        };
        return bar;
    }

    static void SetGauge(Control bar, double value)
    {
        if (bar.GetMeta(GaugeValue, 0.0).AsDouble() == value) return;
        bar.SetMeta(GaugeValue, value);
        bar.QueueRedraw();
    }

    static (string Word, Color Color) Compared(double theirs, double mine) => (theirs / Math.Max(mine, 0.001)) switch
    {
        < 0.5 => ("très inférieure", Palette.Ok),
        < 0.8 => ("inférieure", Palette.Ok),
        <= 1.25 => ("équivalente", Palette.Text),
        <= 2 => ("supérieure", Palette.Accent),
        _ => ("écrasante", Palette.Danger),
    };

    List<(string Label, string Word, Color Color)> BalanceOf(Side r)
    {
        if (balance is { } b && b.Rival == r && G.Time >= b.At && G.Time - b.At < 2) return b.Lines;
        double planets = 0, held = 0, income = 0, earned = 0, seen = 0, mine = 0;
        foreach (var p in G.Planets)
        {
            if (p.Owner == r) (planets, income) = (planets + 1, income + p.Income);
            else if (p.Owner == Player) (held, earned) = (held + 1, earned + p.Income);
        }
        foreach (var f in G.Fleets.Values)
        {
            if (f.Side == Player) mine += Sim.Battle.FleetValue(f.Ships, f.Heroes);
            else if (f.Side == r && Galaxies.FleetVisible(G, Player, f)) seen += Sim.Battle.FleetValue(f.Ships, f.Heroes);
        }
        var lines = new List<(string Label, string Word, Color Color)>();
        void Add(string label, double theirs, double ours)
        {
            var (word, color) = Compared(theirs, ours);
            lines.Add((label, word, color));
        }
        Add("Emprise", planets, held);
        Add("Économie", income, earned);
        if (seen > 0) Add("Flotte en vue", seen, mine);
        else lines.Add(("Flotte en vue", "aucune", Palette.Muted));
        if (Galaxies.AtWar(G, Player, r)) lines.Add(("Recherche", "inconnue", Palette.Muted));
        else Add("Recherche", 1 + Techs.All.Sum(t => G.Factions[r].Research[t]), 1 + Techs.All.Sum(t => G.Factions[Player].Research[t]));
        balance = (r, G.Time, lines);
        return lines;
    }

    Part BalancePart(Side r) => new($"balance:{r}", () =>
    {
        var plate = Plate(12, 10);
        plate.TooltipText = "D'après ce que tu vois : une flotte cachée ne compte pas";
        var col = Column(2);
        plate.AddChild(col);
        col.AddChild(Header("Sa puissance face à la tienne"));
        for (var k = 0; k < 4; k++)
        {
            var row = Row(8);
            var name = Text("", Palette.Text, 13);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(Text("", size: 13, bold: true));
            col.AddChild(row);
        }
        return plate;
    }, c =>
    {
        var lines = BalanceOf(r);
        for (var k = 0; k < lines.Count; k++)
        {
            var row = c.GetChild(0).GetChild(k + 1);
            row.GetChild<Label>(0).Text = lines[k].Label;
            var word = row.GetChild<Label>(1);
            word.Text = lines[k].Word;
            Paint(word, lines[k].Color);
        }
    });
}
