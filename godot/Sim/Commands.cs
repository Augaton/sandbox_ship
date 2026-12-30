// What players ask of a battle or of the galaxy, as plain data, and its application (not in the
// web version). The screens no longer call the simulation themselves: they send commands, that a
// sink (CommandSinks.cs) applies at once, keeps for the next step, or hands to a host. A command
// names entities, fleets and planets by id, never by reference, and does not say whose it is:
// whoever applies it stamps it with the side it came from, and Apply checks that side's rights.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>A battle command. Ships ordered together are listed in the order they were selected: it sets their places in the formation.</summary>
public abstract record Command
{
    /// <summary>
    /// Ships to a point in formation; with `AttackMove`, they fight what they meet on the way. Orders
    /// `Queued` (Shift) wait for the ones before them to be done.
    /// </summary>
    public sealed record Move(int[] Ships, double X, double Y, bool AttackMove = false, bool Queued = false) : Command;
    /// <summary>Ships at a foe the issuer's team sees.</summary>
    public sealed record Attack(int[] Ships, int Target, bool Queued = false) : Command;
    public sealed record Stop(int[] Ships) : Command;
    /// <summary>Ships round the points and back for good, fighting what they meet (Movement.IssuePatrol).</summary>
    public sealed record Patrol(int[] Ships, Point[] Points, bool Queued = false) : Command;
    /// <summary>Ships guarding one of the issuer's side or of an ally's, ship or structure, and following it.</summary>
    public sealed record Guard(int[] Ships, int Ward, bool Queued = false) : Command;
    /// <summary>Ships that shell spots (the artillery) shelling this one, seen or not, until told otherwise; the others of the list are left as they are.</summary>
    public sealed record Bombard(int[] Ships, double X, double Y, bool Queued = false) : Command;
    /// <summary>How ships fight between orders.</summary>
    public sealed record SetStance(int[] Ships, Stance Stance) : Command;
    /// <summary>One ability of one ship or structure, at the aim when it needs one.</summary>
    public sealed record UseAbility(int Caster, AbilityId Ability, Aim? Aim = null) : Command;
    /// <summary>`Count` ships of a class at once (Shift: five), as many as the queue and the credits allow.</summary>
    public sealed record EnqueueShip(ShipClass Cls, int Count = 1) : Command;
    public sealed record EnqueueHero(HeroId Hero) : Command;
    /// <summary>Hires a mercenary ship: it joins the reserve at once, for more than the price of building it (Structures.HireShip).</summary>
    public sealed record HireShip(ShipClass Cls) : Command;
    /// <summary>The station's next level.</summary>
    public sealed record UpgradeStation : Command;
    /// <summary>The next level of a platform or an outpost.</summary>
    public sealed record UpgradeStructure(int Structure) : Command;
    /// <summary>The next level of each of these buildings, the station's among them, in this order while the credits last.</summary>
    public sealed record UpgradeStructures(int[] Structures) : Command;
    /// <summary>The station's doctrine for the battle, from its level 3.</summary>
    public sealed record ChooseStationDoctrine(StationDoctrine Doctrine) : Command;
    public sealed record StartResearch(TechId Tech) : Command;
    public sealed record PlaceStructure(BuildableType Type, double X, double Y) : Command;
    /// <summary>A queued ship (units) or station work (buildings), refunded; `Index` as the queue stood when sent.</summary>
    public sealed record CancelQueued(int Index, QueueSide Queue) : Command;
    public sealed record CancelConstruction(int Structure) : Command;
    /// <summary>A research job, 0 being the running one.</summary>
    public sealed record CancelResearch(int Index) : Command;
    /// <summary>Where new ships gather once out of the shipyard.</summary>
    public sealed record SetRally(double X, double Y) : Command;
    /// <summary>The issuer's elites without a doctrine take this one, of their family, for good (EliteDoctrines.cs).</summary>
    public sealed record ChooseEliteDoctrine(int[] Ships, EliteDoctrine Doctrine) : Command;
    /// <summary>A ship of the reserve (its class, and its hero if one) called in by hyperspace at a point (Reserves.cs).</summary>
    public sealed record Deploy(ShipClass Cls, HeroId? Hero, double X, double Y) : Command;
    /// <summary>Keeps a ship class in production, or stops it.</summary>
    public sealed record SetLoop(ShipClass Cls, bool On) : Command;
    /// <summary>The issuer's ships use their abilities by themselves.</summary>
    public sealed record SetAutoAbilities(bool On) : Command;
    public sealed record SetManualAbilities(ulong Mask) : Command;
    /// <summary>Takes the controls of a ship: it forgets its order and flies by hand.</summary>
    public sealed record StartPilot(int Ship) : Command;
    /// <summary>Gives the controls back: the ship holds where it is.</summary>
    public sealed record StopPilot(int Ship) : Command;
    /// <summary>A flown ship's controls, sent whenever they change: thrust and turn from -1 to 1, the point aimed at, the trigger.</summary>
    public sealed record PilotInput(int Ship, double Thrust, double Turn, double AimX, double AimY, bool Firing) : Command;

    // Sandbox tools: only where the world allows them (World.SandboxTools).

