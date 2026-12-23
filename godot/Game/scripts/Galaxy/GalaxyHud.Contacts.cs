// What the diplomacy of acts, requests, threats, goals and contacts shows (Sim: GalaxyActs, GalaxyContacts,
// GalaxyGoals): the memory of an AI's acts, the support to ask and the service to return, the threat
// to keep, the goal two allies set themselves, and the card of the messages an AI writes of its own
// accord, one at a time, with how long it waits and what comes of no answer. The diplomacy screen
// (GalaxyHud.DiplomacyScreen.cs) lays these parts out; the card is the HUD's.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    /// <summary>The card of an AI's message, its width.</summary>
    const float ContactW = 400;

    // ── The memory of acts ───────────────────────────────────────────────────────────

    /// <summary>What an AI says of an act of the player's, in its words.</summary>
    static string ActText(ActKind kind) => kind switch
    {
        ActKind.Attacked => "Tu nous as attaqués.",
        ActKind.TruceBroken => "Tu as rompu la trêve.",
        ActKind.AllianceBroken => "Tu as rompu notre alliance.",
        ActKind.VisionDropped => "Tu as cessé de partager la vision.",
        ActKind.TradeDropped => "Tu as rompu nos échanges.",
        ActKind.JointWarDropped => "Tu nous as laissés seuls dans la guerre commune.",
        ActKind.JointWarBetrayed => "Tu as fait la paix avec notre ennemi commun.",
        ActKind.PeaceDenounced => "Tu as dénoncé la paix.",
        ActKind.TributeStopped => "Tu as cessé de payer le tribut.",
        ActKind.Witnessed => "Nous t'avons vu trahir les autres.",
        ActKind.Demanded => "Tu nous as fait payer tribut.",
        ActKind.Extorted => "Tu nous as pris de l'argent sous la menace.",
        ActKind.AncientFired => "Tes armes antiques nous effraient.",
        ActKind.Gift => "Tes présents ne sont pas oubliés.",
        ActKind.TributeLifted => "Tu as levé notre tribut.",
        ActKind.HelpGiven => "Tu nous as envoyé de l'aide.",
        ActKind.HelpKept => "Tu es venu à notre aide.",
        ActKind.JointWarKept => "Nous avons combattu côte à côte.",
        ActKind.HelpIgnored => "Tu nous as laissés seuls.",
        ActKind.HelpBroken => "Tu n'as pas tenu ta promesse d'aide.",
        ActKind.ServiceOwed => "Nous t'avons soutenu : tu nous dois un service.",
        ActKind.ServiceReturned => "Tu nous as rendu notre service.",
        ActKind.EmptyThreat => "Tes menaces n'étaient que du vent.",
        ActKind.GoalReached => "Nous avons atteint notre objectif commun.",
        ActKind.GoalDropped => "Tu nous as laissés seuls sur notre objectif commun.",
        ActKind.Thanked => "Tu as bien accueilli notre message.",
        ActKind.Reassured => "Tu as su nous rassurer.",
        ActKind.WarningIgnored => "Tu n'as pas écouté notre avertissement.",
        _ => "Tu as payé plutôt que de provoquer la guerre.",
    };

    /// <summary>The acts an AI keeps of the player that still weigh something, the heaviest first.</summary>
    List<Act> ActsOf(Side r) =>
        [.. (G.Factions[r].AI?.Acts.GetValueOrDefault(Player) ?? []).Where(a => Math.Abs(a.Now) >= 0.5).OrderByDescending(a => Math.Abs(a.Now))];

    /// <summary>
    /// What the AI remembers of the player: each act with what it weighs on its trust now and how long it is kept; the player's
    /// word, which all camps hear, is in the header of the screen.
    /// </summary>
    Part ActsPart(Side r)
    {
        var acts = ActsOf(r);
        var key = $"acts:{r}:{string.Join(",", acts.Select(a => a.Kind))}";
        return new Part(key, () =>
        {
            var col = Column(8);
            if (acts.Count == 0) col.AddChild(Text("Elle ne retient rien de toi pour l'instant.", Palette.Muted, 13, wrap: true));
            foreach (var a in acts)
            {
                var row = Row(10);
                var weight = Text("", size: 14, bold: true);
                weight.CustomMinimumSize = new Vector2(44, 0);
                weight.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
                row.AddChild(weight);
                var lines = Column(0);
                lines.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                lines.AddChild(Text(ActText(a.Kind), Palette.Text, 13, wrap: true));
                lines.AddChild(Text("", Palette.Muted, 12));
                row.AddChild(lines);
                col.AddChild(row);
            }
            col.AddChild(Text("Chaque acte pèse sur sa confiance, puis s'estompe : les trahisons durent le plus longtemps. Ta parole, elle, compte auprès de tous les camps.",
                Palette.Muted, 12, wrap: true));
            return col;
        }, c =>
        {
            for (var k = 0; k < acts.Count; k++)
            {
                var row = c.GetChild(k);
                var weight = row.GetChild<Label>(0);
                weight.Text = Signed(acts[k].Now);
                Paint(weight, acts[k].Now > 0 ? Palette.Ok : Palette.Danger);
                row.GetChild(1).GetChild<Label>(1).Text = $"encore {Left(acts[k].Remaining)}";
            }
        });
    }

    // ── A support asked, a service returned ───────────────────────────────────────────

    /// <summary>
    /// "Demander un soutien" with an AI at peace or allied: a reinforcement of credits, and a favour owed; once it is owed, the
    /// button is "Rendre un service" and gives it back. The hint says whether the AI would, and if not why.
    /// </summary>
    Part SupportPart(Side r)
    {
        var owes = G.Factions[r].AI?.Owed.ContainsKey(Player) == true;
        var key = $"support:{r}:{owes}";
        return new Part(key, () =>
        {
            var row = Row(12);
            var b = Small(owes ? "Rendre un service" : "Demander un soutien", () =>
            {
                var command = owes ? (GalaxyCommand)new GalaxyCommand.ReturnService(r) : new GalaxyCommand.AskSupport(r);
                Talk(r, new TalkLine(Player, owes ? "Je te rends le service que je te devais." : "J'ai besoin de ton soutien."));
                var result = scene.Sink.Send(command);
                if (!result.Ok) Notify(result.Reason);
                RefreshSoon();
            }, owes ? $"Lui verser {Credits(Galaxies.ServiceCost, false)} : sa confiance revient, avec un peu plus, et ta parole y gagne"
                : $"Elle t'envoie {Credits(Galaxies.SupportAmount, false)}, et sa confiance baisse de {N(Galaxies.ServiceTrust)} jusqu'à ce que tu lui rendes un service");
            b.CustomMinimumSize = new Vector2(190, 36);
            b.Alignment = HorizontalAlignment.Left;
            row.AddChild(b);
            row.AddChild(Own(Text("", Palette.Muted, 14, wrap: true)));
            return row;
        }, c =>
        {
            var b = c.GetChild<Button>(0);
            var hint = c.GetChild<Label>(1);
            var ai = G.Factions[r].AI;
            (string Text, Color Color) said;
            if (owes)
            {
                var broke = G.Factions[Player].Credits < Galaxies.ServiceCost;
                b.Disabled = broke;
                said = (broke ? "Crédits insuffisants" : $"tu lui dois un service, encore {Left(ai!.Owed[Player])}", broke ? Palette.Muted : Palette.Accent);
            }
            else if (!Galaxies.Allied(G, Player, r) && !Galaxies.AtPeace(G, Player, r))
            {
                b.Disabled = true;
                said = ("Il faut la paix ou une alliance", Palette.Muted);
            }
            else
            {
                var why = PreviewOf(r)?.Support ?? DealWhy.Yes;
                b.Disabled = why != DealWhy.Yes;
                said = why == DealWhy.Yes ? ("elle te soutiendra", Palette.Ok) : (GalaxyAi.Reason(why), Palette.Muted);
            }
            hint.Text = Lower(Lang.T(said.Text));
            Paint(hint, said.Color);
        });
    }

    // ── A goal between allies ────────────────────────────────────────────────────────

    /// <summary>The goals an ally may be set, listed under the button, and the kind of the list shown.</summary>
    bool goalOpen;
    AimKind goalKind;

    /// <summary>Opens that list, as a click on the button does (the captures of --deals=goals).</summary>
    internal void ShowGoals(AimKind kind = AimKind.Take)
    {
        (goalOpen, goalKind) = (true, kind);
        RefreshDiplomacy();
    }

    /// <summary>
    /// What an ally may be set to, of one kind: the targets (a planet to take, a planet of the two to hold, a fleet's planet to destroy: its
    /// side, with the fleet's value), easiest first; at most six.
    /// </summary>
    List<(int Planet, Side? Foe)> GoalTargets(Side r, AimKind kind)
    {
        if (!Galaxies.Allied(G, Player, r) || Galaxies.GoalOf(G, Player, r) is not null) return [];
        switch (kind)
        {
            case AimKind.Defend:
                return [.. G.Planets.Where(p => p.Owner == Player || p.Owner == r)
                    .Where(p => Galaxies.CanSetGoal(G, Player, r, p.Id, kind).Ok)
                    .OrderByDescending(p => Galaxies.CommonThreat(G, Player, r, p.Id, out _)).Take(6).Select(p => (p.Id, (Side?)null))];
            case AimKind.Destroy:
                return [.. Galaxies.Quarries(G, Player, r).Where(q => Galaxies.CanSetGoal(G, Player, r, q.Planet, kind, q.Foe).Ok).OrderBy(q => q.Value)
                    .Take(6).Select(q => (q.Planet, (Side?)q.Foe))];
            default:
                return [.. G.Planets.Where(p => p.Owner is not null && Galaxies.CanSetGoal(G, Player, r, p.Id).Ok).OrderBy(p => Galaxies.GoalNeed(G, p.Id))
                    .Take(6).Select(p => (p.Id, (Side?)null))];
        }
    }

    /// <summary>What a goal is, in a few words: "Prendre X", "Défendre X", "Détruire la flotte de Y".</summary>
    string GoalTitle(Goal x) => x.Kind switch
    {
        AimKind.Defend => $"Défendre {PlanetName(x.Planet)}",
        AimKind.Destroy => $"Détruire la flotte de {(x.Foe is Side f ? NameOf(f) : "?")}",
        _ => $"Prendre {PlanetName(x.Planet)}",
    };

    /// <summary>What reaching and missing a goal does, said once for the card.</summary>
    string GoalTerms(Goal x) => x.Kind switch
    {
        AimKind.Defend => $"Atteint : la planète tient jusqu'au bout, la force demandée a été gardée et tu en as mis au moins {N(Math.Ceiling(Galaxies.Line(x)))} : sa confiance monte de "
            + $"{N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)}. Manqué (elle tombe, ou la force a manqué) sans que tu aies tenu ta part : {N(-Galaxies.GoalBlameTrust)} de confiance et {N(-Galaxies.GoalBlameWord)} de parole en moins.",
        AimKind.Destroy => $"Atteint : la valeur demandée de ses vaisseaux est détruite, par toi ou par lui : sa confiance monte de {N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)}. "
            + $"Manqué sans que tu aies détruit au moins {N(Math.Ceiling(Galaxies.Line(x)))} : {N(-Galaxies.GoalBlameTrust)} de confiance et {N(-Galaxies.GoalBlameWord)} de parole en moins.",
        _ => $"Atteint : sa confiance monte de {N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)}. Manqué sans que tu aies tenu au moins la moitié de ta part : "
            + $"{N(-Galaxies.GoalBlameTrust)} de confiance et {N(-Galaxies.GoalBlameWord)} de parole en moins.",
    };

    /// <summary>Where a goal stands: its force or its value, each side's part, the time left, and what keeps the player from the blame.</summary>
    string GoalProgress(Goal x)
    {
        var total = x.Kind == AimKind.Destroy ? x.Done : x.ShareA + x.ShareB;
        var parts = $"(ta part {N(Math.Floor(x.ShareA))}, la sienne {N(Math.Floor(x.ShareB))})";
        return x.Kind switch
        {
            AimKind.Defend => $"Force gardée : {N(Math.Floor(total))} sur {N(x.Need)} {parts} ; il reste {Left(x.Remaining)}. Pour ne pas être blâmé, garde au moins {N(Math.Ceiling(Galaxies.Line(x)))} sur la planète.",
            AimKind.Destroy => $"Détruit : {N(Math.Floor(total))} sur {N(x.Need)} {parts} ; il reste {Left(x.Remaining)}. Sa flotte a été vue à {PlanetName(x.Planet)}. "
                + $"Pour ne pas être blâmé, détruis au moins {N(Math.Ceiling(Galaxies.Line(x)))}.",
            _ => $"Force engagée : {N(Math.Floor(total))} sur {N(x.Need)} {parts} ; il reste {Left(x.Remaining)}. Pour ne pas être blâmé, engage au moins {N(Math.Ceiling(Galaxies.Line(x)))}.",
        };
    }

    /// <summary>The line that tells what a target is worth, under the button that sets it.</summary>
    string GoalTip(Side r, AimKind kind, int planet, Side? foe)
    {
        switch (kind)
        {
            case AimKind.Defend:
                Galaxies.CommonThreat(G, Player, r, planet, out var main);
                return $"{(G.Planets[planet].Owner == Player ? "À toi" : $"À {NameOf(r)}")}, menacée par {(main is Side m ? NameOf(m) : "?")} : il faut ensemble une force de {N(Galaxies.GoalNeed(G, Player, r, planet))}";
            case AimKind.Destroy:
                var value = Math.Ceiling(Galaxies.Quarries(G, Player, r).FirstOrDefault(q => q.Foe == foe && q.Planet == planet).Value);
                return $"Sa flotte de {(foe is Side f ? NameOf(f) : "?")} est à {PlanetName(planet)} : il faut en détruire pour {N(value)}";
            default:
                return $"Aux mains de {NameOf(G.Planets[planet].Owner ?? Galaxies.Independent)} ; il faut ensemble une force de {N(Galaxies.GoalNeed(G, planet))}";
        }
    }

    /// <summary>
    /// The common goal with an allied AI: while there is none, a button, and under it a choice of what to set (a planet to take, one to
    /// hold, a fleet to destroy) and the targets of that kind with why none can be; once set, what it is, the time left, and each side's share.
    /// </summary>
    Part GoalPart(Side r)
    {
        var goal = Galaxies.GoalOf(G, Player, r);
        var allied = Galaxies.Allied(G, Player, r);
        var counts = new[] { AimKind.Take, AimKind.Defend, AimKind.Destroy }.Select(k => GoalTargets(r, k).Count).ToArray();
        var open = goalOpen && goal is null;
        var candidates = open ? GoalTargets(r, goalKind) : [];
        var key = goal is null ? $"goal:{r}:{allied}:{open}:{goalKind}:{string.Join(",", counts)}:{string.Join(",", candidates)}" : $"goal:{r}:{goal.Kind}:{goal.Planet}";
        return new Part(key, () =>
        {
            var col = Column(6);
            if (goal is not null)
            {
                var card = Panel(12, 10, Palette.Accent);
                var box = Column(6);
                card.AddChild(box);
                box.AddChild(Text("Objectif commun", Palette.Accent, 13, bold: true));
                box.AddChild(Text(GoalTitle(goal), Palette.Text, 15, bold: true, wrap: true));
                box.AddChild(Bar(Palette.Accent, 10));
                box.AddChild(Text("", Palette.Muted, 13, wrap: true));
                box.AddChild(Text(GoalTerms(goal), Palette.Muted, 12, wrap: true));
                col.AddChild(card);
                return col;
            }
            var row = Row(12);
            var b = Small("Fixer un objectif", () =>
            {
                goalOpen = !goalOpen;
                RefreshDiplomacy();
            }, $"Prendre une planète de votre ennemi commun, tenir l'une des vôtres contre lui, ou détruire une de ses flottes, sous {Left(Galaxies.GoalTime)} : elle agit avec toi");
            b.CustomMinimumSize = new Vector2(190, 36);
            b.Alignment = HorizontalAlignment.Left;
            Outline(b, open ? Palette.Accent : null);
            row.AddChild(b);
            row.AddChild(Own(Text("", Palette.Muted, 14, wrap: true)));
            col.AddChild(row);
            if (!open) return col;
            var indent = Ignore(new MarginContainer());
            indent.AddThemeConstantOverride("margin_left", 20);
            var list = Column(6);
            indent.AddChild(list);
            // What to set: one button for each kind, with how many targets there are.
            var kinds = Row(8);
            foreach (var (kind, label, tip) in new[]
            {
                (AimKind.Take, "Prendre une planète", "Une planète de votre ennemi commun, voisine de vos frontières"),
                (AimKind.Defend, "Défendre une planète", "Une planète de l'un de vous deux que votre ennemi commun menace"),
                (AimKind.Destroy, "Détruire une flotte", "Une flotte de votre ennemi commun, vue, à portée de vos planètes"),
            })
            {
                var chosen = kind;
                var pick = Small($"{label} ({counts[(int)kind]})", () =>
                {
                    goalKind = chosen;
                    RefreshDiplomacy();
                }, tip);
                pick.Disabled = counts[(int)kind] == 0;
                Outline(pick, goalKind == kind ? Palette.Accent : null);
                kinds.AddChild(pick);
            }
            list.AddChild(kinds);
            foreach (var (planet, foe) in candidates)
            {
                var (id, enemy, kind) = (planet, foe, goalKind);
                var line = Row(10);
                var say = kind switch
                {
                    AimKind.Defend => $"Tenons {PlanetName(id)} ensemble.",
                    AimKind.Destroy => $"Détruisons la flotte de {(enemy is Side f ? NameOf(f) : "?")} à {PlanetName(id)}.",
                    _ => $"Prenons {PlanetName(id)} ensemble.",
                };
                var text = kind switch
                {
                    AimKind.Defend => $"Défendre {PlanetName(id)}",
                    AimKind.Destroy => $"Détruire la flotte de {(enemy is Side f ? NameOf(f) : "?")} à {PlanetName(id)}",
                    _ => $"Prendre {PlanetName(id)}",
                };
                var need = kind switch
                {
                    AimKind.Defend => Galaxies.GoalNeed(G, Player, r, id),
                    AimKind.Destroy => Math.Ceiling(Galaxies.Quarries(G, Player, r).FirstOrDefault(q => q.Foe == enemy && q.Planet == id).Value),
                    _ => Galaxies.GoalNeed(G, id),
                };
                line.AddChild(Small(text, () =>
                {
                    Talk(r, new TalkLine(Player, say));
                    var result = scene.Sink.Send(new GalaxyCommand.SetGoal(r, id, kind, enemy));
                    if (!result.Ok) Notify(result.Reason);
                    goalOpen = false;
                    RefreshSoon();
                }, GoalTip(r, kind, id, enemy)));
                line.AddChild(Text(kind == AimKind.Destroy ? $"valeur {N(need)}" : $"force {N(need)}", Palette.Muted, 13));
                list.AddChild(line);
            }
            col.AddChild(indent);
            return col;
        }, c =>
        {
            if (goal is not null)
            {
                var card = c.GetChild(0).GetChild(0);
                var total = goal.Kind == AimKind.Destroy ? goal.Done : goal.ShareA + goal.ShareB;
                card.GetChild<ProgressBar>(2).Value = goal.Need > 0 ? Math.Clamp(total / goal.Need, 0, 1) : 0;
                card.GetChild<Label>(3).Text = GoalProgress(goal);
                return;
            }
            var hint = c.GetChild(0).GetChild<Label>(1);
            var any = counts.Any(n => n > 0);
            var (text, color) = !allied ? ("Il faut une alliance", Palette.Muted)
                : !any ? ("Aucune cible à portée", Palette.Muted)
                : ("prendre, tenir ou détruire ensemble", Palette.Accent);
            c.GetChild(0).GetChild<Button>(0).Disabled = !allied || !any;
            hint.Text = Lower(Lang.T(text));
            Paint(hint, color);
        });
    }

    // ── A threat to keep ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The threat the player made `r` that stays open: how long it holds, and the button that keeps it (war). Let to lapse, it
    /// costs the player's word.
    /// </summary>
    Part? ThreatPart(Side r)
    {
        if (Galaxies.ThreatOf(G, Player, r) is not { } t) return null;
        return new Part($"threat:{r}:{t.Planet}:{t.Amount}", () =>
        {
            var card = Panel(12, 10, Palette.Danger);
            var box = Column(6);
            card.AddChild(box);
            box.AddChild(Text(t.Planet is int p ? $"Ta menace : {PlanetName(p)}, ou la guerre" : $"Ta menace : {Credits(t.Amount, false)}, ou la guerre", Palette.Danger, 14, bold: true, wrap: true));
            box.AddChild(Text("", Palette.Muted, 13, wrap: true));
            var keep = Small("Tenir ma menace : déclarer la guerre", () =>
            {
                var result = scene.Sink.Send(new GalaxyCommand.HoldThreat(r));
                if (!result.Ok) Notify(result.Reason);
                RefreshSoon();
            }, $"Elle ne t'a pas cru : la guerre commence, et ta parole monte de {N(Galaxies.ThreatKept)}");
            keep.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            Outline(keep, Palette.Danger);
            box.AddChild(keep);
            return card;
        }, c =>
        {
            if (Galaxies.ThreatOf(G, Player, r) is not { } now) return;
            c.GetChild(0).GetChild<Label>(1).Text = $"Elle t'a défié. La menace tient encore {Left(now.Remaining)} : tiens-la, ou laisse-la tomber et ta parole baisse de {N(-Galaxies.ThreatLapsed)}.";
        });
    }

    // ── What the thread and the log say of it ─────────────────────────────────────────

    /// <summary>What happened between the player and an AI of the diplomacy of acts, as a line of the thread and a message.</summary>
    string NewsText(DiploNews n)
    {
        var who = NameOf(n.B);
        return n.Kind switch
        {
            NewsKind.SupportGiven => $"{who} t'envoie {Credits(n.Amount, false)}. Tu lui dois un service.",
            NewsKind.ServiceReturned => $"Tu rends {Credits(n.Amount, false)} à {who} : sa confiance revient.",
            NewsKind.ThreatOpened => $"{who} défie ta menace. Elle reste ouverte {Left(Galaxies.ThreatTime)} : tiens-la, ou ta parole en souffrira.",
            NewsKind.ThreatHeld => $"Tu tiens ta menace : la guerre est déclarée à {who}. Ta parole y gagne.",
            NewsKind.ThreatLapsed => $"Ta menace contre {who} reste sans suite : ta parole baisse de {N(-Galaxies.ThreatLapsed)}.",
            NewsKind.GoalSet => n.Aim switch
            {
                AimKind.Defend => $"Objectif commun avec {who} : défendre {PlanetName(n.Planet)}, sous {Left(Galaxies.GoalTime)}.",
                AimKind.Destroy => $"Objectif commun avec {who} : détruire la flotte vue à {PlanetName(n.Planet)}, sous {Left(Galaxies.GoalTime)}.",
                _ => $"Objectif commun avec {who} : prendre {PlanetName(n.Planet)}, sous {Left(Galaxies.GoalTime)}.",
            },
            NewsKind.GoalReached => n.Aim switch
            {
                AimKind.Defend => $"Objectif commun atteint : {PlanetName(n.Planet)} a tenu. {who} te fait davantage confiance et ta parole monte.",
                AimKind.Destroy => $"Objectif commun atteint : la flotte vue à {PlanetName(n.Planet)} est détruite. {who} te fait davantage confiance et ta parole monte.",
                _ => $"Objectif commun atteint : {PlanetName(n.Planet)} est prise. {who} te fait davantage confiance et ta parole monte.",
            },
            NewsKind.GoalMissed when n.Amount > 0 => n.Aim switch
            {
                AimKind.Defend => $"Objectif commun manqué : {PlanetName(n.Planet)} n'a pas été tenue, et {who} t'en veut : ta part était trop faible.",
                AimKind.Destroy => $"Objectif commun manqué : la flotte vue à {PlanetName(n.Planet)} n'est pas détruite, et {who} t'en veut : ta part était trop faible.",
                _ => $"Objectif commun manqué : {PlanetName(n.Planet)} n'est pas prise, et {who} t'en veut : ta part était trop faible.",
            },
            NewsKind.GoalMissed => n.Aim switch
            {
                AimKind.Defend => $"Objectif commun manqué : {PlanetName(n.Planet)} n'a pas été tenue, sans reproche : tu avais tenu ta part.",
                AimKind.Destroy => $"Objectif commun manqué : la flotte vue à {PlanetName(n.Planet)} n'est pas détruite, sans reproche : tu avais tenu ta part.",
                _ => $"Objectif commun manqué : {PlanetName(n.Planet)} n'est pas prise, sans reproche : tu avais tenu ta part.",
            },
            NewsKind.GoalVoid => n.Aim == AimKind.Destroy
                ? $"Objectif commun avec {who} annulé : la flotte vue à {PlanetName(n.Planet)} n'est plus l'ennemie de vous deux."
                : $"Objectif commun avec {who} annulé : {PlanetName(n.Planet)} n'est plus à votre ennemi commun.",
            NewsKind.CounterAccepted => $"{who} prend ta contre-offre de {Credits(n.Amount, false)} : plus d'ultimatum.",
            NewsKind.CounterRefused => $"{who} refuse ta contre-offre : l'ultimatum tient, c'est la guerre.",
            NewsKind.Thanked => $"Tu remercies {who} : sa confiance monte un peu.",
            _ => $"Tu rassures {who} avec {Credits(n.Amount, false)} : sa confiance remonte.",
        };
    }

    /// <summary>
    /// A piece of news about the player's own diplomacy: a line in the thread (Converse), and a message when it did not answer a click on
    /// the screen open on that camp; the goals and the threats that lapse come on their own, so they always warn.
    /// </summary>
    void OnNews(DiploNews n)
    {
        var late = n.Kind is NewsKind.GoalReached or NewsKind.GoalMissed or NewsKind.GoalVoid or NewsKind.ThreatLapsed;
        var good = n.Kind is NewsKind.SupportGiven or NewsKind.ServiceReturned or NewsKind.ThreatHeld or NewsKind.GoalReached or NewsKind.CounterAccepted
            or NewsKind.Thanked or NewsKind.Reassured;
        if (late || !Showing(n.B)) Notify(NewsText(n), n.Planet >= 0 ? n.Planet : null);
        if (late) Sfx.Play(good ? Sound.Built : Sound.Alert);
    }

    // ── The card of an AI's message ──────────────────────────────────────────────────

    PanelContainer contactCard = null!;
    VBoxContainer contactBox = null!;
    /// <summary>What the card shows as last built: rebuilt only when it changes, a click being lost on a button rebuilt under the pointer.</summary>
    string contactSig = "";
    Label? contactLeft;
    /// <summary>Whether the top bar's Diplomacy button wears the accent: the screen open, or a message waiting.</summary>
    bool diploMarked;

    /// <summary>The messages AIs wrote the player that wait for an answer, the most urgent first.</summary>
    List<DealOffer> Pending() =>
        [.. G.Offers.Where(o => o.To == Player && G.Factions.TryGetValue(o.From, out var f) && f.AI is not null).OrderBy(o => o.Remaining)];

    /// <summary>
    /// The messages the card carries: all but an ultimatum, which asks its answer in a dialog of its own, and a counter-offer, the
    /// answer to what the player proposed, which waits in the thread.
    /// </summary>
    List<DealOffer> Mail() => [.. Pending().Where(o => o.Kind != DealKind.Ultimatum && !o.Counter)];

    void BuildContactCard()
    {
        contactCard = Panel(14, 12, Palette.Accent);
        contactCard.Visible = false;
        contactCard.CustomMinimumSize = new Vector2(ContactW, 0);
        contactBox = Column(8);
        contactCard.AddChild(contactBox);
        root.AddChild(contactCard);
    }

    /// <summary>What yes and no say for an offer: its buttons.</summary>
    static (string Yes, string No) AnswerWords(DealOffer o) => o.Kind switch
    {
        DealKind.Ultimatum => ("Céder", "Refuser : la guerre"),
        DealKind.Notice when o.Note == NoticeKind.Alarm => ($"Rassurer ({N(Galaxies.ReassureCost)} cr)", "Ignorer"),
        DealKind.Notice when o.Note is NoticeKind.Defense or NoticeKind.Hunt => ("Accepter", "Refuser"),
        DealKind.Notice => ("Remercier", "Ignorer"),
        _ => ("Accepter", "Refuser"),
    };

    /// <summary>What comes of no answer, in a line.</summary>
    static string Silence(DealOffer o) => o.Kind switch
    {
        DealKind.Ultimatum => "Sans réponse, c'est la guerre.",
        DealKind.Help => "Sans réponse, sa confiance baisse : elle comptait sur toi.",
        DealKind.Notice when o.Note == NoticeKind.Alarm => $"Sans réponse, sa confiance baisse de {N(Galaxies.NoticeIgnored)}.",
        DealKind.Notice => "Sans réponse, rien ne change.",
        _ => "Sans réponse, l'offre est refusée.",
    };

    /// <summary>The card of the next message, the top bar's alert, and the rest of the queue: run with every refresh.</summary>
    void UpdateContacts()
    {
        var mail = Mail();
        var all = Pending().Count;
        // The top bar's button tells how many wait, in the accent color; the screen is where they are answered.
        if (drawerButtons.Find(d => d.Id == Drawer.Diplomacy).B is { } diplo)
        {
            var text = all > 0 ? $"{Lang.T("Diplomatie")} ({all})" : "Diplomatie";
            if (diplo.Text != text) diplo.Text = text;
            var marked = DiplomacyOpen || all > 0;
            if (marked != diploMarked)
            {
                diploMarked = marked;
                Outline(diplo, marked ? Palette.Accent : null);
            }
        }
        var show = mail.Count > 0 && !DiplomacyOpen && !DialogOpen;
        contactCard.Visible = show;
        if (!show)
        {
            contactSig = "";
            return;
        }
        var o = mail[0];
        var sig = $"{o.From}:{o.Kind}:{o.Note}:{o.Amount}:{o.Planet}:{mail.Count}:{G.Factions[Player].Credits >= Galaxies.ReassureCost}";
        if (sig != contactSig)
        {
            contactSig = sig;
            foreach (var c in contactBox.GetChildren())
            {
                contactBox.RemoveChild(c);
                c.QueueFree();
            }
            var head = Row(8);
            head.AddChild(Emblem(o.From));
            head.AddChild(Text($"Message de {NameOf(o.From)}", Palette.Accent, 13, bold: true));
            if (mail.Count > 1) head.AddChild(Text($"+{mail.Count - 1} autre{(mail.Count > 2 ? "s" : "")}", Palette.Muted, 13));
            contactBox.AddChild(head);
            var offered = Offered(o);
            contactBox.AddChild(Text(OfferTitle(offered), Palette.Text, 15, bold: true, wrap: true));
            contactBox.AddChild(Text(OfferText(offered), Palette.Muted, 13, wrap: true));
            contactBox.AddChild(Text(Silence(o), Palette.Muted, 13, wrap: true));
            var (yes, no) = AnswerWords(o);
            var buttons = Row(8);
            var accept = Small(yes, () => Answer(o.From, o.Kind, true), "", primary: true);
            accept.Disabled = o.Kind == DealKind.Notice && o.Note == NoticeKind.Alarm && G.Factions[Player].Credits < Galaxies.ReassureCost;
            buttons.AddChild(accept);
            buttons.AddChild(Small(no, () => Answer(o.From, o.Kind, false)));
            buttons.AddChild(Small("Diplomatie", () => OpenDiplomacy(o.From), "Ouvrir l'écran de ce camp"));
            contactBox.AddChild(buttons);
            contactLeft = Text("", Palette.Muted, 13);
            contactBox.AddChild(contactLeft);
            contactCard.ResetSize();
        }
        if (contactLeft is not null) contactLeft.Text = $"encore {Left(o.Remaining)}";
        // The card is as tall as its lines once wrapped at its width: made small again when it was laid out taller (before its labels wrapped).
        if (contactCard.Size.Y > contactCard.GetCombinedMinimumSize().Y + 1) contactCard.ResetSize();
        // Under the top bar, left of the planet panel, where the eye goes after a message; under the banner when one shows (it is centred and would hide the card's title).
        contactCard.Position = new Vector2(Math.Max(8 + DrawerRight, root.Size.X - GalaxyScreen.PanelW - 16 - contactCard.Size.X),
            banner.Visible ? banner.Position.Y + banner.Size.Y + 8 : 64);
    }

    /// <summary>
    /// The player offers to pay an ultimatum's demand by half instead of giving in: the AI takes it if it holds the player in regard,
    /// else the war it announced comes.
    /// </summary>
    void CounterOffer(Side from)
    {
        Talk(from, new TalkLine(Player, "Je t'offre la moitié, et nous restons en paix."));
        var result = scene.Sink.Send(new GalaxyCommand.CounterOffer(from));
        if (!result.Ok) Notify(result.Reason);
        RefreshSoon();
    }

    /// <summary>The ultimatum dialog's button for a counter-offer, off when the player cannot pay it.</summary>
    Button CounterButton(DealOffered o)
    {
        var live = G.Offers.Find(x => x.From == o.From && x.To == Player && x.Kind == o.Kind);
        var price = live is null ? 0 : Galaxies.CounterPrice(G, live);
        var b = Btn("Contre-offrir", () =>
        {
            CloseModal();
            CounterOffer(o.From);
        });
        b.Disabled = live is null || G.Factions[Player].Credits < price;
        b.TooltipText = live is null ? "" : b.Disabled ? "Crédits insuffisants"
            : $"Lui verser {Credits(price, false)} au lieu de céder : elle les prend si elle t'estime, sinon c'est la guerre";
        return b;
    }

    /// <summary>An offer as the event that announced it, what the titles and texts read.</summary>
    static DealOffered Offered(DealOffer o) => new(o.From, o.To, o.Kind, o.Amount, o.PerMinute, o.Target, o.Planet, o.Terms, o.Tech, o.Counter, o.Note);
}
