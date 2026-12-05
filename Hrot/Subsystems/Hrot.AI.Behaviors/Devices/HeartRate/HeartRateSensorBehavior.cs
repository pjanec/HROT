using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Hrot.AI.Behaviors.Brains;   // the StatefulAction builder extension
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.HeartRate
{
    /// <summary>
    /// ⭐ CE-4810 G-4b (marksmanship §28 G4b-2) — the heart-rate belt's state: its output (bpm) and whether it has a first value. A <c>[UnitMemory]</c> struct on the DEVICE entity (recorded, unmanaged),
    /// written ONLY by <see cref="HeartRateSensorBehavior.Tick"/>; the scenario's <c>field</c> cue reads <c>memory: HeartRateState</c>.
    /// </summary>
    [UnitMemory]
    [StructLayout(LayoutKind.Sequential)]
    public struct HeartRateState
    {
        /// <summary>The belt's output (bpm); valid when <see cref="Has"/>.</summary>
        public float Bpm;
        /// <summary>1 once the first value was set (a fake starts AT its resting target, never ramping up from 0).</summary>
        public byte Has;
    }

    /// <summary>
    /// ⭐⭐ CE-4810 G-4b (marksmanship §28; training T-10 / T-17) — THE HEART-RATE BELT's logic: ONE stateful action on the DEVICE entity, run every frame by the device tick.
    /// <para><c>Real</c> (default): the adapter's first axis (−1…1 on the wire) maps onto 40…220 bpm. <c>Fake</c>: <c>target = rest + exertion·min(speed/runSpeed,1) + stressGain·Stress.Level</c> of the man who CARRIES
    /// the belt (<see cref="DevicePoses.CarriedBy"/>), then a first-order lag of <c>tauSeconds</c> on SIM time (<c>bpm += (target − bpm)·(1 − e^(−dt/τ))</c>; a pause, dt 0, stands it still).</para>
    /// <para>⭐ The parallel rule: it writes ONLY its own entity (memory, panel); it READS the carrier's <c>SimVelocity</c> and <c>Stress</c> as tick-start reads (declared in <c>BrainReads</c>). 0 B per tick.</para>
    /// </summary>
    public static class HeartRateSensorBehavior
    {
        /// <summary>The panel slot of the output (the type's <c>Outputs</c> row "HeartRate" and its BPM element).</summary>
        public const int ValueBpm = 0;

        [StructLayout(LayoutKind.Sequential)]
        public struct HeartRateParams
        {
            /// <summary>1 = Fake (synthetic from the carrier), 0 = Real (the adapter's axis).</summary>
            public byte Fake;
            public float Rest, Exertion, RunSpeed, StressGain, TauSeconds;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HeartRateWork { public uint Ticks; }   // ⛔ reserved, always 0 (S1e-3)

        [StructLayout(LayoutKind.Sequential)]
        public struct HeartRateBlackboard
        {
            public HeartRateParams Params;
            public HeartRateWork Work;
        }

        [BehaviorResolver(BehaviorNames.DeviceHeartRate)]
        public static void Resolve(in HeartRateSensorParamsJsonDto authored, ref HeartRateBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params.Fake = string.Equals(authored.Source, "Fake", StringComparison.OrdinalIgnoreCase) ? (byte)1 : (byte)0;
            block.Params.Rest = authored.Rest > 0f ? authored.Rest : HeartRateSensorParamsJsonDto.DefaultRest;
            block.Params.Exertion = authored.Exertion > 0f ? authored.Exertion : HeartRateSensorParamsJsonDto.DefaultExertion;
            block.Params.RunSpeed = authored.RunSpeed > 0f ? authored.RunSpeed : HeartRateSensorParamsJsonDto.DefaultRunSpeed;
            block.Params.StressGain = authored.StressGain > 0f ? authored.StressGain : HeartRateSensorParamsJsonDto.DefaultStressGain;
            block.Params.TauSeconds = authored.TauSeconds > 0f ? authored.TauSeconds : HeartRateSensorParamsJsonDto.DefaultTauSeconds;
        }

        /// <summary>The params check: <c>source</c> is Real or Fake; the numbers are not negative and the lag is above 0.</summary>
        [BehaviorValidator(BehaviorNames.DeviceHeartRate)]
        public static IEnumerable<string> Validate(string json)
        {
            HeartRateSensorParamsJsonDto dto;
            try { dto = System.Text.Json.JsonSerializer.Deserialize<HeartRateSensorParamsJsonDto>(json, BehaviorParams.JsonOptions); }
            catch (System.Text.Json.JsonException ex) { return new[] { $"params are not valid JSON — {ex.Message}" }; }
            var problems = new List<string>();
            if (dto.Source != null && !string.Equals(dto.Source, "Real", StringComparison.OrdinalIgnoreCase) && !string.Equals(dto.Source, "Fake", StringComparison.OrdinalIgnoreCase))
                problems.Add($"source '{dto.Source}' is neither Real nor Fake");
            if (dto.Rest < 0f || dto.Exertion < 0f || dto.RunSpeed < 0f || dto.StressGain < 0f || dto.TauSeconds < 0f) problems.Add("rest, exertion, runSpeed, stressGain and tauSeconds may not be negative");
            return problems;
        }

        // ⛔ Offered to nothing but a device: Requires DeviceInfo.
        [Behavior(BehaviorNames.DeviceHeartRate, Params = typeof(HeartRateSensorParamsJsonDto), Requires = new[] { typeof(DeviceInfo) },
                  Description = "A device's logic: the heart-rate belt — real (the adapter's axis) or fake (from the carrier's speed and stress); run by the device tick, never assigned.")]
        [BTreeDefinition(BehaviorNames.DeviceHeartRate, Curated = true, Group = "Library/Devices", ParamsType = typeof(HeartRateBlackboard))]
        public static BTreeBuilder<HeartRateBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<HeartRateBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.Work, Tick);

        /// <summary>The fake's target (bpm) for a carrier at <paramref name="speed"/> m/s with stress <paramref name="stress"/> (0…1) — the ONE formula, also what the rails and the derived curve use.</summary>
        public static float Target(in HeartRateParams p, float speed, float stress)
            => p.Rest + p.Exertion * Math.Min(Math.Max(speed, 0f) / p.RunSpeed, 1f) + p.StressGain * Math.Clamp(stress, 0f, 1f);

        /// <summary>One tick of the belt. Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Tick(ref HeartRateParams p, ref HeartRateWork ws, Entity self, EntityRepository world)
        {
            ref var st = ref UnitMemory.Ref<HeartRateState>(world, self);
            if (p.Fake != 0)
            {
                var man = DevicePoses.CarriedBy(world, self);
                float speed = 0f, stress = 0f;
                if (!man.IsNull)
                {
                    if (world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(man))
                    {
                        var v = world.GetComponentRO<SimVelocity>(man).Linear;
                        speed = MathF.Sqrt(v.X * v.X + v.Y * v.Y);   // ground speed: X,Y is the horizontal plane (Z up)
                    }
                    if (world.IsComponentTypeRegistered<Stress>() && world.HasComponent<Stress>(man)) stress = world.GetComponentRO<Stress>(man).Level;
                }
                float target = Target(in p, speed, stress);
                if (st.Has == 0) { st.Bpm = target; st.Has = 1; }
                else
                {
                    float dt = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().DeltaTime : 0f;
                    if (dt > 0f) st.Bpm += (target - st.Bpm) * (1f - MathF.Exp(-dt / p.TauSeconds));
                }
            }
            else if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                float axis = Math.Clamp(world.GetComponentRO<DeviceInput>(self).Control.Axes[0], -1f, 1f);
                st.Bpm = HeartRateSensorParamsJsonDto.MinBpm + (axis + 1f) * 0.5f * (HeartRateSensorParamsJsonDto.MaxBpm - HeartRateSensorParamsJsonDto.MinBpm);
                st.Has = 1;
            }
            Write(world, self, in st);
            DeviceLooks.Follow(world, self, 0f);
            return NodeStatus.Running;
        }

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static void Write(EntityRepository world, Entity self, in HeartRateState st)
        {
            if (!world.IsComponentTypeRegistered<DevicePanel>()) return;
            var panel = new DevicePanel();
            panel.LampBits = st.Has != 0 ? 1u : 0u;
            panel.Values[ValueBpm] = st.Has != 0 ? MathF.Round(st.Bpm * 10f) / 10f : 0f;   // 0.1 bpm: the panel's write-on-change then settles
            Span<char> text = stackalloc char[16];
            int len;
            if (st.Has != 0 && ((int)MathF.Round(st.Bpm)).TryFormat(text, out len, default, Invariant)) { text[len++] = ' '; text[len++] = 'b'; text[len++] = 'p'; text[len++] = 'm'; }
            else { text[0] = '—'; len = 1; }
            panel.Text[0] = new FixedString32(text[..len]);
            DevicePanels.Write(world, self, in panel);
        }
    }
}