    /// <summary>A unit or structure of a race, on that race's side: `What` is a ship class, a structure, "station" or a hero role, as Ids name them.</summary>
    public sealed record Spawn(Faction Race, string What, double X, double Y, double Angle) : Command;
    /// <summary>Credits for the issuer: a sum above nothing, never past Commands.GrantedMax.</summary>
    public sealed record GrantCredits(double Amount) : Command;
    public sealed record SetFog(bool On) : Command;
    /// <summary>A side plays by itself at this difficulty, or (null) only does what it is told.</summary>
    public sealed record SetAI(Side Side, Difficulty? Difficulty) : Command;
    /// <summary>Destroys these entities, whoever they belong to.</summary>
    public sealed record Destroy(int[] Entities) : Command;

    /// <summary>The issuer's side gives up the battle: all it has is lost, and the mode decides who wins (Surrenders.cs). Not in a campaign battle.</summary>
    public sealed record Surrender : Command;
}

/// <summary>A galaxy command.</summary>
public abstract record GalaxyCommand
{
    /// <summary>
    /// A docked fleet towards a planet: whole, or the ships and heroes chosen, the rest staying
    /// behind; those leaving take the fleet's best veterans, or with `BestFirst` false its rookies first.
    /// </summary>
    public sealed record SendFleet(int Fleet, int Dest, ShipCounts? Ships = null, HeroId[]? Heroes = null, bool BestFirst = true) : GalaxyCommand;
    /// <summary>A fleet, docked or on the move, towards a planet the shorter way.</summary>
    public sealed record RedirectFleet(int Fleet, int Dest) : GalaxyCommand;
    /// <summary>A fleet on the move stops at its next planet.</summary>
    public sealed record StopFleet(int Fleet) : GalaxyCommand;
    public sealed record EnqueueBuild(int Planet, GalaxyBuild Build) : GalaxyCommand;
    public sealed record CancelBuild(int Planet, int Index, QueueSide Queue) : GalaxyCommand;
    public sealed record SetLoop(int Planet, ShipClass Cls, bool On) : GalaxyCommand;
    /// <summary>Where a planet's new ships leave for; null, or the planet itself, clears it.</summary>
    public sealed record SetRally(int Planet, int? Target) : GalaxyCommand;
    public sealed record StartTech(TechId Tech) : GalaxyCommand;
    public sealed record CancelTech(int Index) : GalaxyCommand;
    /// <summary>Fires the star lance of planet `From` at planet `Target`.</summary>
    public sealed record FireLance(int From, int Target) : GalaxyCommand;
    public sealed record OfferTruce(Side To) : GalaxyCommand;
    /// <summary>Accepts or refuses the truce `From` offered.</summary>
    public sealed record AnswerTruce(Side From, bool Accept) : GalaxyCommand;
    public sealed record BreakTruce(Side Other) : GalaxyCommand;
    /// <summary>Offers `To` a deal: a tribute or a demand of `Amount` credits, once or each minute.</summary>
    public sealed record ProposeDeal(Side To, DealKind Kind, double Amount = 0, bool PerMinute = false) : GalaxyCommand;
    /// <summary>Accepts or refuses the deal of this kind `From` offered.</summary>
    public sealed record AnswerDeal(Side From, DealKind Kind, bool Accept) : GalaxyCommand;
    /// <summary>
    /// Offers `To` any deal, those of GalaxyAccords.cs included: a joint war on `Target`, an
    /// ultimatum for credits or `Planet`, with a tribute's `Amount`;
    /// a lasting peace, `Planet` or a level of `Tech` passed between the two for `Amount` credits.
    /// </summary>
    public sealed record ProposeAccord(Side To, DealKind Kind, double Amount = 0, bool PerMinute = false, Side? Target = null, int? Planet = null,
        TechId? Tech = null) : GalaxyCommand;
    /// <summary>Starts winning over the independents of `Planet` (Galaxies.Court).</summary>
    public sealed record Court(int Planet) : GalaxyCommand;
    /// <summary>
    /// The same build ordered on each of `Planets`, in that order, while the treasury lasts (Galaxies.EnqueueMany):
    /// a planet that cannot build it is passed over. Each planet once, at most the galaxy's.
    /// </summary>
    public sealed record EnqueueMany(GalaxyBuild Build, int[] Planets) : GalaxyCommand;
    /// <summary>Starts the formation of a fleet docked at one of the issuer's planets with an academy (Galaxies.Train).</summary>
    public sealed record Train(int Fleet) : GalaxyCommand;
    /// <summary>Stops a fleet's formation; what it cost comes back (Galaxies.StopTraining).</summary>
    public sealed record StopTraining(int Fleet) : GalaxyCommand;
    /// <summary>Hires the company of mercenaries camped at one of the issuer's planets (Galaxies.Hire).</summary>
    public sealed record Hire(int Planet) : GalaxyCommand;
    /// <summary>Hires mercenary ships of a class at one of the issuer's planets: they join its fleet at once (Galaxies.HireShip).</summary>
    public sealed record HireShip(int Planet, ShipClass Cls) : GalaxyCommand;
    /// <summary>Probes the ruins of a planet from afar: for credits and a turn, their guard and fragment become known (Galaxies.Probe).</summary>
    public sealed record ProbeRuins(int Planet) : GalaxyCommand;
    /// <summary>A fleet docked on ancient ruins starts digging them (Galaxies.Dig); it stays there until it is done.</summary>
    public sealed record DigRuins(int Fleet) : GalaxyCommand;
    /// <summary>Stops a fleet's dig: nothing is lost (Galaxies.StopDig).</summary>
    public sealed record StopDigging(int Fleet) : GalaxyCommand;
    /// <summary>Starts a study at the Institute of the ancients: its fragments and credits are paid now (Galaxies.Study).</summary>
    public sealed record StudyAncient(AncientTech Tech) : GalaxyCommand;
    /// <summary>Fires an ancient weapon at a planet within reach of the Institute (Galaxies.Fire).</summary>
    public sealed record FireAncient(AncientTech Weapon, int Target) : GalaxyCommand;
    /// <summary>Asks an AI at peace with the issuer, or allied, for a reinforcement in credits; a favour is then owed (Galaxies.AskSupport).</summary>
    public sealed record AskSupport(Side To) : GalaxyCommand;
    /// <summary>Pays an AI that supported the issuer back: the favour owed is returned (Galaxies.ReturnService).</summary>
    public sealed record ReturnService(Side To) : GalaxyCommand;
    /// <summary>Keeps a threat an AI defied: war is declared on it (Galaxies.HoldThreat).</summary>
    public sealed record HoldThreat(Side To) : GalaxyCommand;
    /// <summary>
    /// Sets an allied AI a goal together (Galaxies.SetGoal): take the enemy planet `Planet`, hold the planet `Planet`, or destroy the ships `Foe` has docked at
    /// `Planet`. The first has the bytes it had (tag 38); the others a tag of their own (40).
    /// </summary>
    public sealed record SetGoal(Side With, int Planet, AimKind Kind = AimKind.Take, Side? Foe = null) : GalaxyCommand;
    /// <summary>Answers the ultimatum `From`, an AI, made the issuer with credits in place of what it asks (Galaxies.CounterUltimatum).</summary>
    public sealed record CounterOffer(Side From) : GalaxyCommand;
    public sealed record ProposeBargain(Side To, Bargain Terms) : GalaxyCommand;
    public sealed record AnswerBargain(Side From, int Id, bool Accept) : GalaxyCommand;
    public sealed record WithdrawBargain(Side To) : GalaxyCommand;
    public sealed record Claim(Side On, int Planet) : GalaxyCommand;
    /// <summary>Ends a deal with `Other`: breaks a truce or an alliance, gives up trade, stops or lets off a tribute.</summary>
    public sealed record EndDeal(Side Other, DealKind Kind) : GalaxyCommand;
    /// <summary>
    /// How the issuer wants a battle waiting for it fought: commanded in the battle view (Tactical)
    /// or resolved on its own (Auto). It starts once every human side in it has chosen.
    /// </summary>
    public sealed record ChooseBattle(int Battle, BattleStatus Mode) : GalaxyCommand;
    /// <summary>Leaves a battle being commanded: the AI plays the issuer's side; with nobody commanding it, it plays on by itself.</summary>
    public sealed record DelegateBattle(int Battle) : GalaxyCommand;
    /// <summary>The attacker falls back: its survivors return where they came from.</summary>
    public sealed record Retreat(int Battle) : GalaxyCommand;
    /// <summary>A ghost docked at an enemy planet begins a mission there (GhostMission.None cancels the one under way; Galaxies.StartMission).</summary>
    public sealed record Mission(int Fleet, GhostMission Kind) : GalaxyCommand;
    /// <summary>Sweeps a planet of the issuer's: the ghosts docked there are found out (Galaxies.Sweep).</summary>
    public sealed record Sweep(int Planet) : GalaxyCommand;
}

