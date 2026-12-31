using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Fbt;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;
using Hrot.Map.Definitions.Behavior.Orders;
using Hrot.AI.Behaviors.Orders;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2123</c> — how a play's first tick went.</summary>
    public enum PlayStart : byte
    {
        /// <summary>The play cannot run (too few members): Failure.</summary>
        Fail = 0,
        /// <summary>Not yet (e.g. no contact to act on): Running, no orders, asked again next tick.</summary>
        Wait = 1,
        /// <summary>Started: the partition inputs are filled.</summary>
        Go = 2,
    }

    /// <summary>⭐ <c>CE-2123</c> — what one member is told to do for the current phase.</summary>
    public enum MemberOrderKind : byte
    {
        /// <summary>Stay where it stands and fight (CombatPosture at its own position).</summary>
        Hold = 0,
        /// <summary>Go to <see cref="MemberOrder.Point"/>, firing on the way (the library <c>AdvanceTo</c> — no posture decision: 📐 a
        /// CombatPosture with the enemy in sight chooses Suppress and stays put, measured live on <c>tt-suppress-flank</c>).</summary>
        AdvanceTo = 1,
        /// <summary>⭐ <c>CE-1056</c> I-2d — get out of the vehicle it is aboard (the library <c>Disembark</c>; a unit member gets
        /// <c>SquadDismount</c> — its soldiers board, not it).</summary>
        Disembark = 2,
        /// <summary>⭐ <c>CE-2152</c> C-c (R-b) — hold and put rounds on <see cref="MemberOrder.Target"/> (last reported at
        /// <see cref="MemberOrder.Point"/>), seen or not: the library <c>Suppress</c>. A unit member gets <c>Order.Hold</c>.</summary>
        Suppress = 3,
        /// <summary>⭐ <c>CE-2152</c> C-c (R-c) — go for <see cref="MemberOrder.Target"/> (a man who is down) and bring him to
        /// <see cref="MemberOrder.Point"/>: the library <c>CarryCasualty</c>. A unit member holds.</summary>
        CarryCasualty = 4,
        /// <summary>⭐ <c>CE-2159</c> X-a (Squad Tactics §7.7.6, D5) — go to <see cref="MemberOrder.Point"/> and hold there, fighting only what
        /// it sees: the library CombatPosture at that point (a <see cref="Hold"/> somewhere else). ⚠ It does not face a sector — no facing
        /// control exists for a standing soldier. A unit member gets <c>Order.Hold</c>.</summary>
        Watch = 5,
        /// <summary>⭐ <c>CE-2173</c> slice 3 (B10, Air Operations §9) — board <see cref="MemberOrder.Target"/> (a vehicle): the library
        /// <c>Embark</c>, or <c>LoadCasualty</c> for a soldier carrying somebody (he seats the man first); a unit member gets
        /// <c>SquadEmbark</c> (its soldiers board, not it).</summary>
        Embark = 6,
        /// <summary>⭐ <c>CE-2176</c> IF-2 (FM-2, Indirect Fire §4) — fire <see cref="MemberOrder.Rounds"/> rounds at
        /// <see cref="MemberOrder.Point"/> from mount <see cref="MemberOrder.Mount"/>, none before <see cref="MemberOrder.FireAt"/>
        /// (time on target): the library <c>FireAtPoint</c>. A unit member holds.</summary>
        FireAtPoint = 7,
        /// <summary>⭐ CE-1118 H-1 (Airborne Insertion §6.5 D-19) — nothing is sent: the member keeps what he is doing (a man waiting aboard
        /// for his turn at the rope or the door, a man coming down one).</summary>
        Stay = 8,
        /// <summary>⭐ <c>CE-2257</c> BC-1 (CB-53) — open <see cref="MemberOrder.Door"/>, breaching it when it is locked: the library
        /// <c>BreachDoor</c>. A unit member holds.</summary>
        OperateDoor = 9,
        /// <summary>⭐ <c>CE-13085</c> (Drone_War §14.6) — an aircraft member strikes <see cref="MemberOrder.Target"/>: the library <c>AirPlatformAttack</c>
        /// (a drone dives on it). A unit member holds.</summary>
        AirStrike = 10,
        /// <summary>⭐ <c>CE-13157</c> (Airborne §10.10) — fly the route <see cref="MemberOrder.RouteNid"/> (a jumper under canopy: the library <c>FollowRoute</c>, which his
        /// parachute flies, §10.9). A unit member holds.</summary>
        FollowRoute = 11,
    }

    /// <summary>⭐ <c>CE-2123</c> — one member's order, as a play computes it. The runner turns a hold into the library CombatPosture at
    /// the member's own position and a move into the library AdvanceTo.</summary>
    public struct MemberOrder
    {
        public MemberOrderKind Kind;
        public Vector3 Point;
        /// <summary>⭐ <c>CE-13157</c> — <see cref="MemberOrderKind.FollowRoute"/>: the route entity's network id.</summary>
        public int RouteNid;
        public float Speed;
        public float ArrivalRadius;
        /// <summary>The role written into <see cref="SquadCognitiveState.Roles"/> for the member.</summary>
        public byte RoleId;
        /// <summary>⭐ <c>CE-2157</c> (O-a) — 1 when <see cref="Point"/> came from a cover query (shown on the debug route).</summary>
        public byte Cover;
        /// <summary>⭐ <c>CE-2152</c> C-c — the entity the order is about: the contact to suppress, the man to carry.</summary>
        public Entity Target;
        /// <summary>⭐ <c>CE-2176</c> IF-2 — <see cref="MemberOrderKind.FireAtPoint"/>: rounds to fire (≥ 1).</summary>
        public int Rounds;
        /// <summary>⭐ <c>CE-2176</c> IF-2 — <see cref="MemberOrderKind.FireAtPoint"/>: sim time before which nothing leaves (0 = now).</summary>
        public SimInstant FireAt;
        /// <summary>⭐ <c>CE-2176</c> IF-2 — <see cref="MemberOrderKind.FireAtPoint"/>: the member's mount (own index, or 32 + k controlled).</summary>
        public byte Mount;
        /// <summary>⭐ <c>CE-2176</c> IF-2 — <see cref="MemberOrderKind.FireAtPoint"/>: the arc preference (0 Auto, 1 Low, 2 High).</summary>
        public byte Arc;
        /// <summary>⭐ <c>CE-7025</c> (IF-5) — <see cref="MemberOrderKind.FireAtPoint"/>: the round (0 the first / HE, 1 smoke).</summary>
        public byte Round;
        /// <summary>⭐ CE-1118 H-1 (§6.5 D-18) — <see cref="MemberOrderKind.Disembark"/>: how he leaves (step out, rope, door); a jump's
        /// landing point is <see cref="Point"/>.</summary>
        public Fdp.Toolkit.Motion.ExitKind Exit;
        /// <summary>⭐ H-1 — <see cref="MemberOrderKind.Disembark"/>: which rope or door.</summary>
        public byte AnchorIndex;
        /// <summary>⭐ <c>CE-13328</c> (MD-3) — <see cref="MemberOrderKind.CarryCasualty"/>: TREAT him for this long and stabilise him before
        /// the lift; 0 = no treatment. ⛔ Only a play that means it sets it — a drag out of fire must not kneel in the open.</summary>
        public float TreatSeconds;

        /// <summary>⭐ <c>CE-2173</c> slice 3c — <see cref="MemberOrderKind.CarryCasualty"/>: 1 ⇒ keep carrying him at the point.</summary>
        public byte Keep;
        /// <summary>⭐ <c>CE-2302</c> (DA-24, DA-31) — the man's arc of fire from the order's point; the runner sends it as his sector.
        /// Unset ⇒ a sector a Superior gave him is withdrawn. ⚠ Not <see cref="Arc"/> (FireAtPoint's low / high preference).</summary>
        public MemberArc Sector;
        /// <summary>⭐ <c>CE-2257</c> BC-1 — <see cref="MemberOrderKind.OperateDoor"/>: the door, by its terrain-object key.</summary>
        public Fdp.Toolkit.Terrain.TerrainObjectRef Door;
        /// <summary>⭐ <c>CE-2275</c> D-2a (PC-14) — <see cref="MemberOrderKind.Watch"/>: his post set (the post is <see cref="Point"/>); he takes
        /// cover only on it. Unset ⇒ anywhere.</summary>
        public MemberPost Post;
        /// <summary>⭐ <c>CE-13165</c> (Airborne §11.14) — an <see cref="MemberOrderKind.Embark"/>'s seat: Passenger (0), Driver, Gunner.</summary>
        public Fdp.Toolkit.Behavior.Components.SeatRole Seat;
        /// <summary>⭐ <c>CE-6605</c> (R-4437) — an <see cref="MemberOrderKind.AdvanceTo"/> kept to the works: no climb over an earthwork's edge.</summary>
        public byte KeepToWorks;
    }

    /// <summary>⭐ <c>CE-2275</c> D-2a (PC-14, DA-40) — a man's post set beyond the post itself: his alternate, how far round the post counts
    /// as on it, and whether it is a window. 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §8c D-2a.</summary>
    public struct MemberPost
    {
        public byte Set;
        public byte Window;
        public byte HasAlternate;
        public Vector3 Alternate;
        public float Radius;
        /// <summary>⭐ D-2b (DA-6) — 1 = a SET-BACK window post: he hides and rotates among set-back points, never at the sill.</summary>
        public byte SetBack;
        /// <summary>⭐ D-2g (DA-5, DA-22) — 1 = a ROOF post: he hides prone behind the parapet and comes up crouched to fire over it.</summary>
        public byte Roof;
        /// <summary>⭐ D-13 (CE-4666, the prone half) — 1 = a DISPERSAL spot: no cover in reach, so he lies PRONE on it and fights from
        /// there (doctrine: a man in the open goes prone, 5 m from the next).</summary>
        public byte Open;
        /// <summary>⭐ <c>CE-13040</c> (DA-107, VT-4) — 1 = a FIGHTING POSITION (a trench's bay, a foxhole): his move there may climb in.</summary>
        public byte Hole;
        /// <summary>⭐ D-2l (DA-78, R-2059) — 1 = a FRAME post: the post is a frame point of its window; he leans out from it toward
        /// <see cref="Opening"/>, crossing to the other frame point (<see cref="FrameA"/> / <see cref="FrameB"/>) when this side is used up.</summary>
        public byte Frame;
        public Vector3 FrameA, FrameB, Opening;
    }

    /// <summary>⭐ <c>CE-2302</c> (DA-24) — one man's arc, from his post: two compass bearings (0 = north, clockwise from left to right)
    /// and a range band (0 = no limit). 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §13a-1.</summary>
    public struct MemberArc
    {
        public byte Set;
        public float LeftBearing;
        public float RightBearing;
        public float MinRange;
        public float MaxRange;

        /// <summary>An arc of ±<paramref name="halfWidth"/> degrees around <paramref name="bearing"/>.</summary>
        public static MemberArc Around(float bearing, float halfWidth, float maxRange = 0f) => new()
        {
            Set = 1, LeftBearing = Norm(bearing - halfWidth), RightBearing = Norm(bearing + halfWidth), MaxRange = maxRange,
        };

        private static float Norm(float degrees) { degrees %= 360f; return degrees < 0f ? degrees + 360f : degrees; }
    }

    /// <summary>
    /// ⭐ <c>CE-2123</c> — the commander's working memory for any squad play (generalises the first runner's state, CE-3162): the phase
    /// whose orders went out, when, each member's point, and the play's threat and terrain answer.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct SquadPlayState
    {
        public byte Started;
        /// <summary>⭐ S2 — sim time the play went (its <see cref="PlayStart.Go"/>), for a play with a time limit.</summary>
        public SimInstant StartedAt;
        /// <summary>1 = send every member's order again this tick (a resume after a pause, a moved threat, a new answer).</summary>
        public byte Reissue;
        /// <summary>⭐ <c>CE-13030</c> — the sky-watch rota's epoch the orders were issued in (<see cref="SquadManeuverRunner.SkyWatchEpoch"/>).</summary>
        public ushort SkyWatchEpoch;
        public ushort IssuedPhase;
        public SimInstant IssuedAt;
        public SimInstant LastTickAt;
        /// <summary>The threat the play is about (a pooled contact's entity id; 0 = none).</summary>
        public long ThreatId;
        public Vector3 ThreatPoint;
        public Vector3 IssuedThreatPoint;
        /// <summary>The commander's own EQS sensor (a play that asks the terrain).</summary>
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        public byte HasAnswer;
        public Vector3 Answer;
        /// <summary>A value the play computes once per issue (e.g. the bound's step).</summary>
        public Vector3 Scratch;
        public fixed float TargetX[UnitRoster.Capacity];
        public fixed float TargetY[UnitRoster.Capacity];
        public fixed float TargetZ[UnitRoster.Capacity];
        /// <summary>⭐ <c>CE-2123</c> S2-G — the squad state this play LEFT at the end of its last tick (kind, phase, partition).
        /// When the squad no longer holds it, another drill ran on the squad meanwhile (this one was paused under a reaction):
        /// the runner restores it and re-sends every order.</summary>
        public ushort OwnKind, OwnPhase;
        public ElementPartition OwnElements;
        /// <summary>⭐ <c>CE-2123</c> S3 — the march's memory (the lead's trail, per-member progress); zero for every other play.</summary>
        public MarchMemory March;
        /// <summary>⭐ <c>CE-2157</c> (O-a) — a play sets 1 when its <c>PhaseComplete</c> is true because the phase ran out of time, not
        /// because its gate held: the trace records <see cref="SquadDrillTrace.EventTimeout"/>. The runner clears it each tick.</summary>
        public byte CompletedByTimeout;
        /// <summary>⭐ <c>CE-2158</c> F-a — what the "covering" gate reads: each member's rounds and when one last left
        /// (<see cref="SquadGates.Track"/>); zero for a play that does not use the gates.</summary>
        public FireGateMemory Gate;
        /// <summary>⭐ <c>CE-2372</c> (AQ105 B) — the leader's last command call (an <c>UtteranceKind</c>; said again only when it changes).</summary>
        public byte LastCall;
        /// <summary>⭐ <c>CE-2537</c> — the members this issue sent MOVING (bit per roster slot), those whose point was a cover pick, and those
        /// the runner has since told to HOLD on arrival (<see cref="SquadManeuverRunner.HoldTheArrived"/>).</summary>
        public ushort MovedMask, CoverMask, ArrivedHeld;
        /// <summary>⭐ <c>CE-13165</c> (Airborne §11.14) — the relay's memory when the play was passed down to the unit's squads (<see cref="SquadManeuverRunner.TickOrPassDown"/>); zero otherwise.</summary>
        public UnitRelayBehaviors.RelayState Relay;
    }

    /// <summary>
    /// ⭐ <c>CE-2123</c> S3 — the lead's breadcrumbs: a crumb every <see cref="CrumbMetres"/> it walks, the newest
    /// <see cref="Capacity"/> kept (80 m). Every point on it is a point the lead stood on — walkable by construction.
    /// 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §6.1.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct SquadTrail
    {
        public const int Capacity = 40;
        public const float CrumbMetres = 2f;

        public fixed float X[Capacity];
        public fixed float Y[Capacity];
        public fixed float Z[Capacity];
        /// <summary>Crumbs held (≤ <see cref="Capacity"/>).</summary>
        public byte Count;
        /// <summary>The newest crumb's index.</summary>
        public byte Head;

        public void Reset(Vector3 at)
        {
            Count = 1; Head = 0;
            X[0] = at.X; Y[0] = at.Y; Z[0] = at.Z;
        }

        /// <summary>The crumb <paramref name="age"/> steps older than the newest (0 = the newest).</summary>
        public Vector3 Crumb(int age)
        {
            int i = (Head - age + Capacity) % Capacity;
            return new Vector3(X[i], Y[i], Z[i]);
        }

        /// <summary>Drops a crumb when the lead has walked <see cref="CrumbMetres"/> from the newest; true when it did.</summary>
        public bool Record(Vector3 at)
        {
            if (Count == 0) { Reset(at); return false; }
            if (Flat(at - Crumb(0)) < CrumbMetres) return false;
            Head = (byte)((Head + 1) % Capacity);
            X[Head] = at.X; Y[Head] = at.Y; Z[Head] = at.Z;
            if (Count < Capacity) Count++;
            return true;
        }

        /// <summary>The point <paramref name="metres"/> behind <paramref name="lead"/> along the walked path (lead → newest crumb →
        /// older ones); false while the trail is shorter than that.</summary>
        public bool PointBehind(Vector3 lead, float metres, out Vector3 point)
        {
            point = lead;
            if (Count == 0) return false;
            var from = lead;
            float left = metres;
            for (int age = 0; age < Count; age++)
            {
                var to = Crumb(age);
                float seg = Flat(to - from);
                if (seg >= left && seg > 1e-4f) { point = Vector3.Lerp(from, to, left / seg); return true; }
                left -= seg;
                from = to;
            }
            return false;
        }

        /// <summary>The direction of travel over the lead's last <paramref name="lookback"/> metres (unit, flat); false before it has
        /// walked that far.</summary>
        public bool Heading(Vector3 lead, float lookback, out Vector2 forward)
        {
            forward = default;
            if (!PointBehind(lead, lookback, out var back)) return false;
            var d = new Vector2(lead.X - back.X, lead.Y - back.Y);
            if (d.LengthSquared() < 1e-4f) return false;
            forward = Vector2.Normalize(d);
            return true;
        }

        private static float Flat(Vector3 d) { d.Z = 0f; return d.Length(); }
    }

    /// <summary>⭐ <c>CE-2123</c> S3 — what <c>SquadMarchPlay</c> keeps between ticks (inside <see cref="SquadPlayState"/>, because a
    /// play is handed only that). Times are seconds since the play went.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct MarchMemory
    {
        public SquadTrail Trail;
        /// <summary>The lead's roster slot + 1 (0 = pick one).</summary>
        public byte LeadPlusOne;
        public byte LeadHalted;
        /// <summary>Roster slots that failed as lead (no progress) — skipped when the next lead is picked.</summary>
        public ushort FailedLeads;
        /// <summary>How far the current lead has walked (m) — it waits for stragglers only after <c>MaxLagMetres</c>.</summary>
        public float LeadWalked;
        /// <summary>The current lead's best distance to the objective, and when it last got 0.5 m closer.</summary>
        public float LeadBest;
        public SimDuration LeadProgressAt;
        /// <summary>1 = at the last tick every follower stood within 3 m of its slot.</summary>
        public byte AllAtSlots;
        /// <summary>⭐ <c>CE-5051</c> — leads in a row handed on without having walked at all (the objective has no way to it).</summary>
        public byte NoWayLeads;
        public SimDuration HaltSince;
        public SimDuration HaltsAllowedAt;
        /// <summary>When the lead arrived (−1 = not yet).</summary>
        public SimDuration LeadArrivedAt;
        /// <summary>When member i last got 0.5 m closer to its point.</summary>
        public fixed float ProgressAt[UnitRoster.Capacity];
        /// <summary>Member i's best distance to its current point.</summary>
        public fixed float Best[UnitRoster.Capacity];
        /// <summary>Member i walks on file (its breadcrumb) until then.</summary>
        public fixed float FileUntil[UnitRoster.Capacity];
        /// <summary>Re-orders sent from <c>Update</c> (a diagnostic: the path-request cost).</summary>
        public uint Reorders;
        /// <summary>⭐ <c>CE-13017</c> — roster slots (bit i) sent OUT of their fighting position over the lip when the march began; the lead is taken once none is still in one.</summary>
        public ushort OutMask;
        /// <summary>⭐ <c>CE-13017</c> — when the out orders were last re-sent (s since the march began).</summary>
        public float OutSentAt;
        /// <summary>⭐ <c>CE-6605</c> (R-4437) — the march out of a trench: 0 none · 1 asking whether the objective is in the works · 2 the lead probing a way
        /// there with no climb · 3 IN THE WORKS (everyone in file, kept to the works) · 4 over the top (CE-13017's send-out).</summary>
        public byte Works;
        /// <summary>⭐ CE-6605 — when the current <see cref="Works"/> stage began (s since the play started).</summary>
        public float WorksSince;
        /// <summary>⭐ CE-6605 — the works ask's sensor and the tick of its last answer (the march's own: <c>ws.Sensor</c> may be the route watch's).</summary>
        public FDP.Eqs.EqsSensorHandle WorksSensor;
        public uint WorksAnswerTick;
        /// <summary>⭐ CE-6605 — the bays at the objective the works ask answered (≤ 16, best first): where the followers end once the lead is there —
        /// they TAKE the far trench, not stand strung back in the tunnel on the lead's trail. 📐 tutorial T9 live: 3 of 9 past the tunnel's end.</summary>
        public fixed float BayX[16];
        public fixed float BayY[16];
        public fixed float BayZ[16];
        public byte BayCount;
    }

    /// <summary>⭐ <c>CE-2123</c> — what a play sees each tick.</summary>
    public readonly struct SquadPlayContext
    {
        public readonly EntityRepository World;
        public readonly Entity Commander;
        public readonly double Now;
        public readonly UnitRoster Roster;

        public SquadPlayContext(EntityRepository world, Entity commander, double now, in UnitRoster roster)
        {
            World = world; Commander = commander; Now = now; Roster = roster;
        }

        public ref SquadCognitiveState Squad => ref World.GetComponentRW<SquadCognitiveState>(Commander);

        /// <summary>Member <paramref name="i"/> when it is IN THE FIGHT (neither dead nor down) and has a body. ⭐ <c>CE-2152</c> C-c
        /// (R-2012 K6): a man who is down gets no order and holds no bound — ⛔ SUPERSEDED: "alive" (<c>CombatLife.IsAlive</c>).
        /// ⭐ <c>CE-2262</c> SL-0 (CB-16): a UNIT member (a squad under a platoon) is in the fight while enough of its men are
        /// (<see cref="Fdp.Toolkit.Squad.CombatEffective"/>) — its "body" is the centroid <c>SimTransform</c> its owner keeps.</summary>
        public bool Live(int i, out Entity member)
        {
            member = Roster.SubordinateEntities[i];
            return !member.IsNull && Fdp.Toolkit.Squad.CombatEffective.IsInTheFight(World, member) && World.HasComponent<SimTransform>(member)
                && !IncidentScene.IsServiceVehicle(World, member)   // ⭐ CE-13391 — the car that brought them is no member of a play
               ;
        }

        public Vector3 At(Entity member) => World.GetComponentRO<SimTransform>(member).Position;

        /// <summary>The mean position of the live members of <paramref name="element"/>.</summary>
        public Vector3 Centre(byte element, out bool any)
        {
            ref readonly var squad = ref World.GetComponentRO<SquadCognitiveState>(Commander);
            var sum = Vector3.Zero; int n = 0;
            for (int i = 0; i < Roster.Count; i++)
            {
                if (squad.Elements.MemberElements[i] != element || !Live(i, out var m)) continue;
                sum += At(m); n++;
            }
            any = n > 0;
            return n > 0 ? sum / n : Vector3.Zero;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2123</c> — ONE squad manoeuvre as configuration over the library: its phase table (<see cref="Shell"/>), how it
    /// partitions the roster, what each member is told per phase, when a phase is complete and when the whole play ends.
    /// 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §3.2.
    /// </summary>
    public interface ISquadPlay<TParams> where TParams : unmanaged
    {
        SquadHsmShell Shell { get; }
        ushort ManeuverKind { get; }
        ushort StartPhase { get; }
        ushort AbortPhase { get; }
        byte ElementCount { get; }

        /// <summary>First tick(s): fill the partition inputs and Go, Wait for a precondition, or Fail.</summary>
        PlayStart Start(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition);
        /// <summary>Every tick, before anything is decided (track the threat, own a sensor, set <see cref="SquadPlayState.Reissue"/>).</summary>
        void Update(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx);
        /// <summary>Running, or how the play ended.</summary>
        NodeStatus Outcome(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx);
        /// <summary>The current phase's orders are done ⇒ the event the library shell advances on.</summary>
        bool PhaseComplete(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt);
        /// <summary>Once per issue, before the orders (compute what all members share).</summary>
        void BeginIssue(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx);
        MemberOrder OrderFor(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at);
        /// <summary>The play is left (ended, aborted, deactivated): release what it owns.</summary>
        void Release(ref SquadPlayState ws, EntityRepository world);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2123</c> (S1) — runs ANY squad play on the commander. Nothing here decides a phase — the library shell does, with the
    /// play's own table; the runner TRANSLATES a phase into one CombatPosture order per member (Superior) and FEEDS the shell what the
    /// play detects. It re-sends every order after a pause (a resumed task keeps its state but sends nothing again — S1-G).
    /// 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §3.
    /// </summary>
    public static class SquadManeuverRunner
    {
        /// <summary>A mover this close to its point has arrived (m).</summary>
        public const float MoverArrivalMetres = 3f;

        /// <summary>A gap this long between two ticks means the task was paused and resumed (s).</summary>
        public const double ResumeGapSeconds = 0.5;

        /// <summary>
        /// ⭐⭐ <c>CE-13165</c> (📄 docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.14) — <see cref="Tick{TPlay, TParams}"/> for a squad play that may be given to a
        /// unit ABOVE squads (a platoon HQ carrying the plan, §11.8 R-1): when every live member of <paramref name="self"/> is itself a unit, the play is passed down —
        /// <paramref name="behaviour"/>, by name, with the same params, to each of them (<see cref="UnitRelayBehaviors.RelayPlay"/>, the one relay) — and done when none still
        /// runs it. ⛔ Opt-in per play: platoon plays use the runner with squads as members on purpose.
        /// </summary>
        public static NodeStatus TickOrPassDown<TPlay, TParams>(string behaviour, ref TParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            where TPlay : struct, ISquadPlay<TParams>
            where TParams : unmanaged
            => OverUnits(world, self) ? UnitRelayBehaviors.RelayPlay(behaviour, ref ws.Relay, self, world) : Tick<TPlay, TParams>(ref p, ref ws, self, world);

        /// <summary>True when <paramref name="self"/> has a live member and every live one is a unit (a platoon HQ over its squads).</summary>
        public static bool OverUnits(EntityRepository world, Entity self)
        {
            if (!world.HasComponent<UnitRoster>(self)) return false;
            var roster = world.GetComponentRO<UnitRoster>(self);
            bool any = false;
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (m.IsNull || !world.IsAlive(m)) continue;
                if (!IsUnit(world, m)) return false;
                any = true;
            }
            return any;
        }

        public static NodeStatus Tick<TPlay, TParams>(ref TParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            where TPlay : struct, ISquadPlay<TParams>
            where TParams : unmanaged
        {
            var play = default(TPlay);
            if (!world.HasComponent<UnitRoster>(self) || !world.HasComponent<SquadCognitiveState>(self)) return NodeStatus.Failure;
            var roster = world.GetComponentRO<UnitRoster>(self);
            if (roster.Count == 0) return NodeStatus.Failure;
            double now = Now(world);
            var ctx = new SquadPlayContext(world, self, now, in roster);

            if (ws.Started == 0)
            {
                Span<MemberPartitionInput> inputs = stackalloc MemberPartitionInput[roster.Count];
                var start = play.Start(ref p, ref ws, in ctx, inputs);
                if (start == PlayStart.Fail) return NodeStatus.Failure;
                if (start == PlayStart.Wait) { ws.LastTickAt = (SimInstant)now; return NodeStatus.Running; }
                ref var squad0 = ref ctx.Squad;
                ElementPartitionPrimitive.Partition(ref squad0, inputs, play.ElementCount, 0f, out _);
                squad0.ManeuverKind = play.ManeuverKind;
                squad0.PhaseId = play.StartPhase;
                ws.Started = 1;
                ws.StartedAt = (SimInstant)now;
                ws.IssuedPhase = ushort.MaxValue;
                SquadDrillTrace.Started(world, self, play.ManeuverKind, play.StartPhase, now);   // ⭐ CE-2157 (O-a)
            }
            else
            {
                if (now - ws.LastTickAt > ResumeGapSeconds) ws.Reissue = 1;   // ⭐ S1-G — back from a pause
                if (!StillOurs(in ws, in ctx.Squad))                            // ⭐ S2-G — another drill used the squad
                {
                    Retake(ref ws, ref ctx.Squad);
                    SquadDrillTrace.PhaseChanged(world, self, ws.OwnKind, ws.OwnPhase, SquadDrillTrace.EventRetake, now);
                }
            }
            ws.LastTickAt = (SimInstant)now;
            ws.CompletedByTimeout = 0;

            if (ctx.Squad.PhaseId == play.AbortPhase) return End<TPlay, TParams>(ref play, ref ws, world, self, now, NodeStatus.Failure);
            if (Spent(world, self, play.ManeuverKind, in roster)) return End<TPlay, TParams>(ref play, ref ws, world, self, now, NodeStatus.Failure);   // ⭐ CE-3464
            play.Update(ref p, ref ws, in ctx);
            var outcome = play.Outcome(ref p, ref ws, in ctx);
            if (outcome != NodeStatus.Running) return End<TPlay, TParams>(ref play, ref ws, world, self, now, outcome);

            // ⭐ CE-2125 (§7.2 L2) — the leader fell: the commander is SILENT (no new orders, no phase change); members keep their
            //   orders and their own SOP. When it ends, every order goes out again.
            if (SquadLeadership.Silent(world, self, now)) { ws.Reissue = 1; Remember(ref ws, in ctx.Squad); return NodeStatus.Running; }

            if (ws.IssuedPhase == ctx.Squad.PhaseId && play.PhaseComplete(ref p, ref ws, in ctx, out var evt))
            {
                Span<PhaseEvent> events = stackalloc PhaseEvent[1];
                events[0] = new PhaseEvent(evt);
                ushort before = ctx.Squad.PhaseId;
                play.Shell.Tick(ref ctx.Squad, events, (uint)world.GetSingleton<GlobalTime>().FrameNumber);
                if (ctx.Squad.PhaseId != before)   // ⭐ CE-2157 (O-a) — the phase change and what caused it
                    SquadDrillTrace.PhaseChanged(world, self, play.ManeuverKind, ctx.Squad.PhaseId,
                        ws.CompletedByTimeout != 0 ? SquadDrillTrace.EventTimeout : (byte)evt, now);
                if (ctx.Squad.PhaseId == play.AbortPhase) return End<TPlay, TParams>(ref play, ref ws, world, self, now, NodeStatus.Failure);
                outcome = play.Outcome(ref p, ref ws, in ctx);
                if (outcome != NodeStatus.Running) return End<TPlay, TParams>(ref play, ref ws, world, self, now, outcome);
            }
            if (SkyWatchEpoch(now) != ws.SkyWatchEpoch) ws.Reissue = 1;   // ⭐ CE-13030 — the watch is handed over: the two orders that change go out
            if (ctx.Squad.PhaseId != ws.IssuedPhase || ws.Reissue != 0) Issue<TPlay, TParams>(ref p, ref ws, in ctx);
            HoldTheArrived(ref ws, in ctx);   // ⭐ CE-2537
            Remember(ref ws, in ctx.Squad);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2537</c> (user `2026-12-12`: "promenading in the middle of the street exposed to enemy fire … I would expect them to seek
        /// cover … and shoot from those") — a member SENT MOVING whose move has ended (arrived, or failed — his navigation no longer
        /// <c>InProgress</c>, at least <see cref="SquadGates.MoverSettleSeconds"/> after the order) is told to HOLD at the point he was sent to,
        /// as a post of <see cref="SquadGates.SetMetres"/> (so the phase's "set" still reads him there): from cover he fights there, on an open
        /// point he lies down there (D-13). Once per issue. ⛔ Was: his <c>AdvanceTo</c> ended on arrival and he had NO task until the phase
        /// changed. Only a THREATENED man (his contact, fire, or his squad in contact): out of contact he waits as before. 📐 uf-car-shootout (break contact): Rifleman 4 arrived at 65.4 s and had no task for 25 s, five enemies in memory, and
        /// walked the street. No allocation; reads a member's <c>NavigationStatus</c> (a declared brain-phase read, CE-2439).
        /// </summary>
        internal static unsafe void HoldTheArrived(ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (ws.MovedMask == 0 || ctx.Now - ws.IssuedAt < SquadGates.MoverSettleSeconds) return;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
            {
                ushort bit = (ushort)(1 << i);
                if ((ws.MovedMask & bit) == 0 || (ws.ArrivedHeld & bit) != 0 || !ctx.Live(i, out var m) || IsUnit(ctx.World, m)) continue;
                if (!TacticalGait.Threatened(ctx.World, m)) continue;   // out of contact a man who arrived early just waits (a march, a pre-contact bound)
                if (!ctx.World.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(m)) continue;
                if (ctx.World.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(m).Result == Fdp.Toolkit.Navigation.NavigationResult.InProgress) continue;
                var point = new Vector3(ws.TargetX[i], ws.TargetY[i], ws.TargetZ[i]);
                var at = ctx.At(m);
                float dx = at.X - point.X, dy = at.Y - point.Y;
                if (dx * dx + dy * dy > SquadGates.SetMetres * SquadGates.SetMetres) point = at;   // stopped short (blocked, unreachable): where he is
                Hold(ctx.World, ctx.Commander, m, point, 3f, new MemberPost { Set = 1, Radius = SquadGates.SetMetres, Open = (ws.CoverMask & bit) != 0 ? (byte)0 : (byte)1 });
                ws.ArrivedHeld |= bit;
            }
        }

        /// <summary>The play is left: it releases what it owns, the trace records the end.</summary>
        private static NodeStatus End<TPlay, TParams>(ref TPlay play, ref SquadPlayState ws, EntityRepository world, Entity self, double now, NodeStatus status)
            where TPlay : struct, ISquadPlay<TParams>
            where TParams : unmanaged
        {
            play.Release(ref ws, world);
            SquadDrillTrace.Ended(world, self, now);
            return status;
        }

        /// <summary>⭐ <c>CE-2302</c> (DA-24, DA-31) — the member's sector from his order: the arc from <paramref name="at"/> (origin
        /// Superior — the gate keeps an Operator's), or, with none, the withdraw of one a Superior set (DA-32: a man's Superior-set
        /// sector is his current play's; the commander's run ending withdraws it with his order — <c>SubordinateOrders.Release</c>).</summary>
        internal static void Sector(EntityRepository world, Entity member, in MemberArc arc, Vector3 at)
        {
            if (!world.Bus.IsRegistered<SetEngagementAreaEvent>()) return;
            if (arc.Set == 0) { EngagementAreas.WithdrawSuperior(world, member); return; }
            world.Bus.Publish(new SetEngagementAreaEvent
            {
                Entity = member, Origin = BehaviorOrigin.Superior, ArcSet = 1, ArcOrigin = at,
                LeftBearing = arc.LeftBearing, RightBearing = arc.RightBearing, MinRange = arc.MinRange, MaxRange = arc.MaxRange,
            });
        }


        /// <summary>⭐ S2-G — does the squad still hold what this play left there?</summary>
        private static unsafe bool StillOurs(in SquadPlayState ws, in SquadCognitiveState squad)
        {
            if (squad.ManeuverKind != ws.OwnKind || squad.PhaseId != ws.OwnPhase) return false;
            var mine = ws.OwnElements;
            var now  = squad.Elements;
            return new ReadOnlySpan<byte>(&mine, sizeof(ElementPartition)).SequenceEqual(new ReadOnlySpan<byte>(&now, sizeof(ElementPartition)));
        }

        /// <summary>⭐ S2-G — put this play's kind, phase and partition back and re-send every order.</summary>
        private static void Retake(ref SquadPlayState ws, ref SquadCognitiveState squad)
        {
            squad.ManeuverKind = ws.OwnKind;
            squad.PhaseId = ws.OwnPhase;
            squad.Elements = ws.OwnElements;
            ws.Reissue = 1;
        }

        private static void Remember(ref SquadPlayState ws, in SquadCognitiveState squad)
        {
            ws.OwnKind = squad.ManeuverKind;
            ws.OwnPhase = squad.PhaseId;
            ws.OwnElements = squad.Elements;
        }

        /// <summary>⭐ <c>CE-13030</c> (D-16) — the watch is handed over every this many seconds.</summary>
        public const double SkyWatchRotateSeconds = 600.0;

        /// <summary>⭐ <c>CE-13030</c> — which watch it is (the rota's epoch, wraps).</summary>
        public static ushort SkyWatchEpoch(double now) => unchecked((ushort)(long)(Math.Max(now, 0.0) / SkyWatchRotateSeconds));

        /// <summary>
        /// ⭐⭐ <c>CE-13030</c> (D-16; Drone_War §6.2a) — is roster member <paramref name="member"/> his FIRETEAM's sky watcher this watch? One man per
        /// fireteam (its live members in roster order, the team's wingman first), the next one every <see cref="SkyWatchRotateSeconds"/>. A man with no
        /// fireteam (the squad leader, a squad with no teams) watches only when NOBODY in the squad has a fireteam — ⛔ never the leader beside two
        /// teams (alone in "no team", he would watch for good). 0 B.
        /// </summary>
        public static bool IsSkyWatcher(in SquadPlayContext ctx, int member)
        {
            if (!ctx.Live(member, out var self)) return false;
            var team = TeamOf(ctx.World, self);
            int count = 0, mine = -1, start = -1;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) continue;
                var theirs = TeamOf(ctx.World, m);
                if (team == default && theirs != default) return false;   // the squad has fireteams: they watch, not the man outside them
                if (theirs != team) continue;
                if (i == member) mine = count;
                if (start < 0 && SquadRoles.Of(ctx.World, in ctx.Roster, i) == TacticalDesignation.Wingman) start = count;   // the team's wingman watches first
                count++;
            }
            if (count == 0 || mine < 0) return false;
            if (start < 0) start = 0;
            return (start + SkyWatchEpoch(ctx.Now)) % count == mine;
        }

        private static Fdp.Core.CommandHierarchy.FireTeam TeamOf(EntityRepository world, Entity m)
            => world.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>() && world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(m)
                ? world.GetComponentRO<Fdp.Core.CommandHierarchy.UnitSubordinate>(m).FireTeam : default;

        /// <summary>One order per live member for the current phase.</summary>
        private static unsafe void Issue<TPlay, TParams>(ref TParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
            where TPlay : struct, ISquadPlay<TParams>
            where TParams : unmanaged
        {
            var play = default(TPlay);
            play.BeginIssue(ref p, ref ws, in ctx);
            ws.MovedMask = ws.CoverMask = ws.ArrivedHeld = 0;   // ⭐ CE-2537
            ws.SkyWatchEpoch = SkyWatchEpoch(ctx.Now);   // ⭐ CE-13030
            ref var squad = ref ctx.Squad;
            var traced = new SquadDrillTrace.Order[ctx.Roster.Count];   // ⭐ CE-2157 (O-a) — once per issue, not per frame
            Span<byte> kinds = stackalloc byte[ctx.Roster.Count];   // ⭐ CE-2372 — what each man was told, for the calls
            kinds.Fill(byte.MaxValue);
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) { traced[i] = new SquadDrillTrace.Order(ctx.Roster.SubordinateEntities[i], 255, default, false, ctx.Now); continue; }
                var at = ctx.At(m);
                var order = play.OrderFor(ref p, ref ws, in ctx, i, squad.Elements.MemberElements[i], at);
                kinds[i] = (byte)order.Kind;
                squad.Roles[i].RoleId = order.RoleId;
                var point = order.Kind is MemberOrderKind.Hold or MemberOrderKind.Disembark or MemberOrderKind.Suppress or MemberOrderKind.Embark or MemberOrderKind.Stay or MemberOrderKind.FollowRoute ? at : order.Point;
                ws.TargetX[i] = point.X; ws.TargetY[i] = point.Y; ws.TargetZ[i] = point.Z;
                traced[i] = new SquadDrillTrace.Order(m, (byte)order.Kind, point, order.Cover != 0, ctx.Now, order.Target);
                if (order.Kind == MemberOrderKind.Stay) continue;   // ⭐ CE-1118 H-1 (D-19) — he keeps what he is doing
                Sector(ctx.World, m, in order.Sector, point);         // ⭐ CE-2302 — his arc, or withdraw a Superior's
                if (order.Kind is MemberOrderKind.Hold or MemberOrderKind.Watch) Hold(ctx.World, ctx.Commander, m, point, order.Speed, in order.Post, here: order.Kind == MemberOrderKind.Hold,
                                                                                          skyWatch: IsSkyWatcher(in ctx, i));
                else if (order.Kind == MemberOrderKind.Disembark) Dismount(ctx.World, ctx.Commander, m, in order);
                else if (order.Kind == MemberOrderKind.Embark) Board(ctx.World, ctx.Commander, m, order.Target, order.Speed, order.Seat);
                else if (order.Kind == MemberOrderKind.Suppress) Suppress(ctx.World, ctx.Commander, m, order.Target, order.Point, at, order.Speed);
                else if (order.Kind == MemberOrderKind.CarryCasualty) Carry(ctx.World, ctx.Commander, m, order.Target, order.Point, at, order.Speed, order.Keep != 0, order.TreatSeconds);   /* ⭐ CE-13328 (MD-3) */
                else if (order.Kind == MemberOrderKind.FireAtPoint) Fire(ctx.World, ctx.Commander, m, in order, at);
                else if (order.Kind == MemberOrderKind.OperateDoor) OperateDoor(ctx.World, ctx.Commander, m, order.Door, order.Speed, at);
                else if (order.Kind == MemberOrderKind.AirStrike) AirStrike(ctx.World, ctx.Commander, m, order.Target, at);
                else if (order.Kind == MemberOrderKind.FollowRoute) FollowRoute(ctx.World, ctx.Commander, m, order.RouteNid, at);
                else
                {
                    Move(ctx.World, ctx.Commander, m, point, order.Speed, order.ArrivalRadius, order.KeepToWorks);
                    if (i < 16) { ws.MovedMask |= (ushort)(1 << i); if (order.Cover != 0) ws.CoverMask |= (ushort)(1 << i); }   // ⭐ CE-2537
                }
            }
            ws.IssuedPhase = squad.PhaseId;
            ws.IssuedAt = (SimInstant)ctx.Now;
            ws.IssuedThreatPoint = ws.ThreatPoint;
            ws.Reissue = 0;
            SquadDrillTrace.Issued(ctx.World, ctx.Commander, traced);
            Callouts.OnIssue(in ctx, kinds, play.ManeuverKind, ref ws.LastCall);   // ⭐ CE-2372 (AQ105 B)
        }

        /// <summary>HOLD: the library CombatPosture at the member's own position — with the enemy in sight it suppresses (or lies prone)
        /// and stays (measured, §2). From the commander; the intent id IS the behaviour (no mapper). ⭐ <c>CE-2141</c> (A4): a member
        /// that is itself a UNIT gets the order <c>Order.Hold</c> and decides for itself how to hold.</summary>
        /// <summary>⭐ <c>CE-13015</c> — the arrival radius (m) of a move into a dug fighting position: inside its occupant radius.</summary>
        public const float HoleArrivalMetres = 0.5f;

        public static void Hold(EntityRepository world, Entity commander, Entity member, Vector3 at, float speed, in MemberPost post = default, bool here = true,
                                bool skyWatch = false)
        {
            if (IsUnit(world, member)) { Order(world, commander, member, nameof(OrderKind.Hold), "{}"); return; }
            Keep(world, commander, member, BehaviorNames.CombatPosture, JsonSerializer.Serialize(new CombatPostureParamsJsonDto
            {
                // ⭐ CE-2549 (R-2161) — Here: the point is his own spot (a WATCH sends him somewhere: here = false)
                // ⭐ CE-13015 — into a dug fighting position he arrives INSIDE its occupant radius (FightingPositions.OccupantRadius 0.8 m), or he
                //   stands in the trench beside his bay without holding it (📐 front-trench-occupy: the Leader 0.9 m, a rifleman 1.2 m from theirs)
                Advance = new CombatPostureAdvanceJsonDto { Objective = at, Speed = speed, ArrivalRadius = post.Hole != 0 ? HoleArrivalMetres : 1f, Here = here },
                Stay = true,   // ⭐ CE-2297 slice 2a (R-2055) — he holds there until the squad's next order, eyes and fight with him
                SkyWatch = skyWatch,   // ⭐ CE-13030 (D-16) — his fireteam's sky watcher
                Post = post.Set == 0 ? default : new CombatPosturePostJsonDto   // ⭐ CE-2275 D-2a (PC-14) — he fights from his post
                {
                    Point = at, Alternate = post.Alternate, HasAlternate = post.HasAlternate != 0, Radius = post.Radius, Window = post.Window != 0,
                    SetBack = post.SetBack != 0, Roof = post.Roof != 0, Open = post.Open != 0, Hole = post.Hole != 0,   // ⭐ D-13 · CE-13040
                    Frame = post.Frame != 0, FrameA = post.FrameA, FrameB = post.FrameB, Opening = post.Opening,   // ⭐ D-2l
                },
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2257</c> BC-1 (CB-53) — OPEN A DOOR: the library <c>BreachDoor</c> (walk to it, open it, breach it when locked); a
        /// unit member holds where it is.</summary>
        public static void OperateDoor(EntityRepository world, Entity commander, Entity member, Fdp.Toolkit.Terrain.TerrainObjectRef door, float speed, Vector3 at)
        {
            if (IsUnit(world, member)) { Hold(world, commander, member, at, speed); return; }
            Keep(world, commander, member, BehaviorNames.BreachDoor, JsonSerializer.Serialize(new BreachDoorParamsJsonDto { Door = door, Speed = speed },
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>MOVE: the library AdvanceTo — there, firing on the way, whatever the posture decision would say. ⭐ <c>CE-2141</c>
        /// (A4): a member that is a UNIT gets <c>Order.Move</c> to the same point (geodetic) and moves itself.</summary>
        public static void Move(EntityRepository world, Entity commander, Entity member, Vector3 point, float speed, float arrival) => Move(world, commander, member, point, speed, arrival, 0);

        /// <summary>⭐ <c>CE-6605</c> (R-4437) — the same, <paramref name="keepToWorks"/> = 1 keeping a man on foot to the works (no climb out).</summary>
        public static void Move(EntityRepository world, Entity commander, Entity member, Vector3 point, float speed, float arrival, byte keepToWorks)
        {
            if (IsUnit(world, member))
            {
                Order(world, commander, member, nameof(OrderKind.Move), JsonSerializer.Serialize(new MoveOrder
                {
                    Location = point, Speed = speed, ArrivalRadius = arrival,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
                return;
            }
            // ⭐ CE-13085 — an AIRCRAFT member (a strike group's drone) flies there: the aircraft's own move, never the infantry AdvanceTo
            if (Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, member))
            {
                Keep(world, commander, member, BehaviorNames.AirPlatformMove, JsonSerializer.Serialize(new MoveOrder
                {
                    Location = point, Speed = speed, ArrivalRadius = arrival,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
                return;
            }
            Keep(world, commander, member, BehaviorNames.AdvanceTo, JsonSerializer.Serialize(new AdvanceToParamsJsonDto
            {
                Objective = point, Speed = speed, ArrivalRadius = arrival, KeepToWorks = keepToWorks,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2304</c> — a HOLD or a MOVE: sent unless the member already runs exactly this order from this run (a re-issue
        /// re-sends every member's order, and an unchanged one would only stop him and start him again). ⛔ Not for the orders a play
        /// re-sends ON PURPOSE to nudge a man still running one (the airborne exit, a battery's next salvo) — those keep <see cref="Publish"/>.</summary>
        private static void Keep(EntityRepository world, Entity commander, Entity member, string behaviour, string json)
        {
            if (CommandOrders.StillRunning(world, commander, member, behaviour, json)) return;
            Publish(world, commander, member, behaviour, json);
        }

        /// <summary>⭐ <c>CE-2152</c> C-c (R-b) — SUPPRESS: the library <c>Suppress</c> on <paramref name="target"/>, last reported at
        /// <paramref name="reported"/>; a member that is a UNIT holds (it has no suppress order).</summary>
        public static void Suppress(EntityRepository world, Entity commander, Entity member, Entity target, Vector3 reported, Vector3 at, float speed)
        {
            if (IsUnit(world, member)) { Hold(world, commander, member, at, speed); return; }
            // ⭐ CE-2282 DA-27 — the squad's sector (its commander's Allow, DA-24's squad level): a contact outside it is not suppressed;
            //   the member holds instead (TopContact is unchanged: the play still hides and moves from it)
            if (!Fdp.Toolkit.Behavior.Components.EngagementAreas.AllowsUnit(world, commander, reported)) { Hold(world, commander, member, at, speed); return; }
            // ⭐ CE-4877 ③ — Keep, not Publish: an UNCHANGED suppress (same target, same reported spot) is not re-sent on every re-issue (📐 uf-car-shootout:
            //   the same Suppress to every man every ~5 s, heard on the IG radio); a moved target or spot still differs and goes out
            Keep(world, commander, member, BehaviorNames.Suppress, JsonSerializer.Serialize(new SuppressParamsJsonDto
            {
                Target = Fdp.Toolkit.Replication.EntityRef.Of(world, target), X = reported.X, Y = reported.Y, Z = reported.Z,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2152</c> C-c (R-c) — CARRY: the library <c>CarryCasualty</c> — go for <paramref name="casualty"/>, drag him to
        /// <paramref name="to"/>; a member that is a UNIT holds.</summary>
        /// <param name="treatSeconds">⭐ <c>CE-13328</c> (MD-3) — the carrier TREATS him for this long and stabilises him before the lift;
        /// 0 = no treatment, which is every caller but the squad medic (⛔ a drag out of fire must not kneel in the open).</param>
        public static void Carry(EntityRepository world, Entity commander, Entity member, Entity casualty, Vector3 to, Vector3 at, float speed,
                                 bool keep = false, float treatSeconds = 0f)
        {
            if (IsUnit(world, member)) { Hold(world, commander, member, at, speed); return; }
            Publish(world, commander, member, BehaviorNames.CarryCasualty, JsonSerializer.Serialize(new CarryCasualtyParamsJsonDto
            {
                Casualty = Fdp.Toolkit.Replication.EntityRef.Of(world, casualty), X = to.X, Y = to.Y, Speed = speed, Keep = keep,
                TreatSeconds = treatSeconds,   // ⭐ CE-13328 (MD-3)
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-13085</c> (DW-20) — AIR STRIKE: the library <c>AirPlatformAttack</c> on <paramref name="target"/> (a drone dives on it, the
        /// ONE drone attack); a member that is a UNIT holds.</summary>
        /// <summary>⭐ <c>CE-13157</c> — FOLLOW ROUTE: the library <c>FollowRoute</c> on the route <paramref name="routeNid"/> (sent unless he already runs it); a unit holds.</summary>
        public static void FollowRoute(EntityRepository world, Entity commander, Entity member, int routeNid, Vector3 at)
        {
            if (IsUnit(world, member) || routeNid == 0) { Hold(world, commander, member, at, 0f); return; }
            Keep(world, commander, member, BehaviorNames.FollowRoute,
                 "{\"routeEntityId\":" + routeNid.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}");
        }

        public static void AirStrike(EntityRepository world, Entity commander, Entity member, Entity target, Vector3 at)
        {
            if (IsUnit(world, member) || target.IsNull) { Hold(world, commander, member, at, 0f); return; }
            // Keep: a drone already diving on it is never re-sent (a re-send would restart its dive)
            Keep(world, commander, member, BehaviorNames.AirPlatformAttack, JsonSerializer.Serialize(new Hrot.AI.Behaviors.Orders.AttackOrder
            {
                Target = new Fdp.Toolkit.Replication.EntityLink(Fdp.Toolkit.Replication.EntityRef.Of(world, target)),
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2176</c> IF-2 (FM-2) — FIRE AT A POINT: the library <c>FireAtPoint</c> with the order's rounds, mount, arc and
        /// fire time (a battery's gun); a member that is a UNIT holds (a battery of batteries is not built).</summary>
        public static void Fire(EntityRepository world, Entity commander, Entity member, in MemberOrder order, Vector3 at)
        {
            if (IsUnit(world, member)) { Hold(world, commander, member, at, 0f); return; }
            Publish(world, commander, member, BehaviorNames.FireAtPoint, JsonSerializer.Serialize(new FireAtPointParamsJsonDto
            {
                X = order.Point.X, Y = order.Point.Y, Z = order.Point.Z, Mount = order.Mount, Rounds = Math.Max(order.Rounds, 1),
                FireAt = order.FireAt, Arc = order.Arc, Round = order.Round,   // ⭐ CE-7025
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-1056</c> I-2d — DISMOUNT: a soldier gets the library <c>Disembark</c>; a member that is a UNIT gets the squad
        /// <c>SquadDismount</c> (a unit never boards — its soldiers do, R-272). From the commander, released when its run ends.</summary>
        /// <remarks>⭐ CE-1118 H-1 (Airborne Insertion §6.5 D-18) — a soldier's exit rides the order: the rope or door
        /// (<see cref="MemberOrder.Exit"/>, <see cref="MemberOrder.AnchorIndex"/>) and a jump's landing point (<see cref="MemberOrder.Point"/>).</remarks>
        public static void Dismount(EntityRepository world, Entity commander, Entity member, in MemberOrder order = default)
        {
            if (IsUnit(world, member) || order.Exit == Fdp.Toolkit.Motion.ExitKind.StepOut)
            {
                Publish(world, commander, member, IsUnit(world, member) ? BehaviorNames.SquadDismount : BehaviorNames.Disembark, "{}");
                return;
            }
            Publish(world, commander, member, BehaviorNames.Disembark, JsonSerializer.Serialize(new DisembarkParamsJsonDto
            {
                Exit = order.Exit, AnchorIndex = order.AnchorIndex,
                Landing = order.Exit == Fdp.Toolkit.Motion.ExitKind.JumpOut ? order.Point : Vector3.Zero,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2173</c> slice 3 (B10) — BOARD <paramref name="vehicle"/>: a soldier gets the library <c>Embark</c>, or
        /// <c>LoadCasualty</c> while he carries somebody (he seats the man, then boards — never boards carrying him, which would nest the
        /// man inside him); a member that is a UNIT gets the squad <c>SquadEmbark</c>.</summary>
        public static void Board(EntityRepository world, Entity commander, Entity member, Entity vehicle, float speed,
                                 Fdp.Toolkit.Behavior.Components.SeatRole seat = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger)
        {
            var target = Fdp.Toolkit.Replication.EntityRef.Of(world, vehicle);
            if (IsUnit(world, member))
            {
                Publish(world, commander, member, BehaviorNames.SquadEmbark, JsonSerializer.Serialize(new SquadEmbarkParamsJsonDto
                {
                    Vehicle = target, Speed = speed,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
                return;
            }
            if (!Fdp.Toolkit.Behavior.Embarkation.LoadOf(world, member).IsNull)
            {
                Publish(world, commander, member, BehaviorNames.LoadCasualty, JsonSerializer.Serialize(new LoadCasualtyParamsJsonDto
                {
                    Vehicle = target, Speed = speed,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
                return;
            }
            Publish(world, commander, member, BehaviorNames.Embark, JsonSerializer.Serialize(new EmbarkParamsJsonDto
            {
                Vehicle = target, Speed = speed, Role = seat,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed));
        }

        /// <summary>⭐ <c>CE-2141</c> (A4) — a member that is itself a unit (a platoon's squad): it receives ORDERS, not behaviours.</summary>
        public static bool IsUnit(EntityRepository world, Entity member) => Fdp.Toolkit.Squad.CombatEffective.IsUnit(world, member);   // ⭐ C2 CC-8 — the one copy

        /// <summary>The order the COMMANDER's run gives a member: recorded on the commander (released when that run ends —
        /// <see cref="SubordinateOrders"/>, A5), then published at Superior.</summary>
        private static void Publish(EntityRepository world, Entity commander, Entity member, string behaviour, string json)
            => CommandOrders.Assign(world, commander, member, behaviour, json);   // ⭐ CE-2292 — the one helper the command nodes share

        /// <summary>⭐ <c>CE-2141</c> — an ORDER to a unit member (<c>Order.&lt;name&gt;</c>, resolved by the member itself — D3). Its
        /// release is an unnamed clear: the commander cannot know which behaviour it resolved to.</summary>
        private static void Order(EntityRepository world, Entity commander, Entity member, string orderName, string json)
            => CommandOrders.Order(world, commander, member, orderName, json);   // ⭐ CE-2292 — a re-send: the picture keeps its progress

        /// <summary>Every live member of <paramref name="element"/> is within <see cref="MoverArrivalMetres"/> of its point.</summary>
        public static unsafe bool ElementArrived(in SquadPlayState ws, in SquadPlayContext ctx, byte element)
        {
            ref readonly var squad = ref ctx.World.GetComponentRO<SquadCognitiveState>(ctx.Commander);
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (squad.Elements.MemberElements[i] != element || !ctx.Live(i, out var m)) continue;
                var at = ctx.At(m);
                float dx = at.X - ws.TargetX[i], dy = at.Y - ws.TargetY[i];
                if (dx * dx + dy * dy > MoverArrivalMetres * MoverArrivalMetres) return false;
            }
            return true;
        }

        /// <summary>⭐ <c>CE-4605</c> — the ONE two-element split of a squad by rank: the LIVE men (in the fight) in roster order, the first
        /// half (at least one) to element 0, the rest to element 1; a dead or down slot scores like element 0 and is never counted. A lone
        /// live man goes to <paramref name="soloElement"/>. ⛔ SUPERSEDED: the slot-index split (<c>ComputePartitionInputs</c> over the
        /// roster COUNT) — with the dead in the wrong slots a whole element ended up empty. No allocation: two index loops.</summary>
        public static void SplitLiveByRank(in SquadPlayContext ctx, Span<MemberPartitionInput> partition, byte soloElement = 0)
        {
            int live = 0;
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Live(i, out _)) live++;
            int half = Math.Max(1, live / 2);
            int rank = 0;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                bool first = true;
                if (ctx.Live(i, out _))
                {
                    first = live == 1 ? soloElement == 0 : rank < half;
                    rank++;
                }
                partition[i] = first ? new MemberPartitionInput(1f, 0.1f) : new MemberPartitionInput(0.1f, 1f);
            }
        }

        /// <summary>True when any member is alive.</summary>
        /// <summary>
        /// ⭐ <c>CE-3464</c> (user <c>2026-12-13</c>: "yes, build the end of manoeuvre when not combat-effective") — a squad no longer
        /// combat-effective (fewer of its men in the fight than <see cref="Fdp.Toolkit.Squad.CombatEffective.MinEffective"/> of its roster:
        /// half, at most 4) ENDS a manoeuvre that moves it forward under fire — bounding overwatch, fire and movement, suppress and manoeuvre
        /// (Failure: its SOP and each man's own reflexes take over). ⛔ Never the plays that hold ground or get out — defend, hold, break
        /// contact, casualty care, the building drills — and a one-man squad stays effective while he lives (MinEffective(1) = 1).
        /// 📐 rf-pinned-in-open: the lone live man of a four-man squad (three dead) kept bounding toward the house, a short drop under each
        /// burst, so he was never pinned and never crawled to the wreck. No allocation.
        /// </summary>
        public static bool Spent(EntityRepository world, Entity self, ushort maneuverKind, in UnitRoster roster)
        {
            if (maneuverKind != Fdp.Toolkit.Squad.Maneuvers.BoundingOverwatchManeuver.ManeuverKind && maneuverKind != Fdp.Toolkit.Squad.Maneuvers.FireAndMovementManeuver.ManeuverKind
                && maneuverKind != Fdp.Toolkit.Squad.Maneuvers.SuppressAndManeuverManeuver.ManeuverKind) return false;
            int count = roster.Count;
            return count > 0 && Fdp.Toolkit.Squad.CombatEffective.FightingMembers(world, self) < Fdp.Toolkit.Squad.CombatEffective.MinEffective(count);
        }

        public static bool AnyLive(in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Live(i, out _)) return true;
            return false;
        }

        /// <summary><see cref="SquadPlayState.HasAnswer"/> when the terrain query found no point.</summary>
        public const byte NoAnswer = 2;

        /// <summary>
        /// ⭐ <c>CE-2123</c> — the COMMANDER asks the terrain: its own child EQS sensor at <paramref name="site"/> running
        /// <paramref name="blueprintId"/>, measured from <paramref name="from"/> (slot 0), aimed at <paramref name="at"/> (slot 1). Solved
        /// on SimHost. The first answer lands in <see cref="SquadPlayState.Answer"/> (<see cref="SquadPlayState.HasAnswer"/> = 1, and a
        /// re-issue), an empty one sets <see cref="NoAnswer"/>; either way the sensor goes. Call every tick until it answers.
        /// ⭐ The one implementation the flank (S1) and the retreat (S2) plays share.
        /// </summary>
        public static void AskTerrain(ref SquadPlayState ws, in SquadPlayContext ctx, uint blueprintId, int site, float radius, Entity from, Entity at)
        {
            if (!AskTerrainAll(ref ws, in ctx, blueprintId, site, radius, from, at, out var buffer)) return;
            if (buffer.Count == 0) ws.HasAnswer = NoAnswer;
            else
            {
                var top = buffer.GetTop();
                ws.Answer = new Vector3(top.PositionX, top.PositionY, top.PositionZ);
                ws.HasAnswer = 1;
                ws.Reissue = 1;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2158</c> F-b — <see cref="AskTerrain"/>'s one implementation, keeping the WHOLE answer (up to 16 ranked points) for a play
        /// that picks among them. True once it answered — <paramref name="answers"/> holds the buffer and the sensor is gone; also true,
        /// with an empty buffer, when there is nothing to ask (<paramref name="from"/> or <paramref name="at"/> null). Call every tick until
        /// it answers.
        /// </summary>
        public static bool AskTerrainAll(ref SquadPlayState ws, in SquadPlayContext ctx, uint blueprintId, int site, float radius, Entity from,
                                         Entity at, out EqsCognitiveBuffer answers)
            => AskTerrainAll(ref ws, in ctx, blueprintId, site, radius, from, at, false, default, out answers);

        /// <summary>⭐ <c>CE-2158</c> F-c — the same query aimed at a POINT in slot 1 (where the enemy is expected, before there is one to
        /// name): <see cref="EqsSensor.ContextPoint1"/>.</summary>
        public static bool AskTerrainAll(ref SquadPlayState ws, in SquadPlayContext ctx, uint blueprintId, int site, float radius, Entity from,
                                         Vector3 atPoint, out EqsCognitiveBuffer answers)
            => AskTerrainAll(ref ws, in ctx, blueprintId, site, radius, from, Entity.Null, true, atPoint, out answers);

        private static bool AskTerrainAll(ref SquadPlayState ws, in SquadPlayContext ctx, uint blueprintId, int site, float radius, Entity from,
                                          Entity at, bool aimAtPoint, Vector3 atPoint, out EqsCognitiveBuffer answers)
            => AskTerrainAll(ctx.World, ctx.Commander, ref ws.Sensor, ref ws.LastAnswerTick, blueprintId, site, radius, from, at, aimAtPoint, atPoint, out answers);

        /// <summary>⭐ <c>CE-8303</c> (D-P3 DP3-A) — the same point-aimed query with the CARRIER a parameter (the entity whose child sensor asks)
        /// and the ask's state held by the caller: what <see cref="DefencePlan"/> asks through for a crew that is not a commander's roster.</summary>
        public static bool AskTerrainAll(EntityRepository world, Entity carrier, ref EqsSensorHandle sensor, ref uint lastAnswerTick, uint blueprintId,
                                         int site, float radius, Entity from, Vector3 atPoint, out EqsCognitiveBuffer answers)
            => AskTerrainAll(world, carrier, ref sensor, ref lastAnswerTick, blueprintId, site, radius, from, Entity.Null, true, atPoint, out answers);

        private static bool AskTerrainAll(EntityRepository world, Entity carrier, ref EqsSensorHandle sensor, ref uint lastAnswerTick, uint blueprintId,
                                          int site, float radius, Entity from, Entity at, bool aimAtPoint, Vector3 atPoint, out EqsCognitiveBuffer answers)
        {
            answers = default;
            var child = sensor.IsValid && world.IsAlive(sensor.ChildId) ? sensor.ChildId : Entity.Null;
            if (child.IsNull)
            {
                if (from.IsNull || (at.IsNull && !aimAtPoint)) return true;
                var config = new EqsSensor
                {
                    BlueprintId         = blueprintId,
                    Epoch               = 1,
                    SearchRadius        = radius,
                    // ⭐ CE-2158 F-c — a ONE-SHOT query (dropped after its answer) wants every answer. ⛔ SUPERSEDED: ScoreDelta, which
                    //   — measured live — never published the answer of a query re-made on the same part id when it equalled the last
                    //   one (an empty answer again), so the play waited out its pick timeout every bound.
                    PublishPolicy       = (byte)EqsPublishPolicy.AlwaysPush,
                    ContextSlot0        = from,
                    ContextSlot1        = at,
                    ContextPoint1       = atPoint,
                    ContextPointMask    = aimAtPoint ? EqsSensor.Point1Bit : (byte)0,
                };
                child = EqsChildSensor.Ensure(world, carrier, site, in config);
                if (child.IsNull) return false;
                sensor = new EqsSensorHandle(child);
                lastAnswerTick = 0;
            }
            if (!world.HasComponent<EqsCognitiveBuffer>(child)) return false;
            ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady || buffer.LastUpdateTick == lastAnswerTick) return false;
            lastAnswerTick = buffer.LastUpdateTick;
            answers = buffer;
            DropSensor(ref sensor, world);
            return true;
        }

        /// <summary>⭐ <c>CE-2123</c> — the squad's top IDENTIFIED pooled contact (highest threat), preferring <paramref name="keep"/>
        /// while it is pooled. A heard-only contact has no entity to aim at and is skipped.</summary>
        public static bool TopContact(in SquadPlayContext ctx, long keep, out SquadContact contact)
            => TopContact(in ctx, keep, out contact, liveOnly: false);

        /// <summary>⭐ <c>CE-2158</c> F-c — as above; <paramref name="liveOnly"/> also skips a pooled contact already out of the fight
        /// (<see cref="CombatLife.IsAlive"/>): the pool remembers the dead until they age out, and nobody suppresses a dead man.</summary>
        public static bool TopContact(in SquadPlayContext ctx, long keep, out SquadContact contact, bool liveOnly)
            => TopContact(in ctx, keep, out contact, liveOnly, default, 0f);

        /// <summary>⭐ <c>CE-2534</c> — as above, only contacts within <paramref name="radius"/> (flat) of <paramref name="near"/> (radius 0: anywhere).</summary>
        public static bool TopContact(in SquadPlayContext ctx, long keep, out SquadContact contact, bool liveOnly, Vector3 near, float radius)
        {
            contact = default;
            ref readonly var squad = ref ctx.World.GetComponentRO<SquadCognitiveState>(ctx.Commander);
            var pool = MemoryMarshal.CreateReadOnlySpan(
                ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(
                    ref System.Runtime.CompilerServices.Unsafe.AsRef(in squad.Contacts.Contacts)), 16);
            bool found = false;
            for (int i = 0; i < squad.Contacts.Count && i < 16; i++)
            {
                var c = pool[i];
                if ((c.Flags & SquadContact.AnonymousFlag) != 0 || c.EntityId <= 0) continue;
                if (liveOnly && !Injury.IsInTheFight(ctx.World, new Entity((ulong)c.EntityId))) continue;
                // ⭐⭐ CE-13075 (R-4420) — a squad's ground fight never picks an AIRCRAFT: who fires at a drone or a helicopter is each man's air rule
                //   (AirDefenceWeapons.MayNotFireAtAircraft). 📐 front-trench-assault-under-drone: the squad's Suppress aimed at the hovering RECON drone
                //   (a point 80 m up) — area fire bypasses the per-target gate.
                if (Fdp.Toolkit.Motion.Locomotions.IsAircraft(ctx.World, new Entity((ulong)c.EntityId))) continue;
                // ⭐⭐ CE-13391 — nor a NEUTRAL: the pool holds everybody the men see. 📐 s6-armed-response: the team 'suppressed' passers-by (its men held their fire) and followed them round the square
                if (IsNeutral(ctx.World, new Entity((ulong)c.EntityId))) continue;
                if (radius > 0f)
                {
                    float dx = c.PositionX - near.X, dy = c.PositionY - near.Y;
                    if (dx * dx + dy * dy > radius * radius) continue;
                }
                if (keep != 0 && c.EntityId == keep) { contact = c; return true; }
                if (!found || c.ThreatScore > contact.ThreatScore) { contact = c; found = true; }
            }
            return found;
        }

        private static bool IsNeutral(EntityRepository world, Entity e)
            => world.IsAlive(e) && world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) && world.GetComponentRO<EntityInfo>(e).ForceId == ForceId.Neutral;

        /// <summary>The first live member of <paramref name="element"/> (or any element when 255).</summary>
        public static Entity FirstLive(in SquadPlayContext ctx, byte element = 255)
        {
            ref readonly var squad = ref ctx.World.GetComponentRO<SquadCognitiveState>(ctx.Commander);
            for (int i = 0; i < ctx.Roster.Count; i++)
                if ((element == 255 || squad.Elements.MemberElements[i] == element) && ctx.Live(i, out var m)) return m;
            return Entity.Null;
        }

        /// <summary>The sensor the play owns goes.</summary>
        public static void DropSensor(ref SquadPlayState ws, EntityRepository world) => DropSensor(ref ws.Sensor, world);

        /// <summary>⭐ <c>CE-8303</c> — the same, for an ask whose state the caller holds (<see cref="DefenceAsk"/>).</summary>
        public static void DropSensor(ref EqsSensorHandle sensor, EntityRepository world)
        {
            if (sensor.IsValid && world.IsAlive(sensor.ChildId)) EqsChildSensor.Destroy(world, sensor.ChildId);
            sensor = default;
        }

        internal static double Now(EntityRepository world)
            => world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
    }
}
