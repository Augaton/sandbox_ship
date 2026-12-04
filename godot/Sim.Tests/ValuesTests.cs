// Values that come from the network, checked where they are read (not in the web version): a
// host may send any byte for a race, a class, a side, a type… One that names nothing used to get
// through the reading and bring the screen down where a dictionary is asked for it. A message
// that reads now holds only values the game knows; one that does not is refused as broken.
using System.Collections;
using System.Reflection;
using System.Text;
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class ValuesTests
{
    static byte[] Write(World w, Side viewer, List<SimEvent>? events = null)
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true)) Snapshot.Write(w, viewer, bw, events ?? []);
        return ms.ToArray();
    }

    static void Refused(byte[] bytes) =>
        Assert.Throws<InvalidDataException>(() => Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), new World()));

    /// <summary>A small skirmish without fog, so that everything goes in the snapshot, a Kla'ed frigate in it.</summary>
    static World Small()
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Player = Faction.Klaed, Enemies = [Faction.Nairan], Seed = 4, Size = MapSize.Small });
        w.Fog = false;
        Worlds.SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 400, 400);
        Steps.Run(w, 2);
        return w;
    }

    [Fact]
    public void A_host_that_sends_a_map_without_a_sane_size_is_refused()
    {
        var w = Small();
        var (width, height) = (w.Width, w.Height);
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0, -4000, World.MinSide - 1, World.MaxSide + 1 })
        {
            w.Width = bad;
            Refused(Write(w, Faction.Klaed));
            (w.Width, w.Height) = (width, bad);
            Refused(Write(w, Faction.Klaed));
            w.Height = height;
        }
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed))), replica);
        Assert.Equal((width, height), (replica.Width, replica.Height));
    }

    [Fact]
    public void A_host_that_sends_an_unknown_race_side_type_or_hero_is_refused()
    {
        var w = Small();
        var ship = w.Entities.First(e => e.Kind == EntityKind.Ship && e.Side == Faction.Klaed);
        var race = ship.Race;
        ship.Race = (Faction)42;
        Refused(Write(w, Faction.Klaed));
        ship.Race = race;

        // Its hull, its shield, its shield's broken time: numbers, never NaN nor infinite.
        var (hull, shield, maxShield) = (ship.Hull, ship.Shield, ship.MaxShield);
        ship.Hull = double.NaN;
        Refused(Write(w, Faction.Klaed));
        ship.Hull = hull;
        ship.Shield = double.NaN;
        Refused(Write(w, Faction.Klaed));
        ship.Shield = shield;
        ship.MaxShield = double.PositiveInfinity;
        Refused(Write(w, Faction.Klaed));
        ship.MaxShield = maxShield;
        ship.ShieldDown = double.PositiveInfinity;
        Refused(Write(w, Faction.Klaed));
        ship.ShieldDown = 0;

        // A seat's side that the snapshot does not list, and one beyond any the game numbers.
        ship.Side = new Side(5);
        Refused(Write(w, Faction.Klaed));
        ship.Side = new Side(9);
        Refused(Write(w, Faction.Klaed));
        ship.Side = Faction.Klaed;

        // A ship whose type is a station, a structure whose type is a ship.
        var type = ship.Type;
        ship.Type = "station";
        Refused(Write(w, Faction.Klaed));
        ship.Type = type;
        var station = Worlds.StationOf(w, Faction.Klaed)!;
        station.Type = Ids.Of(ShipClass.Frigate);
        Refused(Write(w, Faction.Klaed));
        station.Type = "station";

        ship.Hero = new HeroId(Faction.Klaed, (HeroRole)9);
        Refused(Write(w, Faction.Klaed));
        ship.Hero = null;

        // Untouched, it reads.
        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed))), new World());
    }

    [Fact]
    public void A_host_that_sends_a_broken_size_or_place_is_refused()
    {
        // The view sizes a unit's sprites and the corners of its selection by its radius, and puts them where it is:
        // a radius the simulation never holds, or a place that is not a number, would reach the renderer.
        var w = Small();
        var ship = w.Entities.First(e => e.Kind == EntityKind.Ship && e.Side == Faction.Klaed);
        var (radius, x, y) = (ship.Radius, ship.X, ship.Y);
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, -5, 0, 5000 })
        {
            ship.Radius = bad;
            Refused(Write(w, Faction.Klaed));
        }
        ship.Radius = radius;
        ship.X = double.NaN;
        Refused(Write(w, Faction.Klaed));
        ship.X = x;
        ship.Y = double.PositiveInfinity;
        Refused(Write(w, Faction.Klaed));
        ship.Y = y;

        // A ship's part goes by its offset on the ship.
        var part = w.Entities.First(e => e.Kind == EntityKind.Hardpoint && w.Entities.Get(e.ParentId)?.Kind == EntityKind.Ship);
        var (ox, oy) = (part.Ox, part.Oy);
        part.Ox = double.NaN;
        Refused(Write(w, Faction.Klaed));
        part.Ox = ox;
        part.Oy = double.NegativeInfinity;
        Refused(Write(w, Faction.Klaed));
        part.Oy = oy;

        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed))), new World());
    }

    [Fact]
    public void A_host_that_sends_an_unknown_weapon_strike_or_event_value_is_refused()
    {
        var w = Small();
        w.Projectiles.Add(new Projectile { Id = w.NextId++, Side = Faction.Nairan, Kind = (WeaponKind)77, X = 100, Y = 100, Speed = 1 });
        Refused(Write(w, Faction.Klaed));
        // In parts too, as a whole snapshot: the view sounds each new shot by its weapon, and a byte
        // that named none brought it down (the parts read the weapon and the side unchecked).
        void PartsRefused()
        {
            var parts = Snapshot.WriteParts(w, Faction.Klaed, [], null, new SnapshotFrames());
            var (replica, frames) = (new World(), new SnapshotFrames());
            Assert.Throws<InvalidDataException>(() =>
            {
                foreach (var part in parts) Snapshot.ReadPart(new BinaryReader(new MemoryStream(part)), replica, frames);
            });
        }
        PartsRefused();
        w.Projectiles[0].Kind = WeaponKind.Laser;
        w.Projectiles[0].Side = new Side(40);
        PartsRefused();
        w.Projectiles[0].Side = Faction.Nairan;
        w.Projectiles[0].Vx = double.NaN;
        PartsRefused();
        w.Projectiles.Clear();

        w.Strikes.Add(new Strike { Kind = (StrikeKind)50, Side = Faction.Nairan, X = 1, Y = 1, Radius = 10, Delay = 1, Total = 1 });
        Refused(Write(w, Faction.Klaed));
        w.Strikes.Clear();

        Refused(Write(w, Faction.Klaed, [new Hit(1, 1, (WeaponKind)99, 1, Faction.Nairan, null)]));
        // The view keeps where a shield was struck, to light that spot: never a spot that is not a number.
        Refused(Write(w, Faction.Klaed, [new Hit(float.NaN, 1, WeaponKind.Laser, 1, Faction.Nairan, 1)]));
        Refused(Write(w, Faction.Klaed, [new Hit(1, double.PositiveInfinity, WeaponKind.Laser, 1, Faction.Nairan, 1)]));
        // A research is told to its own side's team only.
        Refused(Write(w, Faction.Klaed, [new Researched(Faction.Klaed, (TechId)99)]));
        Refused(Write(w, Faction.Klaed, [new Victory(new Side(12), 3)]));
        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed, [new Researched(Faction.Klaed, TechId.Weapons)]))), new World());
    }

    [Fact]
    public void A_host_that_sends_a_level_a_work_a_spot_or_a_crew_out_of_bounds_is_refused()
    {
        var w = Small();
        // The view looks a structure's next level up in the tables by its level: none below the
        // first, none past the last (a station at level 0 brought down the panel and its site).
        var station = Worlds.StationOf(w, Faction.Nairan)!;
        foreach (var level in new[] { 0, -1, Station.Levels.Count + 1 })
        {
            station.Level = level;
            Refused(Write(w, Faction.Klaed));
        }
        station.Level = 1;

        // Another side's level under way shows as a ring whose points are counted from its progress:
        // a time far below zero asked the view for billions of them.
        var work = new QueueItem { Kind = QueueKind.Upgrade, Remaining = -1e30, Total = 60, Cost = 1000 };
        w.Factions[Faction.Nairan].BuildQueue.Add(work);
        Refused(Write(w, Faction.Klaed));
        work.Remaining = 30;
        work.Total = double.NaN;
        Refused(Write(w, Faction.Klaed));
        work.Total = 60;

        // A shelled spot and a blow landing: numbers, a blast of no less than nothing.
        var ship = w.Entities.First(e => e.Kind == EntityKind.Ship && e.Side == Faction.Klaed);
        ship.Order = Order.Bombard(double.NaN, 100);
        Refused(Write(w, Faction.Klaed));
        ship.Order = null;
        var burst = new Strike { Kind = StrikeKind.Shell, Side = Faction.Klaed, X = double.PositiveInfinity, Y = 1, X2 = 1, Y2 = 1, Radius = Combat.ShellBlast };
        Refused(Write(w, Faction.Klaed, [new StrikeLanded(burst)]));
        burst.X = 1;
        burst.Radius = -5;
        Refused(Write(w, Faction.Klaed, [new StrikeLanded(burst)]));
        burst.Radius = Combat.ShellBlast;

        // A pod's crew is a warship's, never a pod's.
        var pod = Worlds.SpawnShip(w, Faction.Klaed, ShipClass.EscapePod, 500, 500);
        pod.Crew = ShipClass.EscapePod;
        Refused(Write(w, Faction.Klaed));
        pod.Crew = ShipClass.Frigate;
        Refused(Write(w, Faction.Klaed, [new CrewNews(pod.Id, Faction.Klaed, ShipClass.EscapePod, CrewFate.Ejected)]));

        // Untouched, it reads.
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed, [new StrikeLanded(burst), new CrewNews(pod.Id, Faction.Klaed, ShipClass.Frigate, CrewFate.Ejected)]))), replica);
        Assert.Equal(30, replica.Factions[Faction.Nairan].BuildQueue.Single().Remaining);
    }

    [Fact]
    public void A_host_that_sends_an_ability_or_an_effect_of_no_seconds_left_is_refused()
    {
        var w = Small();
        // The view draws a running ability's look, and a stun's or a rust's, from the seconds they
        // have left: finite, never below zero, as the host keeps them.
        var ship = w.Entities.First(e => e.Kind == EntityKind.Ship && e.Side == Faction.Klaed);
        var ability = new AbilityState(AbilityId.Sprint);
        ship.Abilities = [ability];
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, -1 })
        {
            ability.Active = bad;
            Refused(Write(w, Faction.Klaed));
            ability.Active = 0;
            ability.Cooldown = bad;
            Refused(Write(w, Faction.Klaed));
            ability.Cooldown = 0;
        }
        // Effects go only while one of them runs: a mark holds them in the snapshot.
        var fx = ship.Effects;
        fx.Marked = 3;
        foreach (var bad in new[] { double.NaN, double.NegativeInfinity, -2 })
        {
            fx.Stunned = bad;
            Refused(Write(w, Faction.Klaed));
            fx.Stunned = 0;
            fx.Corroded = bad;
            Refused(Write(w, Faction.Klaed));
            fx.Corroded = 0;
            fx.Taunted = bad;
            Refused(Write(w, Faction.Klaed));
            fx.Taunted = 0;
        }
        fx.Marked = double.PositiveInfinity;
        Refused(Write(w, Faction.Klaed));

        // Untouched, it reads.
        (fx.Marked, ability.Active, ability.Cooldown) = (3, 2, 5);
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(Write(w, Faction.Klaed))), replica);
        var seen = replica.Entities.Get(ship.Id)!;
        Assert.Equal(2, seen.Abilities.Single().Active);
        Assert.Equal(5, seen.Abilities.Single().Cooldown);
        Assert.Equal(3, seen.Effects.Marked);
    }

    [Fact]
    public void A_lobby_request_or_a_command_with_an_unknown_value_is_refused_as_it_is_read()
    {
        byte[] Request(LobbyRequest q) => Protocol.Encode(new Message.Ask(q));
        var bytes = Request(new LobbyRequest.SetRace(1, Faction.Nairan));
        bytes[^1] = 42;
        Assert.Throws<InvalidDataException>(() => Protocol.Decode(bytes));

        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true)) Commands.Write(bw, new Command.EnqueueShip(ShipClass.Frigate, 1));
        var command = ms.ToArray();
        command[1] = 200;
        Assert.Throws<InvalidDataException>(() => Commands.ReadCommand(new BinaryReader(new MemoryStream(command))));
    }

    [Fact]
    public void A_side_that_never_joined_passes_for_the_errants_rather_than_for_no_race()
    {
        Assert.Equal(Faction.Nautolan, Worlds.RaceOf(new World(), Faction.Nautolan));
        Assert.Equal(Faction.Errant, Worlds.RaceOf(new World(), new Side(6)));
        Assert.Equal(Faction.Errant, Galaxies.RaceOf(new Galaxy(), new Side(5)));
    }

    // Every input of FuzzTests, read again: whatever reads holds only known values.

    [Fact]
    public void A_battle_snapshot_that_reads_holds_only_values_the_game_knows()
    {
        var w = FuzzTests.Battle(5);
        var whole = Write(w, Faction.Klaed, w.Events.ToList());
        var parts = Snapshot.WriteParts(w, Faction.Klaed, w.Events.ToList(), null, new SnapshotFrames());
        // Elites, a pod, station doctrines, levels under way, a bombardment.
        var seasoned = FuzzTests.Seasoned(5);
        var novel = Write(seasoned, Faction.Klaed, seasoned.Events.ToList());
        var read = 0;
        foreach (var input in FuzzTests.Mutations(whole, 0).Prepend(whole).Concat(FuzzTests.Mutations(novel, 1).Prepend(novel)))
        {
            var replica = new World();
            if (!Reads(() => Snapshot.Read(new BinaryReader(new MemoryStream(input)), replica))) continue;
            Known(replica, "instantané");
            read++;
        }
        var salt = 0;
        foreach (var part in parts.Take(4).Concat(Snapshot.WriteParts(seasoned, Faction.Klaed, seasoned.Events.ToList(), null, new SnapshotFrames()).Take(4)))
        {
            foreach (var input in FuzzTests.Mutations(part, salt++))
            {
                var replica = new World();
                if (!Reads(() => Snapshot.ReadPart(new BinaryReader(new MemoryStream(input)), replica, new SnapshotFrames()))) continue;
                Known(replica, "partie d'instantané");
                read++;
            }
        }
        Assert.True(read > 0);
    }

    [Fact]
    public void A_galaxy_snapshot_that_reads_holds_only_values_the_game_knows()
    {
        var g = FuzzTests.Campaign(5);
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, Encoding.UTF8, true)) GalaxySnapshot.Write(g, Faction.Klaed, bw, g.Events.ToList(), null, default);
        var snapshot = ms.ToArray();
        var chart = GalaxySnapshot.Chart(g);
        foreach (var input in FuzzTests.Mutations(snapshot, 0).Prepend(snapshot))
        {
            var replica = new Galaxy();
            GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(chart)), replica);
            if (!Reads(() => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(input)), replica))) continue;
            Walk(replica, "galaxie");
        }
    }

    [Fact]
    public void A_message_or_a_command_that_reads_holds_only_values_the_game_knows()
    {
        var salt = 0;
        foreach (var seed in ProtocolTests.Every().Select(Protocol.Encode))
        {
            foreach (var input in FuzzTests.Mutations(seed, salt++).Prepend(seed))
            {
                Message? m = null;
                if (Reads(() => m = Protocol.Decode(input))) Walk(m!, "message");
            }
        }
    }

    /// <summary>Whether reading went through; a refusal of broken bytes is the other fine way.</summary>
    static bool Reads(Action read)
    {
        try
        {
            read();
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
        {
            return false;
        }
    }

    /// <summary>
    /// A battle as read: every value known, every entity's type fit for its kind and its level in the
    /// tables, its side listed or a race's own, a pod's crew a warship's; works and research of
    /// times, totals and costs that are numbers, none below zero.
    /// </summary>
    static void Known(World w, string what)
    {
        Walk(w, what);
        foreach (var f in w.Factions.Values)
        {
            foreach (var q in f.Queue.Concat(f.BuildQueue))
                Assert.True(q.Remaining >= 0 && q.Total >= 0 && q.Cost >= 0 && double.IsFinite(q.Remaining + q.Total + q.Cost), $"{what} : travaux {q.Remaining} / {q.Total}");
        }
        foreach (var e in w.Entities)
        {
            Assert.True(Structures.LevelFits(e), $"{what} : {e.Type} niveau {e.Level}");
            Assert.True(!e.Pod || e.Crew != ShipClass.EscapePod, $"{what} : équipage d'une capsule");
            var fits = e.Kind switch
            {
                EntityKind.Ship => Ids.IsShip(e.Type),
                EntityKind.Hardpoint => Ids.IsRole(e.Type),
                _ => e.Type == "station" || Ids.IsBuildable(e.Type, out _),
            };
            Assert.True(fits, $"{what} : {e.Kind} de type {e.Type}");
            Assert.True(e.Side.Id <= (int)Faction.Errant || w.Factions.ContainsKey(e.Side), $"{what} : camp {e.Side} non listé");
        }
    }

    /// <summary>
    /// Walks what was read, fields and collections, and fails on an enum value its type does not
    /// have (flags aside), a side the game does not number, or a hero that is not one of its.
    /// </summary>
    static void Walk(object root, string what)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        void Visit(object? o, string path, int depth)
        {
            if (o is null || depth > 14) return;
            var t = o.GetType();
            if (t.IsEnum)
            {
                if (t.GetCustomAttribute<FlagsAttribute>() is null) Assert.True(Enum.IsDefined(t, o), $"{what} : {path} = {o} ({t.Name})");
                return;
            }
            switch (o)
            {
                case Side s:
                    Assert.True(s.Id is >= 0 and <= Lobby.MaxSeats, $"{what} : {path} = camp {s.Id}");
                    return;
                case HeroId h:
                    Assert.True(h == default || Heroes.Defs.ContainsKey(h), $"{what} : {path} = héros {h}");
                    return;
                case string or Delegate or Type or MemberInfo:
                    return;
            }
            if (t.IsPrimitive || t.IsPointer || o is decimal) return;
            if (!t.IsValueType && !seen.Add(o)) return;
            if (o is IDictionary d)
            {
                foreach (DictionaryEntry kv in d)
                {
                    Visit(kv.Key, $"{path}[clé]", depth + 1);
                    Visit(kv.Value, $"{path}[{kv.Key}]", depth + 1);
                }
                return;
            }
            if (o is IEnumerable list)
            {
                var i = 0;
                foreach (var x in list) Visit(x, $"{path}[{i++}]", depth + 1);
                return;
            }
            if (t.Namespace?.StartsWith("SandboxShip", StringComparison.Ordinal) != true) return;
            for (var type = t; type is not null && type != typeof(object); type = type.BaseType)
            {
                foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    Visit(f.GetValue(o), $"{path}.{f.Name}", depth + 1);
                }
            }
        }
        Visit(root, "", 0);
    }
}