public static partial class Commands
{
    /// <summary>Sandbox spawns stop here: past it, the game would crawl.</summary>
    public const int MaxEntities = 2500;
    /// <summary>
    /// The credits sandbox grants stop at: twenty times what the sandbox starts with. A replay is a
    /// file from anyone, and its grants were taken whatever their sum, below nothing or near infinity.
    /// </summary>
    public const double GrantedMax = 1_000_000;

    static readonly Result Invalid = Result.Fail("Ordre invalide");
    static readonly Result NotYours = Result.Fail("Pas sous tes ordres");

    static bool Defined<T>(T value) where T : struct, Enum => Enum.IsDefined(value);
    static bool Finite(double x, double y) => double.IsFinite(x) && double.IsFinite(y);

    /// <summary>
    /// Applies a battle command for `issuer`, who may only order its own side's entities and
    /// queues, and only aim at foes its team sees. Ids of entities gone since pass: the order
    /// skips them. Malformed commands (unknown values, points off any map) are refused, never thrown on.
    /// </summary>
    public static Result Apply(World world, Side issuer, Command c)
    {
        // Refused with nothing done, and not kept: a client's Spawn would carry kilobytes into the log.
        if (c is Command.Spawn or Command.GrantCredits or Command.SetFog or Command.SetAI or Command.Destroy && !world.SandboxTools)
            return Result.Fail("Réservé au bac à sable");
        // Likewise, a give-up that makes no sense now.
        if (c is Command.Surrender && Surrenders.Refused(world, issuer) is { } cannot) return Result.Fail(cannot);
        // Kept as it is applied, whatever comes of it: played again, it comes to the same.
        c = Trimmed(world, issuer, c);
        world.Log?.Add(world.StepCount, issuer, c);
        switch (c)
        {
            case Command.Move m:
                if (!Finite(m.X, m.Y)) return Invalid;
                if (Own(world, issuer, m.Ships) is { Ok: false } moveRefused) return moveRefused;
                Movement.IssueMove(world, m.Ships, m.X, m.Y, m.AttackMove, m.Queued);
                return Result.OK;
            case Command.Attack a:
            {
                if (Own(world, issuer, a.Ships) is { Ok: false } refused) return refused;
                if (world.Entities.Get(a.Target) is not { } target || !Vision.IsVisible(world, issuer, target)) return Result.Fail("Cible hors de vue");
                Movement.IssueAttack(world, a.Ships, a.Target, a.Queued);
                return Result.OK;
            }
            case Command.Stop s:
                if (Own(world, issuer, s.Ships) is { Ok: false } stopRefused) return stopRefused;
                Movement.IssueStop(world, s.Ships);
                return Result.OK;
            case Command.Patrol p:
            {
                if (p.Points is not { Length: > 0 and < Movement.MaxRoute } points) return Invalid;
                foreach (var point in points) if (!Finite(point.X, point.Y)) return Invalid;
                if (Own(world, issuer, p.Ships) is { Ok: false } refused) return refused;
                Movement.IssuePatrol(world, p.Ships, points, p.Queued);
                return Result.OK;
            }
            case Command.Guard g:
            {
                if (Own(world, issuer, g.Ships) is { Ok: false } refused) return refused;
                if (world.Entities.Get(g.Ward) is not { } ward || !Worlds.Allies(world, issuer, ward.Side)) return Result.Fail("Choisis un allié");
                Movement.IssueGuard(world, g.Ships, g.Ward, g.Queued);
                return Result.OK;
            }
            case Command.Bombard b:
            {
                if (!Finite(b.X, b.Y)) return Invalid;
                if (Own(world, issuer, b.Ships) is { Ok: false } refused) return refused;
                if (!Array.Exists(b.Ships, id => world.Entities.Get(id) is { Kind: EntityKind.Ship } s && Ships.Defs[s.Cls].AreaRange > 0))
                    return Result.Fail("Aucun vaisseau de la sélection ne bombarde de zone");
                // On the map, as a snapshot's float holds it.
                Movement.IssueBombard(world, b.Ships, Math.Clamp(b.X, 0, world.Width), Math.Clamp(b.Y, 0, world.Height), b.Queued);
                return Result.OK;
            }
            case Command.SetStance st:
                if (!Defined(st.Stance)) return Invalid;
                if (Own(world, issuer, st.Ships) is { Ok: false } stanceRefused) return stanceRefused;
                Movement.SetStance(world, st.Ships, st.Stance);
                return Result.OK;
            case Command.UseAbility u:
            {
                if (!Defined(u.Ability) || u.Aim is { } aim && !Finite(aim.X, aim.Y)) return Invalid;
                if (world.Entities.Get(u.Caster) is not { } e) return Result.Fail("Unité détruite");
                if (e.Side != issuer) return NotYours;
                return AbilitySystem.UseAbility(world, e, u.Ability, u.Aim);
            }
            case Command.EnqueueShip q:
            {
                if (!Defined(q.Cls) || q.Count < 1) return Invalid;
                var first = Structures.EnqueueShip(world, issuer, q.Cls);
                for (var i = 1; first.Ok && i < q.Count; i++)
                {
                    if (!Structures.EnqueueShip(world, issuer, q.Cls).Ok) break;
                }
                return first;
            }
            case Command.HireShip hs:
                return Defined(hs.Cls) ? Structures.HireShip(world, issuer, hs.Cls) : Invalid;
            case Command.EnqueueHero h:
                return Hero(h.Hero) ? Structures.EnqueueHero(world, issuer, h.Hero) : Invalid;
            case Command.UpgradeStation:
                return Structures.EnqueueUpgrade(world, issuer);
            case Command.UpgradeStructure u:
                return Structures.UpgradeStructure(world, issuer, u.Structure);
            case Command.UpgradeStructures u:
                return Structures.UpgradeMany(world, issuer, u.Structures);
            case Command.ChooseStationDoctrine d:
                return Defined(d.Doctrine) ? Structures.ChooseDoctrine(world, issuer, d.Doctrine) : Invalid;
            case Command.StartResearch r:
                return Defined(r.Tech) ? Structures.StartResearch(world, issuer, r.Tech) : Invalid;
            case Command.PlaceStructure p:
                return Defined(p.Type) && Finite(p.X, p.Y) ? Structures.PlaceStructure(world, issuer, p.Type, p.X, p.Y) : Invalid;
            case Command.CancelQueued q:
                if (!Defined(q.Queue)) return Invalid;
                Structures.CancelQueued(world, issuer, q.Index, q.Queue);
                return Result.OK;
            case Command.CancelConstruction cc:
                Structures.CancelConstruction(world, issuer, cc.Structure);
                return Result.OK;
            case Command.CancelResearch cr:
                Structures.CancelResearch(world, issuer, cr.Index);
                return Result.OK;
            case Command.ChooseEliteDoctrine cd:
            {
                if (!Defined(cd.Doctrine) || cd.Doctrine == EliteDoctrine.None) return Invalid;
                if (Own(world, issuer, cd.Ships) is { Ok: false } refused) return refused;
                // Those that may take it do; the result says why the first that may not.
                string? why = null;
                var taken = false;
                foreach (var id in cd.Ships)
                {
                    if (world.Entities.Get(id) is not { } s) continue;
                    if (Veterans.DoctrineRefused(issuer, s, cd.Doctrine) is { } no) why ??= no;
                    else
                    {
                        Veterans.Doctrine(world, s, cd.Doctrine);
                        taken = true;
                    }
                }
                return taken ? Result.OK : Result.Fail(why ?? "Unité détruite");
            }
            case Command.Deploy d:
                if (!Defined(d.Cls) || !Finite(d.X, d.Y) || d.Hero is HeroId called && (!Hero(called) || Heroes.Defs[called].Base != d.Cls)) return Invalid;
                return Reserves.Deploy(world, issuer, new ReserveShip(d.Cls, d.Hero), d.X, d.Y);
            case Command.SetRally r:
            {
                if (!Finite(r.X, r.Y)) return Invalid;
                if (!world.Factions.TryGetValue(issuer, out var f)) return NotYours;
                // On the map: new ships fly there as they are told, and a snapshot's float holds it.
                f.RallyX = Math.Clamp(r.X, 0, world.Width);
                f.RallyY = Math.Clamp(r.Y, 0, world.Height);
                return Result.OK;
            }
            case Command.SetLoop l:
            {
                if (!Defined(l.Cls)) return Invalid;
                if (!world.Factions.TryGetValue(issuer, out var f)) return NotYours;
                if (l.On && Ships.CanBuild(f.Race, l.Cls) is { Ok: false } foreign) return foreign;
                if (!l.On) f.Repeat.Remove(l.Cls);
                else if (!f.Repeat.Contains(l.Cls)) f.Repeat.Add(l.Cls);
                return Result.OK;
            }
            case Command.SetAutoAbilities a:
            {
                if (!world.Factions.TryGetValue(issuer, out var f)) return NotYours;
                f.AutoAbilities = a.On;
                return Result.OK;
            }
            case Command.SetManualAbilities m:
            {
                if ((m.Mask & ~Abilities.AllMask) != 0) return Invalid;
                if (!world.Factions.TryGetValue(issuer, out var f)) return NotYours;
                f.ManualAbilities = m.Mask;
                return Result.OK;
            }
            case Command.StartPilot p:
            {
                if (OwnShip(world, issuer, p.Ship) is not { } s) return NotYours;
                s.Order = null;
                s.Queue?.Clear();
                s.Pilot = new Pilot { AimX = s.X, AimY = s.Y };
                return Result.OK;
            }
            case Command.StopPilot p:
            {
                if (OwnShip(world, issuer, p.Ship) is not { } s) return NotYours;
                s.Pilot = null;
                s.GuardX = s.X;
                s.GuardY = s.Y;
                return Result.OK;
            }
            case Command.PilotInput p:
            {
                if (!Finite(p.Thrust, p.Turn) || !Finite(p.AimX, p.AimY)) return Invalid;
                if (OwnShip(world, issuer, p.Ship)?.Pilot is not { } pilot) return Result.Fail("Vaisseau non piloté");
                pilot.Thrust = Math.Clamp(p.Thrust, -1, 1);
                pilot.Turn = Math.Clamp(p.Turn, -1, 1);
                pilot.Firing = p.Firing;
                pilot.AimX = p.AimX;
                pilot.AimY = p.AimY;
                return Result.OK;
            }
            case Command.Spawn s:
                if (!Defined(s.Race) || s.What is null || !Finite(s.X, s.Y) || !double.IsFinite(s.Angle)) return Invalid;
                // On the map: far off it, a replay forged so would bring the spatial grid down.
                return Spawn(world, s.Race, s.What, Math.Clamp(s.X, 0, world.Width), Math.Clamp(s.Y, 0, world.Height), s.Angle);
            case Command.GrantCredits g:
            {
                if (!double.IsFinite(g.Amount) || g.Amount <= 0) return Invalid;
                if (!world.Factions.TryGetValue(issuer, out var f)) return NotYours;
                f.Credits = Math.Max(f.Credits, Math.Min(f.Credits + g.Amount, GrantedMax));
                return Result.OK;
            }
            case Command.SetFog fog:
                world.Fog = fog.On;
                return Result.OK;
            case Command.SetAI ai:
            {
                if (ai.Difficulty is Difficulty d && !Defined(d)) return Invalid;
                if (!world.Factions.TryGetValue(ai.Side, out var f)) return Result.Fail("Camp inconnu");
                f.AI = ai.Difficulty is Difficulty level ? Worlds.NewAI(level) : null;
                return Result.OK;
            }
            case Command.Destroy d:
                if (d.Entities is null) return Invalid;
                foreach (var id in d.Entities)
                {
                    if (world.Entities.Get(id) is { } e) e.Hull = 0;
                }
                return Result.OK;
            case Command.Surrender:
                Surrenders.Apply(world, issuer);
                return Result.OK;
            default:
                return Invalid;
        }
    }

