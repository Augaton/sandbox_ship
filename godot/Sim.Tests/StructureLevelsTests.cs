// The structures' levels of this version (not in the web version): the station's fifth level and
// its siege shield, the levels of mines, docks, laboratories and ion cannons, the station's
// doctrine, a selection's levels at once, and what the next level shows before it is bought.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class StructureLevelsTests
{
    static World Open(int level = 1, double credits = 200000)
    {
        var w = CreateWorld(6000, 4000);
        AddFaction(w, Faction.Klaed, credits);
        AddFaction(w, Faction.Nairan, credits);
        SpawnStation(w, Faction.Klaed, 1000, 2000, level);
        SpawnStation(w, Faction.Nairan, 5000, 2000);
        return w;
    }

    static void Upgrade(World w, Side side)
    {
        Assert.True(Structures.EnqueueUpgrade(w, side).Ok);
        w.Factions[side].BuildQueue[^1].Remaining = 0;
        Structures.UpdateProduction(w, Step);
    }

    [Fact]
    public void The_citadel_comes_at_level_five_with_its_siege_shield()
    {
        var w = Open(4);
        var station = StationOf(w, Faction.Klaed)!;
        Assert.DoesNotContain(station.Abilities, a => a.Id == AbilityId.SiegeShield);
        Upgrade(w, Faction.Klaed);
        Assert.Equal(5, station.Level);
        Assert.Contains(station.Abilities, a => a.Id == AbilityId.SiegeShield);
        Assert.Equal(Station.Levels[4].Hull, station.MaxHull);
        Assert.Equal("Niveau maximum", Structures.CanUpgrade(w, Faction.Klaed).Reason);
        // A station spawned at that level has it too.
        Assert.Contains(SpawnStation(CreateWorld(2000, 2000), Faction.Klaed, 500, 500, 5).Abilities, a => a.Id == AbilityId.SiegeShield);
    }

    [Fact]
    public void The_star_lance_and_the_last_research_level_wait_for_the_citadel()
    {
        var w = Open(4);
        Assert.Equal("Station niveau 5 requise", Structures.CheckPlacement(w, Faction.Klaed, BuildableType.StarLance, 1500, 2000).Reason);
        Assert.Equal(5, Techs.StationFor(5));
        Assert.Equal(4, Techs.StationFor(4));
    }

    [Fact]
    public void The_siege_shield_halves_the_damage_the_base_takes_but_not_its_ships()
    {
        var w = Open(5);
        var station = StationOf(w, Faction.Klaed)!;
        var platform = SpawnStructure(w, Faction.Klaed, BuildableType.Platform, 1300, 2000);
        var ship = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1200, 1800);
        Assert.True(AbilitySystem.UseAbility(w, station, AbilityId.SiegeShield, null).Ok);
        AbilitySystem.UpdateAbilities(w, Step);
        Assert.Equal(0.5, AbilitySystem.DamageTaken(w, station), 6);
        Assert.Equal(0.5, AbilitySystem.DamageTaken(w, platform), 6);
        Assert.Equal(1, AbilitySystem.DamageTaken(w, ship), 6);
        // A part of the station counts as the station.
        Assert.Equal(0.5, AbilitySystem.DamageTaken(w, ChildrenOf(w, station.Id)[0]), 6);
    }

    [Fact]
    public void A_mine_earns_more_at_each_level_and_arms_itself_at_the_last()
    {
        var w = Open(2);
        var mine = SpawnStructure(w, Faction.Klaed, BuildableType.Mine, 1300, 2000);
        Assert.Equal(8, mine.Income);
        Structures.ApplyTier(w, mine);
        Assert.Equal(11, mine.Income);
        Structures.ApplyTier(w, mine);
        Assert.Equal(14, mine.Income);
        Assert.NotEmpty(mine.Weapons);
    }

    [Fact]
    public void A_mine_level_asks_for_its_station_level()
    {
        var w = Open(1);
        var mine = SpawnStructure(w, Faction.Klaed, BuildableType.Mine, 1300, 2000);
        Assert.True(Structures.CanUpgradeStructure(w, Faction.Klaed, mine.Id).Ok);
        Structures.ApplyTier(w, mine);
        Assert.Equal("Station niveau 2 requise", Structures.CanUpgradeStructure(w, Faction.Klaed, mine.Id).Reason);
    }

    [Fact]
    public void Docks_reach_farther_and_laboratories_research_faster_at_their_next_levels()
    {
        var w = Open(3);
        var dock = SpawnStructure(w, Faction.Klaed, BuildableType.RepairDock, 1300, 2000);
        Assert.Equal(280, Structures.DockRepair(dock)!.Range);
        Structures.ApplyTier(w, dock);
        Assert.Equal(380, Structures.DockRepair(dock)!.Range);
        Assert.Equal(22, Structures.DockRepair(dock)!.Rate);
        Assert.Equal(0, Structures.LabSpeed(w, Faction.Klaed));
        var lab = SpawnStructure(w, Faction.Klaed, BuildableType.Lab, 1300, 2300);
        Assert.Equal(1, Structures.LabSpeed(w, Faction.Klaed));
        Structures.ApplyTier(w, lab);
        Assert.Equal(1.2, Structures.LabSpeed(w, Faction.Klaed), 6);
        Structures.ApplyTier(w, lab);
        Assert.Equal(1.35, Structures.LabSpeed(w, Faction.Klaed), 6);
    }

    [Fact]
    public void A_faster_laboratory_finishes_research_sooner()
    {
        double Took(int labLevel)
        {
            var w = Open(3);
            var lab = SpawnStructure(w, Faction.Klaed, BuildableType.Lab, 1300, 2300);
            for (var i = 1; i < labLevel; i++) Structures.ApplyTier(w, lab);
            Assert.True(Structures.StartResearch(w, Faction.Klaed, TechId.Weapons).Ok);
            var t = 0.0;
            while (w.Factions[Faction.Klaed].Research[TechId.Weapons] == 0 && t < 200)
            {
                Structures.UpdateResearch(w, Step);
                t += Step;
            }
            return t;
        }
        Assert.True(Took(3) < Took(1) * 0.8);
    }

    [Fact]
    public void A_doctrine_comes_once_from_station_level_three()
    {
        var w = Open(2);
        Assert.Equal("Station niveau 3 requise", Structures.CanChooseDoctrine(w, Faction.Klaed, StationDoctrine.Fortress).Reason);
        Upgrade(w, Faction.Klaed);
        Assert.True(Structures.ChooseDoctrine(w, Faction.Klaed, StationDoctrine.Arsenal).Ok);
        Assert.Equal("Doctrine déjà choisie", Structures.CanChooseDoctrine(w, Faction.Klaed, StationDoctrine.Trade).Reason);
        Assert.Equal(StationDoctrine.Arsenal, w.Factions[Faction.Klaed].Doctrine);
        // Its part, on the station's corner: a second shipyard.
        var station = StationOf(w, Faction.Klaed)!;
        Assert.Equal(2, ChildrenOf(w, station.Id).Count(p => p.Type == Ids.Of(HardpointRole.Shipyard)));
    }

    [Fact]
    public void A_fortress_holds_better_and_pays_less_for_its_platforms()
    {
        var w = Open(3);
        var station = StationOf(w, Faction.Klaed)!;
        var (shield, regen) = (station.MaxShield, station.ShieldRegen);
        var turret = ChildrenOf(w, station.Id).First(p => p.Weapons.Count > 0);
        var reach = turret.Range;
        Assert.True(Structures.ChooseDoctrine(w, Faction.Klaed, StationDoctrine.Fortress).Ok);
        Assert.Equal(shield * StationDoctrines.FortressShield, station.MaxShield, 3);
        Assert.Equal(regen * StationDoctrines.FortressRegen, station.ShieldRegen, 3);
        Assert.Equal(reach * StationDoctrines.FortressRange, turret.Range, 3);
        Assert.Equal(Js.Round(Buildables.Defs[BuildableType.Platform].Cost * StationDoctrines.FortressPlatformCost), Structures.BuildCost(w, Faction.Klaed, BuildableType.Platform));
        Assert.Equal(Buildables.Defs[BuildableType.Mine].Cost, Structures.BuildCost(w, Faction.Klaed, BuildableType.Mine));
        // The next level keeps the fortress's shield.
        Upgrade(w, Faction.Klaed);
        Assert.Equal(Station.Levels[3].Shield * ShieldMult(w, Faction.Klaed) * StationDoctrines.FortressShield, station.MaxShield, 3);
        // And a cancelled platform refunds what it cost.
        var credits = w.Factions[Faction.Klaed].Credits;
        Assert.True(Structures.PlaceStructure(w, Faction.Klaed, BuildableType.Platform, 1350, 1650).Ok);
        var site = w.Entities.Last(e => e.Type == "platform");
        Structures.CancelConstruction(w, Faction.Klaed, site.Id);
        Assert.Equal(credits, w.Factions[Faction.Klaed].Credits);
    }

    [Fact]
    public void An_arsenal_builds_large_ships_faster_and_cheaper()
    {
        var w = Open(3);
        var price = Structures.ShipCost(w, Faction.Klaed, ShipClass.Dreadnought);
        Assert.True(Structures.ChooseDoctrine(w, Faction.Klaed, StationDoctrine.Arsenal).Ok);
        Assert.Equal(Js.Round(price * StationDoctrines.ArsenalLargeCost), Structures.ShipCost(w, Faction.Klaed, ShipClass.Dreadnought));
        Assert.Equal(Ships.Cost(ShipClass.Frigate, Faction.Klaed), Structures.ShipCost(w, Faction.Klaed, ShipClass.Frigate));
        Assert.True(Structures.EnqueueShip(w, Faction.Klaed, ShipClass.Frigate).Ok);
        var item = w.Factions[Faction.Klaed].Queue[^1];
        Assert.True(item.Total < Ships.Defs[ShipClass.Frigate].BuildTime * 0.81);
    }

    [Fact]
    public void A_trading_post_earns_more_from_its_station_its_mines_and_its_kills()
    {
        var w = Open(3);
        SpawnStructure(w, Faction.Klaed, BuildableType.Mine, 1300, 2000);
        var before = Structures.IncomeRate(w, Faction.Klaed);
        Assert.True(Structures.ChooseDoctrine(w, Faction.Klaed, StationDoctrine.Trade).Ok);
        // The station's level 3 (10) and 5 more, the mine's 8 a quarter more.
        Assert.Equal(before + StationDoctrines.TradeIncome + 8 * 0.25, Structures.IncomeRate(w, Faction.Klaed), 6);
        var f = w.Factions[Faction.Klaed];
        var prey = SpawnShip(w, Faction.Nairan, ShipClass.Frigate, 3000, 2000);
        var credits = f.Credits;
        prey.LastHitBy = Faction.Klaed;
        prey.Hull = 0;
        RemoveDead(w);
        Assert.Equal(Js.Round(BountyOf(prey) * StationDoctrines.TradeBounty / KillShare), f.Credits - credits);
    }

    [Fact]
    public void A_selection_takes_its_levels_in_order_while_the_credits_last()
    {
        var w = Open(3, credits: 0);
        var platforms = Enumerable.Range(0, 3).Select(i => SpawnStructure(w, Faction.Klaed, BuildableType.Platform, 1300 + i * 120, 2400)).ToList();
        var ids = platforms.Select(p => p.Id).Prepend(StationOf(w, Faction.Klaed)!.Id).ToArray();
        var f = w.Factions[Faction.Klaed];
        // Two platforms' levels and not the station's, far dearer, nor the third.
        var level = Buildables.Defs[BuildableType.Platform].Tiers![0].Cost;
        f.Credits = 2 * level + 100;
        var (ready, paid, cost) = Structures.PlanUpgrades(w, Faction.Klaed, ids);
        Assert.Equal((4, 2, 2 * level), (ready, paid, cost));
        Assert.True(Commands.Apply(w, Faction.Klaed, new Command.UpgradeStructures(ids)).Ok);
        Assert.Equal(100, f.Credits);
        Assert.Equal(2, f.BuildQueue.Count(q => q.Kind == QueueKind.Tier));
        Assert.DoesNotContain(f.BuildQueue, q => q.Kind == QueueKind.Upgrade);
        Assert.False(Commands.Apply(w, Faction.Klaed, new Command.UpgradeStructures([platforms[0].Id])).Ok);
    }

    [Fact]
    public void The_next_level_shows_what_it_brings()
    {
        var w = Open(2);
        var p = LevelPreviews.Station(w, Faction.Klaed)!;
        Assert.Equal(3, p.Level);
        Assert.Equal(Station.Levels[2].UpgradeCost, p.Cost);
        Assert.Contains(p.Gains, g => g is { Label: "Revenu", Before: "8", After: "10" });
        Assert.Contains("Cuirassé", p.Unlocks);
        Assert.DoesNotContain("Titan", p.Unlocks);
        Assert.Contains("Canon ionique", p.Unlocks);
        Assert.Contains("Recherche niveau 3", p.Unlocks);
        Assert.Contains("Doctrine de la station", p.Unlocks);
        Assert.Contains("Plateforme de défense niveau 4", p.Unlocks);
        Assert.Contains(("Tourelle lourde", 2), p.Parts);
        var mine = SpawnStructure(w, Faction.Klaed, BuildableType.Mine, 1300, 2000);
        Assert.Contains(LevelPreviews.Tier(w, mine)!.Gains, g => g is { Label: "Revenu", Before: "8", After: "11" });
        Assert.Null(LevelPreviews.Station(Open(5), Faction.Klaed));
    }

    [Fact]
    public void A_campaign_planet_s_citadel_shows_what_it_opens()
    {
        var p = LevelPreviews.StationAt(Faction.Nairan, 4)!;
        Assert.Equal(5, p.Level);
        Assert.Contains("Lance stellaire", p.Unlocks);
        Assert.Contains("Recherche niveau 5", p.Unlocks);
        Assert.Contains("Bouclier de siège", p.Unlocks);
        Assert.Contains(p.Gains, g => g is { Label: "Revenu", Before: "14", After: "18" });
        Assert.Null(LevelPreviews.StationAt(Faction.Nairan, 0));
        Assert.Null(LevelPreviews.StationAt(Faction.Nairan, 5));
    }

    [Fact]
    public void Each_side_s_doctrine_and_levels_under_way_reach_every_player()
    {
        var w = Open(3);
        Structures.ChooseDoctrine(w, Faction.Klaed, StationDoctrine.Trade);
        Assert.True(Structures.EnqueueUpgrade(w, Faction.Klaed).Ok);
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms)) Snapshot.Write(w, Faction.Nairan, bw, null);
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica);
        Assert.Equal(StationDoctrine.Trade, replica.Factions[Faction.Klaed].Doctrine);
        Assert.Single(replica.Factions[Faction.Klaed].BuildQueue);
    }

    [Theory]
    [InlineData(Personality.Defensive, StationDoctrine.Fortress)]
    [InlineData(Personality.Aggressive, StationDoctrine.Arsenal)]
    [InlineData(Personality.Economic, StationDoctrine.Trade)]
    public void The_AI_picks_its_doctrine_by_its_personality(Personality personality, StationDoctrine doctrine)
    {
        var w = CreateWorld(6000, 4000);
        AddFaction(w, Faction.Klaed, 0, ai: true).AI!.Personality = personality;
        AddFaction(w, Faction.Nairan, 0);
        SpawnStation(w, Faction.Klaed, 1000, 2000, 3);
        SpawnStation(w, Faction.Nairan, 5000, 2000);
        Ai.UpdateAI(w, 10);
        Assert.Equal(doctrine, w.Factions[Faction.Klaed].Doctrine);
    }
}
