using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class WarshipsTests
{
    public static TheoryData<Faction> Races => [.. Factions.All];

    [Fact]
    public void A_ship_is_drawn_the_same_each_time()
    {
        var (a, b) = (Warships.Build(Faction.Klaed, ShipClass.Corvette), Warships.Build(Faction.Klaed, ShipClass.Corvette));
        Assert.Equal(a.Color, b.Color);
        Assert.Equal(a.Facing, b.Facing);
    }

    [Theory]
    [MemberData(nameof(Races))]
    public void Every_class_fills_its_size_carries_its_parts_and_stays_mostly_bare_metal(Faction race)
    {
        foreach (var cls in Warships.Classes(race))
        {
            var ship = Warships.Build(race, cls);
            var def = Ships.Defs[cls];
            bool Solid(double x, double y) => ship.Sprite[((int)y * ship.W + (int)x) * 4 + 3] > 0;
            var rows = Enumerable.Range(0, ship.H).Where(y => Enumerable.Range(0, ship.W).Any(x => Solid(x, y))).ToList();
            Assert.InRange((rows[^1] - rows[0] + 1) / ship.PerUnit / (2.5 * def.Radius), 0.8, 1.08);
            foreach (var slot in def.Hardpoints ?? [])
                if (slot.Role != HardpointRole.Engine) Assert.True(Solid(ship.W / 2.0 + slot.Y * ship.PerUnit, ship.H / 2.0 - slot.X * ship.PerUnit), $"{race} {cls} {slot}");
            var (solid, vivid) = (0, 0);
            for (var i = 0; i < ship.Sprite.Length; i += 4)
            {
                if (ship.Sprite[i + 3] == 0) continue;
                solid++;
                var (r, g, b) = (ship.Sprite[i], ship.Sprite[i + 1], ship.Sprite[i + 2]);
                if (Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)) > 50) vivid++;
            }
            Assert.InRange(vivid / (double)solid, 0.002, race is Faction.Aelith or Faction.Xyrr ? 0.7 : 0.25);
            Assert.NotEmpty(ship.Nozzles);
            Assert.All(ship.Nozzles, n => Assert.InRange(n.Y, 0, ship.H - 4));
            Assert.Contains(Warships.Flames(ship, race, 2), b => b > 0);
        }
    }
}
