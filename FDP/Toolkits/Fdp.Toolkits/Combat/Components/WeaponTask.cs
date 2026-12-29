using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Components
{
    /// <summary>What a turret is told to do (DESIGN_Weapon_Layers W-2, W-11).</summary>
    public enum WeaponTaskMode : byte
    {
        /// <summary>No order: the turret holds its pose.</summary>
        Idle = 0,
        /// <summary>Keep the gun on <see cref="WeaponTask.Target"/> (or <see cref="WeaponTask.Point"/>) without firing.</summary>
        Track = 1,
        /// <summary>Track, and fire up to <see cref="WeaponTask.RoundsGranted"/> rounds from <see cref="WeaponTask.MountIndex"/> (WL-3).</summary>
        Engage = 2,
    }

    /// <summary>Where the weapon muscle is with a task (W-3).</summary>
    public enum WeaponTaskState : byte
    {
        None = 0,
        Slewing = 1,
        OnTarget = 2,
        Firing = 3,
        Done = 4,
        Failed = 5,
    }

    /// <summary>Why a task failed (W-3, W-8).</summary>
    public enum WeaponTaskFailure : byte
    {
        /// <summary>Not failed. ⚠ Not <c>None</c>: the DDS code generator puts this file's enums in ONE IDL scope, where it would
        /// collide with <see cref="WeaponTaskState.None"/>.</summary>
        NoFailure = 0,
        /// <summary>The aim needs an angle outside the turret's TKB limits.</summary>
        OutOfArc = 1,
        /// <summary>The target is gone (dead, despawned, or never resolved on this node).</summary>
        NoTarget = 2,
        /// <summary>The unit's type declares no such turret.</summary>
        NoTurret = 3,
        /// <summary>⭐ <c>CE-13337</c> (R-4457) — APPENDED: the round's line meets the GROUND short of the target (the crest in front of the bore,
        /// <c>LineOfFire.CrestMasked</c>): the muscle does not fire it. The brain reads it as Masked — a tank behind a ridge steps on to hull down.</summary>
        Masked = 4,
    }

    /// <summary>
    /// ⭐ WL-2 (docs/DESIGN_Weapon_Layers.md W-2, W-11 / R-267) — the weapon brain's standing order to ONE turret, on the turret's part
    /// child. Written by the Brain (the weapon brain, WL-3), read by the weapon muscle (<c>WeaponTaskDispatcherSystem</c>). A new
    /// <see cref="Epoch"/> is a new order; the muscle echoes it in <see cref="WeaponTaskStatus.Epoch"/>.
    /// </summary>
    [ComponentId(GlobalComponentIds.WeaponTask)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponTask
    {
        public WeaponTaskMode Mode;
        /// <summary>The target entity; <see cref="Entity.Null"/> = aim at <see cref="Point"/>.</summary>
        public Entity Target;
        /// <summary>The aim point when there is no target entity (world metres).</summary>
        public WorldPoint Point;
        /// <summary>The mount that fires (Engage) — its warhead decides direct or indirect aim.</summary>
        public byte MountIndex;
        /// <summary>Rounds the brain grants for this order (W-4); the muscle fires at most these.</summary>
        public ushort RoundsGranted;
        /// <summary>The ammunition to load (W-6); 0 = the mount's own.</summary>
        public ulong AmmoGuid;
        /// <summary>⭐ WL-3 — seconds between rounds (the action's own cooldown); the muscle times the shots with it.</summary>
        public SimDuration CooldownSeconds;
        public uint Epoch;
        /// <summary>⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — for a mount that declares an indirect arc: the arc the brain's fire
        /// solution chose (Low / High); Auto = not laid by a solution (the one-speed arc, as before — every Engage order). The muscle lays the turret along <c>FireSolution.For</c> on it. Appended.</summary>
        public Fdp.Toolkit.Combat.ArcPreference Arc;
        /// <summary>⭐ <c>CE-4143</c> (DESIGN_Entity_Control §8r R-3/R-4, appended) — 1 = a player's SIGHT shot: the turret still slews toward
        /// <see cref="Point"/>, but <c>Engage</c> fires every cooldown along the barrel as it points NOW (no on-target gate). 0 = the AI's /
        /// a locked shot (every zero-filled writer): fires only on target.</summary>
        public byte AlongBarrel;
        /// <summary>SD-S4c (DESIGN_Simulated_Devices sec 3.13g D-175 / D-181; APPENDED) - how the MUSCLE aims at this order: <see cref="AimModes.Middle"/> (0: the target's middle, every AI order),
        /// <see cref="AimModes.Led"/> (1: the target led by <c>LeadAim</c> - where it will be when the round arrives) or <see cref="AimModes.Line"/> (2: a sight line, <see cref="Direction"/>, ranged
        /// and aimed at, no target). The brain sends the ORDER only; the numbers that depend on the ammunition and the barrel are the muscle's.</summary>
        public byte AimMode;
        /// <summary>SD-S4c - <see cref="AimModes.Line"/>: the sight line's world direction (a unit vector).</summary>
        public Vector3 Direction;
        /// <summary>SD-S4c - <see cref="AimModes.Line"/>: 0 = the muscle measures the range under the line (AUTO), &gt; 0 = a held range (m, HOLD).</summary>
        public float RangeM;
        /// <summary>SD-S4b (D-95, cluster-correct; APPENDED) - the fire-control DEVICE this operator order fires for, as its NETWORK ID (0 = none: an AI order, a trainee's own trigger). The weapon muscle resolves it on ITS node
        /// and claims the launched round for it (<c>FireControls.ClaimLaunch</c>) - it has no brain-side index to find the device by.</summary>
        public int DeviceNetworkId;
        /// <summary>SD-S4b - the device's <c>FireControl.LaunchSeq</c> the controller acted on: a round born while this is past the weapon's <c>GuidedFlight.LaunchSeq</c> is the device's (the echo, D-95).</summary>
        public uint DeviceLaunchSeq;
    }

    /// <summary>
    /// ⭐ WL-3 (DESIGN_Weapon_Layers §5e) — the weapon muscle's own fire timing for a turret, on its part. Muscle state that never
    /// crosses the wire (the MuscleGround group's never-sent state, like <c>FrustrationTicks</c>).
    /// </summary>
    [ComponentId(GlobalComponentIds.WeaponMuscleState)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponMuscleState
    {
        public float CooldownRemaining;
    }

    /// <summary>⭐ WL-2 (W-3) — the weapon muscle's report on the turret's current <see cref="WeaponTask"/>, on the same part.</summary>
    [ComponentId(GlobalComponentIds.WeaponTaskStatus)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponTaskStatus
    {
        /// <summary>The <see cref="WeaponTask.Epoch"/> this report is about.</summary>
        public uint Epoch;
        public WeaponTaskState State;
        public WeaponTaskFailure Reason;
        public ushort RoundsFired;
        /// <summary>SD-S4c (D-175; APPENDED) - the point the muscle is aiming at (its lead or its ranged line), rounded to 1 m so it is re-sent only when it moves: for the HUD
        /// (the LEAD pipper); nothing the weapon needs flows back through it.</summary>
        public Vector3 AimPoint;
        /// <summary>SD-S4c (D-181; APPENDED) - <see cref="AimModes.Line"/>: the range the muscle measured under the line (m, rounded to 1 m; 0 = nothing met) - what RANGE latches.</summary>
        public float MeasuredRange;
        /// <summary>SD-S4d (D-174; APPENDED) - <see cref="AimModes.Line"/>: the NETWORK ID of the body the sight line meets first (0 = terrain or nothing) - the candidate a console's TRACK designates. The muscle writes it from the
        /// same trace that ranges the line, so the device never traces (nor reads a body) across nodes.</summary>
        public int SightHit;
    }

    /// <summary>SD-S4c (DESIGN_Simulated_Devices sec 3.13g D-175) - the values of <see cref="WeaponTask.AimMode"/> (and of the fire intent's).</summary>
    public static class AimModes
    {
        /// <summary>The target's middle: every AI order, as before.</summary>
        public const byte Middle = 0;
        /// <summary>The target led (<c>LeadAim.For</c>): the muscle aims where it will be when the round arrives.</summary>
        public const byte Led = 1;
        /// <summary>A sight line ranged and aimed at (D-181): no target.</summary>
        public const byte Line = 2;
    }
}