    /// <summary>
    /// The command with its list cut to what can matter: a forged one may name tens of thousands of
    /// ids, and the replay log keeps every command for the whole battle.
    /// </summary>
    static Command Trimmed(World world, Side issuer, Command c) => c switch
    {
        Command.Move m => m with { Ships = Named(world, issuer, m.Ships) },
        Command.Attack a => a with { Ships = Named(world, issuer, a.Ships) },
        Command.Stop s => s with { Ships = Named(world, issuer, s.Ships) },
        Command.Patrol p => p with { Ships = Named(world, issuer, p.Ships) },
        Command.Guard g => g with { Ships = Named(world, issuer, g.Ships) },
        Command.Bombard b => b with { Ships = Named(world, issuer, b.Ships) },
        Command.SetStance s => s with { Ships = Named(world, issuer, s.Ships) },
        Command.ChooseEliteDoctrine d => d with { Ships = Named(world, issuer, d.Ships) },
        // Another's structure is passed over there, not a reason to refuse the rest.
        Command.UpgradeStructures u => u with { Structures = Named(world, issuer, u.Structures, othersRefuse: false) },
        _ => c,
    };

    /// <summary>
    /// The ids of entities that exist and are the issuer's, each once, in the order named. One of
    /// another side gets an order of ships refused (Own): it alone is then kept.
    /// </summary>
    static int[] Named(World world, Side issuer, int[]? ids, bool othersRefuse = true)
    {
        if (ids is null) return null!; // Apply refuses it.
        var kept = new List<int>();
        var seen = new HashSet<int>();
        foreach (var id in ids)
        {
            if (!seen.Add(id) || world.Entities.Get(id) is not { } e) continue;
            if (e.Side == issuer) kept.Add(id);
            else if (othersRefuse) return [id];
        }
        return kept.Count == ids.Length ? ids : [.. kept];
    }

