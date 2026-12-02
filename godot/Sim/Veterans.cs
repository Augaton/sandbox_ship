// Veterans (not in the web version): a ship earns experience by hurting foes and more by
// finishing them, measured against its own toughness, so that a frigate that downs a cruiser
// learns more than a cruiser that downs a frigate. Each role learns from its own trade too: a
// support from the hulls it mends, a bulwark from the blows it draws under its taunt, a jammer
// from the foes it jams; a carrier only from a fifth of what its craft do. A building teaches a
// quarter of what a ship would: siege guns hit them two and a half times as hard. Large hulls need
// less of it than small ones: they deal and take their blows less often. Each rank makes a ship a
// little deadlier, tougher and quicker to mend. Mines teach nothing, nor do foes of no faction,
// nor escape pods (Rescues.cs).
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static class Veterans
{
    public const int MaxRank = 3;

    /// <summary>Experience each rank takes, in the ship's own toughness, by size: small, medium, large.</summary>
    // Measured (VETERANS=1 SEEDS=6, 36 skirmishes, with the shares below): small elites at 16 made
    // 0.6 to 2 % of scouts, fighters and bombers (18 skirmishes, shares of before); at 14, 2.6 to 5 %
    // (3 % of all ships elite); at 12, 4.9 to 6.3 % (3.8 %). Large hulls at 1.5 for rank 1: 52 to
    // 65 % of bulwarks, carriers, dreadnoughts and titans ranked; at 2, 29 to 45 % (titans 50 %).
    static readonly double[] SmallSteps = [3, 8, 12], MediumSteps = [2, 6, 12], LargeSteps = [2, 4, 7];

    /// <summary>Per rank: more damage dealt (aim and rate of fire), more hull, faster shields and self-repair.</summary>
    public const double DamagePerRank = 0.05, HullPerRank = 0.05, RegenPerRank = 0.10;

    /// <summary>Share of a foe's toughness earned for the blow that finishes it, on top of the damage.</summary>
    // 0.5 before: elites stayed at 2.4 % of all ships, and three in five were artillery. Finishing
    // blows go to the few who live long: doubling them fattened the top without raising rank 1 much.
    public const double KillShare = 1;

    /// <summary>Share of what a blow on a building (or one of its guns) teaches, kill included.</summary>
    // Everything a building took taught in full: artillery, which hits them ×2.5, reached rank 1 in
    // 56 % of cases and elite in 13 %, three fifths of it from buildings. At 0.3: 46 and 8 %; at
    // 0.25: 39 to 42 % and 4.5 to 5.7 %; at 0.2: 43 and 2.3 % (18 skirmishes, noisier).
    public const double StructureShare = 0.25;

    /// <summary>
    /// What the trades teach, past the damage dealt: shares of the hull mended for an ally (a support),
    /// of the hull and shield taken while its taunt holds (a bulwark), of each foe's toughness jammed
    /// (a jammer); and the share of what its craft do that a carrier learns.
    /// </summary>
    // With finishing blows doubled, the taunt 3 → 4 and the craft 0.25 → 0.2: with large hulls'
    // rank 1 at 2.5, no bulwark ranked at 3, 5 % at 4, and carriers 44 % at 0.25, 20 % at 0.2; at 2
    // (kept), bulwarks 33 % and carriers 29 to 35 %.
    public const double MendShare = 0.5, TauntShare = 4, JamShare = 0.05, CraftShare = 0.2;

    public static double DamageMult(Entity e) => 1 + DamagePerRank * e.Rank;

    public static double RegenMult(Entity e) => 1 + RegenPerRank * e.Rank;

    static double HullMult(int rank) => 1 + HullPerRank * rank;

    static double[] Steps(SizeClass size) => size switch
    {
        SizeClass.Small => SmallSteps,
        SizeClass.Medium => MediumSteps,
        _ => LargeSteps,
    };

    /// <summary>Experience rank `rank` takes (1 to MaxRank) for a ship of this size: the selection panel's bar, the codex.</summary>
    public static double Needed(SizeClass size, int rank) => Steps(size)[Math.Clamp(rank, 1, MaxRank) - 1];

    static double Toughness(Entity e) => e.MaxHull + e.MaxShield;

    /// <summary>
    /// The ship credited with what `by` does: the ship a turret is on, the ship a craft flies for;
    /// none for a structure, its guns and its craft.
    /// </summary>
    public static Entity? Shooter(World world, Entity by)
    {
        var ship = AbilitySystem.OwnerOf(world, by);
        if (ship.Launched && Movement.CarrierOf(world, ship) is { } carrier) ship = carrier;
        return ship.Kind == EntityKind.Ship && !ship.Launched ? ship : null;
    }

    /// <summary>
    /// What a blow of `ship` earns it, `by` having fired it (the ship, a turret, a craft): `taken`, the hull and
    /// shield points it took off `t`, with `killed` when it finished it. A craft's earns its carrier a share.
    /// </summary>
    public static void Credit(World world, Entity by, Entity ship, Entity t, double taken, bool killed)
    {
        if (taken <= 0 || !Teaches(world, t)) return;
        var share = (AbilitySystem.OwnerOf(world, by).Launched ? CraftShare : 1) * (AbilitySystem.OwnerOf(world, t).Kind == EntityKind.Structure ? StructureShare : 1);
        Learn(world, ship, share * (taken + (killed ? KillShare * Toughness(t) : 0)));
    }

    /// <summary>Whether a foe teaches anything: one of a faction's, but a pod.</summary>
    static bool Teaches(World world, Entity foe) => world.Factions.ContainsKey(foe.Side) && !foe.Pod;

    /// <summary>A ship's repairs (a support's): `points` of hull brought back to an ally.</summary>
    public static void Mended(World world, Entity ship, double points) => Learn(world, ship, MendShare * points);

    /// <summary>A blow a ship took from a foe of a faction, `points` of hull and shield: it teaches a bulwark while its taunt holds.</summary>
    public static void Drew(World world, Entity ship, double points)
    {
        if (AbilitySystem.IsActive(world, ship, AbilityId.Taunt)) Learn(world, ship, TauntShare * points);
    }

    /// <summary>A jammer's blow: `foe` (a ship or a building of a faction) jammed by `ship`.</summary>
    public static void Jammed(World world, Entity ship, Entity foe)
    {
        if (Teaches(world, foe)) Learn(world, ship, JamShare * Toughness(foe));
    }

    /// <summary>Experience worth `points` of hull and shield, against the ship's own toughness: as many ranks as it reaches.</summary>
    static void Learn(World world, Entity ship, double points)
    {
        if (points <= 0 || ship.Kind != EntityKind.Ship || ship.Rank >= MaxRank) return;
        var own = Toughness(ship);
        if (own <= 0) return;
        ship.Xp += points / own;
        var steps = Steps(ship.Size);
        var rank = ship.Rank;
        while (rank < MaxRank && ship.Xp >= steps[rank]) rank++;
        if (rank > ship.Rank) Promote(world, ship, rank);
    }

    /// <summary>
    /// Gives a ship a rank, its hull grown to match, as much more of it left: as earned, or for a
    /// campaign's veteran coming back to battle, without `news`.
    /// </summary>
    public static void Promote(World world, Entity ship, int rank, bool news = true)
    {
        rank = Math.Clamp(rank, 0, MaxRank);
        if (rank == ship.Rank) return;
        var ratio = HullMult(rank) / HullMult(ship.Rank);
        ship.Hull *= ratio;
        ship.MaxHull *= ratio;
        // At least the rank's experience: what is earned from there counts towards the next.
        if (rank > 0) ship.Xp = Math.Max(ship.Xp, Needed(ship.Size, rank));
        ship.Rank = rank;
        // Brought down again (a measure taking ranks away), it loses its doctrine with what it gave.
        if (rank < MaxRank && ship.Doctrine != EliteDoctrine.None) Doctrine(world, ship, EliteDoctrine.None);
        if (news && rank > 0) world.Events.Add(new Promoted(ship.Id, ship.Side, rank));
        if (rank == MaxRank && world.Factions.TryGetValue(ship.Side, out var f) && f.AI is { } ai) AiDoctrine(world, ship, ai.Personality);
    }

    /// <summary>
    /// Why `side` may not give `ship` doctrine `d`, or null: an elite of its own, neither a hero nor the
    /// colossus, without a doctrine yet, and one of its family's two (EliteDoctrines.Of).
    /// </summary>
    public static string? DoctrineRefused(Side side, Entity ship, EliteDoctrine d) =>
        ship.Kind != EntityKind.Ship || ship.Side != side ? "Pas sous tes ordres"
        : ship.Rank < MaxRank ? "Seul un élite prend une doctrine"
        : ship.Doctrine != EliteDoctrine.None ? "Doctrine déjà choisie"
        : ship.Hero is not null || EliteDoctrines.Of(ship.Cls) is not { } pair || (d != pair.Offense && d != pair.Defense) ? "Pas une doctrine de sa famille"
        : null;

    /// <summary>
    /// Gives a ship doctrine `d`, or takes its own away (None): what a doctrine changes once, the
    /// shield and the reach, changes here; the rest where it applies (EliteDoctrines.cs).
    /// </summary>
    public static void Doctrine(World world, Entity ship, EliteDoctrine d)
    {
        if (d == ship.Doctrine) return;
        Gives(world, ship, ship.Doctrine, false);
        ship.Doctrine = d;
        Gives(world, ship, d, true);
    }

    static void Gives(World world, Entity ship, EliteDoctrine d, bool on)
    {
        if (d == EliteDoctrine.Armored)
        {
            var k = on ? EliteDoctrines.ArmoredShield : 1 / EliteDoctrines.ArmoredShield;
            ship.MaxShield *= k;
            ship.Shield *= k;
        }
        if (d != EliteDoctrine.Gunner) return;
        // The ship engages from further, and each of its turrets reaches further (Combat.ReachOf).
        var reach = on ? EliteDoctrines.GunnerReach : 1 / EliteDoctrines.GunnerReach;
        foreach (var part in Worlds.ChildrenOf(world, ship.Id).Prepend(ship)) part.Range *= reach;
    }

    /// <summary>
    /// An AI's elite takes its doctrine at once, without chance: the offensive one, unless the AI is
    /// defensive or economic. Nothing for a ship that may not take one.
    /// </summary>
    public static void AiDoctrine(World world, Entity ship, Personality personality)
    {
        if (EliteDoctrines.Of(ship.Cls) is not { } pair) return;
        var d = personality is Personality.Defensive or Personality.Economic ? pair.Defense : pair.Offense;
        if (DoctrineRefused(ship.Side, ship, d) is null) Doctrine(world, ship, d);
    }

    /// <summary>
    /// The ranks of the ships a battle leaves to a side: those that go back to the galaxy map, as
    /// Battle.Survivors counts them. The crews its pods rescued and those still in their pods make
    /// veterans of its ships of their class (Rescues.cs); never more veterans than ships.
    /// </summary>
    public static RankCounts Survivors(World world, Side side)
    {
        var out_ = new RankCounts();
        foreach (var e in world.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Side != side || e.Hero is not null || e.Launched) continue;
            if (e.Pod) out_.Add(e.Crew, Rescues.CrewRank);
            else if (e.Rank > 0 && !Data.Ships.Defs[e.Cls].FromHangar) out_.Add(e.Cls, e.Rank);
        }
        if (world.Factions.TryGetValue(side, out var f))
        {
            // The veterans that never came in, still in the reserve or in hyperspace (FactionState.ReserveRanks).
            out_.AddAll(f.ReserveRanks);
            out_.AddAll(f.Crews);
        }
        out_.Fit(Battle.Survivors(world, side));
        return out_;
    }
}

