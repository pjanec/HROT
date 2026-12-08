using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Hrot.AI.Behaviors.Brains;   // the StatefulAction builder extension
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.Rifle
{
    /// <summary>⭐ SD-S7 R-1 — the rifle device's channels, pinned to the TKB 649 element names (<c>DeviceTkbTypesTests</c>): buttons TRIGGER, CHARGE, switches MODE, MAG.</summary>
    public static class RifleChannels
    {
        public const int Trigger = 0;
        /// <summary>⭐ CE-4644 (weapons malfunctions WS-4) — the CHARGE button (the replica's charging handle): its press clears a <c>weapon.stoppage</c>.</summary>
        public const int Charge = 1;
        public const int Count = 2;
        public const int SwitchMode = 0;
        /// <summary>⭐ R-3 (D-200) — the MAG switch: position 0 = a magazine IN (a fresh device is loaded), 1 = OUT; out → in is a magazine inserted.</summary>
        public const int SwitchMag = 1;
    }

    /// <summary>
    /// ⭐ SD-S7 R-1 — the rifle device's own memory (<c>memory: RifleState</c> in a scenario's field cue). Written ONLY by <see cref="RifleBehavior.Tick"/> (the parallel rule).
    /// <para>⭐ Steadiness is a sim-time EXPONENTIAL estimate (time constant <see cref="RifleBehavior.SteadinessSeconds"/>): a running mean bore direction and the running mean of the
    /// squared angle from it — no history buffer, 0 B, and a pause (dt 0) stands it still.</para>
    /// </summary>
    [UnitMemory]
    [StructLayout(LayoutKind.Sequential)]
    public struct RifleState
    {
        /// <summary>The MODE lever (<see cref="RifleModes"/>).</summary>
        public byte Mode;
        /// <summary>1 once the steadiness estimate has a first bore direction.</summary>
        public byte HasMean;
        /// <summary>1 while the trigger is held (any mode) — the HUD's lit chip.</summary>
        public byte TriggerHeld;
        /// <summary>⭐ R-3 — 1 while the magazine is OUT (the MAG switch at 1): a trigger press is refused (no magazine).</summary>
        public byte MagOut;
        /// <summary>The presses the lever let through (SINGLE / AUTO on a live frame) — the HUD's SHOTS and <see cref="WeaponDeviceAim.Seq"/>.</summary>
        public uint Shots;
        /// <summary>Trigger presses REFUSED: on SAFE, or in a pause (DCP-3: a world effect is refused there).</summary>
        public uint Refused;
        /// <summary>⭐ D-190 — the bore line's angular spread (mils) over about the last second; and at the last let-through press.</summary>
        public float Steadiness, ShotSteadiness;
        /// <summary>The running mean squared angle (mil²) and the running mean bore direction (world, unit).</summary>
        public float SpreadSq;
        public Vector3 MeanDir;
        public DevicePressTracker Presses;
        /// <summary>⭐ R-3 — the magazines inserted (out → in): <see cref="WeaponDeviceAim.ReloadSeq"/>.</summary>
        public uint Reloads;
    }

    /// <summary>
    /// ⭐⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-185 / D-186 / D-190 / D-196 / D-198, DCP-3) — THE RIFLE DEVICE's logic: ONE stateful
    /// action on the DEVICE entity, run every frame (paused or not) by the device tick. Its state is <see cref="RifleState"/>.
    /// <para>Each tick: ① the PRESSES (<see cref="DevicePressReader"/>); ② the MODE lever from its switch (SAFE · SINGLE · AUTO — a fresh device is SAFE); ③ the TRIGGER — each press
    /// the lever lets through on a LIVE frame steps <see cref="WeaponDeviceAim.Seq"/> (one round each); SAFE fires nothing, and a press in a PAUSE is refused (DCP-3, never fired at
    /// resume); held on AUTO on a live frame ⇒ <see cref="WeaponDeviceAim.Held"/>; ④ the look → its pose (<see cref="DeviceLooks.Follow"/> — the bore line); ⑤ STEADINESS from its world
    /// bore line (D-190); ⑥ <see cref="WeaponDeviceAim"/> on ITSELF, on change. ⛔ It never writes the weapon (D-186): the man's brain reads this and fires.</para>
    /// <para>⭐ The parallel rule: it writes ONLY its own entity. 0 B per steady tick (R-2084).</para>
    /// </summary>
    public static class RifleBehavior
    {
        /// <summary>D-190 — the steadiness WINDOW (sim s): "over the last second". The exponential estimate's time constant is a third of it, so ~95 % of its weight is the last
        /// second. 📌 Measured (dv-rifle-crosshair): a 1 s time constant still held the aim's slew onto the target 3.5 s later (tens of mils on a still rifle).</summary>
        public const float SteadinessSeconds = 1f;
        private const float SteadinessTau = SteadinessSeconds / 3f;
        /// <summary>Mils per radian (the NATO mil: 6400 to the circle).</summary>
        public const float MilsPerRadian = 6400f / (2f * MathF.PI);

        [StructLayout(LayoutKind.Sequential)]
        public struct RifleParams
        {
            /// <summary>⭐ CE-3511 (RW-S2, M-4) — the replica's sight height above its bore (m), from its params; published on <see cref="WeaponDeviceAim.SightHeightM"/>.</summary>
            public float SightHeightM;
            /// <summary>⭐ CE-3512 (RW-8, R-7) — the weapon's <c>FireModes</c> flags (0 = every mode), from its params: a lever position the weapon lacks reads SAFE.</summary>
            public int FireModes;
            /// <summary>⭐ CE-4644 (WS-3 / WS-7) — the chance per let-through round that the device starts a stoppage on itself (0 = never), from its params.</summary>
            public float StoppageChance;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RifleWork
        {
            /// <summary>⛔ Reserved, always 0 — a device counts NOTHING per frame (S1e-3).</summary>
            public uint Ticks;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RifleBlackboard
        {
            public RifleParams Params;
            public RifleWork Work;
        }

        [BehaviorResolver(BehaviorNames.DeviceRifle)]
        public static void Resolve(in RifleParamsJsonDto authored, ref RifleBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params.SightHeightM = authored.SightHeightM;   // ⭐ CE-3511 — its params (DeviceParams), validated before it was made
            block.Params.FireModes = authored.FireModes;         // ⭐ CE-3512 — the weapon's modes, written by the deploy server
            block.Params.StoppageChance = authored.StoppageChance;   // ⭐ CE-4644 — the natural stoppage chance per round (0 = never)
        }

        /// <summary>⭐ CE-3511 (training §22 RW-S2) — the weapon device's params check: <c>sightHeightM</c> within 0…<see cref="RifleParamsJsonDto.MaxSightHeightM"/> m.</summary>
        [BehaviorValidator(BehaviorNames.DeviceRifle)]
        public static IEnumerable<string> Validate(string json)
        {
            RifleParamsJsonDto dto;
            try { dto = System.Text.Json.JsonSerializer.Deserialize<RifleParamsJsonDto>(json, BehaviorParams.JsonOptions); }
            catch (System.Text.Json.JsonException ex) { return new[] { $"params are not valid JSON — {ex.Message}" }; }
            var problems = new List<string>();
            if (dto.SightHeightM is not (>= 0f and <= RifleParamsJsonDto.MaxSightHeightM))
                problems.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"sightHeightM {dto.SightHeightM} is outside 0…{RifleParamsJsonDto.MaxSightHeightM} m"));
            if (dto.FireModes is < 0 or > RifleParamsJsonDto.MaxFireModes) problems.Add($"fireModes {dto.FireModes} is outside 0…{RifleParamsJsonDto.MaxFireModes}");
            if (dto.StoppageChance is not (>= 0f and <= RifleParamsJsonDto.MaxStoppageChance))
                problems.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"stoppageChance {dto.StoppageChance} is outside 0…{RifleParamsJsonDto.MaxStoppageChance}"));
            return problems;
        }

        // ⛔ Offered to nothing but a device: Requires DeviceInfo (BehaviorFit's AND), so no unit's task picker lists it.
        [Behavior(BehaviorNames.DeviceRifle, Params = typeof(RifleParamsJsonDto), Requires = new[] { typeof(DeviceInfo) },
                  Description = "A device's logic: a trainee's rifle — its trigger and MODE lever, fired by the man's brain (run by the device tick, never assigned).")]
        [BTreeDefinition(BehaviorNames.DeviceRifle, Curated = true, Group = "Library/Devices", ParamsType = typeof(RifleBlackboard))]
        public static BTreeBuilder<RifleBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<RifleBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.Work, Tick);

        /// <summary>One tick of the rifle device (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Tick(ref RifleParams p, ref RifleWork ws, Entity self, EntityRepository world)
        {
            ref var st = ref UnitMemory.Ref<RifleState>(world, self);
            Span<int> moved = stackalloc int[RifleChannels.Count];
            DevicePressReader.Read(world, self, ref st.Presses, moved);   // ① (re-based on a new operator epoch, R7-11)
            bool live = Fdp.Toolkit.Replication.Attributes.FormAttributes.TimeAdvances(world);

            // ② the MODE lever — its switch position (device-local: steps in a pause too)
            bool held = false;
            if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                ref readonly var c = ref world.GetComponentRO<DeviceInput>(self).Control;
                st.Mode = (byte)(c.Switches[RifleChannels.SwitchMode] % RifleModes.Positions);
                held = (c.Held & (1 << RifleChannels.Trigger)) != 0;
                // ⭐ R-3 (D-200) — the MAG switch: out → in is a magazine inserted (device-local: it steps in a pause too; the reload itself runs on sim time)
                byte magOut = (byte)(c.Switches[RifleChannels.SwitchMag] % 2);
                if (st.MagOut == 1 && magOut == 0) st.Reloads++;
                st.MagOut = magOut;
            }
            st.TriggerHeld = held ? (byte)1 : (byte)0;

            // ⭐ CE-3512 (RW-8, R-7) — the EFFECTIVE mode: a lever position whose flag the weapon's FireModes lacks reads SAFE (SAFE itself is always allowed); RifleState.Mode keeps the lever
            byte effective = EffectiveMode(st.Mode, p.FireModes);

            // ④ the look → the pose (the bore line); ⑤ steadiness from the WORLD bore line, on sim time
            DeviceLooks.Follow(world, self, 0f);
            Steady(ref st, world, self);
            if (live) SampleAim(world, self);   // ⭐ B-3 (CE-4799) — the device's own ring of aim samples, 7 a second of SIM time

            // ③ the TRIGGER — SAFE fires nothing; a press in a pause is refused (DCP-3), never fired at resume
            // ⭐ CE-4644 (weapons malfunctions WS-2) — a STOPPAGE on this device: ONE read of its own registry; a CHARGE press ends it Cleared (before the trigger is read, so the same frame's
            //   press is let through), a TRIGGER press while it stands is REFUSED (never stepped ⇒ no round is asked of the man's brain); a natural draw may start one after a let-through round.
            bool stopped = StoppageActive(world, self);
            int presses = moved[RifleChannels.Trigger];
            if (stopped && moved[RifleChannels.Charge] > 0) stopped = !ClearStoppage(world, self);
            if (presses > 0)
            {
                if (effective == RifleModes.Safe || !live || st.MagOut != 0 || stopped) st.Refused += (uint)presses;   // ⭐ R-3 — no magazine, no round; ⭐ CE-3512 — a position the weapon lacks reads SAFE; ⭐ CE-4644 — a stoppage
                else
                {
                    st.Shots += (uint)presses; st.ShotSteadiness = st.Steadiness;
                    if (p.StoppageChance > 0f && DrawsStoppage(p.StoppageChance, self, st.Shots, presses)) stopped = StartNaturalStoppage(world, self);
                }
            }

            // ⑥ what it asks of the weapon, on ITSELF, on change
            Write(world, self, new WeaponDeviceAim
            {
                Seq = st.Shots, Mode = effective, Held = held && live && effective == RifleModes.Auto && st.MagOut == 0 && !stopped ? (byte)1 : (byte)0,
                Steadiness = st.Steadiness, ShotSteadiness = st.ShotSteadiness, ReloadSeq = st.Reloads, SightHeightM = p.SightHeightM,
            });
            return NodeStatus.Running;
        }

        /// <summary>⭐ CE-4644 — the salt of the natural stoppage's per-round draw (a call site's own: two sites on one entity never share a number).</summary>
        private const int StoppageSalt = 0x57_0991;

        /// <summary>⭐ CE-4644 — is a <c>weapon.stoppage</c> Active on this device's OWN registry? (own entity only — the parallel rule; 0 B)</summary>
        private static bool StoppageActive(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() && world.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(self)
               && Fdp.Toolkit.Malfunctions.MalfunctionOps.IsActive(in world.GetComponentRO<Fdp.Toolkit.Malfunctions.Malfunctions>(self), Fdp.Toolkit.Malfunctions.WeaponMalfunctions.Stoppage);

        /// <summary>⭐ CE-4644 (WS-4) — the CHARGE drill: ends the newest stoppage row <see cref="Fdp.Toolkit.Malfunctions.MalfunctionExit.Cleared"/> on the device's own registry; true when one ended.</summary>
        private static bool ClearStoppage(EntityRepository world, Entity self)
        {
            ref var m = ref world.GetComponentRW<Fdp.Toolkit.Malfunctions.Malfunctions>(self);
            return Fdp.Toolkit.Malfunctions.MalfunctionOps.End(ref m, Fdp.Toolkit.Malfunctions.WeaponMalfunctions.Stoppage, Fdp.Toolkit.Malfunctions.MalfunctionExit.Cleared, NowOf(world));
        }

        private static double NowOf(EntityRepository world) => world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;

        /// <summary>⭐ CE-4644 (WS-3) — the natural draw for the rounds just let through: one draw per round from a per-DEVICE, per-round seed (<see cref="Fdp.Toolkit.Determinism.SimRng"/> with the run
        /// seed — never a shared <c>Random</c>), so the same run jams on the same round. A chance of 1 always hits, 0 never.</summary>
        public static bool DrawsStoppage(float chance, Entity self, uint shots, int rounds)
        {
            for (int i = 0; i < rounds; i++)
            {
                var rng = Fdp.Toolkit.Determinism.SimRng.FromSim(self.Index, StoppageSalt ^ unchecked((int)((shots - (uint)(rounds - 1 - i)) * 7919u)), 0f);
                if (rng.NextSingle() < chance) return true;
            }
            return false;
        }

        /// <summary>⭐ CE-4644 (WS-3) — the device starts a stoppage on ITSELF (<c>Source</c> Natural) when its TKB type lists the kind and none stands; the row is made by the one shared
        /// <see cref="Fdp.Toolkit.Malfunctions.MalfunctionOps.StartRow"/>, with the type's own expected outcome and standard. True when a stoppage now stands.</summary>
        private static bool StartNaturalStoppage(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() || !world.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(self)
                || !world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>() || !world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(self)) return false;
            long type = world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(self).TkbType.Value;
            if (!Fdp.Toolkit.Malfunctions.MalfunctionCatalog.Of(world).TryGet(type, Fdp.Toolkit.Malfunctions.WeaponMalfunctions.Stoppage, out var s)) return false;   // not in this type's list: no natural row either
            ref var m = ref world.GetComponentRW<Fdp.Toolkit.Malfunctions.Malfunctions>(self);
            return Fdp.Toolkit.Malfunctions.MalfunctionOps.StartRow(ref m, Fdp.Toolkit.Malfunctions.WeaponMalfunctions.Stoppage, 0u, Fdp.Toolkit.Malfunctions.MalfunctionSource.Natural,
                       s.Expected, s.SeverityMax, s.WithinSeconds, NowOf(world), 0d, out _) == Fdp.Toolkit.Malfunctions.MalfunctionStep.Applied;
        }

        /// <summary>⭐ CE-3512 (RW-8) — the lever position as the WEAPON takes it: SINGLE needs <c>Semi</c>, AUTO needs <c>Auto</c> (<paramref name="fireModes"/> 0 = every mode); else SAFE.</summary>
        public static byte EffectiveMode(byte lever, int fireModes)
        {
            if (fireModes == 0) return lever;
            var m = (Fdp.Toolkit.Tkb.Domain.FireModes)fireModes;
            return lever switch
            {
                RifleModes.Single => (m & Fdp.Toolkit.Tkb.Domain.FireModes.FireSemi) != 0 ? lever : RifleModes.Safe,
                RifleModes.Auto => (m & Fdp.Toolkit.Tkb.Domain.FireModes.FireAuto) != 0 ? lever : RifleModes.Safe,
                _ => lever,
            };
        }

        /// <summary>⭐ D-190 — the exponential spread of the world bore line (mils) on sim time: a paused frame (dt 0) changes nothing.
        /// <para>⭐ The parallel rule: the bore's world ROTATION from the device's OWN components only — its placed <see cref="SimTransform"/> (the engine places a carried item at its
        /// carrier's station, his heading) ∘ its <see cref="DevicePose"/> — never <see cref="DevicePoses.TryWorld"/>, whose eye position reads the CARRIER's stance and health.
        /// 📌 Measured: TryWorld here threw <c>ParallelReadCheck</c> (Health on the man) under <c>HROT_READ_CHECK=1</c> in dv-rifle-crosshair.</para></summary>
        private static void Steady(ref RifleState st, EntityRepository world, Entity self)
        {
            if (!world.HasComponent<SimTransform>(self)) return;
            var rot = world.GetComponentRO<SimTransform>(self).Rotation;
            if (world.IsComponentTypeRegistered<DevicePose>() && world.HasComponent<DevicePose>(self))
            {
                var o = world.GetComponentRO<DevicePose>(self).Orientation;
                rot = rot * (o == default ? Quaternion.Identity : o);
            }
            var dir = Vector3.Transform(Vector3.UnitX, rot);
            if (dir.LengthSquared() < 1e-6f) return;
            dir = Vector3.Normalize(dir);
            if (st.HasMean == 0) { st.MeanDir = dir; st.SpreadSq = 0f; st.Steadiness = 0f; st.HasMean = 1; return; }
            float dt = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().DeltaTime : 0f;
            if (dt <= 0f) return;
            float a = 1f - MathF.Exp(-dt / SteadinessTau);
            float angle = MathF.Acos(Math.Clamp(Vector3.Dot(dir, st.MeanDir), -1f, 1f)) * MilsPerRadian;
            st.SpreadSq += a * (angle * angle - st.SpreadSq);
            var mean = st.MeanDir + a * (dir - st.MeanDir);
            st.MeanDir = mean.LengthSquared() > 1e-9f ? Vector3.Normalize(mean) : dir;
            st.Steadiness = MathF.Round(MathF.Sqrt(MathF.Max(0f, st.SpreadSq)) * 100f) / 100f;   // 0.01 mil: no rewrite for a sub-visible change
        }

        /// <summary>
        /// ⭐ B-3 (CE-4799; marksmanship §16 B3-4) — one <see cref="AimHistory"/> sample (the bore line's world direction and its placed origin) when 1/7 s of SIM time has passed since the last: the ring is the device's OWN
        /// component (the parallel rule: own-entity write, own-entity reads — the same placed <see cref="SimTransform"/> ∘ <see cref="DevicePose"/> as <see cref="Steady"/>). 0 B.
        /// </summary>
        private static void SampleAim(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<AimHistory>() || !world.HasComponent<AimHistory>(self) || !world.HasComponent<SimTransform>(self) || !world.HasSingleton<GlobalTime>()) return;
            double t = world.GetSingleton<GlobalTime>().TotalTime;
            ref readonly var seen = ref world.GetComponentRO<AimHistory>(self);
            if (!seen.Due(t)) return;
            var tr = world.GetComponentRO<SimTransform>(self);
            Quaternion rot = (Quaternion)tr.Rotation;
            if (world.IsComponentTypeRegistered<DevicePose>() && world.HasComponent<DevicePose>(self))
            {
                var o = world.GetComponentRO<DevicePose>(self).Orientation;
                rot = rot * (o == default ? Quaternion.Identity : o);
            }
            var dir = Vector3.Transform(Vector3.UnitX, rot);
            if (dir.LengthSquared() < 1e-6f) return;
            ref var h = ref world.GetComponentRW<AimHistory>(self);
            h.Push(t, tr.Position, Vector3.Normalize(dir));
        }

        private static void Write(EntityRepository world, Entity self, in WeaponDeviceAim next)
        {
            if (!world.IsComponentTypeRegistered<WeaponDeviceAim>()) return;
            if (world.HasComponent<WeaponDeviceAim>(self))
            {
                ref readonly var now = ref world.GetComponentRO<WeaponDeviceAim>(self);
                if (now.Seq == next.Seq && now.Held == next.Held && now.Mode == next.Mode && now.Mount == next.Mount
                    && now.Steadiness == next.Steadiness && now.ShotSteadiness == next.ShotSteadiness && now.ReloadSeq == next.ReloadSeq
                    && now.SightHeightM == next.SightHeightM) return;
                world.SetComponent(self, next);
            }
            else world.AddComponent(self, next);   // added WITH its value (the parallel rule); normally it exists from creation
        }
    }
}
