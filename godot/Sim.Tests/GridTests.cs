// The spatial grid (not in the web version as an array): a query meets exactly the entities of
// the cells in reach, column after column and in insertion order within a cell, as the web
// version's grid does; places off the map fall in its first column or row.
using Xunit;

namespace SandboxShip.Sim.Tests;

public class GridTests
{
    /// <summary>What a query must meet, the plain way: each entity's cell, those in reach, in that order.</summary>
    static List<Entity> Expected(List<Entity> all, double x, double y, double r)
    {
        const double Cell = 200;
        var reach = r + all.Max(e => e.Radius);
        var (x0, x1) = ((int)Math.Floor((x - reach) / Cell), (int)Math.Floor((x + reach) / Cell));
        var (y0, y1) = ((int)Math.Floor((y - reach) / Cell), (int)Math.Floor((y + reach) / Cell));
        (int, int) CellOf(Entity e) => (Math.Max(0, (int)Math.Floor(e.X / Cell)), Math.Max(0, (int)Math.Floor(e.Y / Cell)));
        return [.. all.Select((e, i) => (e, i, c: CellOf(e)))
            .Where(p => p.c.Item1 >= x0 && p.c.Item1 <= x1 && p.c.Item2 >= y0 && p.c.Item2 <= y1)
            .OrderBy(p => p.c.Item1).ThenBy(p => p.c.Item2).ThenBy(p => p.i).Select(p => p.e)];
    }

    [Fact]
    public void A_query_meets_the_entities_in_reach_in_the_grids_order()
    {
        var rng = new Random(5);
        var all = new List<Entity>();
        for (var i = 0; i < 600; i++)
        {
            // Mostly on a large map, some off its edges.
            all.Add(new Entity { Id = i + 1, X = rng.NextDouble() * 8600 - 300, Y = rng.NextDouble() * 6000 - 300, Radius = 5 + rng.NextDouble() * 60 });
        }
        var grid = new SpatialGrid();
        foreach (var e in all) grid.Add(e);
        for (var q = 0; q < 300; q++)
        {
            var (x, y, r) = (rng.NextDouble() * 9000 - 500, rng.NextDouble() * 6400 - 500, rng.NextDouble() * 900);
            var met = new List<Entity>();
            foreach (var e in grid.Near(x, y, r)) met.Add(e);
            Assert.Equal(Expected(all, x, y, r), met);
        }
        // Refilled, it holds the new places only; empty, it meets nothing.
        foreach (var e in all) e.X = 8000 - e.X;
        var refill = new EntityStore();
        foreach (var e in all) refill.Add(e);
        grid.Rebuild(refill);
        var near = new List<Entity>();
        foreach (var e in grid.Near(4000, 2700, 500)) near.Add(e);
        Assert.Equal(Expected(all, 4000, 2700, 500), near);
        var none = new List<Entity>();
        foreach (var e in new SpatialGrid().Near(100, 100, 1000)) none.Add(e);
        Assert.Empty(none);
    }

