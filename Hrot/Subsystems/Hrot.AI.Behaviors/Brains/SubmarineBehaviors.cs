using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Hrot.Map.Definitions.Behavior;
using static Hrot.AI.Behaviors.Brains.TreeNodeIds;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-19010</c> — the depth rule's numbers and where it stands.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SubmarineDepthParams
    {
        /// <summary>It stays down this long after the last sign of an enemy (s).</summary>
        public float QuietSeconds;
        /// <summary>It looks round this long from periscope depth before it surfaces (s).</summary>
        public float LookSeconds;
        /// <summary>Runtime: 0 on the surface · 1 hiding · 2 looking round.</summary>
        public byte Phase;
        /// <summary>Runtime: the last sign of an enemy, or the start of the look (sim s; 0 = not started).</summary>
        public SimInstant Since;

        public SubmarineDepthParams() { QuietSeconds = 60f; LookSeconds = 15f; Phase = 0; Since = default; }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10 F-3) — a submarine's crew decides its DEPTH, beside whatever task it runs: an enemy seen, a hit or a near miss ⇒ down, quickly;
    /// quiet for a minute ⇒ up to periscope depth and a look round (under water it is blind, so it cannot know the danger has passed); nobody there ⇒ the surface. A standing order (<see cref="DiveStanding"/>)
    /// overrides it. Writes only its own <see cref="DiveOrder"/>.
    /// </summary>
    public static class SubmarineCrewNodes
    {
        [SharedAiAction]
        public static NodeStatus DepthByThreat(ref SubmarineDepthParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<DiveOrder>() || Dives.ParamsOf(world, self) is not { } dive) return NodeStatus.Success;
            var order = world.HasComponent<DiveOrder>(self) ? world.GetComponentRO<DiveOrder>(self) : default;
            var want = order;
            switch (order.Standing)
            {
                case DiveStanding.Surface: want.DepthM = 0f; want.Quick = 0; p.Phase = 0; break;
                case DiveStanding.Periscope: want.DepthM = dive.PeriscopeDepthM; want.Quick = 0; p.Phase = 0; break;
                case DiveStanding.Deep: want.DepthM = dive.DeepM; want.Quick = 0; p.Phase = 0; break;
                default: Auto(ref p, ref want, world, self, dive); break;
            }
            if (!world.HasComponent<DiveOrder>(self)) world.AddComponent(self, want);
            else if (want.DepthM != order.DepthM || want.Quick != order.Quick) world.SetComponent(self, want);
            return NodeStatus.Success;
        }

        private static void Auto(ref SubmarineDepthParams p, ref DiveOrder want, EntityRepository world, Entity self, Fdp.Toolkit.Tkb.Domain.DiveParamsDto dive)
        {
            double now = OneManCommand.Now(world);
            if (Danger(world, self)) { p.Phase = 1; p.Since = (SimInstant)now; }
            else if (p.Phase == 1 && now - (double)p.Since >= p.QuietSeconds) { p.Phase = 2; p.Since = default; }
            else if (p.Phase == 2)
            {
                if ((double)p.Since == 0d) { if (MathF.Abs(Dives.DepthOf(world, self) - dive.PeriscopeDepthM) < 1.5f) p.Since = (SimInstant)now; }   // the look starts once the mast is out
                else if (now - (double)p.Since >= p.LookSeconds) p.Phase = 0;
            }
            want.DepthM = p.Phase switch { 1 => dive.DeepM, 2 => dive.PeriscopeDepthM, _ => 0f };
            want.Quick = (byte)(p.Phase == 1 ? 1 : 0);
        }

        /// <summary>Is there an enemy about: one its lookout SEES now (armed or not: an unarmed aircraft calls the others), or a hit, a near miss or a launch in the last seconds?</summary>
        public static unsafe bool Danger(EntityRepository world, Entity self)
        {
            if (RecentSensesOf.Within(world, self, SensorChange.Hit, 3d) || RecentSensesOf.Within(world, self, SensorChange.NearMiss, 3d) || RecentSensesOf.Within(world, self, SensorChange.MissileWarning, 3d)) return true;
            if (!world.IsComponentTypeRegistered<ActiveSensorTracks>() || !world.HasComponent<ActiveSensorTracks>(self)) return false;
            ref readonly var tracks = ref world.GetComponentRO<ActiveSensorTracks>(self);
            for (int t = 0; t < tracks.Count; t++)
            {
                if ((tracks.Modalities[t] & (byte)SensorModality.Visual) == 0) continue;
                var seen = new Entity(unchecked((ulong)tracks.EntityIds[t]));
                if (world.IsAlive(seen) && DroneTargets.IsHostile(world, self, seen) && ThreatDanger.Of(world, self, seen) > 0f) return true;
            }
            return false;
        }
    }

    /// <summary>⭐⭐ <c>CE-19010</c> — <c>SubmarineSop</c>, a submarine's standing orders: the depth rule beside any task; with none, it lies where it is.</summary>
    public static class SubmarineSop
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public SubmarineDepthParams Depth;
            public Blackboard() => Depth = new SubmarineDepthParams();
        }

        [BehaviorResolver(BehaviorNames.SubmarineSop)]
        public static unsafe void Resolve(string json, byte* memory, int capacity, EntityRepository world, Entity self)
            => BehaviorParams.RequireNoStoredFields(json, BehaviorNames.SubmarineSop, typeof(NoParams).FullName!);

        [Behavior(BehaviorNames.SubmarineSop, Classes = new[] { "SubsurfacePlatform" }, Params = typeof(NoParams))]
        [BTreeDefinition(BehaviorNames.SubmarineSop, AssetId = "a1901000-0000-0000-0000-000000000001", Curated = true, Group = "Library/Sop", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> Build()
            => new BTreeBuilder<Blackboard, BTreeContext>()
            .Selector(rows => rows
                .Inverter(side => side
                    .Action(bb => bb.Depth, SubmarineCrewNodes.DepthByThreat, Id("c1901000-0000-0000-0000-000000000012"))
                        .Label("Depth: down from an enemy, a look round, up again"),
                    Id("c1901000-0000-0000-0000-000000000011"))
                    .Label("Side step: the crew's depth rule (never a row)")
                    .Comment("CE-19010: ticked first every frame and inverted, so it never wins the selector; a submarine on a route dives without losing its route.")
                .DoWhenIdle(BehaviorNames.Idle, Id("c1901000-0000-0000-0000-000000000020"))
                    .Label("Idle: Idle"),
                Id("c1901000-0000-0000-0000-000000000002"))
                .Label("Rows — first true wins");
    }

    /// <summary>⭐ <c>CE-19010</c> — <c>SetDepth</c>: sets the submarine's standing depth rule and is done.</summary>
    public static class SetDepthBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SetDepthParams { public DiveStanding Depth; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SetDepthBlackboard { public SetDepthParams Order; }

        [BehaviorResolver(BehaviorNames.SetDepth)]
        public static void Resolve(in SetDepthParamsJsonDto authored, ref SetDepthBlackboard block, EntityRepository world, Entity self)
            => block.Order = new SetDepthParams { Depth = authored.Depth };

        [SharedAiAction]
        public static NodeStatus Set(ref SetDepthParams p, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<DiveOrder>() || Dives.ParamsOf(world, self) == null) return NodeStatus.Failure;
            var order = world.HasComponent<DiveOrder>(self) ? world.GetComponentRO<DiveOrder>(self) : default;
            order.Standing = p.Depth;
            if (world.HasComponent<DiveOrder>(self)) world.SetComponent(self, order); else world.AddComponent(self, order);
            return NodeStatus.Success;
        }

        [Behavior(BehaviorNames.SetDepth, Classes = new[] { "SubsurfacePlatform" }, Params = typeof(SetDepthParamsJsonDto), Categories = BehaviorCategory.AllMilitary,
            Description = "Sets how deep a submarine runs from now on: its crew decides, on the surface, at periscope depth, or deep.")]
        [BTreeDefinition(BehaviorNames.SetDepth, Curated = true, Group = "Library/Movement", ParamsType = typeof(SetDepthBlackboard))]
        public static BTreeBuilder<SetDepthBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SetDepthBlackboard, BTreeContext>().Action(bb => bb.Order, Set);
    }
}
