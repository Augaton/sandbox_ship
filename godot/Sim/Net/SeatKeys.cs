using System.Security.Cryptography;
using System.Text;

namespace SandboxShip.Sim.Net;

public sealed class SeatKeys
{
    public const int Length = 32;

    readonly Dictionary<int, string> issued = [];
    readonly Dictionary<string, (int Seat, string Key)> away = [];

    public string Issue(int peer) => issued[peer] = RandomNumberGenerator.GetHexString(Length, true);

    public void Forget(int peer) => issued.Remove(peer);

    public void Left(int peer, string name, int seat)
    {
        if (issued.Remove(peer, out var key)) away[name] = (seat, key);
    }

    public bool Waits(string name) => away.ContainsKey(name);

    public (string Name, int Seat)? Find(string key)
    {
        if (key.Length != Length) return null;
        var asked = Encoding.UTF8.GetBytes(key);
        foreach (var (name, a) in away)
        {
            if (CryptographicOperations.FixedTimeEquals(asked, Encoding.UTF8.GetBytes(a.Key))) return (name, a.Seat);
        }
        return null;
    }

    public void Returned(string name) => away.Remove(name);

    public void Clear() => away.Clear();
}
