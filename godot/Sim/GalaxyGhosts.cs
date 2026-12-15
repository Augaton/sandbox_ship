// Ghosts (not in the web version): a detachment of one to four stealth cruisers, alone (no other ship, no hero), is a
// ghost on the galaxy map. Its enemies do not see it, on a lane or on a planet; its owner and its owner's allies do.
// It goes where it is sent, and on an enemy planet no battle starts: it stays there, hidden, and carries out one mission
// at a time. Each "step" (GhostBeat seconds) it spends there, a roll may find it out; found out, it is a fleet like any other
// (Fleet.Revealed), the planet's guard fights it by the ordinary campaign battle, and there is no retreat to order.
//
//   mission              takes     what it does                                        risk added to each step's roll
//   spy                  1 step    its side knows the planet for 2 minutes (Intel)     +2 %
//   sabotage production  2 steps   the planet builds nothing for 90 s (Halt)           +5 %
//   sabotage shields     2 steps   the station's and platforms' shields start at 40 %  +7 %
//                                  for 2 minutes (Weaken): it prepares an attack
//   plunder              3 steps   a minute of the planet's income, no more than its   +10 %
//                                  owner holds, goes to the ghost's side (RaidStake)
//   ambush               at once   the ghost shows itself and strikes first: the       none
//                                  defenders' shields start at half
//
// The risk of a roll: 6 % for each point of the planet's detection (its station's level, and one for platforms, one for
// an ion cannon, one for a lab), 4 % for each step the ghost has spent there, and the mission's. At most 95 %. The first
// step on a planet is safe, so the first roll falls at the end of the second. On any planet not held by a faction at war
// with it, a ghost is safe, and does nothing: no mission, no occupation, no battle.
//
// Away from its side's ground (its planets and its allies') a ghost lives off its autonomy, GhostAutonomy seconds:
// spent, it goes home by itself, to the nearest planet of its side, its mission lost. At home it fights as any fleet.
// The owner of a planet may sweep it (Sweep) for a price: every ghost docked there is found out.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>What a ghost does at the enemy planet it sits on; `None` is none, and the one value that cancels a mission.</summary>
public enum GhostMission { None, Spy, SabotageProduction, SabotageShields, Plunder, Ambush }

/// <summary>What a ghost left on a planet: `Halt` stops its production, `Weaken` its structures' shields, `Intel` tells its side the planet.</summary>
public enum SabotageKind { Production, Shields, Intel }

/// <summary>An effect of a ghost's mission on a planet, until galaxy time `Until`; `By` is the ghost's side.</summary>
public sealed class Sabotage
{
    public int Planet;
    public SabotageKind Kind;
    public Side By;
    public double Until;
}

/// <summary>A ghost of `Intruder` was found out at a planet of `Owner`: by a roll, or, with `Swept`, by the owner's sweep.</summary>
public sealed record GhostSpotted(int PlanetId, Side Intruder, Side Owner, bool Swept) : GalaxyEvent;
/// <summary>A ghost of `Side` finished its mission at a planet; `Credits` is what a plunder brought.</summary>
public sealed record GhostMissionDone(int PlanetId, Side Side, GhostMission Mission, double Credits = 0) : GalaxyEvent;
/// <summary>The owner of a planet knows something was done to it: its production sabotaged, or `Credits` plundered. Not who, nor from where.</summary>
public sealed record PlanetSabotaged(int PlanetId, Side Owner, GhostMission Mission, double Credits = 0) : GalaxyEvent;
/// <summary>A ghost of `Side` had no autonomy left and is on its way home from where it was.</summary>
public sealed record GhostRecalled(int PlanetId, Side Side) : GalaxyEvent;
/// <summary>`Side` swept `PlanetId`: `Found` ghosts were there.</summary>
public sealed record GhostSwept(int PlanetId, Side Side, int Found) : GalaxyEvent;

