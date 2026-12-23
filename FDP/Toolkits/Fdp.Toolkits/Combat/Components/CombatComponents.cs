using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Components
{
    /// <summary>
    /// ⭐⭐ CE-3511 (training §22 RW-7, §22.6 R-3; docs/designs/training/DESIGN_Training_Stations_And_Equipment.md) — the operator's ORDERS to the weapon he fires:
    /// a RELOAD (a replica's magazine inserted) and an AMMO SWITCH (his F presses), as MONOTONIC counts on the OPERATOR himself. The brain (brain phase) raises
    /// <see cref="ReloadSeq"/> / <see cref="AmmoSteps"/>; the weapon task (<c>AimAndFireExecutor</c>, weapon phase — the job that claims the weapons he controls,
    /// M-1) applies the difference to the weapon it fires and raises <see cref="AppliedReloadSeq"/> / <see cref="AppliedAmmoSteps"/>. ⛔ The brain never writes the
    /// weapon (another entity, the parallel rule); a count, never a one-frame flag (an order made while the action is not running is still applied once).
    /// Each field has ONE writer: the brain the first two, the weapon task the last two — both on the operator's own entity, in different phases.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.OperatorWeaponOrders)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct OperatorWeaponOrders
    {
        /// <summary>Reloads ordered (brain).</summary>
        public uint ReloadSeq;
        /// <summary>Ammo-switch steps ordered (brain).</summary>
        public uint AmmoSteps;
        /// <summary>Reloads applied to the weapon (weapon task).</summary>
        public uint AppliedReloadSeq;
        /// <summary>Ammo-switch steps applied to the weapon (weapon task).</summary>
        public uint AppliedAmmoSteps;
        /// <summary>⭐ <c>CE-11097</c> (DESIGN_Entity_Control §8e D-8) — TAKEOVERS ordered (brain): a person took over the operation of the weapon he fires; the weapon task loads its
        /// general-purpose round once for each. Appended.</summary>
        public uint Takeovers;
        /// <summary>⭐ <c>CE-11097</c> — takeovers applied to the weapon (weapon task). Appended.</summary>
        public uint AppliedTakeovers;
        /// <summary>⭐ <c>CE-11100</c> (DD-040 D-4) — round PICKS ordered (brain): the count, the weapon (the frame's Mount numbering) and the loadout entry of the NEWEST one; the weapon task loads it (one reload) when it fires that weapon. Appended.</summary>
        public uint PickSeq;
        public uint PickSlot;
        public uint PickIndex;
        /// <summary>⭐ CE-11100 — picks applied (or dropped as for another weapon) by the weapon task. Appended.</summary>
        public uint AppliedPickSeq;
    }

    /// <summary>
    /// State of a weapon attachment (gun, launcher, etc.).
    /// Unmanaged; fits in one cache line.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WeaponState)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponState
    {
        /// <summary>Current ammo count. Fire is refused when 0.</summary>
        public int Ammo;

        /// <summary>Remaining cooldown in seconds before the next shot is allowed.</summary>
        public float CooldownSecondsRemaining;

        /// <summary>Muzzle velocity in m/s (copied from behavior at init time).</summary>
        public float MuzzleVelocity;

        /// <summary>Maximum ammo capacity cached from <c>WeaponMountDto.InitialAmmunition</c> at spawn. Never mutated by firing.</summary>
        public int MaxAmmo;

        // ⭐ CE-3136 P-5 (peek-and-fire D9, R-239) — the magazine, beside the TOTAL above (Ammo stays the total carried). The rule
        //   is Combat.Magazine; a mount with MagazineSize 0 has no magazine and fires from its whole load, as before.

        /// <summary>Rounds in the current magazine (0 with no magazine model).</summary>
        public int MagazineRounds;

        /// <summary>Rounds a full magazine holds; <b>0 = no magazine</b> (the whole load).</summary>
        public int MagazineSize;

        /// <summary>Seconds a reload takes (cached from the mount's TKB at spawn, like <see cref="MaxAmmo"/>).</summary>
        public SimDuration ReloadSeconds;

        /// <summary>Seconds left of the running reload; 0 = not reloading.</summary>
        public float ReloadSecondsRemaining;

        // ⭐⭐ Q94 A-3 (R-3018) — the SHOT LEDGER (Combat.ShotLedger owns the rule): the brain ASKS for a round, the muscle's answer spends it.
        //   Pending = LastRequestId − LastAnsweredId, reserved against Ammo and the magazine (Magazine.Ready). Brain-only; never on the wire.

        /// <summary>The id of the last fire request this weapon asked (<see cref="Fdp.Toolkit.Combat.Events.WeaponFireIntent.RequestId"/>).</summary>
        public uint LastRequestId;

        /// <summary>The newest request the muscle answered — fired or refused (or dropped by the timeout).</summary>
        public uint LastAnsweredId;

        /// <summary>Seconds the oldest unanswered request has waited (since the last ask or answer); the ledger drops it at its timeout.</summary>
        public SimDuration PendingSeconds;

        /// <summary>Seconds the last REFUSAL still holds this weapon (no new request); 0 = not held.</summary>
        public SimDuration RefusalHoldSeconds;

        /// <summary>The muscle's last refusal (why the round did not fly), read while <see cref="RefusalHoldSeconds"/> runs.</summary>
        public Fdp.Toolkit.Combat.FireRefusal Refusal;

        // ⭐ CE-1358 (docs/DESIGN_Weapon_Layers.md §5k) — the BARREL HEAT (Combat.BarrelHeat owns the rule). Heat 1 = too hot.

        /// <summary>1 while the barrel is too hot and has not yet cooled to <c>BarrelHeat.ResumeFraction</c>: no round may be asked.</summary>
        public byte Overheated;

        /// <summary>The barrel's heat, 0 (cold) … 1 (too hot).</summary>
        public float Heat;

        /// <summary>Heat one round adds (cached from the mount's TKB at spawn); 0 = no barrel (a grenade, a dispenser, hands).</summary>
        public float HeatPerRound;

        /// <summary>Heat lost per second (1 ÷ the mount's cool time).</summary>
        public float HeatCoolPerSecond;
    }

    /// <summary>
    /// Identifies a weapon mount child entity.
    /// Placed on child entities (index 1+) spawned by <c>CombatTkbTranslator</c> for platforms
    /// with multiple weapon mounts. The primary mount (index 0) carries <see cref="WeaponState"/>
    /// on the owner entity directly for back-compatibility with actuators.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WeaponMountInfo)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponMountInfo
    {
        /// <summary>Index into WeaponSuiteDto.Mounts (0 = primary, already on owner entity).</summary>
        public int   MountIndex;
        /// <summary>TKB weapon GUID from mount.WeaponGuid.</summary>
        public ulong WeaponGuid;
        /// <summary>Effective range in metres, from WeaponCapabilitiesDto if present; else 0.</summary>
        public float EffectiveRange;
    }

    /// <summary>
    /// Marks a bullet entity. Added by FireProcessingSystem on spawn.
    /// <see cref="PreviousPosition"/> is updated by BallisticsSystem each frame to build
    /// the swept segment used for swept-sphere raycasting.
    /// </summary>
    /// <remarks>
    /// <b>Phase 0 Adaptation:</b> The original design included a <c>Velocity</c> field.
    /// It has been removed because bullet movement is handled by <c>SimVelocity</c> on
    /// the bullet entity via <c>LinearKinematicsSystem</c>. Only <c>PreviousPosition</c>
    /// (Vector3) is kept — the BallisticsSystem captures the bullet's position before
    /// LinearKinematicsSystem advances it, so the raycast tests the correct swept segment.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.BallisticProjectile)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct BallisticProjectile
    {
        /// <summary>Entity that fired this bullet (excluded from self-hit).</summary>
        public Entity Shooter;

        /// <summary>
        /// Bullet's SimTransform.Position from the PREVIOUS frame.
        /// Set to origin on spawn; updated by BallisticsSystem BEFORE LinearKinematicsSystem runs.
        /// </summary>
        public WorldPoint PreviousPosition;

        /// <summary>Damage of one penetrating hit (⭐ <c>CE-3071</c>: the fired mount's <c>DamagePerHit</c>; 0 = unknown munition).</summary>
        public float Damage;

        /// <summary>Tick at which the bullet was spawned. ⚠ CE-3539 — no longer the lifetime's clock (a tick is not a time: a headless node ticks ~240 Hz); the lifetime reads <see cref="SpawnAt"/>.</summary>
        public uint SpawnTick;

        /// <summary>⭐ <c>CE-3064</c> — the last unit this bullet near-missed, so one pass is reported once.</summary>
        public Entity LastNearMiss;

        /// <summary>⭐ <c>CE-3071</c> — armour penetration of the fired mount's round, mm RHA (0 = unknown munition).</summary>
        public float Penetration;

        /// <summary>
        /// ⭐ Buildings §3d P2 (R-217) — where the round left the muzzle. <see cref="Damage"/>/<see cref="Penetration"/> stay the MUZZLE
        /// values; whatever needs the round as it arrived somewhere carries it through the terrain from here
        /// (<see cref="TerrainPenetration.Carry"/>) — exact however many ticks a segment's raycast takes to resolve (three: the
        /// request is played back after the next tick's Input, solved in the one after, its result read in the third).
        /// </summary>
        public WorldPoint Muzzle;

        /// <summary>⭐ R-217 — the round at its FLIGHT FRONT (after the terrain crossed so far): what <c>BallisticsSystem</c> decides a stop
        /// from, segment by segment. Never read for damage — the hit re-carries from <see cref="Muzzle"/>.</summary>
        public float FrontDamage;

        /// <inheritdoc cref="FrontDamage"/>
        public float FrontPenetration;

        /// <summary>⭐ R-217 — the tick the round stopped in the terrain (0 = flying). A stopped round is frozen at the wall and kept
        /// <see cref="CombatConstants.StoppedRoundGraceTicks"/> ticks, so the raycasts of its last segments still resolve (a unit IN
        /// FRONT of the wall is still hit), then destroyed.</summary>
        public uint StoppedTick;

        /// <summary>⭐ R-217 — bit 0: <see cref="Muzzle"/> and the front values are set (a round built without them — older tests,
        /// examples — starts its front at its first segment). ⭐ CE-5033 — bit 1: the panes between the shooter and the muzzle were checked (a man firing OUT).
        /// (bit 0, continued:
        /// examples — starts its front at its first segment and is carried from that segment's start).</summary>
        public byte TerrainFlags;

        /// <summary>⭐ Stage 6 (<c>CE-1032</c>, W-2) — the TKB type id of the round (the fired mount's <c>AmmoGuid</c>; 0 = unknown).
        /// The hit and the detonation carry it; the warhead numbers are looked up from it (<c>ParameterResolver.Warhead</c>), never
        /// copied here.</summary>
        public long Ammo;

        /// <summary>⭐ Stage 6 (<c>CE-1032</c>) — <see cref="WarheadRound"/> bits, set at firing from the round's warhead
        /// (<c>ParameterResolver.Warhead</c>), so the flight never looks the warhead up.</summary>
        public byte Warhead;

        /// <summary>⭐ <c>CE-1032</c> (W-4) — seconds left on a time fuze (counts down from firing; 0 with no time fuze).</summary>
        public float FuzeRemaining;

        /// <summary>⭐ Indirect fire IF-1 (I5) — an ARC round's lifetime in ticks, from its time of flight
        /// (<c>FireProcessingSystem.ArcLifetimeTicks</c>); 0 = the flat <c>CombatConstants.ArcRoundLifetimeTicks</c>.</summary>
        public uint ArcLifetimeTicks;
        /// <summary>⭐ <c>CE-3236</c> (B-14, §7.15 VC-2) — a <see cref="WarheadRound.Vents"/> round's burn (s): the cloud it raises lasts this long
        /// and it vents that long where it lies. At fire: the thrown-back burn left, else its warhead's <c>CloudSeconds</c>. Owner only.</summary>
        public SimDuration BurnSeconds;
        /// <summary>⭐ <c>CE-4155</c> (SR-82; APPENDED) — the FIRST thrower of a round that was picked up and thrown back (<see cref="Shooter"/> is
        /// the last); <see cref="Entity.Null"/> = never rethrown. Rides to the detonation and from there to <c>DamageAssessedEvent.OriginalSource</c>.</summary>
        public Entity OriginalShooter;
        /// <summary>⭐ <c>CE-2436</c> AU-7 (A-10a; APPENDED) — the round is SPENT this far from its <see cref="Muzzle"/> (m): a shotgun's pellet
        /// past its mount's range does nothing (<c>BallisticsSystem</c> ends it, <c>ShotOutcome.Expired</c>). 0 = no limit (every other round).</summary>
        public float RangeLimitM;

        /// <summary>⭐ SD-S7 R-2 (CE-4784; §3.13g-B2; APPENDED) — how it flies: 0 = as before (straight, or the <see cref="WarheadRound.Arc"/> gravity arc) · 1 = the
        /// POINT-MASS flight of a human-aimed round (gravity + G7 drag, <c>PointMass.Step</c> in <c>BallisticsSystem</c>). AI rounds stay 0 (D-199).</summary>
        public byte Flight;
        /// <summary>R-2 — the point-mass drag factor k (1/m, <c>PointMass.DragK</c>); 0 unless <see cref="Flight"/> is 1.</summary>
        public float DragK;
        /// <summary>R-2 — the point-mass state velocity (m/s): <c>SimVelocity</c> carries the tick's MEAN velocity (Δpos / dt) so the one position owner moves it
        /// exactly; this keeps the true one.</summary>
        public Vector3 TrueVelocity;
        /// <summary>⭐ CE-3798 (APPENDED) — a SHAPED charge stopped on this vehicle's hull: its burst is a hit on it and its jet goes on inside
        /// (<see cref="FrontPenetration"/> / <see cref="FrontDamage"/> hold the round as it arrived). <see cref="Entity.Null"/> = none.</summary>
        public Entity JetTarget;
        /// <summary>⭐ CE-3533 (marksmanship §26 D-2 corrected) — APPENDED: WHICH SHOT this round is, in the brain's own terms — the fire request it answers
        /// (<c>WeaponFireIntent.RequestId</c>, 0 = unasked) and its place in the burst. The strike echoes them (<c>DetonationNotification</c>, <c>MunitionDetonation</c> 82) so a node
        /// with no copy of the round (a small-arms round has no network id) can join the strike to its fire.</summary>
        public uint RequestId;
        /// <summary>⭐ CE-3533 — the round's index in its burst (<c>WeaponFireIntent.BurstIndex</c>).</summary>
        public byte BurstIndex;
        /// <summary>⭐ CE-3539 (APPENDED) — the SIM time the round was fired: its lifetime (<c>BallisticsSystem</c>) is SIM seconds since then — the lifetimes are stated in
        /// ticks at <see cref="GuidedRound.TicksPerSecond"/> (a bullet's 120 = 2 s), and counted in frames they shrank on a node that ticks faster (📐 the headless SimHost at ~240 Hz:
        /// an RWS round expired ~220 m out, short of a truck at 600 m).</summary>
        public SimInstant SpawnAt;

        /// <summary>⭐ CE-3543 (APPENDED) — a point-mass round's LAST tick of flight (<see cref="Flight"/> 1): its start velocity and its dt, so the raycast of that segment
        /// (cast one tick later, from <see cref="PreviousPosition"/>) follows the ARC, not its chord, when the tick is long (<c>BallisticsSystem.ArcSegmentSeconds</c>). 📐 Measured:
        /// a first shot's 59 ms stall tick crossed a face 23 m out on its chord, 2.7 mm under the arc (g·dt²/8 at most) — a phase-1 round outside a ±2.5 mm box. ArcDt 0 = a single segment.</summary>
        public Vector3 ArcV0;
        public float ArcDt;

        /// <summary>⭐ CE-3548 (APPENDED) — the units this round has already near-missed (a ring of <see cref="NearMissCapacity"/>, oldest overwritten), so each is
        /// reported ONCE per pass however the ticks fall (CE-4652's goal) while the clamped test still reports a man whose closest approach lies past a round's
        /// LAST segment — a round that lands or strikes the man beside him has no next tick (📐 the unclamped CE-4652 test dropped him: <c>archer-ambush</c>).</summary>
        public NearMissRing NearMissed;
        /// <summary>The next slot of <see cref="NearMissed"/> to write.</summary>
        public byte NearMissNext;

        /// <summary>⭐ CE-4810 G4-1 (APPENDED) — the wind (m/s, X east / Y north) the round's LAST tick flew in (<see cref="Flight"/> 1): <c>CastArc</c> re-flies that tick for the raycast
        /// one tick later and must use the SAME air, or the ray follows a different arc from the flight. Zero = calm.</summary>
        public Vector2 ArcWind;

        /// <summary>How many already-reported units a round remembers.</summary>
        public const int NearMissCapacity = 8;

        /// <summary>Whether <paramref name="unit"/> was already near-missed by this round.</summary>
        public readonly bool NearMissedAlready(Entity unit)
        {
            for (int i = 0; i < NearMissCapacity; i++) if (NearMissed[i] == unit) return true;
            return false;
        }

        /// <summary>Remembers <paramref name="unit"/> as near-missed (the oldest of the ring is overwritten).</summary>
        public void RememberNearMiss(Entity unit)
        {
            NearMissed[NearMissNext % NearMissCapacity] = unit;
            NearMissNext = (byte)((NearMissNext + 1) % NearMissCapacity);
            LastNearMiss = unit;
        }
    }

    /// <summary>⭐ CE-3548 — the fixed ring behind <see cref="BallisticProjectile.NearMissed"/> (unmanaged).</summary>
    [System.Runtime.CompilerServices.InlineArray(BallisticProjectile.NearMissCapacity)]
    public struct NearMissRing
    {
        private Entity _element;
    }

    /// <summary>⭐ Stage 6 (<c>CE-1032</c>) — the warhead bits of <see cref="BallisticProjectile.Warhead"/>.</summary>
    public static class WarheadRound
    {
        /// <summary>The round has an area effect: a terrain stop DETONATES it (W-3) instead of just ending it.</summary>
        public const byte Area = 1;
        /// <summary>The round flies a gravity arc (W-8).</summary>
        public const byte Arc = 2;
        /// <summary>Time fuze: a terrain stop LANDS it, and it bursts when the fuze runs out (W-4).</summary>
        public const byte TimeFuze = 4;
        /// <summary>Lying where it landed, waiting for its fuze.</summary>
        public const byte Landed = 8;
        /// <summary>Already burst: a late raycast of an earlier segment must not detonate it a second time.</summary>
        public const byte Spent = 16;
        /// <summary>⭐ <c>CE-3235</c> (B-13, §7.10 PU-1) — an INERT round a hand may pick up (<see cref="Fdp.Toolkit.Tkb.Domain.HandItemDto"/>):
        /// once it stops it lies <see cref="Landed"/> for its lying time (carried in <c>FuzeRemaining</c>), then goes without a burst.</summary>
        public const byte Lingers = 32;
        /// <summary>⭐ <c>CE-3236</c> (B-14, §7.15 VC-1) — a CLOUD round (a cloud, no blast, no fragments): bursting on the GROUND it does not
        /// go — it lies <see cref="Landed"/> + <see cref="Lingers"/> and VENTS its cloud for its burn (<c>BallisticProjectile.BurnSeconds</c>,
        /// counted down in <c>FuzeRemaining</c>); a hand may pick it up and throw it back.</summary>
        public const byte Vents = 64;
        /// <summary>⭐ <c>CE-4649</c> (bows BW-4) — a round whose look <see cref="Fdp.Toolkit.Tkb.Domain.MunitionVisualDto.Sticks"/>: where it STOPS on the terrain it
        /// keeps its pose (rotation = the flight, a third of its length in) and lies as a hand item. Set at firing.</summary>
        public const byte Sticks = 128;

        /// <summary>
        /// ⭐ The ONE derivation of a fired round's bits from its warhead (<c>FireProcessingSystem</c>). ⭐⭐ <c>CE-3239</c> — a CLOUD warhead
        /// (tear gas, smoke: no blast, no fragments) BURSTS too (<see cref="Area"/>): before, it never did on the ground — a canister was
        /// destroyed where it stopped and a gas grenade that landed before its fuze lay 8 ticks and vanished, so neither raised its cloud.
        /// </summary>
        public static byte BitsOf(Fdp.Toolkit.Tkb.Domain.WarheadDto? warhead, out float fuzeSeconds)
        {
            fuzeSeconds = 0f;
            if (warhead == null) return 0;
            byte bits = 0;
            // ⭐ CE-11057 — a napalm bomb's fire area bursts where it lands too (📌 live fl-napalm-strike: 1.2 m off a man's body it hit the ground and never burst)
            if (warhead.HasAreaEffect || warhead.HasCloud || warhead.HasFireArea) bits |= Area;
            if (warhead.HasCloud && !warhead.HasAreaEffect) bits |= Vents;   // ⭐ CE-3236 (B-14, VC-1) — a canister vents where it lands
            if (warhead.Fuze == Fdp.Toolkit.Tkb.Domain.FuzeKind.Time && warhead.FuzeDelayS > 0f) { bits |= TimeFuze; fuzeSeconds = warhead.FuzeDelayS; }
            if (warhead.Indirect) bits |= Arc;
            return bits;
        }

        /// <summary>
        /// ⭐ <c>CE-3235</c> (B-13, §7.10 PU-1) — <see cref="BitsOf(Fdp.Toolkit.Tkb.Domain.WarheadDto?, out float)"/> plus the munition's
        /// <see cref="Fdp.Toolkit.Tkb.Domain.HandItemDto"/>: an INERT hand item with a lying time <see cref="Lingers"/>, and its lying time
        /// rides in <paramref name="fuzeSeconds"/> (an inert round has no fuze of its own; a round that bursts keeps its fuze).
        /// </summary>
        public static byte BitsOf(Fdp.Toolkit.Tkb.Domain.WarheadDto? warhead, Fdp.Toolkit.Tkb.Domain.HandItemDto? hand, out float fuzeSeconds)
        {
            byte bits = BitsOf(warhead, out fuzeSeconds);
            if (hand is { LiesSeconds: > 0f } && (bits & (Area | TimeFuze)) == 0)
            {
                bits |= Lingers;
                fuzeSeconds = hand.LiesSeconds;
            }
            return bits;
        }
    }
}
