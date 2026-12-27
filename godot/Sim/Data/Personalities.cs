// AI personalities (not in the web version): four ways for an AI to play, in battle and in the
// campaign, beside Balanced, the AI as it always was. Each one tilts the same few choices the AI
// makes anyway; none is meant to be stronger than the others, only to play differently (the
// series of AI against AI that check it are in PLAN.md).
namespace SandboxShip.Sim.Data;

public enum Personality { Balanced, Aggressive, Defensive, Economic, Technological }

/// <summary>
/// What a personality changes. In battle: the wave the AI waits for (× the usual) and how fast it
/// grows after each, when it goes all in, how long after an assault on its home it strikes back
/// (0: never); how many mines it works at most; how many platforms it keeps by station level, the
/// odds of one more and, once they stand, of a level up for one; how many outposts and the odds of
/// one more; the odds of a lab and of a research; the share of its income set aside for the next station level; how far its fleet
/// leans to small, medium and large hulls (× the usual weights); the army and the odds before
/// it builds its star lance. `Edge`: the edge an attack waits for (×), in the campaign, and in
/// battle before a hunt for the raid's colossus. In the campaign also: how it leans
/// in diplomacy (1 as Balanced, less to refuse, more to seek): truces, alliances, trade, and
/// demanding tribute from the weaker.
/// </summary>
public sealed record PersonalityDef(
    string Name, string Description,
    double Wave, double WaveGrowth, double AllInTime, double Counter, int Mines,
    int Platforms, double PlatformOdds, double TierOdds, int Outposts, double OutpostOdds, double LabOdds, double ResearchOdds,
    double SaveShare, double Small, double Medium, double Large, int LanceFleet, double LanceOdds,
    double Edge, double Peace, double Friendship, double Trade, double Extortion)
{
    /// <summary>How far the fleet leans to a hull size.</summary>
    public double Lean(SizeClass size) => size switch
    {
        SizeClass.Small => Small,
        SizeClass.Medium => Medium,
        _ => Large,
    };
}

public static class Personalities
{
    public static readonly IReadOnlyList<Personality> All = Enum.GetValues<Personality>();

    /// <summary>The four a random draw picks from: Balanced is the AI of the tests and of an AI set up by hand.</summary>
    public static readonly IReadOnlyList<Personality> Drawn = [Personality.Aggressive, Personality.Defensive, Personality.Economic, Personality.Technological];

