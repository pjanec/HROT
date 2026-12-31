using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Squad.Command;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13391</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — the commander of an ARMED RESPONSE team at an incident with shooting: its men get out of their vehicle and
    /// become its squad, close on the scene by halves (<see cref="FireAndMovementPlay"/>, the infantry's own play), and once nobody is left to fight they hold it, report it SECURE — which lets the medics in
    /// (<c>IncidentMachine</c>) — and later get back in. ⛔ No fire rule here: every shot is judged by the men's police ROE (<see cref="ForceLevels"/>: only a man who endangers somebody).
    /// <para>⭐ Parallel (R-4212): it writes its own blackboard; the men get orders, and joining the squad is a follow-up. Hot path (R-2084): index loops, nothing allocated in a steady tick.</para>
    /// </summary>
    public static class ArmedResponseBehavior
    {
        public const float DefaultQuietSeconds = 25f;
        /// <summary>The team holds a scene it has secured this long before it leaves (s).</summary>
        public const float HoldSeconds = 120f;

        /// <summary>⚠ Stored as a byte: ⛔ never renumber.</summary>
        public enum Phase : byte { GetOut = 0, Close = 1, Hold = 2, Board = 3, Done = 4 }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArmedResponseParams
        {
            public Vector3 Scene;
            public SimDuration QuietSeconds;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArmedResponseState
        {
            /// <summary><see cref="ArmedResponseBehavior.Phase"/>.</summary>
            public byte Phase;
            public byte Reported;
            /// <summary>How many times it went on to where somebody was last seen.</summary>
            public byte Followed;
            /// <summary>When the phase began, and when somebody to fight was last seen.</summary>
            public SimInstant Since, ContactAt;
            /// <summary>The play they close with.</summary>
            public FireAndMovementBehavior.FireAndMovementBlackboard Play;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArmedResponseBlackboard
        {
            public ArmedResponseParams Params;
            public ArmedResponseState State;
        }

        [BehaviorResolver(BehaviorNames.ArmedResponse)]
        public static void Resolve(in ArmedResponseParamsJsonDto authored, ref ArmedResponseBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params = new ArmedResponseParams
            {
                Scene = authored.Scene.Local,
                QuietSeconds = authored.QuietSeconds > 0f ? authored.QuietSeconds : DefaultQuietSeconds,
            };
        }

        [Behavior(BehaviorNames.ArmedResponse, Classes = new[] { "InfantrySquad" }, Params = typeof(ArmedResponseParamsJsonDto), Categories = BehaviorCategory.Commander,
            Description = "An armed police team goes in where shots are fired: out of its vehicle, forward by halves from cover to cover, firing only at a man who endangers somebody; it holds the scene once it is quiet.")]
        [BTreeDefinition(BehaviorNames.ArmedResponse, Curated = true, Group = "Library/Orders", ParamsType = typeof(ArmedResponseBlackboard))]
        public static BTreeBuilder<ArmedResponseBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ArmedResponseBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref ArmedResponseParams p, ref ArmedResponseState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            var now = (SimInstant)SquadManeuverRunner.Now(world);
            var vehicle = SupportCommandBehavior.VehicleOf(world, self);
            if (s.Since == SimInstant.Zero) { s.Since = now; s.ContactAt = now; }
            bool enemy = SomebodyToFight(world, self, now, p.Scene, out var lastSeen);
            if (enemy) s.ContactAt = now;
            switch ((Phase)s.Phase)
            {
                case Phase.GetOut:
                    if (!GetOut(world, self, vehicle)) return NodeStatus.Running;
                    FireAndMovementBehavior.Resolve(new FireAndMovementParamsJsonDto { Objective = p.Scene, ArrivalRadius = ArrivalM }, ref s.Play, world, self);
                    Enter(ref s, Phase.Close, now);
                    return NodeStatus.Running;

                case Phase.Close:
                    // ⭐ there (or no longer able to go on), and nobody left to fight ⇒ the scene is theirs; a fight still going on at the objective is fought from where they are
                    var closing = SquadManeuverRunner.Tick<FireAndMovementPlay, FireAndMovementParams>(ref s.Play.Order, ref s.Play.State, self, world);
                    if (closing == NodeStatus.Running) return NodeStatus.Running;
                    HoldAll(world, self);
                    Enter(ref s, Phase.Hold, now);
                    return NodeStatus.Running;

                case Phase.Hold:
                    // ⭐ somebody still armed is remembered further on ⇒ they go on to where he was LAST SEEN (the squad's own memory, ⛔ never his position)
                    if (enemy && s.Followed < MaxFollows && Vector2.Distance(Flat(lastSeen), Flat(Centre(world, self))) > ArrivalM)
                    {
                        s.Followed++;
                        FireAndMovementBehavior.Resolve(new FireAndMovementParamsJsonDto { Objective = lastSeen, ArrivalRadius = ArrivalM }, ref s.Play, world, self);
                        Enter(ref s, Phase.Close, now);
                        return NodeStatus.Running;
                    }
                    if (now - s.ContactAt < p.QuietSeconds) return NodeStatus.Running;
                    if (s.Reported == 0)
                    {
                        s.Reported = 1;
                        s.Since = now;
                        CommandNodes.ReportProgress(world, self, ProgressKind.ObjectiveSecure, p.Scene);
                        // ⭐ and they call for the people lying there: 📐 the callers had fled before anybody could count them, and no ambulance came
                        byte wounded = EmergencyDispatch.WoundedHeNoticed(world, self, p.Scene, FollowM);
                        if (wounded > 0) EmergencyDispatch.Call(world, self, RequestKind.Casevac, p.Scene, wounded);
                    }
                    if (now - s.Since < HoldSeconds) return NodeStatus.Running;
                    Enter(ref s, Phase.Board, now);
                    return NodeStatus.Running;

                case Phase.Board:
                    if (vehicle.IsNull || !CombatLife.IsAlive(world, vehicle) || AllAboard(world, self, vehicle)) { Enter(ref s, Phase.Done, now); return NodeStatus.Success; }
                    return NodeStatus.Running;
            }
            return NodeStatus.Success;
        }

        /// <summary>The team is at the scene once both halves are this near it (m).</summary>
        public const float ArrivalM = 15f;
        /// <summary>They go on after somebody at most this often, and never farther than this from the scene (m).</summary>
        public const int MaxFollows = 4;
        public const float FollowM = 80f;

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        private static Vector3 Centre(EntityRepository world, Entity self)
        {
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            var ctx = new SquadPlayContext(world, self, 0d, in roster);
            var sum = Vector3.Zero; int n = 0;
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Live(i, out var m)) { sum += ctx.At(m); n++; }
            return n > 0 ? sum / n : default;
        }

        private static void Enter(ref ArmedResponseState s, Phase phase, SimInstant now) { s.Phase = (byte)phase; s.Since = now; }

        /// <summary>One of the squad's pooled contacts near the scene is still in the fight, and where it was last seen.</summary>
        private static bool SomebodyToFight(EntityRepository world, Entity self, SimInstant now, Vector3 scene, out Vector3 lastSeen)
        {
            lastSeen = default;
            if (!world.HasComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            var ctx = new SquadPlayContext(world, self, (double)now, in roster);
            if (!SquadManeuverRunner.TopContact(in ctx, 0, out var c, liveOnly: true, scene, FollowM)) return false;
            lastSeen = new Vector3(c.PositionX, c.PositionY, c.PositionZ);
            return true;
        }

        /// <summary>Everybody but the driver is ordered out and made a member of the squad; true once they all are.</summary>
        private static bool GetOut(EntityRepository world, Entity self, Entity vehicle)
        {
            bool all = true;
            if (!vehicle.IsNull)
                for (int seat = 0; VehicleRiders.Next(world, vehicle, ref seat, out var man);)
                {
                    if (IncidentScene.IsDriver(world, vehicle, man) || !CombatLife.IsAlive(world, man)) continue;
                    all = false;
                    if (CommandOrders.LastOrder(world, self, man, out var last, out _) && last == BehaviorNames.Disembark) continue;   // once
                    CommandOrders.Assign(world, self, man, BehaviorNames.Disembark, "{}", newOrder: true);
                    var joins = man;
                    Objectives.RuleAfterPhase.Run(world, self, w => w.Bus.Publish(new CmdAssignSubordinate { Subordinate = joins, Commander = self, Designation = TacticalDesignation.Wingman }));
                }
            return all && Men(world, self, vehicle) > 0;
        }

        private static int Men(EntityRepository world, Entity self, Entity vehicle)
        {
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            int n = 0;
            for (int i = 0; i < roster.Count; i++)
                if (roster.SubordinateEntities[i] is { IsNull: false } m && m != vehicle && world.IsAlive(m)) n++;
            return n;
        }

        private static void HoldAll(EntityRepository world, Entity self)
        {
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            var ctx = new SquadPlayContext(world, self, SquadManeuverRunner.Now(world), in roster);
            for (int i = 0; i < ctx.Roster.Count; i++)
                if (ctx.Live(i, out var man)) SquadManeuverRunner.Hold(world, self, man, ctx.At(man), 0f);
        }

        /// <summary>Every man still on his feet is ordered back in; true once they are all aboard.</summary>
        private static bool AllAboard(EntityRepository world, Entity self, Entity vehicle)
        {
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            var ctx = new SquadPlayContext(world, self, SquadManeuverRunner.Now(world), in roster);
            bool all = true;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var man) || world.HasComponent<IsEmbarkedTag>(man)) continue;
                all = false;
                if (CommandOrders.LastOrder(world, self, man, out var last, out _) && last == BehaviorNames.Embark) continue;
                SquadManeuverRunner.Board(world, self, man, vehicle, 0f);
            }
            return all;
        }
    }
}
