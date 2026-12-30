// What this version adds to the campaign, as the HUD shows it: proposing and answering deals
// (the diplomacy screen is GalaxyHud.DiplomacyScreen.cs), the dialogs of an offer made to the
// player and of a betrayal, the messages of diplomacy, random events and ruins, the notes they
// leave on a planet, and supply.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    static readonly Color StormNote = Palette.Hex(0x9b8cff);

    static string Minutes(double seconds) => $"{N(Math.Round(seconds / 60))} min";

    /// <summary>"7 min 05 s", "1 min" on the minute, or "45 s" under a minute.</summary>
    static string Left(double seconds)
    {
        var s = (int)Math.Ceiling(Math.Max(0, seconds));
        return s < 60 ? $"{s} s" : s % 60 == 0 ? $"{s / 60} min" : $"{s / 60} min {s % 60:00} s";
    }

    /// <summary>", hors ravitaillement" for a fleet too far from its stations; nothing otherwise.</summary>
    string Supply(Fleet f) => Galaxies.Supplied(G, f) ? "" : ", hors ravitaillement";

    double Grudge(Side rival) => G.Factions[rival].AI?.Grudges.GetValueOrDefault(Player) ?? 0;

    /// <summary>"60 crédits par minute", "500 crédits".</summary>
    static string Credits(double amount, bool perMinute) => perMinute ? $"{N(Js.Round(amount))} crédits par minute" : $"{N(Js.Round(amount))} crédits";

    /// <summary>A deal as what a refusal turns down: "l'alliance", "le tribut"...</summary>
    static string Noun(DealKind kind) => kind switch
    {
        DealKind.Truce => "la trêve",
        DealKind.Alliance => "l'alliance",
        DealKind.Trade => "l'accord commercial",
        DealKind.Tribute => "le tribut",
        DealKind.Vision => "la vision partagée",
        DealKind.JointWar => "la guerre commune",
        DealKind.Ultimatum => "l'ultimatum",
        DealKind.Help => "la demande d'aide",
        DealKind.Peace => "la paix durable",
        DealKind.Planet => "l'échange de planète",
        DealKind.Tech => "l'échange de technologie",
        DealKind.Notice => "le message",
        DealKind.Bargain => "le marché",
        DealKind.Vassal => "la vassalité",
        _ => "la demande de tribut",
    };

    /// <summary>What an offer is, as a rival makes it: "Bob propose une alliance".</summary>
    string OfferTitle(DealOffered o) => OfferTitle(o.From, o.Kind, o.Amount, o.PerMinute, o.Target, o.Planet, o.Tech, o.Note);

    string OfferTitle(Side from, DealKind kind, double amount, bool perMinute, Side? target = null, int? planet = null,
        TechId? tech = null, NoticeKind note = NoticeKind.Praise) => kind switch
    {
        DealKind.Notice => note switch
        {
            NoticeKind.Alarm => $"{NameOf(from)} s'inquiète de ta puissance",
            NoticeKind.Defense => $"{NameOf(from)} propose de défendre {(planet is int d ? PlanetName(d) : "?")} ensemble",
            NoticeKind.Hunt => $"{NameOf(from)} propose de détruire la flotte de {(target is Side hunted ? NameOf(hunted) : "?")}",
            _ => $"{NameOf(from)} salue tes victoires",
        },
        DealKind.Peace => $"{NameOf(from)} propose une paix durable",
        DealKind.Bargain => $"{NameOf(from)} propose un marché",
        DealKind.Planet when planet is int p => G.Planets[p].Owner == from
            ? $"{NameOf(from)} propose de te céder {PlanetName(p)}{For(amount)}" : $"{NameOf(from)} demande {PlanetName(p)}{For(amount, true)}",
        DealKind.Tech when tech is TechId t => G.Factions[Player].Research[t] < G.Factions[from].Research[t]
            ? $"{NameOf(from)} propose de te transmettre {Techs.Defs[t].Name}{For(amount)}" : $"{NameOf(from)} demande {Techs.Defs[t].Name}{For(amount, true)}",
        DealKind.Truce => $"{NameOf(from)} propose une trêve de {Minutes(Galaxies.TruceTime)}",
        DealKind.Alliance => $"{NameOf(from)} propose une alliance",
        DealKind.Trade => $"{NameOf(from)} propose un accord commercial",
        DealKind.Vision => $"{NameOf(from)} propose de partager la vision",
        DealKind.Tribute => $"{NameOf(from)} offre un tribut de {Credits(amount, perMinute)}",
        DealKind.JointWar => $"{NameOf(from)} propose une guerre commune contre {(target is Side t ? NameOf(t) : "?")}",
        DealKind.Ultimatum => planet is int p ? $"Ultimatum de {NameOf(from)} : cède {PlanetName(p)}" : $"Ultimatum de {NameOf(from)} : {Credits(amount, false)}",
        DealKind.Help => planet is int h ? $"{NameOf(from)} demande de l'aide pour {PlanetName(h)}" : $"{NameOf(from)} demande {Credits(amount, false)}",
        _ => $"{NameOf(from)} exige un tribut de {Credits(amount, perMinute)}",
    };

    /// <summary>" pour 500 crédits", or " contre 500 crédits" when they pay: what a planet or tech deal costs; " en cadeau" for nothing.</summary>
    static string For(double amount, bool theyPay = false) => amount <= 0 ? " en cadeau" : $" {(theyPay ? "contre" : "pour")} {Credits(amount, false)}";

    /// <summary>What accepting an offer would mean.</summary>
    string OfferText(DealOffered o) => OfferText(o.From, o.Kind, o.Amount, o.PerMinute, o.Target, o.Planet, o.Note);

    string OfferText(Side from, DealKind kind, double amount, bool perMinute, Side? target = null, int? planet = null, NoticeKind note = NoticeKind.Praise) => kind switch
    {
        DealKind.Notice when note == NoticeKind.Defense => $"{(target is Side menace ? NameOf(menace) : "Un ennemi commun")} menace {(planet is int d ? PlanetName(d) : "sa planète")} : tenez-la {Minutes(Galaxies.GoalTime)} avec la force qu'il faut. "
            + $"Atteint, sa confiance monte de {N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)} ; manqué sans ta part, elles baissent de {N(-Galaxies.GoalBlameTrust)} et de {N(-Galaxies.GoalBlameWord)}.",
        DealKind.Notice when note == NoticeKind.Hunt => $"La flotte de {(target is Side hunted ? NameOf(hunted) : "?")} vue à {(planet is int h ? PlanetName(h) : "?")} est à sa portée : détruisez-la ensemble sous {Minutes(Galaxies.GoalTime)}. "
            + $"Atteint, sa confiance monte de {N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)} ; manqué sans ta part, elles baissent de {N(-Galaxies.GoalBlameTrust)} et de {N(-Galaxies.GoalBlameWord)}.",
        DealKind.Notice when note == NoticeKind.Alarm => $"Elle te trouve trop puissant et craint la ligue qui pourrait se former contre toi. La rassurer lui coûte {Credits(Galaxies.ReassureCost, false)} : "
            + $"sa confiance monte de {N(Galaxies.ReassureTrust)}.",
        DealKind.Notice => $"Elle est en guerre contre ceux que tu viens de frapper. Un mot aimable fait monter sa confiance de {N(Galaxies.ThanksTrust)} ; l'ignorer ne coûte rien.",
        DealKind.Peace => $"Une paix sans fin : aucun combat ni flotte envoyée chez l'autre. Elle ne se rompt pas : on la dénonce, et la guerre vient {Minutes(Galaxies.NoticeTime)} après.",
        DealKind.Planet => "La planète change de mains avec ses installations ; les flottes de son ancien propriétaire en repartent.",
        DealKind.Tech => "Celle qui est en retard gagne un niveau de cette technologie.",
        DealKind.Truce => $"{Minutes(Galaxies.TruceTime)} sans aucun combat entre vous, ni sur les planètes ni en chemin, et aucune flotte envoyée chez l'autre.",
        DealKind.Alliance => "Vous partageriez la vision, ne vous battriez plus et gagneriez ensemble. La rompre serait une trahison.",
        DealKind.Trade => $"Tant que dure la paix, chacun gagnerait {N(Galaxies.TradeRate(G, from, Player))} crédits de plus par seconde.",
        DealKind.Vision => "Chacun verrait ce que voit l'autre, sans alliance. La guerre y mettrait fin.",
        DealKind.Tribute => $"Elle te paierait {Credits(amount, perMinute)} contre une trêve de {Minutes(Galaxies.TruceTime)}.",
        DealKind.JointWar => $"{Minutes(Galaxies.JointWarTime)} de guerre menée ensemble contre {(target is Side t ? NameOf(t) : "?")}. Faire la paix avec elle pendant ce temps serait une trahison.",
        DealKind.Ultimatum => planet is int p ? $"Céder {PlanetName(p)} avec ses installations, ou la guerre. Refuser, c'est la guerre."
            : $"Lui payer {Credits(amount, false)}, ou la guerre. Refuser, c'est la guerre.",
        DealKind.Help => planet is int h ? $"Promettre d'envoyer une flotte à {PlanetName(h)} sous {Left(Galaxies.HelpTime)}. Tenir sa promesse renforce sa confiance ; ne pas venir la ruine."
            : $"Lui donner {Credits(amount, false)}. Refuser la décevra.",
        _ => $"Tu lui paierais {Credits(amount, perMinute)} contre une trêve de {Minutes(Galaxies.TruceTime)}. Refuser, c'est rester en guerre.",
    };

    /// <summary>
    /// The player proposes `rival` a deal, said in the thread. An AI answers at once (a deal
    /// signed, a refusal or a counter-offer, each an event); another player in their own time.
    /// </summary>
    internal void Propose(Side rival, DealKind kind, double amount = 0, bool perMinute = false, Side? target = null, int? planet = null, TechId? tech = null)
    {
        var can = Galaxies.CanPropose(G, Player, rival, kind, amount, perMinute, target, planet, tech: tech);
        if (!can.Ok)
        {
            Notify(can.Reason);
            return;
        }
        Talk(rival, new TalkLine(Player, Proposal(rival, kind, amount, perMinute, target, planet, tech)));
        var ai = G.Factions[rival].AI is not null;
        if (ai) awaiting.Add(rival);
        var r = scene.Sink.Send(new GalaxyCommand.ProposeAccord(rival, kind, amount, perMinute, target, planet, Tech: tech));
        if (r.Ok && !ai) Notify($"Offre faite à {NameOf(rival)} : réponse sous {Left(kind == DealKind.Ultimatum ? Galaxies.UltimatumTime : Galaxies.OfferTime)}");
        diploIntent = Intent.None;
        RefreshSoon();
    }

    static Button Small(string text, Action act, string tip = "", bool primary = false)
    {
        var b = Btn(text, act, primary);
        b.CustomMinimumSize = new Vector2(0, 32);
        b.TooltipText = tip;
        return b;
    }

    /// <summary>The player answers an offer `rival` made, said in the thread.</summary>
    internal void Answer(Side rival, DealKind kind, bool yes)
    {
        var note = G.Offers.Find(o => o.From == rival && o.To == Player && o.Kind == kind)?.Note;
        Talk(rival, new TalkLine(Player, kind == DealKind.Notice ? (!yes ? "Je n'y donne pas suite." : note == NoticeKind.Alarm ? "Rassure-toi : je ne te veux aucun mal."
                : note is NoticeKind.Defense or NoticeKind.Hunt ? "D'accord : nous le ferons ensemble." : "Merci de ton message.")
            : !yes ? $"Je refuse {Noun(kind)}." : kind == DealKind.Ultimatum ? "Je cède à l'ultimatum." : $"J'accepte {Noun(kind)}."));
        var r = scene.Sink.Send(new GalaxyCommand.AnswerDeal(rival, kind, yes));
        if (yes && !r.Ok) Notify(r.Reason == "Crédits insuffisants" ? r.Reason : $"L'offre de {NameOf(rival)} n'est plus valable");
        else if (!yes && !Showing(rival)) Notify($"Offre de {NameOf(rival)} refusée");
        RefreshSoon();
    }

    void End(Side rival, DealKind kind)
    {
        scene.Sink.Send(new GalaxyCommand.EndDeal(rival, kind));
        RefreshSoon();
    }

    /// <summary>Breaking a truce or an alliance, or no longer paying for peace, asks first: each is a betrayal.</summary>
    void ConfirmBreak(Side rival, DealKind kind)
    {
        var (p, box) = Dialog();
        var who = NameOf(rival);
        var (title, text, act) = kind switch
        {
            DealKind.Alliance => ($"Rompre l'alliance avec {who} ?",
                $"Vous ne partagerez plus la vision. {Minutes(Galaxies.NoticeTime)} de trêve pour retirer vos flottes, puis la guerre. {who} refusera toute trêve "
                + $"et toute alliance pendant {Minutes(2 * Galaxies.GrudgeTime)}, et les autres factions te feront moins confiance.", "Rompre"),
            DealKind.Vassal => ($"Libérer {who} ?",
                $"Tu perds sa part de revenu et sa vision. {Minutes(Galaxies.TruceTime)} de trêve suivent, sa confiance et ta réputation montent.", "Libérer"),
            DealKind.Peace => ($"Dénoncer la paix avec {who} ?",
                $"La guerre reprendra dans {Minutes(Galaxies.NoticeTime)}. Ce n'est pas une trahison, mais ta réputation baisse un peu et {who} te fera moins confiance.",
                "Dénoncer"),
            DealKind.Tribute => ($"Cesser de payer {who} ?",
                $"C'est rompre la trêve que le tribut achète : vos flottes pourront de nouveau se battre, et {who} refusera toute trêve pendant {Minutes(Galaxies.GrudgeTime)}.",
                "Cesser de payer"),
            _ => ($"Rompre la trêve avec {who} ?",
                $"Vos flottes pourront de nouveau se battre, sur les planètes comme en chemin. {who} refusera alors toute trêve pendant {Minutes(Galaxies.GrudgeTime)}.", "Rompre"),
        };
        box.AddChild(Heading(title, rival, 22));
        box.AddChild(HudKit.Para(text));
        box.AddChild(Actions(Btn("Annuler", CloseModal), Btn(act, () =>
        {
            CloseModal();
            End(rival, kind);
        }, primary: true)));
        OpenModal(p);
    }

    /// <summary>A rival offers the player a deal: answer now, or later from the diplomacy screen. An ultimatum waits for its answer.</summary>
    void ShowOffer(DealOffered o)
    {
        if (o.Terms is { } terms)
        {
            ShowBargain(o.From, terms);
            return;
        }
        var (p, box) = Dialog();
        var ultimatum = o.Kind == DealKind.Ultimatum;
        box.AddChild(Heading(OfferTitle(o), o.From, 22));
        box.AddChild(HudKit.Para(OfferText(o)));
        box.AddChild(HudKit.Para(ultimatum ? $"Tu as {Left(Galaxies.UltimatumTime)} pour répondre."
            : $"L'offre tient {Left(Galaxies.OfferTime)} ; l'écran Diplomatie ({Bindings.Label(Bindings.Diplomacy)}) la garde jusque-là.", Palette.Muted));
        var buttons = new List<Button>
        {
            Btn(ultimatum ? "Céder" : "Accepter", () =>
            {
                CloseModal();
                Answer(o.From, o.Kind, true);
            }, primary: true),
            Btn(ultimatum ? "Refuser : la guerre" : "Refuser", () =>
            {
                CloseModal();
                Answer(o.From, o.Kind, false);
            }),
        };
        if (ultimatum) buttons.Add(CounterButton(o));
        buttons.Add(Btn("Diplomatie", () =>
        {
            CloseModal();
            OpenDiplomacy(o.From);
        }));
        box.AddChild(Actions([.. buttons]));
        OpenModal(p, stays: ultimatum);
    }

    string PlanetName(int id) => G.Planets[id].Name;

    /// <summary>Who receives in a planet or tech deal, "toi" for the player, and what was paid, for its notice.</summary>
    string Taker(Concluded c) => c.To == Player ? "toi" : NameOf(c.To);

    static string Paid(Concluded c) => Paid(c.Amount);

    static string Paid(double amount) => amount > 0 ? $" pour {Credits(amount, false)}" : ", en cadeau";

    string Holder(Side? f) => f is Side o ? NameOf(o) : "neutre";

    /// <summary>Whether the diplomacy screen shows its dialogue with `rival`: what it says needs no message besides.</summary>
    bool Showing(Side rival) => DiplomacyOpen && diploTab == DiploTab.Talk && diploSide == rival;

    /// <summary>Messages for truces, random events and ruins; the rest is OnEvent's. Diplomacy goes to the thread too.</summary>
    void OnDepthEvent(GalaxyEvent ev)
    {
        var player = Player;
        Converse(ev);
        switch (ev)
        {
            case DealOffered o when o.To == player && Showing(o.From):
                Sfx.Play(Sound.Alert);
                break;
            case DealOffered { Counter: true } o when o.To == player:
                Notify($"{NameOf(o.From)} te fait une contre-offre (Diplomatie, {Bindings.Label(Bindings.Diplomacy)})");
                break;
            case DealOffered o when o.To == player && o.Kind != DealKind.Ultimatum && G.Factions.TryGetValue(o.From, out var writer) && writer.AI is not null:
                // An AI's message waits in the card, one at a time, and in the thread; the top bar's button counts it.
                Sfx.Play(Sound.Alert);
                Log(o.Kind == DealKind.Bargain ? TreatyTitle(o.From) : OfferTitle(o), [], null);
                break;
            case DealOffered o when o.To == player:
                Sfx.Play(Sound.Alert);
                Notify(OfferTitle(o));
                if (!DialogOpen && !(DiplomacyOpen && o.Kind == DealKind.Bargain)) ShowOffer(o);
                else toasts.Add(OfferTitle(o), () => OpenDiplomacy(o.From), Palette.Danger, null, 8000);
                break;
            case BargainClosed b when b.From != player && b.To != player || b.From == player && b.Withdrawn || Showing(b.From == player ? b.To : b.From):
                break;
            case BargainClosed b:
                Notify(Closed(b));
                break;
            case DiploNews n when n.A == player:
                OnNews(n);
                break;
            case DealRefused r when r.From == player && Showing(r.To):
                break;
            case DealRefused r when r.From == player && r.Kind == DealKind.Ultimatum:
                Notify(r.Reason.Length > 0 ? $"{NameOf(r.To)} défie ton ultimatum : « {r.Reason}. »" : $"{NameOf(r.To)} défie ton ultimatum");
                break;
            case DealRefused r when r.From == player:
                Notify(r.Reason.Length > 0 ? $"{NameOf(r.To)} refuse {Noun(r.Kind)} : « {r.Reason}. »" : $"{NameOf(r.To)} refuse {Noun(r.Kind)}");
                break;
            case UltimatumEnded u when u.To == player:
                Notify(u.Accepted ? $"Tu as cédé à l'ultimatum de {NameOf(u.From)}" : $"Ultimatum de {NameOf(u.From)} rejeté : c'est la guerre");
                if (!u.Accepted) Sfx.Play(Sound.Alert);
                break;
            case UltimatumEnded u when u.From == player:
                Notify(u.Accepted ? $"{NameOf(u.To)} cède à ton ultimatum" : $"{NameOf(u.To)} rejette ton ultimatum : c'est la guerre");
                break;
            case PlanetCeded c:
                Notify(c.To == player ? $"{PlanetName(c.PlanetId)} t'est cédée par {NameOf(c.From)}"
                    : c.From == player ? $"{PlanetName(c.PlanetId)} cédée à {NameOf(c.To)}" : $"{NameOf(c.From)} cède {PlanetName(c.PlanetId)} à {NameOf(c.To)}", c.PlanetId);
                break;
            case HelpAnswered h when h.Helper == player:
                Notify(h.PlanetId < 0 ? $"Aide envoyée à {NameOf(h.Asker)}" : h.Kept ? $"Promesse tenue : {NameOf(h.Asker)} t'en sait gré" : $"Promesse non tenue : {NameOf(h.Asker)} t'en veut");
                break;
            case AiSaid s when s.To == player:
            {
                // Who speaks, and its words under it, each translated whole. A warning, a threat or a
                // call for help is worth a look: the button opens the screen on who said it.
                var (who, words) = (NameOf(s.From), RemarkText(s.From, s.What));
                var urgent = s.What is Remark.Warning or Remark.Threat or Remark.AskHelp or Remark.Coalition;
                if (!Showing(s.From)) toasts.Add(who, urgent ? () => OpenDiplomacy(s.From) : null, Palette.Accent, [words], life: 6000);
                Log(who, [words], null);
                break;
            }
            case PactSigned s when s.A == player || s.B == player:
            {
                var partner = s.A == player ? s.B : s.A;
                Notify(s.Kind switch
                {
                    DealKind.Vassal => s.A == player ? $"{NameOf(partner)} devient ton vassal" : $"Tu deviens vassal de {NameOf(partner)}",
                    DealKind.Alliance => $"Alliance signée avec {NameOf(partner)} : vision partagée, aucun combat, victoire commune",
                    DealKind.Vision => $"Vision partagée avec {NameOf(partner)}",
                    DealKind.JointWar => $"Guerre commune avec {NameOf(partner)} contre {(s.Target is Side aim ? NameOf(aim) : "?")}",
                    _ => $"Accord commercial avec {NameOf(partner)} : +{N(Galaxies.TradeRate(G, s.A, s.B))}/s chacun",
                });
                Sfx.Play(Sound.Built);
                break;
            }
            case PactSigned s when s.Kind == DealKind.JointWar && s.Target == player:
                Notify($"{NameOf(s.A)} et {NameOf(s.B)} se liguent contre toi !");
                Sfx.Play(Sound.Alert);
                break;
            case PactSigned s:
                Notify(s.Kind switch
                {
                    DealKind.Vassal => $"{NameOf(s.B)} devient vassal de {NameOf(s.A)}",
                    DealKind.Alliance => $"Alliance entre {NameOf(s.A)} et {NameOf(s.B)}",
                    DealKind.JointWar => $"{NameOf(s.A)} et {NameOf(s.B)} font la guerre ensemble à {(s.Target is Side aim ? NameOf(aim) : "?")}",
                    _ => $"Accord entre {NameOf(s.A)} et {NameOf(s.B)}",
                });
                break;
            case PactEnded e when e.A == player || e.B == player:
            {
                var who = NameOf(e.A == player ? e.B : e.A);
                Notify(e.Kind switch
                {
                    DealKind.Alliance when e.By == player => $"Alliance rompue avec {who} : {Minutes(Galaxies.NoticeTime)} de trêve pour retirer vos flottes",
                    DealKind.Alliance => $"{who} rompt votre alliance : {Minutes(Galaxies.NoticeTime)} de trêve, puis la guerre",
                    DealKind.Vision when e.By == player => $"Tu cesses de partager la vision avec {who}",
                    DealKind.Vision when e.By is null => $"Fin de la vision partagée avec {who}",
                    DealKind.Vision => $"{who} cesse de partager la vision",
                    DealKind.JointWar when e.By is null => $"Fin de la guerre commune avec {who}",
                    DealKind.JointWar when e.By == player => $"Tu quittes la guerre commune avec {who}",
                    DealKind.JointWar => $"{who} trahit votre guerre commune",
                    _ when e.By == player => $"Commerce arrêté avec {who}",
                    _ when e.By is null => $"Fin du commerce avec {who} : la paix est rompue",
                    _ => $"{who} arrête le commerce",
                });
                Sfx.Play(Sound.Alert);
                break;
            }
            case PactEnded e when e.Kind is DealKind.Alliance or DealKind.JointWar:
                Notify(e.Kind == DealKind.Alliance ? $"Fin de l'alliance entre {NameOf(e.A)} et {NameOf(e.B)}" : $"Fin de la guerre commune entre {NameOf(e.A)} et {NameOf(e.B)}");
                break;
            case TributeSigned tb when tb.Payer == player:
                Notify($"Tribut versé à {NameOf(tb.Payee)} : {Credits(tb.Amount, tb.PerMinute)}");
                break;
            case TributeSigned tb when tb.Payee == player:
                Notify($"Tribut de {NameOf(tb.Payer)} : {Credits(tb.Amount, tb.PerMinute)}, contre la paix");
                Sfx.Play(Sound.Built);
                break;
            case TributeSigned tb:
                Notify($"{NameOf(tb.Payer)} paie un tribut à {NameOf(tb.Payee)}");
                break;
            case TributeEnded tb when tb.Payer == player || tb.Payee == player:
            {
                var who = NameOf(tb.Payer == player ? tb.Payee : tb.Payer);
                Notify(tb.By is null ? $"Fin du tribut avec {who}"
                    : tb.By == tb.Payee ? tb.Payee == player ? $"Tribut de {who} levé" : $"{who} lève le tribut"
                    : tb.Payer == player ? $"Tribut à {who} cessé : la trêve est rompue" : $"{who} cesse de payer : la trêve est rompue");
                break;
            }
            case TruceSigned s:
                Notify(s.A == player || s.B == player
                    ? $"Trêve signée avec {NameOf(s.A == player ? s.B : s.A)} : {Minutes(Galaxies.TruceTime)} sans combat"
                    : $"Trêve entre {NameOf(s.A)} et {NameOf(s.B)}");
                break;
            case TruceEnded e when e.A == player || e.B == player:
                var other = e.A == player ? e.B : e.A;
                Notify(e.BrokenBy == player
                    ? $"Trêve rompue avec {NameOf(other)} : plus de trêve avec elle avant {Minutes(Galaxies.GrudgeTime)}"
                    : e.BrokenBy is not null ? $"{NameOf(other)} rompt la trêve !"
                    : $"Fin de la trêve avec {NameOf(other)}");
                Sfx.Play(Sound.Alert);
                break;
            case TruceEnded e:
                Notify($"Fin de la trêve entre {NameOf(e.A)} et {NameOf(e.B)}");
                break;
            case ControlChanged c when Galaxies.Teammates(G, c.Side, player):
                Notify(c.Holds ? $"Tu contrôles la galaxie : garde {Galaxies.ControlPlanets(G)} planètes pendant {Minutes(Galaxies.ControlTime)} et tu gagnes la campagne"
                    : "Tu ne contrôles plus la galaxie : le décompte s'arrête");
                Sfx.Play(c.Holds ? Sound.Built : Sound.Alert);
                break;
            case ControlChanged c:
                Notify(c.Holds ? $"{NameOf(c.Side)} contrôle la galaxie : reprends-lui des planètes avant {Minutes(Galaxies.ControlTime)}, ou la campagne est perdue !"
                    : $"{NameOf(c.Side)} ne contrôle plus la galaxie : le décompte s'arrête");
                if (c.Holds) Sfx.Play(Sound.Alert);
                break;
            case PeaceOver:
                Notify("Fin de la paix de départ : les grands camps peuvent s'attaquer");
                Sfx.Play(Sound.Alert);
                break;
            case Concluded { Kind: DealKind.Peace } c:
                Notify(c.From == player || c.To == player
                    ? $"Paix durable avec {NameOf(c.From == player ? c.To : c.From)} : sans fin, elle ne se rompt qu'avec un préavis de {Minutes(Galaxies.NoticeTime)}"
                    : $"Paix durable entre {NameOf(c.From)} et {NameOf(c.To)}");
                break;
            case Concluded { Kind: DealKind.Planet } c:
                Notify($"{(c.From == player ? "Tu cèdes" : $"{NameOf(c.From)} cède")} {PlanetName(c.Extra)} à {Taker(c)}{Paid(c)}", c.Extra);
                break;
            case Concluded { Kind: DealKind.Bargain } c when c.From == player || c.To == player:
                Notify(Bargained(c.From, c.To, c.Amount, c.Extra));
                break;
            case Concluded { Kind: DealKind.Tech } c:
                Notify($"{(c.From == player ? "Tu partages" : $"{NameOf(c.From)} partage")} {Techs.Defs[(TechId)c.Extra].Name} avec {Taker(c)}{Paid(c)}");
                break;
            case PeaceDenounced d when d.By == player || d.Other == player:
                Notify(d.By == player
                    ? $"Paix dénoncée avec {NameOf(d.Other)} : la guerre dans {Minutes(Galaxies.NoticeTime)}"
                    : $"{NameOf(d.By)} dénonce votre paix : la guerre dans {Minutes(Galaxies.NoticeTime)} !");
                Sfx.Play(Sound.Alert);
                break;
            case PeaceDenounced d:
                Notify($"{NameOf(d.By)} dénonce sa paix avec {NameOf(d.Other)}");
                break;
            case CourtshipBegun b when b.Side == player:
                Notify($"Négociation avec les indépendants de {PlanetName(b.PlanetId)} : {Minutes(Galaxies.CourtTime)}", b.PlanetId);
                break;
            case CourtshipBegun b when Galaxies.Known(G, player, G.Planets[b.PlanetId]):
                Notify($"{NameOf(b.Side)} négocie avec les indépendants de {PlanetName(b.PlanetId)}", b.PlanetId);
                break;
            case Joined j when j.Side == player:
                Notify($"{PlanetName(j.PlanetId)} te rejoint, garnison comprise", j.PlanetId);
                Sfx.Play(Sound.Built);
                break;
            case Joined j when Galaxies.Known(G, player, G.Planets[j.PlanetId]):
                Notify($"{PlanetName(j.PlanetId)} rejoint {NameOf(j.Side)}", j.PlanetId);
                break;
            case IncidentStarted i:
                OnIncident(i);
                break;
            case IncidentEnded i:
                OnIncidentEnd(i);
                break;
            case FleetHeld h:
                OnFleetHeld(h);
                break;
        }
    }

    /// <summary>The clocks of the fleets a raid holds at the planet shown, by fleet.</summary>
    readonly List<(int Fleet, Label Clock)> heldLines = [];

    /// <summary>The fleets a raid band holds at the planet: what they are, whose, and how long there is to beat the band before it takes them away.</summary>
    void RenderHeld(Planet p)
    {
        foreach (var f in Galaxies.HeldAt(G, p.Id).Where(x => Galaxies.FleetVisible(G, Player, x)))
        {
            body.AddChild(H3(f.Side == Player ? "Ta flotte, captive" : $"Flotte {NameOf(f.Side)}, captive"));
            body.AddChild(Text($"{DescribeShips(f.Ships, f.Heroes)}{Condition(f)}", wrap: true));
            var clock = Text("", Palette.Danger, wrap: true);
            body.AddChild(clock);
            heldLines.Add((f.Id, clock));
            body.AddChild(Text("Les raideurs la gardent sur la planète : elle sera libre si leur bande est battue ici, sinon ils l'emmènent avec leur butin.", Palette.Muted, wrap: true));
        }
    }

    void UpdateHeld()
    {
        foreach (var (id, clock) in heldLines)
        {
            if (!IsInstanceValid(clock)) continue;
            clock.Text = G.Fleets.TryGetValue(id, out var f) && f.HeldUntil is double until ? $"Emmenée dans {Left(until - G.Time)}" : "";
        }
    }

    /// <summary>
    /// A raid band captures a fleet, loses it or carries it off: an alert for the player's own, with what to do about it, a line
    /// for a planet it sees. The camps of the AIs make no noise.
    /// </summary>
    void OnFleetHeld(FleetHeld h)
    {
        var (name, mine, n) = (PlanetName(h.PlanetId), h.Side == Player, h.Count);
        switch (h.Fate)
        {
            case HeldFate.Captured when mine:
                Alert(n == 1
                    ? $"Ta flotte (1 vaisseau) est capturée à {name} : bats les raideurs avant {Minutes(Galaxies.CaptiveHold)} pour la reprendre"
                    : $"Ta flotte ({n} vaisseaux) est capturée à {name} : bats les raideurs avant {Minutes(Galaxies.CaptiveHold)} pour la reprendre", h.PlanetId);
                break;
            case HeldFate.Captured when Galaxies.Known(G, Player, G.Planets[h.PlanetId]):
                Notify($"Une bande errante capture la flotte de {NameOf(h.Side)} à {name}", h.PlanetId);
                break;
            case HeldFate.Freed when mine:
                Notify(n == 1 ? $"Flotte reprise à {name} : 1 vaisseau libéré" : $"Flotte reprise à {name} : {n} vaisseaux libérés", h.PlanetId);
                Sfx.Play(Sound.Built);
                break;
            case HeldFate.Freed when Galaxies.Known(G, Player, G.Planets[h.PlanetId]):
                Notify($"La flotte de {NameOf(h.Side)} est libérée à {name}", h.PlanetId);
                break;
            case HeldFate.CarriedOff when mine:
                Notify(n == 1 ? $"Ta flotte (1 vaisseau) a été emmenée de {name} par les raideurs" : $"Ta flotte ({n} vaisseaux) a été emmenée de {name} par les raideurs", h.PlanetId);
                Sfx.Play(Sound.Alert);
                break;
            case HeldFate.CarriedOff when Galaxies.Known(G, Player, G.Planets[h.PlanetId]):
                Notify($"Les raideurs emmènent la flotte de {NameOf(h.Side)} de {name}", h.PlanetId);
                break;
        }
    }

    void OnIncident(IncidentStarted i)
    {
        switch (i.Kind)
        {
            case IncidentKind.Derelict:
                Notify($"Une flotte abandonnée dérive à {PlanetName(i.Planet)} : à la première flotte qui s'y arrête", i.Planet);
                break;
            case IncidentKind.WarBand when i.Side == Player:
                Alert(RaidAlert(i.Other), i.Other);
                break;
            case IncidentKind.WarBand when Galaxies.Known(G, Player, G.Planets[i.Other]):
                Notify($"Une bande errante menace {PlanetName(i.Other)} ({Holder(i.Side)})", i.Other);
                break;
            case IncidentKind.Caravan:
                Notify($"Une caravane nomade quitte {PlanetName(i.Planet)} pour {PlanetName(i.Other)} : sans armes, elle rapporte sa valeur à qui la coule", i.Planet);
                break;
            case IncidentKind.Mercenaries when i.Side == Player:
                Alert($"Des mercenaires campent à {PlanetName(i.Planet)} : engage-les avant qu'ils ne repartent ({Minutes(Galaxies.MercenaryTime)})", i.Planet);
                break;
            case IncidentKind.Mercenaries:
                Notify($"Des mercenaires campent à {PlanetName(i.Planet)} ({Holder(i.Side)})", i.Planet);
                break;
            case IncidentKind.IonStorm:
                Notify($"Tempête ionique à {PlanetName(i.Planet)} : aucune flotte n'y entre ni n'en sort pendant " + Minutes(Galaxies.StormTime), i.Planet);
                break;
            case IncidentKind.TradeBoom:
                Notify($"Essor commercial à {PlanetName(i.Planet)}{(i.Side == Player ? "" : $" ({Holder(i.Side)})")} : revenu doublé pendant "
                    + Minutes(Galaxies.BoomTime), i.Planet);
                break;
        }
    }

    /// <summary>
    /// The alert of a raid aimed at the player's planet: what is at stake, in a line (the credits it may take, its
    /// production, a fleet of the player's docked there), and when it strikes.
    /// </summary>
    string RaidAlert(int target)
    {
        var stake = Galaxies.RaidStake(G, G.Planets[target]);
        var fleet = Galaxies.FleetsAt(G, target, Player).Count > 0;
        var taken = fleet && Galaxies.RaidWouldCapture(G, G.Planets[target]);
        var name = PlanetName(target);
        var seconds = N(Galaxies.WarBandWarning);
        return (stake > 0, fleet, taken) switch
        {
            (true, true, true) => $"Raid sur {name} dans {seconds} s : {N(stake)} cr et la production en jeu, ta flotte isolée sera capturée",
            (false, true, true) => $"Raid sur {name} dans {seconds} s : la production en jeu, ta flotte isolée sera capturée",
            (true, true, _) => $"Raid sur {name} dans {seconds} s : {N(stake)} cr, la production et ta flotte en jeu",
            (true, false, _) => $"Raid sur {name} dans {seconds} s : {N(stake)} cr et la production en jeu",
            (false, true, _) => $"Raid sur {name} dans {seconds} s : la production et ta flotte en jeu",
            _ => $"Raid sur {name} dans {seconds} s : la production en jeu",
        };
    }

    void OnIncidentEnd(IncidentEnded i)
    {
        var mine = i.Side == Player;
        switch (i.Kind)
        {
            case IncidentKind.Derelict when i.Side is Side by:
                Notify(mine ? $"Flotte abandonnée récupérée à {PlanetName(i.Planet)}" : $"{NameOf(by)} récupère la flotte abandonnée de {PlanetName(i.Planet)}", i.Planet);
                if (mine) Sfx.Play(Sound.Built);
                break;
            case IncidentKind.Derelict:
                Notify($"La flotte abandonnée de {PlanetName(i.Planet)} s'éloigne", i.Planet);
                break;
            case IncidentKind.WarBand when i.Repelled:
                if (!mine) break;
                Notify($"Raid repoussé à {PlanetName(i.Planet)} : {N(i.Credits)} cr repris sur les raideurs", i.Planet);
                Sfx.Play(Sound.Built);
                break;
            case IncidentKind.WarBand when mine:
                Notify(i.Credits > 0
                    ? $"{PlanetName(i.Planet)} pillée : {N(i.Credits)} cr perdus, production réduite de moitié pendant {Minutes(Galaxies.DisturbTime)}"
                    : $"{PlanetName(i.Planet)} pillée : production réduite de moitié pendant {Minutes(Galaxies.DisturbTime)}", i.Planet);
                Sfx.Play(Sound.Alert);
                break;
            case IncidentKind.WarBand when Galaxies.Known(G, Player, G.Planets[i.Planet]):
                Notify($"Une bande errante pille {PlanetName(i.Planet)} ({Holder(i.Side)})", i.Planet);
                break;
            case IncidentKind.Disturbed when G.Planets[i.Planet].Owner == Player:
                Notify($"La production de {PlanetName(i.Planet)} reprend", i.Planet);
                break;
            case IncidentKind.Caravan:
                Notify($"La caravane nomade de {PlanetName(i.Planet)} vers {PlanetName(i.Other)} n'est plus en route", i.Planet);
                break;
            case IncidentKind.Mercenaries when i.Side is Side by:
                Notify(mine ? $"Mercenaires engagés à {PlanetName(i.Planet)}" : $"{NameOf(by)} engage les mercenaires de {PlanetName(i.Planet)}", i.Planet);
                if (mine) Sfx.Play(Sound.Built);
                break;
            case IncidentKind.Mercenaries:
                Notify($"Les mercenaires de {PlanetName(i.Planet)} repartent", i.Planet);
                break;
            case IncidentKind.IonStorm:
                Notify($"La tempête ionique de {PlanetName(i.Planet)} se dissipe", i.Planet);
                break;
            case IncidentKind.TradeBoom when G.Planets[i.Planet].Owner == Player:
                Notify($"L'essor commercial de {PlanetName(i.Planet)} retombe", i.Planet);
                break;
        }
    }

    /// <summary>What goes on at a planet beyond its special: random events there, a truce with its owner.</summary>
    List<(string Title, string Text, Color Color)> DepthNotes(Planet p)
    {
        var g = G;
        var notes = new List<(string, string, Color)>();
        foreach (var i in g.Ongoing)
        {
            switch (i.Kind)
            {
                case IncidentKind.Derelict when i.Planet == p.Id:
                    notes.Add(("Flotte abandonnée", $"{DescribeShips(i.Ships)}, abîmés : à la première flotte qui s'arrête ici.", Palette.Accent));
                    break;
                case IncidentKind.WarBand when i.Planet == p.Id:
                    notes.Add(("Bande errante", Sim.Battle.CountShips(i.Ships) > 0
                        ? (g.Nomads != NomadLevel.Off ? $"Elle sort de l'ombre sur la voie vers {PlanetName(i.Other)}. Elle pille et capture les flottes isolées."
                            : $"Elle sort de l'ombre sur la voie vers {PlanetName(i.Other)}. Elle pille, ne prend rien.")
                        : g.Nomads != NomadLevel.Off ? $"Elle se rassemble ici et frappera {PlanetName(i.Other)}. Elle pille et capture les flottes isolées."
                        : $"Elle se rassemble ici et frappera {PlanetName(i.Other)}. Elle pille, ne prend rien.", Palette.Of(Faction.Errant)));
                    break;
                case IncidentKind.WarBand when i.Other == p.Id:
                    notes.Add(("Bande errante en approche", Sim.Battle.CountShips(i.Ships) > 0 ? $"Elle arrive par la voie de {PlanetName(i.Planet)} : sans défense, la planète sera pillée."
                        : $"Elle se rassemble à {PlanetName(i.Planet)} : sans défense, la planète sera pillée.", Palette.Danger));
                    if (Galaxies.RaidWouldCapture(g, p) && p.Owner == Player)
                    {
                        notes.Add(("Flotte isolée", "Sans station ni plateforme, la flotte posée ici serait capturée, non combattue : renforce-la, ou replie-la.", Palette.Danger));
                    }
                    break;
                case IncidentKind.Caravan when i.Planet == p.Id || i.Other == p.Id:
                    notes.Add(("Caravane nomade", $"En route de {PlanetName(i.Planet)} à {PlanetName(i.Other)}, sans armes : qui la coule touche la prime de ses vaisseaux.", Palette.Of(Faction.Errant)));
                    break;
                case IncidentKind.Mercenaries when i.Planet == p.Id:
                    notes.Add(("Mercenaires", $"{DescribeShips(i.Ships)} campent ici, à louer à qui tient la planète pendant encore {Left(i.Remaining)}.", Palette.Accent));
                    break;
                case IncidentKind.IonStorm when i.Planet == p.Id:
                    notes.Add(("Tempête ionique", $"Aucune flotte n'y entre ni n'en sort encore {Left(i.Remaining)} : les routes la contournent.", StormNote));
                    break;
                case IncidentKind.TradeBoom when i.Planet == p.Id:
                    notes.Add(("Essor commercial", "Revenu de la planète doublé.", Palette.Accent));
                    break;
                case IncidentKind.Disturbed when i.Planet == p.Id:
                    notes.Add(("Planète pillée", $"Revenu réduit de moitié encore {Left(i.Remaining)} ; aucun raid ne la vise d'ici là.", Palette.Danger));
                    break;
            }
        }
        if (g.Goals.Find(x => x.Planet == p.Id && (x.A == Player || x.B == Player)) is { } goal)
        {
            var with = NameOf(goal.A == Player ? goal.B : goal.A);
            notes.Add(("Objectif commun", goal.Kind switch
            {
                AimKind.Defend => $"À défendre avec {with} : l'écran Diplomatie dit où il en est.",
                AimKind.Destroy => $"La flotte de {(goal.Foe is Side f ? NameOf(f) : "?")} à détruire avec {with} y a été vue : l'écran Diplomatie dit où il en est.",
                _ => $"À prendre avec {with} : l'écran Diplomatie dit où il en est.",
            }, Palette.Accent));
        }
        if (p.Owner is Side o && o != Player && Galaxies.AtPeace(g, Player, o))
        {
            notes.Add(("Trêve", $"Avec {NameOf(o)} : ni combat ici, ni flotte envoyée ; tes flottes y passent.", Palette.Ok));
        }
        if (p.Owner is Side ally && ally != Player && Galaxies.Allied(g, Player, ally))
        {
            notes.Add(("Alliée", $"Avec {NameOf(ally)} : vision partagée, aucun combat ; tes flottes y vont.", Palette.Ok));
        }
        return notes;
    }

    /// <summary>What the planet panel shows of DepthNotes and specials, so that it is rebuilt when they change.</summary>
    string DepthSignature(Planet p) => $"{p.Special}:{string.Join(",", DepthNotes(p).Select(n => n.Title))}";
}