/// <summary>
/// A campaign fleet's veterans (not in the web version): for each class, how many of its ships
/// are of rank 1, 2 and 3; the others are rookies. A fleet that loses ships loses its rookies
/// first (Fit), and ships that leave it take its best, or its rookies if so ordered (Take).
/// Counts as a save may hold them, of any length or below zero, read as none; sums stop at
/// int.MaxValue rather than wrap round below zero, where Fit would no longer bound them.
/// </summary>
public sealed class RankCounts : Dictionary<ShipClass, int[]>
{
    public int Of(ShipClass c, int rank) => TryGetValue(c, out var n) && rank >= 1 && rank <= n.Length ? Math.Max(0, n[rank - 1]) : 0;

    /// <summary>All the veterans of a class.</summary>
    public int Of(ShipClass c) => Capped(Sum(c));

    long Sum(ShipClass c)
    {
        var all = 0L;
        for (var rank = 1; rank <= Veterans.MaxRank; rank++) all += Of(c, rank);
        return all;
    }

    /// <summary>The veterans of every class of rank `rank`; with 0, of every rank.</summary>
    public int Total(int rank = 0)
    {
        var all = 0L;
        foreach (var c in Keys) all += rank == 0 ? Of(c) : Of(c, rank);
        return Capped(all);
    }

