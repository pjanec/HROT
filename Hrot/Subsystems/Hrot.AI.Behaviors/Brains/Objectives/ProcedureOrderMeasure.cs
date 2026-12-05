using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Devices.FireControlUnit;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ FC-9 (CE-4824; docs/designs/training/DESIGN_Fire_Control_Training.md §3 / §11.2 FC-Q9, approved) — <c>ProcedureOrder</c>: did the trainee work a fire-control device in its procedure's order? It judges what he DID, from the console's RECORDED press
    /// counters (<c>DeviceInput.Control.Presses</c>, the one counters every device keeps, read through <see cref="DevicePressReader"/>) against the SIM clock — no new component, no new record. Steps in the authored (default) order: ① POWER ② ARM — no earlier than the self-test's end (POWER's
    /// press + the device TYPE's <c>DeviceDefDto.TestSeconds</c>, 3 s when the type states none, as the unit itself resolves it) ③ FIRE — after an ARM press. The FIRST press of each step is judged; a step pressed out of order stays an order error even if a later press succeeds (a refused ARM leaves no
    /// state, only the press). Value = steps taken in order ÷ steps taken (0…1); nothing pressed yet ⇒ no value (Score 0), never a 1 that reads as perfect. Higher is better, default target 1. The console is the one the subject's men operate (<see cref="DeviceOperators"/>).
    /// ⚠ Press times are the tick that SAW the counter move (the measure's evaluation), so a press is judged at most one evaluation late — never early.
    /// </summary>
    public static class ProcedureOrderHost
    {
        public const byte Power = 1, Arm = 2, Fire = 4, PowerBad = 8, ArmBad = 16, FireBad = 32;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public float Target; public float ShownValue; public int ShownN;
            public DevicePressTracker Tracker; public Entity Console;
            public double PowerAt; public float ArmEarlyBy; public byte Flags;
        }

        public static Block From(in ObjectiveCommon common, float? target, float defaultTarget)
            => new() { Common = ObjectiveCommonBlock.From(in common), Target = target ?? defaultTarget, ShownValue = float.NaN };

        [ThreadStatic] private static List<Entity>? t_men;
        [ThreadStatic] private static EntityRepository? t_world;
        [ThreadStatic] private static EntityQuery? t_consoles;

        /// <summary>The fire-control device one of <paramref name="men"/> operates (the first), else Null.</summary>
        private static Entity ConsoleOf(EntityRepository world, List<Entity> men)
        {
            if (!world.IsComponentTypeRegistered<FireControl>()) return Entity.Null;
            if (!ReferenceEquals(world, t_world) || t_consoles is null) { t_world = world; t_consoles = world.Query().With<FireControl>().With<DeviceInput>().Build(); }
            foreach (var d in t_consoles)
            {
                var op = DeviceOperators.OperatorOf(world, d);
                for (int i = 0; i < men.Count; i++) if (men[i] == op) return d;
            }
            return Entity.Null;
        }

        /// <summary>The state machine, one evaluation: <paramref name="moved"/> = presses per channel since the last one, <paramref name="now"/> the sim time, <paramref name="testSeconds"/> the self-test's length. A rail drives it directly.</summary>
        public static void Step(ref Block b, ReadOnlySpan<int> moved, double now, float testSeconds)
        {
            if (moved[ControlUnitChannels.Power] > 0 && (b.Flags & Power) == 0)
            {
                b.Flags |= Power; b.PowerAt = now;
                if ((b.Flags & (Arm | Fire)) != 0) b.Flags |= PowerBad;   // powered up AFTER arming or firing
            }
            if (moved[ControlUnitChannels.Arm] > 0 && (b.Flags & Arm) == 0)
            {
                b.Flags |= Arm;
                double testEnds = b.PowerAt + testSeconds;
                if ((b.Flags & Power) == 0) b.Flags |= ArmBad;                                      // never powered
                else if (now < testEnds) { b.Flags |= ArmBad; b.ArmEarlyBy = (float)(testEnds - now); }   // before the self-test ended
            }
            if (moved[ControlUnitChannels.Fire] > 0 && (b.Flags & Fire) == 0)
            {
                bool armedBefore = (b.Flags & Arm) != 0;
                b.Flags |= Fire;
                if (!armedBefore) b.Flags |= FireBad;                                              // fired before any ARM press
            }
        }

        /// <summary>Steps taken, and of them in order.</summary>
        public static int Taken(byte flags) => ((flags & Power) != 0 ? 1 : 0) + ((flags & Arm) != 0 ? 1 : 0) + ((flags & Fire) != 0 ? 1 : 0);
        public static int Bad(byte flags) => ((flags & PowerBad) != 0 ? 1 : 0) + ((flags & ArmBad) != 0 ? 1 : 0) + ((flags & FireBad) != 0 ? 1 : 0);

        public static NodeStatus Run(string kind, ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.ShownValue = float.NaN; b.Flags = 0; b.Console = Entity.Null; b.ArmEarlyBy = 0f; b.Tracker = default; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var men = t_men ??= new List<Entity>();
                men.Clear();
                ObjectiveCensus.MenOf(world, b.Common.Subject.Resolve(world), men);
                var console = ConsoleOf(world, men);
                if (!console.IsNull)
                {
                    if (console != b.Console) { b.Console = console; b.Tracker = default; }   // a new device: its counters re-base (no press fires)
                    Span<int> moved = stackalloc int[DevicePresses.Count];
                    DevicePressReader.Read(world, console, ref b.Tracker, moved);
                    float test = DeviceTypes.Of(world, console)?.TestSeconds ?? 3f;
                    Step(ref b, moved, f.Now, test);
                }
                int taken = Taken(b.Flags);
                float? v = taken > 0 ? (taken - Bad(b.Flags)) / (float)taken : null;
                s.Target = b.Target; s.Value = v ?? 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, taken, in s))
                    ObjectiveHost.Settle(ref s, kind, ObjectiveState.Active, Reason(in b, v, taken), f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: false);
            if (b.ShownN == 0) s.Score = 0f;   // nothing pressed is not a pass
            return NodeStatus.Running;
        }

        private static string Reason(in Block b, float? v, int taken)
        {
            if (v is null) return "no procedure step taken yet";
            string head = $"{taken - Bad(b.Flags)} of {taken} procedure step(s) in order";
            if ((b.Flags & ArmBad) != 0) return head + ((b.Flags & Power) == 0 ? "; ARM pressed before POWER" : $"; ARM pressed {MarksmanshipHost.Num(b.ArmEarlyBy, "0.##")} s before the self-test ended");
            if ((b.Flags & FireBad) != 0) return head + "; FIRE pressed before ARM";
            if ((b.Flags & PowerBad) != 0) return head + "; POWER pressed after ARM or FIRE";
            return head;
        }
    }

    public static class ProcedureOrderBehavior
    {
        public const string Kind = BehaviorNames.ProcedureOrder;
        [StructLayout(LayoutKind.Sequential)] public struct ProcedureOrderBlackboard { public ProcedureOrderHost.Block Block; }
        [BehaviorResolver(BehaviorNames.ProcedureOrder)] public static void Resolve(in ProcedureOrderParamsJsonDto a, ref ProcedureOrderBlackboard bb, EntityRepository w, Entity self) => bb.Block = ProcedureOrderHost.From(in a.Common, a.Target, 1f);
        [SharedAiAction] public static NodeStatus Tick(ref ProcedureOrderHost.Block b, Entity self, EntityRepository world) => ProcedureOrderHost.Run(Kind, ref b, self, world);
        [Behavior(BehaviorNames.ProcedureOrder, Params = typeof(ProcedureOrderParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.ProcedureOrder, Curated = true, Group = "Library/Objectives", ParamsType = typeof(ProcedureOrderBlackboard))]
        public static BTreeBuilder<ProcedureOrderBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<ProcedureOrderBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
