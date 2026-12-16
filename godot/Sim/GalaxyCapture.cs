// The capture of an isolated fleet by a raid (not in the web version). With Nomads: Many, a band of the Errants that docks at a
// planet no fortification guards, where the owner has only a few light ships, does not fight them: they could not hold, and the
// band would only wipe them out. It captures them instead. The fleets stay their side's (the empire's fleet cap, their veterans
// and their condition are untouched, so nothing is made or lost by the capture itself) but are held: they fight, merge and obey
// no order, while the band keeps the planet. Beat the band within `CaptiveHold` seconds and they are free again; else the band
// pillages the planet as it always did and carries them off for good.
//
//   what is captured   every fleet the owner has docked on its own planet, when none of them holds a hero, a large hull or a ghost,
//                      nothing else of anyone's but the Errants' stands there, no station, platform, ion cannon or dock guards the
//                      planet, and the band is `CaptureOdds` times as strong as they are (value times condition: FleetStrength).
//   who captures       any band of the Errants, with Nomads: Many only. Elsewhere, and in the tutorial's galaxy, a raid fights as before.
//   who gets them      nobody: they are held where they stand. The Errants hold no empire, so the cap never binds the captor. A band takes only
//                      what it finds on arrival; a fleet that comes later (a rally, a relief) fights it, and ships a yard makes join the held fleet.
//   how they come back the band is beaten there (or falls back), the fleets are free that step, as they were, ranks and condition included.
//   when they are lost the hold runs out with the band still there: the pillage, then the band and its captives are gone.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>What befell fleets a raid held: captured, freed again, or carried off with the band.</summary>
public enum HeldFate { Captured, Freed, CarriedOff }

/// <summary>`Count` ships of `Side` at `PlanetId`: a raid band captures them, they are freed when it is beaten or leaves, or it carries them off.</summary>
public sealed record FleetHeld(int PlanetId, Side Side, HeldFate Fate, int Count) : GalaxyEvent;

public static partial class Galaxies
{
    /// <summary>Galaxy seconds a band holds the fleets it captured on a planet, from its arrival.</summary>
    public const double CaptiveHold = 120;

    /// <summary>A band captures only the fleets it is this many times as strong as: a fight that would be lost anyway, to the last ship.</summary>
    public const double CaptureOdds = 2;

    const string InCaptivity = "Flotte captive";

    /// <summary>Whether a raid band holds the fleet.</summary>
    public static bool Captive(Fleet fleet) => fleet.HeldUntil is not null;

    /// <summary>Whether a hull is too big to be taken: a large one, which is fought for.</summary>
    static bool Large(ShipClass cls) => Data.Ships.Defs[cls].Size == SizeClass.Large;

    /// <summary>
    /// The fleets a band worth `band` (Battle.FleetValue of its ships) would capture at this planet, null when it would fight them:
    /// not with Nomads: Many, not on a planet a faction does not hold, none of the owner's there, a fortification, anything docked of
    /// a side that is neither the owner nor the Errants, a hero, a large hull or a ghost among them, or too much for the band.
    /// The fleets already held (FleetsAt does not list them) do not count.
    /// </summary>
    public static List<Fleet>? Prey(Galaxy g, Planet planet, double band)
    {
        if (g.Nomads != NomadLevel.Many || band <= 0 || planet.Owner is not Side owner || !g.Factions.ContainsKey(owner) || Fortified(planet)) return null;
        var prey = new List<Fleet>();
        double strength = 0;
        foreach (var f in FleetsAt(g, planet.Id))
        {
            if (f.Side == Faction.Errant || Lurking(g, f)) continue;
            if (f.Side != owner || f.IsGhost || f.Heroes.Count > 0 || f.Ships.Any(s => s.Value > 0 && Large(s.Key))) return null;
            prey.Add(f);
            strength += FleetStrength(f);
        }
        return prey.Count > 0 && band >= CaptureOdds * strength ? prey : null;
    }

    /// <summary>
    /// What a raid aimed at a planet brings, for the alert and the AI: the ships of the bands announced against it (those still in the dark
    /// or gathering at a planet) and the Errants' fleets on their last lane to it, as the value of their ships.
    /// </summary>
    public static double RaidForce(Galaxy g, int planetId)
    {
        double force = 0;
        foreach (var i in g.Ongoing)
        {
            if (i.Kind != IncidentKind.WarBand || i.Other != planetId) continue;
            force += Battle.CountShips(i.Ships) > 0 ? Battle.FleetValue(i.Ships) : FleetsAt(g, i.Planet, Faction.Errant).Sum(FleetStrength);
        }
        foreach (var f in g.Fleets.Values) if (f.Side == Faction.Errant && f.To == planetId) force += FleetStrength(f);
        return force;
    }

