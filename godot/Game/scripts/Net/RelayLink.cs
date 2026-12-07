// A connection to the online server (Sim/Net/Relay.cs): ENet, compressed as a game's, polled by
// hand. Its first frame goes as soon as it is up: List for the multiplayer screen (MasterList),
// Open for a host (RelayTransport) or a dedicated server (MasterListing), Join for a player.
using Godot;
using SandboxShip.Sim.Net;

namespace SandboxShip.Network;

public sealed class RelayLink
{
    readonly ENetConnection host;
    /// <summary>Null while the server's name is looked up.</summary>
    ENetPacketPeer? server;
    readonly RelayFrame hello;
    readonly int port;
    int lookup = (int)IP.ResolverInvalidId;
    bool closed;

    /// <summary>The server's address, as given.</summary>
    public string Address { get; }
    /// <summary>Connected to the server.</summary>
    public bool Up { get; private set; }
    /// <summary>The connection failed, broke, or was closed: it does not come back.</summary>
    public bool Down { get; private set; }
    /// <summary>What the server said last on closing it, or why its words could not be read.</summary>
    public string? Problem { get; private set; }
    /// <summary>Seconds before a link's round trip means something (Relay.PingSettle).</summary>
    public const double Settle = Relay.PingSettle;

    ulong upAt;

    /// <summary>The round trip to the server, in ms, as ENet measures it; -1 until it settles.</summary>
    public int Ping => Up && Time.GetTicksMsec() - upAt >= Settle * 1000 ? (int)server!.GetStatistic(ENetPacketPeer.PeerStatistic.RoundTripTime) : -1;

    RelayLink(ENetConnection host, string address, int port, RelayFrame hello) => (this.host, Address, this.port, this.hello) = (host, address, port, hello);

    /// <summary>
    /// Starts connecting to the server at "host:port", saying `hello` once up; with room for
    /// `straight` connections besides, that others open toward the same socket (see Punch); null
    /// with the reason when it cannot start.
    /// </summary>
    public static RelayLink? Open(string address, RelayFrame hello, out string? error, int straight = 0)
    {
        var (name, port) = Relay.Address(address, Relay.DefaultPort);
        error = name.Length == 0 ? "Aucun serveur en ligne : son adresse se règle dans les options." : null;
        if (error is not null) return null;
        var host = new ENetConnection();
        var err = host.CreateHost(1 + straight, Relay.Channels);
        if (err != Error.Ok)
        {
            error = $"Connexion impossible ({err}).";
            return null;
        }
        host.Compress(ENetConnection.CompressionMode.Zstd);
        var link = new RelayLink(host, address, port, hello);
        if (name.IsValidIPAddress()) link.Dial(name);
        // A name is looked up aside: asked for here, a DNS that does not answer froze the game ten
        // seconds at every try.
        else
        {
            Sweep();
            link.lookup = IP.ResolveHostnameQueueItem(name);
        }
        if (link.server is not null || link.lookup != (int)IP.ResolverInvalidId) return link;
        error = link.Problem ?? $"Connexion impossible ({address}).";
        link.Close();
        return null;
    }

    void Dial(string ip)
    {
        server = host.ConnectToHost(ip, port, Relay.Channels);
        if (server is null)
        {
            Problem = $"Adresse du serveur en ligne introuvable ({Address}).";
            return;
        }
        // A server that does not answer is said so within seconds, not after ENet's half minute; an
        // idle link pings often enough for its round trip to settle in seconds (ENet starts it at 500 ms).
        server.SetTimeout(32, 3000, 8000);
        server.PingInterval(100);
    }

    /// <summary>Whether the server is being connected to; false while its name is looked up, or once that failed (Down).</summary>
    bool Dialed()
    {
        if (server is not null) return true;
        var status = IP.GetResolveItemStatus(lookup);
        if (status == IP.ResolverStatus.Waiting) return false;
        var ip = status == IP.ResolverStatus.Done ? IP.GetResolveItemAddress(lookup) : "";
        Forget();
        if (ip.Length > 0) Dial(ip);
        else Problem = $"Adresse du serveur en ligne introuvable ({Address}).";
        if (server is not null) return true;
        Close();
        return false;
    }

