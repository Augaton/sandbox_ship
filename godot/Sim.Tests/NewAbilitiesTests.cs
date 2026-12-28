using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class NewAbilitiesTests
{
    static World NewWorld()
    {
        var w = CreateWorld(6000, 4000);
        foreach (var f in Factions.Founders) AddFaction(w, f, 100000);
        return w;
    }

    static Projectile Torpedo(World w, Side side, double x, double y, int target)
    {
        var p = new Projectile { Id = w.NextId++, Side = side, Kind = WeaponKind.Torpedo, X = x, Y = y, Speed = 100, Damage = 50, TargetId = target, Homing = true, Ttl = 60, Hp = 8 };
        w.Projectiles.Add(p);
        return p;
    }

    [Fact]
    public void The_mask_covers_every_ability() =>
        Assert.Equal(Abilities.AllMask, Enum.GetValues<AbilityId>().Aggregate(0ul, (m, id) => m | Abilities.Bit(id)));

    [Fact]
    public void Flares_bring_down_enemy_torpedoes_in_reach_only()
    {
        var w = NewWorld();
        var corvette = SpawnShip(w, Faction.Klaed, ShipClass.Corvette, 1000, 1000);
        var close = Torpedo(w, Faction.Nairan, 1200, 1000, corvette.Id);
        var far = Torpedo(w, Faction.Nairan, 1900, 1000, corvette.Id);
        var own = Torpedo(w, Faction.Klaed, 1100, 1000, corvette.Id);
        Assert.True(UseAbility(w, corvette).Ok);
        Assert.Equal(0, close.Ttl);
        Expect.Greater(far.Ttl, 0);
        Expect.Greater(own.Ttl, 0);
        Assert.Single(w.Events.OfType<Intercepted>());
    }

    [Fact]
    public void An_automatic_corvette_keeps_its_flares_for_several_torpedoes()
    {
        var w = NewWorld();
        w.Factions[Faction.Klaed].AutoAbilities = true;
        var corvette = SpawnShip(w, Faction.Klaed, ShipClass.Corvette, 1000, 1000);
        corvette.Weapons = [];
        Torpedo(w, Faction.Nairan, 1340, 1000, corvette.Id);
        Run(w, 0.6);
        Assert.Equal(0, corvette.Ability!.Cooldown);
        for (var i = 0; i < 3; i++) Torpedo(w, Faction.Nairan, 1340, 1000 + 10 * i, corvette.Id);
        Run(w, 0.6);
        Expect.Greater(corvette.Ability!.Cooldown, 0);
    }

    [Fact]
    public void Saturation_drops_its_shells_one_after_the_other_in_its_area()
    {
        var w = NewWorld();
        var gun = SpawnShip(w, Faction.Klaed, ShipClass.Artillery, 1000, 1000);
        Assert.True(UseAbility(w, gun, new Aim(1800, 1000)).Ok);
        var shells = w.Projectiles.Where(p => p.Blast > 0).ToList();
        Assert.Equal(Abilities.SaturationShells, shells.Count);
        Assert.All(shells, p => Expect.GreaterOrEqual(Abilities.Defs[AbilityId.Saturation].Radius!.Value, Hypot(p.Gx - 1800, p.Gy - 1000)));
        Assert.All(shells, p => Expect.Greater(p.Hp, 0));
        Assert.Equal(shells.Count, shells.Select(p => p.Ttl).Distinct().Count());
        var station = SpawnStation(w, Faction.Nairan, 1800, 1000);
        var before = station.Hull + station.Shield;
        Run(w, 6);
        Expect.Less(station.Hull + station.Shield, before);
    }

    [Fact]
    public void A_charge_softens_the_blows_taken()
    {
        var w = NewWorld();
        var rammer = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 1000, 1000);
        rammer.Shield = 0;
        Hurt(w, rammer, 100, Faction.Nairan);
        var plain = rammer.MaxHull - rammer.Hull;
        Assert.True(UseAbility(w, rammer).Ok);
        var hull = rammer.Hull;
        Hurt(w, rammer, 100, Faction.Nairan);
        Expect.Close(plain * Abilities.ChargeTaken, hull - rammer.Hull);
    }

    [Fact]
    public void An_ability_kept_by_hand_waits_while_the_others_go()
    {
        var w = NewWorld();
        var f = w.Factions[Faction.Klaed];
        f.AutoAbilities = true;
        Assert.True(Commands.Apply(w, Faction.Klaed, new Command.SetManualAbilities(Abilities.Bit(AbilityId.Repair))).Ok);
        var support = SpawnShip(w, Faction.Klaed, ShipClass.Support, 1000, 1000);
        var hurt = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1100, 1000);
        hurt.Hull = hurt.MaxHull * 0.3;
        Run(w, 1);
        Assert.Equal(0, support.Ability!.Cooldown);
        Assert.True(Commands.Apply(w, Faction.Klaed, new Command.SetManualAbilities(0)).Ok);
        Run(w, 1);
        Expect.Greater(support.Ability!.Cooldown, 0);
    }

    [Fact]
    public void A_mask_of_unknown_abilities_is_refused()
    {
        var w = NewWorld();
        Assert.False(Commands.Apply(w, Faction.Klaed, new Command.SetManualAbilities(Abilities.AllMask + 1)).Ok);
        Assert.Equal(0ul, w.Factions[Faction.Klaed].ManualAbilities);
    }

    [Fact]
    public void The_viewer_sees_its_own_choice_over_the_network()
    {
        var w = NewWorld();
        SpawnStation(w, Faction.Klaed, 1000, 1000);
        w.Factions[Faction.Klaed].ManualAbilities = Abilities.Bit(AbilityId.Jam);
        var replica = CreateWorld(6000, 4000);
        using var bytes = new MemoryStream();
        Snapshot.Write(w, Faction.Klaed, new BinaryWriter(bytes));
        bytes.Position = 0;
        Snapshot.Read(new BinaryReader(bytes), replica);
        Assert.Equal(Abilities.Bit(AbilityId.Jam), replica.Factions[Faction.Klaed].ManualAbilities);
    }
}
