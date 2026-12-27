using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public enum HappeningKind { None, Derelict, Cargo, Flare }

public enum HappeningPhase { Announced, Begun, Claimed, Lost, Over }

public sealed record HappeningNews(HappeningKind Kind, HappeningPhase Phase, double X, double Y, int Value, Side? Side = null) : SimEvent;

public sealed class HappeningState
{
    public HappeningKind Kind;
    public bool Begun;
    public double X, Y, GoalX, GoalY;
    public double Until;
    public int Value;
    public Side? Claim;
    public double Progress;
    public bool Contested;
    public int Cargo = -1;
    public HappeningKind Last;
    public double Next = Happenings.First;
    public int Seed;
    public Dictionary<Side, List<int>> Parties = [];
}

public static class Happenings
{
    public const double First = 240, Gap = 180, GapSpread = 60, Warning = 30;
    public const double DerelictTime = 120, CargoTime = 420, FlareTime = 20;
    public const double Radius = 320, CaptureTime = 12, CargoFrom = 480;
    public const double DerelictHull = 0.6;
    public const int MaxValue = 8000;
    const double Inset = 420, StationClearance = 1200, Arrive = 150, Chase = 400;
    const int Tries = 24;

    public static bool Active(World world, HappeningKind kind) => world.Happening is { Begun: true } h && h.Kind == kind;

    public static Entity? Cargo(World world) => world.Happening is { Cargo: >= 0 } h ? world.Entities.Get(h.Cargo) : null;

    public static bool Known(World world, Entity e) => world.Happening is { Cargo: >= 0 } h && h.Cargo == e.Id;

    public static bool Sent(World world, Entity e)
    {
        if (world.Happening is not { Parties.Count: > 0 } h) return false;
        return h.Parties.TryGetValue(e.Side, out var party) && party.Contains(e.Id);
    }

    public static double Left(World world)
    {
        if (world.Happening is not { } h) return 0;
        var left = h.Until - world.Time;
        if (!h.Begun || Cargo(world) is not { } cargo) return left;
        var speed = Data.Ships.Defs[ShipClass.Carrier].Speed * Factions.Trait(Faction.Errant).Speed;
        return Math.Min(left, Hypot(h.GoalX - cargo.X, h.GoalY - cargo.Y) / speed);
    }

    static double Rand(HappeningState h) => Rng.Mulberry32(ref h.Seed);

    static double Between(HappeningState h, double from, double to) => from + Rand(h) * (to - from);

    public static void Setup(World world, int seed)
    {
        world.Happening = new HappeningState { Seed = seed ^ 0x5E3D71A9 };
        if (!world.Factions.ContainsKey(Faction.Errant)) AddFaction(world, Faction.Errant, 0);
        world.Factions[Faction.Errant].AutoAbilities = true;
    }

    public static ShipCounts Ships(int value)
    {
        var ships = new ShipCounts();
        var left = (double)value;
        void Fill(ShipClass cls, double share)
        {
            var cost = Data.Ships.FightValue(cls);
            var n = (int)Math.Floor(left * share / cost);
            if (n <= 0) return;
            ships.Increase(cls, n);
            left -= n * cost;
        }
        Fill(ShipClass.Battlecruiser, 0.6);
        Fill(ShipClass.Frigate, 1);
        if (ships.Count == 0) ships.Increase(ShipClass.Frigate, 1);
        return ships;
    }

    public static void Update(World world, double dt)
    {
        if (world.Happening is not { } h || world.Winner is not null) return;
        if (h.Kind == HappeningKind.None)
        {
            if (world.Time >= h.Next) Announce(world, h);
            return;
        }
        if (!h.Begun)
        {
            if (world.Time < h.Until) return;
            Begin(world, h);
            return;
        }
        switch (h.Kind)
        {
            case HappeningKind.Derelict: Capture(world, h, dt); break;
            case HappeningKind.Cargo: Haul(world, h); break;
            case HappeningKind.Flare: Burn(world, h); break;
        }
    }

