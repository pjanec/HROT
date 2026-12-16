using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad;

namespace Fdp.Toolkit.Utility
{
    /// <summary>
    /// FNV-1a-16 identifiers for all Phase 1 standard input readers.
    /// Each constant is computed as <c>(ushort)(Fnv1a32(name) &amp; 0xFFFF)</c>
    /// where Fnv1a32 uses basis=2166136261 and prime=16777619.
    /// </summary>
    public static class StandardInputIds
    {
        // Group A: weapon / health / distance
        public const ushort AmmoFraction             = 0x2C39;
        public const ushort WeaponHasAmmo            = 0xC96D;
        public const ushort WeaponReadiness          = 0xA563;
        public const ushort HealthFraction           = 0x13D9;
        public const ushort ContactHealthFraction    = 0xA533;
        public const ushort DistanceToContext        = 0x96DE;

        // Group B: perception
        public const ushort ContactThreatLevel       = 0x055B;
        public const ushort HasLineOfSight           = 0xF98D;
        public const ushort HaveLiveTarget           = 0xC20C;
        /// <summary>⭐ CE-2528 — a live target, or one sensed within a peek cycle (<see cref="StandardInputs.HaveEngagedTarget"/>).</summary>
        public const ushort HaveEngagedTarget        = 0xCF35;
        /// <summary>⭐ CE-2583 — <see cref="HaveEngagedTarget"/> without an unseen enemy on another floor close by (<see cref="StandardInputs.HaveSuppressibleTarget"/>).</summary>
        public const ushort HaveSuppressibleTarget   = 0xBECD;
        public const ushort EnemyStrengthRatio       = 0x5635;
        /// <summary>⭐ CE-3054 — how dangerous the context contact is (<see cref="Fdp.Toolkit.Perception.ThreatDanger"/>).</summary>
        public const ushort ContactDanger            = 0xF4D0;
        /// <summary>⭐ CE-3054 — how fresh the context contact is in the unit's memory.</summary>
        public const ushort ContactFreshness         = 0x73FA;

        // Group C: EQS
        public const ushort EqsTopScore              = 0x2227;
        public const ushort EqsResultCount          = 0x71F0;

        // Group D: assignment / misc
        public const ushort IsAssignedTarget         = 0x76F0;
        public const ushort AllyAdvancingNearby      = 0x141B;
        public const ushort Constant                 = 0xAB45;
        public const ushort WeaponRangeBandFit       = 0x2C0C;
        public const ushort WeaponEffectivenessVsTarget = 0xEE5F;
        /// <summary>⭐ CE-3071 — how many rounds the mount has left, on a log scale (<see cref="StandardInputs.RoundsLeft"/>).</summary>
        public const ushort RoundsLeft               = 0xCAE9;
        /// <summary>⭐ CE-2451 D-9 — 0 when an anti-armour mount would be wasted on an unarmoured target (<see cref="StandardInputs.MountSuitsTarget"/>).</summary>
        public const ushort MountSuitsTarget         = 0x6685;
        /// <summary>⭐ CE-3084 — an identified remembered contact is held by a sensor NOW, by sight (<see cref="StandardInputs.ThreatInSight"/>).</summary>
        public const ushort ThreatInSight            = 0x2D27;
        /// <summary>⭐ WL-4 W-12f — the unit carries a hand-thrown indirect round it can still throw (<see cref="StandardInputs.CarriesThrowable"/>).</summary>
        public const ushort CarriesThrowable         = 0x4054;
        /// <summary>⭐ AQ102 A (CE-2356) — the unit was hit or near-missed lately: 1 within <see cref="StandardInputs.UnderFireFullSeconds"/>,
        /// falling to 0 at <see cref="StandardInputs.UnderFireSeconds"/> (<see cref="StandardInputs.UnderFire"/>).</summary>
        public const ushort UnderFire                = 0x2C71;
        /// <summary>⭐ AQ102 A (CE-2356, as reworked) — max(1 − health, <see cref="UnderFire"/>) (<see cref="StandardInputs.HurtOrUnderFire"/>).</summary>
        public const ushort HurtOrUnderFire          = 0x5EF1;
        /// <summary>⭐ <c>CE-2271</c> (TS-5, R-2075) — a cautious man's damping of an advance (<see cref="StandardInputs.CautionDamp"/>).</summary>
        public const ushort CautionDamp              = 0xE658;
        /// <summary>⭐ <c>CE-2271</c> (TS-5) — a bold man's damping of taking cover, lying down and fleeing (<see cref="StandardInputs.AggressionDamp"/>).</summary>
        public const ushort AggressionDamp           = 0x9CDB;
        /// <summary>⭐ <c>CE-2271</c> (TS-5) — a stressed man's damping of advancing and suppressing (<see cref="StandardInputs.StressDamp"/>).</summary>
        public const ushort StressDamp               = 0x2023;
        /// <summary>⭐ <c>CE-8325</c> — a trained man under a superior's order does not run on his own (<see cref="StandardInputs.UnderOrdersDamp"/>).</summary>
        public const ushort UnderOrdersDamp          = 0x65BE;
        public const ushort BatteryLeft              = 0xD3DB;   // ⭐ CE-2512 (drone DR-8)
    }

    /// <summary>
    /// Phase 1 catalog of standard Utility AI input readers.
    /// Call <see cref="RegisterAll"/> once at startup to register all the standard readers.
    /// </summary>
    public static unsafe class StandardInputs
    {
        // ── Group A: weapon / health / distance ──────────────────────────────────

