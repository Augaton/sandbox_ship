using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class WarTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static Galaxy Three(Personality personality = Personality.Balanced)
    {
        var g = CreateGalaxy(
            [new Slot(Klaed, Faction.Klaed), new Slot(Nairan, Faction.Nairan, 0, Difficulty.Normal, null, personality), new Slot(Nautolan, Faction.Nautolan, 0, Difficulty.Normal)],
            5, GalaxyGen.GenerateLayout(5, 3, MapSize.Small), errants: false, incidents: false);
        g.Player = Klaed;
        g.Truces.Clear();
        g.Factions[Klaed].Credits = g.Factions[Nairan].Credits = 4000;
        return g;
    }

    static Bargain Of(double credits = 0, int[]? planets = null, params DealKind[] accords) => new(credits, planets ?? [], [], accords);

    static Planet Next(Galaxy g, Side holder, Side to)
    {
        var p = g.Planets.First(p => p.Owner != Klaed && p.Owner != Nairan && p.Owner != Nautolan && Neighbours(g, p.Id).Exists(n => g.Planets[n].Owner == to));
        foreach (var f in FleetsAt(g, p.Id).ToList()) g.Fleets.Remove(f.Id);
        p.Owner = holder;
        return p;
    }

    static War Score(Galaxy g, double score)
    {
        var w = WarOf(g, Klaed, Nairan);
        if (w is null) g.Wars.Add(w = new War { A = Klaed, B = Nairan });
        w.Score = score;
        g.DiploChanges++;
        return w;
    }

    static void Capture(Galaxy g, Planet p, Side side) =>
        typeof(Galaxies).GetMethod("Capture", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, [g, p, side]);

    static void Arm(Galaxy g, Side side, int n) => AddShipsAt(g, side, g.Planets.First(p => p.Owner == side).Id, new ShipCounts { [ShipClass.Battlecruiser] = n });

    [Fact]
    public void An_alliance_or_a_peace_costs_no_less_than_a_truce_at_war()
    {
        var g = Three();
        Arm(g, Nairan, 12);
        foreach (var trust in new[] { 0.0, 14, 30, 60 })
        {
            g.Factions[Nairan].AI!.Trust[Klaed] = trust;
            g.DiploChanges++;
            var truce = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: DealKind.Truce));
            Assert.True(truce.Balance < 0);
            foreach (var kind in new[] { DealKind.Peace, DealKind.Alliance })
            {
                var view = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: kind));
                if (view.Why == DealWhy.Unbalanced) Assert.True(view.Balance <= truce.Balance, $"{kind} {trust}: {view.Balance} > {truce.Balance}");
                Assert.False(view.Accepted);
                Assert.False(ProposeDeal(g, Klaed, Nairan, kind).Ok);
                if (g.Offers.Find(o => o.Kind == kind) is { } counter) Assert.True(counter.Amount >= -truce.Balance);
                g.Offers.Clear();
            }
        }
    }

    [Fact]
    public void Planets_taken_move_the_score_and_a_ripe_claim_doubles_them()
    {
        var g = Three();
        var (first, second) = (Next(g, Nairan, Klaed), Next(g, Nairan, Klaed));
        Capture(g, first, Klaed);
        Assert.Equal(8, WarScore(g, Klaed, Nairan));
        Assert.Equal(-8, WarScore(g, Nairan, Klaed));
        Assert.True(Claim(g, Klaed, Nairan, second.Id).Ok);
        Assert.False(CanClaim(g, Klaed, Nairan, second.Id).Ok);
        g.Time += ClaimTime + 1;
        Capture(g, second, Klaed);
        Assert.Equal(24, WarScore(g, Klaed, Nairan));
        Assert.Null(ClaimOf(g, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.ClaimTaken });
    }

    [Fact]
    public void A_fresh_claim_brings_no_bonus_and_a_capital_cannot_be_claimed()
    {
        var g = Three();
        var p = Next(g, Nairan, Klaed);
        p.Home = Nairan;
        Assert.Equal(Result.Fail("Une capitale ne se revendique pas"), CanClaim(g, Klaed, Nairan, p.Id));
        p.Home = null;
        Assert.False(CanClaim(g, Klaed, Nairan, 9999).Ok);
        Assert.False(CanClaim(g, Klaed, new Side(7), p.Id).Ok);
        Assert.True(Claim(g, Klaed, Nairan, p.Id).Ok);
        Capture(g, p, Klaed);
        Assert.Equal(8, WarScore(g, Klaed, Nairan));
    }

    [Fact]
    public void Two_AIs_keep_no_score()
    {
        var g = Three();
        Capture(g, Next(g, Nairan, Nautolan), Nautolan);
        Assert.Empty(g.Wars);
    }

    [Fact]
    public void A_war_won_pays_for_the_peace_and_the_claimed_planet()
    {
        var g = Three();
        var p = Next(g, Nairan, Klaed);
        g.Factions[Nairan].AI!.Trust[Klaed] = -40;
        var b = Of(accords: DealKind.Peace, planets: [p.Id]);
        Assert.False(GalaxyAi.Weigh(g, Nairan, Klaed, b).Accepted);
        var w = Score(g, 90);
        w.ClaimA = p.Id;
        var view = GalaxyAi.Weigh(g, Nairan, Klaed, b);
        Assert.True(view.WarWeight > 0);
        Assert.True(view.Accepted, $"{view.Why} {view.Balance}");
        var wealth = g.Factions[Klaed].Credits;
        Assert.True(ProposeBargain(g, Klaed, Nairan, b).Ok);
        Assert.Equal(Klaed, p.Owner);
        Assert.Equal(wealth, g.Factions[Klaed].Credits);
        Assert.True(TruceOf(g, Klaed, Nairan)!.Lasting);
        RunGalaxy(g, 1);
        Assert.Empty(g.Wars);
    }

    [Fact]
    public void The_weight_of_a_war_buys_no_trust()
    {
        var g = Three();
        Score(g, 90);
        var view = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: DealKind.Peace));
        Assert.True(view.WarWeight > 0);
        Assert.Equal(0, view.Goodwill);
    }

    [Fact]
    public void Only_a_beaten_far_weaker_AI_bows_and_pays()
    {
        var g = Three();
        var b = Of(accords: DealKind.Vassal);
        Arm(g, Klaed, 20);
        Score(g, 60);
        Assert.Equal(DealWhy.Proud, GalaxyAi.Weigh(g, Nairan, Klaed, b).Why);
        Assert.False(ProposeDeal(g, Klaed, Nairan, DealKind.Vassal).Ok);
        Score(g, 80);
        var (mine, theirs) = (IncomeOf(g, Klaed), IncomeOf(g, Nairan));
        Assert.True(ProposeBargain(g, Klaed, Nairan, b).Ok);
        Assert.True(Vassal(g, Klaed, Nairan));
        Assert.False(Vassal(g, Nairan, Klaed));
        Assert.True(Allies(g, Klaed, Nairan));
        Assert.Equal(theirs * (1 - VassalShare), IncomeOf(g, Nairan), 6);
        Assert.Equal(mine + theirs * VassalShare, IncomeOf(g, Klaed), 6);
        Assert.True(EndDeal(g, Klaed, Nairan, DealKind.Alliance).Ok);
        Assert.False(Vassal(g, Klaed, Nairan));
        Assert.True(AtPeace(g, Klaed, Nairan));
        Assert.True(TrustOf(g, Nairan, Klaed) > 0);
        Assert.True(g.Factions[Klaed].Reputation > 0);
    }

    [Fact]
    public void A_vassal_grown_stronger_revolts()
    {
        var g = Three();
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan, Lord = Klaed });
        RunGalaxy(g, 2);
        Assert.True(Vassal(g, Klaed, Nairan));
        Arm(g, Nairan, 20);
        RunGalaxy(g, 2);
        Assert.False(Vassal(g, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.VassalRevolt });
        Assert.True(AtPeace(g, Klaed, Nairan));
    }

    [Fact]
    public void A_lord_whose_vassals_are_all_that_is_left_wins()
    {
        var g = Three();
        Arm(g, Klaed, 30);
        foreach (var v in new[] { Nairan, Nautolan })
        {
            g.Wars.Add(new War { A = Klaed, B = v, Score = 90 });
            g.DiploChanges++;
            Assert.True(ProposeBargain(g, Klaed, v, Of(accords: DealKind.Vassal)).Ok);
        }
        Assert.True(AtPeace(g, Nairan, Nautolan));
        RunGalaxy(g, 1);
        Assert.Equal(Klaed, g.Winner);
    }

    [Fact]
    public void A_beaten_AI_sues_for_peace_with_what_it_can_pay()
    {
        var g = Three();
        var p = Next(g, Nairan, Klaed);
        Score(g, 80).ClaimA = p.Id;
        for (var i = 0; i < 100 && BargainOf(g, Nairan, Klaed) is null; i++) GalaxyAi.UpdateGalaxyAI(g, 0.1);
        var offer = BargainOf(g, Nairan, Klaed);
        Assert.NotNull(offer);
        Assert.True(offer.Terms!.BringsPeace);
        Assert.True(offer.Terms.Credits > 0 || offer.Terms.Planets.Length > 0);
        Assert.Equal(Result.OK, CanTake(g, offer));
        var had = g.Factions[Klaed].Credits;
        Assert.True(AnswerBargain(g, Klaed, Nairan, offer.Id, true).Ok);
        Assert.Equal(had + offer.Terms.Credits, g.Factions[Klaed].Credits);
        Assert.False(AtWar(g, Klaed, Nairan));
    }

    [Fact]
    public void A_winning_AI_claims_a_planet_and_names_its_terms()
    {
        var g = Three();
        var p = Next(g, Klaed, Nairan);
        Score(g, -80);
        for (var i = 0; i < 100 && BargainOf(g, Nairan, Klaed) is null; i++) GalaxyAi.UpdateGalaxyAI(g, 0.1);
        Assert.NotNull(ClaimOf(g, Nairan, Klaed));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.Coveted } n && n.A == Klaed && n.B == Nairan);
        var terms = BargainOf(g, Nairan, Klaed)!.Terms!;
        Assert.Equal([ClaimOf(g, Nairan, Klaed)!.Value], terms.Planets);
        Assert.True(terms.BringsPeace);
    }

    [Fact]
    public void Wars_pass_through_a_save_and_a_forged_one_is_cleaned()
    {
        var g = Three();
        var p = Next(g, Nairan, Klaed);
        Assert.True(Claim(g, Klaed, Nairan, p.Id).Ok);
        Score(g, 42);
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nautolan, Lord = Klaed });
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(42, WarScore(back, Klaed, Nairan));
        Assert.Equal(p.Id, ClaimOf(back, Klaed, Nairan));
        Assert.True(Vassal(back, Klaed, Nautolan));
        g.Wars[0].Score = 1e9;
        g.Wars.Add(new War { A = Nairan, B = Klaed, Score = 5 });
        g.Wars.Add(new War { A = Klaed, B = Nautolan, ClaimA = 9999 });
        g.Pacts.Add(new Pact { Kind = DealKind.Trade, A = Klaed, B = Nautolan, Lord = Nautolan });
        back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(WarMax, Assert.Single(back.Wars).Score);
        Assert.Null(back.Pacts[^1].Lord);
    }

    [Fact]
    public void A_replica_weighs_a_treaty_as_the_host_does()
    {
        var g = Three();
        var p = Next(g, Nairan, Klaed);
        Score(g, 80).ClaimA = p.Id;
        g.Wars.Add(new War { A = Klaed, B = Nautolan, Score = 10 });
        using var ms = new MemoryStream();
        GalaxySnapshot.Write(g, Klaed, new BinaryWriter(ms));
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        ms.Position = 0;
        GalaxySnapshot.Read(new BinaryReader(ms), replica);
        Assert.Equal(80, WarScore(replica, Klaed, Nairan), 3);
        Assert.Equal(p.Id, ClaimOf(replica, Klaed, Nairan));
        var b = Of(accords: DealKind.Peace);
        Assert.Equal(GalaxyAi.Weigh(g, Nairan, Klaed, b).WarWeight, GalaxyAi.Weigh(replica, Nairan, Klaed, b).WarWeight);
    }
}
