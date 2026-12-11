// The campaign tutorial's galaxy (Game/scripts/Ui/CampaignTutorial.cs), small and fixed: the
// classic one, the player Kla'ed at Vesper against a Nairan AI at the far end. A peace of an hour
// between the two keeps the rival from attacking, no incident strikes, and the player's fleet
// takes about half of the empire's fleet cap, room left to build. The rival is easy
// and defensive, and the player's two neighbours well guarded: a balanced AI swept the galaxy to
// them in four minutes, ten with their garrisons. The rival leaves them alone for good (Spares). It
// is never saved (Galaxy.Tutorial): the player's campaign stays as it was. Not in the web version.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class TutorialGalaxy
{
    public const Faction Race = Faction.Klaed, Rival = Faction.Nairan;
    /// <summary>
    /// Planets of the classic galaxy (GalaxyMap): the player's capital, Vesper, and its two
    /// neighbours, both independent, Orin to take by arms and Maru to win over.
    /// </summary>
    public const int Capital = 0, Target = 1, Courted = 2;
    /// <summary>Enough to produce, research and win Maru over without waiting.</summary>
    public const double Credits = 20000;
    /// <summary>Galaxy seconds of peace between the great factions: longer than the tutorial takes.</summary>
    public const double Peace = 60 * 60;
    /// <summary>The fleet cap of the empires: the usual, 300 points.</summary>
    public const FleetCap Cap = FleetCap.Normal;

    /// <summary>
    /// What waits at the capital besides the two frigates and two scouts every capital has: some 145
    /// points in all, about half the cap, the ships of the line and the craft a player meets first.
    /// </summary>
    public static ShipCounts Fleet() => new()
    {
        [ShipClass.Battlecruiser] = 10, [ShipClass.Frigate] = 36, [ShipClass.Corvette] = 24, [ShipClass.Scout] = 18,
        [ShipClass.Support] = 3, [ShipClass.Artillery] = 2,
    };

    /// <summary>
    /// What guards each of the player's neighbours besides their own garrison: Orin stands long
    /// enough for the battle to be one to command, and the rival leaves both alone.
    /// </summary>
    public static ShipCounts Garrison() => new()
    {
        [ShipClass.Battlecruiser] = 1, [ShipClass.Frigate] = 6, [ShipClass.Corvette] = 4, [ShipClass.Support] = 1,
    };

    /// <summary>
    /// Whether `side` leaves `planet` alone in `g`: in the tutorial, the rival never strikes the
    /// player's two neighbours, whatever its odds there. Their garrisons alone held only by luck:
    /// with the fleet formations by role (2026-12-04), the same defensive rival grew to 37 ships and
    /// took the courted planet at 16 minutes.
    /// </summary>
    public static bool Spares(Galaxy g, Side side, int planet) => g.Tutorial && side == Rival && planet is Target or Courted;

    /// <summary>Seconds the fleets' list stays open before the step that asks for it is done: time to read it.</summary>
    public const double ListRead = 4;

    /// <summary>
    /// Whether the player has looked at the fleets' list, which the step on supply asks them to
    /// open: closed again after being open, or open for ListRead seconds. Opening it alone moved
    /// the card on before the list was read. `shown`: real seconds it has been open since that
    /// step came; `open`: whether it still is.
    /// </summary>
    public static bool ListSeen(double shown, bool open) => shown >= ListRead || shown > 0 && !open;

    /// <summary>What a galaxy command the galaxy took teaches, by the name its step waits for; null for nothing.</summary>
    public static string? Taught(GalaxyCommand c) => c switch
    {
        GalaxyCommand.EnqueueBuild or GalaxyCommand.EnqueueMany => "build",
        GalaxyCommand.SendFleet or GalaxyCommand.RedirectFleet => "send",
        GalaxyCommand.ChooseBattle => "battle",
        GalaxyCommand.StartTech => "tech",
        GalaxyCommand.Court => "court",
        GalaxyCommand.ProposeDeal or GalaxyCommand.ProposeAccord or GalaxyCommand.OfferTruce or GalaxyCommand.AnswerDeal => "deal",
        _ => null,
    };

    /// <summary>What a command of the player's in one of its battles teaches: calling a ship in from the reserve.</summary>
    public static string? Taught(Command c) => c is Command.Deploy ? "deploy" : null;

    public static Galaxy Create()
    {
        var g = Galaxies.CreateGalaxy([new Slot(Race, Race), new Slot(Rival, Rival, 0, Difficulty.Easy, Personality: Personality.Defensive)], seed: 1, layout: GalaxyGen.Classic,
            incidents: false, setup: new CampaignSetup(Independents: true, Fortified: true, OpeningPeace: Peace, Cap));
        g.Tutorial = true;
        g.Factions[Race].Credits = Credits;
        // Research needs a laboratory.
        g.Planets[Capital].Lab = 1;
        Galaxies.AddShipsAt(g, Race, Capital, Fleet());
        foreach (var p in new[] { Target, Courted })
        {
            g.Planets[p].Platforms = 2;
            Galaxies.AddShipsAt(g, Galaxies.Independent, p, Garrison());
        }
        return g;
    }
}
