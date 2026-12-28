using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class PlayerBargainTests
{
    const int BobPeer = 1001, CarolPeer = 1002;
    static readonly Side Alice = Lobby.SideOf(0), Bob = Lobby.SideOf(1), Carol = Lobby.SideOf(2);

    static Galaxy Three(bool peace = true)
    {
        var l = Lobby.Create(LobbyMode.Campaign, 4);
        l.Size = MapSize.Small;
        l.SetKind(l.Seats[1], SeatKind.Human, BobPeer);
        l.AddBot();
        var g = CreateGalaxy(l.Slots(), 4, l.Layout(), errants: false, incidents: false);
        g.Player = Alice;
        g.Factions[Carol].AI = null;
        (g.Humans[Alice], g.Humans[Bob], g.Humans[Carol]) = ("Alice", "Bob", "Carol");
        g.Truces.Clear();
        if (peace) g.Truces.Add(new Truce { A = Alice, B = Bob, Remaining = TruceTime });
        foreach (var f in g.Factions.Values) f.Credits = 4000;
        g.Events.Clear();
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

    static (Planet Mine, Planet His, Bargain Terms) Full(Galaxy g)
    {
        var (mine, his) = (Give(g, Alice), Give(g, Bob));
        g.Factions[Alice].Research[TechId.Weapons] = 2;
        g.Factions[Bob].Research[TechId.Repair] = 1;
        return (mine, his, Of(500, [mine.Id, his.Id], [TechId.Weapons, TechId.Repair], [DealKind.Peace, DealKind.Trade]));
    }

    static string State(Galaxy g) => string.Join("|", g.Factions.Values.Select(f => $"{f.Credits}:{string.Join(",", Techs.All.Select(t => f.Research[t]))}"))
        + string.Join(",", g.Planets.Select(p => p.Owner)) + $"{g.Truces.Count}:{g.Pacts.Count}";

    [Fact]
    public void A_player_takes_the_whole_bargain_or_nothing_changes()
    {
        var g = Three(peace: false);
        var (mine, his) = (Give(g, Alice), Give(g, Bob));
        var before = State(g);
        Assert.True(ProposeBargain(g, Alice, Bob, Of(500, [mine.Id, his.Id], accords: [DealKind.Peace, DealKind.Trade])).Ok);
        Assert.Equal(before, State(g));
        var offer = BargainOf(g, Alice, Bob)!;
        Assert.True(Gives(offer, mine.Id));
        Assert.False(Gives(offer, his.Id));
        Assert.False(AcceptDeal(g, Bob, Alice, DealKind.Bargain).Ok);
        RefuseDeal(g, Bob, Alice, DealKind.Bargain);
        Assert.Same(offer, BargainOf(g, Alice, Bob));
        Assert.False(AnswerBargain(g, Alice, Bob, offer.Id, true).Ok);
        Assert.False(AnswerBargain(g, Carol, Alice, offer.Id, true).Ok);
        Assert.False(AnswerBargain(g, Bob, Alice, offer.Id + 1, true).Ok);
        Assert.Equal(before, State(g));
        Assert.True(AnswerBargain(g, Bob, Alice, offer.Id, true).Ok);
        Assert.Equal((3500, 4500), (g.Factions[Alice].Credits, g.Factions[Bob].Credits));
        Assert.Equal((Bob, Alice), (mine.Owner!.Value, his.Owner!.Value));
        Assert.True(TruceOf(g, Alice, Bob)!.Lasting);
        Assert.NotNull(PactOf(g, DealKind.Trade, Alice, Bob));
        Assert.Empty(g.Offers);
        Assert.False(AnswerBargain(g, Bob, Alice, offer.Id, true).Ok);
        Assert.All(g.Chronicle, e => Assert.True(SaneEntry(e, g)));
    }

    [Fact]
    public void Techs_pass_both_ways()
    {
        var g = Three();
        var (_, _, terms) = Full(g);
        Assert.True(ProposeBargain(g, Alice, Bob, terms).Ok);
        var offer = BargainOf(g, Alice, Bob)!;
        Assert.True(Gives(offer, TechId.Weapons));
        Assert.False(Gives(offer, TechId.Repair));
        Assert.True(AnswerBargain(g, Bob, Alice, offer.Id, true).Ok);
        Assert.Equal((1, 1), (g.Factions[Bob].Research[TechId.Weapons], g.Factions[Alice].Research[TechId.Repair]));
    }

    [Fact]
    public void What_changed_since_the_offer_is_checked_again()
    {
        void Case(Action<Galaxy, Planet, Planet> change)
        {
            var g = Three();
            var (mine, his, terms) = Full(g);
            Assert.True(ProposeBargain(g, Alice, Bob, terms).Ok);
            change(g, mine, his);
            var before = State(g);
            var r = AnswerBargain(g, Bob, Alice, BargainOf(g, Alice, Bob)!.Id, true);
            Assert.False(r.Ok);
            Assert.Equal(before, State(g));
            Assert.NotNull(BargainOf(g, Alice, Bob));
        }
        Case((g, _, _) => g.Factions[Alice].Credits = 499);
        Case((_, mine, _) => mine.Owner = Bob);
        Case((_, mine, _) => mine.Owner = Carol);
        Case((_, _, his) => his.Owner = Alice);
        Case((_, mine, his) => (mine.Owner, his.Owner) = (Bob, Alice));
        Case((g, _, _) => g.Factions[Bob].Research[TechId.Weapons] = 2);
        Case((g, _, _) => g.Factions[Bob].Research[TechId.Weapons] = 3);
        Case((g, _, _) => g.Truces[0].Lasting = true);
        Case((g, _, _) => g.Factions[Alice].AI = new GalaxyAIState());
    }

    [Fact]
    public void Credits_asked_are_the_takers_to_pay_and_never_told_to_the_maker()
    {
        var g = Three();
        g.Factions[Bob].Credits = 100;
        Assert.True(ProposeBargain(g, Alice, Bob, Of(-3000)).Ok);
        var offer = BargainOf(g, Alice, Bob)!;
        Assert.Equal(Result.Fail("Crédits insuffisants"), AnswerBargain(g, Bob, Alice, offer.Id, true));
        g.Factions[Bob].Credits = 3000;
        Assert.True(AnswerBargain(g, Bob, Alice, offer.Id, true).Ok);
        Assert.Equal((7000, 0), (g.Factions[Alice].Credits, g.Factions[Bob].Credits));
    }

    [Fact]
    public void Research_stays_secret_at_war()
    {
        var g = Three(peace: false);
        g.Factions[Bob].Research[TechId.Repair] = 1;
        Assert.False(ProposeBargain(g, Alice, Bob, Of(techs: [TechId.Repair], accords: [DealKind.Truce])).Ok);
        Assert.Equal(CanLay(g, Alice, Bob, TechId.Repair), CanLay(g, Alice, Bob, TechId.Weapons));
        Assert.Empty(g.Offers);
    }

    [Fact]
    public void One_bargain_a_pair_countered_withdrawn_refused_or_run_out()
    {
        var g = Three();
        Assert.True(ProposeBargain(g, Alice, Bob, Of(100)).Ok);
        Assert.False(ProposeBargain(g, Alice, Bob, Of(200)).Ok);
        Assert.True(ProposeBargain(g, Bob, Alice, Of(-300)).Ok);
        Assert.Null(BargainOf(g, Alice, Bob));
        var counter = BargainOf(g, Bob, Alice)!;
        Assert.True(counter.Counter);
        Assert.True(WithdrawBargain(g, Bob, Alice).Ok);
        Assert.False(WithdrawBargain(g, Bob, Alice).Ok);
        Assert.False(AnswerBargain(g, Alice, Bob, counter.Id, true).Ok);
        Assert.Contains(new BargainClosed(Bob, Alice, true), g.Events);
        Assert.True(ProposeBargain(g, Alice, Bob, Of(100)).Ok);
        Assert.True(AnswerBargain(g, Bob, Alice, BargainOf(g, Alice, Bob)!.Id, false).Ok);
        Assert.Contains(g.Events, e => e is DealRefused { Kind: DealKind.Bargain });
        Assert.True(ProposeBargain(g, Alice, Bob, Of(100)).Ok);
        BargainOf(g, Alice, Bob)!.Remaining = 0.001;
        g.Events.Clear();
        StepGalaxy(g);
        Assert.Contains(new BargainClosed(Alice, Bob, false), g.Events);
        Assert.Empty(g.Offers);
    }

    [Fact]
    public void A_simple_offer_made_meanwhile_does_not_block_the_bargain()
    {
        var g = Three();
        Assert.True(ProposeBargain(g, Alice, Bob, Of(100, accords: [DealKind.Trade])).Ok);
        Assert.True(ProposeDeal(g, Alice, Bob, DealKind.Trade).Ok);
        Assert.True(AnswerBargain(g, Bob, Alice, BargainOf(g, Alice, Bob)!.Id, true).Ok);
        Assert.Single(g.Pacts);
        Assert.Empty(g.Offers);
    }

    [Fact]
    public void A_player_who_leaves_takes_the_bargains_along()
    {
        var g = Three();
        Assert.True(ProposeBargain(g, Alice, Bob, Of(100)).Ok);
        HandToAI(g, Bob);
        Assert.Empty(g.Offers);
    }

    [Fact]
    public void A_save_keeps_a_sane_bargain_and_drops_a_forged_one()
    {
        var g = Three();
        var (_, _, terms) = Full(g);
        Assert.True(ProposeBargain(g, Alice, Bob, terms).Ok);
        var text = GalaxySave.Serialize(g);
        var back = GalaxySave.Deserialize(text)!;
        var offer = BargainOf(back, Alice, Bob)!;
        Assert.Equal(BargainOf(g, Alice, Bob)!.Flow, offer.Flow);
        Assert.True(AnswerBargain(back, Bob, Alice, offer.Id, true).Ok);
        foreach (var forge in new Action<DealOffer>[]
        {
            o => o.Terms = null, o => o.Terms = terms with { Planets = [9999] }, o => o.Terms = terms with { Techs = new TechId[9] }, o => o.Terms = terms with { Credits = 1e9 },
            o => o.Terms = terms with { Target = new Side(7) }, o => o.Terms = terms with { Planets = null! },
        })
        {
            forge(BargainOf(g, Alice, Bob)!);
            Assert.Empty(GalaxySave.Deserialize(GalaxySave.Serialize(g))?.Offers ?? []);
        }
    }

    sealed class Seat(int peer, Side side)
    {
        public readonly int Peer = peer;
        public readonly Side Side = side;
        public readonly Galaxy Replica = new();
        public readonly List<string> Refusals = [];
        public readonly List<GalaxyEvent> Heard = [];
        public int Largest;
    }

    sealed class Online
    {
        public readonly Galaxy Galaxy;
        public readonly GalaxyHost Host;
        public readonly Seat BobSeat = new(BobPeer, Bob), CarolSeat = new(CarolPeer, Carol);

        public Online(Galaxy g)
        {
            Galaxy = g;
            Host = new GalaxyHost(g, Deliver);
            Host.Add(BobPeer, Bob);
            Host.Add(CarolPeer, Carol);
            Frames(30);
        }

        void Deliver(int peer, Message m)
        {
            var seat = peer == BobPeer ? BobSeat : CarolSeat;
            switch (Protocol.Decode(Protocol.Encode(m)))
            {
                case Message.Chart c: GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(c.Bytes)), seat.Replica); break;
                case Message.Map s:
                    seat.Largest = Math.Max(seat.Largest, s.Snapshot.Length);
                    Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(s.Snapshot)), seat.Replica));
                    break;
                case Message.Tidings t: GalaxySnapshot.ReadEvents(new BinaryReader(new MemoryStream(t.Events)), seat.Replica); break;
                case Message.Refused r: seat.Refusals.Add(r.Reason); break;
            }
            seat.Heard.AddRange(seat.Replica.Events);
            seat.Replica.Events.Clear();
        }

        public void Order(Seat from, GalaxyCommand c) => Host.Receive(from.Peer, ((Message.Plan)Protocol.Decode(Protocol.Encode(new Message.Plan(c)))).Command);

        public void Frames(int n)
        {
            for (var i = 0; i < n; i++)
            {
                Host.BeforeStep();
                StepGalaxy(Galaxy);
                Host.Collect(Galaxy.Events);
                Galaxy.Events.Clear();
                Host.Tick(1 / 60.0);
            }
        }
    }

    [Fact]
    public void Two_players_bargain_over_the_network_unseen_by_the_third()
    {
        var g = Three();
        g.Truces.Add(new Truce { A = Bob, B = Carol, Remaining = TruceTime });
        var (mine, his) = (Give(g, Bob), Give(g, Carol));
        g.Factions[Bob].Research[TechId.Weapons] = 1;
        var t = new Online(g);
        var size = t.CarolSeat.Largest;
        var terms = Of(200, [mine.Id, his.Id], [TechId.Weapons], [DealKind.Trade, DealKind.Vision]);
        Assert.True(CanBargain(t.BobSeat.Replica, Bob, Carol, terms).Ok);
        t.Order(t.BobSeat, new GalaxyCommand.ProposeBargain(Carol, terms));
        t.Frames(30);
        Assert.Empty(t.BobSeat.Refusals);
        var got = BargainOf(t.CarolSeat.Replica, Bob, Carol)!;
        Assert.Equal((200, 2, 1, 2), (got.Terms!.Credits, got.Terms.Planets.Length, got.Terms.Techs.Length, got.Terms.Accords.Length));
        Assert.True(Gives(got, mine.Id) && !Gives(got, his.Id) && Gives(got, TechId.Weapons));
        Assert.Contains(t.CarolSeat.Heard, e => e is DealOffered { Kind: DealKind.Bargain, Terms.Credits: 200 });
        Expect.Less(t.CarolSeat.Largest - size, 80);
        using (var s = new MemoryStream())
        {
            GalaxySnapshot.Write(g, Alice, new BinaryWriter(s), [new DealOffered(Bob, Carol, DealKind.Bargain, 0, false, Terms: terms)]);
            var host = new Galaxy();
            GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), host);
            s.Position = 0;
            GalaxySnapshot.Read(new BinaryReader(s), host);
            Assert.Empty(host.Offers);
            Assert.Empty(host.Events);
        }
        t.Order(t.CarolSeat, new GalaxyCommand.ProposeBargain(Bob, terms with { Credits = -400, Techs = [] }));
        t.Frames(30);
        Assert.Null(BargainOf(t.CarolSeat.Replica, Bob, Carol));
        var counter = BargainOf(t.BobSeat.Replica, Carol, Bob)!;
        Assert.True(counter.Counter);
        t.Order(t.CarolSeat, new GalaxyCommand.AnswerBargain(Bob, got.Id, true));
        t.Order(t.BobSeat, new GalaxyCommand.AnswerBargain(Carol, counter.Id, true));
        t.Frames(30);
        Assert.Equal(["L'offre n'est plus valable"], t.CarolSeat.Refusals);
        Assert.Equal((Carol, Bob), (mine.Owner!.Value, his.Owner!.Value));
        Assert.NotNull(PactOf(t.CarolSeat.Replica, DealKind.Trade, Bob, Carol));
        Assert.Empty(t.BobSeat.Replica.Offers);
    }

    [Fact]
    public void Bargains_made_and_withdrawn_over_and_over_are_held_back()
    {
        var t = new Online(Three());
        for (var i = 0; i < 300; i++)
        {
            t.Order(t.BobSeat, new GalaxyCommand.ProposeBargain(Alice, Of(10)));
            t.Order(t.BobSeat, new GalaxyCommand.WithdrawBargain(Alice));
            t.Frames(1);
        }
        Expect.Less(t.Galaxy.LastBargain, GalaxyHost.OfferBurst + 5 / GalaxyHost.OfferEvery + 1);
        Assert.Contains(GalaxyHost.TooManyOffers, t.BobSeat.Refusals);
    }
}
