// Rules of this version only (not in the web version): where each ship of a fleet ordered
// together stands (Formations): ranks by role, each hull's own spacing, the artillery spread well
// back, places taken from the side ships stand on, and a short step that keeps the fleet's heading.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class FormationTests
{
    static World Open()
    {
        var w = CreateWorld(8000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    /// <summary>A fleet of the given classes scattered at random around (x, y), each hull clear of the others.</summary>
    static List<Entity> Scatter(World w, int seed, double x, double y, params (ShipClass Cls, int N)[] fleet)
    {
        var rnd = new Random(seed);
        var ships = new List<Entity>();
        foreach (var (cls, n) in fleet)
        {
            for (var i = 0; i < n; i++)
            {
                var r = Ships.Defs[cls].Radius;
                double px, py;
                var tries = 0;
                do
                {
                    px = x + (rnd.NextDouble() - 0.5) * 1400;
                    py = y + (rnd.NextDouble() - 0.5) * 700;
                }
                while (++tries < 300 && ships.Any(s => Hypot(s.X - px, s.Y - py) < s.Radius + r + 16));
                ships.Add(SpawnShip(w, Faction.Klaed, cls, px, py));
            }
        }
        return ships;
    }

    static Point Place(Entity s) => new(s.Order!.X, s.Order.Y);

    /// <summary>A ship's place as (forward, lateral) from (x, y), along the heading its fleet was given.</summary>
    static (double F, double L) Frame(Entity s, double x, double y)
    {
        var g = s.Order!.Group!;
        var (rx, ry) = (s.Order.X - x, s.Order.Y - y);
        return (rx * g.DirX + ry * g.DirY, -rx * g.DirY + ry * g.DirX);
    }

    [Fact]
    public void The_artillery_stands_well_behind_the_front_and_one_shell_never_hits_two_pieces()
    {
        var w = Open();
        var fleet = Scatter(w, 1, 1500, 2000, (ShipClass.Bulwark, 1), (ShipClass.Frigate, 3), (ShipClass.Artillery, 8),
            (ShipClass.Corvette, 4), (ShipClass.Support, 2), (ShipClass.Jammer, 1));
        Movement.IssueMove(w, fleet.Select(s => s.Id), 5000, 2000);
        var guns = fleet.Where(s => s.Cls == ShipClass.Artillery).ToList();
        var front = fleet.Where(s => s.Cls is ShipClass.Bulwark or ShipClass.Frigate).Max(s => Frame(s, 5000, 2000).F);
        foreach (var g in guns) Expect.Less(Frame(g, 5000, 2000).F, front - Formations.GunDepth + 1e-6);
        foreach (var a in guns)
        {
            foreach (var b in guns)
            {
                if (a != b) Expect.GreaterOrEqual(Dist(Place(a), Place(b)) - a.Radius - b.Radius, 2 * Combat.ShellBlast);
            }
        }
        // The old block put them among the frigates, two or three to a shell.
        Run(w, 120);
        foreach (var a in guns)
        {
            foreach (var b in guns) if (a != b) Expect.Greater(Dist(a, b) - a.Radius - b.Radius, 2 * Combat.ShellBlast - 20);
        }
    }

    [Fact]
    public void Each_hull_keeps_its_own_spacing_not_the_biggest_ones()
    {
        var w = Open();
        var fleet = Scatter(w, 2, 1500, 2000, (ShipClass.Dreadnought, 1), (ShipClass.Frigate, 6));
        Movement.IssueMove(w, fleet.Select(s => s.Id), 5000, 2000);
        var frigates = fleet.Where(s => s.Cls == ShipClass.Frigate).ToList();
        // The old spacing was the dreadnought's radius x 2.4, 163 between any two places.
        foreach (var f in frigates)
        {
            var nearest = frigates.Where(o => o != f).Min(o => Dist(Place(f), Place(o)));
            Expect.Less(nearest, 2 * f.Radius + Formations.Gap + 1);
        }
        foreach (var a in fleet)
        {
            foreach (var b in fleet) if (a != b) Expect.GreaterOrEqual(Dist(Place(a), Place(b)), a.Radius + b.Radius + Formations.Gap - 1e-6);
        }
    }

    [Fact]
    public void A_row_takes_its_ships_from_the_side_they_stand_on()
    {
        var w = Open();
        var frigates = Enumerable.Range(0, 5).Select(i => SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1000 + (i % 2) * 150, 1700 + i * 140)).ToList();
        // Listed in an order that has nothing to do with where they stand.
        Movement.IssueMove(w, [frigates[3].Id, frigates[0].Id, frigates[4].Id, frigates[2].Id, frigates[1].Id], 5000, 2000);
        // Heading east, the row runs north to south as they do: no one crosses another's way.
        for (var i = 1; i < frigates.Count; i++) Expect.Greater(frigates[i].Order!.Y, frigates[i - 1].Order!.Y);
    }

    [Fact]
    public void Ships_of_a_class_never_hold_places_they_could_trade_for_shorter_trips()
    {
        var w = Open();
        var fleet = Scatter(w, 3, 1500, 2000, (ShipClass.Bulwark, 1), (ShipClass.Battlecruiser, 2), (ShipClass.Frigate, 6),
            (ShipClass.Artillery, 6), (ShipClass.Support, 2), (ShipClass.Corvette, 4), (ShipClass.Fighter, 8));
        var from = fleet.ToDictionary(s => s.Id, s => new Point(s.X, s.Y));
        // Every class under Formations.Reach ships: any two of them may trade.
        Movement.IssueMove(w, fleet.Select(s => s.Id), 3500, 900);
        double Sq(Point a, Point b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
        foreach (var a in fleet)
        {
            foreach (var b in fleet)
            {
                if (a.Id >= b.Id || a.Cls != b.Cls) continue;
                var kept = Sq(from[a.Id], Place(a)) + Sq(from[b.Id], Place(b));
                var traded = Sq(from[a.Id], Place(b)) + Sq(from[b.Id], Place(a));
                Expect.Less(kept, traded + 1e-3);
            }
        }
    }

    [Fact]
    public void Scouts_lead_and_small_craft_keep_to_the_wings()
    {
        var w = Open();
        var fleet = Scatter(w, 4, 1500, 2000, (ShipClass.Dreadnought, 1), (ShipClass.Frigate, 3), (ShipClass.Scout, 3), (ShipClass.Fighter, 6));
        Movement.IssueMove(w, fleet.Select(s => s.Id), 5000, 2000);
        var body = fleet.Where(s => s.Cls is ShipClass.Dreadnought or ShipClass.Frigate).ToList();
        var lead = body.Max(s => Frame(s, 5000, 2000).F);
        foreach (var s in fleet.Where(s => s.Cls == ShipClass.Scout)) Expect.Greater(Frame(s, 5000, 2000).F, lead + Formations.ScoutLead - 1e-6);
        var flank = body.Max(s => Math.Abs(Frame(s, 5000, 2000).L) + s.Radius);
        foreach (var f in fleet.Where(s => s.Cls == ShipClass.Fighter)) Expect.Greater(Math.Abs(Frame(f, 5000, 2000).L), flank);
    }

    [Fact]
    public void A_short_step_keeps_the_fleets_heading_a_long_one_turns_it()
    {
        var w = Open();
        var d = SpawnShip(w, Faction.Klaed, ShipClass.Dreadnought, 1000, 2000);
        var frigates = Enumerable.Range(0, 3).Select(i => SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 900, 1880 + i * 120)).ToList();
        var ids = frigates.Select(s => s.Id).Append(d.Id).ToList();
        Movement.IssueMove(w, ids, 3000, 2000);
        Run(w, 120);
        Assert.Null(d.Order);
        double MidX() => frigates.Append(d).Average(s => s.X);

        // Back a little: still facing east, the dreadnought ahead of the frigates.
        Movement.IssueMove(w, ids, MidX() - 200, 2000);
        foreach (var f in frigates) Expect.Greater(d.Order!.X, f.Order!.X);
        // Again while still on the way: the move under way gives the heading.
        Movement.IssueMove(w, ids, MidX() - 150, 2000);
        foreach (var f in frigates) Expect.Greater(d.Order!.X, f.Order!.X);
        // Far back: the fleet turns round, the dreadnought west of the frigates.
        Movement.IssueMove(w, ids, MidX() - 1200, 2000);
        foreach (var f in frigates) Expect.Less(d.Order!.X, f.Order!.X);
    }
}
