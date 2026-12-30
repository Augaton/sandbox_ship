// Galaxy snapshots (not in the web version): what one side's team knows of the campaign,
// written by the host for each player and read into the player's own copy of the galaxy, its
// replica. No step ever runs on a replica: it only changes when a snapshot is read into it.
// What never changes goes once, reliably, as the chart (WriteChart): the map's size, its lanes,
// and each planet's name, place, income and mine slots. Every snapshot is whole otherwise. The
// writer is here, the reader in GalaxySnapshotRead.cs.
//
// Chart, little-endian; "n" is a 7-bit encoded int (ids, counts, sides, levels):
//   u32 magic "GCHT", u16 version, f32 width, f32 height, n lanes, each: n a, n b; n planets, each:
//   string name, f32 x, y, income, n mine slots, n home + 1 (the faction whose fortified capital it was, 0 for none)
//
// Snapshot:
//   header    u32 magic "GSNP", u16 version, n viewer
//   galaxy    f64 time, f32 speed, u8 flags (paused, winner), [n winner]
//   humans    n count; each: n side, string name
//   planets   n count, the chart's; each: see WritePlanet. Ownership is known everywhere, what guards a planet
//             only where the team has eyes (Galaxies.Known); queues, loops and rally points only the viewer's own
//   fleets    n count; each: see WriteFleet. Those the team sees (Galaxies.FleetVisible: no enemy ghost, until it is found out), and the
//             Errants', whose guard all know; their veterans with their ships
//   sides     n count; each: n side, u8 race, n team, u32 color, u8 flags (eliminated, AI, viewer, grudge), [f32 grudge
//             of an AI against the viewer], [an AI's u8 personality, f32 trust in the viewer]; the viewer's own also its
//             economy (credits, research, hero delays)
//   battles   n count; each: see WriteBattle. Those that hold the galaxy (waiting or commanded), and the others the team knows of
//   truces    n count; each: n a, n b, f32 left, u8 flags (prolonged, opening peace, lasting)
//   pacts     n count; each: u8 kind, n a, n b, n target + 1, f32 left, f32 age
//   tributes  n count; each: n payer, n payee, f32 per minute, f32 left
//   offers    n count; each: n from, n to, u8 kind, f32 amount, u8 per minute, f32 left. Those to or from the viewer
//   incidents n count; each: u8 kind, n planet, n other + 1, f32 left, ships
//   sabotages n count; each: u8 kind, n planet, n by, f32 left. Production halted: to the planet's team and the ghost's; shields and intelligence: the ghost's
//   courtships n count; each: n side, n planet, f32 left
//   events    n count; each: u8 tag and its fields (see WriteEvent), those the viewer may know of
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

/// <summary>The galaxy's pace, as the host sets it for everyone: its speed, and whether it is paused.</summary>
public readonly record struct GalaxyClock(double Speed, bool Paused);

public static partial class GalaxySnapshot
{
    /// <summary>
    /// Bumped with any change to the layout, the chart's included: a reader refuses any other
    /// version. 2: the chart apart. 3: alliances, trade and tributes, offers of every kind, an
    /// AI's personality and trust. 4: a battle's toll (BattleEnded), occupations begun, rally points
    /// cancelled, ships told from other builds, each side's power in a battle in place of its hull and
    /// shields, what an AI asks the viewer for peace, a truce prolonged. 5: shared vision, joint wars,
    /// ultimatums, requests for help and bundles (pacts' targets, offers' terms), reputations, what an
    /// AI would answer the viewer and why it trusts it, the chronicle, promises of help. 6: the
    /// fortified capitals in the chart, the opening peace among the truces' flags; lasting peace,
    /// a pact's age, each side's weariness and the research of those at peace with the viewer,
    /// tech deals' tech, what an AI answers a lasting peace, courtships, the new events. 7: an
    /// AI's counter-offers (offers' and DealOffered's Counter), no more the peace price an AI asks.
    /// 8: the veterans of fleets and of what each side brings to a battle, the military academy.
    /// 9: the nomad camps (a planet's flag) and a caravan's fleet in the random events.
    /// 10: the military academy's level (a planet's), and the viewer's fleets in formation.
    /// 11: a raid's credits and its repelled flag in IncidentEnded; the Disturbed incident.
    /// 12: ghosts (a fleet's found-out flag and, for its owner, its mission, autonomy, presence and the planet's detection), what they left on
    /// planets (sabotages), a found-out ghost's battle flag, five events.
    /// 13: the ancient researches: a ruin's site (what it holds, its guard, who dug it), the Institute (a planet's), each side's mistrust, the viewer's own ancient
    /// state and fleets digging, six new events.
    /// 14: the diplomacy of acts: what an AI keeps of the viewer (acts, a favour owed, a wait for support, what it would answer a request for support), the viewer's
    /// threats and goals, a notice's subject among the offers and in DealOffered, the news event.
    /// 15: a goal's kind (take, defend, destroy), its enemy and the value destroyed; a news item's kind of goal.
    /// 16: a fleet a raid holds (a flag, the time left before it is carried off; the fleet flags become a varint), the FleetHeld event, the nomads level in the chart.
    /// 17: no more terms in an offer nor in DealOffered (the bundle is gone), one weapon's charge in the viewer's ancient state;
    /// victory by control: whether it counts (the chart), who holds the galaxy and since when, the ControlChanged event.
    /// </summary>
    public const ushort Version = 19;
    const uint Magic = 0x504E5347, ChartMagic = 0x54484347;

