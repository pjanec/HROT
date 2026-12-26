using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2173</c> slice 3 (B10) — a squad boarding (resolved from <see cref="SquadEmbarkParamsJsonDto"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct SquadEmbarkParams
    {
        /// <summary>⭐ <c>CE-13165</c> (Airborne §11.14) — how many vehicles beyond <see cref="Vehicle"/> are named (several ⇒ the squad splits by fire team).</summary>
        public const int MaxVehicles = 4;
        /// <summary>The vehicle to board.</summary>
        public Entity Vehicle;
        /// <summary>Failure when somebody is still out after this long (s).</summary>
        public SimDuration TimeoutSeconds;
        /// <summary>Walking speed to the vehicle (m/s); 0 ⇒ the Embark node's default.</summary>
        public float Speed;
        /// <summary>⭐ <c>CE-13165</c> — the vehicles, when several are named (<see cref="Entity.PackedValue"/>; <see cref="Vehicle"/> is the first); 0 = one vehicle.</summary>
        public fixed ulong Vehicles[MaxVehicles];
        public byte VehicleCount;

        /// <summary>The vehicle <paramref name="i"/> of the named ones (the one vehicle when none are).</summary>
        public Entity VehicleAt(int i) => VehicleCount == 0 ? Vehicle : new Entity(Vehicles[i]);
        public int Count => VehicleCount == 0 ? 1 : VehicleCount;
    }

    /// <summary>
    /// ⭐ <c>CE-2173</c> slice 3 (B10, R-2015) — <c>SquadEmbark</c> on the commander: every live member boards one vehicle (the library
    /// <c>Embark</c>; a soldier carrying a casualty gets <c>LoadCasualty</c> and seats him first; a unit member gets <c>SquadEmbark</c>);
    /// Success the moment every live member — and every man they carried — is aboard it. The mirror of <see cref="SquadDismountBehavior"/>.
    /// 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9.
    /// </summary>
    public static class SquadEmbarkBehavior
    {
        /// <summary>The default <see cref="SquadEmbarkParams.TimeoutSeconds"/> (s): a squad walks to its helicopter from the landing zone's edge.</summary>
        public const float DefaultTimeoutSeconds = 60f;

        [StructLayout(LayoutKind.Sequential)]
        public struct SquadEmbarkBlackboard
        {
            public SquadEmbarkParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.SquadEmbark)]
        public static void Resolve(in SquadEmbarkParamsJsonDto authored, ref SquadEmbarkBlackboard block, EntityRepository world, Entity self)
        {
            block.Order = new SquadEmbarkParams
            {
                Vehicle = authored.Vehicle.Ref.Resolve(world),
                TimeoutSeconds = authored.TimeoutSeconds > 0f ? authored.TimeoutSeconds : DefaultTimeoutSeconds,
                Speed = authored.Speed,
            };
            if (authored.Vehicles is { Length: > 0 } named)   // ⭐ CE-13165 — several vehicles
                unsafe
                {
                    int n = 0;
                    for (int i = 0; i < named.Length && n < SquadEmbarkParams.MaxVehicles; i++)
                    {
                        var v = named[i].Ref.Resolve(world);
                        if (!v.IsNull) block.Order.Vehicles[n++] = v.PackedValue;
                    }
                    block.Order.VehicleCount = (byte)n;
                    if (n > 0) block.Order.Vehicle = new Entity(block.Order.Vehicles[0]);
                }
            block.State = default;
        }

        [Behavior(BehaviorNames.SquadEmbark, Classes = new[] { "InfantrySquad", "InfantryPlatoon" } /* CE-6558 · CE-18060 */, Params = typeof(SquadEmbarkParamsJsonDto), Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.Embark), Categories = BehaviorCategory.Commander)]
        [BTreeDefinition(BehaviorNames.SquadEmbark, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(SquadEmbarkBlackboard))]
        public static BTreeBuilder<SquadEmbarkBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SquadEmbarkBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref SquadEmbarkParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.TickOrPassDown<SquadEmbarkPlay, SquadEmbarkParams>(BehaviorNames.SquadEmbark, ref p, ref ws, self, world);   // ⭐ CE-13165 — on a platoon HQ: passed down

        /// <summary>True when <paramref name="member"/> is aboard <paramref name="vehicle"/> and carries nobody — for a member that is a
        /// UNIT, when every live one of ITS members is (a platoon's squad rides as soldiers).</summary>
        public static bool AboardIt(EntityRepository world, Entity member, Entity vehicle, int depth = 0)
        {
            // the dead do not hold the squad back — ⭐ CE-9023: a KILLED man too (his body stays: the entity lives, Health 0), not only a
            //   destroyed entity (📐 uc-urban-battle: four bodies failed the remount and stalled the platoon 120 s). The incapacitated still count (carried).
            if (!world.IsAlive(member) || !Fdp.Toolkit.Combat.CombatLife.IsAlive(world, member)) return true;
            if (SquadManeuverRunner.IsUnit(world, member))
            {
                if (depth >= 4 || !world.HasComponent<UnitRoster>(member)) return true;
                var roster = world.GetComponentRO<UnitRoster>(member);
                for (int i = 0; i < roster.Count; i++)
                    if (!AboardIt(world, roster.SubordinateEntities[i], vehicle, depth + 1)) return false;
                return true;
            }
            if (!Embarkation.LoadOf(world, member).IsNull) return false;   // still carrying a man: he is seated first
            return world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(member)
                && world.GetComponentRO<IsEmbarkedTag>(member).VehicleEntity == vehicle;
        }

        /// <summary>⭐ <c>CE-13165</c> — the vehicle of <paramref name="p"/>'s that roster slot <paramref name="member"/> of <paramref name="count"/> boards: the roster split in
        /// contiguous groups, one per vehicle (a composed squad's order is leader, A team, B team ⇒ by fire team).</summary>
        public static int GroupOf(int member, int count, int vehicles) => vehicles <= 1 || count <= 0 ? 0 : Math.Min(vehicles - 1, member * vehicles / count);

        /// <summary>⭐ <c>CE-13165</c> — the seat roster slot <paramref name="member"/> takes in its group: the first man of the group who is not the leader drives,
        /// the next mans the gun, the rest ride. ⭐ <c>CE-18062</c> — ONE rule for one vehicle and for several: the crew seats are handed out where the vehicle has them
        /// and nobody else's crew holds one (<see cref="NeedsCrew"/>); a crewed vehicle takes passengers.
        /// 📐 Before, one empty HMMWV was asked for five passenger seats and has three: two men stood beside it and the drill failed for ever.</summary>
        public static SeatRole SeatOf(in SquadPlayContext ctx, int member, in SquadEmbarkParams p)
        {
            int vehicles = p.Count, count = ctx.Roster.Count, group = GroupOf(member, count, vehicles), rank = 0;
            if (IsLeader(ctx, member) || !NeedsCrew(in ctx, p.VehicleAt(group), out bool driver, out bool gunner)) return SeatRole.Passenger;
            for (int i = 0; i < member; i++)
                if (GroupOf(i, count, vehicles) == group && !IsLeader(ctx, i)) rank++;
            if (driver && rank-- == 0) return SeatRole.Driver;
            return gunner && rank == 0 ? SeatRole.Gunner : SeatRole.Passenger;
        }

        /// <summary>⭐ <c>CE-18062</c> — is <paramref name="vehicle"/> without a crew of its own: it declares crew seats, and each is empty or holds a man of THIS squad.
        /// ⛔ Not a craft with a ramp: its men walk onto its deck as passengers, and a ship's helm is not a rifle squad's.</summary>
        private static bool NeedsCrew(in SquadPlayContext ctx, Entity vehicle, out bool driver, out bool gunner)
        {
            driver = gunner = false;
            var world = ctx.World;
            if (!world.IsAlive(vehicle) || !world.IsComponentTypeRegistered<CarrierSeats>() || !world.HasComponent<CarrierSeats>(vehicle) || !world.HasComponent<PassengerBuffer>(vehicle)) return false;
            if (Embarkation.IsBoat(world, vehicle) && VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out _, out _)) return false;
            ref readonly var seats = ref world.GetComponentRO<CarrierSeats>(vehicle);
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(vehicle);
            int n = Math.Min((int)seats.SeatCount, PassengerBuffer.Capacity);
            for (int i = 0; i < n; i++)
            {
                var role = seats.Roles[i];
                if (role != SeatRole.Driver && role != SeatRole.Gunner) continue;
                if (!buffer.Passengers[i].IsNull && !InRoster(in ctx, buffer.Passengers[i])) return false;   // somebody else's crew
                if (role == SeatRole.Driver) driver = true; else gunner = true;
            }
            return driver || gunner;
        }

        private static bool InRoster(in SquadPlayContext ctx, Entity man)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Roster.SubordinateEntities[i] == man) return true;
            return false;
        }

        private static bool IsLeader(in SquadPlayContext ctx, int member)
            => member < ctx.Roster.Count && (TacticalDesignation)ctx.Roster.TacticalDesignations[member] == TacticalDesignation.SquadLeader;

        /// <summary>⭐ <c>CE-13165</c> — every live member is aboard the vehicle of his group.</summary>
        public static bool AllAboardTheirs(in SquadPlayContext ctx, in SquadEmbarkParams p)
        {
            int n = p.Count;
            for (int i = 0; i < ctx.Roster.Count; i++)
                if (!AboardIt(ctx.World, ctx.Roster.SubordinateEntities[i], p.VehicleAt(GroupOf(i, ctx.Roster.Count, n)))) return false;
            return true;
        }

        /// <summary>True when every member of <paramref name="commander"/>'s roster is <see cref="AboardIt"/>.</summary>
        public static bool AllAboard(EntityRepository world, Entity commander, Entity vehicle)
        {
            if (!world.HasComponent<UnitRoster>(commander)) return false;
            var roster = world.GetComponentRO<UnitRoster>(commander);
            for (int i = 0; i < roster.Count; i++)
                if (!AboardIt(world, roster.SubordinateEntities[i], vehicle)) return false;
            return true;
        }
    }

    /// <summary>⭐ <c>CE-2173</c> slice 3 — the boarding as a play over <see cref="SquadEmbarkManeuver"/>.</summary>
    public struct SquadEmbarkPlay : ISquadPlay<SquadEmbarkParams>
    {
        private static readonly SquadHsmShell s_shell = new(SquadEmbarkManeuver.BuildTransitionTable(), SquadEmbarkManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => SquadEmbarkManeuver.ManeuverKind;
        public ushort StartPhase => SquadEmbarkManeuver.PhaseIn;
        public ushort AbortPhase => SquadEmbarkManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f, 0f);
            for (int v = 0; v < p.Count; v++)
                if (!ctx.World.IsAlive(p.VehicleAt(v)) || !ctx.World.HasComponent<PassengerBuffer>(p.VehicleAt(v))) return PlayStart.Fail;
            return SquadManeuverRunner.AnyLive(in ctx) ? PlayStart.Go : PlayStart.Fail;
        }

        public void Update(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public NodeStatus Outcome(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            for (int v = 0; v < p.Count; v++) if (!ctx.World.IsAlive(p.VehicleAt(v))) return NodeStatus.Failure;
            if (!SquadManeuverRunner.AnyLive(in ctx)) return NodeStatus.Failure;
            if (SquadEmbarkBehavior.AllAboardTheirs(in ctx, in p)) return NodeStatus.Success;
            if (p.TimeoutSeconds > 0f && ctx.Now - ws.StartedAt >= p.TimeoutSeconds) return NodeStatus.Failure;
            return NodeStatus.Running;
        }

        public bool PhaseComplete(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            evt = default;
            return false;
        }

        public void BeginIssue(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref SquadEmbarkParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            ctx.Live(member, out var m);
            bool loading = !SquadManeuverRunner.IsUnit(ctx.World, m) && !Embarkation.LoadOf(ctx.World, m).IsNull;
            return new MemberOrder
            {
                Kind = MemberOrderKind.Embark, Target = p.VehicleAt(SquadEmbarkBehavior.GroupOf(member, ctx.Roster.Count, p.Count)), Speed = p.Speed,
                Seat = SquadEmbarkBehavior.SeatOf(in ctx, member, in p),   // ⭐ CE-13165 / CE-18062 — a driver and a gunner in each uncrewed vehicle
                RoleId = loading ? SquadEmbarkManeuver.RoleLoading : SquadEmbarkManeuver.RoleBoarding,
            };
        }

        public void Release(ref SquadPlayState ws, EntityRepository world) { }
    }
}

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2173</c> slice 3 (B8, R-2015; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9b) — <c>SquadRide</c>: the squad's SOP
    /// reaction while every live member is aboard a vehicle. It orders nobody (a passenger has nothing to do), keeps the squad's task
    /// paused, and succeeds the moment somebody is out — the task resumes. The carrier unloading (a more urgent row) replaces it with
    /// <c>SquadDismount</c>.
    /// </summary>
    public static class SquadRideBehavior
    {
        [Behavior(BehaviorNames.SquadRide, Classes = new[] { "InfantrySquad" } /* CE-6558 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.NoParams), Categories = BehaviorCategory.Commander)]
        [BTreeDefinition(BehaviorNames.SquadRide, Curated = true, Group = "Library/Weapons and vehicles")]
        public static BTreeBuilder<byte, BTreeContext> BuildTree()
            => new BTreeBuilder<byte, BTreeContext>()
                .Action(Ride);

        /// <summary>Running while <see cref="SquadSopConditions.Riding"/>; Success once a member is out.</summary>
        [Fbt.Kernel.SharedAiAction]
        public static NodeStatus Ride(Entity self, EntityRepository world)
            => SquadSopConditions.Riding(self, world) ? NodeStatus.Running : NodeStatus.Success;
    }
}
