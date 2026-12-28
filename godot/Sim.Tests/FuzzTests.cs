// Bytes that come from the network or from a file, broken or forged (not in the web version):
// every reader refuses them with InvalidDataException or EndOfStreamException, never another
// exception that would bring a server or the game down, never in more than a moment, and never
// asking for memory far beyond what came. The cases are drawn from fixed seeds: the same each run.
using System.Diagnostics;
using System.Text;
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class FuzzTests
{
    /// <summary>Variations of each seed, per reader.</summary>
    const int Cases = 400;

    /// <summary>
    /// Variations of a valid input: cut short, bytes flipped, bytes put in, numbers made malformed
    /// (five bytes that never end a 7-bit number) or huge, and plain noise.
    /// </summary>
    internal static IEnumerable<byte[]> Mutations(byte[] seed, int salt)
    {
        var rng = new Random(seed.Length * 7919 + salt);
        for (var i = 0; i < Cases; i++)
        {
            var b = seed.ToList();
            switch (i % 6)
            {
                case 0:
                    b = [.. seed.Take(rng.Next(seed.Length + 1))];
                    break;
                case 1:
                    for (var k = rng.Next(1, 4); k > 0 && b.Count > 0; k--) b[rng.Next(b.Count)] = (byte)rng.Next(256);
                    break;
                case 2:
                    b.InsertRange(rng.Next(b.Count + 1), [.. Enumerable.Range(0, rng.Next(1, 8)).Select(_ => (byte)rng.Next(256))]);
                    break;
                case 3:
                    b.InsertRange(rng.Next(b.Count + 1), [0xFF, 0xFF, 0xFF, 0xFF, 0xFF]);
                    break;
                case 4:
                    b.InsertRange(rng.Next(b.Count + 1), [0xFF, 0xFF, 0xFF, 0x7F]);
                    break;
                default:
                    b = [.. Enumerable.Range(0, rng.Next(0, 64)).Select(_ => (byte)rng.Next(256))];
                    if (seed.Length > 0 && b.Count > 0) b[0] = seed[0];
                    break;
            }
            yield return [.. b];
        }
    }

    /// <summary>
    /// Reads every variation of every seed: a refusal is fine; any other exception, a read of more
    /// than a second twice in a row, or tens of megabytes allocated fail, with the input that did it.
    /// </summary>
    static void Survives(string what, IEnumerable<byte[]> seeds, Action<byte[]> read, Func<Exception, bool>? refusal = null)
    {
        refusal ??= e => e is InvalidDataException or EndOfStreamException;
        void Read(byte[] input)
        {
            try
            {
                read(input);
            }
            catch (Exception e) when (refusal(e))
            {
            }
            catch (Exception e)
            {
                Assert.Fail($"{what} : {e.GetType().Name} ({e.Message}) sur {Convert.ToHexString(input)}");
            }
        }
        var salt = 0;
        foreach (var seed in seeds)
        {
            foreach (var input in Mutations(seed, salt++))
            {
                var clock = Stopwatch.StartNew();
                var allocated = GC.GetAllocatedBytesForCurrentThread();
                Read(input);
                var used = GC.GetAllocatedBytesForCurrentThread() - allocated;
                // The clock is wall time: a machine busy elsewhere can stall one read past the
                // limit, so a slow read is timed again, and only a second slow one fails. A read
                // that really loops on a forged size stays slow both times.
                if (clock.Elapsed.TotalSeconds >= 1)
                {
                    clock.Restart();
                    Read(input);
                }
                Assert.True(clock.Elapsed.TotalSeconds < 1, $"{what} : {clock.Elapsed.TotalSeconds:F1} s sur {Convert.ToHexString(input)}");
                Assert.True(used < 64L << 20, $"{what} : {used >> 20} Mio alloués sur {input.Length} octets");
            }
        }
    }

    static readonly LanGame Game = new(Protocol.Version, "0.5.0", "Partie d'Aurélien", LobbyMode.Zones, 2, 6, 24680, false, true);

    static IEnumerable<RelayFrame> RelayFrames()
    {
        yield return new RelayFrame.List(Relay.Wire);
        yield return new RelayFrame.Open(Relay.Wire, Game, false, "");
        yield return new RelayFrame.Open(Relay.Wire, Game with { Dedicated = true }, true, "203.0.113.7");
        yield return new RelayFrame.Update(Game, true);
        yield return new RelayFrame.Join(Relay.Wire, 3, Protocol.Version, "0.5.0");
        yield return new RelayFrame.ToPlayer(2, [1, 2, 3, 4]);
        yield return new RelayFrame.ToHost([9, 8, 7]);
        yield return new RelayFrame.Kick(4);
        yield return new RelayFrame.Games([new OnlineGame(1, true, Game, false, "", 42), new OnlineGame(2, false, Game, true, "203.0.113.7:24680", -1)]);
        yield return new RelayFrame.Opened(7);
        yield return new RelayFrame.Joined();
        yield return new RelayFrame.Came(2);
        yield return new RelayFrame.Went(2);
        yield return new RelayFrame.FromPlayer(2, [5, 6]);
        yield return new RelayFrame.FromHost([5, 6, 7]);
        yield return new RelayFrame.Closed("Le serveur en ligne est complet.");
        yield return new RelayFrame.Meet(2, "198.51.100.4", 50123, 123456);
    }

    [Fact]
    public void Frames_for_and_from_the_online_server()
    {
        Survives("Relay.Decode", RelayFrames().Select(Relay.Encode), bytes => Relay.Decode(bytes));
    }

    [Fact]
    public void The_online_server_lets_go_of_any_frame_and_never_throws()
    {
        var sent = new List<(int To, byte[] Bytes)>();
        var dropped = new HashSet<int>();
        var hub = new RelayHub((to, bytes, _, _) => sent.Add((to, bytes)), c => dropped.Add(c), _ => -1, _ => { });
        var now = 0.0;
        var conn = 0;
        // A host with its game, a player in it, then every broken frame from a host, a player and a newcomer.
        hub.Connected(++conn, "203.0.113.1", now, 40000);
        hub.Received(conn, Relay.Encode(new RelayFrame.Open(Relay.Wire, Game, false, "")), 0, Relay.Reliable, now);
        var host = conn;
        hub.Connected(++conn, "203.0.113.2", now, 40001);
        hub.Received(conn, Relay.Encode(new RelayFrame.Join(Relay.Wire, 1, Game.Protocol, Game.Version)), 0, Relay.Reliable, now);
        var player = conn;
        foreach (var from in new[] { host, player, -1 })
        {
            var salt = from;
            foreach (var seed in RelayFrames().Select(Relay.Encode))
            {
                foreach (var input in Mutations(seed, salt++))
                {
                    var c = from;
                    if (c < 0)
                    {
                        c = ++conn;
                        hub.Connected(c, "198.51.100.9", now, 1);
                    }
                    now += 0.01;
                    hub.Received(c, input, input.Length % 2, input.Length % 3 == 0 ? Relay.Reliable : 0, now);
                    if (now % 1 < 0.01) hub.Tick(now);
                }
            }
        }
        Assert.NotEmpty(sent);
    }

    [Fact]
    public void Game_messages_between_a_host_and_its_players()
    {
        Survives("Protocol.Decode", ProtocolTests.Every().Select(Protocol.Encode), bytes => Protocol.Decode(bytes));
        Survives("Protocol.DecodeLanGame", [Protocol.Encode(Game)], bytes => Protocol.DecodeLanGame(bytes));
    }

    [Fact]
    public void Sealed_channels_their_handshakes_and_their_packets()
    {
        // No exception at all: what does not read is refused, or left out.
        static bool None(Exception _) => false;
        var open = GameLock.For(null);
        var host = SecureChannel.Host(open, out var offer);
        Survives("SecureChannel, offre", [offer], bytes => SecureChannel.Player(null).Take(bytes), None);
        var player = SecureChannel.Player(null);
        var answer = player.Take(offer).Reply!;
        Survives("SecureChannel, réponse", [answer], bytes => SecureChannel.Host(open, out _).Take(bytes), None);
        var accept = host.Take(answer).Reply!;
        Survives("SecureChannel, accord", [accept, [0xE4, 1]], bytes =>
        {
            var other = SecureChannel.Player(null);
            other.Take(offer);
            other.Take(bytes);
        }, None);
        player.Take(accept);
        var large = Protocol.Encode(new Message.State([.. Enumerable.Range(0, 4000).Select(i => (byte)(i % 13))]));
        Survives("SecureChannel, paquets", [host.Seal(Protocol.Encode(new Message.Notice("Bonjour")), true), host.Seal(large, false)], bytes => player.Open(bytes), None);
    }

    internal static World Battle(int seed)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Player = Faction.Klaed, Enemies = [Faction.Nairan, Faction.Nautolan], EnemyAI = true, Seed = seed, Size = MapSize.Small, Mode = BattleMode.Zones,
        });
        foreach (var f in w.Factions.Values)
        {
            f.AI ??= Worlds.NewAI();
            f.AutoAbilities = true;
        }
        Steps.Run(w, 40);
        return w;
    }

    /// <summary>
    /// A battle of what came after the first pass: dense terrain, ships on patrol, guarding,
    /// holding fire, with orders queued, veterans among them; a long hull, a reserve and a jump.
    /// </summary>
    internal static World Rough(int seed)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Player = Faction.Klaed, Enemies = [Faction.Nairan], EnemyAI = true, Seed = seed, Size = MapSize.Small, Terrain = TerrainDensity.Dense,
        });
        var ships = Enumerable.Range(0, 6).Select(i => Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 800 + i * 60, 900)).ToList();
        ships[0].Xp = 400;
        ships[1].Xp = 90;
        var ids = ships.Select(e => e.Id).ToArray();
        Movement.IssuePatrol(w, ids[..2], [new Point(1500, 900), new Point(1500, 1500)]);
        Movement.IssueGuard(w, ids[2..4], ids[0]);
        Movement.IssueMove(w, ids[4..], 1200, 1200);
        Movement.IssueMove(w, ids[4..], 1400, 600, queued: true);
        Movement.SetStance(w, ids[3..], Stance.Hold);
        Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Leviathan, 700, 1300);
        Steps.Run(w, 20);
        // A reserve, a hero among it, and a jump under way.
        var f = w.Factions[Faction.Klaed];
        f.Reserve.AddRange([new ReserveShip(ShipClass.Battlecruiser), new ReserveShip(ShipClass.Dreadnought, new HeroId(Faction.Klaed, HeroRole.Admiral))]);
        var station = Worlds.StationOf(w, Faction.Klaed)!;
        Assert.True(Reserves.Deploy(w, Faction.Klaed, new ReserveShip(ShipClass.Battlecruiser), station.X + 400, station.Y).Ok);
        return w;
    }

    /// <summary>
    /// A battle of what came after the second pass, without fog so that all of it goes in a
    /// snapshot: elites and their doctrines, an escape pod and a rescued crew, each side's station
    /// doctrine and a level under way, artillery shelling a spot with its shell in flight, veterans
    /// waiting in the reserve.
    /// </summary>
    internal static World Seasoned(int seed)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Player = Faction.Klaed, Enemies = [Faction.Nairan], EnemyAI = true, Seed = seed, Size = MapSize.Small });
        w.Fog = false;
        foreach (var (side, doctrine) in new[] { (Faction.Klaed, StationDoctrine.Fortress), (Faction.Nairan, StationDoctrine.Trade) })
        {
            w.Factions[side].Credits = 100_000;
            while (Worlds.StationOf(w, side)!.Level < StationDoctrines.MinStationLevel)
            {
                Assert.True(Structures.EnqueueUpgrade(w, side).Ok);
                w.Factions[side].BuildQueue[^1].Remaining = 0;
                Structures.UpdateProduction(w, Steps.Step);
            }
            Assert.True(Structures.ChooseDoctrine(w, side, doctrine).Ok);
            Assert.True(Structures.EnqueueUpgrade(w, side).Ok);
        }
        var home = Worlds.StationOf(w, Faction.Klaed)!;
        var elite = Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Frigate, home.X + 300, home.Y);
        Veterans.Promote(w, elite, Veterans.MaxRank);
        Veterans.Doctrine(w, elite, EliteDoctrine.Gunner);
        // The enemy AI's elite takes its doctrine as it is promoted.
        Veterans.Promote(w, Worlds.SpawnShip(w, Faction.Nairan, ShipClass.Battlecruiser, home.X + 700, home.Y), Veterans.MaxRank);
        var lost = Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Battlecruiser, home.X + 900, home.Y + 300);
        Veterans.Promote(w, lost, Veterans.MaxRank);
        lost.Hull = 0;
        Worlds.RemoveDead(w);
        var f = w.Factions[Faction.Klaed];
        f.Crews.Add(ShipClass.Corvette, Rescues.CrewRank);
        f.Reserve.AddRange([new ReserveShip(ShipClass.Frigate), new ReserveShip(ShipClass.Frigate)]);
        f.ReserveRanks.Add(ShipClass.Frigate, 2);
        var gun = Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Artillery, home.X + 200, home.Y - 300);
        Movement.IssueBombard(w, [gun.Id], gun.X + 900, gun.Y);
        gun.Weapons[0].Cooldown = 0;
        Steps.Run(w, 0.5);
        Assert.Contains(w.Entities, e => e.Pod);
        Assert.Contains(w.Projectiles, p => p.Blast > 0);
        return w;
    }

    [Fact]
    public void Battle_snapshots_whole_and_in_parts()
    {
        var w = Battle(5);
        var events = w.Events.ToList();
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true)) Snapshot.Write(w, Faction.Klaed, bw, events);
        var whole = ms.ToArray();
        var parts = Snapshot.WriteParts(w, Faction.Klaed, events, null, new SnapshotFrames());
        Survives("Snapshot.Read", [whole], bytes => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), new World()));
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(whole)), replica);
        Survives("Snapshot.Read (réplique déjà remplie)", [whole], bytes => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica));
        Survives("Snapshot.ReadPart", parts.Take(4), bytes => Snapshot.ReadPart(new BinaryReader(new MemoryStream(bytes)), new World(), new SnapshotFrames()));
        var rough = Rough(5);
        using var rs = new MemoryStream();
        using (var bw = new BinaryWriter(rs, Encoding.UTF8, true)) Snapshot.Write(rough, Faction.Klaed, bw, rough.Events.ToList());
        Survives("Snapshot.Read (terrain, ordres, vétérans, réserve, sauts)", [rs.ToArray()], bytes => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), new World()));
        var roughParts = Snapshot.WriteParts(rough, Faction.Klaed, rough.Events.ToList(), null, new SnapshotFrames());
        Survives("Snapshot.ReadPart (terrain, ordres, vétérans)", roughParts.Take(4), bytes => Snapshot.ReadPart(new BinaryReader(new MemoryStream(bytes)), new World(), new SnapshotFrames()));
        // A battle with a reserve in runs and ships in hyperspace.
        var held = Sim.Battle.CreatePlanetBattle(
            new BattleSide { Side = Faction.Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 20 } },
            new BattleSide { Side = Faction.Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 4 } }, PlanetDefense.None with { Station = 1 }, 5);
        held.Factions[Faction.Klaed].Reserve.AddRange(Enumerable.Repeat(new ReserveShip(ShipClass.Fighter), 12));
        held.Factions[Faction.Klaed].Reserve.Add(new ReserveShip(ShipClass.Stealth));
        Reserves.CallAll(held, Faction.Klaed);
        Steps.Run(held, 1);
        using var cs = new MemoryStream();
        using (var bw = new BinaryWriter(cs, Encoding.UTF8, true)) Snapshot.Write(held, Faction.Klaed, bw, held.Events.ToList());
        Survives("Snapshot.Read (réserve en séries, sauts)", [cs.ToArray()], bytes => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), new World()));
        // Elites and doctrines, a pod and its crew, station doctrines and levels under way, a bombardment.
        var seasoned = Seasoned(5);
        using var ss = new MemoryStream();
        using (var bw = new BinaryWriter(ss, Encoding.UTF8, true)) Snapshot.Write(seasoned, Faction.Klaed, bw, seasoned.Events.ToList());
        Survives("Snapshot.Read (rangs, capsule, doctrines, travaux, bombardement)", [ss.ToArray()], bytes => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), new World()));
        var seasonedParts = Snapshot.WriteParts(seasoned, Faction.Klaed, seasoned.Events.ToList(), null, new SnapshotFrames());
        Survives("Snapshot.ReadPart (rangs, capsule, doctrines, travaux, bombardement)", seasonedParts.Take(4), bytes => Snapshot.ReadPart(new BinaryReader(new MemoryStream(bytes)), new World(), new SnapshotFrames()));
    }

    [Fact]
    public void A_battle_over_time()
    {
        var w = Battle(5);
        w.History!.Close(w);
        Survives("BattleHistory.Read", [BattleHistory.Bytes(w.History)], bytes => BattleHistory.Read(new BinaryReader(new MemoryStream(bytes))));
    }

    internal static Galaxy Campaign(int seed)
    {
        var g = Galaxies.CreateGalaxy(Faction.Klaed, [Faction.Nairan, Faction.Nautolan], true, seed, GalaxyGen.GenerateLayout(seed, 3, MapSize.Small));
        g.Player = Faction.Errant;
        foreach (var f in g.Factions.Values) f.AI ??= new GalaxyAIState { Difficulty = Difficulty.Normal };
        Galaxies.RunGalaxy(g, 120);
        g.Player = Faction.Klaed;
        return g;
    }

    /// <summary>A campaign with a deal of every kind running or offered, and veterans in a fleet.</summary>
    internal static Galaxy Diplomatic(int seed)
    {
        var g = Campaign(seed);
        g.Offers.Add(new DealOffer { From = Faction.Nairan, To = Faction.Klaed, Kind = DealKind.Alliance, Remaining = 30 });
        g.Offers.Add(new DealOffer { From = Faction.Klaed, To = Faction.Nautolan, Kind = DealKind.Tribute, Amount = 250, PerMinute = true, Remaining = 20 });
        g.Truces.Add(new Truce { A = Faction.Klaed, B = Faction.Nairan, Remaining = 300 });
        g.Pacts.Add(new Pact { Kind = DealKind.Trade, A = Faction.Klaed, B = Faction.Nairan });
        g.Tributes.Add(new Tribute { Payer = Faction.Nautolan, Payee = Faction.Klaed, PerMinute = 120, Remaining = 400 });
        var fleet = g.Fleets.Values.First(f => f.Ships.Count > 0);
        fleet.Ranks.Add(fleet.Ships.Keys.First(), 2, 1);
        return g;
    }

    [Fact]
    public void Galaxy_snapshots_and_charts()
    {
        var g = Diplomatic(5);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) GalaxySnapshot.Write(g, Faction.Klaed, w, g.Events.ToList(), null, default);
        var snapshot = ms.ToArray();
        var chart = GalaxySnapshot.Chart(g);
        Survives("GalaxySnapshot.ReadChart", [chart], bytes => GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(bytes)), new Galaxy()));
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(chart)), replica);
        Survives("GalaxySnapshot.Read", [snapshot, WithEvents(g), WithAccords(g)], bytes => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica));
    }

    /// <summary>A snapshot carrying the diplomacy of this version: a joint war, shared vision, a bundle offered, a counter-offer, a chronicle of every kind, a promise, an AI's reasons.</summary>
    static byte[] WithAccords(Galaxy g)
    {
        var mine = g.Planets.First(p => p.Owner == Faction.Klaed).Id;
        g.Pacts.Add(new Pact { Kind = DealKind.JointWar, A = Faction.Klaed, B = Faction.Nairan, Target = Faction.Nautolan, Remaining = 300 });
        g.Pacts.Add(new Pact { Kind = DealKind.Vision, A = Faction.Klaed, B = Faction.Nairan });
        g.Offers.Add(new DealOffer { From = Faction.Nairan, To = Faction.Klaed, Kind = DealKind.Tribute, Amount = 60, PerMinute = true, Remaining = 30 });
        g.Offers.Add(new DealOffer { From = Faction.Nairan, To = Faction.Klaed, Kind = DealKind.Help, Planet = mine, Remaining = 30 });
        g.Offers.Add(new DealOffer { From = Faction.Nairan, To = Faction.Klaed, Kind = DealKind.Truce, Amount = 400, Remaining = 30, Counter = true });
        foreach (var kind in Enum.GetValues<ChronicleKind>())
        {
            var extra = kind switch { ChronicleKind.Said => (int)Remark.Threat, ChronicleKind.Ceded or ChronicleKind.Issued or ChronicleKind.Asked => mine, _ => -1 };
            g.Chronicle.Add(new DiploEntry { Time = 12, Kind = kind, Deal = DealKind.Truce, A = Faction.Nairan, B = Faction.Klaed, By = Faction.Nairan, Amount = 50, Extra = extra });
        }
        g.Promises.Add(new HelpPromise { Asker = Faction.Nairan, Helper = Faction.Klaed, Planet = mine, Remaining = 40 });
        g.Factions[Faction.Nairan].Reputation = -12;
        g.Factions[Faction.Nairan].AI!.Why[Faction.Klaed] = new() { [TrustCause.Gifts] = 8, [TrustCause.Betrayal] = -30 };
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) GalaxySnapshot.Write(g, Faction.Klaed, w, [new DealOffered(Faction.Nairan, Faction.Klaed, DealKind.Truce, 400, false, Counter: true)], null, default);
        return ms.ToArray();
    }

    /// <summary>A snapshot carrying the events of this version: a battle's toll, an occupation, a rally cancelled, a ship built.</summary>
    static byte[] WithEvents(Galaxy g)
    {
        var mine = g.Planets.First(p => p.Owner == Faction.Klaed).Id;
        var losses = new BattleLosses(new ShipCounts { [ShipClass.Frigate] = 2, [ShipClass.Battlecruiser] = 1 }, [new HeroId(Faction.Klaed, HeroRole.Admiral)]);
        var defense = new PlanetDefense { Station = 2, Mines = 3, Platforms = 2, PlatformTier = 2, RepairDock = 1 };
        GalaxyEvent[] events =
        [
            new BattleEnded(mine, Faction.Nairan, Faction.Klaed, BattleResult.Defender, null, new BattleToll(losses, losses, defense, new PlanetDefense { Mines = 1 })),
            new OccupationBegun(mine, Faction.Nairan, Faction.Klaed), new RallyCancelled(mine, mine, Faction.Klaed),
            new PlanetBuilt(mine, Faction.Klaed, "frigate", true),
        ];
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) GalaxySnapshot.Write(g, Faction.Klaed, w, events, null, default);
        return ms.ToArray();
    }

    [Fact]
    public void A_galaxy_snapshot_with_a_forged_planet_level_is_refused()
    {
        var g = Diplomatic(5);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        var mine = g.Planets.First(p => p.Owner == Faction.Klaed);
        mine.Station = int.MaxValue;
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) GalaxySnapshot.Write(g, Faction.Klaed, w, [], null, default);
        Assert.Throws<InvalidDataException>(() => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
    }

    [Fact]
    public void Commands_from_players()
    {
        var w = Battle(6);
        var ids = w.Entities.Where(e => e.Side == Faction.Klaed).Select(e => e.Id).Take(5).ToArray();
        Command[] commands =
        [
            new Command.Move(ids, 100.5, 200.25, true), new Command.Attack(ids, ids[0]), new Command.Stop(ids),
            new Command.EnqueueShip(ShipClass.Frigate, 5), new Command.PlaceStructure(BuildableType.Mine, 300, 400),
            new Command.UseAbility(ids[0], AbilityId.Cloak, new Aim(1, 2, 3)), new Command.SetAutoAbilities(true), new Command.SetManualAbilities(Abilities.AllMask),
            new Command.Move(ids, 5, 6, Queued: true), new Command.Patrol(ids, [new Point(1, 2), new Point(300, 400)], true),
            new Command.Guard(ids, ids[0], true), new Command.SetStance(ids, Stance.Hold), new Command.ChooseEliteDoctrine(ids, EliteDoctrine.Gunner),
            new Command.Attack(ids, ids[0], Queued: true), new Command.SetRally(10, 20), new Command.PilotInput(ids[0], 1, -1, 30, 40, true),
            new Command.Bombard(ids, 700.5, 800, true), new Command.UpgradeStructures(ids), new Command.HireShip(ShipClass.Frigate), new Command.ChooseStationDoctrine(StationDoctrine.Arsenal),
            new Command.Surrender(),
        ];
        Survives("Commands.ReadCommand", commands.Select(c => Bytes(bw => Commands.Write(bw, c))), bytes => Commands.ReadCommand(new BinaryReader(new MemoryStream(bytes))));
    }

    [Fact]
    public void Galaxy_commands_from_players()
    {
        Survives("Commands.ReadGalaxyCommand", ProtocolTests.GalaxyCommands().Select(c => Bytes(bw => Commands.Write(bw, c))),
            bytes => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(bytes))));
    }

    static byte[] Bytes(Action<BinaryWriter> write)
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true)) write(bw);
        return ms.ToArray();
    }

    [Fact]
    public void Replay_files()
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Player = Faction.Klaed, Enemies = [Faction.Nairan], EnemyAI = true, Seed = 3, Size = MapSize.Small });
        Assert.True(Replays.Record(w));
        for (var i = 0; i < 600; i++)
        {
            if (i == 30) Commands.Apply(w, Faction.Klaed, new Command.EnqueueShip(ShipClass.Frigate, 1));
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        var bytes = Bytes(bw => Replays.Write(bw.BaseStream, Replays.Of(w, Faction.Klaed, "0.5.0", 1_700_000_000_000)!));
        Survives("Replays.Read", [bytes], b => Replays.Read(new MemoryStream(b)));
        Survives("Replays.Read (en-tête)", [bytes], b => Replays.Read(new MemoryStream(b), headerOnly: true));
        // A replay that reads is played: its battle made from what the file says, its orders given as they come.
        Survives("ReplayPlayer", [bytes], b =>
        {
            var player = new ReplayPlayer(Replays.Read(new MemoryStream(b)));
            for (var i = 0; i < 60 && !player.Over; i++) player.Step();
        });
    }

    [Fact]
    public void Campaign_saves()
    {
        var g = Diplomatic(7);
        var dir = Directory.CreateTempSubdirectory("fuzz-saves").FullName;
        try
        {
            var path = Path.Combine(dir, "save.json");
            Assert.True(GalaxySave.Save(g, path));
            var text = File.ReadAllBytes(path);
            // A save is read from disk: Info for the list, Load to play it; a broken one is left out (null).
            Survives("GalaxySave", [text], bytes =>
            {
                File.WriteAllBytes(path, bytes);
                GalaxySave.Info(path);
                GalaxySave.Load(path);
            }, _ => false);
            // A save of this version with its lists missing or holding nothing: refused, not a crash of the list of saves.
            string[] hollow =
            [
                """{"version":1,"planets":null,"factions":null,"humans":null,"fleets":null,"lanes":null}""",
                """{"version":1,"planets":[null],"factions":[null],"fleets":[null],"lanes":[null],"truces":[null],"offers":[null],"ongoing":[null]}""",
                """{"version":1,"planets":[{}],"factions":[{}],"humans":{"0":null}}""",
            ];
            foreach (var json in hollow)
            {
                File.WriteAllText(path, json);
                Assert.Null(GalaxySave.Load(path));
                GalaxySave.Info(path);
            }
            Survives("GalaxySave (champs vides)", hollow.Select(Encoding.UTF8.GetBytes), bytes =>
            {
                File.WriteAllBytes(path, bytes);
                GalaxySave.Info(path);
                GalaxySave.Load(path);
            }, _ => false);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Battle_saves()
    {
        var w = BattleSaveTests.Battle(BattleMode.Regicide, 4);
        for (var i = 0; i < 1200; i++)
        {
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        using var file = new MemoryStream();
        BattleSaves.Write(file, w, new BattleSaveHead(Faction.Klaed, "0123456789abcdef", false, new BattleView(1, 2, 1, new Dictionary<int, int[]> { [1] = [3, 4] }), "0.5.0", 1, "Nom"));
        var bytes = file.ToArray();
        // A save that reads is played on, past the steps its reading tried.
        static void Play(World world)
        {
            for (var i = 0; i < 2 * BattleSaves.TrialSteps; i++)
            {
                Steps.StepWorld(world);
                world.Events.Clear();
            }
        }
        // The file as it comes from disk: its digest refuses any change to the world's bytes.
        Survives("BattleSaves.Read", [bytes], b => Play(BattleSaves.Read(new MemoryStream(b)).World));
        Survives("BattleSaves.ReadInfo", [bytes], b => BattleSaves.ReadInfo(new MemoryStream(b)));
        // A world forged, then sealed again with a digest that matches: what the reading's own checks stand against.
        var raw = StateWire.Write(w);
        var stream = new MemoryStream(bytes);
        BattleSaves.ReadInfo(stream);
        var head = bytes[..(int)stream.Position];
        byte[] Seal(byte[] world)
        {
            using var ms = new MemoryStream();
            using (var z = new System.IO.Compression.BrotliStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(world);
            var packed = ms.ToArray();
            return Bytes(bw =>
            {
                bw.Write(head);
                bw.Write7BitEncodedInt(world.Length);
                bw.Write(System.Security.Cryptography.SHA256.HashData(world));
                bw.Write7BitEncodedInt(packed.Length);
                bw.Write(packed);
            });
        }
        Assert.Null(BattleSaveTests.Diff(w, BattleSaves.Read(new MemoryStream(Seal(raw))).World));
        Survives("BattleSaves (monde forgé)", [raw], b => Play(BattleSaves.Read(new MemoryStream(Seal(b))).World));
    }

    [Fact]
    public void Battle_saves_of_elites_pods_doctrines_works_and_shells()
    {
        var w = Seasoned(6);
        using var file = new MemoryStream();
        BattleSaves.Write(file, w, new BattleSaveHead(Faction.Klaed, "0123456789abcdef", false, new BattleView(1, 2, 1, new Dictionary<int, int[]>()), "0.5.0", 1, "Nom"));
        var bytes = file.ToArray();
        var stream = new MemoryStream(bytes);
        BattleSaves.ReadInfo(stream);
        var head = bytes[..(int)stream.Position];
        var raw = StateWire.Write(w);
        byte[] Seal(byte[] world)
        {
            using var ms = new MemoryStream();
            using (var z = new System.IO.Compression.BrotliStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(world);
            var packed = ms.ToArray();
            return Bytes(bw =>
            {
                bw.Write(head);
                bw.Write7BitEncodedInt(world.Length);
                bw.Write(System.Security.Cryptography.SHA256.HashData(world));
                bw.Write7BitEncodedInt(packed.Length);
                bw.Write(packed);
            });
        }
        Assert.Null(BattleSaveTests.Diff(w, BattleSaves.Read(new MemoryStream(Seal(raw))).World));
        // What reads plays on, its levels, works and shells as the view will draw them.
        Survives("BattleSaves (monde forgé, nouveautés)", [raw], b =>
        {
            var world = BattleSaves.Read(new MemoryStream(Seal(b))).World;
            Assert.All(world.Entities, e => Assert.True(Structures.LevelFits(e), $"{e.Type} niveau {e.Level}"));
            for (var i = 0; i < BattleSaves.TrialSteps; i++)
            {
                Steps.StepWorld(world);
                world.Events.Clear();
            }
        });
    }

    [Fact]
    public void Survival_records()
    {
        var list = new List<SurvivalRecord>();
        for (var i = 1; i <= 12; i++) SurvivalRecords.Insert(list, new SurvivalRecord(i * 100, i, i * 30.5, 1 + i % 3, 1_700_000_000_000 + i, "Kla'ed, Nairan"));
        var seed = Encoding.UTF8.GetBytes(SurvivalRecords.Serialize(list));
        Survives("SurvivalRecords.Parse", [seed], bytes =>
        {
            var read = SurvivalRecords.Parse(Encoding.UTF8.GetString(bytes));
            Assert.True(read.Count <= SurvivalRecords.Kept * Lobby.MaxSeats);
            Assert.All(read, r => Assert.True(r.Score >= 0 && r.Wave >= 0 && double.IsFinite(r.Held) && r.Seats is >= 1 and <= Lobby.MaxSeats));
        }, _ => false);
    }
}
