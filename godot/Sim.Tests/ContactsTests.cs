// The diplomacy of acts, requests, threats, goals and contacts (GalaxyActs.cs, GalaxyContacts.cs,
// GalaxyGoals.cs): what an AI remembers of a player, a support asked and a favour owed, a threat
// kept or left to lapse, a counter-offer to an ultimatum, an AI's notices, a goal two allies set
// themselves; and that all of it reaches the replica, the save and the wire safely.
using System.Text.Json.Nodes;
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class ContactsTests(ITestOutputHelper output)
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    /// <summary>Three factions, the Kla'ed player and two AIs, without Errants nor random events.</summary>
    static Galaxy Three(Difficulty nairan = Difficulty.Normal)
    {
        var g = CreateGalaxy(
            [new Slot(Klaed, Faction.Klaed), new Slot(Nairan, Faction.Nairan, 0, nairan), new Slot(Nautolan, Faction.Nautolan, 0, Difficulty.Normal)],
            5, GalaxyGen.GenerateLayout(5, 3, MapSize.Small), errants: false, incidents: false);
        g.Player = Klaed;
        return g;
    }

    static int Capital(Galaxy g, Side side) => g.Planets.First(p => p.Owner == side).Id;

    static void Arm(Galaxy g, Side side, int battlecruisers) => AddShipsAt(g, side, Capital(g, side), new ShipCounts { [ShipClass.Battlecruiser] = battlecruisers });

    static void Trust(Galaxy g, Side ai, Side other, double trust) => g.Factions[ai].AI!.Trust[other] = trust;

    static void Truce(Galaxy g, Side a, Side b) => g.Truces.Add(new Truce { A = a, B = b, Remaining = TruceTime });

    static void Ally(Galaxy g, Side a, Side b) => g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = a, B = b });

    /// <summary>Lets `seconds` pass with every peace renewed as it wears out (a truce lasts TruceTime), the galaxy still running at the end.</summary>
    static void Wait(Galaxy g, double seconds)
    {
        for (var done = 0.0; done < seconds; done += 50)
        {
            foreach (var t in g.Truces) t.Remaining = TruceTime;
            RunGalaxy(g, Math.Min(50, seconds - done));
        }
        Assert.Null(g.Winner);
    }

    static GalaxyAIState Ai(Galaxy g, Side side) => g.Factions[side].AI!;

    static Act? Kept(Galaxy g, Side ai, Side other, ActKind kind) => ActFor(Ai(g, ai), other, kind);

    /// <summary>A neutral planet next to `a`'s capital given to `b`: the two face each other; its id.</summary>
    static int Border(Galaxy g, Side a, Side b)
    {
        var p = g.Planets.First(p => p.Owner is null && Neighbours(g, Capital(g, a)).Contains(p.Id));
        p.Owner = b;
        return p.Id;
    }

    static Galaxy Replica(Galaxy g, Side viewer, out Galaxy replica)
    {
        replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) GalaxySnapshot.Write(g, viewer, w, g.Events.ToList(), null, default);
        ms.Position = 0;
        GalaxySnapshot.Read(new BinaryReader(ms), replica);
        return replica;
    }

    // ---- Acts.

    [Fact]
    public void A_betrayal_leaves_an_act_that_lasts_longest_and_fades_then_goes()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Assert.True(BreakTruce(g, Klaed, Nairan).Ok);
        var betrayal = Kept(g, Nairan, Klaed, ActKind.TruceBroken)!;
        Assert.Equal(-40, betrayal.Weight, 3);
        Expect.GreaterOrEqual(betrayal.Span, 1800);
        Assert.Equal(-40, betrayal.Now, 3);
        RunGalaxy(g, 100);
        Expect.Less(Math.Abs(betrayal.Now), 40 - 1);
        Expect.Greater(Math.Abs(betrayal.Now), 20);
        // Forgotten, it is gone, and the player's line with it.
        betrayal.Remaining = 1;
        RunGalaxy(g, 2);
        Assert.Null(Kept(g, Nairan, Klaed, ActKind.TruceBroken));
        Assert.False(Ai(g, Nairan).Acts.ContainsKey(Klaed));
        // A lesser wrong is kept shorter than a betrayal.
        var h = Three();
        Truce(h, Klaed, Nairan);
        h.Factions[Klaed].Credits = 5000;
        Assert.True(ProposeDeal(h, Klaed, Nairan, DealKind.Tribute, 400).Ok);
        Expect.Less(Kept(h, Nairan, Klaed, ActKind.Gift)!.Span, betrayal.Span);
        Wait(h, Kept(h, Nairan, Klaed, ActKind.Gift)!.Span + 1);
        Assert.Null(Kept(h, Nairan, Klaed, ActKind.Gift));
    }

    [Fact]
    public void Acts_of_a_kind_merge_in_one_line_and_a_player_s_list_stays_bounded()
    {
        var g = Three();
        for (var i = 0; i < 2; i++)
        {
            Truce(g, Klaed, Nairan);
            BreakTruce(g, Klaed, Nairan);
        }
        var line = Assert.Single(Ai(g, Nairan).Acts[Klaed]);
        Assert.Equal(ActKind.TruceBroken, line.Kind);
        Assert.Equal(-80, line.Weight, 1);
        Assert.Equal(line.Span, line.Remaining, 3);
        // Many kinds of wrongs and favours: no more than MaxActs lines, the lightest going first.
        var list = Ai(g, Nairan).Acts[Klaed];
        var save = JsonNode.Parse(GalaxySave.Serialize(g))!;
        var acts = save["factions"]!.AsArray().First(f => f!["id"]!.GetValue<int>() == Nairan.Id)!["ai"]!["acts"]!;
        Assert.NotNull(acts);
        Assert.Equal(list.Count, acts[Klaed.Id.ToString()]!.AsArray().Count);
    }

    [Fact]
    public void An_AI_keeps_no_acts_of_another_AI_and_a_game_between_AIs_is_what_it_was()
    {
        var g = Three();
        Truce(g, Nairan, Nautolan);
        Assert.True(BreakTruce(g, Nairan, Nautolan).Ok);
        Expect.Less(TrustOf(g, Nautolan, Nairan), -30);
        Assert.Empty(Ai(g, Nautolan).Acts);
        Assert.Empty(Ai(g, Nairan).Acts);
    }

    [Fact]
    public void The_slow_gain_of_peace_is_no_act_and_a_gift_to_a_player_s_AI_is()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        RunGalaxy(g, 120);
        Expect.Greater(TrustOf(g, Nairan, Klaed), 3);
        Assert.Empty(Ai(g, Nairan).Acts);
        g.Factions[Klaed].Credits = 5000;
        Assert.True(ProposeDeal(g, Klaed, Nairan, DealKind.Tribute, 400).Ok);
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.Gift));
    }

    [Fact]
    public void The_reason_of_a_mood_cites_the_heaviest_act_that_pushes_that_way()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        BreakTruce(g, Klaed, Nairan);
        var (mood, _, _) = GalaxyAi.Attitude(g, Nairan, Klaed);
        Assert.Equal(Mood.Hostile, mood);
        Assert.Equal(ActKind.TruceBroken, GalaxyAi.Heaviest(g, Nairan, Klaed, mood)!.Kind);
        // A good deed does not explain a bad mood.
        Ai(g, Nairan).Acts[Klaed].Add(new Act { Kind = ActKind.Gift, Weight = 12, Span = 600, Remaining = 600 });
        Assert.Equal(ActKind.TruceBroken, GalaxyAi.Heaviest(g, Nairan, Klaed, Mood.Hostile)!.Kind);
        Assert.Equal(ActKind.Gift, GalaxyAi.Heaviest(g, Nairan, Klaed, Mood.Friendly)!.Kind);
        Assert.Null(GalaxyAi.Heaviest(g, Nairan, Klaed, Mood.Reserved));
    }

    // ---- Support and favours.

    [Fact]
    public void A_support_sends_credits_and_leaves_a_favour_owed_until_it_is_returned()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        g.Factions[Klaed].Credits = 1000;
        Assert.True(AskSupport(g, Klaed, Nairan).Ok);
        Assert.Equal(1000 + SupportAmount, g.Factions[Klaed].Credits, 3);
        Assert.Equal(5000 - SupportAmount, g.Factions[Nairan].Credits, 3);
        Assert.Equal(30 - ServiceTrust, TrustOf(g, Nairan, Klaed), 3);
        var owed = Kept(g, Nairan, Klaed, ActKind.ServiceOwed)!;
        Assert.Equal((-ServiceTrust, ServiceTime), (owed.Weight, owed.Span));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.SupportGiven, Amount: SupportAmount });
        // Not twice: a favour is owed.
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.Owed)), AskSupport(g, Klaed, Nairan));
        // Returned: the debt and its line go, the trust is back, a little more, and the word is worth more.
        Assert.True(ReturnService(g, Klaed, Nairan).Ok);
        Assert.Equal(1000, g.Factions[Klaed].Credits, 3);
        Assert.Null(Kept(g, Nairan, Klaed, ActKind.ServiceOwed));
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.ServiceReturned));
        Assert.Equal(30 + ServiceBonus, TrustOf(g, Nairan, Klaed), 3);
        Assert.Equal(2, g.Factions[Klaed].Reputation, 3);
        Assert.Equal(Result.Fail("Tu ne lui dois rien"), ReturnService(g, Klaed, Nairan));
        // And not at once again: the AI has just helped.
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.Rest)), AskSupport(g, Klaed, Nairan));
        Wait(g, SupportWait + 1);
        Assert.Empty(Ai(g, Nairan).SupportRest);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        Assert.True(AskSupport(g, Klaed, Nairan).Ok);
    }

    [Fact]
    public void A_support_needs_peace_or_an_alliance_trust_means_and_a_player_asking_an_AI()
    {
        var g = Three();
        Assert.Equal(Result.Fail("Il faut la paix ou une alliance"), AskSupport(g, Klaed, Nairan));
        Truce(g, Klaed, Nairan);
        g.Factions[Nairan].Credits = 5000;
        Trust(g, Nairan, Klaed, 5);
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.NotTrusted)), AskSupport(g, Klaed, Nairan));
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 500;
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.NoMeans)), AskSupport(g, Klaed, Nairan));
        g.Factions[Nairan].Credits = 5000;
        Ai(g, Nairan).Grudges[Klaed] = 100;
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.Grudge)), AskSupport(g, Klaed, Nairan));
        Ai(g, Nairan).Grudges.Clear();
        // Between two AIs, or to a player: no.
        Assert.Equal(Result.Fail("Aucun accord possible"), AskSupport(g, Nairan, Nautolan));
        Assert.Equal(Result.Fail("Aucun accord possible"), AskSupport(g, Nairan, Klaed));
        g.Tutorial = true;
        Assert.Equal(Result.Fail("Aucun accord possible"), AskSupport(g, Klaed, Nairan));
        // An ally is asked as well.
        var h = Three();
        Ally(h, Klaed, Nairan);
        Trust(h, Nairan, Klaed, 50);
        h.Factions[Nairan].Credits = 5000;
        Assert.True(AskSupport(h, Klaed, Nairan).Ok);
    }

    [Fact]
    public void A_favour_not_returned_in_twelve_turns_is_forgotten_and_the_AI_keeps_what_it_took_off_its_trust()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        Assert.True(AskSupport(g, Klaed, Nairan).Ok);
        Wait(g, ServiceTime + 1);
        Assert.Empty(Ai(g, Nairan).Owed);
        Assert.Null(Kept(g, Nairan, Klaed, ActKind.ServiceOwed));
        Assert.Equal(Result.Fail("Tu ne lui dois rien"), ReturnService(g, Klaed, Nairan));
        Expect.Less(TrustOf(g, Nairan, Klaed), 30 + 0.05 * ServiceTime - ServiceTrust + 1);
    }

    // ---- Threats.

    [Fact]
    public void An_ultimatum_an_AI_defies_stays_a_threat_the_player_keeps_by_war_and_its_word_is_the_better_for_it()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Arm(g, Klaed, 30);
        g.Factions[Nairan].Credits = 2000;
        Assert.False(ProposeDeal(g, Klaed, Nairan, DealKind.Ultimatum, 9000).Ok);
        var threat = ThreatOf(g, Klaed, Nairan)!;
        Assert.Equal((ThreatTime, 9000), (threat.Remaining, threat.Amount));
        Assert.True(AtPeace(g, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.ThreatOpened });
        Assert.Equal(Result.Fail("Menace déjà en cours"), ProposeDeal(g, Klaed, Nairan, DealKind.Ultimatum, 9000));
        var word = g.Factions[Klaed].Reputation;
        Assert.True(HoldThreat(g, Klaed, Nairan).Ok);
        Assert.True(AtWar(g, Klaed, Nairan));
        Assert.Null(ThreatOf(g, Klaed, Nairan));
        Assert.Equal(word + ThreatKept, g.Factions[Klaed].Reputation, 3);
        Assert.False(Ai(g, Nairan).Grudges.ContainsKey(Klaed));
        Assert.Equal(Result.Fail("Aucune menace en cours"), HoldThreat(g, Klaed, Nairan));
    }

    [Fact]
    public void A_threat_that_lapses_costs_the_word_and_the_AI_mocks_it_but_a_war_that_came_otherwise_costs_nothing()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Arm(g, Klaed, 30);
        g.Factions[Nairan].Credits = 2000;
        Assert.False(ProposeDeal(g, Klaed, Nairan, DealKind.Ultimatum, 9000).Ok);
        var word = g.Factions[Klaed].Reputation;
        RunGalaxy(g, ThreatTime - 1);
        Assert.NotNull(ThreatOf(g, Klaed, Nairan));
        RunGalaxy(g, 2);
        Assert.Null(ThreatOf(g, Klaed, Nairan));
        Expect.Less(g.Factions[Klaed].Reputation, word + ThreatLapsed + 2);
        Assert.Equal(-ThreatMocked, Kept(g, Nairan, Klaed, ActKind.EmptyThreat)!.Weight, 3);
        Assert.True(AtPeace(g, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.ThreatLapsed });
        // War breaking out another way: the threat goes, nothing is charged.
        var h = Three();
        Truce(h, Klaed, Nairan);
        Arm(h, Klaed, 30);
        h.Factions[Nairan].Credits = 2000;
        Assert.False(ProposeDeal(h, Klaed, Nairan, DealKind.Ultimatum, 9000).Ok);
        h.Truces.Clear();
        var before = h.Factions[Klaed].Reputation;
        RunGalaxy(h, 1);
        Assert.Empty(h.Threats);
        Expect.Greater(h.Factions[Klaed].Reputation, before - 1);
    }

    [Fact]
    public void An_ultimatum_an_AI_makes_to_a_player_stays_an_offer_with_no_threat()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Arm(g, Nairan, 30);
        Assert.True(ProposeDeal(g, Nairan, Klaed, DealKind.Ultimatum, 600).Ok);
        Assert.Empty(g.Threats);
        Assert.Single(g.Offers, o => o.Kind == DealKind.Ultimatum);
    }

    // ---- A counter-offer to an AI's ultimatum.

    [Fact]
    public void A_counter_offer_to_an_ultimatum_is_taken_by_an_AI_that_regards_the_player_and_refused_by_one_that_does_not()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Arm(g, Nairan, 30);
        Assert.True(ProposeDeal(g, Nairan, Klaed, DealKind.Ultimatum, 600).Ok);
        g.Factions[Klaed].Credits = 1000;
        var offer = g.Offers.Single(o => o.Kind == DealKind.Ultimatum);
        Assert.Equal(300, CounterPrice(g, offer), 3);
        Assert.True(CounterUltimatum(g, Klaed, Nairan).Ok);
        Assert.Equal(700, g.Factions[Klaed].Credits, 3);
        Assert.DoesNotContain(g.Offers, o => o.Kind == DealKind.Ultimatum);
        Assert.True(AtPeace(g, Klaed, Nairan));
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.CounterPaid));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.CounterAccepted, Amount: 300 });
        // One that distrusts the player takes it for a refusal: the war it announced comes.
        var h = Three();
        Truce(h, Klaed, Nairan);
        Arm(h, Nairan, 30);
        Assert.True(ProposeDeal(h, Nairan, Klaed, DealKind.Ultimatum, 600).Ok);
        Trust(h, Nairan, Klaed, -30);
        h.Factions[Klaed].Credits = 1000;
        Assert.True(CounterUltimatum(h, Klaed, Nairan).Ok);
        Assert.Equal(1000, h.Factions[Klaed].Credits, 3);
        Assert.True(AtWar(h, Klaed, Nairan));
        Assert.Contains(h.Events, e => e is DiploNews { Kind: NewsKind.CounterRefused });
    }

    [Fact]
    public void A_counter_offer_needs_the_credits_and_an_ultimatum_to_answer()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Assert.Equal(Result.Fail("Aucune offre"), CounterUltimatum(g, Klaed, Nairan));
        Arm(g, Nairan, 30);
        Assert.True(ProposeDeal(g, Nairan, Klaed, DealKind.Ultimatum, 600).Ok);
        g.Factions[Klaed].Credits = 10;
        Assert.Equal(Result.Fail("Crédits insuffisants"), CounterUltimatum(g, Klaed, Nairan));
        Assert.Single(g.Offers, o => o.Kind == DealKind.Ultimatum);
        Assert.Equal(Result.Fail("Aucun accord possible"), CounterUltimatum(g, Nairan, Klaed));
    }

    // ---- Contacts.

    [Fact]
    public void An_AI_does_not_write_during_the_opening_peace_in_the_tutorial_or_to_a_player_with_three_messages_waiting()
    {
        var g = Three();
        g.Truces.Add(new Truce { A = Nairan, B = Klaed, Remaining = 100, Opening = true });
        Assert.Equal(Result.Fail("Pas maintenant"), ProposeDeal(g, Nairan, Klaed, DealKind.Trade));
        Assert.Empty(g.Offers);
        var h = Three();
        Truce(h, Klaed, Nairan);
        h.Tutorial = true;
        Assert.False(ProposeDeal(h, Nairan, Klaed, DealKind.Trade).Ok);
        var k = Three();
        Truce(k, Klaed, Nairan);
        Truce(k, Klaed, Nautolan);
        foreach (var kind in new[] { DealKind.Trade, DealKind.Vision })
            Assert.True(ProposeDeal(k, Nairan, Klaed, kind).Ok);
        Assert.True(ProposeDeal(k, Nautolan, Klaed, DealKind.Trade).Ok);
        Assert.Equal(3, Backlog(k, Klaed));
        Assert.Equal(Result.Fail("Trop de messages en attente"), ProposeDeal(k, Nautolan, Klaed, DealKind.Vision));
        // Answered, the queue moves: and the AI's word lasts longer than a player's offer.
        Assert.Equal(ContactTime, k.Offers[0].Remaining);
        RefuseDeal(k, Klaed, Nairan, DealKind.Trade);
        Assert.True(ProposeDeal(k, Nautolan, Klaed, DealKind.Vision).Ok);
    }

    [Fact]
    public void A_warm_AI_at_war_with_the_faction_a_player_took_a_planet_from_congratulates_it_once_in_a_while()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 20);
        GalaxyAi.Praise(g, Klaed, Nautolan);
        var notice = Assert.Single(g.Offers, o => o.Kind == DealKind.Notice);
        Assert.Equal((Nairan, Klaed, NoticeKind.Praise), (notice.From, notice.To, notice.Note));
        Assert.Equal(NoticeGap, Ai(g, Nairan).NoticeWait);
        Assert.Contains(g.Events, e => e is DealOffered { Kind: DealKind.Notice, Note: NoticeKind.Praise });
        // Not twice at once, nor from one that is cold, at war with the player, or easy.
        GalaxyAi.Praise(g, Klaed, Nautolan);
        Assert.Single(g.Offers, o => o.Kind == DealKind.Notice);
        var h = Three();
        Truce(h, Klaed, Nairan);
        GalaxyAi.Praise(h, Klaed, Nautolan);
        Assert.Empty(h.Offers);
        var easy = Three(Difficulty.Easy);
        Truce(easy, Klaed, Nairan);
        Trust(easy, Nairan, Klaed, 20);
        GalaxyAi.Praise(easy, Klaed, Nautolan);
        Assert.Empty(easy.Offers);
        // Thanks warm it a little; ignored, nothing is lost.
        var trust = TrustOf(g, Nairan, Klaed);
        Assert.True(AcceptDeal(g, Klaed, Nairan, DealKind.Notice).Ok);
        Assert.Equal(trust + ThanksTrust, TrustOf(g, Nairan, Klaed), 3);
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.Thanked));
        var ignored = Three();
        Truce(ignored, Klaed, Nairan);
        Trust(ignored, Nairan, Klaed, 20);
        GalaxyAi.Praise(ignored, Klaed, Nautolan);
        RunGalaxy(ignored, ContactTime + 1);
        Assert.Empty(ignored.Offers);
        Expect.Greater(TrustOf(ignored, Nairan, Klaed), 19.5);
    }

    [Fact]
    public void An_AI_at_peace_warns_the_player_who_dominates_the_galaxy_and_a_reassurance_costs_credits_and_a_warning_ignored_costs_trust()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Arm(g, Klaed, 80);
        RunGalaxy(g, 6);
        var alarm = Assert.Single(g.Offers, o => o.Kind == DealKind.Notice);
        Assert.Equal((Nairan, Klaed, NoticeKind.Alarm), (alarm.From, alarm.To, alarm.Note));
        g.Factions[Klaed].Credits = 1000;
        var trust = TrustOf(g, Nairan, Klaed);
        Assert.True(AcceptDeal(g, Klaed, Nairan, DealKind.Notice).Ok);
        Assert.Equal(800, g.Factions[Klaed].Credits, 3);
        Expect.Greater(TrustOf(g, Nairan, Klaed), trust + ReassureTrust - 1);
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.Reassured));
        // Poor, it cannot; and let go, it costs a little trust.
        var h = Three();
        Truce(h, Klaed, Nairan);
        Arm(h, Klaed, 80);
        RunGalaxy(h, 6);
        h.Factions[Klaed].Credits = 10;
        Assert.Equal(Result.Fail("Crédits insuffisants"), AcceptDeal(h, Klaed, Nairan, DealKind.Notice));
        var before = TrustOf(h, Nairan, Klaed);
        RunGalaxy(h, ContactTime + 1);
        Assert.DoesNotContain(h.Offers, o => o.Kind == DealKind.Notice);
        Assert.NotNull(Kept(h, Nairan, Klaed, ActKind.WarningIgnored));
        Expect.Less(TrustOf(h, Nairan, Klaed), before - NoticeIgnored + 0.5 + 0.05 * ContactTime);
        // No warning without a peace, nor to an ally.
        var war = Three();
        Arm(war, Klaed, 80);
        RunGalaxy(war, 6);
        Assert.DoesNotContain(war.Offers, o => o.Kind == DealKind.Notice);
    }

    // ---- Goals.

    /// <summary>Klaed and Nairan allied, Nautolan their foe holding the planet next to Klaed's capital (and that next to Nairan's, with `both`): the planets.</summary>
    static (Galaxy G, int Aim) Allies(bool both = false)
    {
        var g = Three();
        Ally(g, Klaed, Nairan);
        var aim = Border(g, Klaed, Nautolan);
        if (both) Border(g, Nairan, Nautolan);
        return (g, aim);
    }

    [Fact]
    public void A_goal_needs_an_alliance_and_an_enemy_planet_of_both_next_to_a_base_and_one_at_a_time()
    {
        var (g, aim) = Allies();
        var h = Three();
        Assert.Equal(Result.Fail("Il faut une alliance"), SetGoal(h, Klaed, Nairan, aim));
        Assert.Equal(Result.Fail("Ce n'est pas une planète de votre ennemi commun"), SetGoal(g, Klaed, Nairan, Capital(g, Klaed)));
        Assert.Equal(Result.Fail("Ce n'est pas une planète de votre ennemi commun"), SetGoal(g, Klaed, Nairan, g.Planets.First(p => p.Owner is null).Id));
        // The foe at peace with the AI is no common enemy.
        Truce(g, Nairan, Nautolan);
        Assert.Equal(Result.Fail("Ce n'est pas une planète de votre ennemi commun"), SetGoal(g, Klaed, Nairan, aim));
        g.Truces.Clear();
        Assert.Equal(Result.Fail("Aucun accord possible"), SetGoal(g, Nairan, Klaed, aim));
        Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
        var goal = Assert.Single(g.Goals);
        Assert.Equal((Klaed, Nairan, aim, GoalTime), (goal.A, goal.B, goal.Planet, goal.Remaining));
        Expect.GreaterOrEqual(goal.Need, GoalFloor);
        Assert.Equal(Result.Fail("Un objectif est déjà en cours"), SetGoal(g, Klaed, Nairan, aim));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalSet } n && n.Planet == aim);
        // Far from both: refused.
        var far = g.Planets.First(p => p.Owner == Nautolan && !Neighbours(g, p.Id).Any(n => g.Planets[n].Owner == Klaed || g.Planets[n].Owner == Nairan));
        g.Goals.Clear();
        Assert.Equal(Result.Fail("Planète trop loin de vos frontières"), SetGoal(g, Klaed, Nairan, far.Id));
        g.Tutorial = true;
        Assert.Equal(Result.Fail("Aucun accord possible"), SetGoal(g, Klaed, Nairan, aim));
    }

    [Fact]
    public void A_goal_reached_by_either_partner_warms_the_AI_and_the_player_s_word()
    {
        foreach (var taker in new[] { Klaed, Nairan })
        {
            var (g, aim) = Allies();
            Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
            Trust(g, Nairan, Klaed, 10);
            g.Planets[aim].Owner = taker;
            RunGalaxy(g, 1);
            Assert.Empty(g.Goals);
            Assert.Equal(10 + GoalTrust, TrustOf(g, Nairan, Klaed), 0);
            var act = Kept(g, Nairan, Klaed, ActKind.GoalReached)!;
            Expect.GreaterOrEqual(act.Span, 1800);
            Assert.Equal(GoalWord, g.Factions[Klaed].Reputation, 1);
            Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalReached });
        }
    }

    [Fact]
    public void A_goal_missed_blames_the_player_who_sent_less_than_half_its_part_and_no_other()
    {
        var (g, aim) = Allies();
        Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
        var goal = g.Goals[0];
        Trust(g, Nairan, Klaed, 10);
        goal.Remaining = 1;
        goal.ShareA = Math.BitDecrement(goal.Need / 4);
        RunGalaxy(g, 2);
        Assert.Empty(g.Goals);
        Assert.Equal(10 + GoalBlameTrust, TrustOf(g, Nairan, Klaed), 0);
        Assert.Equal(GoalBlameWord, g.Factions[Klaed].Reputation, 1);
        Assert.NotNull(Kept(g, Nairan, Klaed, ActKind.GoalDropped));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Amount: 1 });
        // Exactly half of the part (a quarter of the force): not blamed.
        var (h, aim2) = Allies();
        Assert.True(SetGoal(h, Klaed, Nairan, aim2).Ok);
        Trust(h, Nairan, Klaed, 10);
        h.Goals[0].Remaining = 1;
        h.Goals[0].ShareA = h.Goals[0].Need / 4;
        RunGalaxy(h, 2);
        Assert.Empty(h.Goals);
        Assert.Equal(10, TrustOf(h, Nairan, Klaed), 0);
        Assert.Equal(0, h.Factions[Klaed].Reputation, 1);
        Assert.Contains(h.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Amount: 0 });
    }

    [Fact]
    public void A_goal_is_void_when_its_planet_is_no_enemy_of_both_any_more_or_the_alliance_ends()
    {
        var (g, aim) = Allies();
        Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
        Truce(g, Nairan, Nautolan);
        RunGalaxy(g, 1);
        Assert.Empty(g.Goals);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalVoid });
        Assert.Equal(0, g.Factions[Klaed].Reputation, 1);
        var (h, aim2) = Allies();
        Assert.True(SetGoal(h, Klaed, Nairan, aim2).Ok);
        h.Pacts.Clear();
        RunGalaxy(h, 1);
        Assert.Empty(h.Goals);
    }

    [Fact]
    public void Each_side_s_share_is_the_most_force_it_sent_towards_the_planet()
    {
        var (g, aim) = Allies();
        Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
        Arm(g, Klaed, 6);
        var fleet = g.Fleets.Values.First(f => f.Side == Klaed);
        var strength = FleetStrength(fleet);
        Assert.True(SendFleet(g, fleet.Id, aim).Ok);
        RunGalaxy(g, 0.3);
        Assert.Equal(strength, g.Goals[0].ShareA, 3);
        Assert.Equal(0, g.Goals[0].ShareB, 3);
    }

    [Fact]
    public void An_AI_turns_its_offensive_to_the_planet_its_ally_set_it_to_take()
    {
        (Galaxy G, int One, int Other) Setup()
        {
            var g = Three();
            Ally(g, Klaed, Nairan);
            var one = Border(g, Nairan, Nautolan);
            return (g, one, Border(g, Nairan, Nautolan));
        }
        var (control, a, b) = Setup();
        RunGalaxy(control, 4);
        var chosen = Ai(control, Nairan).Target;
        Assert.True(chosen == a || chosen == b, $"the AI chose {chosen}, not {a} nor {b}");
        // Asked to take the one it did not choose, it takes that one.
        var other = chosen == a ? b : a;
        var (g, _, _) = Setup();
        Assert.True(SetGoal(g, Klaed, Nairan, other).Ok);
        RunGalaxy(g, 4);
        Assert.Equal(other, Ai(g, Nairan).Target);
    }

    // ---- What the AIs write to a player who does nothing.

    /// <summary>
    /// A player who never answers, in galaxies of three camps, with the opening peace on (as the lobby sets it) or past, at peace with the
    /// others or not, with a great fleet or not: what the AIs write to it. No more than ContactQueue messages wait at once, no camp writes a notice again before
    /// NoticeGap, and none writes during the opening peace; the counts per game are the measure of how often the AIs write.
    /// </summary>
    [Fact]
    public void The_AIs_write_a_passive_player_rarely_never_in_the_opening_peace_and_never_more_than_the_queue_holds()
    {
        const double Length = 900;
        var rows = new List<string>();
        long total = 0;
        foreach (var (opening, peace, strong) in new[] { (true, false, false), (false, false, false), (false, true, false), (false, true, true) })
        {
            var kinds = new Dictionary<DealKind, int>();
            var games = 0;
            for (var seed = 1; seed <= 1; seed++)
            {
                var slots = new Slot[] { new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan, 0, Difficulty.Normal), new(Nautolan, Faction.Nautolan, 0, Difficulty.Normal) };
                var g = CreateGalaxy(slots, seed * 7 + 1, GalaxyGen.GenerateLayout(seed * 7 + 1, 3, MapSize.Small), errants: false, incidents: false,
                    setup: new CampaignSetup(false, false, opening ? 600 : 0));
                g.Player = Klaed;
                if (strong) Arm(g, Klaed, 80);
                var lastNotice = new Dictionary<Side, double>();
                var answered = new List<DealOffer>();
                for (var t = 0.0; t < Length && g.Winner is null; t += Step)
                {
                    // Peace kept: a truce with each AI that is renewed as it wears out.
                    if (peace)
                    {
                        foreach (var other in new[] { Nairan, Nautolan })
                        {
                            if (TruceOf(g, Klaed, other) is { } held) held.Remaining = TruceTime;
                            else Truce(g, Klaed, other);
                        }
                    }
                    StepGalaxy(g, Step);
                    Assert.True(Backlog(g, Klaed) <= ContactQueue, $"{Backlog(g, Klaed)} messages wait at {g.Time}");
                    foreach (var e in g.Events)
                    {
                        if (e is not DealOffered { To: var to } o || to != Klaed || o.Counter) continue;
                        Assert.False(TruceOf(g, o.From, Klaed) is { Opening: true }, $"{o.Kind} written during the opening peace");
                        kinds[o.Kind] = kinds.GetValueOrDefault(o.Kind) + 1;
                        total++;
                        if (o.Kind != DealKind.Notice) continue;
                        if (lastNotice.TryGetValue(o.From, out var before)) Expect.GreaterOrEqual(g.Time - before, NoticeGap - 1);
                        lastNotice[o.From] = g.Time;
                    }
                    g.Events.Clear();
                }
                games++;
            }
            var text = kinds.Count == 0 ? "none" : string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}"));
            rows.Add($"opening peace {opening}, kept at peace {peace}, strong {strong}: {games} games of {Length / 60} min, messages to the player: {text}");
        }
        foreach (var row in rows) output.WriteLine(row);
        Assert.True(total > 0, "the AIs never write to a player who does nothing: the contacts are dead");
    }

    // ---- Replica, save and wire.

    [Fact]
    public void The_replica_learns_the_acts_the_favour_the_threat_the_goal_and_the_notice()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        Assert.True(AskSupport(g, Klaed, Nairan).Ok);
        BreakTruce(g, Klaed, Nautolan);
        GalaxyAi.Praise(g, Klaed, Nautolan);
        g.Threats.Add(new Threat { From = Klaed, To = Nautolan, Planet = Capital(g, Nautolan), Amount = 0, Remaining = 33 });
        var aim = Border(g, Klaed, Nautolan);
        Ally(g, Klaed, Nairan);
        g.Pacts.RemoveAll(p => p.Kind != DealKind.Alliance);
        g.Goals.Add(new Goal { A = Klaed, B = Nairan, Planet = aim, Remaining = 500, Need = 900, ShareA = 120, ShareB = 340 });
        var replica = Replica(g, Klaed, out _);
        var acts = replica.Factions[Nairan].AI!.Acts[Klaed];
        Assert.Equal(Ai(g, Nairan).Acts[Klaed].Select(a => (a.Kind, (float)a.Weight)), acts.Select(a => (a.Kind, (float)a.Weight)));
        Assert.True(replica.Factions[Nairan].AI!.Owed.ContainsKey(Klaed));
        Assert.Equal(GalaxyAi.SupportWhy(g, Nairan, Klaed), replica.Factions[Nairan].AI!.Preview!.Support);
        Assert.Equal(33, Assert.Single(replica.Threats).Remaining, 3);
        var goal = Assert.Single(replica.Goals);
        Assert.Equal((aim, 500.0, 900.0, 120.0, 340.0), (goal.Planet, goal.Remaining, goal.Need, goal.ShareA, goal.ShareB));
        Assert.Contains(replica.Events, e => e is DiploNews { Kind: NewsKind.SupportGiven });
        // What the others see: nothing of another player's acts, threats or goals.
        var spy = Replica(g, Nautolan, out _);
        Assert.Empty(spy.Goals);
        Assert.Contains(spy.Threats, t => t.To == Nautolan);
        Assert.DoesNotContain(spy.Events, e => e is DiploNews { Kind: NewsKind.SupportGiven });
    }

    [Fact]
    public void A_notice_reaches_the_replica_with_its_subject()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 20);
        GalaxyAi.Praise(g, Klaed, Nautolan);
        var replica = Replica(g, Klaed, out _);
        Assert.True(Assert.Single(replica.Offers) is { Kind: DealKind.Notice, Note: NoticeKind.Praise });
        Assert.Contains(replica.Events, e => e is DealOffered { Kind: DealKind.Notice, Note: NoticeKind.Praise });
    }

    [Fact]
    public void A_save_keeps_acts_favours_threats_and_goals_and_an_older_save_has_none()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        Arm(g, Klaed, 30);
        Assert.True(AskSupport(g, Klaed, Nairan).Ok);
        Assert.False(ProposeDeal(g, Klaed, Nairan, DealKind.Ultimatum, 9000).Ok);
        var text = GalaxySave.Serialize(g, 0);
        var back = GalaxySave.Deserialize(text)!;
        Assert.Equal(text, GalaxySave.Serialize(back, 0));
        Assert.Equal(ActKind.ServiceOwed, Ai(back, Nairan).Acts[Klaed].Single().Kind);
        Assert.True(Ai(back, Nairan).Owed.ContainsKey(Klaed));
        Assert.Single(back.Threats);
        var old = JsonNode.Parse(text)!.AsObject();
        Assert.True(old.Remove("threats") && old.Remove("goals"));
        foreach (var f in old["factions"]!.AsArray())
        {
            if (f!["ai"] is JsonObject ai) Assert.True(ai.Remove("acts") && ai.Remove("owed") && ai.Remove("supportRest") && ai.Remove("noticeWait"));
        }
        var older = GalaxySave.Deserialize(old.ToJsonString())!;
        Assert.Empty(older.Threats);
        Assert.Empty(older.Goals);
        Assert.Empty(Ai(older, Nairan).Acts);
        Assert.Empty(Ai(older, Nairan).Owed);
        Assert.Empty(Ai(older, Nairan).SupportRest);
        // The new fields are empty, not absent: what reads them on an older save neither fails nor finds a favour owed.
        Assert.Null(ThreatOf(older, Klaed, Nairan));
        Assert.NotEqual(DealWhy.Owed, GalaxyAi.SupportWhy(older, Nairan, Klaed));
        RunGalaxy(older, 2);
    }

    [Fact]
    public void A_forged_save_is_brought_back_to_what_a_game_holds()
    {
        var g = Three();
        Ally(g, Klaed, Nairan);
        var aim = Border(g, Klaed, Nautolan);
        Assert.True(SetGoal(g, Klaed, Nairan, aim).Ok);
        var forged = JsonNode.Parse(GalaxySave.Serialize(g, 0))!.AsObject();
        var goals = forged["goals"]!.AsArray();
        goals.Add(JsonNode.Parse("""{"a":1,"b":2,"planet":99999,"remaining":5,"need":1,"shareA":0,"shareB":0}"""));
        goals.Add(JsonNode.Parse("""{"a":1,"b":2,"planet":0,"remaining":1e300,"need":1,"shareA":0,"shareB":0}"""));
        var threats = forged["threats"]!.AsArray();
        threats.Add(JsonNode.Parse("""{"from":1,"to":9,"planet":null,"amount":0,"remaining":5}"""));
        threats.Add(JsonNode.Parse("""{"from":1,"to":2,"planet":4000000,"amount":0,"remaining":5}"""));
        var ai = forged["factions"]!.AsArray().First(f => f!["id"]!.GetValue<int>() == Nairan.Id)!["ai"]!.AsObject();
        var many = new JsonArray();
        for (var i = 0; i < 40; i++) many.Add(JsonNode.Parse($$"""{"kind":"{{(i % 2 == 0 ? "gift" : "attacked")}}","weight":{{i}},"remaining":-3,"span":0}"""));
        many.Add(JsonNode.Parse("""{"kind":"gift","weight":500,"remaining":50,"span":10}"""));
        ai["acts"] = new JsonObject { [Klaed.Id.ToString()] = many, ["77"] = new JsonArray() };
        ai["owed"] = new JsonObject { [Klaed.Id.ToString()] = 1e300, ["88"] = 5 };
        var back = GalaxySave.Deserialize(forged.ToJsonString());
        Assert.NotNull(back);
        Assert.Single(back!.Goals);
        Assert.Empty(back.Threats);
        var kept = Ai(back, Nairan).Acts.GetValueOrDefault(Klaed) ?? [];
        Assert.True(kept.Count <= MaxActs);
        Assert.All(kept, a => Assert.True(a.Span > 0 && a.Remaining > 0 && a.Remaining <= a.Span && Math.Abs(a.Weight) <= 100));
        Assert.All(Ai(back, Nairan).Owed, o => Assert.True(o.Value is > 0 and <= 1e5 && back.Factions.ContainsKey(o.Key)));
        RunGalaxy(back, 2);
    }

    [Fact]
    public void A_forged_snapshot_with_a_bad_act_is_refused()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        BreakTruce(g, Klaed, Nairan);
        var act = Ai(g, Nairan).Acts[Klaed].Single();
        act.Remaining = act.Span * 2;
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) GalaxySnapshot.Write(g, Klaed, w, [], null, default);
        Assert.Throws<InvalidDataException>(() => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
    }

    [Fact]
    public void The_new_commands_are_validated_by_the_host()
    {
        var g = Three();
        Truce(g, Klaed, Nairan);
        Trust(g, Nairan, Klaed, 30);
        g.Factions[Nairan].Credits = 5000;
        Assert.True(Commands.Apply(g, Klaed, new GalaxyCommand.AskSupport(Nairan)).Ok);
        Assert.True(Commands.Apply(g, Klaed, new GalaxyCommand.ReturnService(Nairan)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.AskSupport(new Side(6))).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, 99999)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(new Side(6), 0)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.HoldThreat(Nairan)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.CounterOffer(new Side(6))).Ok);
        // An AI's side, issued by someone else: nothing is done in its name, it has no player.
        Assert.False(Commands.Apply(g, Nairan, new GalaxyCommand.AskSupport(Klaed)).Ok);
    }
}
