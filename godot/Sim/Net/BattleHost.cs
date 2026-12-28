// The host's side of a battle played over the network (not in the web version). Whoever steps
// the world (the battle screen of a host who plays, or a dedicated server) calls BeforeStep
// before each step, then once a frame Collect, before the view clears the events, and Tick.
namespace SandboxShip.Sim.Net;

/// <summary>
/// Serves the remote players of a battle: their commands wait for the start of the next step,
/// in the order they came, and those refused are answered; each player gets, Protocol.Rate
/// times a second, a snapshot of what its team sees with the events since the last one, written
/// against the last one it acknowledged (Acked), less often when snapshots grow past its
/// Budget, and the events it must not miss apart, reliably
/// (News); a player who leaves hands its side to the AI. A campaign battle also has players
/// who only watch it, through the eyes of one of its sides.
/// </summary>
public sealed class BattleHost(World world, Action<int, Message> send)
{
    /// <summary>
    /// Bytes a second a player gets at most, before compression. A duel stays far below it at
    /// every snapshot (deltas of a few hundred bytes); so nearly does a huge battle, 13 KB a delta
    /// against 46 KB whole, which a home connection can carry for several players. A whole
    /// snapshot (the first, or after a long loss) waits its share of the budget.
    /// </summary>
    public const double Budget = 256 * 1024;

    static readonly Result Watching = Result.Fail("Tu regardes la bataille");

    sealed class Remote(Side side, DelayedSink<Command> sink, bool watches)
    {
        public readonly Side Side = side;
        /// <summary>Only watches, through the eyes of Side: its orders are refused.</summary>
        public readonly bool Watches = watches;
        /// <summary>A spectator who sees everything, fog or not: its snapshots are written as if there were none.</summary>
        public bool All;
        public readonly DelayedSink<Command> Sink = sink;
        /// <summary>How fast its orders are taken: a flood is left out.</summary>
        public readonly OrderPace Pace = new();
        public readonly List<SimEvent> Events = [];
        /// <summary>The snapshots sent, baselines of the next ones once acknowledged.</summary>
        public readonly SnapshotFrames Frames = new();
        public long Bytes;
        /// <summary>Seconds until this player's next snapshot.</summary>
        public double Wait;
        /// <summary>It has the battle over time, sent once the battle was decided.</summary>
        public bool Recorded;
    }

    readonly Dictionary<int, Remote> remotes = [];
    readonly MemoryStream news = new();
    /// <summary>The battle over time, written once it is closed, for every player.</summary>
    byte[]? record;
    readonly System.Diagnostics.Stopwatch clock = new();

    /// <summary>Snapshots written so far, and the time spent writing them, in milliseconds.</summary>
    public int Snapshots { get; private set; }
    /// <summary>Parts sent so far, a packet each.</summary>
    public int Parts { get; private set; }
    public double WriteMs => clock.Elapsed.TotalMilliseconds;

    public World World => world;
    public IEnumerable<int> Peers => remotes.Keys;
    /// <summary>The peers who play a side, spectators left out.</summary>
    public IEnumerable<int> Players => remotes.Where(r => !r.Value.Watches).Select(r => r.Key);

    /// <summary>A remote player's side has just given up the battle (Command.Surrender, applied): who, for the session to say so.</summary>
    public Action<int>? Surrendered { get; set; }

    /// <summary>A remote player, on the side its seat plays; or one who `watches` the battle as that side's team sees it.</summary>
    public void Add(int peer, Side side, bool watches = false) =>
        remotes[peer] = new Remote(side, new DelayedSink<Command>(c =>
        {
            if (watches) return Watching;
            var result = Commands.Apply(world, side, c);
            if (result.Ok && c is Command.Surrender) Surrendered?.Invoke(peer);
            return result;
        }), watches)
    {
        // Players take turns, a frame apart: their snapshots are not all written in the same frame.
        Wait = remotes.Count * Steps.Step % (1 / Protocol.Rate),
    };

    public Side? SideOf(int peer) => remotes.TryGetValue(peer, out var r) ? r.Side : null;

    /// <summary>
    /// A spectator's view: through the eyes of `side`, or (all) of every side, without fog. Its
    /// snapshots start over, the next one whole; what one who plays sees does not change.
    /// </summary>
    public void View(int peer, Side side, bool all)
    {
        if (!remotes.TryGetValue(peer, out var r) || !r.Watches) return;
        remotes[peer] = new Remote(side, r.Sink, true) { All = all, Wait = r.Wait };
    }

    /// <summary>Bytes of snapshots sent to a player so far.</summary>
    public long BytesTo(int peer) => remotes.TryGetValue(peer, out var r) ? r.Bytes : 0;