    /// <summary>The fleets a raid aimed at this planet would capture as things stand: the owner's isolated ones, if the band is strong enough.</summary>
    public static bool RaidWouldCapture(Galaxy g, Planet planet) => g.Nomads == NomadLevel.Many && Prey(g, planet, RaidForce(g, planet.Id)) is not null;

    /// <summary>
    /// A band of the Errants has docked where the planet's owner has only a fleet or two: if they are prey (Prey), they are held and no
    /// battle is opened. True when it captured. `ArrivedAt` and the like are untouched; their formation or dig ends, as a battle ends it.
    /// A band takes what it finds on arrival: once it holds fleets there, whatever comes after (a rally, a relief) fights it, and beating it frees them.
    /// </summary>
    static bool Seize(Galaxy g, Planet planet, Fleet attacker, Side defender)
    {
        if (attacker.Side != Faction.Errant || planet.Owner != defender || HeldAt(g, planet.Id).Count > 0) return false;
        var band = FleetsAt(g, planet.Id, Faction.Errant).Where(f => !Lurking(g, f)).Sum(FleetStrength);
        if (Prey(g, planet, band) is not { } prey) return false;
        var until = g.Time + CaptiveHold;
        foreach (var f in prey)
        {
            CancelTraining(g, f);
            CancelDig(f);
            f.HeldUntil = until;
        }
        g.Events.Add(new FleetHeld(planet.Id, defender, HeldFate.Captured, prey.Sum(f => Battle.CountShips(f.Ships))));
        return true;
    }

    /// <summary>
    /// The fleet of `side` held at a planet that new ships join: a yard keeps delivering while the band waits, and what it makes is held with
    /// the rest, not captured fleet by fleet. Null for a hero or a large hull, which a band never takes: they come as a fleet of their own, and fight.
    /// </summary>
    static Fleet? HeldWith(Galaxy g, Side side, int planetId, ShipCounts ships, IReadOnlyList<HeroId> heroes) =>
        heroes.Count > 0 || ships.Any(s => s.Value > 0 && Large(s.Key)) ? null : HeldAt(g, planetId).FirstOrDefault(f => f.Side == side);

    /// <summary>The fleets a raid band holds at a planet.</summary>
    public static List<Fleet> HeldAt(Galaxy g, int planetId) => g.Fleets.Values.Where(f => f.At == planetId && Captive(f)).ToList();

    /// <summary>
    /// Fleets whose band is gone from their planet (beaten there, or fallen back) are free again, as they were. Every step: an Errant fleet
    /// in a battle at the planet still holds them.
    /// </summary>
    static void FreeCaptives(Galaxy g)
    {
        Dictionary<(int, Side), int>? freed = null;
        foreach (var f in g.Fleets.Values.Where(Captive).ToList())
        {
            if (f.At is int at && g.Fleets.Values.Any(b => b.Side == Faction.Errant && b.At == at)) continue;
            f.HeldUntil = null;
            freed ??= [];
            var key = (f.At ?? f.From, f.Side);
            freed[key] = freed.GetValueOrDefault(key) + Battle.CountShips(f.Ships);
        }
        if (freed is null) return;
        foreach (var ((planet, side), count) in freed) g.Events.Add(new FleetHeld(planet, side, HeldFate.Freed, count));
    }

    /// <summary>Whether the band at a planet still waits for the end of its hold: some fleet there is held for longer yet.</summary>
    static bool Waiting(Galaxy g, int planetId) => g.Fleets.Values.Any(f => f.At == planetId && f.HeldUntil > g.Time);

    /// <summary>The band leaves: what it held at this planet goes with it, for good.</summary>
    static void CarryOff(Galaxy g, int planetId)
    {
        Dictionary<Side, int>? lost = null;
        foreach (var f in HeldAt(g, planetId))
        {
            g.Fleets.Remove(f.Id);
            lost ??= [];
            lost[f.Side] = lost.GetValueOrDefault(f.Side) + Battle.CountShips(f.Ships);
        }
        if (lost is null) return;
        foreach (var (side, count) in lost) g.Events.Add(new FleetHeld(planetId, side, HeldFate.CarriedOff, count));
    }
}
