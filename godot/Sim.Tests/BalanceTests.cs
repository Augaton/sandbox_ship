// Port of tests/balance/duel.ts: every pair of factions fights many skirmishes, both AIs on
// normal difficulty, each side taking each start in turn. Prints win rates, game lengths and
// what got built. A measure, not a check, and a long one: it only runs when asked,
//   BALANCE=1 dotnet test Sim.Tests --filter Balance --logger "console;verbosity=detailed"
// TERRAIN=light or dense: the same games on that battle terrain (none by default). RAID=1: with
// the raid's colossus, as the lobby has it by default. SEEDS=N: N seeds instead of 6.
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;

namespace SandboxShip.Sim.Tests;

public class BalanceTests(ITestOutputHelper output)
{
    /// <summary>Seeds per pair of races and side: SEEDS=N, 6 by default (36 games).</summary>
    static readonly int Seeds = int.TryParse(Environment.GetEnvironmentVariable("SEEDS"), out var n) && n > 0 ? n : 6;
    // An hour and a half: dearer station levels make games longer than in the web version (30 min there).
    const double Limit = 90 * 60;
    const double Dt = 1.0 / 30;
    /// <summary>The terrain of every measured game: TERRAIN=none|light|dense, none by default.</summary>
    internal static readonly TerrainDensity Terrain =
        Enum.TryParse<TerrainDensity>(Environment.GetEnvironmentVariable("TERRAIN"), true, out var t) ? t : TerrainDensity.None;
    /// <summary>Whether every measured game has the raid's colossus, where its mode allows one: RAID=1.</summary>
    internal static readonly bool Raid = Environment.GetEnvironmentVariable("RAID") == "1";
    internal static readonly bool Events = Environment.GetEnvironmentVariable("EVENTS") == "1";

    [Measure("BALANCE")]
    public void Measures_the_factions_against_each_other()
    {
        var wins = Factions.Founders.ToDictionary(f => f, _ => 0);
        var games = Factions.Founders.ToDictionary(f => f, _ => 0);
        var lengths = new List<double>();
        var built = new Dictionary<string, int>();
        var draws = 0;
        var pace = new Pace();
        var pairs = from a in Factions.Founders from b in Factions.Founders where a != b from seed in Enumerable.Range(1, Seeds) select (a, b, seed);
        var played = pairs.AsParallel().AsOrdered().Select(p => Play(p.a, p.b, p.seed)).ToList();
        foreach (var (a, b, seed, winner, time, made, tracks) in played)
        {
            foreach (var track in tracks) pace.Add(track);
            foreach (var (k, n) in made) built[k] = built.GetValueOrDefault(k) + n;
            games[a]++;
            games[b]++;
            if (winner is Faction won)
            {
                wins[won]++;
                lengths.Add(time);
            }
            else draws++;
            output.WriteLine($"{a} contre {b}, graine {seed}: {winner?.ToString() ?? "nul"} en {Js.Round(time / 60)} min");
        }
        output.WriteLine("--- victoires ---");
        foreach (var f in Factions.Founders) output.WriteLine($"{f}: {wins[f]} / {games[f]} ({Js.Round(100.0 * wins[f] / games[f])} %)");
        output.WriteLine($"nuls ({Limit / 60} min sans vainqueur): {draws}");
        lengths.Sort();
        if (lengths.Count > 0)
            output.WriteLine($"durée: médiane {Js.Round(lengths[lengths.Count / 2] / 60)} min, de {Js.Round(lengths[0] / 60)} à {Js.Round(lengths[^1] / 60)} min");
        pace.Write(output);
        output.WriteLine("construits: " + string.Join(", ", built.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
    }

    /// <summary>One skirmish between two AIs: who won, when, what got built and how fast each side grew.</summary>
    static (Faction A, Faction B, int Seed, Faction? Winner, double Time, Dictionary<string, int> Built, List<Pace.Track> Tracks) Play(Faction a, Faction b, int seed)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Player = a, Enemies = [b], EnemyAI = true, Seed = seed * 101, Terrain = Terrain, Raid = Raid, Events = Events });
        w.Factions[a].AI = Worlds.NewAI();
        w.Factions[a].AutoAbilities = true;
        var tracks = new Dictionary<Side, Pace.Track> { [a] = new(), [b] = new() };
        var built = new Dictionary<string, int>();
        var seen = new HashSet<int>();
        while (w.Winner is null && w.Time < Limit)
        {
            Steps.StepWorld(w, Dt);
            foreach (var (side, track) in tracks)
                if (Worlds.StationOf(w, side) is { } station) track.Station(station.Level, w.Time);
            foreach (var e in w.Entities)
            {
                if (e.Kind != EntityKind.Ship || e.Launched || e.Pod || !seen.Add(e.Id)) continue;
                if (e.Hero is null && tracks.TryGetValue(e.Side, out var track)) track.Ship(e.Cls, w.Time);
                var k = e.Hero is HeroId h ? $"héros {h}" : e.Type;
                built[k] = built.GetValueOrDefault(k) + 1;
            }
            w.Events.Clear();
        }
        return (a, b, seed, w.Winner is Side won ? Worlds.RaceOf(w, won) : null, w.Time, built, [.. tracks.Values]);
    }
}
