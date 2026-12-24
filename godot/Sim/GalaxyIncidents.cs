// Random galactic events (not in the web version). Every few minutes something happens: a
// derelict fleet waits at a neutral planet, or once there are none at a border planet, for
// whoever reaches it first; an Errant war band gathers next to a border planet and strikes it; an
// ion storm shuts a border planet off; a trade boom doubles a planet's income; a nomad caravan
// crosses the map between the Errants' planets, a camp sends a band against the planet next to it, a
// company of mercenaries camps near a camp and is hired for money (GalaxyNomads.cs). They draw from a random stream
// of their own, so that the battles and the AI keep theirs.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>`Disturbed`: a planet a raid has pillaged, its income halved for a while (it is also that planet's rest from raids).</summary>
public enum IncidentKind { Derelict, WarBand, IonStorm, TradeBoom, Caravan, Mercenaries, Disturbed }

/// <summary>A random event still running.</summary>
public sealed class Incident
{
    public IncidentKind Kind;
    /// <summary>Where it happens: for a war band, where it gathers or the lane it comes by starts.</summary>
    public int Planet;
    /// <summary>The planet a war band strikes.</summary>
    public int Other = -1;
    /// <summary>Galaxy seconds left: before a war band strikes, before the others are over.</summary>
    public double Remaining;
    /// <summary>A derelict fleet's ships, those of a war band still in the dark, out on no planet until it strikes, or a company of mercenaries for hire.</summary>
    public ShipCounts Ships = [];
    /// <summary>A caravan's fleet (its `Planet` is where it left, its `Other` where it goes); 0 for the others.</summary>
    public int Fleet;
}

/// <summary>A random event begins at `Planet` (see Incident for `Other`); a war band's target belongs to `Side`.</summary>
public sealed record IncidentStarted(IncidentKind Kind, int Planet, int Other = -1, Side? Side = null) : GalaxyEvent;
/// <summary>
/// A random event is over: run out, a derelict claimed by `Side`, or a war band that
/// pillaged `Planet`, held by `Side`: `Credits` is what the raid took from it, or, with `Repelled`, what
/// `Side` took back from a raid it beat at `Planet`.
/// </summary>
public sealed record IncidentEnded(IncidentKind Kind, int Planet, int Other = -1, Side? Side = null, double Credits = 0, bool Repelled = false) : GalaxyEvent;

public sealed partial class Galaxy
{
    /// <summary>Whether random events happen: off for the tests of the web version's rules.</summary>
    public bool Incidents = true;
    /// <summary>Galaxy time of the next random event; 0 until it is drawn.</summary>
    public double NextIncident;
    /// <summary>State of the random events' own Park-Miller generator; 0 until it is seeded from Seed.</summary>
    public long IncidentSeed;
    public List<Incident> Ongoing = [];
    /// <summary>Galaxy time of the next small raid (none with Nomads: Off); 0 until it is drawn.</summary>
    public double NextRaid;
}

public static partial class Galaxies
{
    /// <summary>The first event comes 4 to 6 minutes in, then one every 3 to 5 minutes.</summary>
    public const double FirstIncident = 240, IncidentGap = 180, IncidentSpread = 120;
    /// <summary>How long a derelict waits, a war band gathers, a storm and a boom last, in galaxy seconds.</summary>
    public const double DerelictTime = 240, WarBandWarning = 30, StormTime = 180, BoomTime = 240;
    /// <summary>Speed factor of a fleet an ion storm catches on its lane, income factor of a booming planet, condition of a derelict's hulls.</summary>
    public const double StormSpeed = 0.5, BoomIncome = 2, DerelictCondition = 0.6;

