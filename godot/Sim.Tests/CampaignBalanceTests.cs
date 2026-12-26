// AI-only campaigns at every galaxy size, with two and three factions: how many reach a winner
// within the hour, and how long they take. A measure, not a check, and a long one: it only
// runs when asked,
//   CAMPAIGN=1 dotnet test Sim.Tests --filter CampaignBalance --logger "console;verbosity=detailed"
// CAP=low|high sets the empires' fleet cap (Normal by default), NOMADS=1|2 the nomad camps, CONTROL=1 the victory by control. It also tells how
// big the fleets got: the empire's points and ships at most, the biggest single fleet, the share of small craft.
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class CampaignBalanceTests(ITestOutputHelper output)
{
    static readonly int Seeds = int.Parse(Environment.GetEnvironmentVariable("SEEDS") ?? "6");
    const double Limit = 60 * 60;

    /// <summary>The benches' galaxies, without the lobby's rules: with the nomad camps when NOMADS is set, to measure what they change.</summary>
    internal static CampaignSetup? BenchSetup
    {
        get
        {
            var nomads = Environment.GetEnvironmentVariable("NOMADS");
            var cap = Environment.GetEnvironmentVariable("CAP") is { } named ? Enum.Parse<FleetCap>(named, true) : (FleetCap?)null;
            var control = Environment.GetEnvironmentVariable("CONTROL") == "1";
            if (nomads is null && cap is null && !control) return null;
            return new CampaignSetup(false, false, 0, cap ?? FleetCap.Normal, nomads is null ? NomadLevel.Off : nomads == "2" ? NomadLevel.Many : NomadLevel.Few, control);
        }
    }

    [Measure("CAMPAIGN")]
    public void Measures_AI_only_campaigns()
    {
        var runs = (from size in new[] { MapSize.Small, MapSize.Medium, MapSize.Large }
                    from players in new[] { 2, 3 }
                    from seed in Enumerable.Range(1, Seeds)
                    select (Size: size, Players: players, Seed: seed * 7 + 1)).ToList();
        var results = new (Faction? Winner, double Time, int Truces, int Incidents, double Points, int Ships, int Biggest, double Small)[runs.Count];
        // Raids over all the runs: announced against anyone, pillaged, repelled, credits taken and taken back.
        long raids = 0, pillaged = 0, repelled = 0, taken = 0, salvaged = 0;
        // Fleets raids held over all the runs: captured, freed again, carried off (events, then ships), and the campaigns that saw a capture.
        long heldBy = 0, freedBy = 0, carriedBy = 0, heldShips = 0, freedShips = 0, carriedShips = 0, heldGames = 0;
        // Ghosts over all the runs: stealth cruisers built, missions done by kind, ghosts found out (by a roll or a sweep), sweeps paid and what they found, recalls.
        long built = 0, spotted = 0, swept = 0, sweeps = 0, found = 0, recalled = 0;
        var missions = new long[Enum.GetValues<GhostMission>().Length];
        // The ancient researches over all the runs: probes, digs (taken, lost), studies, institutes, shots; campaigns with a shot and those where
        // the first to shoot won; campaigns where a Sentinel flew.
        long probes = 0, digs = 0, lost = 0, studies = 0, shots = 0, shotGames = 0, firstWon = 0, sentinelGames = 0, instituteGames = 0;
        var pace = new Pace();
        Parallel.For(0, runs.Count, i =>
        {
            var (size, players, seed) = runs[i];
            var tracks = new Dictionary<Side, Pace.Track>();
            Faction[] enemies = players == 2 ? [Faction.Nairan] : [Faction.Nairan, Faction.Nautolan];
            var g = CreateGalaxy(Faction.Klaed, enemies, true, seed, GalaxyGen.GenerateLayout(seed, players, size), setup: BenchSetup);
            g.Player = (Faction)99;
            g.Factions[Faction.Klaed].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
            var truces = 0;
            var incidents = 0;
            Side? firstShooter = null;
            var sawSentinel = false;
            var institutes = new HashSet<Side>();
            double points = 0, small = 0, crafts = 0;
            var sawCapture = false;
            int ships = 0, biggest = 0;
            while (g.Winner is null && g.Time < Limit)
            {
                RunGalaxy(g, 10);
                truces += g.Events.Count(e => e is TruceSigned);
                incidents += g.Events.Count(e => e is IncidentStarted);
                Interlocked.Add(ref raids, g.Events.Count(e => e is IncidentStarted { Kind: IncidentKind.WarBand }));
                Interlocked.Add(ref probes, g.Events.Count(e => e is RuinsProbed));
                Interlocked.Add(ref digs, g.Events.Count(e => e is RuinsDug));
                Interlocked.Add(ref lost, g.Events.Count(e => e is DigLost));
                Interlocked.Add(ref studies, g.Events.Count(e => e is StudyDone));
                foreach (var shot in g.Events.OfType<AncientFired>())
                {
                    Interlocked.Increment(ref shots);
                    firstShooter ??= shot.Side;
                }
                sawSentinel |= g.Fleets.Values.Any(f => f.Ships.Of(ShipClass.Sentinel) > 0);
                foreach (var p in g.Planets) if (p.Institute > 0 && p.Owner is Side holder) institutes.Add(holder);
                foreach (var h in g.Events.OfType<FleetHeld>())
                {
                    sawCapture |= h.Fate == HeldFate.Captured;
                    switch (h.Fate)
                    {
                        case HeldFate.Captured: Interlocked.Increment(ref heldBy); Interlocked.Add(ref heldShips, h.Count); break;
                        case HeldFate.Freed: Interlocked.Increment(ref freedBy); Interlocked.Add(ref freedShips, h.Count); break;
                        default: Interlocked.Increment(ref carriedBy); Interlocked.Add(ref carriedShips, h.Count); break;
                    }
                }
                foreach (var e in g.Events.OfType<IncidentEnded>().Where(e => e.Kind == IncidentKind.WarBand))
                {
                    Interlocked.Increment(ref e.Repelled ? ref repelled : ref pillaged);
                    Interlocked.Add(ref e.Repelled ? ref salvaged : ref taken, (long)e.Credits);
                }
                foreach (var e in g.Events)
                {
                    switch (e)
                    {
                        case PlanetBuilt b when b.What.Contains("furtif", StringComparison.OrdinalIgnoreCase): Interlocked.Increment(ref built); break;
                        case GhostMissionDone d: Interlocked.Increment(ref missions[(int)d.Mission]); break;
                        case GhostSpotted s: Interlocked.Increment(ref s.Swept ? ref swept : ref spotted); break;
                        case GhostSwept w: Interlocked.Increment(ref sweeps); Interlocked.Add(ref found, w.Found); break;
                        case GhostRecalled: Interlocked.Increment(ref recalled); break;
                    }
                }
                g.Events.Clear();
                foreach (var side in g.Factions.Keys)
                {
                    if (!tracks.TryGetValue(side, out var track)) tracks[side] = track = new();
                    foreach (var p in g.Planets) if (p.Owner == side) track.Station(p.Station, g.Time);
                    foreach (var f in g.Fleets.Values.Where(f => f.Side == side)) foreach (var (cls, _) in f.Ships) track.Ship(cls, g.Time);
                    points = Math.Max(points, FleetPoints(g, side));
                    ships = Math.Max(ships, g.Fleets.Values.Where(f => f.Side == side).Sum(f => Battle.CountShips(f.Ships)));
                }
                foreach (var f in g.Fleets.Values.Where(f => g.Factions.ContainsKey(f.Side)))
                {
                    biggest = Math.Max(biggest, Battle.CountShips(f.Ships));
                    foreach (var (cls, n) in f.Ships)
                    {
                        crafts += n;
                        if (Ships.Defs[cls].Size == SizeClass.Small) small += n;
                    }
                }
            }
            results[i] = (g.Winner is Side won ? RaceOf(g, won) : null, g.Time, truces, incidents, points, ships, biggest, crafts > 0 ? small / crafts : 0);
            foreach (var track in tracks.Values) pace.Add(track);
            if (firstShooter is not null)
            {
                Interlocked.Increment(ref shotGames);
                if (g.Winner == firstShooter) Interlocked.Increment(ref firstWon);
            }
            if (sawSentinel) Interlocked.Increment(ref sentinelGames);
            if (sawCapture) Interlocked.Increment(ref heldGames);
            if (institutes.Count > 0) Interlocked.Increment(ref instituteGames);
        });
        var lengths = new List<double>();
        for (var i = 0; i < runs.Count; i++)
        {
            var (size, players, seed) = runs[i];
            var (winner, time, truces, incidents, points, ships, biggest, small) = results[i];
            output.WriteLine($"{size} à {players}, graine {seed}: {winner?.ToString() ?? "aucun vainqueur"} en {Js.Round(time / 60)} min, "
                + $"{truces} trêve(s), {incidents} événement(s) ; au plus {points:0} points, {ships} vaisseaux, flotte de {biggest}, petits appareils {small:P0}");
            if (winner is not null) lengths.Add(time);
        }
        lengths.Sort();
        output.WriteLine($"raids : {raids} annoncés, {pillaged} pillages ({taken} cr pris), {repelled} repoussés ({salvaged} cr repris), sur {runs.Count} campagnes");
        output.WriteLine($"captures : {heldBy} flottes capturées ({heldShips} vaisseaux), {freedBy} reprises ({freedShips}), {carriedBy} emmenées ({carriedShips}), dans {heldGames} campagnes sur {runs.Count}");
        output.WriteLine($"fantômes : {built} croiseurs furtifs finis, missions {string.Join(", ", Enum.GetValues<GhostMission>().Skip(1).Select(m => $"{m} {missions[(int)m]}"))}, "
            + $"{spotted} repérés par un tirage, {swept} par un balayage ({sweeps} balayages, {found} trouvés), {recalled} rappels d'autonomie");
        output.WriteLine($"antiques : {probes} sondes, {digs} fouilles, {lost} flottes perdues, {studies} études, {shots} tirs ; {instituteGames} campagnes avec un institut, "
            + $"{shotGames} avec un tir (le premier tireur a gagné dans {firstWon}), {sentinelGames} avec une Sentinelle");
        pace.Write(output);
        output.WriteLine($"--- terminées : {lengths.Count} / {runs.Count} ---");
        output.WriteLine($"plus grosse flotte : médiane {results.Select(r => r.Biggest).Order().ElementAt(runs.Count / 2)}, au plus {results.Max(r => r.Biggest)} ; "
            + $"vaisseaux d'un empire : médiane {results.Select(r => r.Ships).Order().ElementAt(runs.Count / 2)}, au plus {results.Max(r => r.Ships)} ; "
            + $"points d'un empire : au plus {results.Max(r => r.Points):0} ; petits appareils : médiane {results.Select(r => r.Small).Order().ElementAt(runs.Count / 2):P0}");
        if (lengths.Count > 0)
            output.WriteLine($"durée moyenne {lengths.Average() / 60:0.0} min");
        if (lengths.Count > 0)
            output.WriteLine($"durée : médiane {Js.Round(lengths[lengths.Count / 2] / 60)} min, de {Js.Round(lengths[0] / 60)} à {Js.Round(lengths[^1] / 60)} min");
    }
}
