// Victory by control (not in the web version), an option of a new campaign: a team that holds two thirds of the
// galaxy's planets for five minutes wins, without having to hunt down the last planet of every rival. Falling below
// the share starts the count again. Everyone hears of it, and the AIs turn on whoever is about to win (GalaxyAi).
namespace SandboxShip.Sim;

/// <summary>The team of `Side` holds enough of the galaxy for the count to victory to begin, or no longer does.</summary>
public sealed record ControlChanged(Side Side, bool Holds) : GalaxyEvent;

public sealed partial class Galaxy
{
    /// <summary>Whether control wins this campaign (CampaignSetup.Control); an older save without it is won by elimination alone.</summary>
    public bool Control;
    /// <summary>The faction whose team holds the galaxy now, the first of its team; null when nobody does.</summary>
    public Side? Holder;
    /// <summary>Galaxy seconds it has held it for.</summary>
    public double Held;
}

public static partial class Galaxies
{
    /// <summary>The share of all the planets a team must hold, and for how many galaxy seconds.</summary>
    public const double ControlShare = 2.0 / 3, ControlTime = 300;

    /// <summary>Planets a team must hold to control the galaxy.</summary>
    public static int ControlPlanets(Galaxy g) => (int)Math.Ceiling(g.Planets.Count * ControlShare - 1e-9);

    /// <summary>
    /// Planets held by a faction's team. The lobby's teams only, not the alliances signed since: two of three factions
    /// allied would hold two thirds of a galaxy shared out evenly, and win by signing.
    /// </summary>
    public static int TeamPlanets(Galaxy g, Side side)
    {
        var n = 0;
        foreach (var p in g.Planets) if (p.Owner is Side o && Teammates(g, o, side)) n++;
        return n;
    }

    /// <summary>Whether this faction's team holds the galaxy, its count to victory running.</summary>
    public static bool Holds(Galaxy g, Side side) => g.Holder is Side h && Teammates(g, h, side);

    /// <summary>Whether the campaign was won by control, rivals still standing.</summary>
    public static bool WonByControl(Galaxy g) => g.Winner is Side w && Holds(g, w) && g.Held >= ControlTime;

    static void UpdateControl(Galaxy g, double dt)
    {
        if (!g.Control || g.Winner is not null) return;
        var need = ControlPlanets(g);
        Side? holder = null;
        foreach (var f in g.Factions.Values)
        {
            if (!f.Eliminated && TeamPlanets(g, f.Id) >= need && (holder is null || f.Id.Id < holder.Value.Id)) holder = f.Id;
        }
        if (holder is Side now && Holds(g, now))
        {
            g.Holder = holder;
            if ((g.Held += dt) < ControlTime) return;
            g.Held = ControlTime;
            g.Winner = now;
            g.Events.Add(new GalaxyVictory(now, g.Factions[now].Team));
            return;
        }
        if (g.Holder is Side was) g.Events.Add(new ControlChanged(was, false));
        (g.Holder, g.Held) = (holder, 0);
        if (holder is Side next) g.Events.Add(new ControlChanged(next, true));
    }
}
