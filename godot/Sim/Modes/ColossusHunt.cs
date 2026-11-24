// Colossus hunt: a neutral colossus and its escort stand on the far side of the map, on the
// Errants' side (3), where the raid puts them (Raids.Place: clear of every station, out of the
// lane between the camps). Every camp builds and fights as in a skirmish, but the first to land
// the killing blow on the colossus wins at once. Wiping out every rival camp still wins too, as
// in the standard rules. The colossus never mends: each wave that hits it wears it down for
// good, so the hunt always ends, and the camp that lands the last blow takes it. The AI sends
// its waves at the colossus while it stands (Modes.WaveTarget): its usual waves, growing as the
// game goes, then all in.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class ColossusHunt
{
    /// <summary>
    /// The hunt's colossus has this share of a raid colossus's hull and shields: the prey of the
    /// whole battle, not a late bounty. At full strength (and never mending), 2 hunts of 12
    /// between AIs were drawn at the hour, the median at 48 min (2026-11-24).
    /// </summary>
    public const double Frailty = 0.6;

    public static void Setup(World world)
    {
        var c = Raids.Place(world);
        c.MaxHull *= Frailty;
        c.Hull = c.MaxHull;
        c.MaxShield *= Frailty;
        c.Shield = c.MaxShield;
    }

    /// <summary>
    /// Run last in the step, after every repair and regeneration (as regicide's sudden death): the
    /// colossus's hull and shields are held down to the lowest they have been. Without it, waves
    /// between AIs broke on its shields one after the other and 8 hunts of 12 were drawn (2026-11-24).
    /// </summary>
    public static void Update(World world)
    {
        if (Colossus(world) is not { } e) return;
        var m = world.Mode;
        e.Hull = m.Worn[e.Id] = Math.Min(e.Hull, m.Worn.GetValueOrDefault(e.Id, e.Hull));
        e.Shield = m.WornShields[e.Id] = Math.Min(e.Shield, m.WornShields.GetValueOrDefault(e.Id, e.Shield));
    }

    /// <summary>The neutral colossus while it stands, for the HUD and the mode; null once it is down.</summary>
    public static Entity? Colossus(World world)
    {
        foreach (var e in world.Entities) if (e.Type == "colossus" && e.Race == Faction.Errant) return e;
        return null;
    }

    /// <summary>
    /// The colossus down: the camp that struck it last takes the hunt. Should it fall to no one (a
    /// mine, say), no camp wins by the hunt and the standard rules carry the battle on.
    /// </summary>
    public static void Downed(World world, Entity e)
    {
        if (e.Type != "colossus" || e.Race != Faction.Errant) return;
        if (e.LastHitBy is Side by && by != Faction.Errant && world.Factions.ContainsKey(by)) world.Mode.Hunter = by;
    }

    /// <summary>
    /// The camp that brought the colossus down wins, with its whole team. Until then the standard
    /// rules decide (the last camp with a station), so a camp that wipes out every rival still wins.
    /// </summary>
    public static bool Decide(World world)
    {
        if (world.Mode.Hunter is Side h) { Modes.Win(world, h); return true; }
        return false;
    }
}