    static int Capped(long n) => (int)Math.Clamp(n, int.MinValue, int.MaxValue);

    public void Add(ShipClass c, int rank, int count = 1)
    {
        if (rank < 1 || rank > Veterans.MaxRank || count == 0) return;
        var n = new int[Veterans.MaxRank];
        for (var r = 1; r <= Veterans.MaxRank; r++) n[r - 1] = Of(c, r);
        n[rank - 1] = Capped((long)n[rank - 1] + count);
        if (n.All(x => x <= 0)) Remove(c);
        else this[c] = n;
    }

    public void AddAll(RankCounts other)
    {
        foreach (var (c, _) in other)
        {
            for (var rank = 1; rank <= Veterans.MaxRank; rank++) Add(c, rank, other.Of(c, rank));
        }
    }

    public RankCounts Clone()
    {
        var copy = new RankCounts();
        copy.AddAll(this);
        return copy;
    }

    /// <summary>No more veterans of a class than `ships` has of it: those over it go, the lowest ranks first.</summary>
    public void Fit(ShipCounts ships)
    {
        foreach (var c in Keys.ToList())
        {
            var over = Sum(c) - Math.Max(0, ships.Of(c));
            for (var rank = 1; rank <= Veterans.MaxRank && over > 0; rank++)
            {
                var gone = (int)Math.Min(over, Of(c, rank));
                Add(c, rank, -gone);
                over -= gone;
            }
            // Read from a save: below zero is none.
            if (ContainsKey(c) && Of(c) == 0) Remove(c);
        }
    }