    /// <summary>Every entity named that still exists is the issuer's.</summary>
    static Result Own(World world, Side issuer, int[]? ids)
    {
        if (ids is null) return Invalid;
        foreach (var id in ids)
        {
            if (world.Entities.Get(id) is { } e && e.Side != issuer) return NotYours;
        }
        return Result.OK;
    }

    static Entity? OwnShip(World world, Side issuer, int id) =>
        world.Entities.Get(id) is { Kind: EntityKind.Ship } s && s.Side == issuer ? s : null;

    static bool Hero(HeroId id) => Heroes.Defs.ContainsKey(id);

    public static Side? SeatFor(World world, Faction race)
    {
        Side own = race;
        if (world.Factions.TryGetValue(own, out var f) && f.Race == race) return own;
        foreach (var side in world.Factions.Values) if (side.Race == race) return side.Id;
        if (race > Faction.Errant || world.Factions.ContainsKey(own))
        {
            var free = Enumerable.Range(0, Lobby.MaxSeats).Select(Lobby.SideOf).Where(s => !world.Factions.ContainsKey(s)).ToList();
            if (free.Count == 0) return null;
            own = free[^1];
        }
        Worlds.AddSide(world, own, race, 0);
        return own;
    }

    /// <summary>Places a unit or structure of a race for the sandbox, on that race's own side; refused once the battle is full.</summary>
    static Result Spawn(World world, Faction race, string what, double x, double y, double angle)
    {
        if (world.Entities.Count >= MaxEntities) return Result.Fail($"Limite de {MaxEntities} éléments atteinte");
        if (Ids.IsBuildable(what, out var only) && !Buildables.Builds(race, only)) return Result.Fail($"Réservé aux {Factions.Defs[Buildables.Defs[only].Race!.Value].Name}");
        if (SeatFor(world, race) is not Side side) return Result.Fail("Plus de camp libre pour cette race");
        if (what == "station")
        {
            if (Worlds.StationOf(world, side) is null) Worlds.SpawnStation(world, side, x, y);
        }
        else if (Enum.TryParse<HeroRole>(what, true, out var role) && Defined(role))
        {
            // The Errants have no heroes.
            var id = new HeroId(race, role);
            if (!Hero(id)) return Result.Fail("Aucun héros pour cette faction");
            Worlds.SpawnHero(world, side, id, x, y, angle);
        }
        else if (Ids.IsShip(what))
        {
            // A pod only comes out of an elite's wreck, with its crew (Rescues.cs).
            if (Ids.Ship(what) == ShipClass.EscapePod) return Invalid;
            Worlds.SpawnShip(world, side, Ids.Ship(what), x, y, angle);
        }
        else if (Ids.IsBuildable(what, out var type))
        {
            var e = Worlds.SpawnStructure(world, side, type, x, y);
            var field = type == BuildableType.Mine ? world.Fields.Find(f => f.MineId is null && Worlds.Dist(f, e) <= f.Radius) : null;
            if (field is not null)
            {
                e.X = field.X;
                e.Y = field.Y;
                field.MineId = e.Id;
                e.FieldId = field.Id;
            }
        }
        return Result.OK;
    }

