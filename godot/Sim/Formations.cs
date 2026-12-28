// Where each ship of a fleet ordered together stands (Movement.IssueMove, IssuePatrol): ranks by
// role rather than one square block. Not in the web version. The playable mock-up it was tried in
// first is noted in PLAN.md (Placement des flottes).
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>
/// A fleet's formation, as (forward, lateral) offsets from the point it is sent to, facing the way
/// it goes. Front to back: the heavies, the tank in the middle; the line ships with the support
/// ships in their gaps; the screen (corvettes, jammers); the artillery, well back and spread so
/// that one shell never hits two pieces; the carriers. Small craft keep to the wings, scouts lead.
/// Each hull keeps its own spacing, each row takes its ships from the side they already stand on,
/// and ships of a class then trade places when that shortens their trips.
/// </summary>
public static class Formations
{
    /// <summary>Between two hulls side by side.</summary>
    public const double Gap = 26;
    /// <summary>Between two rows, hull to hull.</summary>
    const double RowGap = 36;
    /// <summary>Between two artillery hulls: wider than one shell's burst can bridge.</summary>
    public const double GunGap = 2 * Combat.ShellBlast + 10;
    /// <summary>How far behind the front the artillery stands at least: with a reach of 950, it still fires 600 beyond.</summary>
    public const double GunDepth = 330;
    /// <summary>How far behind the front the carriers stand at least.</summary>
    const double CarrierDepth = 300;
    /// <summary>How far ahead of the front the scouts go.</summary>
    public const double ScoutLead = 240;
    /// <summary>Between a wing of small craft and the fleet's flank.</summary>
    const double WingGap = 70;
    /// <summary>A fleet sent closer than this to its middle keeps the way it faces rather than turning round (Movement.Formation).</summary>
    public const double ShortStep = 350;

    /// <summary>A ship's place in the order of battle, front to back; scouts lead, small craft keep to the wings.</summary>
    public enum Rank { Heavy, Line, Support, Screen, Artillery, Carrier, Scout, Craft }

    public static Rank RankOf(Entity s)
    {
        var def = Ships.Defs[s.Cls];
        if (s.Cls == ShipClass.Scout) return Rank.Scout;
        if (s.Cls is ShipClass.Corvette or ShipClass.Jammer) return Rank.Screen;
        if (s.Size == SizeClass.Small) return Rank.Craft;
        if (def.Repair is not null) return Rank.Support;
        if (def.AreaRange > 0) return Rank.Artillery;
        if (s.Cls is ShipClass.Carrier or ShipClass.Brood) return Rank.Carrier;
        return s.Size == SizeClass.Large || def.Prow > 0 ? Rank.Heavy : Rank.Line;
    }

    sealed class Member(Entity ship, double f0, double l0)
    {
        public readonly Entity Ship = ship;
        /// <summary>Where it stands now in the fleet's frame, from the fleet's middle.</summary>
        public readonly double F0 = f0, L0 = l0;
        public readonly Rank Rank = RankOf(ship);
        public double R => Ship.Radius;
        /// <summary>The tank first, then the toughest.</summary>
        public double Key => (Ships.Defs[Ship.Cls].Ability == AbilityId.Taunt ? 1e9 : 0) + Ship.MaxHull + Ship.MaxShield;
    }

    sealed class Slot(Member m, double f, double l)
    {
        public Member M = m;
        public double F = f, L = l;
    }