    /// <summary>A player's command, for the next step; from a peer not (or no longer) in the battle, nothing.</summary>
    public void Receive(int peer, Command c)
    {
        if (!remotes.TryGetValue(peer, out var r) || !r.Pace.Take(c is Command.PilotInput, r.Sink.Pending)) return;
        // Each hand input replaces all of the last one, and OrderPace does not count them: only the
        // latest waits, so a flood of them neither works the host nor fills its replay log.
        if (c is Command.PilotInput) r.Sink.Forget(waiting => waiting is Command.PilotInput);
        r.Sink.Send(c);
    }

    /// <summary>A player read one of its snapshots: the next ones are written against it.</summary>
    public void Acked(int peer, int snapshot)
    {
        if (remotes.TryGetValue(peer, out var r)) r.Frames.Ack(snapshot);
    }

    /// <summary>Applies the commands that came since the last step, each player's in order, and tells each player those refused.</summary>
    public void BeforeStep()
    {
        foreach (var (peer, r) in remotes)
        {
            if (r.Sink.Pending == 0) continue;
            foreach (var result in r.Sink.Flush()) if (!result.Ok) send(peer, new Message.Refused(result.Reason));
        }
    }

    /// <summary>Keeps this frame's events for each player's next snapshot: the world's own are cleared by whoever shows them.</summary>
    public void Collect()
    {
        if (world.Events.Count == 0) return;
        foreach (var r in remotes.Values) r.Events.AddRange(world.Events);
    }

    /// <summary>Real time goes by: each player whose snapshot is due gets one.</summary>
    public void Tick(double dt)
    {
        foreach (var (peer, r) in remotes)
        {
            if (r.Pace.Refill(dt)) send(peer, new Message.Refused(OrderPace.TooMany));
            r.Wait -= dt;
            // A millisecond early is on time: three frames at 60 images a second add up to a hair under 1/20 s.
            if (r.Wait > 0.001) continue;
            var bytes = SendSnapshot(peer, r);
            // Late by more than a snapshot (a long frame): one now, not a burst after it.
            r.Wait = Math.Max(r.Wait, -1 / Protocol.Rate) + Math.Max(1 / Protocol.Rate, bytes / Budget);
        }
    }

    /// <summary>
    /// A snapshot to a player now, with the events since its last one, those it must not miss
    /// sent first, apart and reliably; then the snapshot in parts, one a packet (SnapshotParts.cs).
    /// Its size, all parts together.
    /// </summary>
    int SendSnapshot(int peer, Remote r)
    {
        clock.Start();
        news.SetLength(0);
        // Seeing everything is seeing without fog, for the time of this snapshot: between two steps, nothing else reads it.
        var fog = world.Fog;
        if (r.All) world.Fog = false;
        List<byte[]> parts;
        try
        {
            using var v = new BinaryWriter(news, System.Text.Encoding.UTF8, true);
            parts = Snapshot.WriteParts(world, r.Side, r.Events, v, r.Frames);
        }
        finally
        {
            world.Fog = fog;
        }
        clock.Stop();
        Snapshots++;
        Parts += parts.Count;
        var bytes = parts.Sum(p => p.Length);
        r.Bytes += bytes;
        r.Events.Clear();
        // The battle over time, once it is decided: before the events that end it, on the same
        // reliable channel, so that the end screen has it when it opens.
        if (!r.Recorded && world.History is { Closed: true } history)
        {
            r.Recorded = true;
            send(peer, new Message.Record(record ??= BattleHistory.Bytes(history)));
        }
        // A count of none is a single byte.
        if (news.Length > 1) send(peer, new Message.News(news.ToArray()));
        foreach (var p in parts) send(peer, new Message.State(p));
        return bytes;
    }

    /// <summary>
    /// A player who left comes back to its side: the AI that held it lets go, and the player is
    /// served again, its first snapshot whole.
    /// </summary>
    public void Return(int peer, Side side)
    {
        if (world.Factions.TryGetValue(side, out var f)) f.AI = null;
        Add(peer, side);
    }

    /// <summary>A player left: the AI plays its side from now on, its hand-flown ship given back first.</summary>
    public void Drop(int peer)
    {
        if (Remove(peer) is not Side side || !world.Factions.TryGetValue(side, out var f)) return;
        f.AI ??= Worlds.NewAI();
        f.AutoAbilities = true;
        f.ManualAbilities = 0;
    }

    /// <summary>Stops serving a player, its hand-flown ship given back; the side it played, null if none or if it only watched.</summary>
    public Side? Remove(int peer)
    {
        if (!remotes.Remove(peer, out var r) || r.Watches) return null;
        foreach (var e in world.Entities.Where(e => e.Side == r.Side && e.Pilot is not null).ToList()) Commands.Apply(world, r.Side, new Command.StopPilot(e.Id));
        return r.Side;
    }
}
