// Campaign save games, as JSON files. Battles are not saved: the fleets that were fighting
// stay face to face on the map, and the battle starts again when the game is loaded. Port of
// src/sim/galaxySave.ts; the file layout follows the web save, with its own version number.
using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>
/// What the menu shows of a save: when, whose (its side and race), how many planets it holds;
/// for a campaign played over the network, the names of the other players, "Bob, Eve"; the
/// name the player gave it, if any.
/// </summary>
public sealed record SaveInfo(long SavedAt, Side Player, Faction Race, int Planets, string Others = "", string? Name = null);

public static class GalaxySave
{
    /// <summary>
    /// Bumped whenever the saved shape changes in a way older saves cannot follow: they are then
    /// ignored. A field added with a default (research queue, production loops, map extent, truces,
    /// random events) needs no bump. Sides (see Side) needed none either: they are written as
    /// numbers, and the race names older saves wrote for them read as those races' own sides.
    /// </summary>
    /// <summary>
    /// 2: the military academy is a building (Planet.Academy), no more a planet special: a save of version 1 that names it as a
    /// special still reads, the planet having the academy at level 1 (Galaxies.FromOldSpecial).
    /// </summary>
    const int Version = 2;

    /// <summary>The oldest version still read.</summary>
    const int OldestVersion = 1;

    static bool Reads(int version) => version is >= OldestVersion and <= Version;

    /// <summary>
    /// Most ships of a class a fleet of a save may hold: every ship of a planet fights its battle (the empire's cap bounds
    /// a fleet on the map, not a save's bytes), and a forged save of a billion frigates would freeze it. Far above any fleet played.
    /// </summary>
    public const int MaxOfAClass = 2000;

    /// <summary>Most planets, lanes, fleets and events under way a save may hold: a few times what the largest galaxy and its longest campaign make.</summary>
    public const int MaxPlanets = 256, MaxLanes = 1024, MaxFleets = 4096, MaxEvents = 1024;

    sealed class SavedGalaxy
    {
        public int Version;
        public long SavedAt;
        public double Time;
        public Side Player;
        /// <summary>Saves from before galaxy sizes have none: the medium galaxy's.</summary>
        public double W = GalaxyMap.W, H = GalaxyMap.H;
        public List<Planet> Planets = [];
        public List<Lane> Lanes = [];
        public List<Fleet> Fleets = [];
        public List<GalaxyFaction> Factions = [];
        public int NextId;
        public long Seed;
        public Side? Winner;
        /// <summary>
        /// Whether factions carry their race, team and color. Older saves had one side per race,
        /// at war with all, in its race's color: their factions get those once read.
        /// </summary>
        public bool Sides;
        /// <summary>Diplomacy and random events (not in the web version): none in older saves, whose offers are all truces.</summary>
        public List<Truce> Truces = [];
        public List<DealOffer> Offers = [];
        public List<Pact> Pacts = [];
        public List<Tribute> Tributes = [];
        /// <summary>The chronicle and the promises of help (none in older saves).</summary>
        public List<DiploEntry> Chronicle = [];
        public List<HelpPromise> Promises = [];
        public bool Incidents = true;
        public double NextIncident;
        /// <summary>Galaxy time of the next small raid (none in older saves: it is drawn when they next come due).</summary>
        public double NextRaid;
        public long IncidentSeed;
        public List<Incident> Ongoing = [];
        /// <summary>A campaign played over the network: the sides people played, by the name of each (none in older saves).</summary>
        public Dictionary<Side, string> Humans = [];
        /// <summary>The name the player gave the save (SaveSlots); none for the automatic one, nor in older saves.</summary>
        public string? Name;
        /// <summary>Independent planets being won over (none in older saves).</summary>
        public List<Courtship> Courtships = [];
        /// <summary>The fleet cap of its battles: Normal in older saves.</summary>
        public FleetCap FleetCap;
        /// <summary>The nomads the galaxy was made with: Off in older saves, which read as Few if they have camps.</summary>
        public NomadLevel Nomads;
        /// <summary>Victory by control: off in older saves, which only elimination ends.</summary>
        public bool Control;
        public Side? Holder;
        public double Held;
        /// <summary>The saving player's thread with each faction on the diplomacy screen (none in older saves).</summary>
        public Dictionary<Side, List<TalkLine>> Talks = [];
        /// <summary>What ghosts did to planets that still counts, and their detection rolls' generator (none in older saves).</summary>
        public List<Sabotage> Sabotages = [];
        public long GhostSeed;
        /// <summary>The AI's own generator (none in older saves).</summary>
        public long AiSeed;
        /// <summary>The ultimatums players made that were defied and the goals allies set themselves (none in older saves).</summary>
        public List<Threat> Threats = [];
        public List<Goal> Goals = [];
        public List<War> Wars = [];
    }

