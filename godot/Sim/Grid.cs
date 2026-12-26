// Uniform grid over the battle map: neighbour queries without testing every pair. Port of
// src/sim/grid.ts.
namespace SandboxShip.Sim;

public sealed class SpatialGrid
{
    const double Cell = 200;
    /// <summary>
    /// Cells column after column, `rows` to a column: a flat array, which the many queries of a
    /// step walk far faster than they would ask a dictionary. It grows to the farthest cell
    /// filled, once per map. Places left of or above the map fall in its first column or row.
    /// </summary>
    List<Entity>?[] cells = [];
    int columns, rows;

    /// <summary>Largest entity radius inserted: queries widen by it to catch big entities near the edge.</summary>
    public double MaxRadius;

    public void Rebuild(EntityStore entities)
    {
        Clear();
        foreach (var e in entities) Add(e);
    }

    /// <summary>Empties the grid; its cells keep their lists for the next fill.</summary>
    public void Clear()
    {
        foreach (var list in cells) list?.Clear();
        MaxRadius = 0;
    }

    /// <summary>Adds an entity: within a cell, queries meet entities in the order they were added.</summary>
    public void Add(Entity e)
    {
        var cx = Math.Max(0, (int)Math.Floor(e.X / Cell));
        var cy = Math.Max(0, (int)Math.Floor(e.Y / Cell));
        if (cx >= columns || cy >= rows) Grow(cx, cy);
        var list = cells[cx * rows + cy] ??= [];
        list.Add(e);
        if (e.Radius > MaxRadius) MaxRadius = e.Radius;
    }

    /// <summary>The cell an entity was added to, while it has not moved since.</summary>
    public int CellOf(Entity e) => Math.Max(0, (int)Math.Floor(e.X / Cell)) * rows + Math.Max(0, (int)Math.Floor(e.Y / Cell));

    /// <summary>Room up to cell (cx, cy) and a little beyond, the lists kept in their cells.</summary>
    void Grow(int cx, int cy)
    {
        var (c, r) = (Math.Max(columns, cx + 2), Math.Max(rows, cy + 2));
        var grown = new List<Entity>?[c * r];
        for (var x = 0; x < columns; x++)
        {
            for (var y = 0; y < rows; y++) grown[x * r + y] = cells[x * rows + y];
        }
        (cells, columns, rows) = (grown, c, r);
    }

    /// <summary>
    /// Every entity whose center may lie within `r` of (x, y), plus the largest radius, cell by
    /// cell (column after column) and in insertion order within a cell. A struct walked by
    /// foreach: no closure and no garbage, however many queries a step makes.
    /// </summary>
    public Query Near(double x, double y, double r) => new(this, x, y, r, 0, 0, null);

    /// <summary>
    /// Each cell's box, edges included ([min x, min y, max x, max y] of its entities as they stand,
    /// widened by their reach), and the sides found there (SideBit), worked out for the pass whose
    /// number its stamp holds, the first time a query of that pass comes to it. Kept per thread,
    /// like Movement's scratch, so that the battle state does not carry them.
    /// </summary>
    [ThreadStatic] static double[]? boxes;
    [ThreadStatic] static int[]? sides, stamps;
    [ThreadStatic] static int pass;

    /// <summary>A side's bit in the cells' masks; the sides past the 31st share the last bit.</summary>
    public static int SideBit(Side s) => s.Id is >= 0 and < 31 ? 1 << s.Id : 1 << 31;

    /// <summary>Every side's bit but `s`'s own (all of them for a side sharing the last bit).</summary>
    public static int Others(Side s) => s.Id is >= 0 and < 31 ? ~(1 << s.Id) : -1;

    /// <summary>
    /// The grid as its entities stand now, for a pass that changes no side and moves none of them
    /// (targeting, repairs), or tells Moved each one it moves (separation): its queries skip a cell
    /// when none of the entities in it could reach within `r` of the point asked, or when none is of
    /// the sides asked. Every other entity comes as Near brings it, in the same order: the pass finds
    /// exactly what it found with Near. Valid until the next Bound on the same thread; made again
    /// for each pass.
    /// </summary>
    public Bounded Bound()
    {
        var n = cells.Length;
        if (stamps is null || stamps.Length < n) (boxes, sides, stamps, pass) = (new double[n * 4], new int[n], new int[n], 0);
        // A new pass: every cell's box is stale until a query of it looks.
        if (++pass == int.MaxValue)
        {
            Array.Clear(stamps);
            pass = 1;
        }
        return new Bounded(this, pass);
    }

    /// <summary>How far an entity reaches from its middle: a long hull as far as its bow, or its beam where that is wider.</summary>
    static double Reach(Entity e) => e.Beam is > 0 and var beam ? Math.Max(e.Bow, beam) : e.Radius;

    /// <summary>Cell `i`'s box and sides, for the pass under way.</summary>
    static void Box(int i, List<Entity> list)
    {
        stamps![i] = pass;
        var mask = 0;
        double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
        for (var k = 0; k < list.Count; k++)
        {
            var e = list[k];
            var reach = Reach(e);
            x0 = Math.Min(x0, e.X - reach);
            y0 = Math.Min(y0, e.Y - reach);
            x1 = Math.Max(x1, e.X + reach);
            y1 = Math.Max(y1, e.Y + reach);
            mask |= SideBit(e.Side);
        }
        // A place or a radius that is not a number would compare as nowhere: such a cell is never left out.
        if (double.IsNaN(x0 + y0 + x1 + y1)) (x0, y0, x1, y1) = (double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity);
        sides![i] = mask;
        (boxes![i * 4], boxes[i * 4 + 1], boxes[i * 4 + 2], boxes[i * 4 + 3]) = (x0, y0, x1, y1);
    }