    public static readonly IReadOnlyDictionary<Personality, PersonalityDef> Defs = new Dictionary<Personality, PersonalityDef>
    {
        [Personality.Balanced] = new("Équilibrée", "Un peu de tout, selon ce qu'elle voit de l'ennemi.",
            Wave: 1, WaveGrowth: 1.2, AllInTime: 2500, Counter: 0, Mines: 4, Platforms: 1, PlatformOdds: 0.25, TierOdds: 0.05, Outposts: 2, OutpostOdds: 0.15, LabOdds: 0.15, ResearchOdds: 0.2,
            SaveShare: 0.5, Small: 1, Medium: 1, Large: 1, LanceFleet: 8, LanceOdds: 0.25,
            Edge: 1, Peace: 1, Friendship: 1, Trade: 1, Extortion: 1),
        [Personality.Aggressive] = new("Agressive", "Attaque tôt et souvent avec des vaisseaux légers, se défend peu, cherche peu la paix.",
            // Wave growth 1.3 and research odds 0.3 (1.15 and 0.2 before: it won 32 % of its battles,
            // 44 % so over 600, with the defensive and economic changes below).
            Wave: 0.75, WaveGrowth: 1.3, AllInTime: 2100, Counter: 0, Mines: 3, Platforms: 0, PlatformOdds: 0.1, TierOdds: 0, Outposts: 1, OutpostOdds: 0.1, LabOdds: 0.15, ResearchOdds: 0.3,
            SaveShare: 0.45, Small: 1.4, Medium: 1.2, Large: 0.8, LanceFleet: 8, LanceOdds: 0.15,
            Edge: 0.85, Peace: 0.4, Friendship: 0.5, Trade: 0.7, Extortion: 2),
        [Personality.Defensive] = new("Défensive", "Se retranche derrière ses plateformes, puis contre-attaque une fois l'assaut repoussé.",
            // All in at 35 min (40 before: it won 31 % of its battles, 34 % at 35 min, and 25 % beside an
            // economic AI held back; with 2 platforms a station level and fewer levels bought, 22 %).
            // 5 mines (4 before: 29 % over 600 battles, 45 % so): past 4, it works them one level early (Ai.MineQuota).
            Wave: 1.5, WaveGrowth: 1.25, AllInTime: 2900, Counter: 45, Mines: 5, Platforms: 3, PlatformOdds: 0.6, TierOdds: 0.4, Outposts: 2, OutpostOdds: 0.1, LabOdds: 0.2, ResearchOdds: 0.3,
            SaveShare: 0.6, Small: 0.8, Medium: 1.2, Large: 1.2, LanceFleet: 8, LanceOdds: 0.3,
            Edge: 1.25, Peace: 1.6, Friendship: 1.5, Trade: 1.2, Extortion: 0.3),
        [Personality.Economic] = new("Économe", "S'étend et mine d'abord, puis frappe avec une grosse armée.",
            // 3 outposts at odds 0.25 (4 at 0.5 before: it won 81 % of its battles, 69 % so; 88 % with 5 mines
            // instead of 6, the outposts as they were). Still the one that expands most (PersonalityTests).
            // Research odds 0.15 and 90 % of its income saved (0.25 and 80 %: 78 % over 600 battles, 55 % so). 80 % since
            // 2026-12-26, and outposts at odds 0.4: at the dearer prices it built hardly more of them than the balanced AI
            // (0.9 against 0.6 over 12 seeds; 1.3 so).
            Wave: 1.6, WaveGrowth: 1.15, AllInTime: 2500, Counter: 0, Mines: 6, Platforms: 1, PlatformOdds: 0.2, TierOdds: 0, Outposts: 3, OutpostOdds: 0.4, LabOdds: 0.15, ResearchOdds: 0.15,
            SaveShare: 0.8, Small: 1, Medium: 1, Large: 1.1, LanceFleet: 8, LanceOdds: 0.25,
            Edge: 1, Peace: 1.3, Friendship: 1.2, Trade: 2, Extortion: 0.6),
        [Personality.Technological] = new("Technologique", "Recherche sans relâche et mise sur les gros vaisseaux.",
            // Research odds 0.35 (0.2 before the platforms every station starts with: games against
            // a player who does nothing then lasted their quarter of an hour, and it researched no more than the others).
            Wave: 1.3, WaveGrowth: 1.2, AllInTime: 2900, Counter: 0, Mines: 4, Platforms: 1, PlatformOdds: 0.2, TierOdds: 0, Outposts: 2, OutpostOdds: 0.15, LabOdds: 0.6, ResearchOdds: 0.35,
            SaveShare: 0.5, Small: 0.85, Medium: 1, Large: 1.3, LanceFleet: 6, LanceOdds: 0.3,
            Edge: 1.05, Peace: 1.2, Friendship: 1.4, Trade: 1.5, Extortion: 0.6),
    };

    /// <summary>
    /// The personality a seat set to random plays, drawn from the game's seed and the seat: the
    /// same for every machine and every replay of that game, without touching the world's draws.
    /// </summary>
    public static Personality Draw(int seed, int seat)
    {
        var h = unchecked((uint)seed * 2654435761u ^ (uint)(seat + 1) * 40503u);
        h ^= h >> 15;
        h = unchecked(h * 2246822519u);
        h ^= h >> 13;
        return Drawn[(int)(h % (uint)Drawn.Count)];
    }
}