    /// <summary>
    /// Applies a galaxy command for `issuer`, who may only move its own fleets, run its own
    /// planets and research, and choose in its own battles. Malformed commands are refused.
    /// </summary>
    public static Result Apply(Galaxy g, Side issuer, GalaxyCommand c)
    {
        switch (c)
        {
            case GalaxyCommand.SendFleet s:
                if (!Planet(g, s.Dest) || s.Ships is { } ships && !Counts(ships) || s.Heroes is { } heroes && !Distinct(heroes)) return Invalid;
                return OwnFleet(g, issuer, s.Fleet) ?? Galaxies.SendFleet(g, s.Fleet, s.Dest, s.Ships, s.Heroes, s.BestFirst);
            case GalaxyCommand.RedirectFleet r:
                if (!Planet(g, r.Dest)) return Invalid;
                return OwnFleet(g, issuer, r.Fleet) ?? Galaxies.RedirectFleet(g, r.Fleet, r.Dest);
            case GalaxyCommand.StopFleet s:
                return OwnFleet(g, issuer, s.Fleet) ?? Galaxies.StopFleet(g, s.Fleet);
            case GalaxyCommand.EnqueueBuild b:
            {
                var build = b.Build;
                if (!Planet(g, b.Planet) || !Defined(build.Kind) || !Defined(build.Cls) || build.Kind == GalaxyBuildKind.Hero && !Hero(build.Hero)) return Invalid;
                return Galaxies.EnqueueBuild(g, issuer, b.Planet, build);
            }
            case GalaxyCommand.EnqueueMany m:
            {
                // A hostile list: bounded by the galaxy, each planet once and real, the build a known one.
                var build = m.Build;
                if (m.Planets.Length == 0 || m.Planets.Length > g.Planets.Count || !m.Planets.All(id => Planet(g, id)) || m.Planets.Distinct().Count() != m.Planets.Length) return Invalid;
                if (!Defined(build.Kind) || !Defined(build.Cls) || build.Kind == GalaxyBuildKind.Hero && !Hero(build.Hero)) return Invalid;
                var batch = Galaxies.EnqueueMany(g, issuer, m.Planets, build);
                return batch.Took > 0 ? Result.OK : batch.Refusals.Count > 0 ? batch.Refusals[0] : Result.Fail("Aucune planète n'a pu lancer cet ordre");
            }
            case GalaxyCommand.CancelBuild b:
                if (!Planet(g, b.Planet) || !Defined(b.Queue)) return Invalid;
                if (g.Planets[b.Planet].Owner != issuer) return NotYours;
                Galaxies.CancelBuild(g, b.Planet, b.Index, b.Queue);
                return Result.OK;
            case GalaxyCommand.SetLoop l:
                return Planet(g, l.Planet) && Defined(l.Cls) ? Galaxies.SetLoop(g, issuer, l.Planet, l.Cls, l.On) : Invalid;
            case GalaxyCommand.SetRally r:
                return Planet(g, r.Planet) && (r.Target is not int target || Planet(g, target)) ? Galaxies.SetRally(g, issuer, r.Planet, r.Target) : Invalid;
            case GalaxyCommand.StartTech t:
                return Defined(t.Tech) ? Galaxies.StartTech(g, issuer, t.Tech) : Invalid;
            case GalaxyCommand.CancelTech t:
                Galaxies.CancelTech(g, issuer, t.Index);
                return Result.OK;
            case GalaxyCommand.FireLance l:
                return Planet(g, l.From) && Planet(g, l.Target) ? Galaxies.FireLance(g, issuer, l.From, l.Target) : Invalid;
            case GalaxyCommand.OfferTruce o:
                return Galaxies.ProposeTruce(g, issuer, o.To);
            case GalaxyCommand.AnswerTruce a:
                if (a.Accept) return Galaxies.AcceptTruce(g, issuer, a.From);
                Galaxies.RefuseTruce(g, issuer, a.From);
                return Result.OK;
            case GalaxyCommand.BreakTruce b:
                return Galaxies.BreakTruce(g, issuer, b.Other);
            case GalaxyCommand.ProposeDeal p:
                if (!Defined(p.Kind) || !double.IsFinite(p.Amount)) return Invalid;
                return Galaxies.ProposeDeal(g, issuer, p.To, p.Kind, p.Amount, p.PerMinute);
            case GalaxyCommand.ProposeAccord p:
                if (!Defined(p.Kind) || !double.IsFinite(p.Amount) || p.Planet is int at && !Planet(g, at)) return Invalid;
                if (p.Target is Side aim && !g.Factions.ContainsKey(aim) || p.Tech is TechId known && !Defined(known)) return Invalid;
                return Galaxies.ProposeDeal(g, issuer, p.To, p.Kind, p.Amount, p.PerMinute, p.Target, p.Planet, p.Tech);
            case GalaxyCommand.Court court:
                return Galaxies.Court(g, issuer, court.Planet);
            case GalaxyCommand.Train t:
                return OwnFleet(g, issuer, t.Fleet) ?? Galaxies.Train(g, issuer, t.Fleet);
            case GalaxyCommand.StopTraining t:
                return OwnFleet(g, issuer, t.Fleet) ?? Galaxies.StopTraining(g, issuer, t.Fleet);
            case GalaxyCommand.ProbeRuins p:
                return Planet(g, p.Planet) ? Galaxies.Probe(g, issuer, p.Planet) : Invalid;
            case GalaxyCommand.DigRuins d:
                return OwnFleet(g, issuer, d.Fleet) ?? Galaxies.Dig(g, issuer, d.Fleet);
            case GalaxyCommand.StopDigging d:
                return OwnFleet(g, issuer, d.Fleet) ?? Galaxies.StopDig(g, issuer, d.Fleet);
            case GalaxyCommand.StudyAncient s:
                return Defined(s.Tech) ? Galaxies.Study(g, issuer, s.Tech) : Invalid;
            case GalaxyCommand.FireAncient f:
                return Defined(f.Weapon) && Planet(g, f.Target) ? Galaxies.Fire(g, issuer, f.Weapon, f.Target) : Invalid;
            case GalaxyCommand.AskSupport a:
                return Galaxies.AskSupport(g, issuer, a.To);
            case GalaxyCommand.ReturnService r:
                return Galaxies.ReturnService(g, issuer, r.To);
            case GalaxyCommand.HoldThreat h:
                return Galaxies.HoldThreat(g, issuer, h.To);
            case GalaxyCommand.SetGoal s:
                return Planet(g, s.Planet) && Defined(s.Kind) ? Galaxies.SetGoal(g, issuer, s.With, s.Planet, s.Kind, s.Foe) : Invalid;
            case GalaxyCommand.CounterOffer counter:
                return Galaxies.CounterUltimatum(g, issuer, counter.From);
            case GalaxyCommand.ProposeBargain b:
                return Galaxies.ProposeBargain(g, issuer, b.To, b.Terms);
            case GalaxyCommand.AnswerBargain a:
                return Galaxies.AnswerBargain(g, issuer, a.From, a.Id, a.Accept);
            case GalaxyCommand.WithdrawBargain b:
                return Galaxies.WithdrawBargain(g, issuer, b.To);
            case GalaxyCommand.Claim x:
                return Galaxies.Claim(g, issuer, x.On, x.Planet);
            case GalaxyCommand.Hire hire:
                return Planet(g, hire.Planet) ? Galaxies.Hire(g, issuer, hire.Planet) : Invalid;
            case GalaxyCommand.HireShip hs:
                return Planet(g, hs.Planet) && Defined(hs.Cls) ? Galaxies.HireShip(g, issuer, hs.Planet, hs.Cls) : Invalid;
            case GalaxyCommand.AnswerDeal a:
                if (!Defined(a.Kind)) return Invalid;
                if (a.Accept) return Galaxies.AcceptDeal(g, issuer, a.From, a.Kind);
                Galaxies.RefuseDeal(g, issuer, a.From, a.Kind);
                return Result.OK;
            case GalaxyCommand.EndDeal e:
                return Defined(e.Kind) ? Galaxies.EndDeal(g, issuer, e.Other, e.Kind) : Invalid;
            case GalaxyCommand.ChooseBattle b:
                if (b.Mode is not (BattleStatus.Auto or BattleStatus.Tactical)) return Invalid;
                if (OwnBattle(g, issuer, b.Battle) is not { } choosing) return NotYours;
                Galaxies.Choose(g, issuer, choosing.Id, b.Mode);
                return Result.OK;
            case GalaxyCommand.DelegateBattle b:
                if (OwnBattle(g, issuer, b.Battle) is not { } delegated) return NotYours;
                Galaxies.Delegate(g, issuer, delegated.Id);
                return Result.OK;
            case GalaxyCommand.Retreat b:
                if (g.Battles.Find(x => x.Id == b.Battle) is not { } battle || battle.Attacker != issuer) return NotYours;
                // A ghost found out has nowhere to go: the battle decides (Galaxies.CanRetreat).
                if (!Galaxies.CanRetreat(battle).Ok) return Galaxies.CanRetreat(battle);
                Galaxies.ConcludeBattle(g, battle.Id, BattleResult.Retreat);
                return Result.OK;
            case GalaxyCommand.Mission m:
                if (!Defined(m.Kind)) return Invalid;
                return OwnFleet(g, issuer, m.Fleet) ?? Galaxies.StartMission(g, issuer, m.Fleet, m.Kind);
            case GalaxyCommand.Sweep s:
                return Planet(g, s.Planet) ? Galaxies.Sweep(g, issuer, s.Planet) : Invalid;
            default:
                return Invalid;
        }
    }

    static bool Planet(Galaxy g, int id) => (uint)id < (uint)g.Planets.Count;

    /// <summary>Ship counts to split off a fleet: known classes, none below zero (a negative count would add ships).</summary>
    static bool Counts(ShipCounts ships) => ships.All(k => Defined(k.Key) && k.Value >= 0);

    /// <summary>Heroes to send, each once: a hero named twice would be cloned.</summary>
    static bool Distinct(HeroId[] heroes) => heroes.Distinct().Count() == heroes.Length;

    /// <summary>Null when the fleet is the issuer's (or gone: the order then says so itself).</summary>
    static Result? OwnFleet(Galaxy g, Side issuer, int id) =>
        g.Fleets.TryGetValue(id, out var f) && f.Side != issuer ? NotYours : null;

    static GalaxyBattle? OwnBattle(Galaxy g, Side issuer, int id) =>
        g.Battles.Find(b => b.Id == id) is { } b && (b.Attacker == issuer || b.Defender == issuer) ? b : null;
}
