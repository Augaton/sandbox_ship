// A side gives up its battle (not in the web version): everything it has is lost, as if it were
// wiped out, and the mode's own rules then name who wins (the last station standing, the last
// flagship, the team's time up). Only the issuer's side goes: its allies fight on.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class Surrenders
{
    /// <summary>
    /// Why a side may not give up now, or null. Not in a campaign battle (no Origin: its ships have the
    /// retreat, and its end is the galaxy's business); not once the battle is decided, nor for a side with
    /// nothing left (a command applied twice in a step finds it so). The sandbox, whose tools are in every
    /// battle played alone, is left to the screen: its player could Destroy all of it anyway.
    /// </summary>
    public static string? Refused(World world, Side side)
    {
        if (world.Origin is null) return "Pas dans cette bataille";
        if (world.Winner is not null) return "La bataille est décidée";
        if (!world.Factions.TryGetValue(side, out var f) || side == Faction.Errant) return "Pas sous tes ordres";
        foreach (var e in world.Entities) if (e.Side == side && e.Hull > 0) return null;
        return f.Reserve.Count > 0 || world.Jumps.Exists(j => j.Side == side) ? null : "Ton camp n'a plus rien";
    }

    /// <summary>
    /// Every entity of the side is brought down at once, killed by nobody (no kill, no bounty, no foe a
    /// hunter in the colossus hunt), its reserve and its ships in hyperspace are gone. Removed here, not by the
    /// next step: that one would let a carrier launch craft that outlive it. An elite's crew gets out in a pod
    /// as its ship goes (Rescues.Eject): a second pass takes the pods. The step that follows decides the battle.
    /// </summary>
    public static void Apply(World world, Side side)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var e in world.Entities)
            {
                if (e.Side != side) continue;
                e.Hull = 0;
                e.LastHitBy = null;
            }
            Worlds.RemoveDead(world);
        }
        world.Jumps.RemoveAll(j => j.Side == side);
        world.Factions[side].Reserve.Clear();
    }
}