public static partial class Galaxies
{
    /// <summary>A step of a ghost's stay, in galaxy seconds: one roll of detection, one more point of presence.</summary>
    public const double GhostBeat = 10;
    /// <summary>The most stealth cruisers a ghost can be: more are an army, and the enemy sees it.</summary>
    public const int GhostMax = 4;
    /// <summary>Seconds a ghost lives off its supplies away from its side's ground: six steps.</summary>
    public const double GhostAutonomy = 6 * GhostBeat;
    /// <summary>Risk per point of detection, per step of presence; the most a roll can be.</summary>
    public const double DetectionRisk = 0.06, PresenceRisk = 0.04, RiskCap = 0.95;
    /// <summary>Seconds each effect lasts: production halted, shields weakened, a planet known to a spy's side.</summary>
    public const double HaltTime = 90, WeakenTime = 120, IntelTime = 120;
    /// <summary>The share of its shields a planet's structures lose while weakened, and the defenders' (ships and structures) to an ambush.</summary>
    public const double WeakenShare = 0.6, SurpriseShare = 0.5;
    /// <summary>What sweeping a planet costs its owner.</summary>
    public const double SweepCost = 200;

    /// <summary>The risk a mission adds to each roll.</summary>
    public static double MissionRisk(GhostMission mission) => mission switch
    {
        GhostMission.Spy => 0.02,
        GhostMission.SabotageProduction => 0.05,
        GhostMission.SabotageShields => 0.07,
        GhostMission.Plunder => 0.10,
        _ => 0,
    };

    /// <summary>Seconds a mission takes; an ambush is at once.</summary>
    public static double MissionTime(GhostMission mission) => mission switch
    {
        GhostMission.Spy => GhostBeat,
        GhostMission.SabotageProduction or GhostMission.SabotageShields => 2 * GhostBeat,
        GhostMission.Plunder => 3 * GhostBeat,
        _ => 0,
    };

    /// <summary>Whether a fleet's cover holds: a ghost not found out. Nobody but its own side and its allies sees it.</summary>
    public static bool Cloaked(Fleet fleet) => fleet.IsGhost && !fleet.Revealed;

    /// <summary>Whether a side's enemies cannot see the fleet: a ghost not found out, or a fleet in a nebula.</summary>
    public static bool Hidden(Galaxy g, Fleet fleet) => Cloaked(fleet) || InNebula(g, fleet);

    static bool FriendlyGround(Galaxy g, Planet planet, Side side) => planet.Owner is Side o && (o == side || Allies(g, o, side));

    /// <summary>Whether a side's ghost hides at risk on this planet: a faction at war with it holds it.</summary>
    public static bool HostileGround(Galaxy g, Planet planet, Side side) =>
        planet.Owner is Side o && IsFaction(g, o) && o != side && AtWar(g, o, side);

    /// <summary>
    /// Whether a fleet is out of anyone's way: a ghost unseen, which is in no battle, takes no planet and stops no one, until found out
    /// (at home, a planet of its side or its allies, it is a fleet like any other, whatever the enemy sees of it); or a fleet a raid
    /// holds (GalaxyCapture.cs), which fights, merges, takes and is taken by nothing until its band is beaten.
    /// </summary>
    public static bool Lurking(Galaxy g, Fleet fleet) =>
        Captive(fleet) || fleet.IsGhost && !fleet.Revealed && !(fleet.At is int at && FriendlyGround(g, g.Planets[at], fleet.Side));

    /// <summary>What a planet can detect: its station's level, and one each for platforms, an ion cannon and a lab.</summary>
    public static int Detection(Planet p) => p.Station + (p.Platforms > 0 ? 1 : 0) + (p.IonCannon > 0 ? 1 : 0) + (p.Lab > 0 ? 1 : 0);

    /// <summary>The chance one roll finds a ghost out: `detection` points, `presence` steps spent on the planet, and the mission it is on.</summary>
    public static double Risk(int detection, int presence, GhostMission mission) =>
        Math.Min(RiskCap, detection * DetectionRisk + presence * PresenceRisk + MissionRisk(mission));