    static void Announce(World world, HappeningState h)
    {
        var kinds = new List<HappeningKind>(3);
        foreach (var kind in new[] { HappeningKind.Derelict, HappeningKind.Cargo, HappeningKind.Flare })
        {
            if (kind != h.Last && (kind != HappeningKind.Cargo || world.Time >= CargoFrom)) kinds.Add(kind);
        }
        h.Kind = h.Last = kinds[(int)(Rand(h) * kinds.Count)];
        h.Begun = false;
        h.Until = world.Time + Warning;
        h.Value = h.Kind == HappeningKind.Flare ? 0 : (int)Math.Min(MaxValue, 1500 + 100 * Math.Floor(world.Time / 60));
        (h.X, h.Y) = (world.Width / 2, world.Height / 2);
        if (h.Kind == HappeningKind.Derelict) PlaceDerelict(world, h);
        if (h.Kind == HappeningKind.Cargo) PlaceRoute(world, h);
        Tell(world, h, HappeningPhase.Announced);
    }

    static List<Entity> Stations(World world)
    {
        var stations = new List<Entity>();
        foreach (var f in world.Factions.Values) if (StationOf(world, f.Id) is { } s) stations.Add(s);
        return stations;
    }

    static void PlaceDerelict(World world, HappeningState h)
    {
        var stations = Stations(world);
        var best = double.PositiveInfinity;
        for (var i = 0; i < Tries; i++)
        {
            var (x, y) = (Between(h, Inset, world.Width - Inset), Between(h, Inset, world.Height - Inset));
            double near = double.PositiveInfinity, far = 0;
            foreach (var s in stations)
            {
                var d = Hypot(s.X - x, s.Y - y);
                near = Math.Min(near, d);
                far = Math.Max(far, d);
            }
            var score = stations.Count == 0 ? 0 : far - near;
            if (near < StationClearance) score += world.Width + StationClearance - near;
            if (!Terrains.Clear(world, x, y, 200)) score += world.Width;
            if (score >= best) continue;
            best = score;
            (h.X, h.Y) = (x, y);
        }
    }

    static void PlaceRoute(World world, HappeningState h)
    {
        var stations = Stations(world);
        var best = double.NegativeInfinity;
        for (var i = 0; i < Tries; i++)
        {
            var across = Rand(h) < 0.5;
            var (a, b) = (Rand(h), Rand(h));
            var back = Rand(h) < 0.5;
            var from = across ? new Point(Inset, Inset + a * (world.Height - 2 * Inset)) : new Point(Inset + a * (world.Width - 2 * Inset), Inset);
            var to = across ? new Point(world.Width - Inset, Inset + b * (world.Height - 2 * Inset)) : new Point(Inset + b * (world.Width - 2 * Inset), world.Height - Inset);
            if (back) (from, to) = (to, from);
            var room = double.PositiveInfinity;
            foreach (var s in stations) room = Math.Min(room, GapToRoute(s, from, to));
            if (room <= best) continue;
            best = room;
            (h.X, h.Y, h.GoalX, h.GoalY) = (from.X, from.Y, to.X, to.Y);
        }
    }

    static double GapToRoute(Entity s, Point from, Point to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var t = Math.Clamp(((s.X - from.X) * dx + (s.Y - from.Y) * dy) / (dx * dx + dy * dy), 0, 1);
        return Hypot(s.X - from.X - dx * t, s.Y - from.Y - dy * t);
    }

    static void Begin(World world, HappeningState h)
    {
        h.Begun = true;
        h.Until = world.Time + h.Kind switch
        {
            HappeningKind.Derelict => DerelictTime,
            HappeningKind.Cargo => CargoTime,
            _ => FlareTime,
        };
        if (h.Kind == HappeningKind.Cargo) Launch(world, h);
        Tell(world, h, HappeningPhase.Begun);
    }

    static void Launch(World world, HappeningState h)
    {
        var heading = Math.Atan2(h.GoalY - h.Y, h.GoalX - h.X);
        var cargo = SpawnShip(world, Faction.Errant, ShipClass.Carrier, h.X, h.Y, heading);
        cargo.Stance = Stance.Hold;
        h.Cargo = cargo.Id;
        Movement.IssueMove(world, [cargo.Id], h.GoalX, h.GoalY);
        var guards = Math.Min(5, 1 + (int)(world.Time / 600));
        for (var i = 0; i < guards; i++)
        {
            var side = (i % 2 == 0 ? 1 : -1) * (160 + 70 * (i / 2));
            var guard = SpawnShip(world, Faction.Errant, ShipClass.Frigate, h.X - Math.Sin(heading) * side, h.Y + Math.Cos(heading) * side, heading);
            Movement.IssueGuard(world, [guard.Id], cargo.Id);
        }
    }

