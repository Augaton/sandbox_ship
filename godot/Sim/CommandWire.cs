// Commands on the wire (not in the web version): a tag byte, then the fields in order. Ids and
// counts are 7-bit encoded, enums one byte, points full doubles: commands are few, and a host
// applies exactly what the player aimed at. Reading never trusts the bytes: a malformed message
// throws InvalidDataException or EndOfStreamException, and Apply refuses what reads but makes no sense.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public static partial class Commands
{
    /// <summary>
    /// Layout of commands below: client and host compare it when they connect. Bumped with any
    /// change. 3: Deploy. 4: ChooseEliteDoctrine. 5: a galaxy fleet sent with its rookies first (galaxy tag 22).
    /// 6: UpgradeStructures (a selection's levels at once) and ChooseStationDoctrine. 7: Bombard (artillery shelling a spot). 8: Surrender (a side gives up). 9: Hire (a galaxy command, tag 23). 10: EnqueueMany (a build on several planets at once, galaxy tag 24). 11: HireShip (tag 36, galaxy tag 25). 12: Train and StopTraining (a fleet's formation at an academy, galaxy tags 26 and 27). 13: Mission and Sweep (a ghost's mission, a planet's sweep, galaxy tags 28 and 29). 14: ProbeRuins, DigRuins, StopDigging, StudyAncient and FireAncient (the ancient researches, galaxy tags 30 to 34). 15: AskSupport, ReturnService, HoldThreat, SetGoal and CounterOffer (the diplomacy of acts, goals and contacts, galaxy tags 35 to 39). 16: SetGoal for a planet to defend or a fleet to destroy (galaxy tag 40; the planet to take keeps tag 38). 17: no new command; a fleet a raid holds refuses SendFleet, Train and DigRuins (the host answers them, an older one did not).
    /// 18: no more terms in ProposeAccord (the bundle is gone).
    /// </summary>
    public const int WireVersion = 27;

    /// <summary>Most ids a list may carry: a whole battle's.</summary>
    const int MaxList = 1 << 16;

    /// <summary>Most planets one build command may name: far more than the largest galaxy has.</summary>
    public const int MaxPlanets = 1024;

    public static void Write(BinaryWriter w, Command c)
    {
        switch (c)
        {
            // Queued moves and attacks have tags of their own: the others keep the bytes of layout 1.
            case Command.Move m: Tag(w, m.Queued ? (byte)25 : (byte)1); WriteIds(w, m.Ships); w.Write(m.X); w.Write(m.Y); w.Write(m.AttackMove); break;
            case Command.Attack a: Tag(w, a.Queued ? (byte)26 : (byte)2); WriteIds(w, a.Ships); w.Write7BitEncodedInt(a.Target); break;
            case Command.Stop s: Tag(w, 3); WriteIds(w, s.Ships); break;
            case Command.Patrol p:
                Tag(w, 27); WriteIds(w, p.Ships); w.Write7BitEncodedInt(p.Points.Length);
                foreach (var point in p.Points)
                {
                    w.Write(point.X);
                    w.Write(point.Y);
                }
                w.Write(p.Queued);
                break;
            case Command.Guard g: Tag(w, 28); WriteIds(w, g.Ships); w.Write7BitEncodedInt(g.Ward); w.Write(g.Queued); break;
            case Command.SetStance st: Tag(w, 29); WriteIds(w, st.Ships); w.Write((byte)st.Stance); break;
            case Command.UseAbility u: Tag(w, 4); w.Write7BitEncodedInt(u.Caster); w.Write((byte)u.Ability); AimOf(w, u.Aim); break;
            case Command.EnqueueShip q: Tag(w, 5); w.Write((byte)q.Cls); w.Write7BitEncodedInt(q.Count); break;
            case Command.EnqueueHero h: Tag(w, 6); HeroOf(w, h.Hero); break;
            case Command.UpgradeStation: Tag(w, 7); break;
            case Command.UpgradeStructure u: Tag(w, 8); w.Write7BitEncodedInt(u.Structure); break;
            case Command.StartResearch r: Tag(w, 9); w.Write((byte)r.Tech); break;
            case Command.PlaceStructure p: Tag(w, 10); w.Write((byte)p.Type); w.Write(p.X); w.Write(p.Y); break;
            case Command.CancelQueued q: Tag(w, 11); w.Write7BitEncodedInt(q.Index); w.Write((byte)q.Queue); break;
            case Command.CancelConstruction cc: Tag(w, 12); w.Write7BitEncodedInt(cc.Structure); break;
            case Command.CancelResearch cr: Tag(w, 13); w.Write7BitEncodedInt(cr.Index); break;
            case Command.SetRally r: Tag(w, 14); w.Write(r.X); w.Write(r.Y); break;
            case Command.Deploy d:
                Tag(w, 30); w.Write((byte)d.Cls); w.Write(d.Hero is not null);
                if (d.Hero is HeroId hero) HeroOf(w, hero);
                w.Write(d.X); w.Write(d.Y);
                break;
            case Command.ChooseEliteDoctrine cd: Tag(w, 31); WriteIds(w, cd.Ships); w.Write((byte)cd.Doctrine); break;
            case Command.SetLoop l: Tag(w, 15); w.Write((byte)l.Cls); w.Write(l.On); break;
            case Command.SetAutoAbilities a: Tag(w, 16); w.Write(a.On); break;
            case Command.StartPilot p: Tag(w, 17); w.Write7BitEncodedInt(p.Ship); break;
            case Command.StopPilot p: Tag(w, 18); w.Write7BitEncodedInt(p.Ship); break;
            case Command.PilotInput p:
                Tag(w, 19); w.Write7BitEncodedInt(p.Ship); w.Write(p.Thrust); w.Write(p.Turn); w.Write(p.AimX); w.Write(p.AimY); w.Write(p.Firing);
                break;
            case Command.Spawn s: Tag(w, 20); w.Write((byte)s.Race); w.Write(s.What); w.Write(s.X); w.Write(s.Y); w.Write(s.Angle); break;
            case Command.GrantCredits g: Tag(w, 21); w.Write(g.Amount); break;
            case Command.SetFog f: Tag(w, 22); w.Write(f.On); break;
            case Command.SetAI a: Tag(w, 23); w.Write7BitEncodedInt(a.Side.Id); w.Write(a.Difficulty is Difficulty level ? (byte)level : byte.MaxValue); break;
            case Command.Destroy d: Tag(w, 24); WriteIds(w, d.Entities); break;
            case Command.UpgradeStructures u: Tag(w, 32); WriteIds(w, u.Structures); break;
            case Command.ChooseStationDoctrine d: Tag(w, 33); w.Write((byte)d.Doctrine); break;
            case Command.Bombard b: Tag(w, 34); WriteIds(w, b.Ships); w.Write(b.X); w.Write(b.Y); w.Write(b.Queued); break;
            case Command.Surrender: Tag(w, 35); break;
            case Command.HireShip h: Tag(w, 36); w.Write((byte)h.Cls); break;
            case Command.SetManualAbilities m: Tag(w, 38); w.Write(m.Mask); break;
            default: throw new ArgumentException($"Commande sans format : {c.GetType().Name}");
        }
    }

    public static Command ReadCommand(BinaryReader r) => r.ReadByte() switch
    {
        1 => new Command.Move(ReadIds(r), r.ReadDouble(), r.ReadDouble(), r.ReadBoolean()),
        2 => new Command.Attack(ReadIds(r), r.ReadVarint()),
        3 => new Command.Stop(ReadIds(r)),
        4 => new Command.UseAbility(r.ReadVarint(), r.ReadEnum<AbilityId>(), AimOf(r)),
        5 => new Command.EnqueueShip(r.ReadEnum<ShipClass>(), r.ReadVarint()),
        6 => new Command.EnqueueHero(HeroOf(r)),
        7 => new Command.UpgradeStation(),
        8 => new Command.UpgradeStructure(r.ReadVarint()),
        9 => new Command.StartResearch(r.ReadEnum<TechId>()),
        10 => new Command.PlaceStructure(r.ReadEnum<BuildableType>(), r.ReadDouble(), r.ReadDouble()),
        11 => new Command.CancelQueued(r.ReadVarint(), r.ReadEnum<QueueSide>()),
        12 => new Command.CancelConstruction(r.ReadVarint()),
        13 => new Command.CancelResearch(r.ReadVarint()),
        14 => new Command.SetRally(r.ReadDouble(), r.ReadDouble()),
        15 => new Command.SetLoop(r.ReadEnum<ShipClass>(), r.ReadBoolean()),
        16 => new Command.SetAutoAbilities(r.ReadBoolean()),
        17 => new Command.StartPilot(r.ReadVarint()),
        18 => new Command.StopPilot(r.ReadVarint()),
        19 => new Command.PilotInput(r.ReadVarint(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadBoolean()),
        20 => new Command.Spawn(r.ReadEnum<Faction>(), r.ReadText(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble()),
        21 => new Command.GrantCredits(r.ReadDouble()),
        22 => new Command.SetFog(r.ReadBoolean()),
        23 => new Command.SetAI(new Side(r.ReadVarint()), r.ReadEnumOrNone<Difficulty>()),
        24 => new Command.Destroy(ReadIds(r)),
        25 => new Command.Move(ReadIds(r), r.ReadDouble(), r.ReadDouble(), r.ReadBoolean(), Queued: true),
        26 => new Command.Attack(ReadIds(r), r.ReadVarint(), Queued: true),
        27 => new Command.Patrol(ReadIds(r), PointsOf(r), r.ReadBoolean()),
        28 => new Command.Guard(ReadIds(r), r.ReadVarint(), r.ReadBoolean()),
        29 => new Command.SetStance(ReadIds(r), r.ReadEnum<Stance>()),
        30 => new Command.Deploy(r.ReadEnum<ShipClass>(), r.ReadBoolean() ? HeroOf(r) : null, r.ReadDouble(), r.ReadDouble()),
        31 => new Command.ChooseEliteDoctrine(ReadIds(r), r.ReadEnum<EliteDoctrine>()),
        32 => new Command.UpgradeStructures(ReadIds(r)),
        33 => new Command.ChooseStationDoctrine(r.ReadEnum<StationDoctrine>()),
        34 => new Command.Bombard(ReadIds(r), r.ReadDouble(), r.ReadDouble(), r.ReadBoolean()),
        35 => new Command.Surrender(),
        36 => new Command.HireShip(r.ReadEnum<ShipClass>()),
        37 => new Command.SetManualAbilities(r.ReadUInt32()),
        38 => new Command.SetManualAbilities(r.ReadUInt64()),
        var tag => throw new InvalidDataException($"Commande inconnue : {tag}"),
    };

    public static void Write(BinaryWriter w, GalaxyCommand c)
    {
        switch (c)
        {
            // Rookies first has a tag of its own: the usual order keeps the bytes of layout 3.
            case GalaxyCommand.SendFleet s:
                Tag(w, s.BestFirst ? (byte)1 : (byte)22); w.Write7BitEncodedInt(s.Fleet); w.Write7BitEncodedInt(s.Dest);
                w.Write(s.Ships is not null);
                if (s.Ships is { } ships)
                {
                    w.Write7BitEncodedInt(ships.Count);
                    foreach (var (cls, n) in ships)
                    {
                        w.Write((byte)cls);
                        w.Write7BitEncodedInt(n);
                    }
                }
                w.Write(s.Heroes is not null);
                if (s.Heroes is { } heroes)
                {
                    w.Write7BitEncodedInt(heroes.Length);
                    foreach (var h in heroes) HeroOf(w, h);
                }
                break;
            case GalaxyCommand.RedirectFleet f: Tag(w, 2); w.Write7BitEncodedInt(f.Fleet); w.Write7BitEncodedInt(f.Dest); break;
            case GalaxyCommand.StopFleet f: Tag(w, 3); w.Write7BitEncodedInt(f.Fleet); break;
            case GalaxyCommand.EnqueueBuild b: Tag(w, 4); w.Write7BitEncodedInt(b.Planet); w.Write((byte)b.Build.Kind); w.Write((byte)b.Build.Cls); HeroOf(w, b.Build.Hero); break;
            case GalaxyCommand.CancelBuild b: Tag(w, 5); w.Write7BitEncodedInt(b.Planet); w.Write7BitEncodedInt(b.Index); w.Write((byte)b.Queue); break;
            case GalaxyCommand.SetLoop l: Tag(w, 6); w.Write7BitEncodedInt(l.Planet); w.Write((byte)l.Cls); w.Write(l.On); break;
            case GalaxyCommand.SetRally r: Tag(w, 7); w.Write7BitEncodedInt(r.Planet); w.Write7BitEncodedInt(r.Target ?? -1); break;
            case GalaxyCommand.StartTech t: Tag(w, 8); w.Write((byte)t.Tech); break;
            case GalaxyCommand.CancelTech t: Tag(w, 9); w.Write7BitEncodedInt(t.Index); break;
            case GalaxyCommand.FireLance l: Tag(w, 10); w.Write7BitEncodedInt(l.From); w.Write7BitEncodedInt(l.Target); break;
            case GalaxyCommand.OfferTruce o: Tag(w, 11); w.Write7BitEncodedInt(o.To.Id); break;
            case GalaxyCommand.AnswerTruce a: Tag(w, 12); w.Write7BitEncodedInt(a.From.Id); w.Write(a.Accept); break;
            case GalaxyCommand.BreakTruce b: Tag(w, 13); w.Write7BitEncodedInt(b.Other.Id); break;
            case GalaxyCommand.ChooseBattle b: Tag(w, 14); w.Write7BitEncodedInt(b.Battle); w.Write((byte)b.Mode); break;
            case GalaxyCommand.DelegateBattle b: Tag(w, 15); w.Write7BitEncodedInt(b.Battle); break;
            case GalaxyCommand.Retreat b: Tag(w, 16); w.Write7BitEncodedInt(b.Battle); break;
            case GalaxyCommand.ProposeDeal p: Tag(w, 17); w.Write7BitEncodedInt(p.To.Id); w.Write((byte)p.Kind); w.Write(p.Amount); w.Write(p.PerMinute); break;
            case GalaxyCommand.AnswerDeal a: Tag(w, 18); w.Write7BitEncodedInt(a.From.Id); w.Write((byte)a.Kind); w.Write(a.Accept); break;
            case GalaxyCommand.EndDeal e: Tag(w, 19); w.Write7BitEncodedInt(e.Other.Id); w.Write((byte)e.Kind); break;
            case GalaxyCommand.ProposeAccord p:
                Tag(w, 20);
                w.Write7BitEncodedInt(p.To.Id);
                w.Write((byte)p.Kind);
                w.Write(p.Amount);
                w.Write(p.PerMinute);
                w.Write7BitEncodedInt(p.Target is Side aim ? aim.Id + 1 : 0);
                w.Write7BitEncodedInt((p.Planet ?? -1) + 1);
                w.Write((byte)(p.Tech is TechId tech ? (int)tech + 1 : 0));
                break;
            case GalaxyCommand.Court court: Tag(w, 21); w.Write7BitEncodedInt(court.Planet); break;
            case GalaxyCommand.Hire hire: Tag(w, 23); w.Write7BitEncodedInt(hire.Planet); break;
            case GalaxyCommand.EnqueueMany m:
                Tag(w, 24);
                w.Write((byte)m.Build.Kind); w.Write((byte)m.Build.Cls); HeroOf(w, m.Build.Hero);
                WriteIds(w, m.Planets);
                break;
            case GalaxyCommand.HireShip hs: Tag(w, 25); w.Write7BitEncodedInt(hs.Planet); w.Write((byte)hs.Cls); break;
            case GalaxyCommand.Train t: Tag(w, 26); w.Write7BitEncodedInt(t.Fleet); break;
            case GalaxyCommand.StopTraining t: Tag(w, 27); w.Write7BitEncodedInt(t.Fleet); break;
            case GalaxyCommand.Mission m: Tag(w, 28); w.Write7BitEncodedInt(m.Fleet); w.Write((byte)m.Kind); break;
            case GalaxyCommand.Sweep s: Tag(w, 29); w.Write7BitEncodedInt(s.Planet); break;
            case GalaxyCommand.ProbeRuins p: Tag(w, 30); w.Write7BitEncodedInt(p.Planet); break;
            case GalaxyCommand.DigRuins d: Tag(w, 31); w.Write7BitEncodedInt(d.Fleet); break;
            case GalaxyCommand.StopDigging d: Tag(w, 32); w.Write7BitEncodedInt(d.Fleet); break;
            case GalaxyCommand.StudyAncient s: Tag(w, 33); w.Write((byte)s.Tech); break;
            case GalaxyCommand.FireAncient f: Tag(w, 34); w.Write((byte)f.Weapon); w.Write7BitEncodedInt(f.Target); break;
            case GalaxyCommand.AskSupport a: Tag(w, 35); w.Write7BitEncodedInt(a.To.Id); break;
            case GalaxyCommand.ReturnService r: Tag(w, 36); w.Write7BitEncodedInt(r.To.Id); break;
            case GalaxyCommand.HoldThreat h: Tag(w, 37); w.Write7BitEncodedInt(h.To.Id); break;
            case GalaxyCommand.SetGoal { Kind: AimKind.Take, Foe: null } s: Tag(w, 38); w.Write7BitEncodedInt(s.With.Id); w.Write7BitEncodedInt(s.Planet); break;
            case GalaxyCommand.SetGoal s: Tag(w, 40); w.Write7BitEncodedInt(s.With.Id); w.Write((byte)s.Kind); w.Write7BitEncodedInt(s.Planet); w.Write7BitEncodedInt(s.Foe is Side foe ? foe.Id + 1 : 0); break;
            case GalaxyCommand.CounterOffer o: Tag(w, 39); w.Write7BitEncodedInt(o.From.Id); break;
            case GalaxyCommand.ProposeBargain b: Tag(w, 41); w.Write7BitEncodedInt(b.To.Id); WriteBargain(w, b.Terms); break;
            case GalaxyCommand.AnswerBargain a: Tag(w, 42); w.Write7BitEncodedInt(a.From.Id); w.Write7BitEncodedInt(a.Id); w.Write(a.Accept); break;
            case GalaxyCommand.WithdrawBargain b: Tag(w, 43); w.Write7BitEncodedInt(b.To.Id); break;
            case GalaxyCommand.Claim x: Tag(w, 44); w.Write7BitEncodedInt(x.On.Id); w.Write7BitEncodedInt(x.Planet); break;
            default: throw new ArgumentException($"Commande sans format : {c.GetType().Name}");
        }
    }

    public static GalaxyCommand ReadGalaxyCommand(BinaryReader r) => r.ReadByte() switch
    {
        (1 or 22) and var send => new GalaxyCommand.SendFleet(r.ReadVarint(), r.ReadVarint(), r.ReadBoolean() ? CountsOf(r) : null, r.ReadBoolean() ? HeroesOf(r) : null,
            BestFirst: send == 1),
        2 => new GalaxyCommand.RedirectFleet(r.ReadVarint(), r.ReadVarint()),
        3 => new GalaxyCommand.StopFleet(r.ReadVarint()),
        4 => new GalaxyCommand.EnqueueBuild(r.ReadVarint(), new GalaxyBuild(r.ReadEnum<GalaxyBuildKind>(), r.ReadEnum<ShipClass>(), HeroOf(r))),
        5 => new GalaxyCommand.CancelBuild(r.ReadVarint(), r.ReadVarint(), r.ReadEnum<QueueSide>()),
        6 => new GalaxyCommand.SetLoop(r.ReadVarint(), r.ReadEnum<ShipClass>(), r.ReadBoolean()),
        7 => new GalaxyCommand.SetRally(r.ReadVarint(), r.ReadVarint() is var t && t >= 0 ? t : null),
        8 => new GalaxyCommand.StartTech(r.ReadEnum<TechId>()),
        9 => new GalaxyCommand.CancelTech(r.ReadVarint()),
        10 => new GalaxyCommand.FireLance(r.ReadVarint(), r.ReadVarint()),
        11 => new GalaxyCommand.OfferTruce(r.ReadSide()),
        12 => new GalaxyCommand.AnswerTruce(r.ReadSide(), r.ReadBoolean()),
        13 => new GalaxyCommand.BreakTruce(r.ReadSide()),
        14 => new GalaxyCommand.ChooseBattle(r.ReadVarint(), r.ReadEnum<BattleStatus>()),
        15 => new GalaxyCommand.DelegateBattle(r.ReadVarint()),
        16 => new GalaxyCommand.Retreat(r.ReadVarint()),
        17 => new GalaxyCommand.ProposeDeal(r.ReadSide(), r.ReadEnum<DealKind>(), r.ReadDouble(), r.ReadBoolean()),
        18 => new GalaxyCommand.AnswerDeal(r.ReadSide(), r.ReadEnum<DealKind>(), r.ReadBoolean()),
        19 => new GalaxyCommand.EndDeal(r.ReadSide(), r.ReadEnum<DealKind>()),
        20 => new GalaxyCommand.ProposeAccord(r.ReadSide(), r.ReadEnum<DealKind>(), r.ReadDouble(), r.ReadBoolean(), OptionalSide(r), OptionalPlanet(r),
            r.ReadByte() is var tech and > 0 ? Wire.Known<TechId>(tech - 1) : null),
        21 => new GalaxyCommand.Court(CourtPlanet(r)),
        23 => new GalaxyCommand.Hire(CourtPlanet(r)),
        24 => new GalaxyCommand.EnqueueMany(new GalaxyBuild(r.ReadEnum<GalaxyBuildKind>(), r.ReadEnum<ShipClass>(), HeroOf(r)), PlanetsOf(r)),
        25 => new GalaxyCommand.HireShip(CourtPlanet(r), r.ReadEnum<ShipClass>()),
        26 => new GalaxyCommand.Train(r.ReadVarint()),
        27 => new GalaxyCommand.StopTraining(r.ReadVarint()),
        28 => new GalaxyCommand.Mission(r.ReadVarint(), r.ReadEnum<GhostMission>()),
        29 => new GalaxyCommand.Sweep(CourtPlanet(r)),
        30 => new GalaxyCommand.ProbeRuins(CourtPlanet(r)),
        31 => new GalaxyCommand.DigRuins(r.ReadVarint()),
        32 => new GalaxyCommand.StopDigging(r.ReadVarint()),
        33 => new GalaxyCommand.StudyAncient(r.ReadEnum<AncientTech>()),
        34 => new GalaxyCommand.FireAncient(r.ReadEnum<AncientTech>(), CourtPlanet(r)),
        35 => new GalaxyCommand.AskSupport(r.ReadSide()),
        36 => new GalaxyCommand.ReturnService(r.ReadSide()),
        37 => new GalaxyCommand.HoldThreat(r.ReadSide()),
        38 => new GalaxyCommand.SetGoal(r.ReadSide(), CourtPlanet(r)),
        39 => new GalaxyCommand.CounterOffer(r.ReadSide()),
        40 => SetGoalOf(r),
        41 => new GalaxyCommand.ProposeBargain(r.ReadSide(), BargainOf(r)),
        42 => new GalaxyCommand.AnswerBargain(r.ReadSide(), r.ReadVarint(), r.ReadBoolean()),
        43 => new GalaxyCommand.WithdrawBargain(r.ReadSide()),
        44 => new GalaxyCommand.Claim(r.ReadSide(), r.ReadVarint()),
        var tag => throw new InvalidDataException($"Commande galactique inconnue : {tag}"),
    };

    static void Tag(BinaryWriter w, byte tag) => w.Write(tag);

    /// <summary>A goal with its kind: the side, the kind, the planet, the side whose ships it asks to destroy (none for the others).</summary>
    static GalaxyCommand SetGoalOf(BinaryReader r)
    {
        var with = r.ReadSide();
        var kind = r.ReadEnum<AimKind>();
        return new GalaxyCommand.SetGoal(with, CourtPlanet(r), kind, OptionalSide(r));
    }

    internal static void WriteBargain(BinaryWriter w, Bargain b)
    {
        w.Write(b.Credits);
        WriteIds(w, b.Planets);
        w.Write7BitEncodedInt(b.Techs.Length);
        foreach (var t in b.Techs) w.Write((byte)t);
        w.Write7BitEncodedInt(b.Accords.Length);
        foreach (var a in b.Accords) w.Write((byte)a);
        w.Write7BitEncodedInt(b.Target is Side aim ? aim.Id + 1 : 0);
    }

    internal static Bargain BargainOf(BinaryReader r)
    {
        var credits = r.ReadDouble();
        var planets = new int[Few(r, Bargain.MaxPlanets)];
        for (var i = 0; i < planets.Length; i++) planets[i] = CourtPlanet(r);
        var techs = new TechId[Few(r, Bargain.MaxTechs)];
        for (var i = 0; i < techs.Length; i++) techs[i] = r.ReadEnum<TechId>();
        var accords = new DealKind[Few(r, Bargain.MaxAccords)];
        for (var i = 0; i < accords.Length; i++) accords[i] = r.ReadEnum<DealKind>();
        return new Bargain(credits, planets, techs, accords, OptionalSide(r));
    }

    static int Few(BinaryReader r, int max) => r.ReadVarint() is var n && n >= 0 && n <= max ? n : throw new InvalidDataException($"Marché de {n} termes");

    /// <summary>A side as n + 1, 0 for none; checked as Wire.ReadSide checks one.</summary>
    static Side? OptionalSide(BinaryReader r) => r.ReadVarint() is var n && n == 0 ? null
        : n - 1 is var id && id is >= 0 and <= Lobby.MaxSeats ? new Side(id) : throw new InvalidDataException($"Camp inconnu : {n - 1}");

    /// <summary>A planet to win over; its range is the galaxy's to check (Galaxies.CanCourt).</summary>
    static int CourtPlanet(BinaryReader r) => r.ReadVarint() is var n && n is >= 0 and <= 1 << 16 ? n : throw new InvalidDataException($"Planète {n}");

    /// <summary>A planet as n + 1, 0 for none; its range is the galaxy's to check (Commands.Apply).</summary>
    static int? OptionalPlanet(BinaryReader r) => r.ReadVarint() is var n && n == 0 ? null : n is > 0 and <= 1 << 16 ? n - 1 : throw new InvalidDataException($"Planète {n}");

    static void WriteIds(BinaryWriter w, int[] ids)
    {
        w.Write7BitEncodedInt(ids.Length);
        foreach (var id in ids) w.Write7BitEncodedInt(id);
    }

    /// <summary>The planets a build goes to, in the order chosen: no more than a galaxy has (Commands.Apply checks each).</summary>
    static int[] PlanetsOf(BinaryReader r)
    {
        var n = r.ReadVarint();
        if (n is < 0 or > MaxPlanets) throw new InvalidDataException($"Liste de {n} planètes");
        var planets = new int[n];
        for (var i = 0; i < n; i++) planets[i] = CourtPlanet(r);
        return planets;
    }

    static int[] ReadIds(BinaryReader r)
    {
        var ids = new int[Length(r)];
        for (var i = 0; i < ids.Length; i++) ids[i] = r.ReadVarint();
        return ids;
    }

    /// <summary>A patrol's points: no more than a patrol takes, so a forged count allocates nothing.</summary>
    static Point[] PointsOf(BinaryReader r)
    {
        var n = r.ReadVarint();
        if (n is < 0 or >= Movement.MaxRoute) throw new InvalidDataException($"Patrouille de {n} points");
        var points = new Point[n];
        for (var i = 0; i < n; i++) points[i] = new Point(r.ReadDouble(), r.ReadDouble());
        return points;
    }

    static int Length(BinaryReader r)
    {
        var n = r.ReadVarint();
        return n is >= 0 and <= MaxList ? n : throw new InvalidDataException($"Liste de {n} éléments");
    }

    static void AimOf(BinaryWriter w, Aim? aim)
    {
        w.Write(aim is not null);
        if (aim is not Aim a) return;
        w.Write(a.X);
        w.Write(a.Y);
        w.Write7BitEncodedInt(a.Id ?? -1);
    }

    static Aim? AimOf(BinaryReader r) =>
        r.ReadBoolean() ? new Aim(r.ReadDouble(), r.ReadDouble(), r.ReadVarint() is var id && id >= 0 ? id : null) : null;

    static void HeroOf(BinaryWriter w, HeroId h)
    {
        w.Write((byte)h.Faction);
        w.Write((byte)h.Role);
    }

    static HeroId HeroOf(BinaryReader r) => new(r.ReadEnum<Faction>(), r.ReadEnum<HeroRole>());

    static ShipCounts CountsOf(BinaryReader r)
    {
        var counts = new ShipCounts();
        for (var n = Length(r); n > 0; n--) counts[r.ReadEnum<ShipClass>()] = r.ReadVarint();
        return counts;
    }

    static HeroId[] HeroesOf(BinaryReader r)
    {
        var heroes = new HeroId[Length(r)];
        for (var i = 0; i < heroes.Length; i++) heroes[i] = HeroOf(r);
        return heroes;
    }
}
