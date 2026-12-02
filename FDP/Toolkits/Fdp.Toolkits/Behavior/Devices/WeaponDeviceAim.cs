using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Possession;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-186 / D-196 / D-198) — WHAT A RIFLE DEVICE ASKS OF ITS MAN'S WEAPON, written by the
    /// device's own logic ON ITSELF and READ by the man's brain (<c>OperatorControlBehavior</c>, a declared tick-start read), which fires HIS weapon through the one fire path
    /// (<c>AimAndFireParams.OperatorHuman</c> → the one weapon task). ⛔ The device never writes the weapon and raises no fire event. A press is STATE, not an event (the
    /// <c>FireControl.LaunchSeq</c> pattern): <see cref="Seq"/> moves by each press the lever lets through, and the brain fires one round per step it sees.
    /// <para>The aim is the device's own WORLD pose (<see cref="DevicePoses.TryWorld"/> — the bore line, D-195), never stored here. Unmanaged, recorded; created WITH the device
    /// (<c>DeviceTkbTranslator</c>, <see cref="Fdp.Toolkit.Tkb.Domain.DeviceDefDto.WeaponDevice"/>); not authored. ⚠ Not replicated in R-1: the man and his rifle device run on
    /// one node (the editor; a training node's own man) — a split needs the <c>dtFireControl</c>-style descriptor.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WeaponDeviceAim)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct WeaponDeviceAim
    {
        /// <summary>The trigger presses the MODE lever let through (SINGLE or AUTO, on a live frame — DCP-3: a press in a pause is refused): the brain fires one round per step.</summary>
        public uint Seq;
        /// <summary>1 while the trigger is HELD on AUTO on a live frame: the brain keeps firing at the weapon's own rate.</summary>
        public byte Held;
        /// <summary>The MODE lever (<see cref="RifleModes"/>): SAFE · SINGLE · AUTO (D-196).</summary>
        public byte Mode;
        /// <summary>The man's weapon mount it fires (0 = the one he has selected, D-185 <c>WeaponMount</c>).</summary>
        public byte Mount;
        public byte Reserved;
        /// <summary>⭐ D-190 — the bore line's angular spread over about the last second (mils, sim time): the trainee's hold.</summary>
        public float Steadiness;
        /// <summary>The <see cref="Steadiness"/> at the last press the lever let through (the shot's own hold).</summary>
        public float ShotSteadiness;
        /// <summary>⭐ SD-S7 R-3 (CE-4785; §3.13g-B3, D-200; APPENDED) — the magazines INSERTED (the MAG element going out → in): the man's brain, seeing it step,
        /// reloads HIS weapon (<c>Magazine.Reload</c>). ⛔ The device never writes the weapon.</summary>
        public uint ReloadSeq;
        /// <summary>⭐ CE-3511 (training §22 RW-S2, M-4; APPENDED) — the replica's SIGHT HEIGHT above its bore (m), from the device's params (<c>sightHeightM</c>): the brain's
        /// zero solves with it. 0 = the bore is the sight line.</summary>
        public float SightHeightM;
    }

    /// <summary>One sample of <see cref="AimHistory"/>: the sim time, the bore line's origin (the device's own placed position) and its world direction.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AimSample
    {
        public double T;
        public Vector3 Origin;
        public Vector3 Dir;
    }

    [System.Runtime.CompilerServices.InlineArray(AimHistory.Capacity)]
    public struct AimSamples
    {
        private AimSample _element;
    }

    /// <summary>
    /// ⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16 B3-4) — a rifle device's OWN transient ring of its last <see cref="Capacity"/> aim samples, one each <see cref="IntervalSeconds"/> of
    /// SIM time, written by <c>RifleBehavior</c>'s tick on its own entity (the parallel rule: own-entity write) and COPIED out of by <c>AimedShotSystem</c> (the shot's trace: where the bore pointed in the second
    /// before). RECORDED like every device state (📐 a NoReplay ring failed the review's return check), never saved into a scenario. 0 B per frame.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.AimHistory)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐ RECORDED, not NoReplay: 📐 measured on mk-shot-record-review — a NoReplay ring is dropped by the review's RETURN (the full checkpoint) and the H5 comparison reports it; the ring changes 7×/s (one chunk)
    public struct AimHistory
    {
        public const int Capacity = 8;
        /// <summary>7 samples a second of sim time.</summary>
        public const double IntervalSeconds = 1d / 7d;
        /// <summary>The slot the next sample goes into.</summary>
        public byte Head;
        /// <summary>Samples held (≤ <see cref="Capacity"/>).</summary>
        public byte Count;
        public double LastT;
        public AimSamples Samples;

        /// <summary>Is a sample due at sim time <paramref name="t"/>?</summary>
        public readonly bool Due(double t) => Count == 0 || t - LastT >= IntervalSeconds - 1e-9;

        public void Push(double t, Vector3 origin, Vector3 dir)
        {
            Unsafe.Add(ref Unsafe.As<AimSamples, AimSample>(ref Samples), Head) = new AimSample { T = t, Origin = origin, Dir = dir };
            Head = (byte)((Head + 1) % Capacity);
            if (Count < Capacity) Count++;
            LastT = t;
        }

        /// <summary>The sample <paramref name="back"/> places before the newest (0 = the newest); needs <c>back &lt; Count</c>.</summary>
        public readonly AimSample Back(int back)
            => Unsafe.Add(ref Unsafe.As<AimSamples, AimSample>(ref Unsafe.AsRef(in Samples)), (Head - 1 - back + 2 * Capacity) % Capacity);
    }

    /// <summary>⭐ SD-S7 R-1 (D-196) — the rifle device's MODE lever, the switch's positions in order (a fresh device: SAFE).</summary>
    public static class RifleModes
    {
        public const byte Safe = 0, Single = 1, Auto = 2;
        public const int Positions = 3;
    }

    /// <summary>⭐ SD-S7 R-1 (D-186) — the man's side: which rifle device he operates, and its bore line. Reads only (the parallel rule); 0 B.</summary>
    public static class RifleDevices
    {
        /// <summary>How far along the bore line the aim point is put (m): the round leaves from the man's eye, where a hand-held device also sits (<c>DevicePoses</c>), so a far point on
        /// the line IS the line (a straight round, R-1; R-2 adds the drop).</summary>
        public const float BorePointMetres = 1000f;

        /// <summary>The rifle device <paramref name="man"/> carries in one of his own carry seats and that a station OPERATES (<see cref="PossessionMode.Operated"/>), else Null.</summary>
        public static Entity Of(EntityRepository w, Entity man)
        {
            if (man.IsNull || !w.IsComponentTypeRegistered<WeaponDeviceAim>() || !w.IsComponentTypeRegistered<PassengerBuffer>() || !w.HasComponent<PassengerBuffer>(man)) return Entity.Null;
            ref readonly var seats = ref w.GetComponentRO<PassengerBuffer>(man);
            bool rows = w.IsComponentTypeRegistered<PossessedBy>();
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var d = seats.Passengers[i];
                if (d.IsNull || !w.IsAlive(d) || !w.HasComponent<WeaponDeviceAim>(d)) continue;
                if (rows && w.HasComponent<PossessedBy>(d) && w.GetComponentRO<PossessedBy>(d).Mode == PossessionMode.Operated) return d;
            }
            return Entity.Null;
        }

        /// <summary>The default zero range (m) when the device type states none.</summary>
        public const float DefaultZeroRangeM = 100f;

        /// <summary>
        /// ⭐ SD-S7 R-2 (CE-4784; §3.13g-B2 B2-4) — the ZERO ANGLE (rad) of <paramref name="man"/>'s main weapon fired through <paramref name="device"/>: the round crosses
        /// the sight line at the device type's <see cref="DeviceDefDto.ZeroRangeM"/> (default 100 m), by the SAME integrator the round flies (<c>PointMass</c>). 0 when
        /// his round states no G7 coefficient (it flies straight, R-1's behaviour). Solved per call (~1 k RK4 steps), never cached in a static (the parallel rule). 0 B.
        /// </summary>
        public static float ZeroAngle(EntityRepository w, Entity man, Entity device) => ZeroAngle(w, man, 0, device);

        /// <summary>
        /// ⭐ CE-3511 (training §22.6 R-2 ③, M-4) — the zero of the weapon he FIRES: <paramref name="platform"/>'s mount <paramref name="mountIndex"/> (the carried weapon's
        /// mount 0 — his primary — or his own), solved with the replica's SIGHT HEIGHT (<see cref="WeaponDeviceAim.SightHeightM"/>, the device's params): the sight
        /// line starts that far above the bore. 0 B.
        /// </summary>
        public static float ZeroAngle(EntityRepository w, Entity platform, int mountIndex, Entity device)
        {
            if (Fdp.Toolkit.Combat.CombatTkb.MountOf(w, platform, mountIndex) is not { } mount || mount.MuzzleVelocity <= 0f || !w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return 0f;
            float bc = Fdp.Toolkit.Combat.PointMass.G7BcOf(w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(), mount, unchecked((long)mount.AmmoGuid));
            if (bc <= 0f) return 0f;
            float zero = DeviceTypes.Of(w, device)?.ZeroRangeM is > 0f and var z ? z : DefaultZeroRangeM;
            float sight = w.HasComponent<WeaponDeviceAim>(device) ? w.GetComponentRO<WeaponDeviceAim>(device).SightHeightM : 0f;
            return Fdp.Toolkit.Combat.PointMass.ZeroAngle(mount.MuzzleVelocity, Fdp.Toolkit.Combat.PointMass.DragK(bc), zero, sight);
        }

        /// <summary>The device's bore line as an aim point (<see cref="BorePointMetres"/> along it, world), raised by <paramref name="zeroAngle"/> about the DEVICE's own
        /// pitch axis (R-2 B2-5: a canted rifle's zero leans with it); false when the device has no world pose.</summary>
        public static bool BorePoint(EntityRepository w, Entity device, out Vector3 point, float zeroAngle = 0f)
        {
            point = default;
            if (!DevicePoses.TryWorld(w, device, out var origin, out var rotation)) return false;
            var dir = Vector3.Transform(new Vector3(MathF.Cos(zeroAngle), 0f, MathF.Sin(zeroAngle)), rotation);
            if (dir.LengthSquared() < 1e-6f) return false;
            point = origin + Vector3.Normalize(dir) * BorePointMetres;
            return true;
        }
    }
}
