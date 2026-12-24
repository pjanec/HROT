using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Services;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-19004</c> (📄 docs/designs/air-show/DESIGN_Air_Show.md §2) — the air show's brains. <c>AirDisplay</c> on the FLIGHT: one item of the programme (its mission plan strings the items together) — it gives every aircraft a route, a place and one start time, and is done when they are.
    /// <c>FlyDisplay</c> on each AIRCRAFT: takes its place (<see cref="DisplaySlot"/>, its own) and flies the route. What happens between — joining, the figures, the smoke — is the motion node's (<see cref="DisplayFigures"/>).
    /// </summary>
    public static class AirDisplayBehaviors
    {
        public const int MaxAircraft = 8;
        public const float DefaultSpacingM = 16f, SettleSeconds = 1f, SpareSeconds = 3f, TakenSeconds = 3f;
        /// <summary>On the way round to the next item each aircraft flies this much higher than the one before it (m).</summary>
        public const float JoinStepM = 20f;

        // ── the flight ──

        [StructLayout(LayoutKind.Sequential)]
        public unsafe struct AirDisplayParams
        {
            public fixed int Routes[MaxAircraft];
            public int Count;
            public DisplayFormation Formation;
            public float Spacing, LeadSeconds;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AirDisplayState { public byte Stage; public int Seen; public SimInstant Since; }

        [StructLayout(LayoutKind.Sequential)]
        public struct AirDisplayBlackboard { public AirDisplayParams Params; public AirDisplayState State; }

        [BehaviorResolver(BehaviorNames.AirDisplay)]
        public static unsafe void Resolve(in AirDisplayParamsJsonDto a, ref AirDisplayBlackboard block, EntityRepository world, Entity self)
        {
            var p = new AirDisplayParams { Formation = a.Formation, Spacing = a.Spacing > 0f ? a.Spacing : DefaultSpacingM, LeadSeconds = a.LeadSeconds };
            for (int i = 0; a.Routes != null && i < a.Routes.Length && p.Count < MaxAircraft; i++) if (!a.Routes[i].IsNone) p.Routes[p.Count++] = a.Routes[i].Ref.NetworkId;
            block.Params = p; block.State = default;
        }

        [Behavior(BehaviorNames.AirDisplay, Classes = new[] { "AircraftFlight" }, Params = typeof(AirDisplayParamsJsonDto), Description = "A flight of aircraft performs one item of an air show: a route's figures in formation, or each aircraft its own route, all starting at the same second.")]
        [BTreeDefinition(BehaviorNames.AirDisplay, Curated = true, Group = "Library/Orders", ParamsType = typeof(AirDisplayBlackboard))]
        public static BTreeBuilder<AirDisplayBlackboard, BTreeContext> BuildDisplayTree() => new BTreeBuilder<AirDisplayBlackboard, BTreeContext>().StatefulAction(bb => bb.Params, bb => bb.State, Display);

        [SharedAiAction]
        public static unsafe NodeStatus Display(ref AirDisplayParams p, ref AirDisplayState s, Entity self, EntityRepository world)
        {
            if (p.Count == 0 || !world.HasComponent<UnitRoster>(self)) return NodeStatus.Failure;
            var roster = world.GetComponentRO<UnitRoster>(self);
            int n = Math.Min(roster.Count, MaxAircraft);
            double now = DescentRules.Now(world);
            switch (s.Stage)
            {
                case 0:   // the aircraft report in one by one: wait until no more come, and the routes are here
                    if (s.Since == SimInstant.Zero || n != s.Seen) { s.Seen = n; s.Since = (SimInstant)Math.Max(now, 1e-3); return NodeStatus.Running; }
                    if (now - (double)s.Since < SettleSeconds) return NodeStatus.Running;
                    if (n == 0) return NodeStatus.Failure;
                    double start = StartFor(world, in p, in roster, n, now);
                    if (start < 0) return now - (double)s.Since > 10 ? NodeStatus.Failure : NodeStatus.Running;
                    for (int i = 0; i < n; i++)
                    {
                        var plane = roster.SubordinateEntities[i];
                        if (!world.IsAlive(plane)) continue;
                        var at = SlotOf(p.Formation, i, p.Spacing);
                        CommandOrders.Assign(world, self, plane, BehaviorNames.FlyDisplay, string.Create(CultureInfo.InvariantCulture,
                            $"{{\"Route\":{p.Routes[i % p.Count]},\"Back\":{at.X:0.##},\"Left\":{at.Y:0.##},\"Up\":{at.Z:0.##},\"StartAt\":{start:0.###},\"JoinUp\":{i * JoinStepM:0.##}}}"), newOrder: true);
                    }
                    s.Stage = 1; s.Since = (SimInstant)now;
                    return NodeStatus.Running;
                default:
                    if (now - (double)s.Since < TakenSeconds) return NodeStatus.Running;
                    for (int i = 0; i < n; i++) if (CommandOrders.Busy(world, self, roster.SubordinateEntities[i])) return NodeStatus.Running;
                    return NodeStatus.Success;
            }
        }

        /// <summary>Aircraft <paramref name="i"/>'s place (0 leads): metres back along the line, left, up. Odd ones to the left, even ones to the right.</summary>
        public static Vector3 SlotOf(DisplayFormation formation, int i, float d)
        {
            int rank = (i + 1) / 2; float side = (i & 1) != 0 ? 1f : -1f;
            return i == 0 || formation == DisplayFormation.Alone ? default : formation switch
            {
                DisplayFormation.Abreast => new Vector3(0f, side * rank * d, 0f),
                DisplayFormation.Trail => new Vector3(i * d * 1.3f, 0f, -i * 0.25f * d),   // stepped down, out of the wash and the smoke of the one ahead
                DisplayFormation.EchelonRight => new Vector3(i * d, -i * d, 0f),
                DisplayFormation.Diamond => i < 3 ? new Vector3(d, side * d, 0f) : new Vector3((i - 1) * d, 0f, -0.25f * d * (i - 2)),
                _ => new Vector3(rank * d, side * rank * d, 0f),
            };
        }

        /// <summary>The second the display begins: when the last of them can be at its first waypoint. −1 while a route is not here yet.</summary>
        private static unsafe double StartFor(EntityRepository world, in AirDisplayParams p, in UnitRoster roster, int n, double now)
        {
            float longest = p.LeadSeconds;
            for (int i = 0; i < n; i++)
            {
                var plane = roster.SubordinateEntities[i];
                if (!world.IsAlive(plane) || !world.HasComponent<SimTransform>(plane)) continue;
                var route = NetworkIdResolver.ResolveNetworkId(world, p.Routes[i % p.Count]);
                if (route.IsNull || !world.HasManagedComponent<RoutePlan>(route)) return -1;
                var way = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<RoutePlan>(route).Waypoints;
                if (way.Count < 2) return -1;
                ref readonly var tf = ref world.GetComponentRO<SimTransform>(plane);
                Vector3 a = way[0].Position, b = way[1].Position;
                var head = new Vector2(b.X - a.X, b.Y - a.Y); head = head.LengthSquared() > 1e-6f ? Vector2.Normalize(head) : Vector2.UnitX;
                var slot = SlotOf(p.Formation, i, p.Spacing);
                var place = a + new Vector3(-head * slot.X + new Vector2(-head.Y, head.X) * slot.Y, 0f);
                float v = way[0].TargetSpeed > 0f ? way[0].TargetSpeed : world.HasComponent<FlightParams>(plane) ? world.GetComponentRO<FlightParams>(plane).CruiseSpeedMps : 100f;
                longest = MathF.Max(longest, DisplayFigures.LeadIn(tf.Position, Vector3.Transform(Vector3.UnitX, tf.Rotation), place, head, v, 0f).Length / v + SpareSeconds);
            }
            return now + longest;
        }

        // ── the aircraft ──

        [StructLayout(LayoutKind.Sequential)]
        public struct FlyDisplayParams { public int Route; public DisplaySlot Slot; }

        [StructLayout(LayoutKind.Sequential)]
        public struct FlyDisplayState { public byte Stage; public uint Move; public SimInstant Since; }

        [StructLayout(LayoutKind.Sequential)]
        public struct FlyDisplayBlackboard { public FlyDisplayParams Params; public FlyDisplayState State; }

        [BehaviorResolver(BehaviorNames.FlyDisplay)]
        public static void Resolve(in FlyDisplayParamsJsonDto a, ref FlyDisplayBlackboard block, EntityRepository world, Entity self)
            => block = new FlyDisplayBlackboard { Params = new FlyDisplayParams { Route = a.Route.IsNone ? 0 : a.Route.Ref.NetworkId, Slot = new DisplaySlot { BackM = a.Back, LeftM = a.Left, UpM = a.Up, StartAt = a.StartAt, JoinUpM = a.JoinUp } } };

        [Behavior(BehaviorNames.FlyDisplay, Classes = new[] { "Fighter", "AttackAircraft", "Trainer", "CivilAircraft" }, Params = typeof(FlyDisplayParamsJsonDto), Description = "An aircraft flies a route's aerobatic figures and smoke, in a place beside the line, starting at a given second.")]
        [BTreeDefinition(BehaviorNames.FlyDisplay, Curated = true, Group = "Library/Movement", ParamsType = typeof(FlyDisplayBlackboard))]
        public static BTreeBuilder<FlyDisplayBlackboard, BTreeContext> BuildFlyTree() => new BTreeBuilder<FlyDisplayBlackboard, BTreeContext>().StatefulAction(bb => bb.Params, bb => bb.State, Fly);

        [SharedAiAction]
        public static NodeStatus Fly(ref FlyDisplayParams p, ref FlyDisplayState s, Entity self, EntityRepository world)
        {
            if (p.Route <= 0 || !world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            double now = DescentRules.Now(world);
            if (s.Stage == 0)
            {
                world.SetComponent(self, p.Slot);
                ref var free = ref world.GetComponentRW<LocomotionChannel>(self);
                free.ActiveAction = 0; free.Status = NodeStatus.Running;   // a new flight, though the last one was a route too
                CgfNodes.WriteFollowRoute(world, self, 0, p.Route, false);
                s.Stage = 1; s.Since = (SimInstant)now;
                s.Move = (uint)world.GetComponentRO<LocomotionChannel>(self).ActionInstanceId;
                return NodeStatus.Running;
            }
            ref readonly var c = ref world.GetComponentRO<LocomotionChannel>(self);
            bool mine = c.ActiveAction == NavigationConstants.ActionIdFollowRoute && (uint)c.ActionInstanceId == s.Move;
            if (mine && now - (double)s.Since > 1.0 && now > p.Slot.StartAt)
            {
                if (c.Status == NodeStatus.Success) return NodeStatus.Success;
                if (c.Status == NodeStatus.Failure) return NodeStatus.Failure;
            }
            if (!mine) { s.Stage = 0; p.Slot = default; }   // something else took the controls (a reaction): it flies the route from where it is
            return NodeStatus.Running;
        }
    }
}