    /// <summary>
    /// Lookups let go while the resolver still works on them: erased then, their slot is reused and
    /// the old name's answer lands in the next lookup. They are erased once they are done.
    /// </summary>
    static readonly List<int> Abandoned = [];

    void Forget()
    {
        if (lookup == (int)IP.ResolverInvalidId) return;
        if (IP.GetResolveItemStatus(lookup) == IP.ResolverStatus.Waiting) Abandoned.Add(lookup);
        else IP.EraseResolveItem(lookup);
        lookup = (int)IP.ResolverInvalidId;
    }

    static void Sweep() => Abandoned.RemoveAll(id =>
    {
        if (IP.GetResolveItemStatus(id) == IP.ResolverStatus.Waiting) return false;
        IP.EraseResolveItem(id);
        return true;
    });

    /// <summary>
    /// Takes what came, in order, until nothing waits or the link is closed under it: the
    /// server's frames for `got`; on the straight connections, one that `came` (with its
    /// connection's data), what one sent (`straight`), one that `went`.
    /// </summary>
    public void Poll(Action<RelayFrame> got, Action<ENetPacketPeer, int>? came = null, Action<ENetPacketPeer, byte[]>? straight = null,
        Action<ENetPacketPeer>? went = null)
    {
        if (closed || Down || !Dialed()) return;
        while (!closed && !Down)
        {
            var e = host.Service();
            var type = (ENetConnection.EventType)e[0].AsInt32();
            if (type is ENetConnection.EventType.Connect or ENetConnection.EventType.Receive or ENetConnection.EventType.Disconnect
                && e[1].AsGodotObject() is ENetPacketPeer other && other.GetInstanceId() != server!.GetInstanceId())
            {
                if (type == ENetConnection.EventType.Connect) came?.Invoke(other, e[2].AsInt32());
                else if (type == ENetConnection.EventType.Receive)
                {
                    var payload = other.GetPacket();
                    straight?.Invoke(other, payload);
                }
                else went?.Invoke(other);
                continue;
            }
            switch (type)
            {
                case ENetConnection.EventType.None: return;
                case ENetConnection.EventType.Connect:
                    (Up, upAt) = (true, Time.GetTicksMsec());
                    Send(hello);
                    break;
                case ENetConnection.EventType.Receive:
                    var bytes = server!.GetPacket();
                    RelayFrame f;
                    try
                    {
                        f = Relay.Decode(bytes);
                    }
                    catch (Exception x) when (x is InvalidDataException or EndOfStreamException)
                    {
                        Problem = $"Réponse illisible du serveur en ligne : {x.Message}";
                        Close();
                        return;
                    }
                    if (f is RelayFrame.Closed c) Problem = c.Reason;
                    got(f);
                    break;
                default:
                    (Up, Down) = (false, true);
                    return;
            }
        }
    }

    /// <summary>A frame to the server: reliable on channel 0, or unreliable on channel 1, as Godot's ENet peer sends a game's messages.</summary>
    public void Send(RelayFrame f, bool reliable = true)
    {
        if (!Up || closed) return;
        server!.Send(reliable ? 0 : 1, Relay.Encode(f), reliable ? Relay.Reliable : Relay.UnreliableFragment);
    }

    public double PopSentBytes() => closed ? 0 : host.PopStatistic(ENetConnection.HostStatistic.SentData);

    static readonly byte[] PunchBytes = "SSHP"u8.ToArray();

    /// <summary>
    /// A few bytes to `address:port` from this link's socket, which ENet on the other end drops:
    /// they open the way out through this machine's box, toward one doing the same.
    /// </summary>
    public void Punch(string address, int port)
    {
        if (!closed) host.SocketSend(address, port, PunchBytes);
    }

    /// <summary>Sends what waits, says goodbye at once, and lets the connection go.</summary>
    public void Close()
    {
        if (closed) return;
        closed = true;
        Forget();
        host.Flush();
        if (server?.IsActive() == true) server.PeerDisconnectNow();
        host.Destroy();
        (Up, Down) = (false, true);
    }
}
