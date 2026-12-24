// Victory by control (not in the web version): GalaxyControl.cs, and how the AIs take it.
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class ControlTests
{
    static readonly Side K = Faction.Klaed, N = Faction.Nairan, A = Faction.Nautolan;

    /// <summary>Three factions nobody plays, won by control or not; `teams` puts Kla'ed and Nairan together.</summary>
    static Galaxy Three(bool control = true, bool teams = false)
    {
        var g = CreateGalaxy([new Slot(K, Faction.Klaed, teams ? 1 : 0), new Slot(N, Faction.Nairan, teams ? 1 : 0), new Slot(A, Faction.Nautolan)],
            5, GalaxyGen.GenerateLayout(5, 3, MapSize.Small), errants: false, incidents: false, setup: new CampaignSetup(false, false, 0, Control: control));
        g.Player = K;
        return g;
    }

    /// <summary>`side` holds exactly `n` planets: free ones first, then its rivals', each of which keeps one.</summary>
    static void Give(Galaxy g, Side side, int n)
    {
        foreach (var p in g.Planets.Where(p => p.Owner == side).Skip(n).ToList()) p.Owner = null;
        var rivals = g.Planets.Where(p => p.Owner is not null && p.Owner != side).GroupBy(p => p.Owner).SelectMany(o => o.Skip(1));
        foreach (var p in g.Planets.Where(p => p.Owner is null).Concat(rivals).Take(n - g.Planets.Count(p => p.Owner == side)).ToList()) p.Owner = side;
        Assert.Equal(n, g.Planets.Count(p => p.Owner == side));
    }

    [Fact]
    public void Two_thirds_of_the_planets_held_five_minutes_win_with_rivals_still_standing()
    {
        var g = Three();
        var need = ControlPlanets(g);
        Assert.True(need * 3 >= g.Planets.Count * 2 && (need - 1) * 3 < g.Planets.Count * 2);
        Give(g, K, need - 1);
        RunGalaxy(g, 5);
        Assert.Null(g.Holder);
        Give(g, K, need);
        RunGalaxy(g, 1);
        Assert.True(Holds(g, K));
        Assert.False(Holds(g, N));
        Assert.Equal(new ControlChanged(K, true), Assert.Single(g.Events.OfType<ControlChanged>()));
        RunGalaxy(g, ControlTime - 5);
        Assert.Null(g.Winner);
        RunGalaxy(g, 6);
        Assert.Equal(K, g.Winner);
        Assert.True(WonByControl(g));
        Assert.True(Won(g, K));
        Assert.False(Won(g, N));
        Assert.False(g.Factions[N].Eliminated);
        Assert.Single(g.Events.OfType<GalaxyVictory>());
    }

    [Fact]
    public void Below_the_share_the_count_starts_again()
    {
        var g = Three();
        Give(g, K, ControlPlanets(g));
        RunGalaxy(g, ControlTime - 10);
        g.Events.Clear();
        Give(g, K, ControlPlanets(g) - 1);
        RunGalaxy(g, 1);
        Assert.Equal(new ControlChanged(K, false), Assert.Single(g.Events.OfType<ControlChanged>()));
        Assert.Equal((null, 0), (g.Holder, g.Held));
        Give(g, K, ControlPlanets(g));
        RunGalaxy(g, 60);
        Assert.Null(g.Winner);
        Assert.InRange(g.Held, 55, 61);
    }

    [Fact]
    public void Without_the_option_and_in_the_tutorial_only_elimination_wins()
    {
        var g = Three(control: false);
        Give(g, K, g.Planets.Count - 2);
        RunGalaxy(g, ControlTime + 10);
        Assert.Null(g.Holder);
        Assert.Null(g.Winner);
        Assert.False(TutorialGalaxy.Create().Control);
        Assert.False(CampaignSetup.None.Control);
    }

    [Fact]
    public void A_team_counts_together_and_an_alliance_signed_since_does_not()
    {
        var g = Three(teams: true);
        var need = ControlPlanets(g);
        Give(g, N, need / 2);
        Give(g, K, need - need / 2);
        RunGalaxy(g, 1);
        Assert.True(Holds(g, K) && Holds(g, N));
        Assert.Equal(need, TeamPlanets(g, N));
        var signed = Three();
        signed.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = K, B = N });
        Give(signed, N, need / 2);
        Give(signed, K, need - need / 2);
        RunGalaxy(signed, 1);
        Assert.True(Allies(signed, K, N));
        Assert.Null(signed.Holder);
    }

    [Fact]
    public void The_AIs_refuse_peace_to_the_holder_and_break_their_truce_with_it_after_a_warning()
    {
        var g = Three();
        // Nautolan has no AI: it would take planets back all along, the count and the warning starting over each time.
        g.Factions[N].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
        g.Truces.Add(new Truce { A = K, B = N, Remaining = TruceTime });
        RunGalaxy(g, 10);
        Assert.NotNull(TruceOf(g, K, N));
        Give(g, K, ControlPlanets(g));
        g.Events.Clear();
        RunGalaxy(g, 10);
        Assert.Contains(g.Events, e => e is AiSaid { What: Remark.Warning } s && s.From == N);
        Assert.NotNull(TruceOf(g, K, N));
        RunGalaxy(g, 40);
        Assert.Null(TruceOf(g, K, N));
        Assert.Contains(g.Events, e => e is TruceEnded t && t.BrokenBy == N);
        // At war with it already, another one neither signs a truce nor sells one.
        g.Factions[A].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
        Give(g, K, ControlPlanets(g));
        RunGalaxy(g, 0.2);
        Assert.Equal(GalaxyAi.Reason(DealWhy.Leader), GalaxyAi.AnswerTruce(g, A, K).Reason);
        Assert.Equal(GalaxyAi.Reason(DealWhy.Leader), GalaxyAi.AnswerDeal(g, A, K, DealKind.Tribute, 5000, false).Reason);
    }

    [Fact]
    public void A_save_and_a_replica_carry_the_count_and_an_older_or_forged_save_none()
    {
        var g = Three();
        Give(g, K, ControlPlanets(g));
        RunGalaxy(g, 100);
        var text = GalaxySave.Serialize(g, 1);
        var back = GalaxySave.Deserialize(text)!;
        Assert.Equal((true, g.Holder, g.Held), (back.Control, back.Holder, back.Held));
        var old = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
        foreach (var name in new[] { "control", "holder", "held" }) Assert.True(old.Remove(name));
        var loaded = GalaxySave.Deserialize(old.ToJsonString())!;
        Assert.Equal((false, null, 0), (loaded.Control, loaded.Holder, loaded.Held));
        (old["control"], old["holder"], old["held"]) = (true, 40, 1e300);
        loaded = GalaxySave.Deserialize(old.ToJsonString())!;
        Assert.Equal((true, null, 0), (loaded.Control, loaded.Holder, loaded.Held));
        // The replica, and the events that reach everyone.
        var events = new List<GalaxyEvent> { new ControlChanged(K, true), new ControlChanged(K, false) };
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, N, w, events, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.True(replica.Control);
        Assert.Equal(K, replica.Holder);
        Assert.Equal(g.Held, replica.Held, 2);
        Assert.Equal(events, replica.Events);
    }

    [Fact]
    public void The_lobby_plays_with_control_unless_told_otherwise()
    {
        var l = Lobby.Create(LobbyMode.Campaign, 3);
        Assert.True(l.Setup().Control);
        Assert.True(LobbyRules.Apply(l, Lobby.Host, true, new LobbyRequest.Settings(LobbySettings.Of(l) with { Control = false })));
        Assert.False(l.Setup().Control);
    }
}