        /// <summary>
        /// Returns Ammo/MaxAmmo clamped to [0,1] for the WeaponState on ctx.Self.
        /// Returns 0 if MaxAmmo is 0 or WeaponState is absent.
        /// </summary>
        [UtilityInput("AmmoFraction")]
        public static float AmmoFraction(in UtilityInputCtx ctx)
        {
            var weapon = WeaponOf(in ctx);   // ⭐ WS-4 — a bare host reads its station weapon
            if (weapon.IsNull) return 0f;
            ref readonly var ws = ref ctx.Repo.GetComponentRO<WeaponState>(weapon);
            float result = ws.MaxAmmo == 0 ? 0f : Math.Clamp((float)ws.Ammo / ws.MaxAmmo, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns 1 if Ammo &gt; 0 on ctx.Self's WeaponState, else 0.
        /// Returns 0 if WeaponState is absent.
        /// </summary>
        [UtilityInput("WeaponHasAmmo")]
        public static float WeaponHasAmmo(in UtilityInputCtx ctx)
        {
            var weapon = WeaponOf(in ctx);   // ⭐ WS-4 — a bare host reads its station weapon
            if (weapon.IsNull) return 0f;
            ref readonly var ws = ref ctx.Repo.GetComponentRO<WeaponState>(weapon);
            float result = ws.Ammo > 0 ? 1f : 0f;
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns 1 if CooldownSecondsRemaining &lt;= 0 on ctx.Self's WeaponState, else 0.
        /// Returns 0 if WeaponState is absent. ⭐ <c>CE-3136</c> P-5 — and 0 while the magazine is reloading or empty
        /// (<see cref="Fdp.Toolkit.Combat.Magazine.Ready"/>): a weapon mid-reload is not ready.
        /// </summary>
        [UtilityInput("WeaponReadiness")]
        public static float WeaponReadiness(in UtilityInputCtx ctx)
        {
            var weapon = WeaponOf(in ctx);   // ⭐ WS-4 — a bare host reads its station weapon
            if (weapon.IsNull) return 0f;
            ref readonly var ws = ref ctx.Repo.GetComponentRO<WeaponState>(weapon);
            float result = ws.CooldownSecondsRemaining <= 0f && Fdp.Toolkit.Combat.Magazine.Ready(ws) ? 1f : 0f;
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns Current/Max clamped to [0,1] for the Health on ctx.Self.
        /// Returns 0 if Max is 0 or Health is absent.
        /// </summary>
        [UtilityInput("HealthFraction")]
        public static float HealthFraction(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<Health>(ctx.Self)) return 0f;
            ref readonly var h = ref ctx.Repo.GetComponentRO<Health>(ctx.Self);
            float result = h.Max == 0f ? 0f : Math.Clamp(h.Current / h.Max, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns Current/Max clamped to [0,1] for the Health on ctx.Context.
        /// Returns 0 if ctx.Context has no Health or Max is 0.
        /// </summary>
        [UtilityInput("ContactHealthFraction")]
        public static float ContactHealthFraction(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<Health>(ctx.Context)) return 0f;
            ref readonly var h = ref ctx.Repo.GetComponentRO<Health>(ctx.Context);
            float result = h.Max == 0f ? 0f : Math.Clamp(h.Current / h.Max, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns 1 - clamp(distance/MaxRange, 0, 1) where distance is between ctx.Self and ctx.Context.
        /// MaxRange defaults to 1000 m when Params.MaxRange &lt;= 0.
        /// Returns 0 if either entity has no world position (<see cref="TryGetWorldPosition"/>).
        /// </summary>
        [UtilityInput("DistanceToContext")]
        public static float DistanceToContext(in UtilityInputCtx ctx)
        {
            if (!TryGetWorldPosition(ctx.Repo, ctx.Self, out var selfPos) ||
                !TryGetWorldPosition(ctx.Repo, ctx.Context, out var ctxPos)) return 0f;
            float maxRange = ctx.Params.MaxRange > 0f ? ctx.Params.MaxRange : 1000f;
            float distance = Vector3.Distance(selfPos, ctxPos);
            float result   = Math.Clamp(1f - distance / maxRange, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f,
                $"DistanceToContext: not in [0,1] ({result}) — self {ctx.Self.Index} at {selfPos}, context {ctx.Context.Index} at {ctxPos}, maxRange {maxRange}");
            return result;
        }

        // ── Group B: perception ──────────────────────────────────────────────────

        /// <summary>
        /// ⭐ CE-3054 C — the context contact's THREAT: its danger (judged now, <see cref="ThreatDanger"/>) × its freshness in
        /// ctx.Self's memory (<see cref="ThreatFreshness"/>). 0 when the contact is not remembered.
        /// ⛔ SUPERSEDED: the raw memory score clamped to [0,1] — the score saturates at 500, so every contact read 1 for ~44 s.
        /// </summary>
        [UtilityInput("ContactThreatLevel")]
        public static float ContactThreatLevel(in UtilityInputCtx ctx)
        {
            float freshness = ContactFreshness(ctx);
            if (freshness <= 0f) return 0f;
            float result = ThreatDanger.Of(ctx.Repo, ctx.Self, ctx.Context) * freshness;
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>⭐ CE-3054 B — how dangerous the context contact is, in [0,1] (<see cref="ThreatDanger.Of"/>).</summary>
        [UtilityInput("ContactDanger")]
        public static float ContactDanger(in UtilityInputCtx ctx)
            => ThreatDanger.Of(ctx.Repo, ctx.Self, ctx.Context);

        /// <summary>
        /// ⭐ CE-3054 C — how fresh the context contact is in ctx.Self's memory, in [0,1] (1 = tracked long enough to
        /// saturate). 0 when it is not remembered.
        /// </summary>
        [UtilityInput("ContactFreshness")]
        public static float ContactFreshness(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            long targetId = (long)ctx.Context.PackedValue;
            for (int i = 0; i < mem.Count; i++)
                if (mem.EntityIds[i] == targetId) return ThreatFreshness.Of(mem.Freshness[i]);
            return 0f;
        }

        /// <summary>
        /// Returns 1 if ctx.Context was detected visually (Visual bit set in Modalities) in ctx.Self's TargetMemory,
        /// else 0. Returns 0 if ctx.Context is not in TargetMemory or TargetMemory is absent.
        /// </summary>
        [UtilityInput("HasLineOfSight")]
        public static float HasLineOfSight(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            long targetId = (long)ctx.Context.PackedValue;
            for (int i = 0; i < mem.Count; i++)
            {
                if (mem.EntityIds[i] == targetId)
                {
                    float result = (mem.Modalities[i] & (byte)SensorModality.Visual) != 0 ? 1f : 0f;
                    Debug.Assert(result >= 0f && result <= 1f);
                    return result;
                }
            }
            return 0f;
        }

        /// <summary>
        /// ⭐ CE-3054 C — 1 when ctx.Self remembers a LIVE contact (tracked now, or fresh enough —
        /// <see cref="ThreatFreshness.IsLive"/>), else 0.
        /// ⛔ SUPERSEDED: <c>Count &gt; 0</c> — a contact seen once long ago kept an attack posture alive.
        /// </summary>
        [UtilityInput("HaveLiveTarget")]
        public static float HaveLiveTarget(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            for (int i = 0; i < mem.Count; i++)
                // ⭐ CE-3063 ② — identified contacts only: this gates the FIRING postures, and a heard point cannot be shot.
                // ⭐ CE-2120 (R-214) — a KILLED contact is not a target: the corpse stays remembered and tracked, and made the
                //   approach flank it.
                // ⭐ CE-2233 (CIV-0) — nor is a NEUTRAL: a soldier who sees only a civilian takes no firing posture.
                if (!TargetMemory.IsAnonymous(in mem, i) && ThreatFreshness.IsLive(ctx.Repo, ctx.Self, in mem, i)
                    && !ThreatDanger.IsOutOfTheFight(ctx.Repo, new Entity((ulong)mem.EntityIds[i]))
                    && !ThreatDanger.IsNeutralFor(ctx.Repo, ctx.Self, new Entity((ulong)mem.EntityIds[i]))) return 1f;   // ⭐ CE-4649 part D — game for a hunter is no neutral
            return 0f;
        }

        /// <summary>
        /// ⭐ <c>CE-2528</c> (part 1) — <see cref="HaveLiveTarget"/> held over one peek cycle: 1 when ctx.Self has an identified, fighting,
        /// non-neutral contact that is live OR was sensed within <see cref="ThreatFreshness.EngagedHoldSeconds"/> (<see cref="ThreatFreshness.IsEngaged"/>).
        /// CombatPosture's FIRING options read it, so a man's own duck does not end his engagement. 📐 uf-car-shootout: on "live" (seen now)
        /// his posture flipped TakeCover ↔ Suppress every 2 s and he never fired. ⛔ Not for the approach decision: there "live and out of sight"
        /// sends him to a flank or a firing position, and held 8 s it moved men across open ground (of-platoon-attack, village-street-fight).
        /// </summary>
        /// <remarks>⭐ <c>CE-3464</c> (R-2160, user <c>2026-12-13</c>: "CE-3464 leans accepted") — and while he is UNDER FIRE (<see cref="UnderFire"/>
        /// above 0) every remembered identified enemy is his engagement too, seen or not: being shot at by a man he knows of is a fight, and
        /// Suppress fires BLIND at the last-known spot (<c>PostureNodes.Suppress</c>). 📐 rf-pinned-in-open: the window gunman, heard and
        /// remembered, was seen for a moment in 120 s — Pinned held fire ("not seen") until that moment, at 96.5 s.</remarks>
        /// <remarks>⭐⭐ <c>CE-2563</c> (R-2168, behaviors, user <c>2026-12-14</c>: "use your military experience … go ahead") — and a man whose PRIMARY
        /// weapon is a MACHINE GUN counts every remembered identified enemy within his gun's range, seen or not: area fire on known positions is the
        /// support weapon's job (doctrine: the gun keeps the enemy's heads down where it knows him, not only where it sees him); Suppress then fires
        /// his doctrinal bursts (R-2167) blind at the last-known spot, gated by his sector as any round. 📐 pc-defend-house: a posted gunner knew 12
        /// Blue positions ~145 m out, saw none (prone behind cars) and fired 2 rounds in 330 s; a rifleman is unchanged.</remarks>
        [UtilityInput("HaveEngagedTarget")]
        public static float HaveEngagedTarget(in UtilityInputCtx ctx) => Engaged(in ctx, suppressible: false);

        /// <summary>
        /// ⭐⭐ <c>CE-2583</c> — <see cref="HaveEngagedTarget"/> for the SUPPRESS posture: an engaged enemy he does NOT see now and remembers on ANOTHER
        /// FLOOR close by (at least <see cref="OtherFloorMetres"/> above or below him, within <see cref="OtherFloorReachMetres"/> across) does not count —
        /// blind fire into a slab suppresses nobody; the man fighting through a house goes up (or down) to him instead. ⭐ From his own memory's
        /// positions only — the brain reads no world geometry (R-2037); a man he SEES there is fought as before (the stairwell's line of fire).
        /// 📐 tut-1-house-duel with the room alert: the attacker heard the defender 3 m above the stair, Suppress won on "engaged", and he stood
        /// at the stair foot, then backed into a corner, his weapon "hold: not seen" — never climbing. ⭐ <c>CE-2586</c> — nor an unseen man whose last
        /// round the muscle refused as MASKED (<see cref="MaskedAt"/>): a wall between, the same floor.
        /// </summary>
        [UtilityInput("HaveSuppressibleTarget")]
        public static float HaveSuppressibleTarget(in UtilityInputCtx ctx) => Engaged(in ctx, suppressible: true);

        /// <summary>⭐ CE-2583 — how far above or below him an unseen enemy is on another floor (m): a storey is ~3 m.</summary>
        public const float OtherFloorMetres = 2f;
        /// <summary>⭐ CE-2583 — how far across (m) "another floor" reaches: the house he is in, not a window 20 m up the street.</summary>
        public const float OtherFloorReachMetres = 10f;

        private static float Engaged(in UtilityInputCtx ctx, bool suppressible)
        {
            if (!ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            bool firedOn = UnderFire(in ctx) > 0f;
            float gunReach = SupportWeaponReach(ctx.Repo, ctx.Self, out var at);
            bool placed = suppressible && ctx.Repo.HasComponent<SimTransform>(ctx.Self);
            var me = placed ? ctx.Repo.GetComponentRO<SimTransform>(ctx.Self).Position : default;
            for (int i = 0; i < mem.Count; i++)
                if (!TargetMemory.IsAnonymous(in mem, i)
                    && (firedOn || ThreatFreshness.IsEngaged(ctx.Repo, ctx.Self, in mem, i)
                        || (gunReach > 0f && new Vector2(mem.PositionsX[i] - at.X, mem.PositionsY[i] - at.Y).LengthSquared() <= gunReach * gunReach))
                    && !ThreatDanger.IsOutOfTheFight(ctx.Repo, new Entity((ulong)mem.EntityIds[i]))
                    && !ThreatDanger.IsNeutralFor(ctx.Repo, ctx.Self, new Entity((ulong)mem.EntityIds[i]))
                    && !(suppressible && Unsuppressible(ctx.Repo, ctx.Self, in mem, i, placed, me))) return 1f;
            return 0f;
        }

        // ⭐ CE-2583 / CE-2586 / CE-2588 — an engaged man Suppress cannot reach: unseen now AND (on another floor close by, within CloseUnseenMetres,
        //   or his last round at him refused MASKED)
        private static bool Unsuppressible(EntityRepository repo, Entity self, in TargetMemory mem, int i, bool placed, Vector3 me)
        {
            long id = mem.EntityIds[i];
            if (SeesNow(repo, self, id)) return false;
            return (placed && (OnAnotherFloor(in mem, i, me) || CloseUnseen(in mem, i, me))) || MaskedAt(repo, self, id);
        }

        /// <summary>⭐ <c>CE-2588</c> — how close (m, 3-D) an UNSEEN man is "behind a wall or a floor": not seeing a man this near whom he hears
        /// means something solid is between them — a room's wall, a floor, a stair's slab.</summary>
        public const float CloseUnseenMetres = 8f;

        /// <summary>
        /// ⭐⭐ <c>CE-2588</c> (user, 2026-12-16: <i>"why does the defender want to suppress anyone inside the house? Does it make sense?"</i>) —
        /// an enemy he does not see now, remembered within <see cref="CloseUnseenMetres"/>: suppressing him fires into the wall or the floor
        /// between them, gives the shooter away and spends the laid aim the 6th sense gave him (CE-2583). He keeps his weapon up toward the
        /// sound (FaceHeard) and fires when he SEES him; an attacker takes him to a line (AdvanceAndAttack). 📐 bd-sixth-sense-clear: the
        /// posted defender upstairs fired two blind rounds at the attacker heard 5.4 m off on the stair (1.9 m below his floor — under
        /// <see cref="OtherFloorMetres"/>); the floor slab stopped both 3.6 m out, and the attacker came up and saw him first. Those were the
        /// PEEK's burst (<c>PeekAndFireNodes.StartBurst</c>, which reads <see cref="CloseUnseen(Vector3, Vector3)"/> too); this keeps Suppress
        /// from doing the same. ⭐ The remembered positions only — the brain traces nothing (R-2037).
        /// </summary>
        private static bool CloseUnseen(in TargetMemory mem, int i, Vector3 me)
            => CloseUnseen(me, new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]));

        /// <summary>⭐ <c>CE-2588</c> — the ONE "too close to fire at unseen" test: <paramref name="at"/> (where he places an enemy he does not
        /// see) within <see cref="CloseUnseenMetres"/> of <paramref name="me"/>. Read by Suppress's engagement (above) and by the peek's blind
        /// burst (<c>PeekAndFireNodes.StartBurst</c>).</summary>
        public static bool CloseUnseen(Vector3 me, Vector3 at)
            => Vector3.DistanceSquared(me, at) <= CloseUnseenMetres * CloseUnseenMetres;

        /// <summary>⭐ CE-2586 — how long a MASKED refusal of a round at an unseen man counts (s): over the posture's 0.2 s cadence and the
        /// re-aim between rounds.</summary>
        public const double MaskedHoldSeconds = 1.5;

        /// <summary>
        /// ⭐⭐ <c>CE-2586</c> — his weapon row says <see cref="Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Masked"/> AT this man, written within
        /// <see cref="MaskedHoldSeconds"/>: the MUSCLE refused the round because the world stops it (a wall — R-3018; the brain traces nothing,
        /// R-2037). With the man unseen (<see cref="Unsuppressible"/>) that is "cannot suppress from here": Suppress loses and the posture takes him
        /// to a line. 📐 tut-1b-house-duel-plan: 4 m apart either side of a wall, every round Masked for 50 s, he never moved.
        /// ⛔ Not for a man he SEES (a window man's sill-masked muzzle keeps his Suppress — PeekAndFire re-peeks, CE-2218).
        /// </summary>
        private static bool MaskedAt(EntityRepository repo, Entity self, long id)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>()
                || !repo.HasComponent<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(self)) return false;
            ref readonly var row = ref repo.GetComponentRO<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(self).Weapon;
            if (row.Reason != Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Masked || (long)row.Target.PackedValue != id) return false;
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            return now - (double)row.At <= MaskedHoldSeconds;
        }

        private static bool OnAnotherFloor(in TargetMemory mem, int i, Vector3 me)
        {
            float dz = MathF.Abs(mem.PositionsZ[i] - me.Z);
            float dx = mem.PositionsX[i] - me.X, dy = mem.PositionsY[i] - me.Y;
            return dz >= OtherFloorMetres && dx * dx + dy * dy <= OtherFloorReachMetres * OtherFloorReachMetres;
        }

        // a sensor holds this contact RIGHT NOW by sight (ThreatInSight's test, for one id)
        private static bool SeesNow(EntityRepository repo, Entity self, long id)
        {
            if (!repo.HasComponent<ActiveSensorTracks>(self)) return false;
            ref readonly var tracks = ref repo.GetComponentRO<ActiveSensorTracks>(self);
            for (int t = 0; t < tracks.Count; t++)
                if (tracks.EntityIds[t] == id && (tracks.Modalities[t] & (byte)SensorModality.Visual) != 0) return true;
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-3084</c> (<c>docs/DESIGN_Decision_Layer.md</c> §3.3e F1) — 1 when a sensor holds, RIGHT NOW and by SIGHT, a contact
        /// ctx.Self remembers as identified (<see cref="ActiveSensorTracks"/> with the Visual modality, CE-3060), else 0. A self
        /// input: it needs no context entity. ⛔ Not <see cref="HasLineOfSight"/> (needs a context; and the memory's modality is
        /// OR-accumulated — ever seen, not seen now) and not <c>FindThreatsInView</c> (its faction filter is absolute — 0 keeps nothing).
        /// </summary>
        /// <summary>
        /// ⭐ <c>WL-4</c> W-12f (📄 docs/DESIGN_Weapon_Layers.md §5f L-6) — 1 when ctx.Self has a mount that THROWS an indirect warhead
        /// (a grenade: indirect, hand speed) with rounds left, else 0. A self input. It is what lets the approach decision offer
        /// <c>CloseToThrow</c> to a grenadier only — a rifleman scores 0 and flanks.
        /// </summary>
        [UtilityInput("CarriesThrowable")]
        public static float CarriesThrowable(in UtilityInputCtx ctx)
            => Fdp.Toolkit.Combat.HiddenTargetThrow.ThrowableMount(ctx.Repo, ctx.Self, out _, out _, out _, out _) ? 1f : 0f;

        [UtilityInput("ThreatInSight")]
        public static float ThreatInSight(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<ActiveSensorTracks>(ctx.Self) || !ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var tracks = ref ctx.Repo.GetComponentRO<ActiveSensorTracks>(ctx.Self);
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            for (int t = 0; t < tracks.Count; t++)
            {
                if ((tracks.Modalities[t] & (byte)SensorModality.Visual) == 0) continue;
                for (int i = 0; i < mem.Count; i++)
                    if (mem.EntityIds[i] == tracks.EntityIds[t] && !TargetMemory.IsAnonymous(in mem, i)
                        && !ThreatDanger.IsOutOfTheFight(ctx.Repo, new Entity((ulong)mem.EntityIds[i]))   // ⭐ CE-2120 — a corpse is no threat
                        && !ThreatDanger.IsNeutralFor(ctx.Repo, ctx.Self, new Entity((ulong)mem.EntityIds[i]))) return 1f;   // ⭐ CE-2233 — nor a neutral (⭐ CE-4649 part D: but game is no neutral to a hunter)
            }
            return 0f;
        }

        /// <summary>
        /// ⭐ CE-3054 C — the enemy's share of the strength in play: Σ danger of every REMEMBERED contact ÷ (that sum + the
        /// unit's own strength, <see cref="ThreatDanger.OwnStrength"/>). Freshness is NOT applied — hidden does not mean
        /// harmless (R-194, Decision Layer G1). One armed enemy vs a healthy armed unit = 0.5. 0 with nothing remembered.
        /// ⛔ SUPERSEDED: Σ raw scores ÷ (health × 16) — the scores DECAYED, so a hidden enemy made the unit braver.
        /// </summary>
        [UtilityInput("EnemyStrengthRatio")]
        public static float EnemyStrengthRatio(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<TargetMemory>(ctx.Self)) return 0f;
            ref readonly var mem = ref ctx.Repo.GetComponentRO<TargetMemory>(ctx.Self);
            if (mem.Count == 0) return 0f;

            float enemy = 0f;
            for (int i = 0; i < mem.Count; i++)
                enemy += ThreatDanger.OfSlot(ctx.Repo, ctx.Self, in mem, i);   // ⭐ CE-3063 ② — a heard tank counts (K3)

            float total = enemy + ThreatDanger.OwnStrength(ctx.Repo, ctx.Self);
            float result = total <= 0f ? 0f : Math.Clamp(enemy / total, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        // ── Group C: EQS ─────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the top-result score from the EQS sensor child matching ctx.Params.BlueprintId.
        /// Returns 0 if no matching sensor, a sensor that never answered, or an empty answer.
        /// ⭐ <c>CE-4652</c> — a sensor RE-ASKED (re-pointed at a new threat, <c>EqsChildSensor.Refresh</c>) scores its LAST answer's top until
        /// the new one lands (<see cref="EqsCognitiveBuffer.PendingTopScore"/>): "not answered yet" is not "no cover". 📐 Read as 0 it flipped
        /// the posture TakeCover ⇄ HoldProne every refresh (uf-squad-under-fire: ~0.5 s, no aimed fire).
        /// </summary>
        [UtilityInput("EqsTopScore")]
        public static float EqsTopScore(in UtilityInputCtx ctx)
        {
            if (!TryFindEqsChild(ctx.Repo, ctx.Self, ctx.Params.BlueprintId, out var child)) return 0f;
            ref readonly var buf = ref ctx.Repo.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buf.IsReady) return Math.Clamp(buf.PendingTopScore, 0f, 1f);
            if (buf.Count == 0) return 0f;
            float result = Math.Clamp(buf.GetTop().Score, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns (float)Count / 16 for the EQS sensor child matching ctx.Params.BlueprintId.
        /// Returns 0 if no matching sensor or buffer not ready.
        /// </summary>
        [UtilityInput("EqsResultCount")]
        public static float EqsResultCount(in UtilityInputCtx ctx)
        {
            if (!TryFindEqsChild(ctx.Repo, ctx.Self, ctx.Params.BlueprintId, out var child)) return 0f;
            ref readonly var buf = ref ctx.Repo.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buf.IsReady) return 0f;
            float result = Math.Clamp((float)buf.Count / 16f, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        // ── Group D: assignment / misc ───────────────────────────────────────────

        /// <summary>
        /// Returns 1 if ctx.Self is assigned to ctx.Context in the squad leader's ThreatMatrixAssignmentState.
        /// Returns 1 (neutral pass) if ctx.Self has no UnitSubordinate, the commander has no Blackboard1024
        /// or UnitRoster, the member index is not found, or no assignment has been made yet (handle==0).
        /// Returns 0 only when an explicit non-zero assignment exists and it does not match ctx.Context.
        /// </summary>
        [UtilityInput("IsAssignedTarget")]
        public static float IsAssignedTarget(in UtilityInputCtx ctx)
        {
            // ⭐ CE-3158 G4 — the ONE reader of the squad's assignment (the fire-from-cover node locks onto the same answer)
            if (!SquadAssignment.TargetOf(ctx.Repo, ctx.Self, out long assignedHandle)) return 1f;
            float result = assignedHandle == (long)ctx.Context.PackedValue ? 1f : 0f;
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Phase 1 stub returning 0.
        /// Phase 2 will scan nearby entities for friendly units advancing toward ctx.Context.
        /// </summary>
        [UtilityInput("AllyAdvancingNearby")]
        public static float AllyAdvancingNearby(in UtilityInputCtx ctx)
        {
            // Phase 2 pending: requires spatial query for nearby advancing allies.
            return 0f;
        }

        /// <summary>
        /// Returns ctx.Params.MaxRange as a constant value in [0,1].
        /// Useful for injecting a design-time constant into a consideration chain.
        /// </summary>
        [UtilityInput("Constant")]
        public static float Constant(in UtilityInputCtx ctx)
        {
            float result = Math.Clamp(ctx.Params.MaxRange, 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// Returns a score based on how well the target (ctx.Context) falls within the weapon's effective range.
        /// Finds the child entity whose WeaponMountInfo.MountIndex matches ctx.Params.MountIndex and
        /// whose PartMetadata.ParentEntity is ctx.Self (or ctx.Self itself when it carries WeaponMountInfo).
        /// Returns distance / effectiveRange (unclamped; the decision's curve reads it — WeaponSelection: ≈ 1 inside the range).
        /// ⭐ <c>CE-3089</c> (G7, W6): an UNKNOWN range or position returns <see cref="RangeUnknown"/> (far out of range), not 0 —
        /// under the "in range" curve 0 means point blank, the best score, so an unknown mount would win.
        /// </summary>
        /// <summary>⭐ <c>CE-3089</c> — what <see cref="WeaponRangeBandFit"/> returns when it cannot tell: ten times the range.</summary>
        public const float RangeUnknown = 10f;

        [UtilityInput("WeaponRangeBandFit")]
        public static float WeaponRangeBandFit(in UtilityInputCtx ctx)
        {
            if (!TryGetWorldPosition(ctx.Repo, Fdp.Toolkit.Combat.CombatTkb.OwnerOf(ctx.Repo, ctx.Self), out var selfPos) ||
                !TryGetWorldPosition(ctx.Repo, ctx.Context, out var ctxPos)) return RangeUnknown;

            // ⭐ CE-3089 — a mount CHILD stands where its owner stands: it carries no SimTransform in production (CombatTkbTranslator
            //   makes WeaponState + WeaponMountInfo + PartMetadata only), so the shooter's position is the owner's. Measured live: every
            //   TOW child scored 0 here (RangeUnknown) — the test helper's children carried a SimTransform and hid it.
            float effectiveRange = MountRange(ctx.Repo, ctx.Self, ctx.Params.MountIndex);
            if (effectiveRange <= 0f) return RangeUnknown;

            float distance = Vector3.Distance(selfPos, ctxPos);
            float result   = distance / effectiveRange;
            return result;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3071</c> (R-212, A1) — the share of a kill one hit of this mount does to the context target, through the
        /// SAME <see cref="Fdp.Toolkit.Combat.ArmorModel"/> the simulation applies: <c>min(1, damage / target Health.Max)</c> at
        /// the face the target currently shows this unit. The mount's numbers and the target's armour come from the TKB by type
        /// (<see cref="Fdp.Toolkit.Combat.CombatTkb"/>); the target's maximum is its OWN <c>Health.Max</c> (scenarios override it),
        /// else its TKB <c>MaxHealth</c>. An unknown munition scores as the flat default damage. 0 with no target.
        /// <para>⛔ Was a copy of <see cref="WeaponRangeBandFit"/> ("Phase 2+ will incorporate armor"), so the AI judged a 25 mm
        /// against a tank by range alone.</para>
        /// </summary>
        [UtilityInput("WeaponEffectivenessVsTarget")]
        public static float WeaponEffectivenessVsTarget(in UtilityInputCtx ctx)
        {
            var repo = ctx.Repo;
            if (ctx.Context.IsNull || !repo.IsAlive(ctx.Context)) return 0f;

            var mount = MountNumbers(repo, ctx.Self, ctx.Params.MountIndex);
            var shooter = Fdp.Toolkit.Combat.CombatTkb.OwnerOf(ctx.Repo, ctx.Self);
            // ⭐⭐ M8 (D-I; DESIGN_Missiles_And_Ammo §2) — the expected damage of ONE round, through the SAME rule the weapon brain picks
            //   its round with (AmmoChoice.ExpectedDamage — R-212 A1, one formula): the face the shot would meet in 3-D (M1, eye → the
            //   target's middle), the column its penetrator reads (M2), the RESOLVED penetration (R-217 — ⛔ it read the mount's own
            //   number), and an HE warhead's area at distance 0. A mount with a loadout is scored with its BEST round for this target.
            long ammo = mount != null ? unchecked((long)mount.AmmoGuid) : 0L;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.AmmoLoadout>()
                && repo.HasComponent<Fdp.Toolkit.Combat.Components.AmmoLoadout>(ctx.Self))
            {
                var load = repo.GetComponentRO<Fdp.Toolkit.Combat.Components.AmmoLoadout>(ctx.Self);
                int best = Fdp.Toolkit.Combat.AmmoChoice.Best(repo, load, mount, shooter, ctx.Context);
                if (best >= 0) ammo = load.AmmoAt(best);
            }
            float damage = mount != null
                ? Fdp.Toolkit.Combat.AmmoChoice.ExpectedDamage(repo, shooter, ctx.Context, mount, ammo)
                : Fdp.Toolkit.Combat.ArmorModel.HitDamage(0f, 0f, 0f);

            float maxHealth = repo.HasComponent<Health>(ctx.Context) ? repo.GetComponentRO<Health>(ctx.Context).Max : 0f;
            if (maxHealth <= 0f) maxHealth = Fdp.Toolkit.Combat.CombatTkb.PlatformOf(repo, ctx.Context)?.MaxHealth ?? 0f;

            // ⭐⭐ AQ85 F (R-216) — × the chance the round HITS, from the SAME HitModel the shot uses (σ of this unit firing this
            //   mount; the target's collider circle; the range). σ = 0 (no DispersionMils) ⇒ 1, so every type that has not opted in
            //   scores exactly as before. ⭐ CE-1223 — UnderFire is replicated (dtUnderFire, Muscle → every node), so the Brain's
            //   copy of the shooter carries the Muscle's stamp and the estimate includes suppression, one wire hop late.
            var owner = Fdp.Toolkit.Combat.CombatTkb.OwnerOf(repo, ctx.Self);
            float sigma = Fdp.Toolkit.Combat.HitModel.Sigma(repo, owner, mount, Fdp.Toolkit.Combat.HitModel.Now(repo));
            // ⭐ CE-2436 AU-7 (A-10, R-2110) — the SAME shot the muscle fires: at a target in the air the aim error is 2-D and widens with its
            //   speed; a shotgun's pellets cover its pattern and are spent past its range (HitModel.ShotHitChance)
            bool air = Fdp.Toolkit.Motion.Locomotions.InAir(repo, ctx.Context);
            if (air) sigma *= Fdp.Toolkit.Combat.HitModel.AirFactor(repo, ctx.Context);
            int pellets = mount?.Pellets ?? 0;
            if ((sigma > 0f || pellets > 1) && TryGetWorldPosition(repo, owner, out var from) && TryGetWorldPosition(repo, ctx.Context, out var to))
            {
                float radius = repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(ctx.Context)
                    ? repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(ctx.Context).Radius
                    : Fdp.Toolkit.Combat.HitModel.DefaultTargetRadius;
                damage *= Fdp.Toolkit.Combat.HitModel.ShotHitChance(sigma, Vector3.Distance(from, to), radius, air, pellets,
                                                                      mount?.PelletSpreadMils ?? 0f, mount?.Range ?? 0f);
            }

            float result = maxHealth > 0f ? Math.Clamp(damage / maxHealth, 0f, 1f) : (damage > 0f ? 1f : 0f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2451</c> D-9 (user-approved `2026-11-19`) — 0 when this mount is ANTI-ARMOUR, the context target is UNARMOURED (a man, an
        /// animal) and the unit has another loaded mount that can hurt him (<see cref="Fdp.Toolkit.Combat.WeaponChoice.HeldForArmour"/>), else 1.
        /// A Step consideration in <c>WeaponSelectionDecision</c>: the RPG scores 0 against a rifleman while the rifle has rounds — Aggregate
        /// Squad R-3 made true. ⛔ Kept apart from <see cref="WeaponEffectivenessVsTarget"/>, which stays the share of a kill.
        /// </summary>
        [UtilityInput("MountSuitsTarget")]
        public static float MountSuitsTarget(in UtilityInputCtx ctx)
        {
            if (ctx.Context.IsNull || !ctx.Repo.IsAlive(ctx.Context)) return 1f;
            var owner = Fdp.Toolkit.Combat.CombatTkb.OwnerOf(ctx.Repo, ctx.Self);
            return Fdp.Toolkit.Combat.WeaponChoice.HeldForArmour(ctx.Repo, owner, MountNumbers(ctx.Repo, ctx.Self, ctx.Params.MountIndex), ctx.Context) ? 0f : 1f;
        }

        /// <summary>The ammunition count at which <see cref="RoundsLeft"/> reaches 1.</summary>
        public const float RoundsLeftFullScale = 300f;

        /// <summary>
        /// ⭐ <c>CE-3071</c> (design §9) — how many rounds this mount has left, on a log scale:
        /// <c>ln(1 + ammo) / ln(1 + 300)</c>, clamped to [0,1]. With 7 TOW rounds (0.36) and 300 of 25 mm (1) the scarce round
        /// is saved for the target only it can hurt. 0 with no <see cref="WeaponState"/>.
        /// </summary>
        [UtilityInput("RoundsLeft")]
        public static float RoundsLeft(in UtilityInputCtx ctx)
        {
            var weapon = WeaponOf(in ctx);   // ⭐ WS-4
            if (weapon.IsNull) return 0f;
            int ammo = ctx.Repo.GetComponentRO<WeaponState>(weapon).Ammo;
            float result = ammo <= 0 ? 0f : Math.Clamp(MathF.Log(1f + ammo) / MathF.Log(1f + RoundsLeftFullScale), 0f, 1f);
            Debug.Assert(result >= 0f && result <= 1f);
            return result;
        }

        /// <summary>⭐ WS-4 — the WeaponState these inputs read for <c>ctx.Self</c>: its own, else (a bare host) its station weapon's
        /// (<see cref="Fdp.Toolkit.Combat.WeaponSystems.WeaponOf"/>). A mount (weapon selection's Self) carries its own, as before.</summary>
        private static Entity WeaponOf(in UtilityInputCtx ctx) => Fdp.Toolkit.Combat.WeaponSystems.WeaponOf(ctx.Repo, ctx.Self);

        // ── RegisterAll ──────────────────────────────────────────────────────────

        /// <summary>
        /// Registers every standard input reader into <see cref="UtilityInputRegistrar"/>.
        /// Call once at application startup before any scoring pass.
        /// </summary>
        /// <summary>⭐ AQ102 A — how long a hit or a near miss keeps the unit fully "under fire" (s), and when it has worn off (s).</summary>
        public const double UnderFireFullSeconds = 1.5, UnderFireSeconds = 4.0;

        /// <summary>
        /// ⭐ <c>CE-2356</c> (AQ102 A, R-2072) — 1 when ctx.Self was hit or near-missed within <see cref="UnderFireFullSeconds"/>, falling
        /// linearly to 0 at <see cref="UnderFireSeconds"/> (the newer of the two, <see cref="RecentSensesOf"/>). A self input: what makes an
        /// UNHURT man duck — 📐 before it, TakeCover carried only health (0 at full health) and could never win for him.
        /// </summary>
        [UtilityInput("UnderFire")]
        public static float UnderFire(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.RecentSenses>(ctx.Self)) return 0f;
            ref readonly var rs = ref ctx.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.RecentSenses>(ctx.Self);
            double last = double.NegativeInfinity;
            if (rs.TryGetLast(Fdp.Toolkit.Perception.Events.SensorChange.Hit, out double hit)) last = hit;
            if (rs.TryGetLast(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, out double miss) && miss > last) last = miss;
            if (double.IsNegativeInfinity(last)) return 0f;
            double now = ctx.Repo.HasSingleton<GlobalTime>() ? ctx.Repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            double age = now - last;
            if (age <= UnderFireFullSeconds) return 1f;
            if (age >= UnderFireSeconds) return 0f;
            return (float)(1.0 - (age - UnderFireFullSeconds) / (UnderFireSeconds - UnderFireFullSeconds));
        }

        /// <summary>
        /// ⭐ <c>CE-2356</c> (AQ102 A, reworked) — what makes a man want to get down: how hurt he is (1 − health) or how freshly he is shot
        /// at (<see cref="UnderFire"/>), whichever is more. 📐 A product of a health floor and an under-fire boost (the first build) made
        /// an UNHURT man with nobody shooting score HoldProne over Hold and AdvanceAndAttack (StarterPackIntegrationTests SC-SP-03 / -04):
        /// out of fire this is exactly the old 1 − health (CE-3090: a wounded man holds prone), under fire it is 1 for anyone.
        /// </summary>
        [UtilityInput("HurtOrUnderFire")]
        public static float HurtOrUnderFire(in UtilityInputCtx ctx) => Math.Max(1f - HealthFraction(in ctx), UnderFire(in ctx));

        // ── ⭐ CE-2271 (TS-5, R-2075) — temperament and stress, as MODIFIERS: each only ever DAMPS an option and reads EXACTLY 1.0 for a man
        //    with no temperament and no stress, so every existing score is bit-identical (a Modify, never a Consider — §7.3). ──

        /// <summary>His bravery as a signed lean: <c>a = 2 × effective RiskAcceptance − 1</c> (−1 … +1, 0 for the ordinary man).</summary>
        private static float Lean(in UtilityInputCtx ctx)
            => 2f * Fdp.Toolkit.Behavior.Components.TemperamentOf.Effective(ctx.Repo, ctx.Self,
                   Fdp.Toolkit.Behavior.Components.TemperamentTrait.RiskAcceptance) - 1f;

        /// <summary>⭐ TS-5 — a CAUTIOUS man advances less: <c>1 − 0.5 × max(0, −a)</c>. 1.0 for the ordinary and the bold.</summary>
        [UtilityInput("CautionDamp")]
        public static float CautionDamp(in UtilityInputCtx ctx) => 1f - 0.5f * Math.Max(0f, -Lean(in ctx));

        /// <summary>⭐ TS-5 — a BOLD man takes cover, lies down and flees less: <c>1 − 0.5 × max(0, a)</c>. 1.0 for the ordinary and the cautious.</summary>
        [UtilityInput("AggressionDamp")]
        public static float AggressionDamp(in UtilityInputCtx ctx) => 1f - 0.5f * Math.Max(0f, Lean(in ctx));

        /// <summary>⭐ TS-5 — a STRESSED man advances and suppresses less: <c>1 − Stress</c>. 1.0 with no stress.</summary>
        [UtilityInput("StressDamp")]
        public static float StressDamp(in UtilityInputCtx ctx)
        {
            if (!ctx.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.Stress>()
                || !ctx.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.Stress>(ctx.Self)) return 1f;
            return 1f - Math.Clamp(ctx.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.Stress>(ctx.Self).Level, 0f, 1f);
        }

        /// <summary>⭐ <c>CE-8325</c> (village-street-mg-flank) — a TRAINED man (Regular or better) carrying out a SUPERIOR's order does not
        /// withdraw on his own (0): doctrine — a soldier hit but able to fight does self-aid and takes cover with his team; only his leader
        /// orders a move back. 1 (no damping) for a man acting on his own (SOP, reaction, operator), an irregular (Militia, Untrained) or a
        /// man whose stress BROKE him (<see cref="Fdp.Toolkit.Behavior.Components.Stress.Broken"/> — breaking is the stress model's, not this).
        /// 📐 live: a Regular at 52 % health, ordered to his stack point at the gun house, chose Flee and walked 100 m back across open
        /// gardens, stress 0, unfired at for 20 s.</summary>
        [UtilityInput("UnderOrdersDamp")]
        public static float UnderOrdersDamp(in UtilityInputCtx ctx)
        {
            var repo = ctx.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>()
                || !repo.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(ctx.Self)
                || repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.BehaviorState>(ctx.Self).Origin != Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior) return 1f;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.Stress>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.Stress>(ctx.Self)
                && repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.Stress>(ctx.Self).Broken != 0) return 1f;
            return Fdp.Toolkit.Behavior.Components.ProficiencyOf.Tier(repo, ctx.Self) >= Fdp.Toolkit.Behavior.Components.ProficiencyTier.Regular ? 0f : 1f;
        }

        public static void RegisterAll()
        {
            UtilityInputReaderStore.Register(StandardInputIds.AmmoFraction,             &AmmoFraction);
            UtilityInputReaderStore.Register(StandardInputIds.WeaponHasAmmo,            &WeaponHasAmmo);
            UtilityInputReaderStore.Register(StandardInputIds.WeaponReadiness,          &WeaponReadiness);
            UtilityInputReaderStore.Register(StandardInputIds.HealthFraction,           &HealthFraction);
            UtilityInputReaderStore.Register(StandardInputIds.ContactHealthFraction,    &ContactHealthFraction);
            UtilityInputReaderStore.Register(StandardInputIds.DistanceToContext,        &DistanceToContext);
            UtilityInputReaderStore.Register(StandardInputIds.ContactThreatLevel,       &ContactThreatLevel);
            UtilityInputReaderStore.Register(StandardInputIds.HasLineOfSight,           &HasLineOfSight);
            UtilityInputReaderStore.Register(StandardInputIds.HaveLiveTarget,           &HaveLiveTarget);
            UtilityInputReaderStore.Register(StandardInputIds.HaveEngagedTarget,        &HaveEngagedTarget);   // ⭐ CE-2528
            UtilityInputReaderStore.Register(StandardInputIds.HaveSuppressibleTarget,   &HaveSuppressibleTarget);   // ⭐ CE-2583
            UtilityInputReaderStore.Register(StandardInputIds.EnemyStrengthRatio,       &EnemyStrengthRatio);
            UtilityInputReaderStore.Register(StandardInputIds.ContactDanger,            &ContactDanger);
            UtilityInputReaderStore.Register(StandardInputIds.ContactFreshness,         &ContactFreshness);
            UtilityInputReaderStore.Register(StandardInputIds.EqsTopScore,              &EqsTopScore);
            UtilityInputReaderStore.Register(StandardInputIds.EqsResultCount,           &EqsResultCount);
            UtilityInputReaderStore.Register(StandardInputIds.IsAssignedTarget,         &IsAssignedTarget);
            UtilityInputReaderStore.Register(StandardInputIds.AllyAdvancingNearby,      &AllyAdvancingNearby);
            UtilityInputReaderStore.Register(StandardInputIds.Constant,                 &Constant);
            UtilityInputReaderStore.Register(StandardInputIds.WeaponRangeBandFit,       &WeaponRangeBandFit);
            UtilityInputReaderStore.Register(StandardInputIds.WeaponEffectivenessVsTarget, &WeaponEffectivenessVsTarget);
            UtilityInputReaderStore.Register(StandardInputIds.RoundsLeft,               &RoundsLeft);
            UtilityInputReaderStore.Register(StandardInputIds.MountSuitsTarget,         &MountSuitsTarget);   // ⭐ CE-2451 D-9
            UtilityInputReaderStore.Register(StandardInputIds.ThreatInSight,            &ThreatInSight);
            UtilityInputReaderStore.Register(StandardInputIds.CarriesThrowable,         &CarriesThrowable);
            UtilityInputReaderStore.Register(StandardInputIds.UnderFire,                &UnderFire);
            UtilityInputReaderStore.Register(StandardInputIds.HurtOrUnderFire,          &HurtOrUnderFire);   // ⭐ CE-2356
            UtilityInputReaderStore.Register(StandardInputIds.CautionDamp,              &CautionDamp);       // ⭐ CE-2271
            UtilityInputReaderStore.Register(StandardInputIds.AggressionDamp,           &AggressionDamp);
            UtilityInputReaderStore.Register(StandardInputIds.StressDamp,               &StressDamp);
            UtilityInputReaderStore.Register(StandardInputIds.UnderOrdersDamp,          &UnderOrdersDamp);   // ⭐ CE-8325
            UtilityInputReaderStore.Register(StandardInputIds.BatteryLeft,              &BatteryLeft);       // ⭐ CE-2512
        }

        /// <summary>
        /// ⭐ CE-2512 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9 DR-8) — the charge left (0 … 1) of the drone the subject flies (the subject itself when it is one,
        /// else through his station — <see cref="Fdp.Toolkit.Behavior.Devices.OperatedDrones"/>). ⭐ NaN — NOT APPLICABLE — once the drone has had a <c>drone.fast-drain</c> this run
        /// (never penalise the exercise's own fault): a <c>Sample</c> reading NaN skips itself. 0 with no drone.
        /// </summary>
        [UtilityInput("BatteryLeft")]
        public static float BatteryLeft(in UtilityInputCtx ctx)
        {
            var drone = Fdp.Toolkit.Behavior.Devices.OperatedDrones.Of(ctx.Repo, ctx.Self);
            if (drone.IsNull) return 0f;
            if (ctx.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() && ctx.Repo.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(drone))
            {
                ref readonly var m = ref ctx.Repo.GetComponentRO<Fdp.Toolkit.Malfunctions.Malfunctions>(drone);
                for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++)
                    if (m.Rows[i].Kind == Fdp.Toolkit.Malfunctions.DroneMalfunctions.FastDrain) return float.NaN;   // any drain this run (live or ended)
            }
            return Fdp.Toolkit.Motion.DroneBatteries.Remaining(ctx.Repo, drone);
        }

        // ── Private helpers ──────────────────────────────────────────────────────

        /// <summary>
        /// Finds the first child entity of <paramref name="owner"/> whose EqsSensor.BlueprintId
        /// matches <paramref name="blueprintId"/>.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-2071</c> — the unit's sensor running <paramref name="blueprintId"/>, through the ONE lookup
        /// (<see cref="Fdp.Toolkit.Perception.Sensors.UnitSensors.OfTemplate"/>: the current run's own sensor, then the TKB's,
        /// then any other, lowest part id). 🔴 Was a private scan that took the FIRST matching child in query order, so with
        /// two sensors on one template it could read another run's stale results. Read only; never cached.
        /// </summary>
        private static bool TryFindEqsChild(EntityRepository repo, Entity owner, uint blueprintId, out Entity child)
        {
            child = Fdp.Toolkit.Perception.Sensors.UnitSensors.OfTemplate(repo, owner, blueprintId);
            return !child.IsNull && repo.HasComponent<EqsCognitiveBuffer>(child);
        }

        /// <summary>
        /// ⭐ <c>CE-3071</c> (A3 revised, A4) — the TKB numbers of the mount <paramref name="self"/> stands for: a mount child
        /// (its <see cref="WeaponMountInfo.MountIndex"/>, its parent's type), or the unit itself (<paramref name="mountIndex"/>,
        /// its own type — mount 0 lives on the unit). Null when the world or the type carries none.
        /// </summary>
        /// <summary>⭐ <c>CE-2563</c> (R-2168) — the range of <paramref name="self"/>'s PRIMARY weapon when it is a machine gun (his own mount 0), with
        /// where he stands; 0 for any other man (a rifleman, a grenadier, a vehicle's crew through their own mounts).</summary>
        private static float SupportWeaponReach(EntityRepository repo, Entity self, out Vector3 at)
        {
            at = default;
            var mount = Fdp.Toolkit.Combat.CombatTkb.MountOf(repo, self, 0);
            if (mount == null || mount.Category != Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun || mount.Range <= 0f) return 0f;
            return TryGetWorldPosition(repo, self, out at) ? mount.Range : 0f;
        }

        private static Fdp.Toolkit.Tkb.Domain.WeaponMountDto? MountNumbers(EntityRepository repo, Entity self, int mountIndex)
        {
            if (repo.HasComponent<WeaponMountInfo>(self))
                mountIndex = repo.GetComponentRO<WeaponMountInfo>(self).MountIndex;
            return Fdp.Toolkit.Combat.CombatTkb.MountOf(repo, Fdp.Toolkit.Combat.CombatTkb.OwnerOf(repo, self), mountIndex);
        }

        /// <summary>
        /// ⭐ <c>CE-3071</c> (A4) — the effective range of the mount <paramref name="self"/> stands for: the mount's OWN TKB
        /// range (the TOW is not the 25 mm), else the legacy <see cref="WeaponMountInfo.EffectiveRange"/> stamped on a mount child
        /// (the platform's primary range). 0 when neither is known.
        /// </summary>
        private static float MountRange(EntityRepository repo, Entity self, int mountIndex)
        {
            var dto = MountNumbers(repo, self, mountIndex);
            if (dto != null && dto.Range > 0f) return dto.Range;
            return TryFindMountChild(repo, self, mountIndex, out var child)
                ? repo.GetComponentRO<WeaponMountInfo>(child).EffectiveRange
                : 0f;
        }

        /// <summary>
        /// Finds the first child entity of <paramref name="owner"/> whose WeaponMountInfo.MountIndex
        /// matches <paramref name="mountIndex"/>. If <paramref name="owner"/> itself carries
        /// <see cref="WeaponMountInfo"/>, it is returned directly (self-mount case).
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-3070</c> — an entity's world position: its <see cref="SimTransform"/>, or, for a part without one
        /// (a weapon mount), its parent's. ⛔ NOT the geographic <c>Position</c>: no Hrot node registers it, so both
        /// distance readers returned 0 live and ThreatRanking (a weighted product) zeroed every contact.
        /// EQS reads the same component (<c>EqsContext</c>).
        /// </summary>
        private static bool TryGetWorldPosition(EntityRepository repo, Entity e, out Vector3 position)
        {
            position = default;
            if (e.IsNull || !repo.IsAlive(e)) return false;
            if (repo.HasComponent<SimTransform>(e))
            {
                position = repo.GetComponentRO<SimTransform>(e).Position;
                return true;
            }
            if (!repo.HasComponent<PartMetadata>(e)) return false;
            var parent = repo.GetComponentRO<PartMetadata>(e).ParentEntity;
            if (parent.IsNull || !repo.IsAlive(parent) || !repo.HasComponent<SimTransform>(parent)) return false;
            position = repo.GetComponentRO<SimTransform>(parent).Position;
            return true;
        }

        private static bool TryFindMountChild(EntityRepository repo, Entity owner, int mountIndex, out Entity child)
        {
            // Self-mount: the owner entity itself is the weapon mount.
            if (repo.HasComponent<WeaponMountInfo>(owner))
            {
                child = owner;
                return true;
            }
            // Otherwise search child entities.
            // ⭐ CE-2412 — the owner's parts from the shared parts index, not a scan of every mount of the world.
            Span<Entity> parts = stackalloc Entity[64];
            int n = Fdp.Toolkit.Replication.Utilities.PartIndex.PartsOf(repo, owner, parts);
            if (n > parts.Length) { parts = new Entity[n]; n = Fdp.Toolkit.Replication.Utilities.PartIndex.PartsOf(repo, owner, parts); }
            for (int k = 0; k < n; k++)
            {
                var e = parts[k];
                if (!repo.HasComponent<WeaponMountInfo>(e)) continue;
                ref readonly var mi = ref repo.GetComponentRO<WeaponMountInfo>(e);
                if (mi.MountIndex != mountIndex) continue;
                child = e;
                return true;
            }
            child = default;
            return false;
        }
    }
}