    /// <summary>Steps a ghost has spent on its planet by galaxy time `time`: the roll at the end of each.</summary>
    public static int Presence(Fleet f, double time) => Math.Max(0, (int)Math.Floor((time - f.ArrivedAt) / GhostBeat + 1e-9));

    /// <summary>
    /// The risk of the roll a ghost on an enemy planet meets next with this mission: none in its first step, safe.
    /// Taken from the planet's detection as the fleet carries it (Fleet.Detection).
    /// </summary>
    public static double NextRisk(Galaxy g, Fleet f, GhostMission mission)
    {
        var next = Presence(f, g.Time) + 1;
        return next < 2 ? 0 : Risk(f.Detection, next, mission);
    }

    /// <summary>Seconds of autonomy a ghost has left: all of it on its side's ground.</summary>
    public static double AutonomyLeft(Galaxy g, Fleet f) =>
        f.AwaySince is double since ? Math.Max(0, GhostAutonomy - (g.Time - since)) : GhostAutonomy;

    /// <summary>Seconds left to a ghost's mission; none without one.</summary>
    public static double MissionLeft(Galaxy g, Fleet f) =>
        f.Mission is GhostMission.None or GhostMission.Ambush ? 0 : Math.Max(0, MissionTime(f.Mission) - (g.Time - f.MissionAt));

    public static bool Halted(Galaxy g, int planetId) => HasSabotage(g, planetId, SabotageKind.Production);

    public static bool Weakened(Galaxy g, int planetId) => HasSabotage(g, planetId, SabotageKind.Shields);

    /// <summary>Whether a side (or an ally's, or a partner sharing its sight) knows the planet through a spy.</summary>
    public static bool Spied(Galaxy g, Side side, int planetId) =>
        g.Sabotages.Count > 0 && g.Sabotages.Exists(s => s.Planet == planetId && s.Kind == SabotageKind.Intel && SharesSight(g, s.By, side));

    static bool HasSabotage(Galaxy g, int planetId, SabotageKind kind) =>
        g.Sabotages.Count > 0 && g.Sabotages.Exists(s => s.Planet == planetId && s.Kind == kind);

    static void Leave(Galaxy g, int planetId, SabotageKind kind, Side by, double time)
    {
        var known = g.Sabotages.Find(s => s.Planet == planetId && s.Kind == kind && s.By == by);
        if (known is null) g.Sabotages.Add(new Sabotage { Planet = planetId, Kind = kind, By = by, Until = g.Time + time });
        else known.Until = g.Time + time;
    }

    /// <summary>Deterministic random number in [0, 1) for the ghosts' rolls (Park-Miller, their own stream: a game without ghosts never draws).</summary>
    static double GhostRand(Galaxy g)
    {
        if (g.GhostSeed is <= 0 or >= 2147483647) g.GhostSeed = 1 + Math.Abs(g.Seed * 69621 % 2147483646);
        return Rng.ParkMiller(ref g.GhostSeed);
    }

    /// <summary>
    /// At the start of a battle on a planet: its structures' shields down while a ghost's sabotage holds, and the defenders
    /// caught by an ambush with half their shields.
    /// </summary>
    static void SoftenDefense(Galaxy g, World world, Planet planet, Side defender, List<Fleet> attackers)
    {
        var surprise = attackers.Exists(f => f.Mission == GhostMission.Ambush);
        var weak = planet.Owner == defender && Weakened(g, planet.Id);
        if (!surprise && !weak) return;
        foreach (var e in world.Entities)
        {
            if (e.Side != defender || e.MaxShield <= 0 || e.Kind == EntityKind.Hardpoint) continue;
            var keep = 1.0;
            if (weak && e.Kind == EntityKind.Structure) keep *= 1 - WeakenShare;
            if (surprise) keep *= 1 - SurpriseShare;
            e.Shield *= keep;
        }
    }

