// The pace of a game, for the benches: when each side first reaches each station level and first
// gets each capital ship, and in how many of the sides that played.
using SandboxShip.Sim.Data;
using Xunit.Abstractions;

namespace SandboxShip.Sim.Tests;

sealed class Pace
{
    static readonly ShipClass[] Capitals = [ShipClass.Dreadnought, ShipClass.Titan, ShipClass.Leviathan, ShipClass.Colossus];

    readonly Dictionary<string, List<double>> firsts = [];
    int sides;

    /// <summary>One side of one game: what it has already reached.</summary>
    public sealed class Track
    {
        internal readonly Dictionary<string, double> At = [];

        public void Station(int level, double time)
        {
            for (var l = 2; l <= level; l++) At.TryAdd($"station {l}", time);
        }

        public void Ship(ShipClass cls, double time)
        {
            if (Capitals.Contains(cls)) At.TryAdd(Ships.Defs[cls].Name, time);
        }
    }

    public void Add(Track track)
    {
        lock (firsts)
        {
            sides++;
            foreach (var (what, time) in track.At)
            {
                if (!firsts.TryGetValue(what, out var times)) firsts[what] = times = [];
                times.Add(time);
            }
        }
    }

    public void Write(ITestOutputHelper output)
    {
        string[] order = [.. Enumerable.Range(2, Station.Levels.Count - 1).Select(l => $"station {l}"), .. Capitals.Select(c => Ships.Defs[c].Name)];
        output.WriteLine("--- rythme : première fois, par camp ---");
        foreach (var what in order)
        {
            var times = firsts.GetValueOrDefault(what, []);
            times.Sort();
            output.WriteLine($"{what}: {times.Count} camps sur {sides}"
                + (times.Count > 0 ? $", médiane {times[times.Count / 2] / 60:0.0} min, au plus tôt {times[0] / 60:0.0}" : ""));
        }
    }
}
