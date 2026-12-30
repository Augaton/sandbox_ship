// Reading a galaxy snapshot into a replica (see GalaxySnapshot.cs for the layout): planets are
// updated in place, fleets, sides and battles by id, the rest replaced. Nothing of the
// simulation runs: the replica holds what the host said, and only what the viewer's team knows.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static partial class GalaxySnapshot
{
    /// <summary>
    /// The chart (see GalaxySnapshot.Chart) into a replica: its size, lanes and planets, which
    /// the snapshots then bring up to date. Of another version, or broken, it changes nothing.
    /// </summary>
    public static void ReadChart(BinaryReader r, Galaxy replica)
    {
        if (r.ReadUInt32() != ChartMagic) throw new InvalidDataException("Pas une carte de galaxie");
        var version = r.ReadUInt16();
        if (version != Version) throw new InvalidDataException($"Carte de galaxie en version {version}, version {Version} attendue");
        var (w, h) = (r.ReadSingle(), r.ReadSingle());
        var nomads = Valid<NomadLevel>(r.ReadByte());
        var control = r.ReadBoolean();
        var lanes = new List<Lane>();
        // Lanes come before the planets they join: checked once both are read.
        for (var n = Count(r); n > 0; n--) lanes.Add(new Lane(r.ReadVarint(), r.ReadVarint()));
        var planets = new List<Planet>();
        for (var n = Count(r); n > 0; n--)
        {
            planets.Add(new Planet
            {
                Id = planets.Count, Name = r.ReadText(), X = r.ReadSingle(), Y = r.ReadSingle(), Income = r.ReadSingle(), MineSlots = Level(r),
                Home = OptionalSide(r),
            });
        }
        if (lanes.Exists(l => (uint)l.A >= (uint)planets.Count || (uint)l.B >= (uint)planets.Count)) throw new InvalidDataException("Voie vers une planète inconnue");
        (replica.W, replica.H, replica.Lanes, replica.Planets, replica.Nomads, replica.Control) = (w, h, lanes, planets, nomads, control);
    }

    /// <summary>
    /// Brings `replica` to the snapshot: the galaxy as its viewer's team knows it, the viewer as
    /// its Player, with the events the snapshot carries added to its Events; returns the host's
    /// clock. Null, and nothing changes, while the replica has no chart (it comes reliably, but
    /// on its own channel: a first snapshot may pass it). A snapshot of another version is
    /// refused before anything changes; one that does not hold together (an unknown value, a
    /// planet count other than the chart's) throws InvalidDataException.
    /// </summary>
    public static GalaxyClock? Read(BinaryReader r, Galaxy replica)
    {
        if (r.ReadUInt32() != Magic) throw new InvalidDataException("Pas un instantané de galaxie");
        var version = r.ReadUInt16();
        if (version != Version) throw new InvalidDataException($"Instantané de galaxie en version {version}, version {Version} attendue");
        if (replica.Planets.Count == 0) return null;
        var viewer = SideOf(r);
        replica.Player = viewer;
        replica.Time = r.ReadDouble();
        var clock = new GalaxyClock(r.ReadSingle(), false);
        var flags = r.ReadByte();
        clock = clock with { Paused = (flags & 1) != 0 };
        replica.Winner = (flags & 2) != 0 ? SideOf(r) : null;
        replica.Holder = (flags & 4) != 0 ? SideOf(r) : null;
        replica.Held = replica.Holder is null ? 0 : Math.Min(Amount(r), Galaxies.ControlTime);
        replica.Humans.Clear();
        for (var n = Count(r); n > 0; n--) replica.Humans[SideOf(r)] = r.ReadText();
        if (Count(r) != replica.Planets.Count) throw new InvalidDataException("Planètes autres que celles de la carte");
        foreach (var p in replica.Planets) ReadPlanet(r, replica, p);
        ReadFleets(r, replica);
        ReadSides(r, replica, viewer);
        ReadBattles(r, replica);
        replica.Truces = [];
        for (var n = Count(r); n > 0; n--)
        {
            var t = new Truce { A = SideOf(r), B = SideOf(r), Remaining = r.ReadSingle() };
            var bits = r.ReadByte();
            (t.Renewed, t.Opening, t.Lasting) = ((bits & 1) != 0, (bits & 2) != 0, (bits & 4) != 0);
            replica.Truces.Add(t);
        }
        replica.Pacts = [];
        for (var n = Count(r); n > 0; n--)
            replica.Pacts.Add(new Pact { Kind = Valid<DealKind>(r.ReadByte()), A = SideOf(r), B = SideOf(r), Target = OptionalSide(r), Remaining = Amount(r), Since = replica.Time - Amount(r), Lord = OptionalSide(r) });
        replica.Tributes = [];
        for (var n = Count(r); n > 0; n--) replica.Tributes.Add(new Tribute { Payer = SideOf(r), Payee = SideOf(r), PerMinute = r.ReadSingle(), Remaining = r.ReadSingle() });
        replica.Offers = [];
        for (var n = Count(r); n > 0; n--)
        {
            var o = new DealOffer
            {
                From = SideOf(r), To = SideOf(r), Kind = Valid<DealKind>(r.ReadByte()), Amount = Price(r.ReadSingle()), PerMinute = r.ReadBoolean(), Remaining = Amount(r),
                Target = OptionalSide(r), Planet = OptionalPlanet(r, replica),
                Tech = r.ReadByte() is var tech and > 0 ? Valid<TechId>((byte)(tech - 1)) : null, Counter = r.ReadBoolean(), Note = Valid<NoticeKind>(r.ReadByte()),
            };
            if (o.Kind == DealKind.Bargain) (o.Terms, o.Id, o.Flow) = (TermsOf(r, replica), r.ReadVarint(), r.ReadVarint());
            replica.Offers.Add(o);
        }
        replica.Chronicle = [];
        for (var n = Count(r); n > 0; n--)
        {
            var e = new DiploEntry
            {
                Time = Amount(r), Kind = Valid<ChronicleKind>(r.ReadByte()), Deal = Valid<DealKind>(r.ReadByte()), A = SideOf(r), B = SideOf(r),
                By = OptionalSide(r), Amount = Amount(r),
            };
            e.Extra = r.ReadVarint() - 1;
            if (!Galaxies.SaneEntry(e, replica)) throw new InvalidDataException($"Ligne {e.Kind} {e.Extra}");
            replica.Chronicle.Add(e);
        }
        replica.Promises = [];
        for (var n = Count(r); n > 0; n--)
            replica.Promises.Add(new HelpPromise { Asker = SideOf(r), Helper = SideOf(r), Planet = PlanetOf(r, replica), Remaining = Amount(r) });
        replica.Threats = [];
        for (var n = Count(r); n > 0; n--)
        {
            var t = new Threat { From = SideOf(r), To = SideOf(r), Planet = OptionalPlanet(r, replica), Amount = Price(r.ReadSingle()), Remaining = Amount(r) };
            replica.Threats.Add(t);
        }
        replica.Wars = [];
        for (var n = Count(r); n > 0; n--)
        {
            var x = new War { A = SideOf(r), B = SideOf(r), Score = r.ReadSingle(), ClaimA = OptionalPlanet(r, replica), ClaimB = OptionalPlanet(r, replica), SinceA = r.ReadDouble(), SinceB = r.ReadDouble() };
            if (!double.IsFinite(x.Score) || Math.Abs(x.Score) > Galaxies.WarMax || !double.IsFinite(x.SinceA) || !double.IsFinite(x.SinceB)) throw new InvalidDataException($"Guerre {x.Score}");
            replica.Wars.Add(x);
        }
        replica.Goals = [];
        for (var n = Count(r); n > 0; n--)
            replica.Goals.Add(new Goal
            {
                A = SideOf(r), B = SideOf(r), Planet = PlanetOf(r, replica), Remaining = Amount(r), Need = Amount(r), ShareA = Amount(r), ShareB = Amount(r),
                Kind = Valid<AimKind>(r.ReadByte()), Foe = OptionalSide(r), Done = Amount(r),
            });
        replica.Ongoing = [];
        for (var n = Count(r); n > 0; n--)
        {
            replica.Ongoing.Add(new Incident
            {
                Kind = Valid<IncidentKind>(r.ReadByte()), Planet = PlanetOf(r, replica), Other = OtherOf(r, replica), Remaining = r.ReadSingle(), Ships = ReadShips(r), Fleet = Math.Max(0, r.ReadVarint()),
            });
        }
        replica.Courtships = [];
        for (var n = Count(r); n > 0; n--) replica.Courtships.Add(new Courtship { Side = SideOf(r), Planet = PlanetOf(r, replica), Remaining = Amount(r) });
        replica.Sabotages = [];
        for (var n = Count(r); n > 0; n--)
            replica.Sabotages.Add(new Sabotage { Kind = Valid<SabotageKind>(r.ReadByte()), Planet = PlanetOf(r, replica), By = SideOf(r), Until = replica.Time + Seconds(r) });
        ReadEvents(r, replica);
        return clock;
    }

    /// <summary>Events that came on the reliable channel (the `vital` stream of Write), added to the replica's Events.</summary>
    public static void ReadEvents(BinaryReader r, Galaxy replica)
    {
        for (var n = Count(r); n > 0; n--) replica.Events.Add(ReadEvent(r, replica));
    }

    /// <summary>A count, checked: a broken snapshot must not ask for a huge list.</summary>
    static int Count(BinaryReader r)
    {
        var n = r.ReadVarint();
        return n is >= 0 and <= 1 << 16 ? n : throw new InvalidDataException($"Liste de {n} éléments");
    }

    /// <summary>
    /// A planet's level or count of something (station, mines, platforms…), checked: the map draws
    /// one mark a station level, and a forged two billion froze the player's screen.
    /// </summary>
    /// <summary>A time or a price as a float: finite and not negative, as a forged snapshot may claim otherwise.</summary>
    static double Seconds(BinaryReader r) => r.ReadSingle() is var v && float.IsFinite(v) ? Math.Max(0, v) : 0;

    static int Level(BinaryReader r)
    {
        var n = r.ReadVarint();
        return n is >= 0 and <= MaxLevel ? n : throw new InvalidDataException($"Niveau {n}");
    }

    /// <summary>Far above any level or count a planet reaches (its platforms: 2 a station level, 2 more on a fortress); a save's too (GalaxySave).</summary>
    public const int MaxLevel = 64;

    /// <summary>A sum the view divides or prints (a side's power, a price asked): finite and not negative.</summary>
    static float Amount(BinaryReader r)
    {
        var v = r.ReadSingle();
        return float.IsFinite(v) && v >= 0 ? v : throw new InvalidDataException($"Valeur {v}");
    }

    /// <summary>
    /// What an offer asks or gives, as the screen shows it and weighs it against the viewer's
    /// credits (a counter-offer's price): finite, from nothing to the largest tribute.
    /// </summary>
    static double Price(double v) => double.IsFinite(v) && v is >= 0 and <= Galaxies.MaxTribute ? v : throw new InvalidDataException($"Montant {v}");

    static Side SideOf(BinaryReader r) => r.ReadSide();

    /// <summary>A planet as n + 1, 0 for none.</summary>
    static int? OptionalPlanet(BinaryReader r, Galaxy g) => OtherOf(r, g) is var p && p >= 0 ? p : null;

    /// <summary>An AI's mind towards the viewer (WriteMind): why it trusts it, kept in Why, and what it would answer it.</summary>
    static DealPreview ReadMind(BinaryReader r, GalaxyAIState ai, Side viewer)
    {
        var why = new Dictionary<TrustCause, double>();
        for (var n = Count(r); n > 0; n--) why[Valid<TrustCause>(r.ReadByte())] = r.ReadSingle() is var v && float.IsFinite(v) && Math.Abs(v) <= 1e6 ? v : throw new InvalidDataException($"Cause {v}");
        ai.Why[viewer] = why;
        var list = new List<Act>();
        for (var n = Count(r); n > 0; n--)
        {
            var a = new Act { Kind = Valid<ActKind>(r.ReadByte()), Weight = r.ReadSingle(), Remaining = r.ReadSingle(), Span = r.ReadSingle() };
            if (!double.IsFinite(a.Weight) || Math.Abs(a.Weight) > 100 || !double.IsFinite(a.Remaining) || !double.IsFinite(a.Span) || a.Span <= 0 || a.Remaining < 0 || a.Remaining > a.Span || a.Span > 1e5)
                throw new InvalidDataException($"Acte {a.Kind}");
            if (list.Count < Galaxies.MaxActs) list.Add(a);
        }
        ai.Acts[viewer] = list;
        if (Seconds(r) is var owed and > 0) ai.Owed[viewer] = owed;
        var support = Valid<DealWhy>(r.ReadByte());
        var p = new DealPreview
        {
            Support = support,
            Truce = Valid<DealWhy>(r.ReadByte()), Alliance = Valid<DealWhy>(r.ReadByte()), Trade = Valid<DealWhy>(r.ReadByte()), Vision = Valid<DealWhy>(r.ReadByte()),
            Peace = Valid<DealWhy>(r.ReadByte()), Vassal = Valid<DealWhy>(r.ReadByte()), WarWeight = Amount(r),
        };
        for (var n = Count(r); n > 0; n--) p.JointWar[SideOf(r)] = Valid<DealWhy>(r.ReadByte());
        (p.DemandLimit, p.YieldLimit, p.Cedes) = (Amount(r), Amount(r), r.ReadBoolean());
        return p;
    }

    static Bargain TermsOf(BinaryReader r, Galaxy g) =>
        Commands.BargainOf(r) is var b && Galaxies.SaneBargain(g, b) ? b : throw new InvalidDataException("Marché illisible");

    static DealOffered ReadOffered(BinaryReader r, Galaxy g)
    {
        var o = new DealOffered(SideOf(r), SideOf(r), Valid<DealKind>(r.ReadByte()), Price(r.ReadDouble()), r.ReadBoolean(), OptionalSide(r), OptionalPlanet(r, g),
            r.ReadByte() is var tech and > 0 ? Valid<TechId>((byte)(tech - 1)) : null, r.ReadBoolean(), Valid<NoticeKind>(r.ReadByte()));
        return o.Kind == DealKind.Bargain ? o with { Terms = TermsOf(r, g) } : o;
    }

    /// <summary>A deal concluded: a planet of the galaxy for a planet deal, a known tech for a tech deal, nothing else for a peace.</summary>
    static Concluded ReadConcluded(BinaryReader r, Galaxy g)
    {
        var c = new Concluded(Valid<DealKind>(r.ReadByte()), SideOf(r), SideOf(r), Amount(r), r.ReadVarint() - 1);
        var sane = c.Kind switch
        {
            DealKind.Peace => c.Extra == -1,
            DealKind.Planet => (uint)c.Extra < (uint)g.Planets.Count,
            DealKind.Tech => Enum.IsDefined((TechId)c.Extra),
            DealKind.Bargain => c.Extra == -1 || Enum.IsDefined((TechId)c.Extra),
            _ => false,
        };
        return sane ? c : throw new InvalidDataException($"Accord {c.Kind} {c.Extra}");
    }

    /// <summary>Research levels, each within what a tech reaches.</summary>
    static ResearchLevels ReadLevels(BinaryReader r)
    {
        var levels = new ResearchLevels();
        var techs = Count(r);
        for (var t = 0; t < techs; t++)
        {
            var level = r.ReadVarint();
            if (level is < 0 or > Techs.MaxLevel) throw new InvalidDataException($"Niveau de recherche {level}");
            if (t < Techs.All.Count) levels[Techs.All[t]] = level;
        }
        return levels;
    }

    /// <summary>A side as n + 1, 0 for none.</summary>
    static Side? OptionalSide(BinaryReader r)
    {
        var id = r.ReadVarint() - 1;
        return id is < -1 or > Lobby.MaxSide ? throw new InvalidDataException($"Camp inconnu : {id}") : id >= 0 ? new Side(id) : null;
    }

    static int PlanetOf(BinaryReader r, Galaxy g) =>
        r.ReadVarint() is var id && (uint)id < (uint)g.Planets.Count ? id : throw new InvalidDataException($"Planète inconnue : {id}");

    /// <summary>An incident's other planet, as n + 1: -1 for none.</summary>
    static int OtherOf(BinaryReader r, Galaxy g) =>
        r.ReadVarint() - 1 is var id && id >= -1 && id < g.Planets.Count ? id : throw new InvalidDataException($"Planète inconnue : {id}");

    /// <summary>An enum value the host's build knows: the view looks them up, an unknown one would throw there.</summary>
    static T Valid<T>(byte value) where T : struct, Enum => Wire.Known<T>(value);

    static TechId? OptionalTech(BinaryReader r) => r.ReadByte() is var t && t != byte.MaxValue ? Valid<TechId>(t) : null;

    static HeroId ReadHero(BinaryReader r)
    {
        var h = new HeroId(Valid<Faction>(r.ReadByte()), Valid<HeroRole>(r.ReadByte()));
        return h.Role == default && h.Faction == default || Heroes.Defs.ContainsKey(h) ? h : throw new InvalidDataException($"Héros inconnu : {h}");
    }

    static ShipCounts ReadShips(BinaryReader r)
    {
        var ships = new ShipCounts();
        for (var n = Count(r); n > 0; n--) ships[Valid<ShipClass>(r.ReadByte())] = r.ReadVarint();
        return ships;
    }

    /// <summary>Veterans as WriteRanks writes them; none beyond `ships`, and a count below zero is none (RankCounts).</summary>
    static RankCounts ReadRanks(BinaryReader r, ShipCounts ships)
    {
        var ranks = new RankCounts();
        for (var n = Count(r); n > 0; n--)
        {
            var c = Valid<ShipClass>(r.ReadByte());
            for (var rank = 1; rank <= Veterans.MaxRank; rank++) ranks.Add(c, rank, r.ReadVarint());
        }
        ranks.Fit(ships);
        return ranks;
    }

    static List<HeroId> ReadHeroes(BinaryReader r)
    {
        var heroes = new List<HeroId>();
        for (var n = Count(r); n > 0; n--) heroes.Add(ReadHero(r));
        return heroes;
    }

    static void ReadPlanet(BinaryReader r, Galaxy g, Planet p)
    {
        p.Special = r.ReadByte() is var special && special != byte.MaxValue ? Valid<PlanetSpecial>(special) : null;
        // The academy, as a special, is no more: a host never sends it.
        if (p.Special == PlanetSpecial.Academy) p.Special = null;
        var flags = r.ReadByte();
        p.Owner = (flags & Owned) != 0 ? SideOf(r) : null;
        p.Camp = (flags & Camped) != 0;
        // Out of sight, nothing is known of what guards it.
        (p.Station, p.Mines, p.Platforms, p.PlatformTier, p.Lab, p.RepairDock, p.IonCannon, p.StarLance, p.LanceCharge, p.Academy) = (0, 0, 0, 1, 0, 0, 0, 0, 0, 0);
        p.Institute = 0;
        p.Landmark = 0;
        p.Occupation = null;
        if ((flags & Seen) != 0)
        {
            p.Station = Level(r);
            p.Mines = Level(r);
            p.Platforms = Level(r);
            p.PlatformTier = Level(r);
            var single = r.ReadByte();
            int Has(int bit) => (single & bit) != 0 ? 1 : 0;
            (p.Lab, p.RepairDock, p.IonCannon) = (Has(HasLab), Has(HasDock), Has(HasCannon));
            (p.Landmark, p.StarLance, p.Institute) = (Has(HasLandmark), Has(HasLance), Has(HasInstitute));
            if (p.StarLance > 0) p.LanceCharge = r.ReadSingle();
            p.Academy = Math.Min(Level(r), Galaxies.AcademyLevels);
            if ((flags & Occupied) != 0) p.Occupation = new Occupation { Side = SideOf(r), Remaining = r.ReadSingle() };
        }
        p.Site = null;
        if (p.Special == PlanetSpecial.Ruins)
        {
            var site = r.ReadByte();
            if ((site & HasSite) != 0)
            {
                p.Site = new AncientSite { DugBy = (site & Dug) != 0 ? SideOf(r) : null };
                // What it holds and its guard are the viewer's to know; a ruin it knows nothing of keeps its guard at nothing.
                if ((site & KnownSite) != 0) (p.Site.Kind, p.Site.Guard) = (Valid<Fragment>(r.ReadByte()), Math.Clamp(r.ReadVarint(), 1, 999));
            }
        }
        p.Units = [];
        p.Buildings = [];
        p.Repeat = [];
        p.Rally = null;
        if ((flags & Own) == 0) return;
        p.Units = ReadQueue(r);
        p.Buildings = ReadQueue(r);
        for (var n = Count(r); n > 0; n--) p.Repeat.Add(Valid<ShipClass>(r.ReadByte()));
        if ((flags & Rallied) != 0) p.Rally = PlanetOf(r, g);
    }

    static List<GalaxyQueueItem> ReadQueue(BinaryReader r)
    {
        var queue = new List<GalaxyQueueItem>();
        for (var n = Count(r); n > 0; n--)
        {
            queue.Add(new GalaxyQueueItem
            {
                Kind = Valid<GalaxyBuildKind>(r.ReadByte()), Cls = Valid<ShipClass>(r.ReadByte()), Hero = ReadHero(r),
                Remaining = r.ReadSingle(), Total = r.ReadSingle(), Cost = r.ReadSingle(),
            });
        }
        return queue;
    }

    /// <summary>Fleets by id, in the host's order; those the snapshot no longer lists are gone from the replica.</summary>
    static void ReadFleets(BinaryReader r, Galaxy g)
    {
        var fleets = new OrderedDictionary<int, Fleet>();
        for (var n = Count(r); n > 0; n--)
        {
            var id = r.ReadVarint();
            if (!g.Fleets.TryGetValue(id, out var f)) f = new Fleet { Id = id };
            f.Side = SideOf(r);
            f.Ships = ReadShips(r);
            f.Ranks = ReadRanks(r, f.Ships);
            f.Heroes = ReadHeroes(r);
            var flags = r.ReadVarint();
            f.At = (flags & Docked) != 0 ? PlanetOf(r, g) : null;
            f.From = PlanetOf(r, g);
            f.Came = f.From;
            (f.To, f.Progress) = (null, 0);
            if ((flags & Moving) != 0) (f.To, f.Progress) = (PlanetOf(r, g), r.ReadSingle());
            f.BattleId = (flags & Fighting) != 0 ? r.ReadVarint() : null;
            f.Condition = r.ReadSingle();
            f.Training = (flags & Trained) != 0 ? new Training { Remaining = Seconds(r), Total = Seconds(r), Cost = Seconds(r) } : null;
            // A ghost: found out or not, and for its owner what it does and how long it can go on.
            f.Revealed = (flags & Unmasked) != 0;
            (f.Mission, f.MissionAt, f.AwaySince, f.Detection) = (GhostMission.None, 0, null, 0);
            f.ArrivedAt = g.Time;
            if ((flags & Ghostly) != 0)
            {
                f.Mission = Valid<GhostMission>(r.ReadByte());
                var left = Seconds(r);
                f.MissionAt = g.Time - (f.Mission is GhostMission.None or GhostMission.Ambush ? 0 : Math.Max(0, Galaxies.MissionTime(f.Mission) - left));
                var autonomy = Math.Min(Galaxies.GhostAutonomy, Seconds(r));
                f.AwaySince = autonomy < Galaxies.GhostAutonomy ? g.Time - (Galaxies.GhostAutonomy - autonomy) : null;
                f.ArrivedAt = g.Time - Seconds(r);
                f.Detection = Math.Clamp(r.ReadVarint(), 0, 64);
            }
            f.Dig = (flags & Digs) != 0 ? new Digging { Remaining = Seconds(r), Total = Seconds(r) } : null;
            // A fleet a raid holds: when it is carried off, as the host counts the time (the replica's clock is the host's).
            f.HeldUntil = (flags & Held) != 0 && f.At is not null ? g.Time + Math.Min(Seconds(r), Galaxies.CaptiveHold) : null;
            f.Path = [];
            if ((flags & Routed) != 0) for (var k = Count(r); k > 0; k--) f.Path.Add(PlanetOf(r, g));
            fleets[id] = f;
        }
        g.Fleets = fleets;
    }

    static void ReadSides(BinaryReader r, Galaxy g, Side viewer)
    {
        var sides = new OrderedDictionary<Side, GalaxyFaction>();
        for (var n = Count(r); n > 0; n--)
        {
            var side = SideOf(r);
            if (!g.Factions.TryGetValue(side, out var f)) f = new GalaxyFaction { Id = side };
            f.Race = Valid<Faction>(r.ReadByte());
            f.Team = r.ReadVarint();
            f.Color = r.ReadUInt32();
            var flags = r.ReadByte();
            f.Eliminated = (flags & Out) != 0;
            f.AI = (flags & Bot) != 0 ? f.AI ?? new GalaxyAIState() : null;
            f.AI?.Grudges.Clear();
            if ((flags & Grudge) != 0)
            {
                var grudge = r.ReadSingle();
                if (f.AI is { } ai) ai.Grudges[viewer] = grudge;
            }
            f.Reputation = r.ReadSingle() is var rep && rep is >= -100 and <= 100 ? rep : throw new InvalidDataException($"Réputation {rep}");
            f.Weariness = r.ReadSingle() is var weary && weary is >= 0 and <= (float)Galaxies.WearyMax ? weary : throw new InvalidDataException($"Lassitude {weary}");
            f.Ancient = new AncientState { Mistrust = r.ReadSingle() is var mistrust && mistrust is >= 0 and <= (float)Ancients.MistrustMax ? mistrust : throw new InvalidDataException($"Méfiance {mistrust}") };
            var known = r.ReadBoolean() ? ReadLevels(r) : null;
            if (f.AI is { } bot)
            {
                bot.Personality = Valid<Personality>(r.ReadByte());
                bot.Trust.Clear();
                bot.Trust[viewer] = r.ReadSingle();
                bot.Why.Clear();
                bot.Acts.Clear();
                bot.Owed.Clear();
                bot.Preview = r.ReadBoolean() ? ReadMind(r, bot, viewer) : null;
            }
            // Only the viewer's own economy is known, and the research of those at peace with it.
            f.Credits = 0;
            f.Research = known ?? new ResearchLevels();
            f.Researching = null;
            f.ResearchQueue = [];
            f.HeroCooldowns = [];
            if ((flags & Viewer) != 0)
            {
                f.Credits = r.ReadDouble();
                var techs = Count(r);
                for (var t = 0; t < techs; t++)
                {
                    var level = r.ReadVarint();
                    if (t < Techs.All.Count) f.Research[Techs.All[t]] = level;
                }
                if (r.ReadBoolean()) f.Researching = ReadJob(r);
                for (var k = Count(r); k > 0; k--) f.ResearchQueue.Add(ReadJob(r));
                for (var k = Count(r); k > 0; k--) f.HeroCooldowns[ReadHero(r)] = r.ReadSingle();
                ReadAncient(r, g, f.Ancient);
            }
            sides[side] = f;
        }
        if (!sides.ContainsKey(viewer)) throw new InvalidDataException("Le camp du joueur manque à l'instantané");
        g.Factions = sides;
    }

    /// <summary>The viewer's ancient state as WriteAncient writes it: counts bounded, every study, planet and time checked.</summary>
    static void ReadAncient(BinaryReader r, Galaxy g, AncientState a)
    {
        (a.Weapon, a.Hull, a.Core) = (Math.Clamp(r.ReadVarint(), 0, 99), Math.Clamp(r.ReadVarint(), 0, 99), Math.Clamp(r.ReadVarint(), 0, 99));
        for (var n = Count(r); n > 0; n--) a.Done.Add(Valid<AncientTech>(r.ReadByte()));
        a.Study = r.ReadBoolean() ? new AncientStudy { Tech = Valid<AncientTech>(r.ReadByte()), Remaining = Seconds(r), Total = Seconds(r) } : null;
        for (var n = Count(r); n > 0; n--) a.Known.Add(PlanetOf(r, g));
        for (var n = Count(r); n > 0; n--) a.Probes.Add(new AncientProbe { Planet = PlanetOf(r, g), Remaining = Seconds(r) });
        a.CataclysmCharge = Seconds(r);
    }

    static ResearchJob ReadJob(BinaryReader r) => new() { Tech = Valid<TechId>(r.ReadByte()), Remaining = r.ReadSingle(), Total = r.ReadSingle(), Cost = r.ReadSingle() };

    /// <summary>Battles by id. A replica's battle has an empty world: what its sides bring comes with it, for the viewer's own.</summary>
    static void ReadBattles(BinaryReader r, Galaxy g)
    {
        var battles = new List<GalaxyBattle>();
        for (var n = Count(r); n > 0; n--)
        {
            var id = r.ReadVarint();
            var b = g.Battles.Find(x => x.Id == id) ?? new GalaxyBattle { Id = id, World = new World() };
            b.PlanetId = PlanetOf(r, g);
            var flags = r.ReadByte();
            b.Lane = (flags & OnLane) != 0 ? new LaneSpot(PlanetOf(r, g), PlanetOf(r, g), r.ReadSingle()) : null;
            b.Attacker = SideOf(r);
            b.Defender = SideOf(r);
            b.Status = Valid<BattleStatus>(r.ReadByte());
            b.Choices = [];
            for (var k = Count(r); k > 0; k--) b.Choices[SideOf(r)] = Valid<BattleStatus>(r.ReadByte());
            b.Commanders = [];
            for (var k = Count(r); k > 0; k--) b.Commanders.Add(SideOf(r));
            b.Elapsed = r.ReadSingle();
            b.NoRetreat = (flags & Hunted) != 0;
            b.Forces = null;
            if ((flags & Forces) != 0)
            {
                b.Forces = [];
                foreach (var side in new[] { b.Attacker, b.Defender })
                {
                    var ships = ReadShips(r);
                    var heroes = ReadHeroes(r);
                    var power = Amount(r);
                    var defense = ReadDefense(r);
                    b.Forces[side] = new BattleForce(ships, heroes, power, defense, ReadRanks(r, ships));
                }
            }
            battles.Add(b);
        }
        g.Battles = battles;
    }

    static PlanetDefense ReadDefense(BinaryReader r) => new()
    {
        Station = Level(r), Platforms = Level(r), Mines = Level(r),
        RepairDock = Level(r), IonCannon = Level(r), PlatformTier = Level(r), Landmark = Math.Min(Level(r), 1),
    };

    static BattleLosses ReadLosses(BinaryReader r) => new(ReadShips(r), ReadHeroes(r));

    static BattleToll ReadToll(BinaryReader r)
    {
        var (att, def) = (ReadLosses(r), ReadLosses(r));
        var salvage = Amount(r);
        return r.ReadBoolean() ? new BattleToll(att, def, ReadDefense(r), ReadDefense(r), salvage) : new BattleToll(att, def, null, null, salvage);
    }

    static LaneSpot? ReadLane(BinaryReader r, Galaxy g) => r.ReadBoolean() ? new LaneSpot(PlanetOf(r, g), PlanetOf(r, g), r.ReadSingle()) : null;

    static GalaxyEvent ReadEvent(BinaryReader r, Galaxy g) => (Tag)r.ReadByte() switch
    {
        Tag.BattleStarted => new BattleStarted(r.ReadVarint()),
        Tag.BattleEnded => new BattleEnded(PlanetOf(r, g), SideOf(r), SideOf(r), Valid<BattleResult>(r.ReadByte()), ReadLane(r, g), ReadToll(r)),
        Tag.OccupationBegun => new OccupationBegun(PlanetOf(r, g), SideOf(r), SideOf(r)),
        Tag.RallyCancelled => new RallyCancelled(PlanetOf(r, g), PlanetOf(r, g), SideOf(r)),
        Tag.GhostSpotted => new GhostSpotted(PlanetOf(r, g), SideOf(r), SideOf(r), r.ReadBoolean()),
        Tag.GhostMissionDone => new GhostMissionDone(PlanetOf(r, g), SideOf(r), Valid<GhostMission>(r.ReadByte()), Price(r.ReadDouble())),
        Tag.PlanetSabotaged => new PlanetSabotaged(PlanetOf(r, g), SideOf(r), Valid<GhostMission>(r.ReadByte()), Price(r.ReadDouble())),
        Tag.GhostRecalled => new GhostRecalled(PlanetOf(r, g), SideOf(r)),
        // The fleets a sweep found: ghosts that lurk do not merge, a planet may hold more than a level's worth.
        Tag.GhostSwept => new GhostSwept(PlanetOf(r, g), SideOf(r), Count(r)),
        Tag.Captured => new Captured(PlanetOf(r, g), SideOf(r), OptionalSide(r)),
        Tag.PlanetBuilt => new PlanetBuilt(PlanetOf(r, g), SideOf(r), r.ReadText(), r.ReadBoolean()),
        Tag.TechResearched => new TechResearched(SideOf(r), Valid<TechId>(r.ReadByte())),
        Tag.BountyPaid => new BountyPaid(PlanetOf(r, g), SideOf(r), r.ReadDouble(), OptionalTech(r), ReadLane(r, g)),
        Tag.ControlChanged => new ControlChanged(SideOf(r), r.ReadBoolean()),
        Tag.GalaxyVictory => new GalaxyVictory(SideOf(r), r.ReadVarint()),
        Tag.DealOffered => ReadOffered(r, g),
        Tag.BargainClosed => new BargainClosed(SideOf(r), SideOf(r), r.ReadBoolean()),
        Tag.UltimatumEnded => new UltimatumEnded(SideOf(r), SideOf(r), r.ReadBoolean()),
        Tag.PlanetCeded => new PlanetCeded(PlanetOf(r, g), SideOf(r), SideOf(r)),
        Tag.HelpAnswered => new HelpAnswered(SideOf(r), SideOf(r), OtherOf(r, g), r.ReadBoolean()),
        Tag.AiSaid => new AiSaid(SideOf(r), SideOf(r), Valid<Remark>(r.ReadByte())),
        Tag.PeaceOver => new PeaceOver(),
        Tag.Concluded => ReadConcluded(r, g),
        Tag.PeaceDenounced => new PeaceDenounced(SideOf(r), SideOf(r)),
        Tag.CourtshipBegun => new CourtshipBegun(PlanetOf(r, g), SideOf(r)),
        Tag.Joined => new Joined(PlanetOf(r, g), SideOf(r)),
        Tag.DealRefused => new DealRefused(SideOf(r), SideOf(r), Valid<DealKind>(r.ReadByte()), r.ReadText()),
        Tag.PactSigned => new PactSigned(Valid<DealKind>(r.ReadByte()), SideOf(r), SideOf(r), OptionalSide(r)),
        Tag.PactEnded => new PactEnded(Valid<DealKind>(r.ReadByte()), SideOf(r), SideOf(r), OptionalSide(r), OptionalSide(r)),
        Tag.TributeSigned => new TributeSigned(SideOf(r), SideOf(r), r.ReadDouble(), r.ReadBoolean()),
        Tag.TributeEnded => new TributeEnded(SideOf(r), SideOf(r), OptionalSide(r)),
        Tag.TruceSigned => new TruceSigned(SideOf(r), SideOf(r)),
        Tag.TruceEnded => new TruceEnded(SideOf(r), SideOf(r), OptionalSide(r)),
        Tag.IncidentStarted => new IncidentStarted(Valid<IncidentKind>(r.ReadByte()), PlanetOf(r, g), OtherOf(r, g), OptionalSide(r)),
        Tag.IncidentEnded => new IncidentEnded(Valid<IncidentKind>(r.ReadByte()), PlanetOf(r, g), OtherOf(r, g), OptionalSide(r), Amount(r), r.ReadBoolean()),
        Tag.RuinsExplored => new RuinsExplored(PlanetOf(r, g), SideOf(r), r.ReadDouble(), OptionalTech(r)),
        Tag.LanceFired => new LanceFired(PlanetOf(r, g), PlanetOf(r, g), SideOf(r)),
        Tag.RuinsProbed => new RuinsProbed(PlanetOf(r, g), SideOf(r)),
        Tag.RuinsDug => new RuinsDug(PlanetOf(r, g), SideOf(r), Valid<Fragment>(r.ReadByte()), Math.Clamp(r.ReadVarint(), 0, 9)),
        Tag.DigLost => new DigLost(PlanetOf(r, g), SideOf(r), Amount(r), Amount(r)),
        Tag.DigBeaten => new DigBeaten(PlanetOf(r, g), SideOf(r), SideOf(r)),
        Tag.StudyDone => new StudyDone(SideOf(r), Valid<AncientTech>(r.ReadByte())),
        Tag.AncientFired => new AncientFired(SideOf(r), Valid<AncientTech>(r.ReadByte()), PlanetOf(r, g), PlanetOf(r, g)),
        Tag.FleetHeld => new FleetHeld(PlanetOf(r, g), SideOf(r), Valid<HeldFate>(r.ReadByte()), Math.Clamp(r.ReadVarint(), 0, 1 << 20)),
        Tag.DiploNews => new DiploNews(Valid<NewsKind>(r.ReadByte()), SideOf(r), SideOf(r), OtherOf(r, g), Amount(r), Valid<AimKind>(r.ReadByte())),
        var tag => throw new InvalidDataException($"Événement de galaxie inconnu : {tag}"),
    };
}