    public readonly struct Bounded
    {
        readonly SpatialGrid grid;
        readonly int pass;

        internal Bounded(SpatialGrid grid, int pass) => (this.grid, this.pass) = (grid, pass);

        /// <summary>As Near, less the cells with no entity of `sideMask`'s sides, or none within `r` of (x, y) by its center, radius or keel.</summary>
        public Query Near(double x, double y, double r, int sideMask) => new(grid, x, y, r, pass, sideMask, null);

        /// <summary>
        /// As Near around `e` as far as its bow, less the cells none of whose entities comes within
        /// their reach and e's of where e stands as the query reaches the cell, along either axis:
        /// e may be pushed on the way (separation). The pass moves entities: Moved keeps the boxes true.
        /// </summary>
        public Query Around(Entity e) => new(grid, e.X, e.Y, e.Bow, pass, -1, e);

        /// <summary>An entity of `cell` has moved: the cell's box, if already worked out in this pass, takes in where it now is.</summary>
        public void Moved(int cell, Entity e)
        {
            if (stamps![cell] != pass) return;
            var reach = Reach(e);
            var (x0, y0, x1, y1) = (e.X - reach, e.Y - reach, e.X + reach, e.Y + reach);
            // As in Box: a place that is not a number leaves the cell never left out.
            if (double.IsNaN(x0 + y0 + x1 + y1)) (x0, y0, x1, y1) = (double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity);
            var i = cell * 4;
            (boxes![i], boxes[i + 1], boxes[i + 2], boxes[i + 3]) = (Math.Min(boxes[i], x0), Math.Min(boxes[i + 1], y0), Math.Max(boxes[i + 2], x1), Math.Max(boxes[i + 3], y1));
        }
    }

    /// <summary>
    /// A cell's entities whose edge lies further than this beyond the reach asked are left out:
    /// a world unit, far more than the rounding of any distance on a map.
    /// </summary>
    const double Margin = 1;

    public struct Query
    {
        readonly List<Entity>?[] cells;
        readonly int columns, rows;
        readonly int x0, x1, y0, y1;
        /// <summary>Bound's pass, the area its cells must meet and the sides they must hold; pass 0 for every cell in reach.</summary>
        readonly int pass, mask;
        readonly double left, top, right, bottom;
        /// <summary>Around's entity, whose place as it stands sets the area instead.</summary>
        readonly Entity? around;
        int cx, cy, index;
        List<Entity>? list;

        internal Query(SpatialGrid grid, double x, double y, double r, int pass, int sideMask, Entity? around)
        {
            (cells, columns, rows) = (grid.cells, grid.columns, grid.rows);
            var reach = r + grid.MaxRadius;
            x0 = (int)Math.Floor((x - reach) / Cell);
            x1 = Math.Min(columns - 1, (int)Math.Floor((x + reach) / Cell));
            y0 = (int)Math.Floor((y - reach) / Cell);
            y1 = Math.Min(rows - 1, (int)Math.Floor((y + reach) / Cell));
            cx = Math.Max(0, x0);
            cy = Math.Max(0, y0) - 1;
            index = 0;
            list = null;
            Current = null!;
            (this.pass, mask, this.around) = (pass, sideMask, around);
            (left, top, right, bottom) = (x - r - Margin, y - r - Margin, x + r + Margin, y + r + Margin);
        }

        public Entity Current { get; private set; }

        /// <summary>The cell Current was added to.</summary>
        public readonly int CellIndex => cx * rows + cy;

        public readonly Query GetEnumerator() => this;

        public bool MoveNext()
        {
            while (true)
            {
                if (list is not null && index < list.Count)
                {
                    Current = list[index++];
                    return true;
                }
                if (!NextCell()) return false;
            }
        }

        bool NextCell()
        {
            while (true)
            {
                if (++cy > y1)
                {
                    cy = Math.Max(0, y0);
                    cx++;
                }
                // Past the last column, or no row of the map in reach.
                if (cx > x1 || cy > y1) return false;
                var i = cx * rows + cy;
                list = cells[i];
                if (list is not null && (pass == 0 || Meets(i, list)))
                {
                    index = 0;
                    return true;
                }
            }
        }

        /// <summary>Whether a cell of Bound's pass holds an entity of the sides asked whose box meets the area asked.</summary>
        readonly bool Meets(int i, List<Entity> cell)
        {
            if (stamps![i] != pass) Box(i, cell);
            if ((sides![i] & mask) == 0) return false;
            var (l, t, r, b) = (left, top, right, bottom);
            if (around is { } e)
            {
                // As far as it pushes or is pushed: its bow, or a long hull's beam where that is wider.
                var reach = Reach(e) + Margin;
                (l, t, r, b) = (e.X - reach, e.Y - reach, e.X + reach, e.Y + reach);
            }
            // Not a number on either side: never left out (every comparison would say no).
            return !(boxes![i * 4] > r || boxes[i * 4 + 2] < l || boxes[i * 4 + 1] > b || boxes[i * 4 + 3] < t);
        }
    }
}