    /// <summary>
    /// Small raids (Nomads: Many): the first comes 3 to 4 minutes in, then one every 1.5 to 2.5 minutes, one at a time
    /// (CampRaidBusy); with Nomads: Few, all of it `FewRaidPace` times slower. A pillaged planet is disturbed for `DisturbTime` galaxy seconds, its income at `DisturbIncome`, and
    /// no raid aims at it meanwhile. A raid is worth `RaidMinutes` of its planet's income, `RaidFloor` at least; the owner
    /// of a planet that beats one takes back `SalvageShare` of that.
    /// </summary>
    public const double FirstRaid = 180, RaidGap = 90, RaidSpread = 60, DisturbTime = 120, DisturbIncome = 0.5, FewRaidPace = 2;
    public const double RaidMinutes = 1, RaidFloor = 60, SalvageShare = 0.5;

    /// <summary>Deterministic random number in [0, 1) for random events and ruins (Park-Miller, its own stream).</summary>
    public static double IncidentRand(Galaxy g)
    {
        if (g.IncidentSeed is <= 0 or >= 2147483647) g.IncidentSeed = 1 + Math.Abs(g.Seed * 48271 % 2147483646);
        return Rng.ParkMiller(ref g.IncidentSeed);
    }

    static int Draw(Galaxy g, int n) => Math.Min(n - 1, (int)Math.Floor(IncidentRand(g) * n));

    /// <summary>
    /// Whether an ion storm closes the lane between two planets: it closes all those of its
    /// planet. Lanes are short and many: closing one alone costs a fleet a second of detour.
    /// </summary>
    public static bool StormOn(Galaxy g, int a, int b)
    {
        // A walk, not Exists with a closure: asked for every lane and planet, at every step.
        foreach (var i in g.Ongoing)
        {
            if (i.Kind == IncidentKind.IonStorm && (i.Planet == a || i.Planet == b)) return true;
        }
        return false;
    }

    public static bool Booming(Galaxy g, int planetId) => Running(g, IncidentKind.TradeBoom, planetId);

    static bool Running(Galaxy g, IncidentKind kind, int planetId)
    {
        foreach (var i in g.Ongoing)
        {
            if (i.Kind == kind && i.Planet == planetId) return true;
        }
        return false;
    }

    /// <summary>Income factor of a planet: doubled during a trade boom.</summary>
    public static double BoomOf(Galaxy g, Planet p) => Booming(g, p.Id) ? BoomIncome : 1;

    public static bool Disturbed(Galaxy g, int planetId) => Running(g, IncidentKind.Disturbed, planetId);

    /// <summary>Income factor of a planet a raid has pillaged: halved while it recovers.</summary>
    public static double DisturbOf(Galaxy g, Planet p) => Disturbed(g, p.Id) ? DisturbIncome : 1;

    /// <summary>
    /// What a raid on this planet is worth: a minute of its income, at least `RaidFloor`. The credits are
    /// the stake of the planet's owner and the salvage of a raid beaten (a share of it), hence one number
    /// the alert can announce. Ships are never in it: raiders hold no empire, so the fleet cap (GalaxyFleetCap)
    /// does not meet them, and what a raid wins or loses is credits only. A technology or an ancient
    /// fragment would be one more thing taken here (Pillage) and given there (Salvage).
    /// </summary>
    public static double RaidWorth(Galaxy g, Planet p) => Math.Floor(Math.Max(RaidFloor, RaidMinutes * 60 * PlanetIncome(g, p)));

    /// <summary>
    /// What a raid beaten at a planet pays its defender, on top of the bounties of the ships shot down: a share of the raid's worth,
    /// taken from the raiders. Only a band of the Errants attacking a planet of a galaxy faction counts as a raid: nothing for
    /// an assault on a camp, nor over a lane.
    /// </summary>
    public static double RaidSalvage(Galaxy g, GalaxyBattle b, BattleResult result) =>
        b.Lane is null && result != BattleResult.Attacker && RaceOf(g, b.Attacker) == Faction.Errant && g.Factions.ContainsKey(b.Defender)
            && g.Planets[b.PlanetId] is { } planet && planet.Owner == b.Defender ? Math.Floor(RaidWorth(g, planet) * SalvageShare) : 0;

    /// <summary>What the pillage takes from the owner of the planet: the worth of the raid, no more than it has.</summary>
    public static double RaidStake(Galaxy g, Planet p) =>
        p.Owner is Side o && g.Factions.TryGetValue(o, out var f) ? Math.Min(RaidWorth(g, p), Math.Max(0, Math.Floor(f.Credits))) : 0;