    /// <summary>What never changes in a campaign (see the layout above): sent once to each player, before its first snapshot.</summary>
    public static byte[] Chart(Galaxy g)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms))
        {
            w.Write(ChartMagic);
            w.Write(Version);
            w.Write((float)g.W);
            w.Write((float)g.H);
            w.Write((byte)g.Nomads);
            w.Write(g.Control);
            w.Write7BitEncodedInt(g.Lanes.Count);
            foreach (var (a, b) in g.Lanes)
            {
                w.Write7BitEncodedInt(a);
                w.Write7BitEncodedInt(b);
            }
            w.Write7BitEncodedInt(g.Planets.Count);
            foreach (var p in g.Planets)
            {
                w.Write(p.Name);
                w.Write((float)p.X);
                w.Write((float)p.Y);
                w.Write((float)p.Income);
                w.Write7BitEncodedInt(p.MineSlots);
                w.Write7BitEncodedInt(p.Home is Side home ? home.Id + 1 : 0);
            }
        }
        return ms.ToArray();
    }

    enum Tag : byte
    {
        BattleStarted = 1, BattleEnded, Captured, PlanetBuilt, TechResearched, BountyPaid, GalaxyVictory, DealOffered, TruceSigned,
        TruceEnded, IncidentStarted, IncidentEnded, RuinsExplored, LanceFired, DealRefused, PactSigned, PactEnded, TributeSigned, TributeEnded,
        OccupationBegun, RallyCancelled, UltimatumEnded, PlanetCeded, HelpAnswered, AiSaid, PeaceOver, Concluded, PeaceDenounced, CourtshipBegun, Joined,
        GhostSpotted, GhostMissionDone, PlanetSabotaged, GhostRecalled, GhostSwept,
        RuinsProbed, RuinsDug, DigLost, DigBeaten, StudyDone, AncientFired, DiploNews, FleetHeld, ControlChanged, BargainClosed,
    }

    /// <summary>
    /// Events that must reach the player: every notice the map gives. Over the network they go on
    /// the reliable channel (`vital` in Write), not in the snapshot, which may be lost. A battle
    /// starting is not one: the battles listed in each snapshot say it.
    /// </summary>
    public static bool Vital(GalaxyEvent ev) => ev is not BattleStarted;

    /// <summary>
    /// Writes what `viewer`'s team knows of the galaxy. `events` are those since the previous
    /// snapshot to this viewer, by default the galaxy's own; with `vital`, those that must reach
    /// the player go there instead (a count, then the events), for the reliable channel.
    /// </summary>
    public static void Write(Galaxy g, Side viewer, BinaryWriter w, IReadOnlyList<GalaxyEvent>? events = null, BinaryWriter? vital = null,
        GalaxyClock clock = default)
    {
        w.Write(Magic);
        w.Write(Version);
        w.Write7BitEncodedInt(viewer.Id);
        w.Write(g.Time);
        w.Write((float)clock.Speed);
        w.Write((byte)((clock.Paused ? 1 : 0) | (g.Winner is not null ? 2 : 0) | (g.Holder is not null ? 4 : 0)));
        if (g.Winner is Side winner) w.Write7BitEncodedInt(winner.Id);
        if (g.Holder is Side holder)
        {
            w.Write7BitEncodedInt(holder.Id);
            w.Write((float)g.Held);
        }
        w.Write7BitEncodedInt(g.Humans.Count);
        foreach (var (side, name) in g.Humans)
        {
            w.Write7BitEncodedInt(side.Id);
            w.Write(name);
        }
        var seen = VisiblePlanets(g, viewer);
        w.Write7BitEncodedInt(g.Planets.Count);
        foreach (var p in g.Planets) WritePlanet(g, w, p, viewer, seen);
        var fleets = g.Fleets.Values.Where(f => FleetVisible(g, viewer, f, seen) || f.Side == Faction.Errant).ToList();
        w.Write7BitEncodedInt(fleets.Count);
        foreach (var f in fleets) WriteFleet(g, w, f, viewer);
        WriteSides(g, w, viewer);
        var battles = g.Battles.Where(b => Told(g, b, viewer, seen)).ToList();
        w.Write7BitEncodedInt(battles.Count);
        foreach (var b in battles) WriteBattle(w, b, viewer);
        w.Write7BitEncodedInt(g.Truces.Count);
        foreach (var t in g.Truces)
        {
            w.Write7BitEncodedInt(t.A.Id);
            w.Write7BitEncodedInt(t.B.Id);
            w.Write((float)t.Remaining);
            w.Write((byte)((t.Renewed ? 1 : 0) | (t.Opening ? 2 : 0) | (t.Lasting ? 4 : 0)));
        }
        w.Write7BitEncodedInt(g.Pacts.Count);
        foreach (var p in g.Pacts)
        {
            w.Write((byte)p.Kind);
            w.Write7BitEncodedInt(p.A.Id);
            w.Write7BitEncodedInt(p.B.Id);
            WriteSide(w, p.Target);
            w.Write((float)p.Remaining);
            w.Write((float)(g.Time - p.Since));
            WriteSide(w, p.Lord);
        }
        w.Write7BitEncodedInt(g.Tributes.Count);
        foreach (var t in g.Tributes)
        {
            w.Write7BitEncodedInt(t.Payer.Id);
            w.Write7BitEncodedInt(t.Payee.Id);
            w.Write((float)t.PerMinute);
            w.Write((float)t.Remaining);
        }
        var offers = g.Offers.Where(o => o.From == viewer || o.To == viewer).ToList();
        w.Write7BitEncodedInt(offers.Count);
        foreach (var o in offers)
        {
            w.Write7BitEncodedInt(o.From.Id);
            w.Write7BitEncodedInt(o.To.Id);
            w.Write((byte)o.Kind);
            w.Write((float)o.Amount);
            w.Write(o.PerMinute);
            w.Write((float)o.Remaining);
            WriteSide(w, o.Target);
            w.Write7BitEncodedInt((o.Planet ?? -1) + 1);
            w.Write((byte)(o.Tech is TechId t ? (int)t + 1 : 0));
            w.Write(o.Counter);
            w.Write((byte)o.Note);
            if (o.Terms is not { } terms) continue;
            Commands.WriteBargain(w, terms);
            w.Write7BitEncodedInt(o.Id);
            w.Write7BitEncodedInt(o.Flow);
        }
        // The chronicle the viewer may read: what concerns it, and what all know of the others'
        // truces, alliances and joint wars. The latest ChronicleSent lines, counted from the end.
        var (first, lines) = (g.Chronicle.Count, 0);
        for (var i = g.Chronicle.Count - 1; i >= 0 && lines < ChronicleSent; i--)
        {
            if (!Readable(g.Chronicle[i], viewer)) continue;
            lines++;
            first = i;
        }
        w.Write7BitEncodedInt(lines);
        for (var i = first; i < g.Chronicle.Count; i++)
        {
            var e = g.Chronicle[i];
            if (!Readable(e, viewer)) continue;
            w.Write((float)e.Time);
            w.Write((byte)e.Kind);
            w.Write((byte)e.Deal);
            w.Write7BitEncodedInt(e.A.Id);
            w.Write7BitEncodedInt(e.B.Id);
            WriteSide(w, e.By);
            w.Write((float)e.Amount);
            w.Write7BitEncodedInt(e.Extra + 1);
        }
        var promised = 0;
        foreach (var p in g.Promises) if (p.Asker == viewer || p.Helper == viewer) promised++;
        w.Write7BitEncodedInt(promised);
        foreach (var p in g.Promises)
        {
            if (p.Asker != viewer && p.Helper != viewer) continue;
            w.Write7BitEncodedInt(p.Asker.Id);
            w.Write7BitEncodedInt(p.Helper.Id);
            w.Write7BitEncodedInt(p.Planet);
            w.Write((float)p.Remaining);
        }
        var threats = g.Threats.Where(t => t.From == viewer || t.To == viewer).ToList();
        w.Write7BitEncodedInt(threats.Count);
        foreach (var t in threats)
        {
            w.Write7BitEncodedInt(t.From.Id);
            w.Write7BitEncodedInt(t.To.Id);
            w.Write7BitEncodedInt((t.Planet ?? -1) + 1);
            w.Write((float)t.Amount);
            w.Write((float)t.Remaining);
        }
        var wars = g.Wars.Where(x => x.A == viewer || x.B == viewer).ToList();
        w.Write7BitEncodedInt(wars.Count);
        foreach (var x in wars)
        {
            w.Write7BitEncodedInt(x.A.Id);
            w.Write7BitEncodedInt(x.B.Id);
            w.Write((float)x.Score);
            w.Write7BitEncodedInt((x.ClaimA ?? -1) + 1);
            w.Write7BitEncodedInt((x.ClaimB ?? -1) + 1);
            w.Write(x.SinceA);
            w.Write(x.SinceB);
        }
        var goals = g.Goals.Where(x => x.A == viewer || x.B == viewer).ToList();
        w.Write7BitEncodedInt(goals.Count);
        foreach (var x in goals)
        {
            w.Write7BitEncodedInt(x.A.Id);
            w.Write7BitEncodedInt(x.B.Id);
            w.Write7BitEncodedInt(x.Planet);
            // A goal saved before its time stopped at nothing may hold less (UpdateGoals): the replica takes no negative time.
            w.Write((float)Math.Max(0, x.Remaining));
            w.Write((float)x.Need);
            w.Write((float)x.ShareA);
            w.Write((float)x.ShareB);
            w.Write((byte)x.Kind);
            WriteSide(w, x.Foe);
            w.Write((float)x.Done);
        }
        w.Write7BitEncodedInt(g.Ongoing.Count);
        foreach (var i in g.Ongoing)
        {
            w.Write((byte)i.Kind);
            w.Write7BitEncodedInt(i.Planet);
            w.Write7BitEncodedInt(i.Other + 1);
            w.Write((float)i.Remaining);
            WriteShips(w, i.Ships);
            w.Write7BitEncodedInt(i.Fleet);
        }
        w.Write7BitEncodedInt(g.Courtships.Count);
        foreach (var c in g.Courtships)
        {
            w.Write7BitEncodedInt(c.Side.Id);
            w.Write7BitEncodedInt(c.Planet);
            w.Write((float)c.Remaining);
        }
        var marks = g.Sabotages.Where(b => Allies(g, b.By, viewer) || b.Kind == SabotageKind.Production && g.Planets[b.Planet].Owner is Side o && Allies(g, o, viewer)).ToList();
        w.Write7BitEncodedInt(marks.Count);
        foreach (var b in marks)
        {
            w.Write((byte)b.Kind);
            w.Write7BitEncodedInt(b.Planet);
            // The victim learns that its production is halted, not by whom (PlanetSabotaged): a viewer who is not the saboteur's ally gets its own side.
            w.Write7BitEncodedInt(Allies(g, b.By, viewer) ? b.By.Id : viewer.Id);
            w.Write((float)Math.Max(0, b.Until - g.Time));
        }
        var told = (events ?? g.Events).Where(ev => Tells(g, viewer, ev, seen)).ToList();
        var kept = vital is null ? told : told.Where(ev => !Vital(ev)).ToList();
        w.Write7BitEncodedInt(kept.Count);
        foreach (var ev in kept) WriteEvent(w, ev);
        if (vital is null) return;
        var sent = told.Where(Vital).ToList();
        vital.Write7BitEncodedInt(sent.Count);
        foreach (var ev in sent) WriteEvent(vital, ev);
    }

    // Planet flags.
    const int Owned = 1, Seen = 2, Occupied = 4, Own = 8, Rallied = 16, Camped = 32;

    const int HasLab = 1, HasDock = 2, HasCannon = 4, HasLandmark = 8, HasLance = 16, HasInstitute = 32;

    // A ruin's flags: it has a site, someone dug it, the viewer knows what it holds.
    const int HasSite = 1, Dug = 2, KnownSite = 4;

    /// <summary>
    /// u8 special (255: none: ruins explored go), u8 flags, [n owner]; where the team has eyes: n
    /// station, mines, platforms, platform tier, u8 single buildings, [f32
    /// lance charge], n academy, [n occupier, f32 left]; for ruins, u8 flags, [n who dug it], [u8 what it holds, n its guard]; the viewer's own: its two queues, n loops (each u8
    /// class), [n rally point]. The rest is the chart's.
    /// </summary>
    static void WritePlanet(Galaxy g, BinaryWriter w, Planet p, Side viewer, HashSet<int> seen)
    {
        w.Write(p.Special is PlanetSpecial s ? (byte)s : byte.MaxValue);
        var known = Known(g, viewer, p, seen);
        var own = p.Owner == viewer;
        var occupied = known && p.Occupation is not null;
        w.Write((byte)((p.Owner is not null ? Owned : 0) | (known ? Seen : 0) | (occupied ? Occupied : 0) | (own ? Own : 0)
            | (own && p.Rally is not null ? Rallied : 0) | (p.Camp ? Camped : 0)));
        if (p.Owner is Side owner) w.Write7BitEncodedInt(owner.Id);
        if (known)
        {
            w.Write7BitEncodedInt(p.Station);
            w.Write7BitEncodedInt(p.Mines);
            w.Write7BitEncodedInt(p.Platforms);
            w.Write7BitEncodedInt(p.PlatformTier);
            w.Write((byte)((p.Lab > 0 ? HasLab : 0) | (p.RepairDock > 0 ? HasDock : 0) | (p.IonCannon > 0 ? HasCannon : 0) | (p.Landmark > 0 ? HasLandmark : 0)
                | (p.StarLance > 0 ? HasLance : 0) | (p.Institute > 0 ? HasInstitute : 0)));
            if (p.StarLance > 0) w.Write((float)p.LanceCharge);
            w.Write7BitEncodedInt(p.Academy);
            if (occupied)
            {
                w.Write7BitEncodedInt(p.Occupation!.Side.Id);
                w.Write((float)p.Occupation.Remaining);
            }
        }
        if (p.Special == PlanetSpecial.Ruins)
        {
            var site = p.Site;
            var told = site is not null && KnowsSite(g, viewer, p);
            w.Write((byte)((site is not null ? HasSite : 0) | (site?.DugBy is not null ? Dug : 0) | (told ? KnownSite : 0)));
            if (site?.DugBy is Side dug) w.Write7BitEncodedInt(dug.Id);
            if (told)
            {
                w.Write((byte)site!.Kind);
                w.Write7BitEncodedInt(site.Guard);
            }
        }
        if (!own) return;
        WriteQueue(w, p.Units);
        WriteQueue(w, p.Buildings);
        w.Write7BitEncodedInt(p.Repeat.Count);
        foreach (var c in p.Repeat) w.Write((byte)c);
        if (p.Rally is int rally) w.Write7BitEncodedInt(rally);
    }

    static void WriteQueue(BinaryWriter w, List<GalaxyQueueItem> queue)
    {
        w.Write7BitEncodedInt(queue.Count);
        foreach (var q in queue)
        {
            w.Write((byte)q.Kind);
            w.Write((byte)q.Cls);
            WriteHero(w, q.Hero);
            w.Write((float)q.Remaining);
            w.Write((float)q.Total);
            w.Write((float)q.Cost);
        }
    }

    // Fleet flags: `Unmasked`, a ghost found out; `Ghostly`, a ghost of the viewer's own, with its state; `Digs`, a fleet of the viewer's digging a ruin;
    // `Held`, a fleet a raid holds, with the seconds before it is carried off.
    const int Docked = 1, Moving = 2, Fighting = 4, Routed = 8, Trained = 16, Unmasked = 32, Ghostly = 64, Digs = 128, Held = 256;

    /// <summary>
    /// n id, n side, ships, veterans, heroes, n flags, [n docked at], n from, [n next, f32 progress],
    /// [n battle], f32 condition, [f32 left, f32 total, f32 price of the formation under way: the viewer's own only],
    /// [f32 left, f32 total of its dig: the same]; [f32 seconds left to a fleet a raid holds];
    /// [a ghost of the viewer's own: u8 mission, f32 mission left, f32 autonomy left, f32 time spent on its planet, n detection of that planet];
    /// the viewer's own on the move, n planets of its way after the next.
    /// </summary>
    static void WriteFleet(Galaxy g, BinaryWriter w, Fleet f, Side viewer)
    {
        w.Write7BitEncodedInt(f.Id);
        w.Write7BitEncodedInt(f.Side.Id);
        WriteShips(w, f.Ships);
        WriteRanks(w, f.Ranks, f.Ships);
        w.Write7BitEncodedInt(f.Heroes.Count);
        foreach (var h in f.Heroes) WriteHero(w, h);
        var routed = f.Side == viewer && f.To is not null;
        var training = f.Side == viewer ? f.Training : null;
        var ghost = f.Side == viewer && f.IsGhost;
        var digging = f.Side == viewer ? f.Dig : null;
        w.Write7BitEncodedInt((f.At is not null ? Docked : 0) | (f.To is not null ? Moving : 0) | (f.BattleId is not null ? Fighting : 0) | (routed ? Routed : 0)
            | (training is not null ? Trained : 0) | (f.Revealed ? Unmasked : 0) | (ghost ? Ghostly : 0) | (digging is not null ? Digs : 0) | (f.HeldUntil is not null ? Held : 0));
        if (f.At is int at) w.Write7BitEncodedInt(at);
        w.Write7BitEncodedInt(f.From);
        if (f.To is int to)
        {
            w.Write7BitEncodedInt(to);
            w.Write((float)f.Progress);
        }
        if (f.BattleId is int battle) w.Write7BitEncodedInt(battle);
        w.Write((float)f.Condition);
        if (training is not null)
        {
            w.Write((float)training.Remaining);
            w.Write((float)training.Total);
            w.Write((float)training.Cost);
        }
        if (ghost)
        {
            w.Write((byte)f.Mission);
            w.Write((float)MissionLeft(g, f));
            w.Write((float)AutonomyLeft(g, f));
            w.Write((float)Math.Max(0, g.Time - f.ArrivedAt));
            w.Write7BitEncodedInt(f.Detection);
        }
        if (digging is not null)
        {
            w.Write((float)digging.Remaining);
            w.Write((float)digging.Total);
        }
        if (f.HeldUntil is double until) w.Write((float)Math.Max(0, until - g.Time));
        if (!routed) return;
        w.Write7BitEncodedInt(f.Path.Count);
        foreach (var id in f.Path) w.Write7BitEncodedInt(id);
    }

    // Side flags.
    const int Out = 1, Bot = 2, Viewer = 4, Grudge = 8;

    /// <summary>The most chronicle lines a snapshot carries.</summary>
    const int ChronicleSent = 120;

    /// <summary>A chronicle line the viewer may read: its own, or a truce, an alliance or a joint war of others, which all know.</summary>
    static bool Readable(DiploEntry e, Side viewer) => e.A == viewer || e.B == viewer || e.Kind != ChronicleKind.Said
        && e.Deal is DealKind.Truce or DealKind.Alliance or DealKind.JointWar or DealKind.Peace or DealKind.Vassal && e.Kind is ChronicleKind.Signed or ChronicleKind.Broken or ChronicleKind.Expired or ChronicleKind.Ended;


    static void WriteSides(Galaxy g, BinaryWriter w, Side viewer)
    {
        w.Write7BitEncodedInt(g.Factions.Count);
        foreach (var f in g.Factions.Values)
        {
            var own = f.Id == viewer;
            var grudge = f.AI?.Grudges.GetValueOrDefault(viewer) ?? 0;
            w.Write7BitEncodedInt(f.Id.Id);
            w.Write((byte)f.Race);
            w.Write7BitEncodedInt(f.Team);
            w.Write(f.Color);
            w.Write((byte)((f.Eliminated ? Out : 0) | (f.AI is not null ? Bot : 0) | (own ? Viewer : 0) | (grudge > 0 ? Grudge : 0)));
            if (grudge > 0) w.Write((float)grudge);
            w.Write((float)f.Reputation);
            w.Write((float)f.Weariness);
            w.Write((float)f.Ancient.Mistrust);
            // What a faction at peace with the viewer knows, ready to trade (a tech deal); its own comes below.
            var open = !own && g.Factions.ContainsKey(viewer) && !AtWar(g, f.Id, viewer);
            w.Write(open);
            if (open)
            {
                w.Write7BitEncodedInt(Techs.All.Count);
                foreach (var t in Techs.All) w.Write7BitEncodedInt(f.Research[t]);
            }
            if (f.AI is { } ai)
            {
                w.Write((byte)ai.Personality);
                w.Write((float)ai.Trust.GetValueOrDefault(viewer));
                // Worked out here: a replica sees only part of the AI's fleets and income, so one
                // writes back what it was told rather than working it out again.
                var talks = !own && !f.Eliminated && g.Factions.ContainsKey(viewer);
                w.Write(talks);
                if (talks) WriteMind(w, ai, viewer, ai.Preview ?? GalaxyAi.Mind(g, f.Id, viewer));
            }
            if (!own) continue;
            w.Write(f.Credits);
            w.Write7BitEncodedInt(Techs.All.Count);
            foreach (var t in Techs.All) w.Write7BitEncodedInt(f.Research[t]);
            w.Write(f.Researching is not null);
            if (f.Researching is { } job) WriteJob(w, job);
            w.Write7BitEncodedInt(f.ResearchQueue.Count);
            foreach (var j in f.ResearchQueue) WriteJob(w, j);
            w.Write7BitEncodedInt(f.HeroCooldowns.Count);
            foreach (var (hero, wait) in f.HeroCooldowns)
            {
                WriteHero(w, hero);
                w.Write((float)wait);
            }
            WriteAncient(w, f.Ancient);
        }
    }

    /// <summary>The viewer's own ancient state: n fragments of each kind (3), n studies done (each u8), [u8 study, f32 left, f32 total], n ruins known, n probes (each n planet, f32 left), f32 charge of the Cataclysm.</summary>
    static void WriteAncient(BinaryWriter w, AncientState a)
    {
        w.Write7BitEncodedInt(a.Weapon);
        w.Write7BitEncodedInt(a.Hull);
        w.Write7BitEncodedInt(a.Core);
        w.Write7BitEncodedInt(a.Done.Count);
        foreach (var t in a.Done) w.Write((byte)t);
        w.Write(a.Study is not null);
        if (a.Study is { } s)
        {
            w.Write((byte)s.Tech);
            w.Write((float)s.Remaining);
            w.Write((float)s.Total);
        }
        w.Write7BitEncodedInt(a.Known.Count);
        foreach (var id in a.Known) w.Write7BitEncodedInt(id);
        w.Write7BitEncodedInt(a.Probes.Count);
        foreach (var p in a.Probes)
        {
            w.Write7BitEncodedInt(p.Planet);
            w.Write((float)p.Remaining);
        }
        w.Write((float)a.CataclysmCharge);
    }

    static void WriteJob(BinaryWriter w, ResearchJob job)
    {
        w.Write((byte)job.Tech);
        w.Write((float)job.Remaining);
        w.Write((float)job.Total);
        w.Write((float)job.Cost);
    }

    /// <summary>
    /// Whether the viewer hears of a battle: every one that holds the galaxy (waiting for a choice,
    /// or commanded), and the others where its team is in it, has eyes on the planet, or sees a fleet fighting.
    /// </summary>
    static bool Told(Galaxy g, GalaxyBattle b, Side viewer, HashSet<int> seen) =>
        b.Status != BattleStatus.Auto || Allies(g, b.Attacker, viewer) || Allies(g, b.Defender, viewer)
        || b.Lane is null && Known(g, viewer, g.Planets[b.PlanetId], seen)
        || g.Fleets.Values.Any(f => f.BattleId == b.Id && FleetVisible(g, viewer, f, seen));

    // Battle flags.
    const int OnLane = 1, Forces = 2, Hunted = 4;

    /// <summary>
    /// n id, n planet, u8 flags, [n lane a, b, f32 t], n attacker, n defender, u8 status, n choices
    /// (each n side, u8 status), n commanders (each n side), f32 elapsed; for the viewer's own, what
    /// each side brings, attacker first: ships, heroes, f32 power, its defenses (see WriteDefense), then its veterans.
    /// </summary>
    static void WriteBattle(BinaryWriter w, GalaxyBattle b, Side viewer)
    {
        var own = b.Attacker == viewer || b.Defender == viewer;
        w.Write7BitEncodedInt(b.Id);
        w.Write7BitEncodedInt(b.PlanetId);
        w.Write((byte)((b.Lane is not null ? OnLane : 0) | (own ? Forces : 0) | (b.NoRetreat ? Hunted : 0)));
        if (b.Lane is { } l)
        {
            w.Write7BitEncodedInt(l.A);
            w.Write7BitEncodedInt(l.B);
            w.Write((float)l.T);
        }
        w.Write7BitEncodedInt(b.Attacker.Id);
        w.Write7BitEncodedInt(b.Defender.Id);
        w.Write((byte)b.Status);
        w.Write7BitEncodedInt(b.Choices.Count);
        foreach (var (side, mode) in b.Choices)
        {
            w.Write7BitEncodedInt(side.Id);
            w.Write((byte)mode);
        }
        w.Write7BitEncodedInt(b.Commanders.Count);
        foreach (var side in b.Commanders) w.Write7BitEncodedInt(side.Id);
        w.Write((float)b.Elapsed);
        if (!own) return;
        foreach (var side in new[] { b.Attacker, b.Defender })
        {
            var force = ForceOf(b, side);
            WriteShips(w, force.Ships);
            w.Write7BitEncodedInt(force.Heroes.Count);
            foreach (var h in force.Heroes) WriteHero(w, h);
            w.Write((float)force.Power);
            WriteDefense(w, force.Defense);
            WriteRanks(w, force.Ranks, force.Ships);
        }
    }

    /// <summary>n station, platforms, mines, repair dock, ion cannon, platform tier, landmark.</summary>
    static void WriteDefense(BinaryWriter w, PlanetDefense d)
    {
        foreach (var n in new[] { d.Station, d.Platforms, d.Mines, d.RepairDock, d.IonCannon, d.PlatformTier, d.Landmark }) w.Write7BitEncodedInt(n);
    }

    /// <summary>Each side's losses, attacker first: ships, n heroes (each a hero); f32 the salvage of a raid beaten; u8 whether the planet's defenses follow, then those before and after.</summary>
    static void WriteToll(BinaryWriter w, BattleToll t)
    {
        foreach (var lost in new[] { t.Attacker, t.Defender })
        {
            WriteShips(w, lost.Ships);
            w.Write7BitEncodedInt(lost.Heroes.Count);
            foreach (var h in lost.Heroes) WriteHero(w, h);
        }
        w.Write((float)t.Salvage);
        w.Write(t.Before is not null && t.After is not null);
        if (t.Before is not { } before || t.After is not { } after) return;
        WriteDefense(w, before);
        WriteDefense(w, after);
    }

    /// <summary>n classes, each: u8 class, n count. Classes with none are left out.</summary>
    static void WriteShips(BinaryWriter w, ShipCounts ships)
    {
        var classes = Ships.All.Where(c => ships.Of(c) > 0).ToList();
        w.Write7BitEncodedInt(classes.Count);
        foreach (var c in classes)
        {
            w.Write((byte)c);
            w.Write7BitEncodedInt(ships.Of(c));
        }
    }

    /// <summary>n classes, each: u8 class, n of rank 1, 2, 3. Classes without veterans are left out, and none beyond `ships`.</summary>
    static void WriteRanks(BinaryWriter w, RankCounts ranks, ShipCounts ships)
    {
        // Most fleets have none: no copy of nothing, fleet after fleet, snapshot after snapshot.
        if (ranks.Count == 0)
        {
            w.Write7BitEncodedInt(0);
            return;
        }
        var fit = ranks.Clone();
        fit.Fit(ships);
        var classes = Ships.All.Where(c => fit.Of(c) > 0).ToList();
        w.Write7BitEncodedInt(classes.Count);
        foreach (var c in classes)
        {
            w.Write((byte)c);
            for (var rank = 1; rank <= Veterans.MaxRank; rank++) w.Write7BitEncodedInt(fit.Of(c, rank));
        }
    }

    static void WriteHero(BinaryWriter w, HeroId h)
    {
        w.Write((byte)h.Faction);
        w.Write((byte)h.Role);
    }

    /// <summary>
    /// Whether the viewer may hear of an event, as the map would tell it: what befalls its team,
    /// planets changing hands (known everywhere), truces, pacts and tributes, random events, ruins,
    /// star lances and the end of the campaign; a battle ending where its team has eyes; offers
    /// it made or got, and their refusals; an occupation of its team's planets; its own rally points cancelled.
    /// </summary>
    static bool Tells(Galaxy g, Side viewer, GalaxyEvent ev, HashSet<int> seen) => ev switch
    {
        BattleStarted s => g.Battles.Find(b => b.Id == s.BattleId) is { } b && (Allies(g, b.Attacker, viewer) || Allies(g, b.Defender, viewer)),
        BattleEnded e => Allies(g, e.Attacker, viewer) || Allies(g, e.Defender, viewer) || e.Lane is null && Known(g, viewer, g.Planets[e.PlanetId], seen),
        PlanetBuilt b => Allies(g, b.Side, viewer),
        TechResearched t => Allies(g, t.Side, viewer),
        BountyPaid b => Allies(g, b.Side, viewer),
        OccupationBegun o => Allies(g, o.From, viewer),
        RallyCancelled r => r.Side == viewer,
        GhostSpotted s => Allies(g, s.Intruder, viewer) || Allies(g, s.Owner, viewer),
        GhostMissionDone d => Allies(g, d.Side, viewer),
        PlanetSabotaged s => Allies(g, s.Owner, viewer),
        GhostRecalled c => Allies(g, c.Side, viewer),
        GhostSwept s => Allies(g, s.Side, viewer),
        RuinsProbed p => p.Side == viewer,
        DigLost d => d.Side == viewer,
        DigBeaten d => d.Side == viewer,
        StudyDone s => Allies(g, s.Side, viewer),
        RuinsDug or AncientFired => true,
        DiploNews n => n.A == viewer || n.B == viewer,
        FleetHeld h => Allies(g, h.Side, viewer) || Known(g, viewer, g.Planets[h.PlanetId], seen),
        DealOffered o => o.From == viewer || o.To == viewer,
        BargainClosed c => c.From == viewer || c.To == viewer,
        UltimatumEnded u => u.From == viewer || u.To == viewer,
        HelpAnswered h => h.Asker == viewer || h.Helper == viewer,
        AiSaid s => s.To == viewer,
        PlanetCeded or PeaceOver or Concluded or PeaceDenounced or CourtshipBegun or Joined => true,
        DealRefused o => o.From == viewer || o.To == viewer,
        Captured or GalaxyVictory or ControlChanged or TruceSigned or TruceEnded or PactSigned or PactEnded or TributeSigned or TributeEnded
            or IncidentStarted or IncidentEnded or RuinsExplored or LanceFired => true,
        _ => false,
    };

    static void WriteLane(BinaryWriter w, LaneSpot? lane)
    {
        w.Write(lane is not null);
        if (lane is null) return;
        w.Write7BitEncodedInt(lane.A);
        w.Write7BitEncodedInt(lane.B);
        w.Write((float)lane.T);
    }

    static void WriteTech(BinaryWriter w, TechId? tech) => w.Write(tech is TechId t ? (byte)t : byte.MaxValue);

    /// <summary>An optional side, as n side + 1 (0: none).</summary>
    static void WriteSide(BinaryWriter w, Side? side) => w.Write7BitEncodedInt(side is Side s ? s.Id + 1 : 0);

    /// <summary>An AI's mind towards the viewer: why it trusts it so much (cause, amount), the acts it keeps of it and the favour it owes, and what it would answer it (DealPreview).</summary>
    static void WriteMind(BinaryWriter w, GalaxyAIState ai, Side viewer, DealPreview p)
    {
        var why = ai.Why.GetValueOrDefault(viewer);
        w.Write7BitEncodedInt(why?.Count ?? 0);
        foreach (var (cause, amount) in why ?? [])
        {
            w.Write((byte)cause);
            w.Write((float)amount);
        }
        var acts = ai.Acts.GetValueOrDefault(viewer);
        w.Write7BitEncodedInt(acts?.Count ?? 0);
        foreach (var a in acts ?? [])
        {
            w.Write((byte)a.Kind);
            w.Write((float)a.Weight);
            w.Write((float)a.Remaining);
            w.Write((float)a.Span);
        }
        w.Write((float)ai.Owed.GetValueOrDefault(viewer));
        w.Write((byte)p.Support);
        w.Write((byte)p.Truce);
        w.Write((byte)p.Alliance);
        w.Write((byte)p.Trade);
        w.Write((byte)p.Vision);
        w.Write((byte)p.Peace);
        w.Write((byte)p.Vassal);
        w.Write((float)p.WarWeight);
        w.Write7BitEncodedInt(p.JointWar.Count);
        foreach (var (target, answer) in p.JointWar)
        {
            w.Write7BitEncodedInt(target.Id);
            w.Write((byte)answer);
        }
        w.Write((float)p.DemandLimit);
        w.Write((float)p.YieldLimit);
        w.Write(p.Cedes);
    }

    static void WriteEvent(BinaryWriter w, GalaxyEvent ev)
    {
        switch (ev)
        {
            case BattleStarted s:
                w.Write((byte)Tag.BattleStarted);
                w.Write7BitEncodedInt(s.BattleId);
                break;
            case BattleEnded e:
                w.Write((byte)Tag.BattleEnded);
                w.Write7BitEncodedInt(e.PlanetId);
                w.Write7BitEncodedInt(e.Attacker.Id);
                w.Write7BitEncodedInt(e.Defender.Id);
                w.Write((byte)e.Result);
                WriteLane(w, e.Lane);
                WriteToll(w, e.Toll);
                break;
            case OccupationBegun o:
                w.Write((byte)Tag.OccupationBegun);
                w.Write7BitEncodedInt(o.PlanetId);
                w.Write7BitEncodedInt(o.Side.Id);
                w.Write7BitEncodedInt(o.From.Id);
                break;
            case GhostSpotted s:
                w.Write((byte)Tag.GhostSpotted);
                w.Write7BitEncodedInt(s.PlanetId);
                w.Write7BitEncodedInt(s.Intruder.Id);
                w.Write7BitEncodedInt(s.Owner.Id);
                w.Write(s.Swept);
                break;
            case GhostMissionDone d:
                w.Write((byte)Tag.GhostMissionDone);
                w.Write7BitEncodedInt(d.PlanetId);
                w.Write7BitEncodedInt(d.Side.Id);
                w.Write((byte)d.Mission);
                w.Write(d.Credits);
                break;
            case PlanetSabotaged s:
                w.Write((byte)Tag.PlanetSabotaged);
                w.Write7BitEncodedInt(s.PlanetId);
                w.Write7BitEncodedInt(s.Owner.Id);
                w.Write((byte)s.Mission);
                w.Write(s.Credits);
                break;
            case GhostRecalled c:
                w.Write((byte)Tag.GhostRecalled);
                w.Write7BitEncodedInt(c.PlanetId);
                w.Write7BitEncodedInt(c.Side.Id);
                break;
            case GhostSwept s:
                w.Write((byte)Tag.GhostSwept);
                w.Write7BitEncodedInt(s.PlanetId);
                w.Write7BitEncodedInt(s.Side.Id);
                w.Write7BitEncodedInt(s.Found);
                break;
            case RallyCancelled r:
                w.Write((byte)Tag.RallyCancelled);
                w.Write7BitEncodedInt(r.PlanetId);
                w.Write7BitEncodedInt(r.Target);
                w.Write7BitEncodedInt(r.Side.Id);
                break;
            case Captured c:
                w.Write((byte)Tag.Captured);
                w.Write7BitEncodedInt(c.PlanetId);
                w.Write7BitEncodedInt(c.Side.Id);
                WriteSide(w, c.From);
                break;
            case PlanetBuilt b:
                w.Write((byte)Tag.PlanetBuilt);
                w.Write7BitEncodedInt(b.PlanetId);
                w.Write7BitEncodedInt(b.Side.Id);
                w.Write(b.What);
                w.Write(b.Ship);
                break;
            case TechResearched t:
                w.Write((byte)Tag.TechResearched);
                w.Write7BitEncodedInt(t.Side.Id);
                w.Write((byte)t.Tech);
                break;
            case BountyPaid b:
                w.Write((byte)Tag.BountyPaid);
                w.Write7BitEncodedInt(b.PlanetId);
                w.Write7BitEncodedInt(b.Side.Id);
                w.Write(b.Credits);
                WriteTech(w, b.Tech);
                WriteLane(w, b.Lane);
                break;
            case ControlChanged c:
                w.Write((byte)Tag.ControlChanged);
                w.Write7BitEncodedInt(c.Side.Id);
                w.Write(c.Holds);
                break;
            case GalaxyVictory v:
                w.Write((byte)Tag.GalaxyVictory);
                w.Write7BitEncodedInt(v.Side.Id);
                w.Write7BitEncodedInt(v.Team);
                break;
            case DealOffered o:
                w.Write((byte)Tag.DealOffered);
                w.Write7BitEncodedInt(o.From.Id);
                w.Write7BitEncodedInt(o.To.Id);
                w.Write((byte)o.Kind);
                w.Write(o.Amount);
                w.Write(o.PerMinute);
                WriteSide(w, o.Target);
                w.Write7BitEncodedInt((o.Planet ?? -1) + 1);
                w.Write((byte)(o.Tech is TechId tech ? (int)tech + 1 : 0));
                w.Write(o.Counter);
                w.Write((byte)o.Note);
                if (o.Terms is { } terms) Commands.WriteBargain(w, terms);
                break;
            case BargainClosed c:
                w.Write((byte)Tag.BargainClosed);
                w.Write7BitEncodedInt(c.From.Id);
                w.Write7BitEncodedInt(c.To.Id);
                w.Write(c.Withdrawn);
                break;
            case UltimatumEnded u:
                w.Write((byte)Tag.UltimatumEnded);
                w.Write7BitEncodedInt(u.From.Id);
                w.Write7BitEncodedInt(u.To.Id);
                w.Write(u.Accepted);
                break;
            case PlanetCeded c:
                w.Write((byte)Tag.PlanetCeded);
                w.Write7BitEncodedInt(c.PlanetId);
                w.Write7BitEncodedInt(c.From.Id);
                w.Write7BitEncodedInt(c.To.Id);
                break;
            case HelpAnswered h:
                w.Write((byte)Tag.HelpAnswered);
                w.Write7BitEncodedInt(h.Asker.Id);
                w.Write7BitEncodedInt(h.Helper.Id);
                w.Write7BitEncodedInt(h.PlanetId + 1);
                w.Write(h.Kept);
                break;
            case PeaceOver:
                w.Write((byte)Tag.PeaceOver);
                break;
            case Concluded k:
                w.Write((byte)Tag.Concluded);
                w.Write((byte)k.Kind);
                w.Write7BitEncodedInt(k.From.Id);
                w.Write7BitEncodedInt(k.To.Id);
                w.Write((float)k.Amount);
                w.Write7BitEncodedInt(k.Extra + 1);
                break;
            case PeaceDenounced d:
                w.Write((byte)Tag.PeaceDenounced);
                w.Write7BitEncodedInt(d.By.Id);
                w.Write7BitEncodedInt(d.Other.Id);
                break;
            case CourtshipBegun b:
                w.Write((byte)Tag.CourtshipBegun);
                w.Write7BitEncodedInt(b.PlanetId);
                w.Write7BitEncodedInt(b.Side.Id);
                break;
            case Joined j:
                w.Write((byte)Tag.Joined);
                w.Write7BitEncodedInt(j.PlanetId);
                w.Write7BitEncodedInt(j.Side.Id);
                break;
            case AiSaid s:
                w.Write((byte)Tag.AiSaid);
                w.Write7BitEncodedInt(s.From.Id);
                w.Write7BitEncodedInt(s.To.Id);
                w.Write((byte)s.What);
                break;
            case DealRefused o:
                w.Write((byte)Tag.DealRefused);
                w.Write7BitEncodedInt(o.From.Id);
                w.Write7BitEncodedInt(o.To.Id);
                w.Write((byte)o.Kind);
                w.Write(o.Reason);
                break;
            case PactSigned p:
                w.Write((byte)Tag.PactSigned);
                w.Write((byte)p.Kind);
                w.Write7BitEncodedInt(p.A.Id);
                w.Write7BitEncodedInt(p.B.Id);
                WriteSide(w, p.Target);
                break;
            case PactEnded p:
                w.Write((byte)Tag.PactEnded);
                w.Write((byte)p.Kind);
                w.Write7BitEncodedInt(p.A.Id);
                w.Write7BitEncodedInt(p.B.Id);
                WriteSide(w, p.By);
                WriteSide(w, p.Target);
                break;
            case TributeSigned t:
                w.Write((byte)Tag.TributeSigned);
                w.Write7BitEncodedInt(t.Payer.Id);
                w.Write7BitEncodedInt(t.Payee.Id);
                w.Write(t.Amount);
                w.Write(t.PerMinute);
                break;
            case TributeEnded t:
                w.Write((byte)Tag.TributeEnded);
                w.Write7BitEncodedInt(t.Payer.Id);
                w.Write7BitEncodedInt(t.Payee.Id);
                WriteSide(w, t.By);
                break;
            case TruceSigned s:
                w.Write((byte)Tag.TruceSigned);
                w.Write7BitEncodedInt(s.A.Id);
                w.Write7BitEncodedInt(s.B.Id);
                break;
            case TruceEnded e:
                w.Write((byte)Tag.TruceEnded);
                w.Write7BitEncodedInt(e.A.Id);
                w.Write7BitEncodedInt(e.B.Id);
                WriteSide(w, e.BrokenBy);
                break;
            case IncidentStarted i:
                w.Write((byte)Tag.IncidentStarted);
                w.Write((byte)i.Kind);
                w.Write7BitEncodedInt(i.Planet);
                w.Write7BitEncodedInt(i.Other + 1);
                WriteSide(w, i.Side);
                break;
            case IncidentEnded i:
                w.Write((byte)Tag.IncidentEnded);
                w.Write((byte)i.Kind);
                w.Write7BitEncodedInt(i.Planet);
                w.Write7BitEncodedInt(i.Other + 1);
                WriteSide(w, i.Side);
                w.Write((float)i.Credits);
                w.Write(i.Repelled);
                break;
            case RuinsExplored r:
                w.Write((byte)Tag.RuinsExplored);
                w.Write7BitEncodedInt(r.PlanetId);
                w.Write7BitEncodedInt(r.Side.Id);
                w.Write(r.Credits);
                WriteTech(w, r.Tech);
                break;
            case LanceFired l:
                w.Write((byte)Tag.LanceFired);
                w.Write7BitEncodedInt(l.From);
                w.Write7BitEncodedInt(l.Target);
                w.Write7BitEncodedInt(l.Side.Id);
                break;
            case RuinsProbed p:
                w.Write((byte)Tag.RuinsProbed);
                w.Write7BitEncodedInt(p.PlanetId);
                w.Write7BitEncodedInt(p.Side.Id);
                break;
            case RuinsDug d:
                w.Write((byte)Tag.RuinsDug);
                w.Write7BitEncodedInt(d.PlanetId);
                w.Write7BitEncodedInt(d.Side.Id);
                w.Write((byte)d.Kind);
                w.Write7BitEncodedInt(d.Gain);
                break;
            case DigLost d:
                w.Write((byte)Tag.DigLost);
                w.Write7BitEncodedInt(d.PlanetId);
                w.Write7BitEncodedInt(d.Side.Id);
                w.Write((float)d.Power);
                w.Write((float)d.Guard);
                break;
            case DigBeaten d:
                w.Write((byte)Tag.DigBeaten);
                w.Write7BitEncodedInt(d.PlanetId);
                w.Write7BitEncodedInt(d.Side.Id);
                w.Write7BitEncodedInt(d.By.Id);
                break;
            case StudyDone s:
                w.Write((byte)Tag.StudyDone);
                w.Write7BitEncodedInt(s.Side.Id);
                w.Write((byte)s.Tech);
                break;
            case AncientFired a:
                w.Write((byte)Tag.AncientFired);
                w.Write7BitEncodedInt(a.Side.Id);
                w.Write((byte)a.Weapon);
                w.Write7BitEncodedInt(a.From);
                w.Write7BitEncodedInt(a.Target);
                break;
            case DiploNews n:
                w.Write((byte)Tag.DiploNews);
                w.Write((byte)n.Kind);
                w.Write7BitEncodedInt(n.A.Id);
                w.Write7BitEncodedInt(n.B.Id);
                w.Write7BitEncodedInt(n.Planet + 1);
                w.Write((float)n.Amount);
                w.Write((byte)n.Aim);
                break;
            case FleetHeld h:
                w.Write((byte)Tag.FleetHeld);
                w.Write7BitEncodedInt(h.PlanetId);
                w.Write7BitEncodedInt(h.Side.Id);
                w.Write((byte)h.Fate);
                w.Write7BitEncodedInt(h.Count);
                break;
        }
    }
}
