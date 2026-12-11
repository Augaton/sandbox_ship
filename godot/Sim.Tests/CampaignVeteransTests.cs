// Veterans in the campaign, a rule of this version only: a fleet keeps its ships' ranks from one
// battle to the next, its rookies fall first, ships that leave it take its best (or its rookies,
// if so ordered), a military academy builds veterans, the outlook of a battle counts the
// veterans still waiting to come in, and saves and snapshots carry them.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class CampaignVeteransTests
{
    static readonly int West = GalaxyMap.Capitals[0];

    static Galaxy Quiet() => CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false);

    static (int, int, int) ByRank(RankCounts r, ShipClass c) => (r.Of(c, 1), r.Of(c, 2), r.Of(c, 3));

    static byte[] Bytes(GalaxyCommand c)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) Commands.Write(w, c);
        return ms.ToArray();
    }

    static Fleet Home(Galaxy g) => FleetsAt(g, West, Faction.Klaed)[0];

    static RankCounts Ranks(ShipClass c, params int[] byRank)
    {
        var r = new RankCounts();
        for (var i = 0; i < byRank.Length; i++) r.Add(c, i + 1, byRank[i]);
        return r;
    }

    [Fact]
    public void Losses_take_rookies_first_and_ships_leaving_take_the_best()
    {
        var r = Ranks(ShipClass.Frigate, 1, 1, 1);
        // Five frigates, three veterans: two lost are rookies.
        r.Fit(new ShipCounts { [ShipClass.Frigate] = 3 });
        Assert.Equal((1, 1, 1), (r.Of(ShipClass.Frigate, 1), r.Of(ShipClass.Frigate, 2), r.Of(ShipClass.Frigate, 3)));
        // One more lost: the lowest veteran.
        r.Fit(new ShipCounts { [ShipClass.Frigate] = 2 });
        Assert.Equal((0, 1, 1), (r.Of(ShipClass.Frigate, 1), r.Of(ShipClass.Frigate, 2), r.Of(ShipClass.Frigate, 3)));
        var taken = r.Take(new ShipCounts { [ShipClass.Frigate] = 1 });
        Assert.Equal(1, taken.Of(ShipClass.Frigate, 3));
        Assert.Equal((0, 1, 0), (r.Of(ShipClass.Frigate, 1), r.Of(ShipClass.Frigate, 2), r.Of(ShipClass.Frigate, 3)));
        // Forged counts read as none.
        var forged = new RankCounts { [ShipClass.Scout] = [-4, 2, 1, 9, 9] };
        Assert.Equal(3, forged.Of(ShipClass.Scout));
        forged.Fit(new ShipCounts());
        Assert.Empty(forged);
    }

    [Fact]
    public void A_fleet_s_veterans_come_into_battle_with_their_rank_the_best_first()
    {
        var side = new BattleSide { Side = Faction.Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 4 }, Ranks = Ranks(ShipClass.Frigate, 0, 1, 2) };
        var w = Battle.CreatePlanetBattle(side, new BattleSide { Side = Faction.Nairan, Ships = new ShipCounts { [ShipClass.Scout] = 1 } }, PlanetDefense.None);
        var frigates = w.Entities.Where(e => e.Side == Faction.Klaed && e.Kind == EntityKind.Ship).ToList();
        Assert.Equal([3, 3, 2, 0], frigates.Select(e => e.Rank));
        Assert.Empty(w.Events.OfType<Promoted>());
        var back = Veterans.Survivors(w, Faction.Klaed);
        Assert.Equal((0, 1, 2), (back.Of(ShipClass.Frigate, 1), back.Of(ShipClass.Frigate, 2), back.Of(ShipClass.Frigate, 3)));
    }

    [Fact]
    public void Ranks_earned_in_a_campaign_battle_go_back_to_the_fleet()
    {
        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First();
        var battle = new BattleSide { Side = Faction.Klaed, Ships = f.Ships.Clone() };
        var w = Battle.CreatePlanetBattle(battle, new BattleSide { Side = Faction.Nairan }, PlanetDefense.None);
        var veteran = w.Entities.First(e => e.Side == Faction.Klaed && e.Kind == EntityKind.Ship && e.Cls == cls);
        Veterans.Promote(w, veteran, 2);
        var other = g.Planets.First(p => p.Id != West && p.Owner is null).Id;
        f.BattleId = 99;
        g.Battles.Add(new GalaxyBattle { Id = 99, PlanetId = West, Attacker = Faction.Nairan, Defender = Faction.Klaed, From = other, World = w });
        ConcludeBattle(g, 99, BattleResult.Defender);
        var home = Home(g);
        Assert.Equal(1, home.Ranks.Of(cls, 2));
    }

    [Fact]
    public void Ships_sent_away_from_a_fleet_take_its_best_and_fleets_that_meet_pool_theirs()
    {
        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First(c => f.Ships.Of(c) >= 2);
        f.Ranks = Ranks(cls, 1, 0, 1);
        var dest = FindPath(g, West, GalaxyMap.Capitals[1])![1];
        Assert.True(SendFleet(g, f.Id, dest, new ShipCounts { [cls] = 1 }).Ok);
        var gone = g.Fleets.Values.Single(x => x.Side == Faction.Klaed && x.Id != f.Id);
        Assert.Equal(1, gone.Ranks.Of(cls, 3));
        Assert.Equal((1, 0), (f.Ranks.Of(cls, 1), f.Ranks.Of(cls, 3)));
        // Back together, the veterans are one fleet's again.
        AddShipsAt(g, Faction.Klaed, West, gone.Ships, null, 1, gone.Ranks);
        Assert.Equal((1, 1), (f.Ranks.Of(cls, 1), f.Ranks.Of(cls, 3)));
    }

    [Fact]
    public void Veterans_are_saved_and_a_save_from_before_them_still_loads()
    {
        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First();
        f.Ranks = Ranks(cls, 0, 1);
        var text = GalaxySave.Serialize(g, 1);
        var back = GalaxySave.Deserialize(text)!;
        Assert.Equal(1, back.Fleets[f.Id].Ranks.Of(cls, 2));
        // The same save without the field, as older versions wrote it.
        var node = System.Text.Json.Nodes.JsonNode.Parse(text)!;
        foreach (var fleet in node["fleets"]!.AsArray()) Assert.True(fleet!.AsObject().Remove("ranks"));
        var old = GalaxySave.Deserialize(node.ToJsonString())!;
        Assert.Empty(old.Fleets[f.Id].Ranks);
        Assert.Equal(f.Ships.Of(cls), old.Fleets[f.Id].Ships.Of(cls));
    }

    [Fact]
    public void Ships_sent_away_with_their_rookies_first_leave_the_veterans_behind()
    {
        const ShipClass F = ShipClass.Frigate;
        // Five frigates: one of each rank, two rookies.
        var r = Ranks(F, 1, 1, 1);
        var five = new ShipCounts { [F] = 5 };
        Assert.Empty(r.Clone().Take(new ShipCounts { [F] = 2 }, false, five));
        // Past the rookies, the lowest ranks go first.
        var rest = r.Clone();
        Assert.Equal((1, 1, 0), ByRank(rest.Take(new ShipCounts { [F] = 4 }, false, five), F));
        Assert.Equal((0, 0, 1), ByRank(rest, F));
        // Best first, as before.
        Assert.Equal((0, 1, 1), ByRank(r.Clone().Take(new ShipCounts { [F] = 2 }, true, five), F));
        Assert.Throws<ArgumentNullException>(() => r.Take(five, false));

        // The order carries the choice; the usual one keeps the bytes it had, which still read as best first.
        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First(c => f.Ships.Of(c) >= 2);
        f.Ranks = Ranks(cls, 0, 0, 1);
        var dest = FindPath(g, West, GalaxyMap.Capitals[1])![1];
        var one = new ShipCounts { [cls] = 1 };
        Assert.Equal(1, Bytes(new GalaxyCommand.SendFleet(f.Id, dest, one))[0]);
        var usual = Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Bytes(new GalaxyCommand.SendFleet(f.Id, dest, one)))));
        Assert.True(Assert.IsType<GalaxyCommand.SendFleet>(usual).BestFirst);
        var read = Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Bytes(new GalaxyCommand.SendFleet(f.Id, dest, one, BestFirst: false)))));
        Assert.False(Assert.IsType<GalaxyCommand.SendFleet>(read).BestFirst);
        Assert.True(Commands.Apply(g, Faction.Klaed, read).Ok);
        var gone = g.Fleets.Values.Single(x => x.Side == Faction.Klaed && x.Id != f.Id);
        Assert.Empty(gone.Ranks);
        Assert.Equal(1, f.Ranks.Of(cls, 3));
    }

    [Fact]
    public void A_military_academy_s_ships_come_out_at_rank_1_and_its_heroes_as_they_are()
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        var home = g.Planets[West];
        home.Academy = 1;
        g.Factions[Faction.Klaed].Credits = 100000;
        var f = Home(g);
        var ace = new HeroId(Faction.Klaed, HeroRole.Ace);
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.Ship(ShipClass.Frigate)).Ok);
        // A squadron: each of its craft.
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.Ship(ShipClass.Fighter)).Ok);
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.HeroOf(ace)).Ok);
        for (var t = 0.0; t < 300 && home.Units.Count > 0; t += Step) StepGalaxy(g);
        Assert.Empty(home.Units);
        Assert.Equal((1, 0, 0), ByRank(f.Ranks, ShipClass.Frigate));
        Assert.Equal((4, 0, 0), ByRank(f.Ranks, ShipClass.Fighter));
        Assert.Equal(5, f.Ranks.Total());
        Assert.Contains(ace, f.Heroes);

        // With a rally point, the ships leave as a fleet of their own, with their rank.
        var next = Neighbours(g, West)[0];
        Assert.True(SetRally(g, Faction.Klaed, West, next).Ok);
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.Ship(ShipClass.Frigate)).Ok);
        for (var t = 0.0; t < 120 && home.Units.Count > 0; t += Step) StepGalaxy(g);
        var sent = g.Fleets.Values.Single(x => x.Side == Faction.Klaed && x.Id != f.Id);
        Assert.Equal((1, 0, 0), ByRank(sent.Ranks, ShipClass.Frigate));

        // Anywhere else, rookies.
        home.Academy = 0;
        Assert.True(SetRally(g, Faction.Klaed, West, null).Ok);
        var frigates = f.Ships.Of(ShipClass.Frigate);
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.Ship(ShipClass.Frigate)).Ok);
        for (var t = 0.0; t < 120 && home.Units.Count > 0; t += Step) StepGalaxy(g);
        Assert.Equal(frigates + 1, f.Ships.Of(ShipClass.Frigate));
        Assert.Equal((1, 0, 0), ByRank(f.Ranks, ShipClass.Frigate));
    }

    [Fact]
    public void Veterans_count_for_the_outlook_of_a_campaign_battle()
    {
        // Elite or rookies, the same fleet: the edge of rank 3 shows in the power.
        double PowerOf(int elites)
        {
            var ships = new ShipCounts { [ShipClass.Frigate] = 20, [ShipClass.Battlecruiser] = 4 };
            var ranks = Ranks(ShipClass.Frigate, 0, 0, elites);
            ranks.AddAll(Ranks(ShipClass.Battlecruiser, 0, 0, Math.Min(4, elites)));
            var w = Battle.CreatePlanetBattle(new BattleSide { Side = Faction.Klaed, Ships = ships, Ranks = ranks },
                new BattleSide { Side = Faction.Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 20 } }, new PlanetDefense { Station = 1 });
            return Battle.Power(w, Faction.Klaed, Faction.Nairan);
        }
        // Rank 3: 15 % more damage and hull, but neither the shields nor the turrets' hull grow: 1.24 here.
        Expect.Greater(PowerOf(20) / PowerOf(0), 1.2);
    }

    [Fact]
    public void A_battle_prompt_and_a_snapshot_tell_the_veterans_of_each_side()
    {
        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First();
        f.Ranks = Ranks(cls, 1, 0, 1);
        var foe = FleetsAt(g, GalaxyMap.Capitals[1], Faction.Nairan)[0];
        var other = foe.Ships.Keys.First();
        foe.Ranks = Ranks(other, 0, 1);
        var w = Battle.CreatePlanetBattle(new BattleSide { Side = Faction.Klaed, Ships = f.Ships.Clone(), Ranks = f.Ranks.Clone() },
            new BattleSide { Side = Faction.Nairan, Ships = foe.Ships.Clone(), Ranks = foe.Ranks.Clone() }, PlanetDefense.None);
        var b = new GalaxyBattle { Id = 50, PlanetId = GalaxyMap.Capitals[1], Attacker = Faction.Klaed, Defender = Faction.Nairan, From = West, World = w };
        g.Battles.Add(b);
        f.BattleId = foe.BattleId = 50;
        Assert.Equal((1, 0, 1), ByRank(ForceOf(b, Faction.Klaed).Ranks, cls));
        Assert.Equal((0, 1, 0), ByRank(ForceOf(b, Faction.Nairan).Ranks, other));

        // Over the network: the fleets' veterans and the battle's, as the host knows them.
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms)) GalaxySnapshot.Write(g, Faction.Klaed, bw, [], null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal((1, 0, 1), ByRank(replica.Fleets[f.Id].Ranks, cls));
        var seen = replica.Battles.Single();
        Assert.Equal((1, 0, 1), ByRank(ForceOf(seen, Faction.Klaed).Ranks, cls));
        Assert.Equal((0, 1, 0), ByRank(ForceOf(seen, Faction.Nairan).Ranks, other));
    }

    [Fact]
    public void An_academy_is_saved_and_forged_veterans_beyond_the_ships_are_dropped_on_loading()
    {
        var g = Quiet();
        var orin = g.Planets.First(p => p.Owner is null);
        orin.Academy = 2;
        var f = Home(g);
        var cls = f.Ships.Keys.First();
        var text = GalaxySave.Serialize(g, 1);
        Assert.Equal(2, GalaxySave.Deserialize(text)!.Planets[orin.Id].Academy);
        // More veterans than ships, as a forged save may claim.
        f.Ranks = Ranks(cls, 0, 0, f.Ships.Of(cls) + 5);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g, 1))!;
        Assert.Equal(f.Ships.Of(cls), back.Fleets[f.Id].Ranks.Of(cls, 3));
    }

    [Fact]
    public void A_version_1_save_that_names_the_academy_as_a_special_loads_with_the_building_at_level_1()
    {
        var g = Quiet();
        var orin = g.Planets.First(p => p.Owner is null);
        var other = g.Planets.Last(p => p.Owner is null && p.Id != orin.Id);
        orin.Special = PlanetSpecial.Academy;
        other.Special = PlanetSpecial.Relay;
        var text = GalaxySave.Serialize(g, 1);
        Assert.Contains("\"academy\"", text);
        var old = text.Replace("\"version\":2", "\"version\":1");
        Assert.NotEqual(text, old);
        var back = GalaxySave.Deserialize(old)!;
        Assert.Null(back.Planets[orin.Id].Special);
        Assert.Equal(1, back.Planets[orin.Id].Academy);
        Assert.Equal(PlanetSpecial.Relay, back.Planets[other.Id].Special);
        Assert.Equal(0, back.Planets[other.Id].Academy);
        // A version 2 save that still names it (forged) reads the same way, and a newer one is not read.
        Assert.Equal(1, GalaxySave.Deserialize(text)!.Planets[orin.Id].Academy);
        Assert.Null(GalaxySave.Deserialize(text.Replace("\"version\":2", "\"version\":3")));
        // The number of the special is unchanged, as the wire writes it.
        Assert.Equal(7, (int)PlanetSpecial.Academy);
    }

    [Fact]
    public void Veterans_too_many_to_add_up_still_fit_the_ships()
    {
        // Two ranks of int.MaxValue each once added up to -2: Fit saw fewer veterans than ships and
        // left them all, in a save, a snapshot or the reserve of a battle.
        var r = Ranks(ShipClass.Frigate, int.MaxValue, int.MaxValue, 1);
        Assert.Equal(int.MaxValue, r.Of(ShipClass.Frigate));
        Assert.Equal(int.MaxValue, r.Total());
        r.Add(ShipClass.Frigate, 1, int.MaxValue);
        Assert.Equal(int.MaxValue, r.Of(ShipClass.Frigate, 1));
        r.Fit(new ShipCounts { [ShipClass.Frigate] = 3 });
        Assert.Equal((0, 2, 1), ByRank(r, ShipClass.Frigate));
        // Ships below zero, as a forged save may count them: no veterans.
        r.Fit(new ShipCounts { [ShipClass.Frigate] = int.MinValue });
        Assert.Equal(0, r.Of(ShipClass.Frigate));

        var g = Quiet();
        var f = Home(g);
        var cls = f.Ships.Keys.First();
        f.Ranks = Ranks(cls, int.MaxValue, int.MaxValue);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g, 1))!;
        Assert.Equal(f.Ships.Of(cls), back.Fleets[f.Id].Ranks.Of(cls));
    }
}
