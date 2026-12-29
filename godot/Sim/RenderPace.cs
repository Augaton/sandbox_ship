namespace SandboxShip.Sim;

public sealed class RenderPace
{
    public static readonly double[] Shares = [1, 0.85, 0.75, 0.67, 0.59, 0.5];
    public const int Window = 30, Settle = 8, Calm = 4, Longest = 64;
    const int Unmeasured = 3;
    const double Tight = 0.92, Aim = 0.85, Loose = 0.75;

    int level, skip = Settle, frames, calm, patience = Calm;
    double sum;
    bool raised;

    public double Share => Shares[level];

    public static double Budget(int cap) => 1000.0 / (cap > 0 ? Math.Min(60, cap) : 60);

    public void Reset()
    {
        (level, skip, frames, calm, patience, sum, raised) = (0, Settle, 0, 0, Calm, 0, false);
    }

    public void Frame(double ms, double budget)
    {
        if (skip > 0)
        {
            skip--;
            return;
        }
        if (!double.IsFinite(ms) || ms < 0) return;
        sum += ms;
        if (++frames < Window) return;
        var cost = sum / frames;
        (sum, frames) = (0, 0);
        if (cost <= 0) Move(Unmeasured);
        else if (cost > budget * Tight) Lower(cost, budget);
        else if (level > 0 && After(cost, level - 1) < budget * Loose) Raise();
        else calm = 0;
    }

    double After(double cost, int to) => cost * Shares[to] * Shares[to] / (Share * Share);

    void Lower(double cost, double budget)
    {
        if (raised) patience = Math.Min(Longest, patience * 2);
        raised = false;
        calm = 0;
        var to = Math.Min(level + 1, Shares.Length - 1);
        while (to < Shares.Length - 1 && After(cost, to) > budget * Aim) to++;
        Move(to);
    }

    void Raise()
    {
        if (++calm < patience) return;
        calm = 0;
        raised = true;
        Move(level - 1);
    }

    void Move(int to)
    {
        if (to == level) return;
        level = to;
        skip = Settle;
    }
}
