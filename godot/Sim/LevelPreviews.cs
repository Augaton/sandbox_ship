// What the next level of the station, or of a building, brings: shown over the button that buys
// it. Everything comes from the data (Station.Levels, the tiers, what each class, hero and
// building asks of the station), so that a new one shows by itself. The texts stay apart, each a
// word or a name of the game, for the view to translate one by one before it joins them.
using System.Globalization;
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

/// <summary>A figure that changes with the level: its name, before and after (whole numbers), and its unit.</summary>
public sealed record LevelGain(string Label, string Before, string After, string Unit = "");

/// <summary>
/// A level to buy: which, its price and time, the figures it raises, the parts it adds (a name and
/// how many), and what it opens (names of classes, heroes, buildings, levels and abilities).
/// </summary>
public sealed record LevelPreview(int Level, double Cost, double Time, IReadOnlyList<LevelGain> Gains, IReadOnlyList<(string Name, int Count)> Parts, IReadOnlyList<string> Unlocks);

public static class LevelPreviews
{
    static string Whole(double v) => Math.Round(v).ToString(CultureInfo.InvariantCulture);

    /// <summary>The station's next level for a side; null without a station or at its last level.</summary>
    public static LevelPreview? Station(World world, Side side)
    {
        var station = StationOf(world, side);
        if (station is null || !world.Factions.TryGetValue(side, out var f) || station.Level >= Data.Station.Levels.Count) return null;
        var hull = HullMult(world, side);
        return StationFrom(station.Level, f.Race, l => Structures.StationIncomeAt(f, l), l => Data.Station.Levels[l - 1].Hull * hull, l => Structures.StationShieldAt(world, side, l));
    }

    /// <summary>
    /// A campaign planet's station from level `from` to the next, for a race: the levels' own
    /// figures, research and doctrine being the battle's. Null from level 0 (no station) or the last.
    /// </summary>
    public static LevelPreview? StationAt(Faction race, int from) =>
        from < 1 || from >= Data.Station.Levels.Count ? null
            : StationFrom(from, race, l => Data.Station.Levels[l - 1].Income, l => Data.Station.Levels[l - 1].Hull, l => (Data.Station.Levels[l - 1].Shield, Data.Station.Levels[l - 1].ShieldRegen));

    static LevelPreview StationFrom(int from, Faction race, Func<int, double> income, Func<int, double> hull, Func<int, (double Shield, double Regen)> shield)
    {
        var to = from + 1;
        var next = Data.Station.Levels[to - 1];
        var (shieldFrom, regenFrom) = shield(from);
        var (shieldTo, regenTo) = shield(to);
        List<LevelGain> gains =
        [
            new("Revenu", Whole(income(from)), Whole(income(to)), " cr/s"),
            new("Coque", Whole(hull(from)), Whole(hull(to))),
            new("Bouclier", Whole(shieldFrom), Whole(shieldTo)),
            new("Régénération", Whole(regenFrom), Whole(regenTo), " /s"),
        ];
        var unlocks = new List<string>();
        unlocks.AddRange(Ships.All.Where(c => Ships.Defs[c].MinStationLevel == to && !Ships.Defs[c].FromHangar && Ships.Builds(race, c)).Select(c => Ships.Defs[c].Name));
        unlocks.AddRange(Heroes.Of(race).Where(h => h.MinStationLevel == to).Select(h => h.Name));
        unlocks.AddRange(Buildables.All.Where(b => Buildables.Defs[b].MinStationLevel == to && Buildables.Builds(race, b)).Select(b => Buildables.Defs[b].Name));
        foreach (var b in Buildables.All.Where(b => Buildables.Builds(race, b)))
        {
            var tiers = Buildables.Defs[b].Tiers ?? [];
            for (var i = 0; i < tiers.Count; i++)
            {
                // A building's level that asks for this station: "Laboratoire niveau 2".
                if (tiers[i].MinStationLevel == to && Buildables.Defs[b].MinStationLevel < to) unlocks.Add($"{Buildables.Defs[b].Name} niveau {i + 2}");
            }
        }
        if (Enumerable.Range(1, Techs.MaxLevel).Any(l => Techs.StationFor(l) == to && l > 1)) unlocks.Add($"Recherche niveau {to}");
        if (to == StationDoctrines.MinStationLevel) unlocks.Add("Doctrine de la station");
        if (to == Data.Station.SiegeLevel) unlocks.Add(Abilities.Defs[Data.Station.SiegeAbility].Name);
        return new LevelPreview(to, next.UpgradeCost, next.UpgradeTime, gains, PartsOf(next.Hardpoints), unlocks);
    }

    /// <summary>A building's next level; null for one without levels or at its last.</summary>
    public static LevelPreview? Tier(World world, Entity e)
    {
        if (e.Kind != EntityKind.Structure || !Ids.IsBuildable(e.Type, out var type)) return null;
        var def = Buildables.Defs[type];
        if (def.Tiers is not { } tiers || e.Level > tiers.Count) return null;
        var next = tiers[e.Level - 1];
        var now = e.Level > 1 ? tiers[e.Level - 2] : null;
        var (hull, shield) = (HullMult(world, e.Side), ShieldMult(world, e.Side));
        var gains = new List<LevelGain>
        {
            new("Coque", Whole((now?.Hull ?? def.Hull) * hull), Whole(next.Hull * hull)),
        };
        if (next.Shield > 0) gains.Add(new("Bouclier", Whole((now?.Shield ?? def.Shield) * shield), Whole(next.Shield * shield)));
        if (next.Income is double income) gains.Add(new("Revenu", Whole(now?.Income ?? def.Income), Whole(income), " cr/s"));
        if (next.Repair is { } repair && (now?.Repair ?? def.Repair) is { } was)
        {
            gains.Add(new("Réparation", Whole(was.Rate), Whole(repair.Rate), " /s"));
            gains.Add(new("Portée", Whole(was.Range), Whole(repair.Range)));
        }
        if (next.Research is double research) gains.Add(new("Recherche", $"+{Whole(((now?.Research ?? 1) - 1) * 100)}", $"+{Whole((research - 1) * 100)}", " %"));
        if (next.Zone is double zone) gains.Add(new("Zone", Whole(now?.Zone ?? def.Zone ?? 0), Whole(zone)));
        if (next.Weapons is { Count: > 0 } weapons)
        {
            var before = now?.Weapons ?? def.Weapons;
            var (reachFrom, reachTo) = (before.Count > 0 ? Data.Weapons.MaxRange(before) : 0, Data.Weapons.MaxRange(weapons));
            if (Math.Round(reachTo) != Math.Round(reachFrom)) gains.Add(new("Portée", Whole(reachFrom), Whole(reachTo)));
            if (weapons.Count != before.Count) gains.Add(new("Armes", Whole(before.Count), Whole(weapons.Count)));
            else if (before.Count > 0 && weapons[0].Cooldown < before[0].Cooldown) gains.Add(new("Recharge", Whole(before[0].Cooldown), Whole(weapons[0].Cooldown), " s"));
        }
        return new LevelPreview(e.Level + 1, Structures.TierCost(world, e, next), next.Time, gains, PartsOf(next.Hardpoints ?? []), []);
    }

    static List<(string Name, int Count)> PartsOf(IReadOnlyList<HardpointSlot> slots) =>
        [.. slots.GroupBy(s => s.Role).Select(g => (Hardpoints.Defs[g.Key].Name, g.Count()))];
}