    static void Capture(World world, HappeningState h, double dt)
    {
        Side? camp = null;
        h.Contested = false;
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Launched || e.Pod || e.Race == Faction.Errant || e.Hull <= 0 || Hypot(e.X - h.X, e.Y - h.Y) > Radius) continue;
            if (camp is not Side c) camp = e.Side;
            else if (!Allies(world, c, e.Side)) h.Contested = true;
        }
        if (!h.Contested && camp is Side by)
        {
            if (h.Claim is Side claim && !Allies(world, claim, by))
            {
                h.Progress -= dt / CaptureTime;
                if (h.Progress <= 0) (h.Progress, h.Claim) = (0, null);
            }
            else
            {
                h.Claim ??= by;
                h.Progress = Math.Min(1, h.Progress + dt / CaptureTime);
                if (h.Progress >= 1)
                {
                    Board(world, h, h.Claim.Value);
                    End(world, h, HappeningPhase.Claimed, h.Claim);
                    return;
                }
            }
        }
        if (world.Time >= h.Until && !h.Contested && camp is null) End(world, h, HappeningPhase.Lost);
    }

    public static List<(ShipClass Cls, double X, double Y, double Angle)> Berths(HappeningState h)
    {
        var ships = Ships(h.Value).SelectMany(s => Enumerable.Repeat(s.Key, s.Value)).ToList();
        var berths = new List<(ShipClass, double, double, double)>(ships.Count);
        var turn = (h.X + h.Y) % Math.Tau;
        for (var i = 0; i < ships.Count; i++)
        {
            var a = turn + i * Math.Tau / ships.Count;
            var reach = ships.Count == 1 ? 0 : 110 + 60 * (i % 2);
            berths.Add((ships[i], h.X + Math.Cos(a) * reach, h.Y + Math.Sin(a) * reach, turn * 2 + i * 2.4));
        }
        return berths;
    }

    static void Board(World world, HappeningState h, Side side)
    {
        foreach (var (cls, x, y, angle) in Berths(h))
        {
            var ship = SpawnShip(world, side, cls, x, y, angle);
            ship.Hull = ship.MaxHull * DerelictHull;
            ship.Shield = 0;
        }
    }

    static void Haul(World world, HappeningState h)
    {
        if (Cargo(world) is not { } cargo)
        {
            End(world, h, HappeningPhase.Lost);
            return;
        }
        (h.X, h.Y) = (cargo.X, cargo.Y);
        if (Hypot(h.GoalX - cargo.X, h.GoalY - cargo.Y) <= Arrive || world.Time >= h.Until)
        {
            Leave(world, cargo);
            End(world, h, HappeningPhase.Lost);
        }
        else if (cargo.Order is null) Movement.IssueMove(world, [cargo.Id], h.GoalX, h.GoalY);
    }

    static void Leave(World world, Entity cargo)
    {
        var gone = new List<int>();
        foreach (var e in world.Entities)
        {
            var guard = e.Side == cargo.Side && e.Order is { Type: OrderType.Guard } o && o.TargetId == cargo.Id;
            if (e == cargo || guard || e.CarrierId == cargo.Id) gone.Add(e.Id);
        }
        foreach (var id in gone)
        {
            foreach (var part in ChildrenOf(world, id).ToList()) world.Entities.Remove(part.Id);
            world.Entities.Remove(id);
        }
    }

    public static void Downed(World world, Entity e)
    {
        if (world.Happening is not { } h || h.Cargo != e.Id) return;
        if (e.LastHitBy is not Side by || !world.Factions.TryGetValue(by, out var f) || f.Race == Faction.Errant)
        {
            End(world, h, HappeningPhase.Lost);
            return;
        }
        f.Credits += h.Value;
        f.Bounties += h.Value;
        f.Stats.Earned += h.Value;
        (h.X, h.Y) = (e.X, e.Y);
        End(world, h, HappeningPhase.Claimed, by);
    }

    static void Burn(World world, HappeningState h)
    {
        var left = h.Until - world.Time;
        if (left <= 0)
        {
            End(world, h, HappeningPhase.Over);
            return;
        }
        foreach (var e in world.Entities)
        {
            if (e.MaxShield <= 0) continue;
            e.Shield = 0;
            e.ShieldDown = Math.Max(e.ShieldDown, left);
        }
    }

    static void End(World world, HappeningState h, HappeningPhase phase, Side? side = null)
    {
        Tell(world, h, phase, side);
        foreach (var (owner, party) in h.Parties)
        {
            if (!world.Factions.TryGetValue(owner, out var f)) continue;
            var back = party.Where(id => world.Entities.Get(id) is { Hull: > 0, Order: null or { Type: OrderType.AttackMove } }).ToList();
            if (back.Count > 0) Movement.IssueMove(world, back, f.RallyX, f.RallyY);
        }
        h.Parties.Clear();
        h.Kind = HappeningKind.None;
        h.Begun = h.Contested = false;
        h.Claim = null;
        h.Progress = 0;
        h.Cargo = -1;
        h.Next = world.Time + Between(h, Gap, Gap + GapSpread);
    }

    static void Tell(World world, HappeningState h, HappeningPhase phase, Side? side = null) =>
        world.Events.Add(new HappeningNews(h.Kind, phase, h.X, h.Y, h.Value, side));

    public static void Think(World world, FactionState f)
    {
        if (world.Happening is not { Kind: HappeningKind.Derelict or HappeningKind.Cargo } h || f.AI is not { } ai || Difficulties[ai.Difficulty].HomeOnly) return;
        if (h.Kind == HappeningKind.Cargo && !h.Begun || StationOf(world, f.Id) is not { } station) return;
        h.Parties.TryGetValue(f.Id, out var party);
        party?.RemoveAll(id => world.Entities.Get(id) is not { } e || e.Side != f.Id || e.Retreating || e.Mending || e.Pilot is not null);
        if (party is not { Count: > 0 })
        {
            if (ai.ThreatSeen >= 0) return;
            party = Muster(world, f, h, station);
            if (party.Count == 0) return;
            h.Parties[f.Id] = party;
        }
        var reach = h.Kind == HappeningKind.Cargo ? Chase : Radius / 2;
        var late = party.Where(id =>
        {
            var e = world.Entities.Get(id)!;
            if (e.Order is { } o) return o.Type is OrderType.Move or OrderType.AttackMove && Hypot(o.X - h.X, o.Y - h.Y) > Chase;
            return Hypot(e.X - h.X, e.Y - h.Y) > reach;
        }).ToList();
        if (late.Count > 0) Movement.IssueMove(world, late, h.X, h.Y, true);
    }

    static List<int> Muster(World world, FactionState f, HappeningState h, Entity station)
    {
        var guards = 0.0;
        if (h.Kind == HappeningKind.Cargo)
        {
            foreach (var e in world.Entities)
            {
                if (e.Kind == EntityKind.Ship && !e.Launched && e.Race == Faction.Errant && Hypot(e.X - h.X, e.Y - h.Y) < 900) guards += Data.Ships.FightValue(e.Cls) * (e.Id == h.Cargo ? 0.4 : 1);
            }
        }
        var needed = Math.Max(1200, h.Kind == HappeningKind.Cargo ? guards * 1.2 : h.Value * 0.6);
        var party = new List<int>();
        var worth = 0.0;
        foreach (var e in Ai.Warships(world, f).Where(e => Ai.Ready(world, e) && e.Stance != Stance.Hold && !ai(e)).OrderBy(e => Hypot(e.X - h.X, e.Y - h.Y)).ThenBy(e => e.Id))
        {
            if (worth >= needed) break;
            party.Add(e.Id);
            worth += Data.Ships.FightValue(e.Cls);
        }
        if (worth < needed) return [];
        foreach (var id in party) world.Entities.Get(id)!.Stance = Stance.Defensive;
        return party;

        bool ai(Entity e) => f.AI!.Besiegers.Contains(e.Id);
    }
}