    /// <summary>
    /// A bounded query (targeting, repairs) leaves out only cells where nothing of the sides asked
    /// reaches within its range: of what Near brings, every entity of those sides whose edge or
    /// keel is within range comes, in the same order. Long hulls, sides past the 31st and a place
    /// that is not a number included.
    /// </summary>
    [Fact]
    public void A_bounded_query_keeps_everything_in_reach_in_the_same_order()
    {
        var rng = new Random(9);
        var longHulls = Data.Ships.All.Where(c => Data.Ships.Defs[c].Beam > 0).ToArray();
        Assert.NotEmpty(longHulls);
        var all = new List<Entity>();
        for (var i = 0; i < 900; i++)
        {
            var hull = rng.Next(6) == 0;
            all.Add(new Entity
            {
                Id = i + 1, X = rng.NextDouble() * 8600 - 300, Y = rng.NextDouble() * 6000 - 300, Angle = rng.NextDouble() * Math.Tau,
                Kind = hull ? EntityKind.Ship : EntityKind.Structure, Type = hull ? Ids.Of(longHulls[rng.Next(longHulls.Length)]) : "platform",
                Radius = hull ? 20 + rng.NextDouble() * 300 : 5 + rng.NextDouble() * 80,
                Side = new Side(rng.Next(9) == 0 ? 31 + rng.Next(3) : rng.Next(8)),
            });
        }
        all[17].X = double.NaN;
        var grid = new SpatialGrid();
        foreach (var e in all) grid.Add(e);
        var (met, kept) = (0, 0);
        for (var q = 0; q < 400; q++)
        {
            var (x, y, r) = (rng.NextDouble() * 9000 - 500, rng.NextDouble() * 6400 - 500, rng.NextDouble() * 900);
            var side = new Side(rng.Next(9) == 0 ? 32 : rng.Next(8));
            var mask = rng.Next(2) == 0 ? SpatialGrid.Others(side) : SpatialGrid.SideBit(side) | SpatialGrid.SideBit(new Side(rng.Next(8)));
            bool Wanted(Entity t) => (SpatialGrid.SideBit(t.Side) & mask) != 0 && !(Worlds.Gap(t, x, y) >= r);
            var near = new List<Entity>();
            foreach (var t in grid.Near(x, y, r)) near.Add(t);
            var bounded = new List<Entity>();
            foreach (var t in grid.Bound().Near(x, y, r, mask)) bounded.Add(t);
            Assert.Equal(near.Where(Wanted), bounded.Where(Wanted));
            // Only cells are left out: what it brings, it brings in Near's order.
            Assert.Equal(near.Where(bounded.Contains), bounded);
            (met, kept) = (met + near.Count, kept + bounded.Count);
        }
        // And it does leave cells out.
        Assert.InRange(kept, 1, met * 3 / 4);
    }

    /// <summary>
    /// Separation's query around a ship, while ships are pushed about (Moved told each time): of
    /// what Near brings, everything whose reach overlaps the ship's where it now stands, along
    /// both axes, comes in the same order, however far things moved since the grid was filled.
    /// </summary>
    [Fact]
    public void A_query_around_a_ship_follows_what_moved()
    {
        var rng = new Random(13);
        var all = new List<Entity>();
        for (var i = 0; i < 700; i++)
            all.Add(new Entity { Id = i + 1, Kind = EntityKind.Structure, Type = "platform", X = rng.NextDouble() * 6000, Y = rng.NextDouble() * 4000, Radius = 8 + rng.NextDouble() * 90, Side = new Side(rng.Next(3)) });
        var grid = new SpatialGrid();
        foreach (var e in all) grid.Add(e);
        var cells = all.Select(grid.CellOf).ToList();
        var bounded = grid.Bound();
        static double Reach(Entity e) => Math.Max(e.Radius, e.Beam);
        var (met, kept) = (0, 0);
        for (var round = 0; round < 600; round++)
        {
            // Some move, a little or far, before or after their cell's box is worked out.
            for (var m = 0; m < 3; m++)
            {
                var k = rng.Next(all.Count);
                var far = rng.Next(10) == 0 ? 600 : 40;
                (all[k].X, all[k].Y) = (all[k].X + (rng.NextDouble() - 0.5) * far, all[k].Y + (rng.NextDouble() - 0.5) * far);
                bounded.Moved(cells[k], all[k]);
            }
            var a = all[rng.Next(all.Count)];
            bool Touches(Entity b) => Math.Abs(b.X - a.X) < Reach(a) + Reach(b) && Math.Abs(b.Y - a.Y) < Reach(a) + Reach(b);
            var near = new List<Entity>();
            foreach (var b in grid.Near(a.X, a.Y, a.Radius)) near.Add(b);
            var around = new List<Entity>();
            var q = bounded.Around(a);
            while (q.MoveNext())
            {
                around.Add(q.Current);
                Assert.Equal(cells[all.IndexOf(q.Current)], q.CellIndex);
            }
            Assert.Equal(near.Where(Touches), around.Where(Touches));
            Assert.Equal(near.Where(around.Contains), around);
            (met, kept) = (met + near.Count, kept + around.Count);
        }
        Assert.InRange(kept, 1, met * 3 / 4);
    }
}