    /// <summary>
    /// The places of `ships`, standing at `from` (where their orders leave them, with Shift), sent
    /// to (x, y) heading (dirX, dirY): one (ship, forward, lateral) each, every ship once.
    /// </summary>
    public static List<(Entity Ship, double Forward, double Lateral)> Place(IReadOnlyList<Entity> ships, IReadOnlyList<Point> from, double x, double y, double dirX, double dirY)
    {
        if (ships.Count == 0) return [];
        var cx = from.Average(p => p.X);
        var cy = from.Average(p => p.Y);
        var members = new List<Member>(ships.Count);
        for (var i = 0; i < ships.Count; i++)
        {
            var (rx, ry) = (from[i].X - cx, from[i].Y - cy);
            members.Add(new Member(ships[i], rx * dirX + ry * dirY, -rx * dirY + ry * dirX));
        }
        var slots = Line(members);
        // Centred on the point it is sent to.
        var shift = -(slots.Min(p => p.F - p.M.R) + slots.Max(p => p.F + p.M.R)) / 2;
        foreach (var p in slots) p.F += shift;
        var (tf, tl) = ((x - cx) * dirX + (y - cy) * dirY, -(x - cx) * dirY + (y - cy) * dirX);
        Untangle(slots, tf, tl);
        return slots.Select(p => (p.M.Ship, p.F, p.L)).ToList();
    }

    /// <summary>
    /// How far down its class's list of places, front to back, a ship looks for one to trade:
    /// past it, a trade shortened trips in 5 % of the trades for 1 000 frigates, 0.6 % past 128;
    /// without a limit, one order to them took 35 to 90 ms. Classes of 65 ships or less lose nothing.
    /// </summary>
    public const int Reach = 64;

    /// <summary>
    /// Two ships of a class trade places whenever that shortens their trips, as the sum of their
    /// squares; (tf, tl) is the point the fleet is sent to, in the frame its ships stand in. Class
    /// by class, places at most Reach apart: all pairs of the fleet took 55 ms for 1 000 ships.
    /// </summary>
    static void Untangle(List<Slot> slots, double tf, double tl)
    {
        double Trip(Member m, Slot p) => Sq(tf + p.F - m.F0) + Sq(tl + p.L - m.L0);
        foreach (var cls in slots.GroupBy(p => p.M.Ship.Cls))
        {
            var same = cls.ToList();
            for (var pass = 0; pass < 8; pass++)
            {
                var changed = false;
                for (var i = 0; i < same.Count; i++)
                {
                    for (var j = i + 1; j < Math.Min(same.Count, i + 1 + Reach); j++)
                    {
                        var (a, b) = (same[i], same[j]);
                        if (Trip(a.M, b) + Trip(b.M, a) >= Trip(a.M, a) + Trip(b.M, b) - 1e-6) continue;
                        (a.M, b.M) = (b.M, a.M);
                        changed = true;
                    }
                }
                if (!changed) break;
            }
        }
    }

