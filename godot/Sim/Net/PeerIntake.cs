namespace SandboxShip.Sim.Net;

public sealed class FloodException() : Exception(PeerIntake.TooMuch);

public sealed class PeerIntake
{
    public const double PacketsPerSecond = 1000, PacketsAtOnce = 4000;
    public const double BytesPerSecond = 256 << 10, BytesAtOnce = 2 << 20;
    public const string TooMuch = "Débit trop élevé : l'hôte ferme la liaison.";

    double packets = PacketsAtOnce, bytes = BytesAtOnce, at = double.NaN;

    public bool Flooded { get; private set; }

    public bool Take(int size, double now)
    {
        if (Flooded) return false;
        var elapsed = double.IsNaN(at) ? 0 : Math.Max(0, now - at);
        at = now;
        packets = Math.Min(PacketsAtOnce, packets + elapsed * PacketsPerSecond) - 1;
        bytes = Math.Min(BytesAtOnce, bytes + elapsed * BytesPerSecond) - size;
        Flooded = packets < 0 || bytes < 0;
        return !Flooded;
    }
}
