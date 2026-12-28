// A galaxy's save is written field by field (GalaxySave.Serialize copies each piece of Galaxy into
// SavedGalaxy, then Restore copies it back): a field added to Galaxy and forgotten there is lost at
// every save, and no feature test notices unless it looks at that very field. This one lists what
// Galaxy holds that the save does not, and wants that list to be the one below.
using System.Reflection;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class GalaxyStateCoverageTests
{
    /// <summary>
    /// What a save leaves out, on purpose. Battles: a fleet is saved out of its battle (Serialize clears
    /// its BattleId), so none is saved. Events: what happened since the screens last looked (a capture,
    /// a battle begun), read once and never kept. DiploChanges: a counter after which an AI works its
    /// answers out again ("Not saved" where it is declared). LastBargain: bargains are numbered again as they are read (Galaxies.SaneBargains).
    /// Tutorial: the tutorial's galaxy is never saved.
    /// </summary>
    static readonly string[] NotSaved = ["Battles", "DiploChanges", "Events", "LastBargain", "Tutorial"];

    [Fact]
    public void Every_field_of_a_galaxy_is_saved_or_known_not_to_be()
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var saved = typeof(GalaxySave).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Single(t => t.Name == "SavedGalaxy")
            .GetFields(all).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
        var state = typeof(Galaxy).GetFields(all).Where(f => !f.Name.Contains('<')).Select(f => f.Name)
            .Concat(typeof(Galaxy).GetProperties(all).Where(p => p.CanWrite).Select(p => p.Name))
            .Distinct().ToList();
        var left = state.Where(n => !saved.Contains(n.ToLowerInvariant().TrimStart('_'))).Order().ToList();
        Assert.True(left.SequenceEqual(NotSaved.Order()),
            $"Galaxy fields the save leaves out: {string.Join(", ", left)}. Save a new one (SavedGalaxy, Serialize, Restore), or name it in NotSaved with the reason.");
    }
}