    /// <summary>The line: rows by rank, the front row at forward 0, the others behind it.</summary>
    static List<Slot> Line(List<Member> all)
    {
        List<Member> Of(Rank r) => all.Where(m => m.Rank == r).ToList();
        var heavy = Of(Rank.Heavy).OrderByDescending(m => m.Key).ToList();
        var line = ByFront(Of(Rank.Line));
        var support = Lateral(Of(Rank.Support));
        var screen = ByFront(Of(Rank.Screen));
        var guns = ByFront(Of(Rank.Artillery));
        var carriers = Lateral(Of(Rank.Carrier));
        var scouts = Lateral(Of(Rank.Scout));
        var craft = Of(Rank.Craft);
        var body = all.Where(m => m.Rank is not (Rank.Scout or Rank.Craft)).ToList();
        // A front wider than deep, growing with the fleet.
        var width = Math.Clamp(1.9 * Math.Sqrt(body.Sum(m => Sq(2 * m.R + Gap))), 420, 1600);
        if (body.Count > 0) width = Math.Max(width, body.Max(m => 2 * m.R));

        var out_ = new List<Slot>(all.Count);
        double? edge = null;
        double RowF(List<Member> row, double gap) => edge is { } e ? e - gap - MaxR(row) : 0;
        void Put(List<Member> row, IReadOnlyList<double> lateral, double f)
        {
            for (var i = 0; i < row.Count; i++) out_.Add(new Slot(row[i], f, lateral[i]));
            edge = f - MaxR(row);
        }

        foreach (var row in SplitRows(heavy, width, Gap))
        {
            var o = CentreToughest(row);
            Put(o, PackRow(o, Gap), RowF(o, RowGap));
        }
        var lineRows = SplitRows(line, width, Gap).Select(Lateral).ToList();
        if (lineRows.Count == 0 && support.Count > 0) lineRows.Add([]);
        var supportRows = lineRows.Select(_ => new List<Member>()).ToList();
        for (var i = 0; i < support.Count; i++) supportRows[i % lineRows.Count].Add(support[i]);
        for (var k = 0; k < lineRows.Count; k++)
        {
            var o = Interleave(lineRows[k], supportRows[k]);
            Put(o, PackRow(o, Gap), RowF(o, RowGap));
        }

        // The screen and the artillery spread over the front as it stands, a quarter wider.
        var shielded = out_.Count > 0;
        var front = 2 * out_.Select(p => Math.Abs(p.L) + p.M.R).DefaultIfEmpty(0).Max();
        var spread = shielded ? Math.Max(front * 1.25, 300) : width;
        foreach (var row in SplitRows(screen, spread, Gap))
        {
            var o = Lateral(row);
            Put(o, SpreadRow(o, spread, Gap), RowF(o, RowGap + 14));
        }
        if (guns.Count > 0)
        {
            var r = MaxR(guns);
            var per = guns.Count;
            while (per > 1 && RowWidth(guns.Take(per), GunGap) > spread) per--;
            var rows = guns.Chunk(per).Select(c => Lateral(c.ToList())).ToList();
            var first = SpreadRow(rows[0], spread, GunGap);
            var step = first.Count > 1 ? first[1] - first[0] : 2 * r + GunGap;
            // In quincunx: each piece behind a gap of the row ahead, and never under the same
            // shell as a piece there, diagonals included.
            var sameParity = rows.Count > 1 && rows.All(o => (o.Count - rows[0].Count) % 2 == 0);
            var depth = Math.Max(2 * r + 60, Math.Sqrt(Math.Max(0, Sq(2 * r + GunGap) - Sq(step / 2))));
            var f = RowF(rows[0], 70);
            if (shielded) f = Math.Min(f, -GunDepth);
            for (var k = 0; k < rows.Count; k++)
            {
                var o = rows[k];
                var off = sameParity ? (k % 2 == 1 ? 1 : -1) * step / 4 : 0;
                Put(o, o.Select((_, i) => (i - (o.Count - 1) / 2.0) * step + off).ToList(), f - k * depth);
            }
        }
        if (carriers.Count > 0)
        {
            var f = RowF(carriers, 60);
            if (shielded) f = Math.Min(f, -CarrierDepth);
            Put(carriers, PackRow(carriers, 50), f);
        }

        var flank = out_.Select(p => Math.Abs(p.L) + p.M.R).DefaultIfEmpty(0).Max();
        var core = out_.Where(p => p.M.Rank is Rank.Heavy or Rank.Line or Rank.Support).ToList();
        var wingF = core.Count > 0 ? core.Average(p => p.F) : out_.Count > 0 ? out_.Average(p => p.F) : 0;
        var hasBody = out_.Count > 0;
        if (scouts.Count > 0)
        {
            var ls = SpreadRow(scouts, Math.Max(width, 300), 60);
            for (var i = 0; i < scouts.Count; i++) out_.Add(new Slot(scouts[i], hasBody ? ScoutLead : 0, ls[i]));
        }
        if (craft.Count > 0 && !hasBody && scouts.Count == 0)
        {
            foreach (var row in SplitRows(ByFront(craft), 520, 14))
            {
                var o = Lateral(row);
                Put(o, PackRow(o, 14), RowF(o, 26));
            }
        }
        else if (craft.Count > 0)
        {
            // Each wing takes the craft on its side, squadrons together.
            var c = Lateral(craft);
            var half = (c.Count + 1) / 2;
            Wing(c.Take(half).ToList(), -1);
            Wing(c.Skip(half).ToList(), 1);
        }
        return out_;

        void Wing(List<Member> list, int side)
        {
            if (list.Count == 0) return;
            var o = list.OrderBy(m => m.Ship.Cls).ThenByDescending(m => m.F0).ToList();
            var cols = o.Count > 4 ? 3 : 2;
            var sp = 2 * MaxR(o) + 14;
            var rows = (o.Count + cols - 1) / cols;
            var centre = side * (flank + WingGap + (cols - 1) * sp / 2 + MaxR(o));
            for (var i = 0; i < o.Count; i++)
            {
                var (r, col) = (i / cols, i % cols);
                out_.Add(new Slot(o[i], wingF + ((rows - 1) / 2.0 - r) * sp, centre + (col - (cols - 1) / 2.0) * sp));
            }
        }
    }

