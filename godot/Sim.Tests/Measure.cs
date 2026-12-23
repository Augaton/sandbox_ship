// A measurement, not a regression test: it plays whole battles or campaigns to print numbers, and
// only runs when its environment variable is set (BALANCE=1, CAMPAIGN=1…). Otherwise it is skipped
// and says so, instead of passing without having run anything.
using Xunit;

namespace SandboxShip.Sim.Tests;

public sealed class MeasureAttribute : FactAttribute
{
    public MeasureAttribute(string variable)
    {
        if (Environment.GetEnvironmentVariable(variable) is null) Skip = $"mesure : à lancer avec {variable}=1";
    }
}