    /// <summary>Whether a ghost may begin this mission now, and why not: it must sit at an enemy planet, its cover unbroken.</summary>
    public static Result CanMission(Galaxy g, Side side, int fleetId, GhostMission mission)
    {
        if (!g.Fleets.TryGetValue(fleetId, out var f) || f.Side != side || f.At is not int at || f.BattleId is not null) return Result.Fail("Flotte indisponible");
        if (!f.IsGhost) return Result.Fail("Pas un détachement furtif");
        if (f.Revealed) return Result.Fail("Détachement repéré");
        if (!HostileGround(g, g.Planets[at], side)) return Result.Fail("Pas en territoire ennemi");
        if (mission == GhostMission.Plunder && g.Planets[at].Owner is Side owner && g.Factions[owner].Credits < 1) return Result.Fail("Trésor vide");
        return Result.OK;
    }

    /// <summary>
    /// Orders a ghost's mission at the planet it sits on (`None` cancels the one under way). An ambush shows the ghost at once:
    /// the guard fights it, the ghost having struck first.
    /// </summary>
    public static Result StartMission(Galaxy g, Side side, int fleetId, GhostMission mission)
    {
        var r = CanMission(g, side, fleetId, mission);
        if (!r.Ok) return r;
        var f = g.Fleets[fleetId];
        f.Mission = mission;
        f.MissionAt = g.Time;
        if (mission == GhostMission.Ambush) f.Revealed = true;
        return Result.OK;
    }

    /// <summary>Whether the attacker of a battle may fall back: not a ghost that was found out.</summary>
    public static Result CanRetreat(GalaxyBattle battle) => battle.NoRetreat ? Result.Fail("Pas de retraite : le détachement est repéré") : Result.OK;

    /// <summary>Whether a side may sweep a planet, and why not: it must hold it, and have the credits.</summary>
    public static Result CanSweep(Galaxy g, Side side, int planetId)
    {
        if (!g.Factions.TryGetValue(side, out var f) || g.Planets[planetId].Owner != side) return Result.Fail("Planète non contrôlée");
        if (f.Credits < SweepCost) return Result.Fail("Crédits insuffisants");
        return Result.OK;
    }

    /// <summary>
    /// A sweep of a planet of the side's: it pays SweepCost, and every ghost of a side at war with it docked there is found out,
    /// to be fought by the guard of the planet as soon as the galaxy next steps.
    /// </summary>
    public static Result Sweep(Galaxy g, Side side, int planetId)
    {
        var r = CanSweep(g, side, planetId);
        if (!r.Ok) return r;
        g.Factions[side].Credits -= SweepCost;
        var found = 0;
        foreach (var f in FleetsAt(g, planetId))
        {
            if (!Cloaked(f) || !AtWar(g, side, f.Side)) continue;
            Reveal(g, f, planetId, side, true);
            found++;
        }
        g.Events.Add(new GhostSwept(planetId, side, found));
        return Result.OK;
    }

    static void Reveal(Galaxy g, Fleet f, int planetId, Side owner, bool swept)
    {
        f.Revealed = true;
        if (f.Mission != GhostMission.Ambush) f.Mission = GhostMission.None;
        g.Events.Add(new GhostSpotted(planetId, f.Side, owner, swept));
    }

    /// <summary>The planet of a side nearest `from` by lanes, a planet of its allies too; null when it has none within reach.</summary>
    public static Planet? NearestFriendly(Galaxy g, Side side, int from)
    {
        var hops = Hops(g, [from]);
        Planet? best = null;
        var bestHops = int.MaxValue;
        foreach (var p in g.Planets)
        {
            if (!FriendlyGround(g, p, side) || !hops.TryGetValue(p.Id, out var h) || h >= bestHops) continue;
            (best, bestHops) = (p, h);
        }
        return best;
    }

    /// <summary>A ghost with no autonomy left heads for the nearest planet of its side, its mission lost; nothing happens if it already does.</summary>
    static void Recall(Galaxy g, Fleet f)
    {
        if ((f.At ?? f.To) is not int from || NearestFriendly(g, f.Side, from) is not { } home) return;
        if (f.At is null && (f.Path.Count > 0 ? f.Path[^1] : f.To) is int dest && FriendlyGround(g, g.Planets[dest], f.Side)) return;
        f.Mission = GhostMission.None;
        var sent = f.At is not null ? SendFleet(g, f.Id, home.Id) : RedirectFleet(g, f.Id, home.Id);
        if (sent.Ok) g.Events.Add(new GhostRecalled(from, f.Side));
    }

