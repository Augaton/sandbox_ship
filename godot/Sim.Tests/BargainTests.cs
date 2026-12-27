using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class BargainTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static Galaxy Three(bool peace = true)
    {
        var g = CreateGalaxy(
            [new Slot(Klaed, Faction.Klaed), new Slot(Nairan, Faction.Nairan, 0, Difficulty.Normal, null, Personality.Balanced), new Slot(Nautolan, Faction.Nautolan, 0, Difficulty.Normal)],
            5, GalaxyGen.GenerateLayout(5, 3, MapSize.Small), errants: false, incidents: false);
        g.Player = Klaed;
        g.Truces.Clear();
        if (peace) g.Truces.Add(new Truce { A = Klaed, B = Nairan, Remaining = TruceTime });
        g.Factions[Klaed].Credits = g.Factions[Nairan].Credits = 4000;
        return g;
    }

    static Bargain Of(double credits = 0, int[]? planets = null, TechId[]? techs = null, DealKind[]? accords = null, Side? target = null) =>
        new(credits, planets ?? [], techs ?? [], accords ?? [], target);

    static Planet Give(Galaxy g, Side side)
    {
        var p = g.Planets.First(p => p.Owner is null || p.Owner == Independent);
        foreach (var f in FleetsAt(g, p.Id).ToList()) g.Fleets.Remove(f.Id);
        p.Owner = side;
        return p;
    }

    static double Wealth(Galaxy g) => g.Factions[Klaed].Credits + g.Factions[Nairan].Credits;

    [Fact]
    public void A_bargain_passes_everything_on_the_table_at_once()
    {
        var g = Three();
        var mine = Give(g, Klaed);
        g.Factions[Nairan].AI!.Trust[Klaed] = 10;
        g.Factions[Nairan].Research[TechId.Weapons] = 1;
        var b = Of(500, [mine.Id], [TechId.Weapons], [DealKind.Trade]);
        var wealth = Wealth(g);
        var view = GalaxyAi.Weigh(g, Nairan, Klaed, b);
        Assert.True(view.Accepted, view.Why.ToString());
        Assert.True(ProposeBargain(g, Klaed, Nairan, b).Ok);
        Assert.Equal(3500, g.Factions[Klaed].Credits);
        Assert.Equal(wealth, Wealth(g));
        Assert.Equal(Nairan, mine.Owner);
        Assert.Equal(1, g.Factions[Klaed].Research[TechId.Weapons]);
        Assert.NotNull(PactOf(g, DealKind.Trade, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is Concluded { Kind: DealKind.Bargain, Amount: 500 });
        Assert.All(g.Chronicle, e => Assert.True(SaneEntry(e, g)));
    }

    [Fact]
    public void A_refused_bargain_changes_nothing()
    {
        var g = Three();
        g.Factions[Nairan].Research[TechId.Weapons] = 1;
        var r = ProposeBargain(g, Klaed, Nairan, Of(50, techs: [TechId.Weapons], accords: [DealKind.Trade]));
        Assert.Equal(Result.Fail(GalaxyAi.Reason(DealWhy.Unbalanced)), r);
        Assert.Equal(4000, g.Factions[Klaed].Credits);
        Assert.Equal(0, g.Factions[Klaed].Research[TechId.Weapons]);
        Assert.Null(PactOf(g, DealKind.Trade, Klaed, Nairan));
        Assert.Contains(g.Events, e => e is DealRefused { Kind: DealKind.Bargain });
        Assert.False(ProposeBargain(g, Klaed, Nairan, Of(-3000)).Ok);
        Assert.False(ProposeBargain(g, Klaed, Nairan, Of(-100)).Ok);
    }

    [Fact]
    public void At_war_only_a_bargain_that_brings_peace_may_pass()
    {
        var g = Three(peace: false);
        var mine = Give(g, Klaed);
        AddShipsAt(g, Nairan, g.Planets.First(p => p.Owner == Nairan).Id, new ShipCounts { [ShipClass.Battlecruiser] = 10 });
        Assert.Equal(Result.Fail("Il faut d'abord la paix"), ProposeBargain(g, Klaed, Nairan, Of(planets: [mine.Id])));
        Assert.True(AtWar(g, Klaed, Nairan));
        Assert.Equal(DealWhy.Unbalanced, GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: [DealKind.Truce])).Why);
        g.Factions[Klaed].Credits = 9000;
        var asked = -GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: [DealKind.Truce])).Balance;
        Assert.True(ProposeBargain(g, Klaed, Nairan, Of(asked, [mine.Id], accords: [DealKind.Truce, DealKind.Trade])).Ok);
        Assert.True(TruceOf(g, Klaed, Nairan)!.Paid);
        Assert.Equal(Nairan, mine.Owner);
        Assert.NotNull(PactOf(g, DealKind.Trade, Klaed, Nairan));
    }

    [Fact]
    public void The_trust_two_accords_lack_is_bought_once()
    {
        var g = Three();
        g.Factions[Nairan].AI!.Trust[Klaed] = 0;
        var peace = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: [DealKind.Peace])).Balance;
        var vision = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: [DealKind.Vision])).Balance;
        var both = GalaxyAi.Weigh(g, Nairan, Klaed, Of(accords: [DealKind.Peace, DealKind.Vision])).Balance;
        Assert.True(peace < 0 && vision < 0);
        Assert.Equal(Math.Min(peace, vision), both);
    }

    [Fact]
    public void Malformed_bargains_are_refused()
    {
        var g = Three();
        var (home, his) = (g.Planets.First(p => p.Owner == Klaed).Id, g.Planets.First(p => p.Owner == Nairan).Id);
        foreach (var b in new[]
        {
            Of(), Of(double.NaN), Of(double.PositiveInfinity), Of(-1e300), Of(4001), Of(planets: [-1]), Of(planets: [99999]), Of(planets: [home]), Of(planets: [his]),
            Of(1, [home, home]), Of(1, techs: [(TechId)99]), Of(1, techs: [TechId.Weapons]), Of(1, accords: [DealKind.Trade, DealKind.Trade]),
            Of(1, accords: [DealKind.Ultimatum]), Of(1, accords: [DealKind.Bargain]), Of(1, accords: [(DealKind)77]), Of(1, accords: [DealKind.JointWar]),
            Of(1, accords: [DealKind.JointWar], target: Klaed), Of(1, accords: [DealKind.JointWar], target: new Side(6)),
            Of(1, accords: [DealKind.Alliance, DealKind.Vision]), Of(1, accords: [DealKind.Truce, DealKind.Peace]), Of(1, new int[5]),
        })
        {
            Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.ProposeBargain(Nairan, b)).Ok, b.ToString());
        }
        Assert.False(ProposeBargain(g, Nairan, Klaed, Of(1)).Ok);
        Assert.False(ProposeBargain(g, Klaed, Klaed, Of(1)).Ok);
        Assert.False(ProposeBargain(g, Klaed, new Side(6), Of(1)).Ok);
        Assert.False(ProposeDeal(g, Klaed, Nairan, DealKind.Bargain, 100).Ok);
        Assert.Equal(8000, Wealth(g));
        Assert.Equal(home, g.Planets.First(p => p.Owner == Klaed).Id);
    }

    [Fact]
    public void A_bargain_too_long_is_refused_as_it_is_read()
    {
        using var s = new MemoryStream();
        using var w = new BinaryWriter(s);
        w.Write((byte)41);
        w.Write7BitEncodedInt(Nairan.Id);
        w.Write(0.0);
        w.Write7BitEncodedInt(1 << 20);
        s.Position = 0;
        using var r = new BinaryReader(s);
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(r));
    }

    [Fact]
    public void Buying_and_selling_back_never_earns_credits()
    {
        foreach (var trust in new[] { -5.0, 0, 30, 60, 100 })
        {
            var g = Three();
            g.Factions[Nairan].AI!.Trust[Klaed] = trust;
            var p = Give(g, Klaed);
            for (var i = 0; i < 6; i++) p = Give(g, Nairan);
            var ask = -GalaxyAi.Weigh(g, Nairan, Klaed, Of(planets: [p.Id])).Balance;
            p.Owner = Klaed;
            Assert.True(GalaxyAi.Weigh(g, Nairan, Klaed, Of(planets: [p.Id])).Balance <= ask, $"confiance {trust}");
        }
    }
}
