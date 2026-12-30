using System.Collections.Concurrent;
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class WarMeasureTests(ITestOutputHelper output)
{
    [Measure("WARS")]
    public void Measures_wars_of_a_player_played_by_the_AI()
    {
        var seeds = int.Parse(Environment.GetEnvironmentVariable("SEEDS") ?? "8");
        var signs = Environment.GetEnvironmentVariable("SIGNS") == "1";
        var plain = Environment.GetEnvironmentVariable("PLAIN") == "1";
        var lines = new ConcurrentBag<string>();
        Parallel.For(0, seeds * 2, i =>
        {
            var (players, seed) = (2 + i % 2, i / 2 * 7 + 1);
            Faction[] enemies = players == 2 ? [Faction.Nairan] : [Faction.Nairan, Faction.Nautolan];
            var g = CreateGalaxy(Faction.Klaed, enemies, true, seed, GalaxyGen.GenerateLayout(seed, players, MapSize.Medium));
            g.Player = (Faction)99;
            Side me = Faction.Klaed;
            var mine = new GalaxyAIState { Difficulty = Difficulty.Normal };
            var minds = g.Factions.Values.Where(f => f.Id != me).ToDictionary(f => f.Id, f => f.AI!);
            var first = new Dictionary<int, double>();
            var (claims, taken, sued, dictated, signed) = (0, 0, 0, 0, 0);
            var might = new List<string>();
            var (top, low) = (0.0, 0.0);
            while (g.Winner is null && g.Time < 3600)
            {
                g.Time += Step;
                g.Factions[me].AI = mine;
                foreach (var s in minds.Keys) g.Factions[s].AI = null;
                GalaxyAi.UpdateGalaxyAI(g, Step);
                g.Offers.RemoveAll(o => o.From == me);
                g.Factions[me].AI = null;
                foreach (var (s, m) in minds) g.Factions[s].AI = m;
                GalaxyAi.UpdateGalaxyAI(g, Step);
                foreach (var ev in g.Events.ToList())
                {
                    if (ev is DiploNews { Kind: NewsKind.Coveted }) claims++;
                    if (ev is DiploNews { Kind: NewsKind.ClaimLost }) taken++;
                    if (ev is not DealOffered { Terms: not null } o || o.From == me) continue;
                    if (WarScore(g, me, o.From) > 0) sued++;
                    else dictated++;
                    if (signs && BargainOf(g, o.From, me) is { } b && AnswerBargain(g, me, o.From, b.Id, true).Ok) signed++;
                }
                g.Events.Clear();
                if (plain) foreach (var w in g.Wars) (w.ClaimA, w.ClaimB) = (null, null);
                foreach (var m in new[] { 1, 5, 10, 15 }) if (g.Time >= m * 60 && might.Count < Array.IndexOf(new[] { 1, 5, 10, 15 }, m) + 1) might.Add($"{GalaxyAi.Might(g, me):0}");
                foreach (var w in g.Wars)
                {
                    var s = w.A == me ? w.Score : -w.Score;
                    (top, low) = (Math.Max(top, s), Math.Min(low, s));
                    foreach (var mark in new[] { 25, 35, 70, -25, -35, -70 }) if (mark > 0 ? s >= mark : s <= mark) first.TryAdd(mark, g.Time);
                }
                UpdateGalaxy(g, Step);
            }
            lines.Add($"{players}p seed {seed}: {g.Winner?.ToString() ?? "nul"} {g.Time / 60:0} min, haut {top:0}, bas {low:0}, {string.Join(" ", first.OrderBy(f => f.Value).Select(f => $"{f.Key}@{f.Value / 60:0}"))}; revendications {claims} prises {taken}; demandes {sued} dictées {dictated} signées {signed} ; puissance {string.Join("/", might)}");
        });
        foreach (var l in lines.Order()) output.WriteLine(l);
    }
}
