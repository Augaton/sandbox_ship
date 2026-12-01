// The reserve on the battlefield: the jumps under way, marked for all (the ship's outline, a
// tunnel of light along its course, its hologram flickering into being), the ghost of a ship
// being called in, and its coming out of hyperspace: racing in from behind its point,
// stretched, braking hard, streaks of light left behind it, a flash and a shockwave. A capital
// comes another way: space goes dark at its point, light falling into it, until it implodes
// and a rift tears open in its side's colour; the ship slides out of it white-hot, a little
// past its point and back, a flash and two shockwaves break out, sparks fly, and the rift
// snaps shut behind it. Its values were tuned in the workshop page "Entrée des capitaux".
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>How long a ship takes to come in from hyperspace to its point; a capital, out of its rift.</summary>
    const double JumpArrivalMs = 520, CapitalEmergeMs = 5400;
    static readonly Color HyperLight = Palette.Hex(0x9fd4ff), HyperWhite = Palette.Hex(0xe8f6ff);

    /// <summary>
    /// The dark at a capital's point: its reach in radii, how dark, the seconds a streak of light
    /// takes to fall in, the seconds of the implosion before the ship is out, and how long the
    /// dark takes to lift after.
    /// </summary>
    const double WellReach = 2.2, WellDark = 0.95, WellFall = 1.6 / 1.5, WellImplode = 0.35, WellLiftMs = 1200;
    const int WellStreaks = 105;
    /// <summary>
    /// The rift: the share of the jump gone when it shows, its half length in radii, its half
    /// width in beams before the ship and once open, how its rim crackles; after the ship is out,
    /// how long it takes to open, when it closes, how long it takes to shut and its snap to fade.
    /// </summary>
    const double RiftShows = 0.95, RiftLength = 1.7, RiftNarrow = 0.32, RiftOpen = 2.25, RiftCrackle = 2.1;
    const double RiftOpenMs = 350, RiftClosesMs = 4500, RiftShutMs = 300, RiftSnapMs = 500;
    const int RiftSparks = 69, RiftSteps = 26;
    static readonly Color RiftInside = Palette.Hex(0x0d0820), WellShade = Palette.Hex(0x020206);
    /// <summary>The ship out of its rift: from how many radii behind its point, how white-hot at first, cool by what share of its way out.</summary>
    const double EmergeFrom = 0.6, HullHeat = 0.7, HullCools = 0.45;
    /// <summary>
    /// The strike once the ship is out: when; the flash's reach in radii, brightness and length;
    /// the shockwave's reach past the hull; the flare across the hull, its reach in radii and length.
    /// </summary>
    const double StrikeMs = 350, FlashReach = 2.2, FlashAlpha = 0.6, FlashMs = 500, StrikeReach = 260, FlareReach = 2.5, FlareMs = 500;
    const int StrikeSparks = 40;

    /// <summary>A capital's rift once its ship is out: the ship, the jump it was (its crackle), where, which way, how big, its side's colour, when the ship came out, whether its strike has come.</summary>
    sealed record Rift(int Ship, ShipClass Cls, Side Side, int Seed, double X, double Y, double Angle, double Half, double Girth, Color Rim, double Out)
    {
        public bool Struck { get; set; }
    }
    readonly List<Rift> rifts = [];
    /// <summary>The capitals' jumps seen at the last frame, for their rift to go on where the ship comes out; and those whose thunder was heard.</summary>
    readonly List<Jump> riftsGathering = [];
    readonly HashSet<int> riftsHeard = [];
    /// <summary>A hull's silhouette in white, for its heat: made the first time it is wanted.</summary>
    readonly Dictionary<string, Texture2D> silhouettes = [];
    /// <summary>A rift's rim, both sides and back to the start, drawn again each frame.</summary>
    readonly Vector2[] riftRim = new Vector2[2 * (RiftSteps + 1) + 1];

    static double GirthOf(ShipDef def) => def.Beam > 0 ? def.Beam : def.Radius;

    /// <summary>Overshooting its end a little, then settling back on it.</summary>
    static double EaseOutBack(double k)
    {
        const double C1 = 1.70158, C3 = C1 + 1;
        return 1 + C3 * Math.Pow(k - 1, 3) + C1 * Math.Pow(k - 1, 2);
    }

    /// <summary>
    /// How a ship just out of hyperspace shows: still racing in from behind its point, stretched
    /// along its course, fading in; null once there (its arrival is then forgotten).
    /// </summary>
    (Vector2 Offset, float Stretch, float Alpha)? Arriving(Entity ship)
    {
        if (!arrivals.TryGetValue(ship.Id, out var came)) return null;
        var capital = Reserves.Capital(ship.Cls);
        var k = (Now - came) / (capital ? CapitalEmergeMs : JumpArrivalMs);
        if (k >= 1)
        {
            arrivals.Remove(ship.Id);
            return null;
        }
        if (capital)
        {
            // Out of its rift, forward, a little past its point and back; fading in, no stretch.
            var behind = (1 - EaseOutBack(Math.Max(0, k))) * Ships.Defs[ship.Cls].Radius * EmergeFrom;
            return (new Vector2((float)(-Math.Cos(ship.Angle) * behind), (float)(-Math.Sin(ship.Angle) * behind)), 1, (float)Math.Min(1, 1.6 * Math.Max(0, k)));
        }
        // Fast, then braking hard: most of the way in the first moments.
        var ease = 1 - Math.Pow(1 - Math.Max(0, k), 4);
        var back = (1 - ease) * (ship.Size == SizeClass.Small ? 300 : 700);
        var offset = new Vector2((float)(-Math.Cos(ship.Angle) * back), (float)(-Math.Sin(ship.Angle) * back));
        return (offset, (float)(1 + 2.5 * (1 - ease)), (float)Math.Min(1, 0.3 + 1.5 * k));
    }

    /// <summary>A ship of the reserve out of hyperspace: its race in, streaks of light, a flash, a large hull's shockwave; a capital out of its rift.</summary>
    void Hyperspace(Entity e)
    {
        arrivals[e.Id] = Now;
        if (Reserves.Capital(e.Cls))
        {
            OutOfRift(e);
            return;
        }
        // Small craft come by squadrons and often: a lighter flash, no shockwave, a softer sound.
        var small = e.Size == SizeClass.Small;
        var (x, y, z) = (e.X, e.Y, Zoom);
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        var girth = e.Girth;
        // Streaks of light left along its course, drawing in after it and fading.
        var length = small ? 400 : 1000;
        Add(fxList, 650, (g, k) =>
        {
            var a = (float)(1 - k);
            for (var i = -2; i <= 2; i++)
            {
                var off = i * girth * 0.4;
                var (px, py) = (-s * off, c * off);
                var l = length * (1 - EaseOutCubic(k)) * (1 - Math.Abs(i) * 0.18);
                var width = Math.Max(1.5 / z, girth * (i == 0 ? 0.16 : 0.07)) * (0.4 + 0.6 * a);
                Draw.Line(g, x + px - c * (girth + l), y + py - s * (girth + l), x + px - c * girth * 0.4, y + py - s * girth * 0.4, (i == 0 ? HyperWhite : HyperLight) with { A = 0.75f * a }, width);
            }
        });
        // The flash where it breaks out, and the shockwave that throws the craft aside.
        Add(fxList, 260, (g, k) => Draw.Disc(g, x, y, girth * (1.2 + 1.5 * k), HyperWhite with { A = 0.55f * (float)(1 - k) }, z));
        if (!small)
        {
            Boom(x, y, girth * 2.6 / 64, 1.7, 700, 0.8f);
            if (e.Size == SizeClass.Large) Ripple(x, y, girth + Reserves.ShockReach, HyperLight);
        }
        var mine = e.Side == Opts.Player;
        var heard = mine || OnScreen(x, y);
        if (heard) Sfx.Play(Sound.Warp, 0, small ? 0.35 : 0.8);
    }

    /// <summary>A capital out of its jump: the rift its jump tore goes on where it was, the ship sliding out of it; its strike comes a moment later.</summary>
    void OutOfRift(Entity e)
    {
        var def = Ships.Defs[e.Cls];
        var (x, y) = (e.X, e.Y);
        // The rift of its jump, crackle for crackle; one not seen gathering takes the ship's own place.
        var jump = riftsGathering.Where(j => j.Side == e.Side && j.Cls == e.Cls).MinBy(j => Math.Abs(j.X - x) + Math.Abs(j.Y - y));
        var (seed, rx, ry, angle) = jump is not null && Math.Abs(jump.X - x) + Math.Abs(jump.Y - y) < 120 ? (jump.Id, jump.X, jump.Y, jump.Angle) : (e.Id, x, y, e.Angle);
        rifts.Add(new Rift(e.Id, e.Cls, e.Side, seed, rx, ry, angle, def.Radius, GirthOf(def), Palette.Of(World, e.Side), Now));
    }

    /// <summary>Each frame: the strikes that are due, and the rifts done with forgotten.</summary>
    void TickRifts()
    {
        var now = Now;
        for (var i = 0; i < rifts.Count; i++)
        {
            var r = rifts[i];
            var since = now - r.Out;
            if (!r.Struck && since >= StrikeMs) Strike(r);
            if (since > Math.Max(CapitalEmergeMs, RiftClosesMs + RiftShutMs + RiftSnapMs)) rifts.RemoveAt(i--);
        }
    }

    /// <summary>
    /// The capital is out: a flash, a flare of light across its hull, two shockwaves (the second
    /// in its side's colour), sparks thrown off it, the screen shaking and dying down, the
    /// explosion and the horn.
    /// </summary>
    void Strike(Rift r)
    {
        r.Struck = true;
        var (x, y) = (r.X, r.Y);
        var cloud = Assets.Frame("ph-cloud");
        Add(fxList, FlashMs, (g, k) => Draw.Sprite(g, cloud, x, y, 0, r.Half * FlashReach * 2 / 96, HyperWhite with { A = (float)(FlashAlpha * (1 - k)) }));
        var (hx, hy, nx, ny) = (Math.Cos(r.Angle), Math.Sin(r.Angle), -Math.Sin(r.Angle), Math.Cos(r.Angle));
        Add(fxList, FlareMs, (g, k) =>
        {
            var a = (float)((1 - k) * (1 - k));
            var len = r.Half * FlareReach * (0.5 + 0.5 * EaseOutCubic(k));
            Draw.Line(g, x - nx * len, y - ny * len, x + nx * len, y + ny * len, HyperLight with { A = 0.45f * a }, r.Girth * 0.12 * (1 - 0.5 * k));
            Draw.Line(g, x - nx * len * 0.8, y - ny * len * 0.8, x + nx * len * 0.8, y + ny * len * 0.8, HyperWhite with { A = 0.95f * a }, Math.Max(1.5 / Zoom, r.Girth * 0.03));
        });
        Ripple(x, y, r.Girth + StrikeReach, HyperLight);
        Ripple(x, y, (r.Girth + StrikeReach) * 1.7, r.Rim);
        // Sparks off the hull, each its own way and life, slowing as they go.
        var keel = r.Half - r.Girth * 0.5;
        Add(fxList, 1200, (g, k) =>
        {
            var t = k * 1.2;
            var z = Zoom;
            for (var i = 0; i < StrikeSparks; i++)
            {
                var life = 0.5 + 0.7 * Hash(r.Seed, i, 81);
                if (t >= life) continue;
                var u = Hash(r.Seed, i, 82) * 2 - 1;
                var v = Hash(r.Seed, i, 83) < 0.5 ? -1 : 1;
                var (x0, y0) = (x + hx * u * keel + nx * v * r.Girth * 0.7, y + hy * u * keel + ny * v * r.Girth * 0.7);
                var (dx, dy) = (nx * v + hx * u * 0.8 + (Hash(r.Seed, i, 84) - 0.5) * 0.6, ny * v + hy * u * 0.8 + (Hash(r.Seed, i, 85) - 0.5) * 0.6);
                var dl = Math.Max(1e-6, Math.Sqrt(dx * dx + dy * dy));
                (dx, dy) = (dx / dl, dy / dl);
                var speed = 350 + 950 * Hash(r.Seed, i, 86);
                var d = speed * t * (1 - t / (2 * life));
                var tail = Math.Max(4 / z, speed * (1 - t / life) * 0.045);
                var f = t / life;
                Draw.Line(g, x0 + dx * d, y0 + dy * d, x0 + dx * (d - tail), y0 + dy * (d - tail), (f < 0.35 ? HyperWhite : HyperLight) with { A = (float)((1 - f) * 0.95) }, Math.Max(1.2 / z, r.Girth * 0.02 * (1 - f)));
            }
        });
        var mine = r.Side == Opts.Player;
        Shake(1200, 0.008 * (r.Cls == ShipClass.Titan ? 4.0 / 7 : 1), fades: true);
        if (mine || OnScreen(x, y))
        {
            Sfx.Play(Sound.BigExplosion, 0, 0.7, 0.45);
            Sfx.Play(Sound.Horn, 0, 1);
        }
        var name = Ships.Defs[r.Cls].Name;
        if (mine) Hud.Toast($"{name} en service");
        else if (World.Entities.Get(r.Ship) is { } e && CanSee(e)) Hud.Toast($"Un {name} ennemi sort d'une faille");
    }

    /// <summary>A number in [0, 1) from a few integers: the same every frame for the same ones.</summary>
    static double Hash(int a, int b, int c = 0)
    {
        unchecked
        {
            var h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u ^ (uint)c * 0xC2B2AE3Du;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            return (h & 0xFFFFFF) / (double)0x1000000;
        }
    }

    /// <summary>
    /// The dark gathering at a capital's point, `p` of its jump gone, `t` seconds from the ship's
    /// coming out (negative before): the stars going out under it, streaks of light falling into
    /// it, the implosion at the last; once the ship is out, the dark lifting.
    /// </summary>
    void DrawWell(CanvasItem g, int seed, double x, double y, double half, double girth, double p, double t)
    {
        var lift = t < 0 ? 1 : 1 - Math.Clamp(t * 1000 / WellLiftMs, 0, 1);
        if (lift <= 0) return;
        var z = Zoom;
        var reach = half * WellReach;
        var cloud = Assets.Frame("ph-cloud");
        Draw.Sprite(g, cloud, x, y, 0, reach * 2 / 96, WellShade with { A = (float)Math.Min(1, WellDark * Math.Min(1, p * 1.4) * lift * 1.2) });
        if (t >= 0) return;
        var shown = Math.Min(1, p * 1.5);
        var now = Now / 1000;
        for (var i = 0; i < WellStreaks; i++)
        {
            // Slow at the edge, faster as it falls in.
            var turn = Hash(seed, i, 71) * Math.Tau;
            var cycle = now / WellFall + Hash(seed, i, 72);
            var f = cycle - Math.Floor(cycle);
            var f2 = Math.Max(0, f - 0.07);
            var (r1, r2) = (reach * (1 - f * f), reach * (1 - f2 * f2));
            var (c, s) = (Math.Cos(turn), Math.Sin(turn));
            Draw.Line(g, x + c * r2, y + s * r2, x + c * r1, y + s * r1, HyperLight with { A = (float)(shown * (0.15 + 0.75 * f)) }, Math.Max(1.2 / z, half * 0.008 * (0.5 + f)));
        }
        var implode = Math.Clamp(1 + t / WellImplode, 0, 1);
        if (implode <= 0) return;
        Draw.Sprite(g, cloud, x, y, 0, girth * (0.3 + 1.4 * implode) * 2 / 96, HyperWhite with { A = (float)(0.9 * implode) });
        Draw.Disc(g, x, y, girth * 0.12 * implode, HyperWhite with { A = (float)implode }, z);
    }

    /// <summary>
    /// A rift at (x, y) along `angle`: a slit in space `length` long and `width` open (both halves),
    /// dark inside, its rim crackling in `rim` and throwing sparks.
    /// </summary>
    void DrawRift(CanvasItem g, int seed, double x, double y, double angle, double girth, double length, double width, Color rim)
    {
        var z = Zoom;
        var now = Now / 1000;
        var (c, s) = (Math.Cos(angle), Math.Sin(angle));
        var tick = (int)Math.Floor(now * 18);
        Draw.Sprite(g, Assets.Frame("ph-cloud"), x, y, 0, length * 0.9 * 2 / 96, rim with { A = (float)(0.16 * Math.Min(1, width / girth + 0.25)) });
        // Its rim, one side then back along the other, a little ragged.
        var ragged = RiftCrackle * girth * 0.14 * Math.Min(1, width / (girth * 0.1) + 0.3);
        Vector2 RimPoint(int i, int side)
        {
            var u = i / (double)RiftSteps * 2 - 1;
            var jag = i == 0 || i == RiftSteps ? 0 : (Hash(seed + side, i, tick) - 0.5) * ragged;
            var v = side * (width * Math.Pow(1 - u * u, 0.75) + jag);
            return new Vector2((float)(x + c * u * length - s * v), (float)(y + s * u * length + c * v));
        }
        for (var i = 0; i <= RiftSteps; i++)
        {
            riftRim[i] = RimPoint(i, 1);
            riftRim[2 * RiftSteps + 1 - i] = RimPoint(i, -1);
        }
        riftRim[^1] = riftRim[0];
        // Dark inside: a strip of quads from one side to the other.
        for (var i = 0; i < RiftSteps; i++)
        {
            var (a, b) = (riftRim[i], riftRim[i + 1]);
            var (d, e) = (riftRim[2 * RiftSteps + 1 - i], riftRim[2 * RiftSteps - i]);
            Draw.Triangle(g, a, b, e, RiftInside with { A = 0.95f });
            Draw.Triangle(g, a, e, d, RiftInside with { A = 0.95f });
        }
        Draw.Flush(g);
        g.DrawPolyline(riftRim, rim with { A = 0.12f }, (float)Math.Max(girth * 0.2, 10 / z));
        g.DrawPolyline(riftRim, rim with { A = 0.45f }, (float)(girth * 0.06));
        g.DrawPolyline(riftRim, HyperWhite with { A = 0.95f }, (float)(2.2 / z), true);
        if (width <= girth * 0.04) return;
        // Sparks off the rim, each a short while, then elsewhere.
        for (var i = 0; i < RiftSparks; i++)
        {
            var cycle = now / 0.45 + Hash(seed, i, 61);
            var n = (int)Math.Floor(cycle);
            var f = cycle - n;
            var u = Hash(i, n, 62) * 1.8 - 0.9;
            var side = Hash(i, n, 63) < 0.5 ? -1 : 1;
            var w = width * Math.Pow(1 - u * u, 0.75);
            var (bx, by) = (x + c * u * length - s * side * w, y + s * u * length + c * side * w);
            var skew = (Hash(i, n, 64) - 0.5) * 1.2;
            var (dx, dy) = (-s * side + c * skew, c * side + s * skew);
            var d = f * girth * (0.5 + 1.4 * Hash(i, n, 65));
            var l = girth * 0.18 * (1 - f);
            Draw.Line(g, bx + dx * d, by + dy * d, bx + dx * (d + l), by + dy * (d + l), (f < 0.3 ? HyperWhite : rim) with { A = (float)((1 - f) * 0.9) }, Math.Max(1.5 / z, girth * 0.025));
        }
    }

    /// <summary>
    /// Under the ships: the capitals' points going dark and their rifts tearing open at the last
    /// of their jump; then the rifts of those already out, opening wide as the ship slides out,
    /// closing, snapping shut, and the dark lifting.
    /// </summary>
    void DrawRifts(CanvasItem g)
    {
        riftsGathering.Clear();
        if (World.Jumps.Count == 0 && rifts.Count == 0) return;
        var rect = ViewRect().Grow(1200);
        var now = Now;
        foreach (var j in World.Jumps)
        {
            if (!Reserves.Capital(j.Cls)) continue;
            riftsGathering.Add(j);
            if (riftsHeard.Add(j.Id) && (j.Side == Opts.Player || OnScreen(j.X, j.Y))) Sfx.Play(Sound.BigExplosion, 0, 0.45, 0.35);
            if (!rect.HasPoint(new Vector2((float)j.X, (float)j.Y))) continue;
            var def = Ships.Defs[j.Cls];
            var girth = GirthOf(def);
            var p = Math.Clamp(1 - j.Left / j.Total, 0, 1);
            DrawWell(g, j.Id, j.X, j.Y, def.Radius, girth, p, -j.Left);
            if (p < RiftShows) continue;
            var q = (p - RiftShows) / (1 - RiftShows);
            var (c, s) = (Math.Cos(j.Angle), Math.Sin(j.Angle));
            DrawRift(g, j.Id, j.X - c * def.Radius * 0.2, j.Y - s * def.Radius * 0.2, j.Angle, girth, def.Radius * RiftLength * (0.55 + 0.45 * q),
                RiftNarrow * girth * q * (0.85 + 0.15 * Math.Sin(now / 1000 * 31)), Palette.Of(World, j.Side));
        }
        foreach (var r in rifts)
        {
            if (!rect.HasPoint(new Vector2((float)r.X, (float)r.Y))) continue;
            var since = now - r.Out;
            DrawWell(g, r.Seed, r.X, r.Y, r.Half, r.Girth, 1, since / 1000);
            var (c, s) = (Math.Cos(r.Angle), Math.Sin(r.Angle));
            var (x, y, length) = (r.X - c * r.Half * 0.2, r.Y - s * r.Half * 0.2, r.Half * RiftLength);
            var shut = (since - RiftClosesMs) / RiftShutMs;
            if (shut < 1)
            {
                var open = r.Girth * (RiftNarrow + (RiftOpen - RiftNarrow) * EaseOutCubic(Math.Clamp(since / RiftOpenMs, 0, 1)));
                DrawRift(g, r.Seed, x, y, r.Angle, r.Girth, length, shut > 0 ? open * (1 - EaseInCubic(shut)) : open, r.Rim);
                continue;
            }
            // Shut: a line of light along where it was, fading.
            var k = (since - RiftClosesMs - RiftShutMs) / RiftSnapMs;
            if (k >= 1) continue;
            var a = (float)((1 - k) * (1 - k));
            var l = length * (1 + 0.3 * k);
            Draw.Sprite(g, Assets.Frame("ph-cloud"), x, y, 0, length * 0.8 * (1 + k) * 2 / 96, r.Rim with { A = 0.35f * a });
            Draw.Line(g, x - c * l, y - s * l, x + c * l, y + s * l, HyperWhite with { A = 0.95f * a }, Math.Max(1.5 / Zoom, r.Girth * 0.1 * (1 - k)));
        }
    }

    /// <summary>A hull's silhouette, every pixel white with the hull's own alpha.</summary>
    Texture2D Silhouette(string key)
    {
        if (silhouettes.TryGetValue(key, out var made)) return made;
        var image = Assets.Frame(key).GetImage();
        if (image.IsCompressed()) image.Decompress();
        image.Convert(Image.Format.Rgba8);
        var data = image.GetData();
        for (var i = 0; i < data.Length; i += 4) data[i] = data[i + 1] = data[i + 2] = 255;
        made = ImageTexture.CreateFromImage(Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, data));
        silhouettes[key] = made;
        return made;
    }

    /// <summary>Over the ships: a capital just out of its rift, white-hot, cooling as it slides out.</summary>
    void DrawHeat(CanvasItem g)
    {
        var now = Now;
        foreach (var r in rifts)
        {
            var heat = HullHeat * Math.Clamp(1 - (now - r.Out) / CapitalEmergeMs / HullCools, 0, 1);
            if (heat <= 0.003 || World.Entities.Get(r.Ship) is not { } e || !CanSee(e) || Arriving(e) is not { } arriving) continue;
            var layer = Assets.ShipLook(Worlds.RaceOf(World, e.Side), e.Cls).Layers[0];
            Draw.Sprite(g, Silhouette(layer.Key), e.X + arriving.Offset.X, e.Y + arriving.Offset.Y, e.Angle + Facing, LayerScale(e, layer.Key, layer.Size),
                new Color(1, 1, 1, (float)(heat * arriving.Alpha)));
        }
    }

    /// <summary>
    /// The jumps under way, whoever is coming and wherever: the ship's outline breathing faster
    /// as it comes, a tunnel of light along its course, its hologram flickering into being; a
    /// capital's point goes dark under the ships instead (DrawRifts). One's own shows the seconds
    /// left. Then the capitals just out, white-hot.
    /// </summary>
    void DrawJumps(CanvasItem g)
    {
        if (World.Jumps.Count > 0) DrawJumpPoints(g);
        if (rifts.Count > 0) DrawHeat(g);
    }

    void DrawJumpPoints(CanvasItem g)
    {
        var z = Zoom;
        var now = Now / 1000;
        var rect = ViewRect().Grow(600);
        foreach (var j in World.Jumps)
        {
            if (!rect.HasPoint(new Vector2((float)j.X, (float)j.Y))) continue;
            var def = Ships.Defs[j.Cls];
            var girth = GirthOf(def);
            if (Reserves.Capital(j.Cls))
            {
                if (j.Side == Opts.Player) Draw.Text(g, UiTheme.Mono, $"{Math.Ceiling(j.Left)}", j.X, j.Y - girth - 60 / z, 13, HyperWhite, z);
                continue;
            }
            var t = Math.Clamp(1 - j.Left / j.Total, 0, 1);
            var color = Palette.Of(World, j.Side);
            var pulse = 0.5 + 0.5 * Math.Sin(now * (4 + 10 * t) + j.Id);
            var (c, s) = (Math.Cos(j.Angle), Math.Sin(j.Angle));
            var outline = color with { A = (float)(0.3 + 0.45 * pulse * (0.4 + 0.6 * t)) };
            // The tunnel: light along its course, closing in on the point.
            var reach = (def.Size == SizeClass.Small ? 400 : 900) * (1 - 0.6 * t);
            for (var i = -1; i <= 1; i++)
            {
                var off = i * girth * 0.6;
                var (px, py) = (-s * off, c * off);
                Draw.Line(g, j.X + px - c * reach, j.Y + py - s * reach, j.X + px - c * girth, j.Y + py - s * girth,
                    HyperLight with { A = (float)((0.06 + 0.3 * t) * (i == 0 ? 1 : 0.6)) }, Math.Max(1 / z, girth * 0.05 * (1 + t)));
            }
            // The outline of what comes, in its side's color.
            if (def.Beam > 0) Draw.Capsule(g, j.X, j.Y, j.Angle, def.Radius - def.Beam, def.Beam + 8 / z, outline, 2 / z, z);
            else Draw.Ring(g, j.X, j.Y, girth * 1.15, outline, 2 / z, z);
            // Its hologram over a glowing field, fainter far from coming, flickering.
            var look = Assets.ShipLook(Worlds.RaceOf(World, j.Side), j.Cls);
            var layer = look.Layers[0];
            var scale = def.Radius * 2 * layer.Size / Assets.OpaqueSize(layer.Key);
            var flicker = 0.75 + 0.25 * Math.Sin(now * 23 + j.Id * 3.1);
            var field = HyperLight with { A = (float)((0.06 + 0.16 * t) * flicker) };
            if (def.Beam > 0) Draw.CapsuleDisc(g, j.X, j.Y, j.Angle, def.Radius - def.Beam, def.Beam, field, z);
            else Draw.Disc(g, j.X, j.Y, girth, field, z);
            Draw.Sprite(g, Assets.Frame(layer.Key), j.X, j.Y, j.Angle + Facing, scale, new Color(0.8f, 0.95f, 1, (float)((0.15 + 0.5 * t) * flicker)));
            if (j.Side == Opts.Player) Draw.Text(g, UiTheme.Mono, $"{Math.Ceiling(j.Left)}", j.X, j.Y - girth - 22 / z, 13, HyperWhite, z);
        }
    }

    /// <summary>
    /// The ship being called in: its outline under the pointer, facing the way it would come,
    /// green or red with the reason. No circles for where it may come: the outline says it.
    /// </summary>
    void DrawDeployGhost(CanvasItem g, double z)
    {
        if (Controls.DeployGhost() is not { } ghost) return;
        var def = Ships.Defs[ghost.Ship.Cls];
        var (x, y, angle) = (ghost.X, ghost.Y, ghost.Angle);
        var ok = ghost.Check.Ok;
        var tint = ok ? Palette.Hex(0x6fd08c) : Palette.Hex(0xe05a4a);
        var look = Assets.ShipLook(Worlds.RaceOf(World, Opts.Player), ghost.Ship.Cls);
        var layer = look.Layers[0];
        Draw.Sprite(g, Assets.Frame(layer.Key), x, y, angle + Facing, def.Radius * 2 * layer.Size / Assets.OpaqueSize(layer.Key), tint with { A = 0.45f });
        if (def.Beam > 0) Draw.Capsule(g, x, y, angle, def.Radius - def.Beam, def.Beam + 6 / z, tint with { A = 0.9f }, 2 / z, z);
        else Draw.Ring(g, x, y, def.Radius * 1.1, tint with { A = 0.9f }, 2 / z, z);
        // Which way it will face, coming from home.
        var (c, s) = (Math.Cos(angle), Math.Sin(angle));
        var tip = def.Radius * 1.25 + 30 / z;
        Draw.Line(g, x + c * def.Radius * 1.1, y + s * def.Radius * 1.1, x + c * tip, y + s * tip, tint with { A = 0.9f }, 2 / z);
        if (!ok) Draw.Text(g, UiTheme.Mono, ghost.Check.Reason, x, y + GirthOf(def) + 26 / z, 13, tint, z);
    }
}
