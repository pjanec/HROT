using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ CE-2512 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9 DR-8) — <c>LinkLosses</c>: the NATURAL link losses of the subject's drone in flight. The subject is the MAN
    /// (MD-7) — the drone through <see cref="OperatedDrones"/>. Its own running state: the previous tick's link and whether the drone was flying; a loss counts when the link goes
    /// lost while the pilot's phase is not Grounded and NO <c>drone.link-loss</c> is active (the exercise's own fault never counts — DR-8). Lower is better (target 0). 0 B per steady tick.
    /// </summary>
    public static class LinkLossesBehavior
    {
        public const string Kind = BehaviorNames.LinkLosses;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public float Target; public byte Seen; public byte PrevLost; public byte PrevFlying; public int Count; public byte NoDrone; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LinkLossesBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.LinkLosses)]
        public static void Resolve(in LinkLossesParamsJsonDto authored, ref LinkLossesBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Target = authored.Target ?? 0f, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Seen = 0; b.Count = 0; b.ShownValue = float.NaN; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var drone = OperatedDrones.Of(world, b.Common.Subject.Resolve(world));
                b.NoDrone = (byte)(drone.IsNull ? 1 : 0);
                if (!drone.IsNull)
                {
                    var link = world.GetComponentRO<DroneLink>(drone);
                    bool lost = link.Lost != 0, flying = link.Phase != PilotPhase.Grounded;
                    if (b.Seen != 0 && lost && b.PrevLost == 0 && b.PrevFlying != 0 && !Injected(world, drone)) b.Count++;
                    b.Seen = 1; b.PrevLost = (byte)(lost ? 1 : 0); b.PrevFlying = (byte)(flying ? 1 : 0);
                }
                s.Target = b.Target; s.Value = b.Count;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, b.Count * 2 + b.NoDrone, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        b.NoDrone != 0 ? "no drone found for the subject (the station device he operates names none)" : $"{b.Count} link loss(es) in flight", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            return NodeStatus.Running;
        }

        /// <summary>A <c>drone.link-loss</c> malfunction is active on the drone (the exercise's fault).</summary>
        private static bool Injected(EntityRepository w, Entity drone)
            => w.IsComponentTypeRegistered<Malfunctions>() && w.HasComponent<Malfunctions>(drone) && MalfunctionOps.IsActive(in w.GetComponentRO<Malfunctions>(drone), DroneMalfunctions.LinkLoss);

        [Behavior(BehaviorNames.LinkLosses, Params = typeof(LinkLossesParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.LinkLosses, Curated = true, Group = "Library/Objectives", ParamsType = typeof(LinkLossesBlackboard))]
        public static BTreeBuilder<LinkLossesBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LinkLossesBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    /// <summary>
    /// ⭐⭐ CE-2512 (DR-8) — <c>LandingAccuracy</c>: the horizontal distance from the <c>pad</c>'s centre to where the subject's drone LAST touched down AFTER FLYING (its pilot's phase left
    /// Grounded — the drone standing on its feet at the start is no landing). Touchdown = the replicated <c>FlightState.Airborne</c> 1 → 0 (CE-2502). Lower is better (target 3 m);
    /// not landed yet ⇒ Value 0, Score 0. 0 B per steady tick.
    /// </summary>
    public static class LandingAccuracyBehavior
    {
        public const string Kind = BehaviorNames.LandingAccuracy;
        public const float DefaultTarget = 3f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public AreaLink Pad; public float Target; public byte Flew; public byte PrevAirborne; public byte Landed; public byte NoDrone; public float Distance; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LandingAccuracyBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.LandingAccuracy)]
        public static void Resolve(in LandingAccuracyParamsJsonDto authored, ref LandingAccuracyBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Pad = authored.Pad, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Flew = 0; b.PrevAirborne = 0; b.Landed = 0; b.Distance = 0f; b.ShownValue = float.NaN; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var drone = OperatedDrones.Of(world, b.Common.Subject.Resolve(world));
                b.NoDrone = (byte)(drone.IsNull ? 1 : 0);
                if (!drone.IsNull && world.HasComponent<FlightState>(drone) && world.HasComponent<SimTransform>(drone))
                {
                    if (world.GetComponentRO<DroneLink>(drone).Phase != PilotPhase.Grounded) b.Flew = 1;
                    byte airborne = world.GetComponentRO<FlightState>(drone).Airborne;
                    if (b.Flew != 0 && b.PrevAirborne != 0 && airborne == 0)
                    {
                        var at = world.GetComponentRO<SimTransform>(drone).Position;
                        var c = PadCentre(world, in b.Pad);
                        b.Distance = new Vector2(at.X - c.X, at.Y - c.Y).Length();
                        b.Landed = 1;
                    }
                    b.PrevAirborne = airborne;
                }
                s.Target = b.Target; s.Value = b.Landed != 0 ? b.Distance : 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, b.Landed * 2 + b.NoDrone, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        b.NoDrone != 0 ? "no drone found for the subject (the station device he operates names none)"
                        : b.Landed != 0 ? $"landed {MarksmanshipHost.Num(b.Distance, "0.0")} m from the pad" : "not landed yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.Landed == 0) s.Score = 0f;   // not landed is not a pass
            return NodeStatus.Running;
        }

        /// <summary>The pad's centre: the area entity's position when the link names one, else the link's own centre.</summary>
        public static Vector3 PadCentre(EntityRepository w, in AreaLink pad)
        {
            var e = pad.Area.Resolve(w);
            if (!e.IsNull && w.IsAlive(e) && w.HasComponent<SimTransform>(e)) return w.GetComponentRO<SimTransform>(e).Position;
            return new Vector3(pad.Center.X, pad.Center.Y, pad.Center.Z);
        }

        [Behavior(BehaviorNames.LandingAccuracy, Params = typeof(LandingAccuracyParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.LandingAccuracy, Curated = true, Group = "Library/Objectives", ParamsType = typeof(LandingAccuracyBlackboard))]
        public static BTreeBuilder<LandingAccuracyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LandingAccuracyBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
