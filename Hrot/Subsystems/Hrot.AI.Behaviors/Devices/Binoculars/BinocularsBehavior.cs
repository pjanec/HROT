using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Hrot.AI.Behaviors.Brains;   // the StatefulAction builder extension
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.Binoculars
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices S1d-3 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 D-42 / D-75, §3.1 D-8 / D-57, §3.5) — THE BINOCULARS' logic:
    /// ONE stateful action on the DEVICE entity, run every frame (paused or not) by the device tick, started from <c>DeviceInfo.Behavior</c> and
    /// restarted if it ever ends. Its state is <see cref="BinocularsState"/> (unit memory).
    /// <para>Each tick: ① the PRESSES (the one reader, <see cref="DevicePressReader"/> — re-based on a new operator epoch, R7-11); ② ZOOM IN / OUT step
    /// the zoom (clamped); ③ its own <see cref="DevicePose"/>: it points where its operator looks (the frame's orientation, R5-13) and a view bound to it
    /// shows the step's field of view (<see cref="BinocularsZoom.FovDegrees"/>) — written on change (<see cref="DeviceLooks.Follow"/>).</para>
    /// <para>⭐ SD-S5b (D-119): ④ a target a linked device SENT (its inbox) is copied into its memory — the HUD's slew cue.</para>
    /// <para>⭐ The parallel rule: it writes ONLY its own entity. ⭐ Pause (R-4300): a press still steps the zoom — the device's own state. 0 B per tick.
    /// ⚠ What it does NOT do: raise the held binoculars — that is the BODY's brain (<c>OperatorControlBehavior</c>, D-63), reading the frame's
    /// <c>Viewed</c>; the device never writes its carrier.</para>
    /// </summary>
    public static class BinocularsBehavior
    {
        /// <summary>⭐ CE-4735 — the step whose magnification is <paramref name="zoom"/> (0 or none matching ⇒ the default step).</summary>
        public static int StepOf(float zoom)
        {
            var steps = BinocularsZoom.Steps;
            for (int i = 0; i < steps.Length; i++) if (steps[i] == zoom) return i;
            return BinocularsZoom.DefaultStep;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BinocularsParams
        {
            /// <summary>⭐ CE-4735 — the magnification it starts at (its params' <c>zoom</c>); 0 = the default step.</summary>
            public float StartZoom;
            /// <summary>⭐ user `2026-11-30` — its params' <c>sensors</c>: the modes THESE binoculars have (<see cref="SensorSet.FromType"/> = the type's).</summary>
            public SensorSet Sensors;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BinocularsWork
        {
            /// <summary>⛔ Reserved, always 0 — S1e-3 (dv-replay-hud): a device counts NOTHING per frame. It ticks every frame, paused or not, so a frame
            /// counter made its recorded memory depend on how many frames a sim instant had (the H5 review and the run after it differed).</summary>
            public uint Ticks;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BinocularsBlackboard
        {
            public BinocularsParams Params;
            public BinocularsWork Work;
        }

        [BehaviorResolver(BehaviorNames.DeviceBinoculars)]
        public static void Resolve(in BinocularsParamsJsonDto authored, ref BinocularsBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params.StartZoom = authored.Zoom;   // ⭐ CE-4735 — its params (DeviceParams), validated before it was made
            block.Params.Sensors = authored.Sensors;   // ⭐ user 2026-11-30 — the sensor modes THESE binoculars have
        }

        /// <summary>⭐ CE-4735 (training §19 TST-14) — the binoculars' params check: <c>zoom</c> absent / 0 or one of its steps, else the sentence naming the steps.</summary>
        [BehaviorValidator(BehaviorNames.DeviceBinoculars)]
        public static IEnumerable<string> Validate(string json)
        {
            BinocularsParamsJsonDto dto;
            try { dto = System.Text.Json.JsonSerializer.Deserialize<BinocularsParamsJsonDto>(json, BehaviorParams.JsonOptions); }
            catch (System.Text.Json.JsonException ex) { return new[] { $"params are not valid JSON — {ex.Message}" }; }
            if (dto.Zoom == 0f) return Array.Empty<string>();
            foreach (float step in BinocularsZoom.Steps) if (step == dto.Zoom) return Array.Empty<string>();
            var allowed = new List<string>();
            foreach (float step in BinocularsZoom.Steps) allowed.Add(step.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            return new[] { $"zoom {dto.Zoom.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} is not one of the binoculars' magnifications: {string.Join(", ", allowed)}" };
        }

        // ⛔ Offered to nothing but a device: Requires DeviceInfo (BehaviorFit's AND), so no unit's task picker lists it.
        [Behavior(BehaviorNames.DeviceBinoculars, Params = typeof(BinocularsParamsJsonDto), Requires = new[] { typeof(DeviceInfo) },
                  Description = "A device's logic: the binoculars (run by the device tick, never assigned).")]
        [BTreeDefinition(BehaviorNames.DeviceBinoculars, Curated = true, Group = "Library/Devices", ParamsType = typeof(BinocularsBlackboard))]
        public static BTreeBuilder<BinocularsBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<BinocularsBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.Work, Tick);

        /// <summary>One tick of the binoculars (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Tick(ref BinocularsParams p, ref BinocularsWork ws, Entity self, EntityRepository world)
        {
            ref var st = ref UnitMemory.Ref<BinocularsState>(world, self);
            if (st.Ready == 0 || st.StartZoom != p.StartZoom) { st.Zoom = (byte)StepOf(p.StartZoom); st.StartZoom = p.StartZoom; st.Ready = 1; }   // ⭐ CE-6672 — new params set the step again
            Span<int> moved = stackalloc int[BinocularsChannels.Count];
            DevicePressReader.Read(world, self, ref st.Presses, moved);
            int top = BinocularsZoom.Steps.Length - 1;
            int zoom = st.Zoom + moved[BinocularsChannels.ZoomIn] - moved[BinocularsChannels.ZoomOut];
            st.Zoom = (byte)Math.Clamp(zoom, 0, top);
            // ⭐⭐ SD-S5b (D-119) — a TARGET from a linked device: the newest message of its inbox (filed by the device tick's ingest, one tick after the send) copied
            //   into its own memory — the HUD draws the slew cue from it. Self only; a repeat (the same sender's seq) is dropped (R3-10).
            while (DeviceMessages.TryTake(world, self, Contracts.TargetLocation.Kind, ref st.Messages, out Contracts.TargetLocation target, out var from))
            { st.Target = target; st.TargetFrom = from; st.HasTarget = 1; }
            DeviceLooks.Follow(world, self, BinocularsZoom.FovDegrees(st.Zoom));
            DeviceSensors.Follow(world, self, moved, p.Sensors);   // ⭐ CE-11081 — its optic's sensor mode: SENSOR steps DAY ⇄ THERMAL (the type's modes; a type with none is untouched)
            return NodeStatus.Running;
        }
    }
}
