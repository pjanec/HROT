using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fbt;
using FDP.Eqs;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fbt.Kernel;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Stance;
using Fdp.Toolkit.Behavior.Diagnostics;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2073</c> — the tunables of the posture's own two sensors (cover and retreat), which the decision scores.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PostureSensorsParams
    {
        /// <summary>How far from the unit the two queries look (m).</summary>
        public float SearchRadius;
        /// <summary>The sensors publish a new answer only when a top score moved by more than this.</summary>
        public float ScoreDeltaThreshold;
        /// <summary>Which forces count as threats for the exposure scoring (bit N = force N; 0 = every acquired contact).</summary>
        public uint FactionFilter;
        /// <summary>⭐ <c>CE-4652</c> — how far the COVER query looks (m), when it differs from <see cref="SearchRadius"/> (0 = the same). The
        /// decision's cover score must see only the cover its TakeCover branch can use: <c>CombatPosture</c> sets the branch's (PeekAndFire)
        /// search radius, so with none in reach HoldProne wins (§3.3f) instead of a TakeCover that waits, fails and is chosen again.</summary>
        public float CoverSearchRadius;
    }

    /// <summary>⭐ <c>CE-2073</c> — the posture's sensors and the threat they are pointed at.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PostureSensorsState
    {
        /// <summary>The cover sensor (<see cref="FindCoverFromTarget"/>).</summary>
        public EqsSensorHandle Cover;
        /// <summary>The retreat sensor (<see cref="FindSafeRetreatPoint"/>).</summary>
        public EqsSensorHandle Retreat;
        /// <summary>The threat both are pointed at.</summary>
        public Entity Threat;
        /// <summary>⭐ <c>CE-3063</c> ③ — or the HEARD contact (memory id; 0 = none) …</summary>
        public long HeardId;
        /// <summary>… and the point they were pointed at.</summary>
        public Vector3 HeardPoint;
    }

    /// <summary>⭐ <c>CE-3084</c> — the approach decision's sensors (<see cref="PostureNodes.ApproachSensors"/>) and the threat they
    /// are pointed at — <see cref="PostureSensorsState"/>'s shape, for the flank and firing-position queries.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ApproachSensorsState
    {
        /// <summary>The flank sensor (<see cref="FindFlankingPosition"/>).</summary>
        public EqsSensorHandle Flank;
        /// <summary>The firing-position sensor (<see cref="FindOpenFiringPosition"/>).</summary>
        public EqsSensorHandle Firing;
        /// <summary>⭐ WL-4 W-12f — the throwing-position sensor (<see cref="FindThrowingPosition"/>), only for a unit that carries a
        /// throwable, pointed at the threat's LAST-KNOWN point …</summary>
        public EqsSensorHandle Throw;
        /// <summary>… which is this.</summary>
        public Vector3 ThrowPoint;
        /// <summary>The threat both are pointed at.</summary>
        public Entity Threat;
        /// <summary>Or the HEARD contact (memory id; 0 = none) …</summary>
        public long HeardId;
        /// <summary>… and the point they were pointed at.</summary>
        public Vector3 HeardPoint;
    }

    /// <summary>⭐ <c>CE-2073</c> — how the posture fires.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EngageParams
    {
        /// <summary>Seconds between shots (the AimAndFire executor's cooldown).</summary>
        public SimDuration CooldownSeconds;
    }

    /// <summary>⭐ <c>CE-2073</c> — what <see cref="PostureNodes.Engage"/> is firing at.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EngageState
    {
        /// <summary>The threat the weapon is aimed at (Null = not firing).</summary>
        public Entity Threat;
        /// <summary>⭐ <c>CE-4989</c> — when this fire step last SAW its threat (sim s; 0 = never): blind fire is for a man just lost
        /// (<see cref="PostureNodes.BlindLostSeconds"/>).</summary>
        public SimInstant SeenAt;
        /// <summary>⭐ <c>CE-4989</c> — when the reach of a blind round was last measured (sim s) and its answer (1 = some stance's line reaches
        /// the spot): re-measured at most every <see cref="PostureNodes.BlindReachRecheckSeconds"/>.</summary>
        public SimInstant ReachCheckedAt;
        public byte Reaches;
    }

    /// <summary>⭐⭐ <c>CE-8311</c> (D-15) — <see cref="PostureNodes.Suppress"/>'s values: its fire, and the move to a firing position on the
    /// hidden threat's last-known spot (<see cref="EqsTacticsNodes.SuppressFromSite"/>; its own fire off — Suppress fires).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SuppressParams
    {
        public EngageParams Engage;
        public EqsTacticsParams From;
        /// <summary>⭐ <c>CE-2494</c> (AQ115 B, R-2154) — 1 = the task was ordered as an assault (<c>CombatPosture</c>'s <c>assault</c>): an
        /// obedient man may fire from the stance that reaches although he is in the open (<see cref="PostureNodes.MustGoDown"/>).</summary>
        public byte Assault;
    }

    /// <summary>⭐⭐ <c>CE-8311</c> (D-15) + <c>CE-8314</c> — a suppressor's PLACEMENT memory (<see cref="PostureNodes.PlaceSuppressor"/>, the ONE rule both
    /// suppressors use — the posture's Suppress and the squad-ordered <c>SuppressContact</c>): its firing-position move, the phase (0 = seeking ·
    /// 1 = moving there · 2 = holding where he is) and when it sought / last chose a stance.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SuppressPlacement
    {
        public EqsTacticsState From;
        public byte Phase;
        public double SeekSince, StanceAt;
        /// <summary>⭐ <c>CE-8326</c> — the firing position he claimed (<c>CoverClaim</c>) while <see cref="HasSpot"/> = 1.</summary>
        public Vector3 Spot;
        public byte HasSpot;
        /// <summary>⭐ <c>CE-2540</c> — since when a LOWER stance than the one he holds has reached the aim (0 = none): he goes down only after
        /// <see cref="PostureNodes.SuppressLowerSeconds"/> of it.</summary>
        public double LowerSince;
    }

    /// <summary>⭐⭐ <c>CE-8311</c> (D-15) — <see cref="PostureNodes.Suppress"/>'s memory: its fire and its placement.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SuppressRunState
    {
        public EngageState Fire;
        public SuppressPlacement Place;
    }

    /// <summary>⭐ AQ89 C/D (R-269) — the Suppress branch's closing gate (<see cref="PostureNodes.WillingToClose"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WillingToCloseParams
    {
        /// <summary>1 = the task was ordered as an assault (<c>CombatPosture</c>'s <c>assault</c>): obedience decides, not bravery.</summary>
        public byte Assault;
    }

    /// <summary>⭐ <c>CE-2275</c> D-2e (PC-14, DA-45) — <see cref="PostureNodes.OffPost"/>'s memory: 1 once he has stood on his post this run.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OccupyState
    {
        public byte Occupied;
    }

    /// <summary>⭐ <c>CE-2275</c> D-2l — <see cref="PostureNodes.HoldWatch"/>'s memory: 1 while its move to the frame point runs · 1 once that
    /// move failed (he holds where he is) · 1 while he leans.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FrameWatchState
    {
        public byte Moving, Failed, Leaned;
        /// <summary>⭐ <c>CE-3463</c> — how many times his frame move was STOPPED from outside (not failed by the mover) and re-issued.</summary>
        public byte Stopped;
    }

    /// <summary>⭐ <c>CE-3170</c> — the target an attack order named (<see cref="PostureNodes.UntilTargetDown"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DesignateParams
    {
        /// <summary>The target (<see cref="Entity.PackedValue"/>; 0 = none named).</summary>
        public long TargetPacked;
    }

    /// <summary>⭐ <c>CE-3170</c> — <see cref="PostureNodes.UntilTargetDown"/>'s working memory.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DesignateState
    {
        /// <summary>1 once the unit was told where its target is.</summary>
        public byte Told;
    }

    /// <summary>⭐ <c>CE-2073</c> — where the posture advances to, and how.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AdvanceParams
    {
        /// <summary>The objective (world position) — the mission task's goal.</summary>
        public Vector3 Objective;
        /// <summary>Travel speed (m/s).</summary>
        public float Speed;
        /// <summary>Distance from the objective that counts as arrived (m).</summary>
        public float ArrivalRadius;
        /// <summary>Seconds between shots while advancing.</summary>
        public SimDuration CooldownSeconds;
        /// <summary>⭐ <c>CE-2297</c> slice 2a (R-2055) — 1 = arriving does not end the advance: he stays there, firing at his threat.</summary>
        public byte Stay;
        /// <summary>⭐ <c>CE-2549</c> (R-2161) — 1 = the objective is where he stood when the hold was given: a resumed task holds him where he
        /// is now (<see cref="PostureNodes.HoldWhereHeIs"/>).</summary>
        public byte Here;
        /// <summary>⭐ <c>CE-13040</c> (VT-4) — 1 = his objective is a FIGHTING POSITION (a trench's bay, a foxhole): his move there may climb
        /// in over its edge (the move carries the ClimbModifier; the body crosses low and ends in his requested stance, R-2177).</summary>
        public byte MayClimb;
    }

    /// <summary>⭐ <c>CE-2549</c> (R-2161) — <see cref="PostureNodes.HoldWhereHeIs"/>'s memory: the run it last saw.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct HoldHereState
    {
        /// <summary>1 once <see cref="RunSince"/> holds a seen run.</summary>
        public byte Seen;
        /// <summary>The task's <c>BehaviorState.RunSince</c> when last seen — a resume restamps it.</summary>
        public SimInstant RunSince;
    }

    /// <summary>⭐ <c>CE-2297</c> slice 2a (R-2055) — <see cref="PostureNodes.Stay"/>'s one value.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct StayParams
    {
        /// <summary>1 = a finished branch does not end the posture.</summary>
        public byte Stay;
    }

    /// <summary>⭐ <c>CE-2073</c> — the advance in progress.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AdvanceState
    {
        /// <summary>1 once the move to the objective was issued · ⭐ CE-2523: 2 = it failed UNREACHABLE and waits <see cref="PostureNodes.UnreachableRetrySeconds"/> before it is sent again.</summary>
        public byte Moving;
        /// <summary>⭐ <c>CE-2523</c> — the unreachable failures in a row for this objective (in the padding after <see cref="Moving"/>: the size is unchanged).</summary>
        public byte Unreachable;
        /// <summary>⭐ <c>CE-13017</c> — 1 = this advance CLIMBS: no way reached the objective without crossing an earthwork's edge (into a trench,
        /// out of one), so the move carries the climb modifier (in the padding after <see cref="Unreachable"/>: the size is unchanged).</summary>
        public byte ClimbOut;
        /// <summary>What the weapon is aimed at while advancing.</summary>
        public EngageState Fire;
        /// <summary>⭐ <c>CE-3170</c> — where the move was issued to (a hunted target that moves further re-issues it).</summary>
        public Vector3 IssuedTo;
        /// <summary>⭐ <c>CE-2371</c> (AQ104 I) — when an arrival on the wrong storey last re-issued the move (sim s).</summary>
        public SimInstant RetriedAt;
        /// <summary>⭐ <c>CE-2373</c> — when, and from where, the move was last issued (the "not arrived, not moving" check).</summary>
        public SimInstant IssuedAt;
        public Vector3 IssuedFrom;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2073</c> — the CombatPosture behaviour's own nodes (the rest are <see cref="Fdp.Toolkit.Utility.UtilityNodes"/>
    /// and <see cref="EqsTacticsNodes"/>). 📄 <c>docs/DESIGN_Decision_Layer.md</c> §3.3b. The threat is always the unit's top
    /// one (the starter threat ranking, <see cref="EqsTacticsNodes.TopThreat"/>).
    /// </summary>
    public static class PostureNodes
    {
        /// <summary>The posture's sensor sites (with the run's owner stamp they find this run's sensors again).</summary>
        public const int CoverSite = 0x20730001, RetreatSite = 0x20730002;

        /// <summary>
        /// Keeps the posture's cover and retreat sensors pointed at the unit's top threat, so the decision's
        /// <c>EqsTopScore</c> inputs read them (<c>UnitSensors.OfTemplate</c> finds the current run's own first). Running.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus PostureSensors(ref PostureSensorsParams p, ref PostureSensorsState ws, Entity self, EntityRepository world)
        {
            // ⭐ CE-3063 ③ — an entity, or a HEARD contact's point: cover is scored against either.
            var cover = p;
            if (p.CoverSearchRadius > 0f) cover.SearchRadius = p.CoverSearchRadius;   // ⭐ CE-4652 — the cover its branch can use
            KeepPair(ref ws.Cover, CoverSite, FindCoverFromTarget.BlueprintId, ref ws.Retreat, RetreatSite, FindSafeRetreatPoint.BlueprintId,
                     ref ws.Threat, ref ws.HeardId, ref ws.HeardPoint, in cover, in p, self, world);
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-3084</c> — the approach's sensor sites.</summary>
        public const int FlankScoreSite = 0x30840001, FiringScoreSite = 0x30840002;
        /// <summary>⭐ WL-4 W-12f — the throwing-position score sensor's site.</summary>
        public const int ThrowScoreSite = 0x40120002;

        /// <summary>
        /// ⭐ <c>CE-3084</c> (§3.3e A2) — keeps the APPROACH decision's flank and firing-position sensors pointed at the unit's top
        /// threat, so its <c>EqsTopScore</c> inputs read them before a manoeuvre runs (the manoeuvres own a sensor only while
        /// running). The same body as <see cref="PostureSensors"/>. Running.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus ApproachSensors(ref PostureSensorsParams p, ref ApproachSensorsState ws, Entity self, EntityRepository world)
        {
            KeepPair(ref ws.Flank, FlankScoreSite, FindFlankingPosition.BlueprintId, ref ws.Firing, FiringScoreSite, FindOpenFiringPosition.BlueprintId,
                     ref ws.Threat, ref ws.HeardId, ref ws.HeardPoint, in p, in p, self, world);
            // ⭐ WL-4 W-12f (Weapon_Layers §5f L-5) — a grenadier's third sensor: where to THROW from, around the threat's
            //   LAST-KNOWN point (never the live entity). A unit with no throwable keeps none (it would only cost a query).
            if (Fdp.Toolkit.Combat.HiddenTargetThrow.ThrowableMount(world, self, out _, out _, out _, out _)
                && EqsTacticsNodes.LastKnownAim(world, self, ws.Threat, out var throwAim))
            {
                bool repoint = !ws.Throw.IsValid || Vector3.Distance(throwAim.Point, ws.ThrowPoint) > EqsTacticsNodes.RepointMetres;
                var near = p;
                near.SearchRadius = EqsTacticsNodes.ThrowSearchRadius;
                ws.Throw = Keep(ws.Throw, world, self, ThrowScoreSite, FindThrowingPosition.BlueprintId, in near, in throwAim, repoint);
                if (repoint) ws.ThrowPoint = throwAim.Point;
            }
            else if (ws.Throw.IsValid)
            {
                Drop(world, ws.Throw);
                ws.Throw = default;
            }
            return NodeStatus.Running;
        }

        /// <summary>The ONE body of the sensor-keeping nodes: two sensors on the top threat (an entity, or a heard point), re-pointed
        /// when it moves.</summary>
        private static void KeepPair(ref EqsSensorHandle a, int siteA, uint templateA, ref EqsSensorHandle b, int siteB, uint templateB,
                                     ref Entity threatEntity, ref long heardId, ref Vector3 heardPoint,
                                     in PostureSensorsParams pA, in PostureSensorsParams pB, Entity self, EntityRepository world)
        {
            var was = new ThreatAim(threatEntity, heardId, heardPoint);
            if (!EqsTacticsNodes.TopAim(world, self, in was, out var threat)) return;   // nothing to score yet
            bool retarget = EqsTacticsNodes.Moved(in was, in threat);
            a = Keep(a, world, self, siteA, templateA, in pA, in threat, retarget);
            b = Keep(b, world, self, siteB, templateB, in pB, in threat, retarget);
            if (retarget || heardId != threat.HeardId) heardPoint = threat.Point;
            threatEntity = threat.Entity;
            heardId = threat.HeardId;
        }

        /// <summary>Fires at the unit's top threat (re-aims when it changes); stops firing when nothing is remembered. Running.
        /// Failure when the unit has no weapon channel. ⭐ The ROE is enforced by the fire executor (<c>CE-2075</c>).</summary>
        [SharedAiAction]
        public static NodeStatus Engage(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
            => Fire(world, self, ref ws, p.CooldownSeconds) ? NodeStatus.Running : NodeStatus.Failure;

        /// <summary>
        /// ⭐⭐ AQ89 A (R-269) — <see cref="Engage"/> that SUPPRESSES: aimed fire while the top threat is seen, and while it is hidden
        /// slow rounds at where the memory last placed it (the weapon brain's blind fire) instead of an idle hold — they strike his
        /// cover and spoil his aim (<c>UnderFire</c>, AQ85 E). Running; Failure when the unit has no weapon channel.
        /// ⭐⭐ <c>CE-8311</c> (D-15, user-approved 2026-11-20) — and it PLACES him where his rounds can reach the spot: a FIRING POSITION in reach
        /// (<see cref="EqsTacticsNodes.FiringPositionOnRemembered"/>: a nearby point that sees the last-known spot) — he runs there crouched,
        /// firing — then, there or where he stands when none answers in <see cref="SuppressSeekSeconds"/>, the LOWEST stance whose line to
        /// the spot is clear (<see cref="SuppressStance"/>: prone, else crouched, else standing over the car's bonnet). He never stops firing.
        /// ⛔ Was (the same day): cover in reach, crouched — the cover hid him from the spot, so his rounds struck his own cover (📐 bt-window-duel:
        /// 0 rounds from 2 s to 37 s behind Van 1); before that the take-cover cycle, which fires blind only on evidence ≤ 5 s old.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Suppress(ref SuppressParams p, ref SuppressRunState ws, Entity self, EntityRepository world)
        {
            if (!Fire(world, self, ref ws.Fire, p.Engage.CooldownSeconds, blind: true, disciplined: p.Assault == 0)) return NodeStatus.Failure;   // ⭐ CE-4989 — an ordered assault keeps its blind fire
            PlaceSuppressor(ref p.From, ref ws.Place, self, world, ws.Fire.Threat, default, p.Assault != 0);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8311</c> (D-15) + <c>CE-8314</c> — THE suppressor placement, one step per tick: with <paramref name="threat"/> remembered and a
        /// search reach (<paramref name="from"/>.SearchRadius &gt; 0), a FIRING POSITION on its last-known spot
        /// (<see cref="EqsTacticsNodes.FiringPositionOnRemembered"/>), run to crouched; there — or where he is when none answers in
        /// <see cref="SuppressSeekSeconds"/>, or with only a reported <paramref name="point"/> — the lowest stance whose line reaches the aim
        /// (<see cref="SuppressStance"/> / <c>StanceToReach</c>), re-picked every <see cref="SuppressStanceSeconds"/>. The caller fires.
        /// </summary>
        public static void PlaceSuppressor(ref EqsTacticsParams from, ref SuppressPlacement st, Entity self, EntityRepository world, Entity threat, Vector3? point, bool assault = false)
        {
            double now = world.SimulationTime;
            if (st.Phase == 0 && st.SeekSince == 0) st.SeekSince = now > 0 ? now : 1e-6;
            if (st.Phase < 2 && (threat.IsNull || from.SearchRadius <= 0f)) st.Phase = 2;   // a point only, or no reach: he holds where he stands
            // ⭐⭐ CE-2537 (user `2026-12-12`: "seek cover behind cars and building edges and shoot from those") — a man ALREADY in cover from whom
            //   some stance's round reaches the threat fires from there: no seek. ⛔ Was: every re-entry of the branch (the posture switching
            //   Suppress ↔ Advance / TakeCover) asked again and walked him to the other answer. 📐 uf-car-shootout: the Leader shuttled between two
            //   firing spots 3 m apart five times in 40 s, crouching up and down on each move
            // ⭐ CE-2544 — the ordinary soldier only: a man WILLING to take the exposure (TemperamentOf.Willing, his RiskAcceptance — the same test as CE-2494's
            //   own-cover rule) still pushes to a better firing position. 📐 ts-aggression: the bold man (RiskAcceptance 0.9) stayed in his first cover
            //   and never advanced (bisected to CE-2537's a666ccbb5a; passes with this rule off).
            if (st.Phase == 0 && !threat.IsNull && world.HasComponent<SimTransform>(self) && !TemperamentOf.Willing(world, self, orderedAssault: false) && ReachesFromCover(world, self, threat)) st.Phase = 2;
            if (st.Phase < 2)
            {
                var status = EqsTacticsNodes.FiringPositionOnRemembered(ref from, ref st.From, self, world);
                if (status == NodeStatus.Running && st.From.Moving == 1)
                {
                    st.Phase = 1;   // on his way, crouched (the move's gait)
                    st.Spot = st.From.Goal; st.HasSpot = 1;
                }
                else if (status != NodeStatus.Running || (st.Phase == 0 && now - st.SeekSince >= SuppressSeekSeconds))
                {
                    EqsTacticsNodes.ReleaseSensor(ref st.From, self, world);   // there, no answer, or nothing to aim at: he holds here
                    st.Phase = 2;
                }
            }
            if (st.HasSpot == 1) ClaimSpot(ref st, self, world, now);
            if (st.Phase == 1 || (st.StanceAt != 0 && now - st.StanceAt < SuppressStanceSeconds)) return;
            bool picked = st.StanceAt != 0;
            st.StanceAt = now > 0 ? now : 1e-6;
            var stance = !threat.IsNull ? SuppressStance(world, self, threat, assault)
                       : point is Vector3 at ? InTheOpen(world, self, at, null, StanceToReach(world, self, at, null), assault) : StanceId.Prone;
            // ⭐ CE-2540 (the realism pack's P3 on uf-car-shootout; user: "crouch and immediately stand up and over and over") — UP at once (his
            //   round must reach), DOWN only once the lower stance has reached for SuppressLowerSeconds. ⛔ Was: the lowest reaching stance every
            //   second, so a target's remembered spot or stance shifting flipped him standing ↔ prone each second (📐 Blue Grenadier 2: 4.0 s
            //   standing, 5.0 s prone, 6.0 s standing). StanceId: Standing 0 < Crouched 1 < Prone 2 — a higher value is lower to the ground.
            if (StanceRequest.CanCarry(world, self))
            {
                var held = world.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(self).TargetStance;
                if ((byte)stance > (byte)held && picked)
                {
                    if (st.LowerSince == 0) st.LowerSince = now > 0 ? now : 1e-6;
                    if (now - st.LowerSince < SuppressLowerSeconds) return;
                }
                st.LowerSince = 0;
            }
            StanceRequest.Set(world, self, stance, stance == StanceId.Prone ? GoProneSeconds : PeekAndFireNodes.StanceBlendSeconds);
        }

        /// <summary>⭐ <c>CE-8326</c> — publishes / refreshes the suppressor's <c>CoverClaim</c> on his firing position (the PeekAndFire mechanism, one
        /// implementation): <c>Since</c> carries on while the point is unchanged.</summary>
        private static void ClaimSpot(ref SuppressPlacement st, Entity self, EntityRepository world, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return;
            var claim = new CoverClaim { Hide = st.Spot, Peek = st.Spot, Until = (SimInstant)(now + PeekAndFireNodes.ClaimTtlSeconds), Since = (SimInstant)now };
            if (world.HasComponent<CoverClaim>(self))
            {
                ref var held = ref world.GetComponentRW<CoverClaim>(self);
                if (held.Until > now && held.Hide == st.Spot) claim.Since = held.Since;
                held = claim;
            }
            else world.AddComponent(self, claim);
        }

        /// <summary>⭐ <c>CE-8314</c> — leaving a suppression: the firing-position search and its move stop, and — when the placement set his stance —
        /// he gets up.</summary>
        public static void ReleaseSuppressor(ref EqsTacticsParams from, ref SuppressPlacement st, Entity self, EntityRepository world)
        {
            EqsTacticsNodes.Deactivate_FiringPosition(ref from, ref st.From, self, world);
            if (st.HasSpot == 1 && world.IsComponentTypeRegistered<CoverClaim>() && world.HasComponent<CoverClaim>(self))
                world.GetComponentRW<CoverClaim>(self).Until = default;   // ⭐ CE-8326 — the claim goes with the placement
            if (st.StanceAt != 0) StanceRequest.Set(world, self, StanceId.Standing, GetUpSeconds);
            st = default;
        }

        /// <summary>⭐ <c>CE-8311</c> — how long a suppressor waits for a firing position to answer before he suppresses from where he is (s); how
        /// often he re-picks his stance while holding (s).</summary>
        public const double SuppressSeekSeconds = 2.0, SuppressStanceSeconds = 1.0;

        /// <summary>⭐ <c>CE-2540</c> — how long a lower stance must keep reaching before a suppressor goes down to it (s).</summary>
        public const double SuppressLowerSeconds = 3.0;

        /// <summary>
        /// ⭐⭐ <c>CE-8311</c> (D-15) — the LOWEST stance from which the man's round reaches <paramref name="threat"/>'s last-known spot, judged on the
        /// SAME line the round flies: from his eye for that stance (<c>TerrainWorldLosStrategy.EyeHeightFor</c> — the fire chain's muzzle rule)
        /// to the point the fire chain aims at — a remembered BODY (the memory knows the stance he was seen in) aimed as a live one
        /// (<see cref="AimPoint.ForBodyAt"/>, CE-2326: the chest, or the band over his cover), else the blind aim (<see cref="AimPoint.BlindAt"/>, CE-8315: the spot + the blind height, or through the nearest opening of the building it is in)
        /// — not blocked (<c>IWorldQuery.SightBlocked</c>). Prone, else crouched, else standing; none clear (or no spot) ⇒ prone (his rounds cannot
        /// reach it from here, so he does not stand in it). No world ⇒ every line is clear ⇒ prone. 📐 live ia-house-hunt: aimed at the spot + 0.5 m,
        /// a defender seen at an upstairs window sat below the sill — no stance cleared, the attacker lay behind his car and fired into it.
        /// </summary>
        public static unsafe StanceId SuppressStance(EntityRepository world, Entity self, Entity threat, bool assault = false)
        {
            if (threat.IsNull || !world.HasComponent<TargetMemory>(self)) return StanceId.Prone;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
            for (int i = 0; i < mem.Count; i++)
                if (mem.EntityIds[i] == (long)threat.PackedValue)
                {
                    var feet = new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]);
                    var seen = TargetMemory.StanceSeen(in mem, i);
                    return InTheOpen(world, self, feet, seen, StanceToReach(world, self, feet, seen), assault);
                }
            return StanceId.Prone;
        }

        /// <summary>⭐ <c>CE-2494</c> — his own cover: an obstacle in this share of the line nearest HIM that blocks his PRONE line is cover he
        /// fires over (D-15), not open ground; one nearer the target is the ENEMY's cover.</summary>
        public const float OwnCoverShare = 0.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-2494</c> (R-2147 ③) — D-15's <paramref name="reach"/> for a man in the OPEN (<see cref="MustGoDown"/>) is PRONE, even when only a
        /// higher stance reaches — UNLESS what blocks his prone line lies in the half of the line nearer HIM (<see cref="OwnCoverShare"/>): then it is
        /// HIS cover (a garden wall, a car, a fence), he is not in the open, and he fires over it as D-15 says. 📐 of-platoon-attack: the line was blocked by the ENEMY's
        /// sandbags 20 m+ off ⇒ prone; 📐 pc-defend-house: Red's suppressors behind their own cover went prone into it and Red's fire fell from
        /// ~60 rounds to under 20 (a fixed 4 m reach did not cover it).
        /// </summary>
        public static StanceId InTheOpen(EntityRepository world, Entity self, Vector3 feet, StanceId? seen, StanceId reach, bool assault)
        {
            if (reach == StanceId.Prone || !MustGoDown(world, self, assault)) return reach;
            return ProneLineBlockedNear(world, self, feet, seen, OwnCoverShare) ? reach : StanceId.Prone;
        }

        /// <summary>⭐ <c>CE-2494</c> — is his prone line to <paramref name="feet"/> (the same aim as <c>StanceToReach</c>) blocked within the
        /// <paramref name="share"/> of it nearest him?</summary>
        public static bool ProneLineBlockedNear(EntityRepository world, Entity self, Vector3 feet, StanceId? seen, float share)
        {
            if (!world.HasComponent<SimTransform>(self)) return false;
            var query = Fdp.Toolkit.World.WorldQuery.Of(world);
            if (query == null) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            var eye = at + new Vector3(0f, 0f, Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeHeightFor(world, self, StanceId.Prone));
            var scratch = _aimScratch ??= new List<Vector3>(4);
            var aim = seen is StanceId body
                ? AimPoint.ForBodyAt(query, eye, feet, body, 0f, scratch)
                : AimPoint.BlindAt(world, query, eye, feet, AimAndFireExecutor.BlindAimHeightMetres);
            return query.SightBlocked(eye, eye + (aim - eye) * share);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2494</c> (R-2147 ③, R-2148 ④; user `2026-12-11`: <i>"treat people as precious resource"</i>) — a man must be DOWN: he is
        /// threatened (<see cref="TacticalGait.Threatened"/> — his own contact, fire, or his squad in contact), OUTDOORS (<see cref="GrenadeRules.Indoors"/>),
        /// with no cover at hand (<see cref="StressModel.InCover"/>), and not WILLING to take the exposure on his own (<see cref="TemperamentOf.Willing"/> on his
        /// own <c>RiskAcceptance</c>: the ordinary soldier, 0.5, is not; a brave or reckless man, ≥ 0.6, may stay up). Doctrine: "I'm up, he sees me,
        /// I'm down". 📐 OF1 / of-platoon-attack: a rush with no cover ahead ended in the open and the man fought crouched there 10 s+ in the enemy's
        /// sight. ⭐ AQ115 (R-2154, user `2026-12-12` "approved") — the ONE other exception is an ORDER: with <paramref name="assault"/> (the
        /// task's <c>assault</c> flag, counted only when someone above him gave it — <see cref="OrderedAssault"/>) an OBEDIENT man
        /// (<c>Obedience</c> ≥ 0.6) may stay up to fire from the stance that reaches — ⛔ never a wounded one (the shared <c>Injury.StateOf</c>: anything but Ok).
        /// It lasts as long as the ordered task. ⛔ Holding is not firing: the Hold callers pass no assault.
        /// </summary>
        public static bool MustGoDown(EntityRepository world, Entity self, bool assault = false)
        {
            if (TemperamentOf.Willing(world, self, orderedAssault: false) || !world.HasComponent<SimTransform>(self)) return false;
            if (assault && OrderedAssault(world, self, true) && Injury.StateOf(world, self) == InjuryState.Ok && TemperamentOf.Willing(world, self, orderedAssault: true)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (GrenadeRules.Indoors(world, at, out _) || StressModel.InCover(world, self, at)) return false;
            return TacticalGait.Threatened(world, self);
        }

        /// <summary>⭐ <c>CE-8311</c> / <c>CE-8314</c> — <see cref="SuppressStance"/> for a spot (<paramref name="feet"/>) and the stance a body there was
        /// SEEN in (null = never seen: the blind aim).</summary>
        public static StanceId StanceToReach(EntityRepository world, Entity self, Vector3 feet, StanceId? seen)
            => StanceToReach(world, self, feet, seen, out _);

        /// <summary>⭐ <c>CE-2537</c> — <see cref="StanceToReach(EntityRepository, Entity, Vector3, StanceId?)"/>, saying whether ANY stance's line is
        /// clear (<paramref name="reaches"/>; false = none, and the prone answer is the fallback, not a reach).</summary>
        public static StanceId StanceToReach(EntityRepository world, Entity self, Vector3 feet, StanceId? seen, out bool reaches)
        {
            reaches = false;
            if (!world.HasComponent<SimTransform>(self)) return StanceId.Prone;
            var query = Fdp.Toolkit.World.WorldQuery.Of(world);
            if (query == null) return StanceId.Prone;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            var scratch = _aimScratch ??= new List<Vector3>(4);   // ⭐ per thread (the parallel brain phase)
            for (var stance = StanceId.Prone; ; stance = stance == StanceId.Prone ? StanceId.Crouched : StanceId.Standing)
            {
                var eye = at + new Vector3(0f, 0f, Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeHeightFor(world, self, stance));
                var aim = seen is StanceId body
                    ? AimPoint.ForBodyAt(query, eye, feet, body, 0f, scratch)
                    : AimPoint.BlindAt(world, query, eye, feet, AimAndFireExecutor.BlindAimHeightMetres);   // ⭐ CE-8315 — the round's own blind aim
                if (!query.SightBlocked(eye, aim)) { reaches = true; return stance; }
                if (stance == StanceId.Standing) return StanceId.Prone;
            }
        }

        [ThreadStatic] private static List<Vector3>? _aimScratch;

        /// <summary>⭐ <c>CE-2537</c> — he stands in cover (<see cref="StressModel.InCover"/>) and some stance's round reaches <paramref name="threat"/>'s
        /// remembered spot from here.</summary>
        private static unsafe bool ReachesFromCover(EntityRepository world, Entity self, Entity threat)
        {
            if (!world.HasComponent<TargetMemory>(self)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (!StressModel.InCover(world, self, at)) return false;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
            for (int i = 0; i < mem.Count; i++)
                if (mem.EntityIds[i] == (long)threat.PackedValue)
                {
                    StanceToReach(world, self, new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]), TargetMemory.StanceSeen(in mem, i), out bool reaches);
                    return reaches;
                }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8313</c> — the man holds a POST his squad gave him (any kind: <see cref="PeekAndFireParams.AnchorRadius"/> &gt; 0 — window, frame,
        /// roof, a room, an open dispersal spot). The Suppress branch then fires from it (<see cref="SuppressFromPost"/>) instead of placing him
        /// (<see cref="Suppress"/>, D-15): the post already IS his place and his stance. 📐 Live <c>bt-window-duel</c>: D-15 laid the window
        /// rifleman prone behind his sill once the attacker dropped out of sight — he never fired again.
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus Posted(ref PeekAndFireParams p, Entity self, EntityRepository world)
            => p.AnchorRadius > 0f ? NodeStatus.Success : NodeStatus.Failure;

        /// <summary>⭐ <c>CE-8313</c> — a POSTED man's suppression: blind fire at the top threat's last-known spot from where he is, stance
        /// untouched (the post set it). Running; Failure when he has no weapon.</summary>
        [SharedAiAction]
        public static NodeStatus SuppressFromPost(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
            => Fire(world, self, ref ws, p.CooldownSeconds, blind: true, disciplined: true) ? NodeStatus.Running : NodeStatus.Failure;   // ⭐ CE-4989

        /// <summary>Leaving a posted man's suppression: the fire stops; he keeps his stance and his place.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.SuppressFromPost")]
        public static void Deactivate_SuppressFromPost(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
            => StopFiring(world, self, ref ws);

        /// <summary>
        /// ⭐⭐ AQ89 C (R-269) — may the Suppress branch CLOSE to throw? All of: the top threat identified, remembered live and HIDDEN
        /// now · the unit carries something to throw · it is WILLING (<see cref="TemperamentOf.Willing"/> — its obedience when the
        /// task was ordered as an assault by anyone but its own SOP, else its bravery; R-212: a threshold, no dice). ⭐ Once the close
        /// is under way (<paramref name="ws"/> = the close's own state, moving) a glimpse of the target does not stop it — the
        /// close fires at him aimed then (WL-4), and the deactivator resets the state when the branch is left.
        /// </summary>
        [SharedAiCondition]
        public static bool WillingToClose(ref WillingToCloseParams p, ref EqsTacticsState ws, Entity self, EntityRepository world)
        {
            if (!EqsTacticsNodes.TopThreat(world, self, Entity.Null, out var threat) || !world.IsAlive(threat)) return false;
            if (!Fdp.Toolkit.Combat.HiddenTargetThrow.ThrowableMount(world, self, out _, out _, out _, out _)) return false;
            if (!Fdp.Toolkit.Combat.HiddenTargetThrow.LastKnown(world, self, threat, out _)) return false;
            if (ws.Moving == 0 && Fdp.Toolkit.Perception.SightNow.Sees(world, self, threat)) return false;
            return TemperamentOf.Willing(world, self, OrderedAssault(world, self, p.Assault != 0));
        }

        /// <summary>⭐ AQ89 D — an <c>assault</c> counts as an ORDER only when someone above the unit started the task (a superior,
        /// an operator, an editor/scenario assignment) — never when its own SOP or a reaction did.</summary>
        internal static bool OrderedAssault(EntityRepository world, Entity self, bool assault)
        {
            if (!assault) return false;
            if (!world.HasComponent<BehaviorState>(self)) return true;
            var origin = world.GetComponentRO<BehaviorState>(self).Origin;
            return origin != BehaviorOrigin.Sop && origin != BehaviorOrigin.Reaction;
        }

        /// <summary>⭐ <c>CE-13040</c> (VT-4, LT-2) — a man on foot's move that may climb over an earthwork's edge.</summary>
        public const uint ClimbMask = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry | Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier;

        /// <summary>
        /// Moves to the objective while firing at the top threat. Success on arrival — the posture's (and the mission task's)
        /// end; Failure when the unit cannot move. A failed move is issued again.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus AdvanceAndAttack(ref AdvanceParams p, ref AdvanceState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            Fire(world, self, ref ws.Fire, p.CooldownSeconds);   // no weapon: it still advances

            // ⭐ CE-3170 (docs/DESIGN_Entity_Control.md C-5) — HUNTING an attack order's target: the objective follows where the memory
            //   last placed it, and arriving does not end the posture — the target going down does (UntilTargetDown).
            bool hunting = DesignatedTarget.Of(world, self, out var hunted) && Injury.IsInTheFight(world, hunted);
            var objective = hunting && HiddenTargetThrow.LastKnown(world, self, hunted, out var seenAt) ? seenAt : p.Objective;
            // ⭐ CE-2376 (AQ104 C, DS-2) — a man who HOLDS (his character, or his nerves) does not go after a target he cannot see: he keeps his
            //   place and fights what shows (a Veteran+ goes looking after Disposition.LongQuietSeconds). No temperament ⇒ as before.
            if (hunting && !Fdp.Toolkit.Perception.SightNow.Sees(world, self, hunted)
                && !Disposition.MaySearch(world, self, orderedAssault: true, Disposition.QuietSeconds(world, self, hunted)))
            {
                if (ws.Moving == 1) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                return NodeStatus.Running;
            }
            if (ws.Moving != 0 && hunting && Vector3.Distance(objective, ws.IssuedTo) > p.ArrivalRadius) { ws.Moving = 0; ws.Unreachable = 0; }   // it moved
            // ⭐⭐ CE-2523 (CE-4866; CE-2450's give-up, approved 2026-12-10) — an UNREACHABLE objective is sent again only every UnreachableRetrySeconds,
            //   and after UnreachableGiveUp failures in a row the step FAILS (his squad posts him elsewhere; the posture falls through to hold).
            //   ⛔ Was: re-sent on the same tick, for ever — 📐 city-battle: 18 men posted on upper floors the mesh does not reach asked for a path ~5×/s each.
            //   A BLOCKED failure keeps the immediate re-send (CE-2450: the re-send is right; the mover may move him later).
            double nowT = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            if (ws.Moving == 2)
            {
                if (nowT - ws.IssuedAt < UnreachableRetrySeconds) return NodeStatus.Running;
                ws.Moving = 0;
            }
            if (ws.Moving == 1)
            {
                var status = LocomotionMoveTo.Status(world, self);
                // ⭐ CE-2371 (AQ104 I, R-2079) — HUNTING, "arrived" on ANOTHER storey than the target is no arrival (📐 Peek and Fire §12.7: the
                //   person mover arrives in 2-D, so a man stood under his target one floor down for 160 s — the mover's own fix is backend's,
                //   HANDOFF_Behaviors_To_Backend_Area_Combat_And_Callouts item 1): re-issue the move, at most every StoreyRetrySeconds
                //   ⭐ CE-2373 — also a POSTED man (Stay: his post upstairs, D-2m's coverage picks one) — and, since backend's storey-aware
                //   arrival (CE-3319), "not arrived, not moving" under it: the mover stands still and a re-sent move plans the stairs
                double t = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
                bool storeyBound = (hunting || p.Stay != 0) && OtherStorey(world, self, objective);
                bool stuck = status == NodeStatus.Running && t - ws.IssuedAt >= StoreyRetrySeconds && world.HasComponent<SimTransform>(self)
                             && Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, ws.IssuedFrom) < StuckMetres;
                if (storeyBound && (status == NodeStatus.Success || stuck))
                {
                    if (ws.RetriedAt > 0 && t - ws.RetriedAt < StoreyRetrySeconds) return NodeStatus.Running;   // the first at once, then throttled
                    ws.RetriedAt = (SimInstant)t;
                    ws.Moving = 0;
                }
                else if (status == NodeStatus.Success && (hunting || p.Stay != 0))
                {
                    ws.Unreachable = 0;
                    // ⭐ CE-13015 (R-2148 ④, the Hold's rule) — ARRIVED where he stays (not hunting): he is HOLDING there, so threatened in the open
                    //   he lies down. 📐 front-trench-occupy: both Grenadiers reached their "hold here" spot before the first round and stood
                    //   crouched in the open for a minute (the under-fire drop acts on a moving man only); the riflemen beside them lay down
                    if (!hunting && MustGoDown(world, self)) StanceRequest.Set(world, self, StanceId.Prone, GoProneSeconds);
                    return NodeStatus.Running;   // there: the fight goes on
                }
                else if (status == NodeStatus.Success) { ws.Unreachable = 0; StopFiring(world, self, ref ws.Fire); return NodeStatus.Success; }
                else if (status == NodeStatus.Running) return NodeStatus.Running;
                else if (FailedUnreachable(world, self) && ws.ClimbOut == 0 && PeekAndFireNodes.InAHole(world, self))
                    // ⭐ CE-13017 (narrowed 2026-12-23) — OUT only: a man standing IN a fighting position. 📐 bisect + A/B, front-trench-occupy (3): for ANY man the
                    //   immediate re-send over the edge sent a Rifleman crossing the open to his bay (24 m short, his move unreachable) into a dither under fire —
                    //   upright in sight at 81.5 s; with the rule off the scenario passes every row. IN is the post's own climb (CE-13040, AdvanceParams.MayClimb)
                {
                    // ⭐⭐ CE-13017 (VT-4: the ORDER opens the climb — "an ordered climb out / jump in") — no way there without climbing an
                    //   earthwork's edge: the move is sent again AT ONCE over the edge (the climb links are the only thing the modifier opens, so an
                    //   upper floor stays unreachable and falls to CE-2523's wait). ⛔ Never the first try — a move with a way along a trench's floor
                    //   or round it keeps to it (front-trench-move: he walks the boards to the far end, never over the top). The brain reads no
                    //   terrain (R-4405): the navigation's own verdict decides. 📐 front-trench-exit: the defend's march lead, sent to a point ON
                    //   the trench's floor, failed unreachable and never walked (each hand-over ratcheted the squad 100 m south); the squad's move
                    //   north out of its bays failed the same way
                    ws.ClimbOut = 1;
                    ws.Unreachable = 0;
                    ws.Moving = 0;
                }
                else if (FailedUnreachable(world, self))   // ⭐ CE-2523
                {
                    if (++ws.Unreachable >= UnreachableGiveUp) { ws.Moving = 0; ws.Unreachable = 0; StopFiring(world, self, ref ws.Fire); return NodeStatus.Failure; }
                    ws.Moving = 2;
                    return NodeStatus.Running;
                }
                else if (FailedBlocked(world, self) && world.HasComponent<SimTransform>(self)
                         && Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, ws.IssuedFrom) < StuckMetres)
                {
                    // ⭐⭐ CE-13017 (the trace, 2026-12-22) — BLOCKED and never moved: 📐 front-trench-exit — the march slot lay on the trench's floor, one man
                    //   wide, with his squad-mates in their bays across it; the mover answered "blocked" every ~2 s and CE-2450's immediate re-send asked again
                    //   for ever. Now it counts as CE-2523's give-up — wait, retry, and after UnreachableGiveUp the step fails (his squad posts him elsewhere).
                    //   ⛔ Not a climb: tried first, it sent a man blocked on the floor under fire OUT over the lip (📐 front-trench-occupy (3) went red — a
                    //   Rifleman upright in the enemy's sight at 81.5 s). A blocked man who MOVED keeps CE-2450's immediate re-send.
                    if (++ws.Unreachable >= UnreachableGiveUp) { ws.Moving = 0; ws.Unreachable = 0; StopFiring(world, self, ref ws.Fire); return NodeStatus.Failure; }
                    ws.Moving = 2;
                    return NodeStatus.Running;
                }
                else { ws.Moving = 0; ws.Unreachable = 0; }   // blocked after moving, or taken over: issue it again
            }
            if (!LocomotionMoveTo.Issue(world, self, objective, p.Speed, p.ArrivalRadius, source: hunting ? MoveSource.Attack : LocomotionMoveTo.OrderSource(world, self),
                                        layerMask: (p.MayClimb != 0 && !hunting) || ws.ClimbOut != 0 ? ClimbMask : 0u)) return NodeStatus.Failure;   // ⭐ CE-13040 — into his fighting position · ⭐ CE-13017 — in or out, when only the climb reaches it
            ws.Moving = 1;
            ws.IssuedTo = objective;
            ws.IssuedAt = (SimInstant)(world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d);
            ws.IssuedFrom = world.HasComponent<SimTransform>(self) ? world.GetComponentRO<SimTransform>(self).Position : default;
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-2523</c> — an unreachable objective is sent again at most this often (s) · after this many unreachable failures in a row the advance fails.</summary>
        public const double UnreachableRetrySeconds = 3.0;
        public const int UnreachableGiveUp = 3;

        /// <summary>⭐ <c>CE-2523</c> — his current move failed because no path reaches its target (the mover's own verdict for THIS intent).</summary>
        internal static bool FailedUnreachable(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<NavigationStatus>() || !world.HasComponent<NavigationStatus>(self)
                || !world.HasComponent<NavigationIntent>(self)) return false;
            ref readonly var s = ref world.GetComponentRO<NavigationStatus>(self);
            if (s.IntentId != world.GetComponentRO<NavigationIntent>(self).IntentId) return false;
            // ⭐ CE-2527 — asked right after the move FAILED: an unreachable failure the navigation layer at once re-plans (CE-4674's re-plan
            //   after a navmesh change) reads InProgress with a re-plan counted, in the same frame. 📐 pc-defend-house's fall-back: every new move
            //   failed unreachable and was re-planned, so this read "blocked" and the advance re-sent it EVERY TICK for 90 s
            return s.Result == NavigationResult.FailedUnreachable || (s.Result == NavigationResult.InProgress && s.ReplanCount > 0);
        }

        /// <summary>⭐ <c>CE-13017</c> — his current move failed BLOCKED (the mover's own verdict for THIS intent).</summary>
        internal static bool FailedBlocked(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<NavigationStatus>() || !world.HasComponent<NavigationStatus>(self)
                || !world.HasComponent<NavigationIntent>(self)) return false;
            ref readonly var s = ref world.GetComponentRO<NavigationStatus>(self);
            return s.IntentId == world.GetComponentRO<NavigationIntent>(self).IntentId && s.Result == NavigationResult.FailedBlocked;
        }

        /// <summary>⭐ <c>CE-2371</c> (AQ104 I) — a storey is this tall (m): a target this much above or below him is on another floor.</summary>
        public const float StoreyMetres = 2.0f;
        /// <summary>⭐ <c>CE-2371</c> — an arrival on the wrong storey re-issues the hunt's move at most this often (s).</summary>
        public const double StoreyRetrySeconds = 3.0;
        /// <summary>⭐ <c>CE-2373</c> — moved less than this since the move was issued (m), for <see cref="StoreyRetrySeconds"/>: not moving.</summary>
        public const float StuckMetres = 0.5f;

        /// <summary>⭐ <c>CE-2371</c> (AQ104 I) — <paramref name="objective"/> is on another floor than <paramref name="self"/> stands on.</summary>
        internal static bool OtherStorey(EntityRepository world, Entity self, Vector3 objective)
            => world.HasComponent<SimTransform>(self) && MathF.Abs(world.GetComponentRO<SimTransform>(self).Position.Z - objective.Z) > StoreyMetres;

        /// <summary>⭐ <c>CE-2297</c> slice 2a (R-2055) — sits after a branch that can FINISH (the winner, the attack's target): Running when
        /// he stays, so its Success does not end the posture; else Success, which ends it as before. A failed branch never reaches it.</summary>
        [SharedAiAction]
        public static NodeStatus Stay(ref StayParams p, Entity self, EntityRepository world)
            => p.Stay != 0 ? NodeStatus.Running : NodeStatus.Success;

        /// <summary>⭐ <c>CE-2550</c> (R-2162) — how close to his hold a man is still AT it to start fighting from the cover there (m).</summary>
        public const float AtHoldMetres = 2f;
        /// <summary>⭐ <c>CE-2550</c> (R-2162) — how far from his hold the peek cycle may take him once it runs (its hide, its step out) (m).</summary>
        public const float HoldCoverMetres = 6f;

        /// <summary>
        /// ⭐⭐ <c>CE-2550</c> (R-2162) — a man HOLDING WHERE HE STANDS (a squad's hold, <see cref="AdvanceParams.Here"/>) who is IN COVER there,
        /// facing an enemy he knows of, FIGHTS FROM THAT COVER — the peek cycle (<see cref="PeekAndFireNodes.PeekAndFire"/>), whatever the decision
        /// says. ⛔ Was: the decision's AdvanceAndAttack (the enemy unseen scores it high) "advanced" onto the spot he already held — arrived, no
        /// peek, no round; 📐 rf-pinned-in-open: at the wreck Pinned fired nothing in 120 s, the gunman stopped firing at a man he could not see.
        /// Once the cycle runs it holds while he stays within <see cref="HoldCoverMetres"/> of the hold (its hide and step-out); a man in the
        /// open, a posted man (his own branches) or a man ordered elsewhere are not touched.
        /// </summary>
        [SharedAiCondition]
        public static bool HoldingAtCover(ref AdvanceParams p, ref PeekAndFireState ws, Entity self, EntityRepository world)
        {
            if (p.Here == 0 || p.Stay == 0 || !world.HasComponent<SimTransform>(self)) return false;
            if (!EqsTacticsNodes.TopAim(world, self, default, out _)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            float d = Vector3.Distance(at, p.Objective);
            if (ws.Phase != PeekPhase.Choose && d <= HoldCoverMetres) return true;   // fighting from it
            return d <= AtHoldMetres && StressModel.InCover(world, self, at);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2549</c> (R-2161) — a HOLD WHERE HE STANDS that RESUMES after one of his own reactions (a stress break, a crawl to cover)
        /// holds him where the reaction left him: the objective moves to his position. ⛔ Was: the resumed hold still pointed at the spot where it
        /// was given, and its advance walked him back there — 📐 rf-pinned-in-open: Pinned broke to the wreck (16–37 s), then walked back into
        /// the open in front of the gunman (43–46 s). A resume restamps <c>BehaviorState.RunSince</c> (<c>ResumePausedTask</c>); the posture's
        /// own moves (a flank, a firing position) do not, so he still comes back to his hold after those. Always Running.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus HoldWhereHeIs(ref AdvanceParams p, ref HoldHereState ws, Entity self, EntityRepository world)
        {
            if (p.Here == 0 || p.Stay == 0 || !world.HasComponent<BehaviorState>(self)) return NodeStatus.Running;
            var since = world.GetComponentRO<BehaviorState>(self).RunSince;
            if (ws.Seen != 0 && since != ws.RunSince && world.HasComponent<SimTransform>(self))
                p.Objective = world.GetComponentRO<SimTransform>(self).Position;   // resumed: he holds here now
            ws.Seen = 1;
            ws.RunSince = since;
            return NodeStatus.Running;
        }

        /// <summary>Stays where it is: stops a move the posture issued. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Hold(Entity self, EntityRepository world)
        {
            StopMoving(world, self);
            // ⭐ CE-2494 (R-2148 ④) — holding in the open while threatened (his squad in contact counts): he lies down, not only when he himself
            //   is shot at; a stance that goes on with him (AdvanceAndAttack crouches again for its move)
            if (MustGoDown(world, self)) StanceRequest.Set(world, self, StanceId.Prone, GoProneSeconds);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-2l (DA-80, R-2059; 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2l) — HOLD at a FRAME post: with nothing to
        /// fight he stands at his frame point (<see cref="PeekAndFireParams.Anchor"/>) beside the window and LEANS out toward the opening to
        /// watch — the same lean he fires from. Anything else (no frame post, his move there failed) holds as <see cref="Hold"/>. Running.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus HoldWatch(ref PeekAndFireParams p, ref FrameWatchState ws, Entity self, EntityRepository world)
        {
            if (p.Frame == 0 || p.AnchorRadius <= 0f || ws.Failed == 1 || !world.HasComponent<SimTransform>(self))
            {
                Straighten(ref ws, self, world);
                if (ws.Moving == 0)
                {
                    StopMoving(world, self);
                    // ⭐ CE-2494 (R-2148 ④) — the posture's Hold: in the open while threatened he lies down (no order exception: holding is not firing)
                    if (MustGoDown(world, self)) StanceRequest.Set(world, self, StanceId.Prone, GoProneSeconds);
                }
                return NodeStatus.Running;
            }
            if (ws.Moving == 1)
            {
                var status = LocomotionMoveTo.Status(world, self);
                if (status == NodeStatus.Running) return NodeStatus.Running;
                ws.Moving = 0;
                // ⭐⭐ CE-3463 — a move STOPPED from outside (the channel no longer runs a MoveTo: the branch he left stopped him as he came
                //   in, 📐 live ia-area-defend: one NAV_NONE 0.8 s after the frame move, then never another) is not the mover failing: it is
                //   sent again (a few times — never a ping-pong forever). Only the mover's own failure leaves him where he is.
                bool stopped = world.HasComponent<LocomotionChannel>(self)
                               && world.GetComponentRO<LocomotionChannel>(self).ActiveAction != NavigationConstants.ActionIdMoveTo;
                if (status != NodeStatus.Success && !(stopped && ws.Stopped++ < FrameMoveRetries)) { ws.Failed = 1; return NodeStatus.Running; }
            }
            var at = world.GetComponentRO<SimTransform>(self).Position;
            var side = NearerFrameSide(in p, at);   // ⭐⭐ CE-13417 — he watches from the frame side he is at (either is "beside the frame", DA-80)
            if (Vector3.Distance(at, side) > FrameWatchMetres)
            {
                Straighten(ref ws, self, world);
                ws.Moving = (byte)(LocomotionMoveTo.Issue(world, self, side, FrameWatchSpeed, PeekAndFireNodes.ArrivalRadius, source: MoveSource.SquadPost) ? 1 : 0);
                if (ws.Moving == 0) ws.Failed = 1;
                return NodeStatus.Running;
            }
            StanceRequest.Set(world, self, StanceId.Standing, PeekAndFireNodes.StanceBlendSeconds);
            Leans.Set(world, self, PeekAndFireNodes.LeanToward(world, self, in p, at));
            ws.Leaned = 1;
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13417</c> — a FRAME post's two frame points are both his post (DA-80: "stands beside the frame"; the side he fires from is chosen
        /// against the target, DA-79, and with nothing to fight neither is preferred): the nearer of them to <paramref name="at"/>; any other post its anchor.
        /// 📐 ia-area-defend (traced): the occupy advance took the guard to frame A, 1.7 m from his anchor at frame B — never "on his post" (1.5 m), so the
        /// occupy branch held him there and the watch that leans out never ran: blind behind the wall for the whole watch.
        /// </summary>
        internal static Vector3 NearerFrameSide(in PeekAndFireParams p, Vector3 at)
        {
            if (p.Frame == 0) return p.Anchor;
            var near = Vector3.DistanceSquared(at, p.FrameA) <= Vector3.DistanceSquared(at, p.FrameB) ? p.FrameA : p.FrameB;
            return Vector3.Distance(at, near) <= OccupiedMetres ? near : p.Anchor;   // standing at a frame side: that one; otherwise his anchor, as before
        }

        /// <summary>Leaving the watch: he straightens and his move stops.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.HoldWatch")]
        public static void Deactivate_HoldWatch(ref PeekAndFireParams p, ref FrameWatchState ws, Entity self, EntityRepository world)
        {
            Straighten(ref ws, self, world);
            if (ws.Moving == 1) StopMoving(world, self);
            ws = default;
        }

        /// <summary>⭐ D-2l — farther than this from his frame point he walks to it before he leans (m) · at this pace (m/s).</summary>
        public const float FrameWatchMetres = 0.75f, FrameWatchSpeed = 1.5f;
        /// <summary>⭐ <c>CE-3463</c> — how many times a frame move stopped from outside is sent again before he holds where he is.</summary>
        public const int FrameMoveRetries = 5;

        private static void Straighten(ref FrameWatchState ws, Entity self, EntityRepository world)
        {
            if (ws.Leaned == 0) return;
            Leans.Set(world, self, LeanSide.LeanNone);
            ws.Leaned = 0;
        }

        /// <summary>
        /// ⭐ <c>CE-3090</c> — a WOUNDED unit with no cover: stays where it is, lies down (<c>CE-2121</c> — the body performs it, the
        /// node does not wait) and returns fire at its top threat (re-aims when it changes). Running; a unit with no weapon channel
        /// or no stance still holds. 📄 <c>docs/DESIGN_Decision_Layer.md</c> §3.3f, §3.3g.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus HoldProne(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
        {
            StopMoving(world, self);
            StanceRequest.Set(world, self, StanceId.Prone, GoProneSeconds);
            Fire(world, self, ref ws, p.CooldownSeconds);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3170</c> (<c>docs/DESIGN_Entity_Control.md</c> C-5) — an ATTACK order's target: keeps it designated for this run
        /// (<see cref="DesignatedTarget"/> — the threat ranking's one reader puts it first, so every branch fights IT) and ends the
        /// posture with Success once it is out of the fight (<see cref="CombatLife"/>) — the order succeeded. On the first tick the
        /// unit is TOLD where it is: the target enters its memory as a reported contact (no sensor modality, so it does not read as
        /// in sight); after that fog of war applies. No target named = Failure: it ABSTAINS, so the RequireOne Parallel it sits in ends
        /// with its siblings (⭐ CE-2195 — as Running it outlived a failed sibling: a vehicle whose cycle found no hide sat in a dead
        /// reaction for ever, and the SOP could not react again).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus UntilTargetDown(ref DesignateParams p, ref DesignateState ws, Entity self, EntityRepository world)
        {
            if (p.TargetPacked == 0) return NodeStatus.Failure;
            var target = new Entity((ulong)p.TargetPacked);
            if (!Injury.IsInTheFight(world, target)) return NodeStatus.Success;
            Designate(world, self, target, ref ws.Told);
            // ⭐ CE-2371 (AQ104 D, R-2079) — the attack's target stays KNOWN until he is down (memory with evidence from the last 10 min)
            AreaAlert.Keep(world, self, target, world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ <c>CE-3170</c> / <c>CE-2230</c> — the ONE designation step: <paramref name="target"/> designated (the threat ranking puts it
        /// first) and, the first time (<paramref name="told"/> 0 → 1), entered in the unit's memory as a reported contact — no sensor
        /// modality, so it does not read as in sight. Shared by <see cref="UntilTargetDown"/> and the vehicle cycle's named target.
        /// </summary>
        internal static void Designate(EntityRepository world, Entity self, Entity target, ref byte told)
        {
            if (!DesignatedTarget.Of(world, self, out var designated) || !designated.Equals(target))
                DesignatedTarget.Set(world, self, target);
            if (!world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) { told = 1; return; }
            // ⭐ CE-2232 / CE-4035 G-5 (Next_2) — re-seeded whenever it is NOT remembered, not only the first time: 📐 measured live
            //   (ua-technical-scoot, instrumented): the seed is in memory on tick 1 and gone on tick 2 — ThreatEvaluationSystem writes its
            //   whole snapshot copy back through the command buffer every frame (ThreatEvaluationSystem.cs:211), erasing a same-frame write.
            //   The attack's target stays KNOWN until he is down (CE-2371, R-2079), so seeding it again is the design, not a workaround.
            if (told != 0 && Remembered(world, self, target)) return;
            told = 1;
            if (world.HasComponent<SimTransform>(target))
            {
                var at = world.GetComponentRO<SimTransform>(target).Position;
                ref var mem = ref world.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
                Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)target.PackedValue, at.X, at.Y, ReportedScore,
                    Fdp.Toolkit.Perception.PerceptionClock.Now(world), (Fdp.Toolkit.Perception.Components.SensorModality)0, at.Z);
            }
        }

        private static unsafe bool Remembered(EntityRepository world, Entity self, Entity target)
        {
            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            for (int i = 0; i < mem.Count; i++)
                if (mem.EntityIds[i] == (long)target.PackedValue) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-3170</c> — the memory score a reported target enters with: a contact just seen (live ≈ 14 s, then fading and
        /// forgotten ≈ 70 s unconfirmed — <c>PerceptionConstants.LiveFreshness</c>, <c>ForgetThreatScore</c>).</summary>
        public const float ReportedScore = Fdp.Toolkit.Perception.PerceptionConstants.FreshnessSaturation;

        /// <summary>
        /// ⭐ <c>CE-3082</c> D1 — true when THIS advance arrived: its move was issued and the channel reports Success. The HSM
        /// host's finish (an HSM activity's status is discarded, so the posture HSM leaves Advance for its Final state on this
        /// guard). Reads the SAME working state <see cref="AdvanceAndAttack"/> writes. 📄 <c>docs/DESIGN_Decision_Layer.md</c> §3.3c.
        /// </summary>
        /// <summary>⭐ <c>CE-2275</c> D-2e (PC-14, DA-45) — a POSTED man (<see cref="PeekAndFireParams.AnchorRadius"/> &gt; 0) who is not on his
        /// post yet goes there first, whatever the fight's decision: true until he first stands within <see cref="OccupiedMetres"/> of it (or
        /// on his alternate), then only if something carries him beyond the post's radius (his room). Measured live (<c>sq-defend-house</c>):
        /// the first contact flipped the posture to Suppress while a man was still on the stairs, and he stood there, 5 m off, until the
        /// squad's next re-issue. 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §8c D-2e.</summary>
        [SharedAiCondition]
        public static bool OffPost(ref PeekAndFireParams p, ref OccupyState ws, Entity self, EntityRepository world)
        {
            if (p.AnchorRadius <= 0f || !world.HasComponent<SimTransform>(self)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            // ⭐ CE-2366 — the blackboard's raw MatchRadius is 0 ("the default") — the effective 1 m, as PeekAndFire's own OnPost reads it
            float match = p.MatchRadius > 0f ? p.MatchRadius : PeekAndFireNodes.Defaults.MatchRadius;
            bool onAlternate = p.AnchorHasAlternate != 0 && Vector3.Distance(at, p.AnchorAlternate) <= match;
            // ⭐⭐ CE-13417 — at a FRAME post he is also on it standing at either frame point (both are "beside the frame", DA-80) — as on his alternate.
            //   ⛔ Not the distance itself: measured from the nearer frame side it changed every frame-posted man's occupy test far from his post too
            //   (📐 village-street-fight: 8 366 ticks over five men) and reshuffled the run
            bool onFrameSide = p.Frame != 0 && (Vector3.Distance(at, p.FrameA) <= OccupiedMetres || Vector3.Distance(at, p.FrameB) <= OccupiedMetres);
            onAlternate |= onFrameSide;
            float d = Vector3.Distance(at, p.Anchor);
            // ⭐⭐ CE-2588 — a real hysteresis: OCCUPIED within the nearer of OccupiedMetres and his post's radius, sent BACK only beyond the farther.
            //   ⛔ Was: occupied within 1.5 m, back beyond the radius — for a post smaller than 1.5 m (a clearing drill's stack point, 1.2 m) the two
            //   inverted, and a man between them flipped every tick: the occupy branch exited (its move stopped) and re-entered (a new move, the
            //   path dropped and planned again). 📐 bd-sixth-sense-clear-known: the clearer on the stair, 1.2–1.5 m from his stack point at its foot,
            //   re-issued his move twice every 0.2 s for 7 s and never got off the stair.
            float occupyAt = MathF.Min(OccupiedMetres, p.AnchorRadius);
            float backBeyond = MathF.Max(p.AnchorRadius, OccupiedMetres);
            if (ws.Occupied == 0)
            {
                if (d > occupyAt && !onAlternate) return true;
                ws.Occupied = 1;
                return false;
            }
            if (d <= backBeyond || onAlternate) return false;
            ws.Occupied = 0;   // carried out of his room: back to it
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-2356</c> (AQ102 B, R-2072) — the man is POSTED (<see cref="PeekAndFireParams.AnchorRadius"/> &gt; 0) at an OPENING: his
        /// post set a window, set-back, roof or frame shape (<see cref="CombatPostureBehavior.Post(in Hrot.Map.Definitions.Behavior.CombatPosturePostJsonDto, ref PeekAndFireParams)"/>
        /// leaves a plain cover post on the defaults, template 0). There he fights through PeekAndFire whatever the decision says — 📌 user,
        /// 2026-10-23: <i>"They are standing in the windows … without trying to take cover when the player starts firing at them."</i>
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus AtOpeningPost(ref PeekAndFireParams p, Entity self, EntityRepository world)
            => p.AnchorRadius > 0f && (p.Frame != 0 || (p.HideTemplate != 0 && p.HideTemplate != Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.BlueprintId))
                ? NodeStatus.Success : NodeStatus.Failure;

        /// <summary>
        /// ⭐⭐ <c>CE-2366</c> A (approved 2026-10-25) — <see cref="AtOpeningPost"/> AND something to fight (the threat ranking's top aim, the one
        /// <see cref="PeekAndFireNodes.PeekAndFire"/> fights). The guard of <c>CombatPosture</c>'s POSTED branch: a man posted at a window, frame
        /// or roof runs ONE peek cycle whatever the decision says (TakeCover, Suppress, Advance, HoldProne, Hold) — only a retreat or a new
        /// order ends it. 📐 Live <c>bt-window-duel</c>: every switch between those options tore the cycle down (its state is scratch), so he
        /// hopped between windows and fired 2 rounds in 180 s. Nothing to fight ⇒ the decision's branches run (Hold leans out to watch).
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus PostedWithThreat(ref PeekAndFireParams p, Entity self, EntityRepository world)
            => AtOpeningPost(ref p, self, world) == NodeStatus.Success && EqsTacticsNodes.TopAim(world, self, default, out _)
                ? NodeStatus.Success : NodeStatus.Failure;

        /// <summary>
        /// ⭐⭐ <c>CE-3463</c> — the man is posted at a FRAME post (D-2l): with nothing to fight he WATCHES from it (<see cref="HoldWatch"/>:
        /// leaned out at the opening) whatever the decision says — the quiet twin of <see cref="PostedWithThreat"/> (CE-2366 A). 📐 The
        /// decision cannot get him there: AdvanceAndAttack has no "anything to attack" input, so with no enemy it scores ≈ 1.0 against
        /// Hold's 0.38 (live <c>ia-area-defend</c>) — and its branch never leans, so a frame-posted guard stood behind the wall, blind.
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus AtFramePost(ref PeekAndFireParams p, Entity self, EntityRepository world)
            => p.Frame != 0 && p.AnchorRadius > 0f ? NodeStatus.Success : NodeStatus.Failure;

        /// <summary>
        /// ⭐⭐ D-13 (CE-4666, the prone half) — the man is posted at an OPEN post (<see cref="PeekAndFireParams.Open"/>: his squad's dispersal
        /// spot, no cover in reach). <c>CombatPosture</c> then holds him PRONE there (<see cref="HoldProne"/>), threat or not — the occupy
        /// branch before it walks him onto the post first. 📄 Defend &amp; Attack §8f D-2n.
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus AtOpenPost(ref PeekAndFireParams p, Entity self, EntityRepository world)
            => p.Open != 0 && p.AnchorRadius > 0f ? NodeStatus.Success : NodeStatus.Failure;

        /// <summary>⭐ D-2e — this close to his post he has occupied it (m): the advance's own arrival (1 m) plus a step.</summary>
        public const float OccupiedMetres = 1.5f;

        [SharedAiCondition]
        public static bool Arrived(ref AdvanceParams p, ref AdvanceState ws, Entity self, EntityRepository world)
            => ws.Moving == 1 && world.HasComponent<LocomotionChannel>(self)
               && LocomotionMoveTo.Status(world, self) == NodeStatus.Success;

        /// <summary>Leaving the posture: its sensors go.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.PostureSensors")]
        public static void Deactivate_PostureSensors(ref PostureSensorsParams p, ref PostureSensorsState ws, Entity self, EntityRepository world)
        {
            Drop(world, ws.Cover);
            Drop(world, ws.Retreat);
            ws = default;
        }

        /// <summary>⭐ <c>CE-3084</c> — leaving the approach: its two sensors go.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.ApproachSensors")]
        public static void Deactivate_ApproachSensors(ref PostureSensorsParams p, ref ApproachSensorsState ws, Entity self, EntityRepository world)
        {
            Drop(world, ws.Flank);
            Drop(world, ws.Firing);
            Drop(world, ws.Throw);   // ⭐ WL-4
            ws = default;
        }

        /// <summary>Leaving the Suppress branch: the weapon stops.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.Engage")]
        public static void Deactivate_Engage(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
            => StopFiring(world, self, ref ws);

        /// <summary>⭐ AQ89 A — leaving the suppression: the weapon stops; ⭐ CE-8311 (D-15) — the firing-position search and its move stop,
        /// and he gets up (he may have suppressed prone).</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.Suppress")]
        public static void Deactivate_Suppress(ref SuppressParams p, ref SuppressRunState ws, Entity self, EntityRepository world)
        {
            StopFiring(world, self, ref ws.Fire);
            ReleaseSuppressor(ref p.From, ref ws.Place, self, world);
            StanceRequest.Set(world, self, StanceId.Standing, GetUpSeconds);
            ws = default;
        }

        /// <summary>⭐ <c>CE-3090</c> — leaving the prone hold: the weapon stops and the unit gets up (<c>CE-2121</c>).</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.HoldProne")]
        public static void Deactivate_HoldProne(ref EngageParams p, ref EngageState ws, Entity self, EntityRepository world)
        {
            StopFiring(world, self, ref ws);
            StanceRequest.Set(world, self, StanceId.Standing, GetUpSeconds);
        }

        /// <summary>⭐ <c>CE-2121</c> — first-cut body timings (the fake backend uses them as the transition time).</summary>
        public const float GoProneSeconds = 1.0f, GetUpSeconds = 0.8f;

        /// <summary>Leaving the advance: the move and the weapon stop.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.PostureNodes.AdvanceAndAttack")]
        public static void Deactivate_AdvanceAndAttack(ref AdvanceParams p, ref AdvanceState ws, Entity self, EntityRepository world)
        {
            StopFiring(world, self, ref ws.Fire);
            if (ws.Moving == 1) StopMoving(world, self);
            ws = default;
        }

        // ── the shared steps ─────────────────────────────────────────────────────────────────────────

        // ⭐ CE-3136 P-6 — internal: PeekAndFire keeps its two sensors through it.
        internal static EqsSensorHandle Keep(EqsSensorHandle handle, EntityRepository world, Entity self, int site, uint template,
                                            in PostureSensorsParams p, in ThreatAim threat, bool retarget)
        {
            var config = new EqsSensor
            {
                BlueprintId         = template,
                Epoch               = 1,
                SearchRadius        = p.SearchRadius,
                FactionFilter       = p.FactionFilter,
                PublishPolicy       = (byte)EqsPublishPolicy.ScoreDelta,
                ScoreDeltaThreshold = p.ScoreDeltaThreshold,
                ContextSlot0        = self,
            };
            EqsTacticsNodes.Point(ref config, in threat);
            var child = handle.IsValid && world.IsAlive(handle.ChildId) ? handle.ChildId : Entity.Null;
            if (child.IsNull)
            {
                child = EqsChildSensor.Ensure(world, self, site, in config);
                if (child.IsNull) return default;
                if (!EqsTacticsNodes.PointsAt(world.GetComponentRO<EqsSensor>(child), in threat)) EqsChildSensor.Refresh(world, child, in config);
                return new EqsSensorHandle(child);
            }
            if (retarget) EqsChildSensor.Refresh(world, child, in config);
            return handle;
        }

        internal static void Drop(EntityRepository world, EqsSensorHandle handle)
        {
            if (handle.IsValid && world.IsAlive(handle.ChildId)) EqsChildSensor.Destroy(world, handle.ChildId);
        }

        /// <summary>Aims the weapon at the top threat (a new command only when the target changed or the last one failed).
        /// False when the unit has no weapon channel. ⭐ <c>CE-2108</c>: the ONE fire step — <see cref="EqsTacticsNodes"/>
        /// fires on the move through it too.</summary>
        internal static bool Fire(EntityRepository world, Entity self, ref EngageState ws, float cooldown, int rounds = 0, bool blind = false, bool disciplined = false)
        {
            if (!world.HasComponent<WeaponChannel>(self)) return false;
            if (!EqsTacticsNodes.TopThreat(world, self, ws.Threat, out var threat) || !world.IsAlive(threat))
            {
                StopFiring(world, self, ref ws);
                return true;
            }
            // ⭐ CE-2282 DA-27 — he SHOOTS only inside his sector (he still HIDES from every threat — TopThreat is unchanged): the top
            //   threat outside it gives way to the first remembered one inside, else he holds fire
            if (!Fdp.Toolkit.Behavior.Components.EngagementAreas.Allows(world, self, threat))
            {
                threat = EqsTacticsNodes.FirstAllowedRemembered(world, self);
                if (threat.IsNull) { StopFiring(world, self, ref ws); return true; }
            }
            // ⭐⭐ CE-8317 (user-approved 2026-11-24) — he SHOOTS only what his weapons can hurt (he still HIDES from the top threat — TopThreat is
            //   unchanged): a tank his rifle cannot touch gives way to the first remembered enemy in his sector he CAN hurt, else he holds fire.
            //   📐 live village-street-fight: 517 rifle rounds at the M1, 158 at the T-72, while enemy infantry was in sight
            if (!MayShoot(world, self, threat))   // ⭐ CE-13029 — and never an aircraft he may not fire at
            {
                threat = EqsTacticsNodes.FirstAllowedRemembered(world, self, hurtableOnly: true);
                if (threat.IsNull) { StopFiring(world, self, ref ws); return true; }
            }
            return Fire(world, self, ref ws, cooldown, rounds, threat, blind, disciplined);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13029</c> / <c>CE-13075</c> (Drone War §6.4, R-4420) — THE ONE "may he shoot this target" every brain target pick asks: his
        /// weapons can hurt it (<c>ThreatDanger.ICanHurt</c>, CE-8317) and it is not an aircraft he may not fire at
        /// (<c>AirDefenceWeapons.MayNotFireAtAircraft</c>: a drone only while it attacks him, in the drone reach). Read by this fire step, the
        /// firefight lock (<c>PeekAndFireNodes</c>) and the fallback pick (<c>EqsTacticsNodes.FirstAllowedRemembered</c>). 📐 front-trench-assault-under-drone:
        /// the squad leader's posture fire took the recon drone ~95 m out as its top threat at 1.1 s.
        /// </summary>
        internal static bool MayShoot(EntityRepository world, Entity self, Entity target)
            => Fdp.Toolkit.Perception.ThreatDanger.ICanHurt(world, Tkb(world), self, target)
               && !Fdp.Toolkit.Combat.AirDefenceWeapons.MayNotFireAtAircraft(world, self, target);

        /// <summary>⭐ <c>CE-4989</c> — blind fire goes on this long (s) after the threat was last SEEN: a man just lost — the peek's own
        /// <c>PeekAndFireNodes.BlindFreshSeconds</c>.</summary>
        public const double BlindLostSeconds = PeekAndFireNodes.BlindFreshSeconds;

        /// <summary>⭐ <c>CE-4989</c> — how often (s) a suppressor re-measures whether his blind round reaches the spot (up to three line casts).</summary>
        public const double BlindReachRecheckSeconds = 0.5;

        /// <summary>
        /// ⭐⭐ <c>CE-4989</c> (coordinator's lean, user: <i>"go ahead with all"</i>) — FIRE DISCIPLINE: blind fire (rounds at where a hidden man
        /// was) only at a man just lost (SEEN within <see cref="BlindLostSeconds"/>) or where the round REACHES — some stance's line from here to the
        /// remembered spot is clear (<c>StanceToReach</c>, the same measure D-15 places the suppressor by); else the step
        /// is aimed-only — he fires when he sees him and holds his rounds while he does not. ⭐ Only the suppress POSTURE's own choice is disciplined
        /// (<see cref="Suppress"/> without an ordered assault, <see cref="SuppressFromPost"/>): an ORDER to suppress (<c>SuppressBehavior</c>), an
        /// ordered assault (AQ115) and a man closing to throw under his own fire (AQ89 C, <c>FireAlways</c>) keep their blind fire — 🔒 AQ89's user
        /// words: blind fire buys time for closing, for a man brave enough or told to. ⚠ Disciplining the assault too was measured and dropped:
        /// T1b's defender then never fires — the attacker's shots are his only cue (CE-4991). 📐 Tutorial T4, since the blind-fire hold shrank to the muzzle (CE-2584): the attacking
        /// squad fired 216 rounds in 57 s, 205 stopped by terrain a median 100 m short of a defender it could not see — the suppress posture's
        /// blind fire (probed: 26 of 30 blind orders were <c>PostureNodes.Suppress</c>, 4 <c>SuppressFromPost</c>, none the peek). Records when
        /// it sees the threat (<see cref="EngageState.SeenAt"/>).
        /// </summary>
        internal static bool BlindJustified(EntityRepository world, Entity self, ref EngageState ws, Entity threat)
        {
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            if (Fdp.Toolkit.Perception.SightNow.Sees(world, self, threat)) { ws.SeenAt = (SimInstant)now; return true; }
            if ((double)ws.SeenAt > 0d && now - (double)ws.SeenAt <= BlindLostSeconds) return true;
            if (!world.HasComponent<SimTransform>(self) || Fdp.Toolkit.World.WorldQuery.Of(world) == null) return true;   // nothing to judge the line by: the old rule
            if ((double)ws.ReachCheckedAt > 0d && now - (double)ws.ReachCheckedAt < BlindReachRecheckSeconds) return ws.Reaches != 0;
            ws.ReachCheckedAt = (SimInstant)System.Math.Max(now, 1e-6);
            // no known spot: the executor holds a blind round anyway (HoldNotSeen) — the flag stays as asked, so it never flips and re-issues the
            //   weapon order (📐 village-street-mg-flank: flipping it restarted the gunner's aim each time; the gun was never silenced)
            bool reaches = true;
            if (HiddenTargetThrow.LastKnown(world, self, threat, out var at, out byte seenStance))
                StanceToReach(world, self, at, seenStance == 0 ? null : (StanceId)(seenStance - 1), out reaches);
            ws.Reaches = reaches ? (byte)1 : (byte)0;
            return reaches;
        }

        /// <summary>⭐ <c>CE-8317</c> — the TKB, or null (then every target counts as hurtable).</summary>
        internal static Fdp.Interfaces.ITkbDatabase? Tkb(EntityRepository world)
            => world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;

        /// <summary>
        /// ⭐ <c>CE-3158</c> G4 / L5 — the same ONE aimed step at a NAMED target (no re-ranking): what the caller checked for sight is
        /// what is shot at. Used by the fire-from-cover node's locked target and by <c>CgfNodes.Action_FireAtTarget</c>.
        /// </summary>
        internal static unsafe bool Fire(EntityRepository world, Entity self, ref EngageState ws, float cooldown, int rounds, Entity threat, bool blind = false, bool disciplined = false)
        {
            if (!world.HasComponent<WeaponChannel>(self)) return false;
            if (threat.IsNull || !world.IsAlive(threat)) { StopFiring(world, self, ref ws); return true; }
            if (blind && disciplined) blind = BlindJustified(world, self, ref ws, threat);   // ⭐ CE-4989 — fire discipline (the suppress posture's own choice)
            ref var channel = ref world.GetComponentRW<WeaponChannel>(self);
            if (world.HasComponent<BehaviorState>(self)) channel.BehaviorInstanceId = world.GetComponent<BehaviorState>(self).InstanceId;
            byte blindFire = blind ? (byte)1 : (byte)0;
            bool reissue = !threat.Equals(ws.Threat)
                        || channel.ActiveAction != CombatConstants.ActionIdAimAndFire
                        || channel.Status == NodeStatus.Failure
                        || Unsafe.As<byte, AimAndFireParams>(ref channel.Params[0]).BlindFire != blindFire;   // ⭐ AQ89 A
            if (!reissue) return true;
            // ⭐ CE-3089 (G7, backend — a cross-lane line, said in the P2 handoff's SYNC) — the posture / tactics fire step lets the
            //   executor choose the weapon per shot (25 mm at infantry, TOW at a tank). 📄 Utility demo design §12 W3.
            Unsafe.As<byte, AimAndFireParams>(ref channel.Params[0]) = new AimAndFireParams
                { Target = threat, CooldownSeconds = cooldown, Mount = AimAndFireParams.MountAuto, Rounds = rounds, BlindFire = blindFire };   // ⭐ CE-3136 P-6 — B7's count
            unchecked { channel.ActionInstanceId++; }
            channel.ActiveAction = CombatConstants.ActionIdAimAndFire;
            channel.Status = NodeStatus.Running;
            ws.Threat = threat;
            return true;
        }

        internal static void StopFiring(EntityRepository world, Entity self, ref EngageState ws)
        {
            if (!ws.Threat.IsNull && world.HasComponent<WeaponChannel>(self))
            {
                ref var channel = ref world.GetComponentRW<WeaponChannel>(self);
                if (channel.ActiveAction == CombatConstants.ActionIdAimAndFire)
                {
                    channel.ActiveAction = 0;
                    unchecked { channel.ActionInstanceId++; }
                }
            }
            ws.Threat = Entity.Null;
        }

        private static void StopMoving(EntityRepository world, Entity self) => LocomotionMoveTo.Stop(world, self);
    }
}
