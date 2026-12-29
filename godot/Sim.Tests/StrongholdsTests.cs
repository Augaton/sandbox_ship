using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class StrongholdsTests
{
    public static TheoryData<Faction> Races => [.. Factions.All];

    static bool Solid(Stronghold s, double x, double y)
    {
        var (i, j) = ((int)(s.W / 2.0 + x * s.PerUnit), (int)(s.H / 2.0 + y * s.PerUnit));
        return i >= 0 && j >= 0 && i < s.W && j < s.H && s.Sprite[(j * s.W + i) * 4 + 3] > 0;
    }

    static double Reach(Stronghold s)
    {
        var far = 0.0;
        for (var i = 0; i < s.W * s.H; i++)
            if (s.Sprite[i * 4 + 3] > 0) far = Math.Max(far, Math.Max(Math.Abs(i % s.W + 0.5 - s.W / 2.0), Math.Abs(i / s.W + 0.5 - s.H / 2.0)));
        return far / s.PerUnit;
    }

    [Fact]
    public void A_station_is_drawn_the_same_each_time()
    {
        var (a, b) = (Warships.Station(Faction.Klaed, 2), Warships.Station(Faction.Klaed, 2));
        Assert.Equal(a.Color, b.Color);
        Assert.Equal(a.Facing, b.Facing);
    }

    [Theory]
    [MemberData(nameof(Races))]
    public void Every_station_carries_its_parts_and_grows_with_its_level(Faction race)
    {
        var before = 0.0;
        foreach (var level in new[] { 1, 3, 5 })
        {
            var s = Warships.Station(race, level);
            foreach (var slot in Station.Levels.Take(level).SelectMany(l => l.Hardpoints)) Assert.True(Solid(s, slot.X, slot.Y), $"{race} {level} {slot}");
            if (level >= 3) Assert.True(Solid(s, Station.DoctrineSlot.X, Station.DoctrineSlot.Y));
            Assert.All(s.Lanterns, l => Assert.InRange(Math.Max(Math.Abs(l.X), Math.Abs(l.Y)), 0, Reach(s) + 1));
            Assert.InRange(Reach(s), before * 0.99, 200);
            before = Reach(s);
        }
        Assert.InRange(before, 170, 200);
    }

    [Theory]
    [MemberData(nameof(Races))]
    public void Every_race_has_its_own_scaffold(Faction race)
    {
        foreach (var t in Enum.GetValues<Tackle>())
        {
            var s = Warships.Scaffold(race, t);
            Assert.InRange(Reach(s) / Scaffolds.Radius(t), 0.75, 1.8);
            Assert.NotEqual(Warships.Scaffold(race == Faction.Klaed ? Faction.Nairan : Faction.Klaed, t).Color, s.Color);
        }
        var crane = Warships.Scaffold(race, Tackle.Crane);
        Assert.True(Solid(crane, Scaffolds.Span * Scaffolds.Side, 0) && Solid(crane, -Scaffolds.Span * Scaffolds.Side, 0));
    }

    [Theory]
    [MemberData(nameof(Races))]
    public void Every_building_and_part_fits_its_size(Faction race)
    {
        foreach (var type in Buildables.All.Where(t => t != BuildableType.StarLance && Buildables.Builds(race, t)))
        {
            var def = Buildables.Defs[type];
            for (var level = 1; level <= 1 + (def.Tiers?.Count ?? 0); level++)
            {
                var s = Warships.Building(race, type, level);
                Assert.InRange(Reach(s) / def.Radius, 0.9, 1.5);
                foreach (var slot in level > 1 ? def.Tiers![level - 2].Hardpoints ?? [] : []) Assert.True(Solid(s, slot.Y * def.Radius / 34, -slot.X * def.Radius / 34));
                Assert.Equal(type is BuildableType.Platform or BuildableType.Mine or BuildableType.Outpost or BuildableType.IonCannon or BuildableType.Spire, Warships.BuildingGun(race, type, level) is not null);
                Assert.Equal(type is BuildableType.Lab or BuildableType.Relay or BuildableType.Outpost or BuildableType.RepairDock, Warships.BuildingRig(race, type, level) is not null);
            }
        }
        foreach (var role in Enum.GetValues<HardpointRole>().Where(r => r != HardpointRole.Arm))
            foreach (var gun in role is HardpointRole.Turret ? Enum.GetValues<GunShape>() : [default])
                Assert.InRange(Reach(Warships.Part(race, role, gun)) / Hardpoints.Defs[role].Radius, 0.75, 2.05);
        Assert.InRange(Reach(Warships.StarLance(race)) / Buildables.Defs[BuildableType.StarLance].Radius, 1, 1.3);
    }
}
