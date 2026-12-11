// A build ordered on several planets at once (GalaxyCommand.EnqueueMany, Galaxies.EnqueueMany):
// bought in the order given while the treasury lasts, a planet that cannot is passed over, and a
// hostile list from the network is refused whole.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class BuildManyTests
{
    static readonly Side K = Faction.Klaed;

    /// <summary>A quiet galaxy where Kla'ed holds `count` planets with a station each, and a lot of credits.</summary>
    static (Galaxy G, int[] Planets) Empire(int count, FleetCap cap = FleetCap.High)
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, errants: false, incidents: false, setup: CampaignSetup.Of(0, cap));
        g.Player = (Faction)99;
        foreach (var f in g.Factions.Values) f.AI = null;
        g.Truces.Clear();
        var own = g.Planets.Where(p => p.Owner == K).Concat(g.Planets.Where(p => p.Owner != K && p.Owner != Faction.Nairan)).Take(count).ToList();
        Assert.Equal(count, own.Count);
        foreach (var p in own)
        {
            p.Owner = K;
            p.Station = 3;
            p.MineSlots = Math.Max(p.MineSlots, 2);
        }
        g.Factions[K].Credits = 1_000_000;
        return (g, [.. own.Select(p => p.Id)]);
    }

    static int Queued(Galaxy g, int planet) => g.Planets[planet].Units.Count + g.Planets[planet].Buildings.Count;

    [Fact]
    public void Each_planet_buys_in_the_order_given_and_the_treasury_stops_the_rest()
    {
        var (g, ids) = Empire(5);
        var frigate = GalaxyBuild.Ship(ShipClass.Frigate);
        var price = BuildPrice(g, g.Planets[ids[0]], frigate);
        g.Factions[K].Credits = price * 3 + price / 2;
        int[] order = [ids[3], ids[1], ids[4], ids[0], ids[2]];
        var batch = EnqueueMany(g, K, order, frigate);
        Assert.Equal((3, 5), (batch.Took, batch.Asked));
        Assert.Equal([1, 1, 1, 0, 0], order.Select(id => g.Planets[id].Units.Count));
        Assert.Equal(price / 2, g.Factions[K].Credits);
        // The refusal that stopped it is the credits'.
        Assert.Equal("Crédits insuffisants", batch.Refusals[^1].Reason);
        // The same through the command: the issuer pays once per planet.
        g.Factions[K].Credits = price * 2;
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.EnqueueMany(frigate, [ids[0], ids[2]])).Ok);
        Assert.Equal(0, g.Factions[K].Credits);
    }

    [Fact]
    public void A_planet_that_cannot_is_passed_over_and_the_next_ones_still_buy()
    {
        var (g, ids) = Empire(4);
        var lab = GalaxyBuild.Of(GalaxyBuildKind.Lab);
        // The first has a lab already, the second is not ours, the third has no station.
        g.Planets[ids[0]].Lab = 1;
        var foreign = g.Planets.First(p => p.Owner == Faction.Nairan);
        g.Planets[ids[2]].Station = 0;
        var batch = EnqueueMany(g, K, [ids[0], foreign.Id, ids[2], ids[3], ids[1]], lab);
        // A lab needs no station: only a second lab is refused, and a foreign planet.
        Assert.Equal(5, batch.Asked);
        Assert.Equal(3, batch.Took);
        Assert.Equal(2, batch.Refusals.Count);
        Assert.Contains(batch.Refusals, r => r.Reason == "Planète non contrôlée");
        Assert.Contains(batch.Refusals, r => r.Reason == "Déjà construit");
        Assert.Equal(0, Queued(g, foreign.Id));
        Assert.Equal([0, 1, 1, 1], new[] { ids[0], ids[1], ids[2], ids[3] }.Select(id => g.Planets[id].Buildings.Count));
        // A ship needs a station: the planet without one is passed over.
        var platform = GalaxyBuild.Ship(ShipClass.Frigate);
        var ships = EnqueueMany(g, K, [ids[2], ids[3]], platform);
        Assert.Equal(1, ships.Took);
        Assert.Equal("Station requise", ships.Refusals.Single().Reason);
    }

    [Fact]
    public void A_dry_run_tells_what_the_order_would_do_and_changes_nothing()
    {
        var (g, ids) = Empire(5);
        var frigate = GalaxyBuild.Ship(ShipClass.Frigate);
        var price = BuildPrice(g, g.Planets[ids[0]], frigate);
        g.Factions[K].Credits = price * 2;
        g.Planets[ids[1]].Station = 0;
        var dry = EnqueueMany(g, K, ids, frigate, dry: true);
        Assert.Equal(price * 2, g.Factions[K].Credits);
        Assert.All(ids, id => Assert.Equal(0, Queued(g, id)));
        var real = EnqueueMany(g, K, ids, frigate);
        Assert.Equal((real.Took, real.Asked), (dry.Took, dry.Asked));
        Assert.Equal(real.Refusals.Select(r => r.Reason), dry.Refusals.Select(r => r.Reason));
        Assert.Equal(2, real.Took);
    }

    [Fact]
    public void What_is_one_of_a_kind_is_taken_once_even_on_a_dry_run()
    {
        var (g, ids) = Empire(3);
        var hero = GalaxyBuild.HeroOf(Heroes.Of(Faction.Klaed).First().Id);
        foreach (var dry in new[] { true, false })
        {
            var batch = EnqueueMany(g, K, ids, hero, dry);
            Assert.Equal(1, batch.Took);
            Assert.Equal(2, batch.Refusals.Count(r => r.Reason == "Déjà en service"));
        }
        Assert.Equal(1, ids.Sum(id => g.Planets[id].Units.Count));
    }

    [Fact]
    public void The_cap_passes_a_planet_over_without_stopping_the_others()
    {
        var (g, ids) = Empire(3, FleetCap.Low);
        foreach (var f in g.Fleets.Values.Where(f => f.Side == K).ToList()) g.Fleets.Remove(f.Id);
        // 142 points: a dreadnought (6) fits once, not twice.
        AddShipsAt(g, K, ids[0], new ShipCounts { [ShipClass.Dreadnought] = 23, [ShipClass.Frigate] = 2 });
        Assert.Equal(142, FleetPoints(g, K));
        var batch = EnqueueMany(g, K, ids, GalaxyBuild.Ship(ShipClass.Dreadnought));
        Assert.Equal(1, batch.Took);
        Assert.Equal(2, batch.Refusals.Count);
        Assert.All(batch.Refusals, r => Assert.StartsWith("Plafond de flotte atteint", r.Reason));
        // A frigate (2) still fits where a dreadnought did not.
        Assert.Equal(1, EnqueueMany(g, K, ids, GalaxyBuild.Ship(ShipClass.Frigate)).Took);
        Assert.Equal(150, FleetPoints(g, K));
    }

    [Fact]
    public void A_hostile_list_is_refused_whole_and_changes_nothing()
    {
        var (g, ids) = Empire(3);
        var frigate = GalaxyBuild.Ship(ShipClass.Frigate);
        var credits = g.Factions[K].Credits;
        var bad = new GalaxyCommand[]
        {
            new GalaxyCommand.EnqueueMany(frigate, []),
            new GalaxyCommand.EnqueueMany(frigate, [ids[0], ids[0]]),
            new GalaxyCommand.EnqueueMany(frigate, [ids[0], -1]),
            new GalaxyCommand.EnqueueMany(frigate, [ids[0], g.Planets.Count]),
            new GalaxyCommand.EnqueueMany(frigate, [.. Enumerable.Range(0, g.Planets.Count + 1)]),
            new GalaxyCommand.EnqueueMany(new GalaxyBuild((GalaxyBuildKind)99), [ids[0]]),
            new GalaxyCommand.EnqueueMany(new GalaxyBuild(GalaxyBuildKind.Ship, (ShipClass)250), [ids[0]]),
            new GalaxyCommand.EnqueueMany(new GalaxyBuild(GalaxyBuildKind.Hero, Hero: new HeroId((Faction)9, (HeroRole)9)), [ids[0]]),
        };
        foreach (var c in bad)
        {
            Assert.False(Commands.Apply(g, K, c).Ok, c.ToString());
            Assert.Equal(credits, g.Factions[K].Credits);
        }
        Assert.All(ids, id => Assert.Equal(0, Queued(g, id)));
        // Planets that are not the issuer's are no one's to order on: nothing taken, nothing paid.
        var rival = Faction.Nairan;
        var r = Commands.Apply(g, rival, new GalaxyCommand.EnqueueMany(frigate, ids));
        Assert.False(r.Ok);
        Assert.All(ids, id => Assert.Equal(0, Queued(g, id)));
        // The side that is none of the galaxy's.
        Assert.False(Commands.Apply(g, new Side(77), new GalaxyCommand.EnqueueMany(frigate, ids)).Ok);
        Assert.False(Commands.Apply(g, Faction.Errant, new GalaxyCommand.EnqueueMany(frigate, ids)).Ok);
    }

    [Fact]
    public void The_wire_bounds_the_list_before_reading_it()
    {
        static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) write(w);
            return ms.ToArray();
        }
        // Tag 24, a ship build, then a count past what a galaxy has: refused at once, nothing allocated for it.
        byte[] Forged(int count) => Bytes(w =>
        {
            w.Write((byte)24);
            w.Write((byte)GalaxyBuildKind.Ship);
            w.Write((byte)ShipClass.Frigate);
            w.Write((byte)Faction.Klaed);
            w.Write((byte)HeroRole.Admiral);
            w.Write7BitEncodedInt(count);
            for (var i = 0; i < Math.Min(count, 4); i++) w.Write7BitEncodedInt(i);
        });
        Assert.IsType<GalaxyCommand.EnqueueMany>(Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Forged(4)))));
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Forged(Commands.MaxPlanets + 1)))));
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Forged(-1)))));
        // A list cut short, or an id past any planet.
        Assert.ThrowsAny<Exception>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Forged(1000)))));
        var far = Bytes(w =>
        {
            w.Write((byte)24); w.Write((byte)GalaxyBuildKind.Mine); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
            w.Write7BitEncodedInt(1);
            w.Write7BitEncodedInt(1 << 20);
        });
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(far))));
        // The layout and the protocol moved with the command.
        Assert.True(Commands.WireVersion >= 10);
        Assert.True(Net.Protocol.Version >= 30);
    }

    [Fact]
    public void An_upgrade_on_several_planets_is_priced_at_each_planets_level()
    {
        var (g, ids) = Empire(3);
        g.Planets[ids[0]].Station = 1;
        g.Planets[ids[1]].Station = 2;
        g.Planets[ids[2]].Station = 3;
        var station = GalaxyBuild.Of(GalaxyBuildKind.Station);
        var expected = ids.Select(id => BuildPrice(g, g.Planets[id], station)).ToList();
        var before = g.Factions[K].Credits;
        var batch = EnqueueMany(g, K, ids, station);
        // The third is at the top level for the galaxy's stations or not: whatever it took, it paid for.
        Assert.True(batch.Took >= 2);
        var paid = before - g.Factions[K].Credits;
        Assert.Equal(expected.Take(batch.Took).Sum(), paid);
    }
}
