// Port of tests/ai.test.ts.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class AiTests
{
    static World Skirmish(int seed) =>
        Scenario.CreateSkirmish(new SkirmishOptions { Player = Faction.Klaed, Enemies = [Faction.Nairan], EnemyAI = true, Seed = seed });

    [Fact]
    public void Its_choices_draw_from_their_own_stream()
    {
        var w = Skirmish(5);
        var before = w.Seed;
        for (var i = 0; i < 50; i++) Ai.PickShip(w, w.Factions[Faction.Nairan], StationOf(w, Faction.Nairan)!);
        Assert.Equal(before, w.Seed);
        // Saved with the battle, or the AI would start its draws over at every load.
        Assert.NotEqual(0, w.AiSeed);
        Assert.Equal(w.AiSeed, StateWire.Read<World>(StateWire.Write(w)).AiSeed);
    }

    [Fact]
    public void Counters_what_it_has_seen_flak_frigates_against_swarms_torpedoes_against_big_hulls()
    {
        var w = Skirmish(5);
        var f = w.Factions[Faction.Nairan];
        var station = StationOf(w, Faction.Nairan)!;
        station.Level = 3;
        double Share(ShipClass cls)
        {
            // The weights give 0.105 more frigates and 0.11 more torpedoes; this many draws leave chance 0.006 or so.
            const int draws = 10_000;
            var n = 0;
            for (var i = 0; i < draws; i++) if (Ai.PickShip(w, f, station) == cls) n++;
            return n / (double)draws;
        }
        var frigates = Share(ShipClass.Frigate);
        var torpedoes = Share(ShipClass.Torpedo);
        f.AI!.Intel.Small = 10;
        Expect.Greater(Share(ShipClass.Frigate), frigates + 0.08);
        f.AI!.Intel.Small = 0;
        f.AI!.Intel.Large = 3;
        Expect.Greater(Share(ShipClass.Torpedo), torpedoes + 0.08);
    }

    [Fact]
    public void Ships_jammed_on_their_way_to_the_rally_point_leave_with_the_wave()
    {
        var w = Skirmish(5);
        var f = w.Factions[Faction.Nairan];
        var station = StationOf(w, Faction.Nairan)!;
        f.AI!.WaveValue = 1000;
        var ships = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Faction.Nairan, ShipClass.Frigate, station.X - 300 - i * 70, station.Y)).ToList();
        foreach (var e in ships) e.Order = Order.Move(0, 0);
        Run(w, 3, 1.0 / 30);
        Assert.All(ships, e => Assert.Equal(OrderType.AttackMove, e.Order?.Type));
    }

    [Fact]
    public void Builds_an_economy_and_a_fleet()
    {
        var w = Skirmish(7);
        // Thirteen minutes, not three as in the web version: upgrades cost far more here, and the AI
        // gets there in 10 to 12 minutes (6 to 8 before 2026-12-26).
        Run(w, 780, 1.0 / 30);
        var own = w.Entities.Where(e => e.Side == Faction.Nairan).ToList();
        Assert.True(own.Count(e => e.Type == "mine") >= 2);
        Expect.Greater(w.Entities.Get(w.Factions[Faction.Nairan].StationId)!.Level, 1);
        Expect.Greater(own.Count(e => e.Kind == EntityKind.Ship && e.Type != "fighter" && e.Type != "bomber"), 0);
    }

    [Fact]
    public void Destroys_a_passive_opponent()
    {
        var w = Skirmish(1);
        for (var minute = 0; minute < 25 && w.Winner is null; minute++) Run(w, 60, 1.0 / 30);
        Assert.Equal(Faction.Nairan, w.Winner);
    }

    [Fact]
    public void Two_AIs_fight_without_breaking_the_simulation()
    {
        var w = Skirmish(3);
        w.Factions[Faction.Klaed].AI = NewAI();
        // The first waves meet at 9 to 12 minutes (7 to 9 before 2026-12-26).
        Run(w, 780, 1.0 / 30);
        foreach (var e in w.Entities)
        {
            Assert.True(double.IsFinite(e.X) && double.IsFinite(e.Y) && double.IsFinite(e.Hull));
        }
        Expect.Greater(w.Events.OfType<Destroyed>().Count(), 10);
        Expect.Less(w.Entities.Count, 400);
    }
}