    /// <summary>
    /// The ghosts' step: autonomy, then, for each on enemy ground, the mission under way and the detection roll at the end of each
    /// step of presence. Runs before the conflicts of the planets are looked for: a ghost just found out is fought in the same step.
    /// </summary>
    static void UpdateGhosts(Galaxy g, double dt)
    {
        if (g.Sabotages.Count > 0) g.Sabotages.RemoveAll(s => s.Until <= g.Time);
        // Most of the time there is no ghost: nothing is allocated then.
        List<Fleet>? ghosts = null;
        foreach (var f in g.Fleets.Values)
        {
            if (!f.IsGhost)
            {
                // Joined by another ship, or shrunk to nothing special: it is a fleet like the others.
                if (f.Mission != GhostMission.None || f.Revealed || f.AwaySince is not null) (f.Mission, f.Revealed, f.AwaySince) = (GhostMission.None, false, null);
            }
            else if (f.BattleId is null) (ghosts ??= []).Add(f);
        }
        if (ghosts is null) return;
        foreach (var f in ghosts) UpdateGhost(g, f, dt);
    }

    static void UpdateGhost(Galaxy g, Fleet f, double dt)
    {
        var home = f.At is int docked ? FriendlyGround(g, g.Planets[docked], f.Side)
            : FriendlyGround(g, g.Planets[f.From], f.Side) && f.To is int to && FriendlyGround(g, g.Planets[to], f.Side);
        if (home) f.AwaySince = null;
        else f.AwaySince ??= g.Time;
        if (AutonomyLeft(g, f) <= 0) Recall(g, f);
        if (f.At is not int at || !HostileGround(g, g.Planets[at], f.Side))
        {
            f.Detection = 0;
            f.Mission = GhostMission.None;
            f.Revealed = false;
            return;
        }
        var planet = g.Planets[at];
        f.Detection = Detection(planet);
        if (f.Revealed) return;
        if (f.Mission is not GhostMission.None && g.Time - f.MissionAt >= MissionTime(f.Mission) - 1e-9) Complete(g, f, planet);
        var before = Presence(f, g.Time - dt);
        var now = Presence(f, g.Time);
        if (now <= before || now < 2) return;
        if (GhostRand(g) < Risk(f.Detection, now, f.Mission)) Reveal(g, f, at, planet.Owner!.Value, false);
    }

    /// <summary>A mission done: its effect on the planet, and its news to those who may hear it.</summary>
    static void Complete(Galaxy g, Fleet f, Planet planet)
    {
        var mission = f.Mission;
        f.Mission = GhostMission.None;
        var owner = planet.Owner!.Value;
        double credits = 0;
        switch (mission)
        {
            case GhostMission.Spy:
                Leave(g, planet.Id, SabotageKind.Intel, f.Side, IntelTime);
                break;
            case GhostMission.SabotageProduction:
                Leave(g, planet.Id, SabotageKind.Production, f.Side, HaltTime);
                g.Events.Add(new PlanetSabotaged(planet.Id, owner, mission));
                break;
            case GhostMission.SabotageShields:
                Leave(g, planet.Id, SabotageKind.Shields, f.Side, WeakenTime);
                break;
            case GhostMission.Plunder:
                credits = RaidStake(g, planet);
                g.Factions[owner].Credits -= credits;
                if (g.Factions.TryGetValue(f.Side, out var thief)) thief.Credits += credits;
                g.Events.Add(new PlanetSabotaged(planet.Id, owner, mission, credits));
                break;
            default:
                return;
        }
        g.Events.Add(new GhostMissionDone(planet.Id, f.Side, mission, credits));
    }
}