    /// <summary>What a derelict holds, or a war band brings: more as the galaxy grows older.</summary>
    static ShipCounts Spoils(double time, bool band) => (time / 60, band) switch
    {
        ( < 12, false) => new() { [ShipClass.Frigate] = 2, [ShipClass.Battlecruiser] = 1 },
        ( < 12, true) => new() { [ShipClass.Frigate] = 3, [ShipClass.Battlecruiser] = 1 },
        ( < 25, false) => new() { [ShipClass.Frigate] = 3, [ShipClass.Battlecruiser] = 2 },
        ( < 25, true) => new() { [ShipClass.Frigate] = 4, [ShipClass.Battlecruiser] = 2 },
        (_, false) => new() { [ShipClass.Frigate] = 2, [ShipClass.Battlecruiser] = 2, [ShipClass.Dreadnought] = 1 },
        _ => new() { [ShipClass.Frigate] = 4, [ShipClass.Battlecruiser] = 2, [ShipClass.Dreadnought] = 1 },
    };

    static bool Empty(Galaxy g, int planetId) =>
        !g.Fleets.Values.Any(f => f.At == planetId) && !g.Ongoing.Exists(i => i.Planet == planetId || i.Other == planetId);

    static bool Held(Galaxy g, int planetId) => g.Planets[planetId].Owner is Side o && g.Factions.ContainsKey(o);

    /// <summary>Running events go on; a new one comes when its time has come, among those the galaxy has room for.</summary>
    static void UpdateIncidents(Galaxy g, double dt)
    {
        foreach (var i in g.Ongoing.ToList())
        {
            if (i.Kind == IncidentKind.Caravan)
            {
                if (EndCaravan(g, i, dt)) g.Ongoing.Remove(i);
                continue;
            }
            if (i.Kind == IncidentKind.Derelict && Claim(g, i)) continue;
            if ((i.Remaining -= dt) > 0) continue;
            g.Ongoing.Remove(i);
            if (i.Kind == IncidentKind.WarBand)
            {
                if (Battle.CountShips(i.Ships) > 0) OutOfTheDark(g, i);
                else if (FleetsAt(g, i.Planet, Faction.Errant).FirstOrDefault() is { } band) SendFleet(g, band.Id, i.Other);
            }
            else g.Events.Add(new IncidentEnded(i.Kind, i.Planet, i.Other));
        }
        Raid(g);
        if (!g.Incidents || g.Winner is not null) return;
        StartSmallRaid(g);
        if (g.NextIncident <= 0) g.NextIncident = g.Time + FirstIncident + IncidentRand(g) * IncidentSpread;
        if (g.Time < g.NextIncident) return;
        g.NextIncident = g.Time + IncidentGap + IncidentRand(g) * IncidentSpread;
        StartIncident(g);
    }

    /// <summary>A galaxy faction's planets next to one held by a side it is not allied with, with the planets beyond them.</summary>
    static List<(Planet Border, int Beyond)> Borders(Galaxy g) =>
        (from p in g.Planets where Held(g, p.Id)
         from n in Neighbours(g, p.Id) where g.Planets[n].Owner is Side o && !Allies(g, o, p.Owner!.Value)
         select (p, n)).ToList();

    /// <summary>A war band that waited in the dark comes out on its lane, on its way to strike.</summary>
    static void OutOfTheDark(Galaxy g, Incident band)
    {
        var f = new Fleet { Id = g.NextId++, Side = Faction.Errant, Ships = band.Ships.Clone(), From = band.Planet, To = band.Other, Came = band.Planet, ArrivedAt = g.Time };
        g.Fleets[f.Id] = f;
    }