    static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Enums by name only: a number would read as a race or a class that does not exist.
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false), new SideConverter(), new HeroIdConverter(), new ResearchLevelsConverter() },
    };

    public static string Serialize(Galaxy g, long? savedAt = null, string? name = null)
    {
        var save = new SavedGalaxy
        {
            Version = Version, SavedAt = savedAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Time = g.Time, Player = g.Player,
            W = g.W, H = g.H, Planets = g.Planets, Lanes = g.Lanes,
            Fleets = g.Fleets.Values.Select(f =>
            {
                var copy = f.Copy();
                copy.BattleId = null;
                return copy;
            }).ToList(),
            Factions = [.. g.Factions.Values], NextId = g.NextId, Seed = g.Seed, Winner = g.Winner, Sides = true,
            Truces = g.Truces, Offers = g.Offers, Pacts = g.Pacts, Tributes = g.Tributes, Chronicle = g.Chronicle, Promises = g.Promises,
            Incidents = g.Incidents, NextIncident = g.NextIncident, NextRaid = g.NextRaid, IncidentSeed = g.IncidentSeed, Ongoing = g.Ongoing,
            Humans = g.Humans, Name = name, Courtships = g.Courtships, FleetCap = g.FleetCap, Talks = g.Talks, Nomads = g.Nomads,
            Control = g.Control, Holder = g.Holder, Held = g.Held,
            Sabotages = g.Sabotages, GhostSeed = g.GhostSeed, AiSeed = g.AiSeed, Threats = g.Threats, Goals = g.Goals, Wars = g.Wars,
        };
        return JsonSerializer.Serialize(save, Options);
    }

    static SavedGalaxy? Parse(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<SavedGalaxy>(Upgraded(text), Options) is { } s && Complete(s) ? s : null;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException or FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// A save's text without what the game no longer has, whose names would have it refused whole: the Lance of the First Age,
    /// done or under study, gives its fragments and credits back; an offer of several terms at once is gone, and its line in the chronicle.
    /// </summary>
    static string Upgraded(string text)
    {
        const string lance = "firstLance", bundle = "bundle";
        if (!text.Contains($"\"{lance}\"") && !text.Contains($"\"{bundle}\"") || JsonNode.Parse(text) is not JsonObject save) return text;
        static bool Is(JsonNode? n, string word) => n is JsonValue v && v.TryGetValue(out string? s) && s == word;
        foreach (var f in (save["factions"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (f["ancient"] is not JsonObject a) continue;
            var studied = a["done"] is JsonArray done && done.RemoveAll(t => Is(t, lance)) > 0;
            if (a["study"] is JsonObject study && Is(study["tech"], lance)) studied |= a.Remove("study");
            if (!studied) continue;
            void Back(JsonObject o, string name, int n) => o[name] = (o[name] is JsonValue v && v.TryGetValue(out double had) ? had : 0) + n;
            Back(a, "weapon", 2);
            Back(a, "core", 1);
            Back(f, "credits", 3000);
        }
        (save["offers"] as JsonArray)?.RemoveAll(o => o is JsonObject offer && Is(offer["kind"], bundle));
        (save["chronicle"] as JsonArray)?.RemoveAll(e => e is JsonObject entry && Is(entry["deal"], bundle));
        return save.ToJsonString();
    }

    /// <summary>
    /// Whether a save as read holds no null where the code expects none, and no enum value that
    /// does not exist, at any depth: a damaged or forged file is refused as it is read, rather than
    /// crashing the list of saves or the game later. The fields are walked as the serializer filled
    /// them, each checked against what its declaration says (the simulation's nullable annotations).
    /// A battle save's world is checked the same way (BattleSaves).
    /// </summary>
    internal static bool Complete(object root)
    {
        var context = new NullabilityInfoContext();
        var declared = new Dictionary<FieldInfo, NullabilityInfo>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<object>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var o = pending.Pop();
            var type = o.GetType();
            if (type.Namespace?.StartsWith("SandboxShip", StringComparison.Ordinal) != true || (!type.IsValueType && !seen.Add(o))) continue;
            foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!declared.TryGetValue(f, out var info)) declared[f] = info = context.Create(f);
                if (!Fits(f.GetValue(o), info, pending)) return false;
            }
        }
        return true;
    }

    /// <summary>A value against its declaration: null only where it may be, an enum one of its values, a collection's items as their type says; ours are walked next.</summary>
    static bool Fits(object? v, NullabilityInfo? declared, Stack<object> pending)
    {
        if (v is null) return declared is null || declared.ReadState != NullabilityState.NotNull;
        if (v is string) return true;
        if (v is Enum e) return e.GetType().IsDefined(typeof(FlagsAttribute), false) || Enum.IsDefined(e.GetType(), e);
        if (v is IDictionary d)
        {
            var value = declared?.GenericTypeArguments is [_, var second] ? second : null;
            foreach (DictionaryEntry entry in d)
            {
                if (!Fits(entry.Key, null, pending) || !Fits(entry.Value, value, pending)) return false;
            }
            return true;
        }
        if (v is IEnumerable items)
        {
            var item = declared?.ElementType ?? (declared?.GenericTypeArguments is [var only] ? only : null);
            foreach (var i in items)
            {
                if (!Fits(i, item, pending)) return false;
            }
            return true;
        }
        pending.Push(v);
        return true;
    }

    /// <summary>Null when the text is not a save of this version.</summary>
    public static Galaxy? Deserialize(string text)
    {
        var s = Parse(text);
        if (s is null || !Reads(s.Version) || s.Planets.Count == 0 || !Sane(s)) return null;
        var g = new Galaxy
        {
            Time = s.Time, Player = s.Player, W = s.W, H = s.H, Planets = s.Planets, Lanes = s.Lanes, NextId = s.NextId, Seed = s.Seed, Winner = s.Winner,
            Truces = s.Truces, Offers = s.Offers, Pacts = s.Pacts, Tributes = s.Tributes, Chronicle = s.Chronicle, Promises = s.Promises,
            Incidents = s.Incidents, NextIncident = s.NextIncident, NextRaid = s.NextRaid, IncidentSeed = s.IncidentSeed, Ongoing = s.Ongoing,
            Humans = s.Humans, Courtships = s.Courtships, FleetCap = s.FleetCap, Talks = s.Talks,
            Nomads = s.Nomads == NomadLevel.Off && s.Planets.Exists(p => p.Camp) ? NomadLevel.Few : s.Nomads,
            Control = s.Control, Holder = s.Holder, Held = s.Held,
            Sabotages = s.Sabotages, GhostSeed = s.GhostSeed, AiSeed = s.AiSeed, Threats = s.Threats, Goals = s.Goals, Wars = s.Wars ?? [],
        };
        foreach (var f in s.Fleets)
        {
            // No more veterans than ships, whatever the file says.
            f.Ranks.Fit(f.Ships);
            g.Fleets[f.Id] = f;
        }
        // Planets and sides out of range would bring down the view or the step that looks them up.
        g.Chronicle.RemoveAll(e => !Galaxies.SaneEntry(e, g));
        g.Promises.RemoveAll(p => (uint)p.Planet >= (uint)g.Planets.Count || !s.Factions.Exists(f => f.Id == p.Asker) || !s.Factions.Exists(f => f.Id == p.Helper));
        g.Offers.RemoveAll(o => o.Planet is int planet && (uint)planet >= (uint)g.Planets.Count);
        g.Pacts.RemoveAll(p => p.Target is Side t && !s.Factions.Exists(f => f.Id == t));
        g.Courtships.RemoveAll(c => (uint)c.Planet >= (uint)g.Planets.Count || !s.Factions.Exists(f => f.Id == c.Side) || !double.IsFinite(c.Remaining));
        foreach (var f in s.Factions) f.Weariness = double.IsFinite(f.Weariness) ? Math.Clamp(f.Weariness, 0, Galaxies.WearyMax) : 0;
        foreach (var f in s.Factions)
        {
            if (!s.Sides)
            {
                f.Race = (Faction)f.Id.Id;
                f.Color = Worlds.DefaultColor(f.Id, f.Race);
            }
            g.Factions[f.Id] = f;
        }
        Galaxies.SaneTalks(g);
        Galaxies.SaneBargains(g);
        // A forged list of threats or goals is bounded and kept to what exists, as the lists of promises and offers are.
        g.Threats.RemoveAll(t => !Galaxies.SaneThreat(g, t));
        g.Goals.RemoveAll(x => !Galaxies.SaneGoal(g, x));
        if (g.Threats.Count > Lobby.MaxSeats * Lobby.MaxSeats) g.Threats.RemoveRange(Lobby.MaxSeats * Lobby.MaxSeats, g.Threats.Count - Lobby.MaxSeats * Lobby.MaxSeats);
        if (g.Goals.Count > Lobby.MaxSeats * Lobby.MaxSeats) g.Goals.RemoveRange(Lobby.MaxSeats * Lobby.MaxSeats, g.Goals.Count - Lobby.MaxSeats * Lobby.MaxSeats);
        Galaxies.SaneWars(g);
        Galaxies.SaneActs(g);
        return g;
    }

    /// <summary>
    /// The map as a game leaves it, whatever the file says. Planets in their order, at places that
    /// are numbers; what they hold within what a game reaches, as a snapshot reads it: a station
    /// past its last level brought down the battle fought there, a billion platforms froze it and
    /// the map, which draws a mark a level. Lanes, rally points, fleets and random events between
    /// planets that exist, the others left out; a fleet's ships within a battle's reserve, never
    /// below zero; times, costs and shares that are numbers. False for a map that cannot be read.
    /// </summary>
    static bool Sane(SavedGalaxy s)
    {
        if (!double.IsFinite(s.W) || !double.IsFinite(s.H) || s.W <= 0 || s.H <= 0) return false;
        // No more sides than a galaxy holds, a lobby's seats (the Errants hold their planets without
        // one): the promises, pacts and courtships are each checked against the sides below, and a
        // file with thousands of them froze the game for minutes as it read (the load screen reads
        // the latest save as it opens).
        if (s.Factions.Count > Lobby.MaxSeats) return false;
        // The map's own parts, a few times the largest galaxy made (GalaxyGen.Sizes): a 4 MiB file of them takes the paths, the
        // interceptions and the AI minutes each time they are asked for.
        if (s.Planets.Count > MaxPlanets || s.Lanes.Count > MaxLanes || s.Fleets.Count > MaxFleets || s.Ongoing.Count > MaxEvents) return false;
        var n = s.Planets.Count;
        bool Known(int planet) => (uint)planet < (uint)n;
        static int Count(int v) => Math.Clamp(v, 0, GalaxySnapshot.MaxLevel);
        static double Amount(double v) => double.IsFinite(v) ? Math.Max(0, v) : 0;
        static double Share(double v, double otherwise) => double.IsFinite(v) ? Math.Clamp(v, 0, 1) : otherwise;
        static void Ships(ShipCounts ships)
        {
            foreach (var (c, count) in ships.ToList())
            {
                if (count <= 0) ships.Remove(c);
                else ships[c] = Math.Min(count, MaxOfAClass);
            }
        }
        for (var i = 0; i < n; i++)
        {
            var p = s.Planets[i];
            if (p.Id != i || !double.IsFinite(p.X) || !double.IsFinite(p.Y)) return false;
            p.Station = Math.Clamp(p.Station, 0, Station.Levels.Count);
            // A battle may leave the platforms a level above what the map builds.
            p.PlatformTier = Math.Clamp(p.PlatformTier, 1, 1 + Buildables.Defs[BuildableType.Platform].Tiers!.Count);
            (p.Platforms, p.Mines, p.MineSlots) = (Count(p.Platforms), Count(p.Mines), Count(p.MineSlots));
            (p.Lab, p.RepairDock, p.IonCannon, p.StarLance) = (Count(p.Lab), Count(p.RepairDock), Count(p.IonCannon), Count(p.StarLance));
            p.Landmark = Math.Clamp(p.Landmark, 0, 1);
            p.Academy = Math.Clamp(p.Academy, 0, Galaxies.AcademyLevels);
            Galaxies.FromOldSpecial(p);
            Galaxies.SaneSite(p);
            (p.Income, p.LanceCharge, p.Raising) = (Amount(p.Income), Amount(p.LanceCharge), Amount(p.Raising));
            if (p.Rally is int rally && !Known(rally)) p.Rally = null;
            if (p.Occupation is { } o && !double.IsFinite(o.Remaining)) p.Occupation = null;
            foreach (var queue in new[] { p.Units, p.Buildings })
            {
                if (queue.Count > Buildables.MaxQueue) queue.RemoveRange(Buildables.MaxQueue, queue.Count - Buildables.MaxQueue);
                foreach (var q in queue) (q.Remaining, q.Total, q.Cost) = (Amount(q.Remaining), Amount(q.Total), Amount(q.Cost));
            }
            p.Repeat = [.. p.Repeat.Distinct()];
        }
        foreach (var f in s.Factions)
        {
            Galaxies.SaneAncient(s.Planets, f);
            // The AI indexes the planets by these two as it plans: one off the map fails at its first turn.
            if (f.AI is { } ai)
            {
                if (ai.Staging is int staging && !Known(staging)) ai.Staging = null;
                if (ai.Target is int target && !Known(target)) ai.Target = null;
            }
        }
        s.Lanes.RemoveAll(l => !Known(l.A) || !Known(l.B));
        // A fleet is somewhere (At) or on its way (To): one that is neither is nowhere the AI could take it from.
        s.Fleets.RemoveAll(f => !Known(f.From) || !Known(f.Came) || f.At is null && f.To is null || f.At is int at && !Known(at) || f.To is int to && !Known(to) || !f.Path.TrueForAll(Known));
        foreach (var f in s.Fleets)
        {
            Ships(f.Ships);
            f.Heroes = [.. f.Heroes.Distinct()];
            (f.Progress, f.Condition) = (Share(f.Progress, 0), Share(f.Condition, 1));
            f.ArrivedAt = Amount(f.ArrivedAt);
            // A ghost's mission and autonomy are times of the galaxy: numbers, and only a ghost has any.
            f.MissionAt = Amount(f.MissionAt);
            if (f.AwaySince is double away && !double.IsFinite(away)) f.AwaySince = null;
            if (!f.IsGhost) (f.Mission, f.Revealed, f.AwaySince) = (GhostMission.None, false, null);
            // A fleet a raid holds is a docked one, its end a time no later than a whole hold from now; a ghost is never held, nor a band of the Errants (nothing frees a band that is its own hold).
            if (f.HeldUntil is double held) f.HeldUntil = f.At is null || f.IsGhost || f.Side == Faction.Errant || !double.IsFinite(held) ? null : Math.Min(held, Amount(s.Time) + Galaxies.CaptiveHold);
            // Battles are not saved (Serialize): their fleets fight again from the map.
            f.BattleId = null;
            Galaxies.SaneTraining(f);
            Galaxies.SaneDig(s.Planets, f);
        }
        if (!Enum.IsDefined(s.Nomads)) s.Nomads = NomadLevel.Off;
        if (!s.Control || s.Holder is not Side holder || !s.Factions.Exists(f => f.Id == holder)) s.Holder = null;
        s.Held = s.Holder is null ? 0 : Math.Clamp(Amount(s.Held), 0, Galaxies.ControlTime);
        s.NextRaid = Amount(s.NextRaid);
        s.Ongoing.RemoveAll(i => !Enum.IsDefined(i.Kind) || !Known(i.Planet) || i.Other != -1 && !Known(i.Other) || !double.IsFinite(i.Remaining));
        foreach (var i in s.Ongoing) Ships(i.Ships);
        s.GhostSeed = Math.Clamp(s.GhostSeed, 0, int.MaxValue);
        s.AiSeed = Math.Clamp(s.AiSeed, 0, int.MaxValue);
        s.Sabotages.RemoveAll(b => !Enum.IsDefined(b.Kind) || !Known(b.Planet) || !double.IsFinite(b.Until) || !s.Factions.Exists(f => f.Id == b.By));
        if (s.Sabotages.Count > 4 * n) s.Sabotages.RemoveRange(4 * n, s.Sabotages.Count - 4 * n);
        return true;
    }

    /// <summary>
    /// Returns false when the file cannot be written (disk full, no rights), and for the tutorial's
    /// galaxy, which never takes the place of a save. `name`: the one the player gave it, if any.
    /// </summary>
    public static bool Save(Galaxy g, string path, string? name = null, long? savedAt = null)
    {
        // A real save was once lost to a tutorial that wrote over it: this is the last line before the disk.
        if (g.Tutorial) return false;
        try
        {
            // Written aside first, then moved over: a crash mid-write never eats the old save.
            var temp = path + ".tmp";
            File.WriteAllText(temp, Serialize(g, savedAt, name));
            File.Move(temp, path, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// The most a save may weigh. A real one stays within tens of kilobytes, the chronicle kept
    /// short (GalaxyAccords.ChronicleMax); past this, the file is not read at all, since the list of
    /// saves and the home screen read every save whole.
    /// </summary>
    public const long MaxBytes = 4 << 20;

    static string? Read(string path)
    {
        try
        {
            return File.Exists(path) && new FileInfo(path).Length <= MaxBytes ? File.ReadAllText(path) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static Galaxy? Load(string path) => Read(path) is string text ? Deserialize(text) : null;

    public static SaveInfo? Info(string path)
    {
        var s = Read(path) is string text ? Parse(text) : null;
        if (s is null || !Reads(s.Version)) return null;
        var race = s.Sides ? s.Factions.Find(f => f.Id == s.Player)?.Race ?? (Faction)s.Player.Id : (Faction)s.Player.Id;
        // A side without a race of the game (a forged file): the list would fail as it names it.
        if (!Enum.IsDefined(race)) return null;
        // What the list shows, no longer than the game writes it: a save's name as one is typed, the
        // other players' names as a lobby takes them, as many as its seats.
        var others = string.Join(", ", s.Humans.Where(h => h.Key != s.Player).Take(Lobby.MaxSeats - 1).Select(h => Clip(h.Value, Net.LobbyRoom.MaxName)));
        return new SaveInfo(Replays.SaneTime(s.SavedAt), s.Player, race, s.Planets.Count(p => p.Owner == s.Player), others, s.Name is null ? null : Clip(s.Name, BattleSaves.MaxName));
    }

    static string Clip(string s, int most) => s.Length <= most ? s : s[..most];

    public static void Clear(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing to clear, or nothing we may clear: either way the save stays unreadable to us.
        }
    }

    /// <summary>
    /// Sides are written as their number, as values and as dictionary keys. Older saves wrote a
    /// race's name, "klaed": that race's own side.
    /// </summary>
    sealed class SideConverter : JsonConverter<Side>
    {
        static Side Parse(string? s)
        {
            if (int.TryParse(s, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id)) return new Side(id);
            if (Enum.TryParse<Faction>(s, true, out var race) && Enum.IsDefined(race)) return race;
            throw new JsonException($"Camp inconnu : {s}");
        }

        public override Side Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.Number when reader.TryGetInt32(out var id) && id >= 0 => new Side(id),
            JsonTokenType.String => Parse(reader.GetString()),
            _ => throw new JsonException("Camp illisible"),
        };

        public override void Write(Utf8JsonWriter writer, Side value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Id);
        public override Side ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(reader.GetString());
        public override void WriteAsPropertyName(Utf8JsonWriter writer, Side value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
    }

    /// <summary>Heroes are written "klaed-admiral", as values and as dictionary keys.</summary>
    sealed class HeroIdConverter : JsonConverter<HeroId>
    {
        static HeroId Parse(string? s)
        {
            var parts = (s ?? "").Split('-');
            if (parts.Length != 2 || !Enum.TryParse<Faction>(parts[0], true, out var faction) || !Enum.TryParse<HeroRole>(parts[1], true, out var role))
                throw new JsonException($"Héros inconnu : {s}");
            // A pair of defined enums is not a hero: the Errants have none, and every table of heroes is indexed by the pair.
            var id = new HeroId(faction, role);
            return Data.Heroes.Defs.ContainsKey(id) ? id : throw new JsonException($"Héros inconnu : {s}");
        }

        public override HeroId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(reader.GetString());
        public override void Write(Utf8JsonWriter writer, HeroId value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
        public override HeroId ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(reader.GetString());
        public override void WriteAsPropertyName(Utf8JsonWriter writer, HeroId value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
    }

    /// <summary>Research levels as { "weapons": 1, ... }.</summary>
    sealed class ResearchLevelsConverter : JsonConverter<ResearchLevels>
    {
        static string Name(TechId t) => JsonNamingPolicy.CamelCase.ConvertName(t.ToString());

        public override ResearchLevels Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var levels = new ResearchLevels();
            using var doc = JsonDocument.ParseValue(ref reader);
            foreach (var t in Techs.All)
            {
                if (doc.RootElement.TryGetProperty(Name(t), out var v)) levels[t] = Math.Clamp(v.GetInt32(), 0, Techs.Defs[t].MaxLevel);
            }
            return levels;
        }

        public override void Write(Utf8JsonWriter writer, ResearchLevels value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            foreach (var t in Techs.All) writer.WriteNumber(Name(t), value[t]);
            writer.WriteEndObject();
        }
    }
}
