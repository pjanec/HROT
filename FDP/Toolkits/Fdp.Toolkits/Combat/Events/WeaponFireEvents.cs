using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Events
{
    // ── WeaponFireIntent ──────────────────────────────────────────────────────

    /// <summary>
    /// Published by <see cref="Executors.AimAndFireExecutor"/> on the Brain node when
    /// weapon conditions are met.  Identifies the shooter and target using local ECS
    /// <see cref="Entity"/> handles.
    /// <para>
    /// In a split topology this event is translated to a <c>WeaponFireRequest</c> DDS
    /// message by <c>WeaponFireIntentEgressTranslator</c>, which resolves the entity
    /// handles to stable network IDs before writing the wire message.
    /// In AllInOne, <c>FireProcessingSystem</c> consumes this event directly from the local
    /// event bus.
    /// </para>
    /// <para>
    /// <b>PACK-P003:</b> Changed from <c>long</c> network IDs to local ECS handles so that
    /// neither <c>AimAndFireExecutor</c> nor <c>FireProcessingSystem</c> require
    /// <c>NetworkEntityMap</c>.
    /// </para>
    /// </summary>
    [EventId(CombatConstants.WeaponFireIntentEventId)]
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct WeaponFireIntent
    {
        /// <summary>Local ECS entity handle of the firing entity.</summary>
        public Entity Shooter;

        /// <summary>Local ECS entity handle of the intended target.</summary>
        public Entity Target;

        /// <summary>Zero-based index of the weapon slot being fired (POC: always 0).</summary>
        public int WeaponIndex;

        /// <summary>True when this event originated from network ingress.</summary>
        public bool IsRemote;

        /// <summary>⭐ Stage 6 (<c>CE-1032</c>, W-8) — fire at <see cref="TargetPoint"/> instead of an entity (<see cref="Target"/> is
        /// <see cref="Entity.Null"/>): a thrown grenade, a mortar. A warhead marked <c>Indirect</c> flies a gravity arc to it.</summary>
        public bool AtPoint;

        /// <summary>⭐ <c>CE-1032</c> — the aim point when <see cref="AtPoint"/>.</summary>
        public System.Numerics.Vector3 TargetPoint;

        /// <summary>⭐ M8 (D-I) — the munition type of the LOADED round (the weapon brain's choice from the mount's loadout);
        /// <b>0 = the mount's own <c>AmmoGuid</c></b>, as before. <c>FireProcessingSystem</c> fires this round.</summary>
        public long AmmoGuid;

        /// <summary>⭐ Indirect fire IF-1 (I3) — the fire solution's CHARGE (1-based into the round's <c>ChargeSpeedsMps</c>);
        /// <b>0 = no solution</b>: today's arc (<c>ThrowArc</c>, the mount's one speed). <c>FireProcessingSystem</c> flies this charge.</summary>
        public byte Charge;

        /// <summary>⭐ IF-1 (I3) — with a <see cref="Charge"/>: 1 = the high arc, 0 = the low one. The brain decided; the SimHost flies it.</summary>
        public byte HighArc;

        /// <summary>⭐ <c>CE-2180</c> (Air Ops §8a) — the synced sim time (s) the brain raised this shot (Dead Reckoning D4: sim time stamps
        /// what crosses nodes); <b>0 = unknown ⇒ now</b>. A bomb starts from its carrier as it was THEN and is flown forward to now, so the
        /// trip from the brain to the SimHost moves nowhere the bomb lands.</summary>
        public SimInstant RaisedAt;

        /// <summary>⭐ <c>CE-3235</c> (B-13, §7.10 PU-6) — the fuze a TIME-fuzed round flies with (s); 0 = its warhead's own. A live round
        /// picked up and thrown back keeps what it had left.</summary>
        public SimDuration FuzeSeconds;
        /// <summary>⭐ <c>CE-3236</c> (B-14, §7.15 VC-7) — a thrown-back venting canister's burn left (s); 0 = its own (APPENDED).</summary>
        public SimDuration BurnSeconds;
        /// <summary>⭐ Q94 A-1 (R-3018; Architect Question 94 §4) — the brain's id for this request, echoed by the muscle's
        /// <see cref="WeaponFireNotification.RequestId"/> (fired or REFUSED) so the brain's ledger matches the answer; 0 = untracked
        /// (APPENDED).</summary>
        public uint RequestId;

        /// <summary>⭐ <c>CE-2326</c> (R-3030; Peek and Fire §11.6a) — with <see cref="AtPoint"/>: <see cref="TargetPoint"/> is the FEET of a
        /// body remembered in this stance (<c>StanceId + 1</c>), and the muscle aims as at that body (<c>AimPoint.ForBodyAt</c>).
        /// <b>0 = a plain point</b>, as before.</summary>
        public byte BodyStance;

        /// <summary>⭐ <c>CE-4155</c> (SR-82; APPENDED) — a round THROWN BACK: the first thrower (the man who picked it up got it from him).
        /// <see cref="Entity.Null"/> = a first throw. Rides to the projectile's <c>OriginalShooter</c>; on the wire as
        /// <c>WeaponFireRequest.OriginalShooterEntityId</c>.</summary>
        public Entity OriginalShooter;

        /// <summary>⭐ <c>CE-11033</c> (R-11013; docs/DESIGN_Weapon_Layers.md §5l; APPENDED) — the PLANNED burst this round belongs to, stamped by the AI brain
        /// (<c>AimAndFireExecutor</c>); the muscle copies it to <see cref="WeaponFireNotification.BurstId"/>. <b>0 = no planned burst</b> (the operator / player
        /// path, a single aimed shot, a machine gun cut by barrel heat). Unique per shooter.</summary>
        public uint BurstId;
        /// <summary>⭐ CE-11033 — rounds the planned burst fires (≥ 2 when <see cref="BurstId"/> ≠ 0).</summary>
        public byte BurstRounds;
        /// <summary>⭐ CE-11033 — this round's place in its burst, 1-based.</summary>
        public byte BurstIndex;
        /// <summary>SD-S4c (DESIGN_Simulated_Devices sec 3.13g D-175; APPENDED) - how the MUSCLE aims this round at a unit <see cref="Target"/>: <see cref="Components.AimModes.Led"/> leads it (<c>LeadAim.For</c>);
        /// 0 = its middle. Set by the weapon muscle's own intent (the order's mode), never on the wire - the brain-side per-shot path is always 0.</summary>
        public byte AimMode;
        /// <summary>SD-S4b (D-95, cluster-correct; APPENDED) - the fire-control DEVICE this round is launched for (this node's handle, resolved by the weapon muscle from the task's network id; null = none) and the
        /// launch seq the controller acted on: <c>FireProcessingSystem</c> claims the round for the device when it is past the weapon's <c>GuidedFlight.LaunchSeq</c>. Never on the wire - the brain-side per-shot path sends none.</summary>
        public Entity Device;
        public uint DeviceSeq;
        /// <summary>⭐ SD-S7 R-1 (DESIGN_Simulated_Devices §3.13g-R D-193; APPENDED, on the wire) — 1 = a HUMAN-aimed shot (the trainee's own hands through a rifle
        /// device): <c>FireProcessingSystem</c> adds NO spread (σ = 0) — the trainee's hold is the only error. 0 = every other shot, unchanged.</summary>
        public byte Human;
    }

    // ── WeaponFireNotification ────────────────────────────────────────────────

    /// <summary>
    /// Published by <c>FireProcessingSystem</c> on the Muscle node after a bullet entity
    /// has been spawned.  Consumed by <c>WeaponFireNotificationEgressTranslator</c> to
    /// broadcast a <c>WeaponFire</c> DDS message (IG draws muzzle-flash effect).
    /// <para>
    /// <b>PACK-P003:</b> Changed from <c>long</c> network IDs to local ECS handles,
    /// consistent with <see cref="WeaponFireIntent"/>.  The egress translator resolves
    /// the handles to network IDs before writing the DDS wire message.
    /// </para>
    /// </summary>
    [EventId(CombatConstants.WeaponFireNotificationEventId)]
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct WeaponFireNotification
    {
        /// <summary>Local ECS entity handle of the firing entity.</summary>
        public Entity Shooter;

        /// <summary>Local ECS entity handle of the intended target.</summary>
        public Entity Target;

        /// <summary>Zero-based weapon slot index.</summary>
        public int WeaponIndex;

        /// <summary>True when this event originated from network ingress.</summary>
        public bool IsRemote;

        // ⭐⭐ CE-1111 / CE-2188 (BS-1-DESIGN §5.4b F1–F3, §5.4c; DIS Fire PDU parity) — THE SHOT, appended (R-169). Every reader takes the
        //   round from here, never from the slot's default. ⛔ Warhead / fuze are not copied: they are the munition TYPE's.

        /// <summary>The munition type actually fired (the tracer when it was one; a flare / chaff for a dispenser — <c>Munitions.IsExpendable</c>).
        /// 0 = unknown (an older sender).</summary>
        public long AmmoGuid;

        /// <summary>The round entity this shot spawned (a replicated one has a network id); <see cref="Entity.Null"/> when none — a decoy.</summary>
        public Entity Round;

        /// <summary>Where the round (or the decoy) left, world metres.</summary>
        public System.Numerics.Vector3 Origin;

        /// <summary>Its velocity at launch, m/s — for a decoy, the aircraft's (<c>DecoyFlight.At</c>).</summary>
        public System.Numerics.Vector3 Velocity;

        /// <summary>Rounds this event stands for — 1 per shot, 1 per decoy.</summary>
        public int Quantity;

        /// <summary>The synced sim time (s) it was fired; a viewer draws a decoy at <c>now − FiredAt</c>.</summary>
        public SimInstant FiredAt;

        /// <summary>⭐ Q94 A-1 (R-3018) — the <see cref="WeaponFireIntent.RequestId"/> this answers (APPENDED).</summary>
        public uint RequestId;

        /// <summary>⭐ Q94 A-1 (R-3018) — why the muscle REFUSED the request (no round flew, <see cref="Quantity"/> 0); <see cref="FireRefusal.None"/>
        /// = fired (APPENDED: an older sender reads as fired).</summary>
        public FireRefusal Refusal;

        /// <summary>⭐ <c>CE-11033</c> (R-11013; §5l; APPENDED) — the planned burst this round belongs to, copied from <see cref="WeaponFireIntent.BurstId"/>;
        /// 0 = none (a player's round, a single aimed shot). Muzzle flash, tracer and hits stay per round.</summary>
        public uint BurstId;
        /// <summary>⭐ CE-11033 — rounds the planned burst fires.</summary>
        public byte BurstRounds;
        /// <summary>⭐ CE-11033 — this round's place in its burst, 1-based.</summary>
        public byte BurstIndex;

        /// <summary>⭐ Q94 A-2 — did a round fly? Every reader that draws, hears or fears a shot asks this first.</summary>
        public readonly bool Fired => Refusal == FireRefusal.None;
    }
}