    static double Sq(double v) => v * v;
    static double MaxR(IEnumerable<Member> row) => row.Select(m => m.R).DefaultIfEmpty(0).Max();
    static double RowWidth(IEnumerable<Member> row, double gap)
    {
        double sum = 0;
        var n = 0;
        foreach (var m in row) { sum += 2 * m.R; n++; }
        return sum + gap * Math.Max(0, n - 1);
    }
    static List<Member> Lateral(List<Member> row) => row.OrderBy(m => m.L0).ToList();
    static List<Member> ByFront(List<Member> row) => row.OrderByDescending(m => m.F0).ToList();

    /// <summary>Rows in the order given, each as wide as `width` allows, one ship at least.</summary>
    static List<List<Member>> SplitRows(List<Member> list, double width, double gap)
    {
        var rows = new List<List<Member>>();
        var cur = new List<Member>();
        double used = 0;
        foreach (var m in list)
        {
            if (cur.Count > 0 && used + gap + 2 * m.R > width)
            {
                rows.Add(cur);
                cur = [];
                used = 0;
            }
            used += (cur.Count > 0 ? gap : 0) + 2 * m.R;
            cur.Add(m);
        }
        if (cur.Count > 0) rows.Add(cur);
        return rows;
    }

    /// <summary>Lateral places of a row, hull beside hull `gap` apart, centred.</summary>
    static List<double> PackRow(List<Member> row, double gap)
    {
        var xs = new List<double>(row.Count);
        double x = 0;
        for (var i = 0; i < row.Count; i++)
        {
            if (i > 0) x += row[i - 1].R + gap + row[i].R;
            xs.Add(x);
        }
        var mid = xs.Count > 0 ? (xs[0] + xs[^1]) / 2 : 0;
        return xs.Select(v => v - mid).ToList();
    }

    /// <summary>Lateral places of a row evenly over `width`, but never closer than `gap` between hulls.</summary>
    static List<double> SpreadRow(List<Member> row, double width, double gap)
    {
        var n = row.Count;
        if (n < 2 || RowWidth(row, gap) >= width) return PackRow(row, gap);
        var span = width - row[0].R - row[^1].R;
        var step = span / (n - 1);
        for (var i = 1; i < n; i++) if (step - row[i - 1].R - row[i].R < gap) return PackRow(row, gap);
        return row.Select((_, i) => -span / 2 + i * step).ToList();
    }

    /// <summary>The toughest in the middle, the others on the side they already stand on.</summary>
    static List<Member> CentreToughest(List<Member> row)
    {
        if (row.Count < 3) return Lateral(row);
        var t = row[0];
        foreach (var m in row) if (m.Key > t.Key) t = m;
        var rest = Lateral(row.Where(m => m != t).ToList());
        rest.Insert(rest.Count / 2, t);
        return rest;
    }

    /// <summary>`b` spread evenly through `a`.</summary>
    static List<Member> Interleave(List<Member> a, List<Member> b)
    {
        if (b.Count == 0) return a;
        if (a.Count == 0) return b;
        var out_ = new List<Member>(a.Count + b.Count);
        var bi = 0;
        for (var i = 0; i <= a.Count; i++)
        {
            while (bi < b.Count && (int)Math.Floor((bi + 0.5) * a.Count / b.Count + 0.5) == i) out_.Add(b[bi++]);
            if (i < a.Count) out_.Add(a[i]);
        }
        while (bi < b.Count) out_.Add(b[bi++]);
        return out_;
    }
}
