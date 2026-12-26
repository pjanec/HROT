using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Perception.Survey;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2259</c> BC-3 (CB-57…CB-62) — the building drill's memory: the order, the survey's clock, the building, each room's state
    /// (by its building-local index), the room in hand and its drill. 📄 docs/designs/group-maneuvers/DESIGN_Building_Clearing.md §7.2.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct ClearBuildingParams
    {
        /// <summary>⭐ <c>CE-2371</c> (AQ104 D) — a known enemy within this of the building's point (m) is kept alerted while the clearing runs.</summary>
        public const float AlertMetres = 15f;
        public const int MaxRooms = 32;

        public Vector3 Point;
        public float Speed;
        /// <summary>⭐ CE-2260 (CB-65) — the order's intensity, for every room · 1 when it says the building is held (every room suspected).</summary>
        public ClearIntensity Intensity;
        public byte Suspected;
        /// <summary>1 once the survey was asked · when · 1 once the building is known · 1 once it failed · 1 once the building is clear.</summary>
        public byte Asked, Planned, Failed, Done;
        public SimInstant AskedAt;
        public int Building;
        /// <summary>Per room index: <see cref="RoomOrder.Unknown"/>, <c>Cleared</c> or <c>Blocked</c>.</summary>
        public fixed byte Rooms[MaxRooms];
        /// <summary>The room in hand (its index) · how many rooms have been finished (cleared or blocked — the teams' turn, CB-61) ·
        /// how many cleared.</summary>
        public int Current, Turn, ClearedCount;
        public RoomDrillState Drill;
        /// <summary>⭐ <c>CE-13079</c> (DW-18) — the squad's drone (packed id, 0 none) · 0 not asked, 1 looking, 2 done (or none) · 1 once seen busy
        /// with the look · when it was sent.</summary>
        public long Drone;
        public byte DroneStage, DroneSeenBusy;
        public SimInstant DroneSince;
        /// <summary>⭐ CE-13079 — 1 once the squad has begun a room its drone reported an enemy in (the report is acted on).</summary>
        public byte DroneReportTaken;
    }

    /// <summary>
    /// ⭐ <c>CE-2259</c> BC-3 (CB-59) — pure: the next room to clear — among the building's indoor rooms not yet cleared or blocked, those
    /// reached by a door, gap or stair from a cleared room (or, before any room is cleared, a door or gap from outside); the lowest storey
    /// first, then the one whose way in is nearest the squad.
    /// ⭐ <c>CE-13078</c> (DW-15, R-4422) — ONE room walk for a squad and a drone: with <c>flyer</c> the ways are those a flyer may pass NOW
    /// (<see cref="SurveyPortal.Flyable"/> — an open door, a gap, a stair, a paneless or broken window, a breach), so a window is a way in and
    /// a closed door is not; the first room may be on any storey (an upper window).
    /// </summary>
    public static class RoomOrder
    {
        public const byte Unknown = 0, Cleared = 1, Blocked = 2;

        /// <summary>The next room and the portal it is entered by; <c>false</c> when none is left to reach.</summary>
        public static bool Next(WorldSurveyPayload answer, int building, ReadOnlySpan<byte> states, Vector3 squad, out SurveyRoom room, out SurveyPortal way, bool flyer = false,
                                ReadOnlySpan<byte> prefer = default)
        {
            bool bestPreferred = false;
            room = null!;
            way = null!;
            bool anyCleared = false;
            foreach (var b in states) if (b == Cleared) { anyCleared = true; break; }
            int bestLevel = int.MaxValue;
            float bestDistance = float.MaxValue;
            foreach (var p in answer.Portals)
            {
                if (p.Building != building) continue;
                if (flyer ? !p.Flyable
                          : p.Kind != (byte)BuildingPortalKind.Door && p.Kind != (byte)BuildingPortalKind.Gap && p.Kind != (byte)BuildingPortalKind.Stair) continue;
                for (int side = 0; side < 2; side++)
                {
                    int target = side == 0 ? p.RoomA : p.RoomB, from = side == 0 ? p.RoomB : p.RoomA;
                    if (target < 0 || target >= states.Length || states[target] != Unknown) continue;
                    bool reached = from < 0 ? !anyCleared && p.Kind != (byte)BuildingPortalKind.Stair : from < states.Length && states[from] == Cleared;
                    if (!reached) continue;
                    var r = RoomOf(answer, building, target);
                    if (r == null || !r.Indoors || r.Corners.Length < 8) continue;
                    float d = Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(squad.X, squad.Y));
                    // ⭐ CE-13079 (DW-18) — a room the caller PREFERS (its drone saw an enemy in it) comes before every other it may enter
                    bool preferred = target < prefer.Length && prefer[target] != 0;
                    if (preferred != bestPreferred ? preferred : r.Level < bestLevel || (r.Level == bestLevel && d < bestDistance))
                    {
                        bestLevel = r.Level; bestDistance = d; room = r; way = p; bestPreferred = preferred;
                    }
                }
            }
            return room != null;
        }

        public static SurveyRoom? RoomOf(WorldSurveyPayload answer, int building, int index)
        {
            foreach (var r in answer.Rooms) if (r.Building == building && r.Index == index) return r;
            return null;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2259</c> BC-3 — <c>ClearBuilding</c>: a squad clears a building room by room (Battle Drill 6, CB-10): one survey of the
    /// building, then <see cref="RoomDrill"/> on each room <see cref="RoomOrder"/> picks, the fire teams taking turns; a door that will
    /// not open marks its room Blocked and the squad goes on; PROGRESS RoomClear / RoomBlocked per room, Foothold with the first,
    /// BuildingClear when no room is left. 📄 docs/designs/group-maneuvers/DESIGN_Building_Clearing.md §7.2.
    /// </summary>
    public static class ClearBuildingBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ClearBuildingBlackboard
        {
            public ClearBuildingParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.ClearBuilding)]
        public static void Resolve(in ClearBuildingParamsJsonDto authored, ref ClearBuildingBlackboard block, EntityRepository world, Entity self)
        {
            block.Order = new ClearBuildingParams { Point = authored.Building, Speed = authored.Speed > 0f ? authored.Speed : 2f, Current = -1, Intensity = authored.Intensity, Suspected = authored.Suspected ? (byte)1 : (byte)0 };
            block.State = default;
        }

        [Behavior(BehaviorNames.ClearBuilding, Classes = new[] { "InfantrySquad", "InfantryPlatoon" } /* CE-6558 · CE-18060 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.ClearBuildingParamsJsonDto), Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.ClearBuilding), Categories = BehaviorCategory.Commander)]
        [BTreeDefinition(BehaviorNames.ClearBuilding, Curated = true, Group = "Library/Combat", ParamsType = typeof(ClearBuildingBlackboard))]
        public static BTreeBuilder<ClearBuildingBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ClearBuildingBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref ClearBuildingParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.TickOrPassDown<ClearBuildingPlay, ClearBuildingParams>(BehaviorNames.ClearBuilding, ref p, ref ws, self, world);   // ⭐ CE-13165 — on a platoon HQ: passed down

        /// <summary>Leaving the node: the survey goes.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.ClearBuildingBehavior.Run")]
        public static void Deactivate_Run(ref ClearBuildingParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => ClearBuildingPlay.DropSurvey(world, self);
    }

    /// <summary>⭐ <c>CE-2259</c> BC-3 — the building drill as a play over <see cref="StackAndRoomEntryManeuver"/>: the room drill's phases,
    /// with Cleared (and a blocked Breaching) going back to Stacking for the next room.</summary>
    public struct ClearBuildingPlay : ISquadPlay<ClearBuildingParams>
    {
        /// <summary>The building survey's site · the survey's radius round the order's point (m) · given up after this long (s).</summary>
        public const int BuildingSite = 0x22590001;
        public const float BuildingAskMetres = 3f, AskTimeoutSeconds = 5f;

        private static readonly SquadHsmShell s_shell = new(StackAndRoomEntryManeuver.BuildTransitionTable(), StackAndRoomEntryManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => StackAndRoomEntryManeuver.ManeuverKind;
        public ushort StartPhase => StackAndRoomEntryManeuver.PhaseStacking;
        public ushort AbortPhase => StackAndRoomEntryManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f, 0f);
            return SquadManeuverRunner.AnyLive(in ctx) ? PlayStart.Go : PlayStart.Fail;
        }

        public void Update(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            AreaAlert.KeepInArea(in ctx, p.Point, ClearBuildingParams.AlertMetres);   // ⭐ CE-2371 (AQ104 D) — an enemy in the building stays known until down
            if (p.Planned == 0 && p.Failed == 0 && DroneLooks(ref p, in ctx)) return;   // ⭐ CE-13079 — drone first, then the squad
            if (p.Planned == 0 && p.Failed == 0) { Survey(ref p, ref ws, in ctx); return; }
            if (p.Planned == 0 || p.Done != 0) return;
            byte before = p.Drill.Reported;
            RoomDrill.Update(ref p.Drill, ref ws, in ctx);
            if (before == 0 && p.Drill.Reported != 0 && p.ClearedCount == 0)
                RoomDrill.Report(in ctx, p.Drill.RoomAt, ProgressKind.Foothold);   // CB-62 — the first room is the foothold
        }

        public NodeStatus Outcome(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
            => p.Failed != 0 || !SquadManeuverRunner.AnyLive(in ctx) ? NodeStatus.Failure
             : p.Done != 0 ? NodeStatus.Success
             : NodeStatus.Running;

        public unsafe bool PhaseComplete(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            evt = PhaseEventKind.BoundComplete;
            if (p.Planned == 0 || p.Done != 0 || ws.Reissue != 0) return false;
            if (ctx.Squad.PhaseId == StackAndRoomEntryManeuver.PhaseCleared)
            {
                if (p.Drill.Outcome != RoomDrill.Cleared) return false;   // the RoomClear goes first (Update)
                Finish(ref p, RoomOrder.Cleared);
                return NextRoom(ref p, ref ws, in ctx);                   // Cleared → Stacking on the next
            }
            if (!RoomDrill.PhaseComplete(ref p.Drill, ref ws, in ctx, out evt)) return false;
            if (p.Drill.Outcome != RoomDrill.Blocked) return true;
            Finish(ref p, RoomOrder.Blocked);                             // CB-58 — skipped, not the end
            evt = ctx.Squad.PhaseId == StackAndRoomEntryManeuver.PhaseEntering
                ? PhaseEventKind.BoundComplete                            // ⭐ CE-8324 — Entering (no way in) → Stacking on the next
                : PhaseEventKind.FarSideReached;                          // Breaching → Stacking on the next
            if (NextRoom(ref p, ref ws, in ctx)) return true;
            if (p.ClearedCount == 0) { p.Failed = 1; return false; }      // nothing could be entered at all
            return false;
        }

        public void BeginIssue(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
            => p.Drone != 0 && ctx.Live(member, out var m) && m.PackedValue == (ulong)p.Drone
                ? new MemberOrder { Kind = MemberOrderKind.Stay, RoleId = StackAndRoomEntryManeuver.RoleUnassigned }   // ⭐ CE-13079 — the drone runs its own order
             : p.Planned == 0 || p.Current < 0
                ? new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = StackAndRoomEntryManeuver.RoleUnassigned }
                : RoomDrill.OrderFor(ref p.Drill, in ctx, member, p.Speed);

        public void Release(ref SquadPlayState ws, EntityRepository world) => SquadManeuverRunner.DropSensor(ref ws, world);

        /// <summary>The play's survey child goes (the node is left).</summary>
        public static void DropSurvey(EntityRepository world, Entity self)
        {
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(world, self, BuildingSite);
            if (!child.IsNull) WorldSurveyChildSensor.Release(world, child);
        }

        // ── the building ─────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>CB-57 — one survey round the order's point; the building nearest it; the first room. The survey is KEPT: the rooms are
        /// read again for each next room.</summary>
        private static void Survey(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (p.Asked == 0)
            {
                WorldSurveyChildSensor.Ensure(ctx.World, ctx.Commander, BuildingSite, WorldSurveyRequest.OfArea(new Vector2(p.Point.X, p.Point.Y), BuildingAskMetres));
                p.Asked = 1;
                p.AskedAt = (SimInstant)ctx.Now;
                return;
            }
            var answer = Answer(in ctx);
            if (answer == null)
            {
                if (ctx.Now - p.AskedAt >= AskTimeoutSeconds) Fail(ref p, in ctx);
                return;
            }
            float best = float.MaxValue;
            p.Building = -1;
            foreach (var b in answer.Buildings)
            {
                if (b.Solid) continue;
                float d = Vector2.Distance(new Vector2(b.CentreX, b.CentreY), new Vector2(p.Point.X, p.Point.Y));
                if (d < best) { best = d; p.Building = b.Building; }
            }
            if (p.Building < 0) { Fail(ref p, in ctx); return; }
            p.Planned = 1;
            if (!Begin(ref p, in ctx, answer)) { p.Planned = 0; Fail(ref p, in ctx); return; }
            ws.Reissue = 1;
        }

        /// <summary>⭐ CE-13079 — how long the squad waits for its drone's look before it goes in anyway (s), and for the look to start.</summary>
        public const float DroneLookTimeoutSeconds = 180f, DroneStartSeconds = 5f;

        /// <summary>
        /// ⭐⭐ <c>CE-13079</c> (📄 Drone War §13.5, DW-18; the 225th's pattern — the drone scouts ahead, then the squad) — a squad with a drone sends it
        /// into the building first (<c>DroneClearBuilding</c>, look only) and holds outside until the drone is done (its order finished), gone, or
        /// <see cref="DroneLookTimeoutSeconds"/> have passed; what it saw is in the squad's picture by then (its memory merges into the pool), and
        /// <see cref="Begin"/> takes a room it saw an enemy in first. True while the squad waits.
        /// </summary>
        private static bool DroneLooks(ref ClearBuildingParams p, in SquadPlayContext ctx)
        {
            if (p.DroneStage == 2) return false;
            if (p.DroneStage == 0)
            {
                var drone = DroneOf(in ctx);
                if (drone.IsNull) { p.DroneStage = 2; return false; }
                p.Drone = (long)drone.PackedValue;
                p.DroneStage = 1;
                p.DroneSince = (SimInstant)ctx.Now;
                var json = System.Text.Json.JsonSerializer.Serialize(new DroneClearBuildingOrder { Location = p.Point, LookOnly = true },
                                                                     Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
                CommandOrders.Assign(ctx.World, ctx.Commander, drone, BehaviorNames.DroneClearBuilding, json, newOrder: true);
                return true;
            }
            var d = new Entity((ulong)p.Drone);
            bool busy = CommandOrders.Busy(ctx.World, ctx.Commander, d);
            if (busy) p.DroneSeenBusy = 1;
            double waited = ctx.Now - p.DroneSince;
            bool done = !ctx.World.IsAlive(d) || p.DroneSeenBusy != 0 && !busy || waited >= DroneLookTimeoutSeconds
                        || p.DroneSeenBusy == 0 && waited >= DroneStartSeconds;
            if (done) p.DroneStage = 2;
            return !done;
        }

        /// <summary>⭐ CE-13079 — the squad's drone: a live member that flies (<c>Locomotions.IsAircraft</c>).</summary>
        private static Entity DroneOf(in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count; i++)
                if (ctx.Live(i, out var m) && Fdp.Toolkit.Motion.Locomotions.IsAircraft(ctx.World, m)) return m;
            return Entity.Null;
        }

        /// <summary>The room in hand is finished: its state.</summary>
        private static unsafe void Finish(ref ClearBuildingParams p, byte state)
        {
            if (p.Current >= 0 && p.Current < ClearBuildingParams.MaxRooms) p.Rooms[p.Current] = state;
            if (state == RoomOrder.Cleared) p.ClearedCount++;
            p.Turn++;
            p.Current = -1;
        }

        /// <summary>The next room's drill; none left ⇒ PROGRESS BuildingClear and the play is done (CB-62).</summary>
        private static bool NextRoom(ref ClearBuildingParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            var answer = Answer(in ctx);
            if (answer != null && Begin(ref p, in ctx, answer)) return true;
            if (p.ClearedCount > 0)
            {
                RoomDrill.Report(in ctx, p.Point, ProgressKind.BuildingClear);
                p.Done = 1;
            }
            return false;
        }

        private static unsafe bool Begin(ref ClearBuildingParams p, in SquadPlayContext ctx, WorldSurveyPayload answer)
        {
            Reopen(ref p, in ctx, answer);   // ⭐ CE-2261 (CB-74)
            // ⭐ CE-13079 — the first room: one the squad's picture holds an enemy in (its drone's look) comes first; ⭐ with a drone, its report
            //   stands until the squad has entered a room it reported (📐 front-house-drone-first: the enemy upstairs, the stair room is always the
            //   first one entered — dropped after it, the report sent the men into the west room first)
            Span<byte> prefer = stackalloc byte[ClearBuildingParams.MaxRooms];
            if (p.ClearedCount == 0 || p.Drone != 0 && p.DroneReportTaken == 0) Known(answer, p.Building, in ctx, prefer);
            fixed (byte* rooms = p.Rooms)
            {
                if (!RoomOrder.Next(answer, p.Building, new ReadOnlySpan<byte>(rooms, ClearBuildingParams.MaxRooms), RoomDrill.SquadCentre(in ctx),
                                    out var room, out var way, prefer: prefer)) return false;
                if (room.Index >= 0 && room.Index < prefer.Length && prefer[room.Index] != 0) p.DroneReportTaken = 1;
                p.Current = room.Index;
                RoomDrill.Begin(ref p.Drill, in ctx, room, way, p.Turn, RoomDrill.StackRoom(answer, room, way));
                RoomDrill.Arm(ref p.Drill, p.Intensity, p.Suspected != 0);   // ⭐ CE-2260 (CB-65)
                return true;
            }
        }

        /// <summary>⭐ CE-13079 — per room of the building: 1 when the squad's picture knows a hostile in it (<see cref="RoomSuspicion"/>).</summary>
        private static void Known(WorldSurveyPayload answer, int building, in SquadPlayContext ctx, Span<byte> into)
        {
            Span<float> corners = stackalloc float[8];
            foreach (var r in answer.Rooms)
            {
                if (r.Building != building || r.Index < 0 || r.Index >= into.Length || r.Corners.Length < 8) continue;
                for (int c = 0; c < 8; c++) corners[c] = r.Corners[c];
                if (RoomSuspicion.Of(ctx.World, ctx.Commander, corners, r.FloorZ, false, false).HostileKnown) into[r.Index] = 1;
            }
        }

        /// <summary>⭐ <c>CE-2261</c> (CB-74, §6a) — a Cleared room with a hostile SEEN in it again goes back to Unknown: the order takes it
        /// again (it is suspected — the contact makes it so).</summary>
        private static unsafe void Reopen(ref ClearBuildingParams p, in SquadPlayContext ctx, WorldSurveyPayload answer)
        {
            Span<float> corners = stackalloc float[8];
            for (int i = 0; i < ClearBuildingParams.MaxRooms; i++)
            {
                if (p.Rooms[i] != RoomOrder.Cleared) continue;
                var r = RoomOrder.RoomOf(answer, p.Building, i);
                if (r == null || r.Corners.Length < 8) continue;
                for (int c = 0; c < 8; c++) corners[c] = r.Corners[c];
                if (RoomSuspicion.Of(ctx.World, ctx.Commander, corners, r.FloorZ, false, false).HostileSeen) p.Rooms[i] = RoomOrder.Unknown;
            }
        }

        /// <summary>The kept survey's answer (it may have aged: the rooms do not move; the doors are read live).</summary>
        private static WorldSurveyPayload? Answer(in SquadPlayContext ctx)
        {
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(ctx.World, ctx.Commander, BuildingSite);
            var read = WorldSurveyChildSensor.Read(ctx.World, child, ctx.Now);
            return read.Ready ? read.Payload : null;
        }

        private static void Fail(ref ClearBuildingParams p, in SquadPlayContext ctx)
        {
            DropSurvey(ctx.World, ctx.Commander);
            p.Failed = 1;
            RoomDrill.Report(in ctx, p.Point, ProgressKind.RoomBlocked);
        }
    }
}