    /// <summary>
    /// The ranks of `ships` leaving, taken out of these: the best of each class, highest rank
    /// first; or, not `bestFirst`, the rookies of `fleet` (the ships these ranks are of) first,
    /// then the lowest ranks.
    /// </summary>
    public RankCounts Take(ShipCounts ships, bool bestFirst = true, ShipCounts? fleet = null)
    {
        if (!bestFirst) ArgumentNullException.ThrowIfNull(fleet);
        var taken = new RankCounts();
        foreach (var c in Keys.ToList())
        {
            var want = ships.Of(c);
            if (!bestFirst) want -= Math.Clamp(fleet!.Of(c) - Of(c), 0, want);
            for (var i = 0; i < Veterans.MaxRank && want > 0; i++)
            {
                var rank = bestFirst ? Veterans.MaxRank - i : 1 + i;
                var n = Math.Min(want, Of(c, rank));
                Add(c, rank, -n);
                taken.Add(c, rank, n);
                want -= n;
            }
        }
        return taken;
    }

    /// <summary>The rank of the `k`-th ship of a class placed in battle, the best placed first.</summary>
    public int RankOf(ShipClass c, int k)
    {
        for (var rank = Veterans.MaxRank; rank >= 1; rank--)
        {
            k -= Of(c, rank);
            if (k < 0) return rank;
        }
        return 0;
    }
}