    /// <summary>
    /// One of the events the galaxy has room for, at random. Neutral planets go fast, and with
    /// them went most derelicts and war bands: once none is left, a derelict comes to rest at a
    /// border planet without a fleet, and a war band comes out of the dark on a lane to one.
    /// </summary>
    static void StartIncident(Galaxy g)
    {
        var options = new List<Action>();
        var neutral = g.Planets.Where(p => p.Owner is null && Empty(g, p.Id)).Select(p => p.Id).ToList();
        var borders = Borders(g);
        var wrecks = neutral.Count > 0 ? neutral : borders.Select(b => b.Border.Id).Where(id => Empty(g, id)).Distinct().ToList();
        if (wrecks.Count > 0)
        {
            options.Add(() =>
            {
                var at = wrecks[Draw(g, wrecks.Count)];
                g.Ongoing.Add(new Incident { Kind = IncidentKind.Derelict, Planet = at, Remaining = DerelictTime, Ships = Spoils(g.Time, false) });
                g.Events.Add(new IncidentStarted(IncidentKind.Derelict, at));
            });
        }
        // A war band gathers at a neutral planet next to the border planet it means to strike.
        var raids = (from p in g.Planets where Held(g, p.Id)
                     from n in Neighbours(g, p.Id) where g.Planets[n].Owner is null && Empty(g, n)
                     select (Target: p, From: n)).ToList();
        if (raids.Count > 0)
        {
            options.Add(() =>
            {
                var (target, from) = raids[Draw(g, raids.Count)];
                AddShipsAt(g, Faction.Errant, from, Spoils(g.Time, true));
                g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = from, Other = target.Id, Remaining = WarBandWarning });
                g.Events.Add(new IncidentStarted(IncidentKind.WarBand, from, target.Id, target.Owner));
            });
        }
        else if (borders.Where(b => !StormOn(g, b.Border.Id, b.Beyond) && !g.Ongoing.Exists(i => i.Kind == IncidentKind.WarBand && i.Other == b.Border.Id)).ToList() is { Count: > 0 } ways)
        {
            options.Add(() =>
            {
                var (target, from) = ways[Draw(g, ways.Count)];
                g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = from, Other = target.Id, Remaining = WarBandWarning, Ships = Spoils(g.Time, true) });
                g.Events.Add(new IncidentStarted(IncidentKind.WarBand, from, target.Id, target.Owner));
            });
        }
        // A storm over a border planet, where the fleets are and go: behind the front it changes little.
        bool Calm(int id) => !g.Ongoing.Exists(i => i.Kind == IncidentKind.IonStorm && i.Planet == id);
        var stormy = borders.Select(b => b.Border.Id).Where(Calm).Distinct().ToList();
        if (stormy.Count == 0) stormy = g.Planets.Where(p => Held(g, p.Id) && Calm(p.Id)).Select(p => p.Id).ToList();
        if (stormy.Count > 0)
        {
            options.Add(() =>
            {
                var at = stormy[Draw(g, stormy.Count)];
                g.Ongoing.Add(new Incident { Kind = IncidentKind.IonStorm, Planet = at, Remaining = StormTime });
                g.Events.Add(new IncidentStarted(IncidentKind.IonStorm, at));
            });
        }
        var held = g.Planets.Where(p => Held(g, p.Id) && !Booming(g, p.Id)).ToList();
        if (held.Count > 0)
        {
            options.Add(() =>
            {
                var p = held[Draw(g, held.Count)];
                g.Ongoing.Add(new Incident { Kind = IncidentKind.TradeBoom, Planet = p.Id, Remaining = BoomTime });
                g.Events.Add(new IncidentStarted(IncidentKind.TradeBoom, p.Id, -1, p.Owner));
            });
        }
        if (CaravanLegs(g) is { Count: > 0 } legs)
        {
            options.Add(() =>
            {
                var (from, to) = legs[Draw(g, legs.Count)];
                SendCaravan(g, from, to);
            });
        }
        if (MercenarySites(g) is { Count: > 0 } sites)
        {
            options.Add(() =>
            {
                var at = sites[Draw(g, sites.Count)];
                g.Ongoing.Add(new Incident { Kind = IncidentKind.Mercenaries, Planet = at, Remaining = MercenaryTime, Ships = Spoils(g.Time, false) });
                g.Events.Add(new IncidentStarted(IncidentKind.Mercenaries, at, -1, g.Planets[at].Owner));
            });
        }
        if (options.Count > 0) options[Draw(g, options.Count)]();
    }

    /// <summary>
    /// A camp sends a small band against the planet next to it now and then, on a timer of its own, so that raids are frequent
    /// without making the rare events rarer. The timer draws from the incident stream only where there are nomads.
    /// </summary>
    static void StartSmallRaid(Galaxy g)
    {
        if (g.Nomads == NomadLevel.Off) return;
        var pace = g.Nomads == NomadLevel.Few ? FewRaidPace : 1;
        if (g.NextRaid <= 0) g.NextRaid = g.Time + (FirstRaid + IncidentRand(g) * RaidSpread) * pace;
        if (g.Time < g.NextRaid) return;
        if (CampRaids(g) is not { Count: > 0 } raids) return;
        g.NextRaid = g.Time + (RaidGap + IncidentRand(g) * RaidSpread) * pace;
        var (camp, target) = raids[Draw(g, raids.Count)];
        g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = camp.Id, Other = target.Id, Remaining = WarBandWarning, Ships = CampBand(g.Time) });
        g.Events.Add(new IncidentStarted(IncidentKind.WarBand, camp.Id, target.Id, target.Owner));
    }

    /// <summary>The first galaxy fleet docked at a derelict, out of battle, takes its ships in.</summary>
    static bool Claim(Galaxy g, Incident derelict)
    {
        var by = FleetsAt(g, derelict.Planet).Where(f => g.Factions.ContainsKey(f.Side)).OrderBy(f => f.ArrivedAt).FirstOrDefault();
        if (by is null) return false;
        AddShipsAt(g, by.Side, derelict.Planet, derelict.Ships, null, DerelictCondition);
        g.Ongoing.Remove(derelict);
        g.Events.Add(new IncidentEnded(IncidentKind.Derelict, derelict.Planet, -1, by.Side));
        return true;
    }

    /// <summary>
    /// War bands never take planets. One at rest at a galaxy faction's planet, with nothing left
    /// there to fight it, pillages it: its owner loses the stake (RaidStake) and the planet is disturbed
    /// for a while (its income halved, no raid on it). Then it vanishes into the dark. The Errants' guard, on their own planet, stays.
    /// A band that holds fleets (GalaxyCapture.cs) waits for the end of the hold first, and carries them off when it leaves.
    /// </summary>
    static void Raid(Galaxy g)
    {
        FreeCaptives(g);
        foreach (var band in g.Fleets.Values.Where(f => f.Side == Faction.Errant && f.At is int && f.BattleId is null).ToList())
        {
            var at = g.Planets[band.At!.Value];
            if (at.Owner == Faction.Errant || g.Ongoing.Exists(i => i.Kind == IncidentKind.WarBand && i.Planet == at.Id) || BattleAt(g, at.Id)) continue;
            if (g.Ongoing.Exists(i => i.Kind == IncidentKind.Caravan && i.Fleet == band.Id)) continue;
            // What stands in orbit without a station holds nothing (Battle.Outcome): a battle there
            // would end at once, again and again, the band never leaving.
            if (Held(g, at.Id) && Clash(g, FleetsAt(g, at.Id), at.Station > 0 ? at.Owner : null) is not null) continue;
            if (Waiting(g, at.Id)) continue;
            g.Fleets.Remove(band.Id);
            CarryOff(g, at.Id);
            if (!Held(g, at.Id)) continue;
            var loot = RaidStake(g, at);
            g.Factions[at.Owner!.Value].Credits -= loot;
            var rest = g.Ongoing.Find(i => i.Kind == IncidentKind.Disturbed && i.Planet == at.Id);
            if (rest is null) g.Ongoing.Add(new Incident { Kind = IncidentKind.Disturbed, Planet = at.Id, Remaining = DisturbTime });
            else rest.Remaining = DisturbTime;
            g.Events.Add(new IncidentEnded(IncidentKind.WarBand, at.Id, -1, at.Owner, loot));
        }
    }
}
