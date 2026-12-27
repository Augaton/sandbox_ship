// The prices and powers found by the automatic search of 2026-12-24 (PLAN.md, « Prix et puissances ») : what the table says, what
// the four capital classes are made of once their power is applied, and that the hangars of the ships that derive from the
// Carrier's did not follow its own. The Bomber's, the Battlecruiser's and the Carrier's prices were set again the next day,
// in mixed fleets, and the Dreadnought's the day after; that same day every ship rose by a quarter, which leaves them as they
// were against each other, and the four biggest by more, to be rare.
using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class PowerTests
{
    [Theory]
    [InlineData(ShipClass.Scout, 380)]
    [InlineData(ShipClass.Fighter, 360)]
    [InlineData(ShipClass.Bomber, 450)]
    [InlineData(ShipClass.Corvette, 725)]
    [InlineData(ShipClass.Torpedo, 410)]
    [InlineData(ShipClass.Frigate, 860)]
    [InlineData(ShipClass.Battlecruiser, 2250)]
    [InlineData(ShipClass.Carrier, 4000)]
    [InlineData(ShipClass.Dreadnought, 4500)]
    [InlineData(ShipClass.Rammer, 1500)]
    public void Prices_are_the_ones_the_measures_settled_on(ShipClass cls, double cost) => Assert.Equal(cost, Ships.Defs[cls].Cost);

    [Theory]
    [InlineData(ShipClass.Battlecruiser, 1100, 600, 1.15)]
    [InlineData(ShipClass.Dreadnought, 2800, 1500, 1.2)]
    [InlineData(ShipClass.Titan, 6000, 3500, 2.6)]
    [InlineData(ShipClass.Leviathan, 12000, 7000, 1.95)]
    [InlineData(ShipClass.Colossus, 30000, 16000, 1.0)]
    [InlineData(ShipClass.Frigate, 600, 250, 1.0)]
    public void A_capital_class_is_its_table_times_its_power(ShipClass cls, double hull, double shield, double power)
    {
        Assert.Equal(power, Ships.PowerOf(cls));
        Assert.Equal(hull * power, Ships.Defs[cls].Hull, 6);
        Assert.Equal(shield * power, Ships.Defs[cls].Shield, 6);
    }

    [Fact]
    public void A_ship_priced_to_be_rare_weighs_what_it_is_worth_in_a_fight()
    {
        ShipClass[] rare = [ShipClass.Titan, ShipClass.Leviathan, ShipClass.Colossus, ShipClass.Sentinel];
        foreach (var cls in Ships.Warships)
        {
            var priced = Ships.UnitValue(cls) * Ships.PowerOf(cls);
            if (rare.Contains(cls)) Expect.Less(Ships.Weight(cls), priced);
            else Assert.Equal(priced, Ships.Weight(cls), 6);
        }
        Assert.Equal(17500 * 2.6, Ships.Weight(ShipClass.Titan), 6);
    }

    [Fact]
    public void The_power_reaches_the_weapons_and_the_parts()
    {
        // The Titan's two rays down the keel: 70 damage and 500 hull in the table.
        var rays = Ships.Defs[ShipClass.Titan].Hardpoints!.Where(h => h.Role == HardpointRole.HeavyTurret).ToList();
        Assert.Equal(2, rays.Count);
        Assert.All(rays, h => { Assert.Equal(500 * 2.6, h.Hull!.Value, 6); Assert.Equal(70 * 2.6, h.Weapons!.Single().Damage, 6); });
        // The Colossus has no power: its own rays are the table's 110.
        Assert.Equal(110, Ships.Defs[ShipClass.Colossus].Hardpoints!.First(h => h.Role == HardpointRole.HeavyTurret).Weapons!.Single().Damage);
    }

    [Fact]
    public void Only_the_carriers_own_hangars_are_slower()
    {
        HangarDef[] Hangars(ShipClass cls) => [.. Ships.Defs[cls].Hardpoints!.Where(h => h.Hangar is not null).Select(h => h.Hangar!)];
        Assert.All(Hangars(ShipClass.Carrier), h => { Assert.Equal(8, h.Cap); Assert.Equal(17.5, h.Interval); });
        Assert.All(Hangars(ShipClass.Leviathan), h => { Assert.Equal(10, h.Cap); Assert.Equal(16, h.Interval); });
        Assert.All(Hangars(ShipClass.Colossus), h => { Assert.Equal(12, h.Cap); Assert.Equal(18, h.Interval); });
    }
}
