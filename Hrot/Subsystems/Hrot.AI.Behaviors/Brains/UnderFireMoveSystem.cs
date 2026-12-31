using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Executors;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-2319</c> / <c>CE-2320</c> (AQ96 A, B, C, C3) — how a soldier moves under fire, as ONE reflex over the move every play issues
    /// (<see cref="LocomotionMoveTo.Issue"/> stamps <see cref="UnderFireMove"/>): the rush speed while threatened, the gait re-picked when the
    /// threat changes, and the DROP — a near miss or hit in the open puts him prone with the move halted; he rises when the fire on him lapses
    /// or his half is covered, after a side step (never up where he dropped), or crawls to a cover point near him first. The plays never see
    /// it: the channel stays Running (the move's executor ignores the reflex's intents, <see cref="UnderFireMove.HoldIntentId"/>).
    /// 📄 docs/blueprints/Architect_Question_96_Movement_Under_Fire.md §2a–§3.
    /// </summary>
    public static class UnderFire
    {
        /// <summary>⭐ <c>CE-3810</c> — the longest a man under fire stays up crossing to cover (s): a rush is 3–5 s ("I'm up, he sees me, I'm down"); longer, he crawls.</summary>
        public const float RushSeconds = 4f;
        /// <summary>A rush (m/s) — Squad Tactics §7.6 (3–5 s over 10–15 m); the crouched cap makes it 3.</summary>
        public const float RushSpeed = 4f;
        /// <summary>No near miss or hit for this long (s) ⇒ the fire on him has lapsed: he may rise.</summary>
        public const double LapseSeconds = 3.0;
        /// <summary>He does not drop again until he has been up this long (s) — one rush.</summary>
        public const double UpBeforeDropSeconds = 3.0;
        /// <summary>A near miss older than this (s) is not one to drop for.</summary>
        public const double FreshFireSeconds = 1.0;
        /// <summary>Within this of where the move ends (m) he is arriving at his cover, not out in the open.</summary>
        public const float ArrivingMetres = 3f;
        /// <summary>The side step before he rises (m).</summary>
        public const float ShiftMetres = 1.5f;
        /// <summary>A cover point this near (m) is worth crawling to while the fire goes on.</summary>
        public const float CrawlCoverMetres = 10f;
        /// <summary>⭐ <c>CE-2343</c> (R-2066 C) — a move ending this far (m) past the cover he crawled to, on the enemy's side of it, is one
        /// he does not rise back to: he stays at the cover. Past the stand-off and the obstacle's depth.</summary>
        public const float PastCoverMetres = 1.5f;
        /// <summary>⭐ <c>CE-2343</c> — only a destination this near his cover (m) is given up: a far one is an advance, and he rushes on.</summary>
        public const float StayNearMetres = CrawlCoverMetres;
        /// <summary>A side step or a crawl gives up after this long (s).</summary>
        public const double ShiftSeconds = 3.0, CrawlSeconds = 12.0;
        /// <summary>⭐ C3 — how long one stamp of "your half is covered" lasts (s): the covering gate's own window.</summary>
        public const double CoveredSeconds = SquadGates.CoveringSeconds;
        /// <summary>The stance blend into and out of the drop (s).</summary>
        public const float DropBlendSeconds = 0.3f;
        /// <summary>⭐ <c>CE-2363</c> (AQ102 R2-3) — pinned in the open, he lies this long (s, seeded per man and per scoot) before he scoots.</summary>
        public const double ScootAfterMinSeconds = 6.0, ScootAfterMaxSeconds = 12.0;
        /// <summary>⭐ <c>CE-2363</c> — how far a scoot goes (m, seeded), sideways to the shooter.</summary>
        public const float ScootMinMetres = 2f, ScootMaxMetres = 4f;
        /// <summary>⭐ <c>CE-2363</c> — a scoot gives up after this long (s): 4 m at the prone crawl's 1.2 m/s, with room to start.</summary>
        public const float ScootSeconds = 6f;
        /// <summary>⭐ <c>CE-13015</c> (D-16) — a bound: up 3–5 s (Squad Tactics §7.6: "I'm up, he sees me, I'm down"), down 2–3 s; the exposure re-asked every 1 s.</summary>
        public const double BoundUpMinSeconds = 3.0, BoundUpMaxSeconds = 5.0, BoundDownMinSeconds = 2.0, BoundDownMaxSeconds = 3.0, ExposureAskSeconds = 1.0;
        /// <summary>⭐ <c>CE-2363</c> — pinned this long (s) with no friend within <see cref="AloneMetres"/>, he looks for cover out to
        /// <see cref="FarCoverMetres"/>.</summary>
        public const double AlonePinnedSeconds = 30.0;
        /// <summary>⭐ <c>CE-2363</c> — no friend this near (m) is a man alone.</summary>
        public const float AloneMetres = 30f;
        /// <summary>⭐ <c>CE-2363</c> — the widened cover search (m) for a man pinned alone.</summary>
        public const float FarCoverMetres = 30f;
        /// <summary>The prone crawl (m/s) — <c>StanceSpeed</c> 0.2 × the 6 m/s run; times the crawl to a far cover.</summary>
        public const float CrawlSpeed = 1.2f;

        /// <summary>True when <paramref name="gait"/> is a soldier's move the reflex keeps (Tactical or Crouched).</summary>
        public static bool Keeps(MoveGait gait) => gait == MoveGait.Tactical || gait == MoveGait.Crouched;

        /// <summary>
        /// Called by <see cref="LocomotionMoveTo.Issue"/> after it wrote the channel: stamps the move (or lets go of a move it does not keep).
        /// A man already DOWN who is handed a new move stays down — the system halts the new move's intent on its next pass.
        /// </summary>
        public static void Stamp(EntityRepository world, Entity self, uint actionInstanceId, MoveGait gait, float askedSpeed, bool threatened, bool coverCrawl = false)
        {
            if (!world.IsComponentTypeRegistered<UnderFireMove>()) return;
            bool keeps = Keeps(gait) && StanceRequest.CanCarry(world, self);
            if (!world.HasComponent<UnderFireMove>(self))
            {
                if (!keeps) return;
                // ⭐ N-11 (CE-4473) — ADDED WITH ITS FINAL VALUE (one structural change): inside the brains' parallel phase an add is deferred to
                //   the batch's buffer, so adding a default and then writing it would write a component that is not there yet
                var fresh = new UnderFireMove();
                Fill(ref fresh, actionInstanceId, gait, askedSpeed, threatened, coverCrawl);
                world.AddComponent(self, fresh);
                return;
            }
            ref var u = ref world.GetComponentRW<UnderFireMove>(self);
            if (!keeps)
            {
                u.ActionInstanceId = 0;
                u.HoldIntentId = 0;
                u.Phase = UnderFirePhase.Moving;
                return;
            }
            Fill(ref u, actionInstanceId, gait, askedSpeed, threatened, coverCrawl);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3810</c> (user, `2026-12-23`: <i>"Crawl to it."</i>) — THE one test of whether a move to cover is made on the belly: he is under fire (a near miss or
        /// hit within <see cref="LapseSeconds"/>), in the open, carrying nobody, and <paramref name="metres"/> at the pace he can actually make (crouched, wounded) is
        /// longer than a rush (<see cref="RushSeconds"/>). <paramref name="paceFactor"/>: the share of that pace he keeps on this walk (a walk that is no rush — the deck
        /// walk, his face to the enemy — keeps <see cref="CarKinem.Controllers.ManualMotion.BackAndStrafeFactor"/>). ⚠ Read by the cover moves only (<c>MoveSource.CoverSearch</c>, and the walk on a moving deck).
        /// </summary>
        public static bool CrawlsToCover(EntityRepository world, Entity self, float metres, float speed, float paceFactor = 1f)
        {
            if (!StanceRequest.CanCarry(world, self) || !world.HasSingletonUnmanaged<GlobalTime>() || !world.HasComponent<SimTransform>(self)) return false;
            double now = world.GetSingletonUnmanagedRO<GlobalTime>().TotalTime;
            if (now - LastFire(world, self) > LapseSeconds || CarryLoad.Factor(world, self) < 1f
                || Fdp.Toolkit.Combat.GrenadeRules.Indoors(world, world.GetComponentRO<SimTransform>(self).Position, out _)) return false;
            float pace = speed;
            if (world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() && world.HasComponent<global::CarKinem.Core.VehicleParams>(self))
            {
                float top = world.GetComponentRO<global::CarKinem.Core.VehicleParams>(self).MaxSpeedFwd * Hrot.MuscleCharacter.Animation.Components.StanceSpeed.Factor(StanceId.Crouched)
                            * (world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() ? Fdp.Toolkit.Combat.Injury.SpeedFactor(world, self) : 1f);
                if (top > 0f) pace = MathF.Min(pace, top);
            }
            pace *= paceFactor;
            return pace > 0f && metres / pace > RushSeconds;
        }

        private static void Fill(ref UnderFireMove u, uint actionInstanceId, MoveGait gait, float askedSpeed, bool threatened, bool coverCrawl)
        {
            u.ActionInstanceId = actionInstanceId;
            u.HoldIntentId = 0;   // the executor's OnEnter writes the move's own intent; a man down is re-halted by the system
            u.Gait = (byte)gait;
            u.AskedSpeed = askedSpeed;
            u.Threatened = threatened ? (byte)1 : (byte)0;
            u.CoverCrawl = coverCrawl ? (byte)1 : (byte)0;
            if (coverCrawl) u.Phase = UnderFirePhase.Moving;   // ⭐ CE-3810 — the crawl IS the move: a man down goes on it, not halted again
            else if (u.Phase != UnderFirePhase.Moving) u.Phase = UnderFirePhase.Down;   // a side step or crawl in hand is dropped: down again
        }

        /// <summary>⭐ AQ96 C3 — the play that checks the covering gate tells a mover his half is covered (for <see cref="CoveredSeconds"/>).</summary>
        /// <remarks>⭐ <c>CE-2601</c> ③ — the mark is ANOTHER man's state: inside the brains' parallel phase it is a follow-up (played after the phase in batch
        /// order, read by his reflex from the next tick), never a write from the commander's thread. 📐 Was a direct write — the read check threw on it
        /// (<c>CE2158_*</c> under HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1). No allocation: the time rides the follow-up's argument.</remarks>
        public static void MarkCovered(EntityRepository world, Entity member, double now)
        {
            if (!world.IsComponentTypeRegistered<UnderFireMove>()) return;
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(CoveredMark.Instance, member, 0, BitConverter.DoubleToInt64Bits(now)); return; }
            CoveredMark.Mark(world, member, now);
        }

        /// <summary>⭐ <c>CE-2601</c> ③ — <see cref="MarkCovered"/>'s write, on the member (serially).</summary>
        private sealed class CoveredMark : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly CoveredMark Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Mark(repo, e, BitConverter.Int64BitsToDouble(arg));
            public static void Mark(EntityRepository world, Entity member, double now)
            {
                if (!world.IsAlive(member) || !world.HasComponent<UnderFireMove>(member)) return;
                world.GetComponentRW<UnderFireMove>(member).CoveredUntil = (SimInstant)(now + CoveredSeconds);
            }
        }

        /// <summary>The move speed for a threatened soldier: at least the rush.</summary>
        public static float Pace(float asked, bool threatened) => threatened ? MathF.Max(asked, RushSpeed) : asked;

        /// <summary>The time of the last near miss or hit on <paramref name="self"/> (−∞ when none).</summary>
        public static double LastFire(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<RecentSenses>() || !world.HasComponent<RecentSenses>(self)) return double.NegativeInfinity;
            ref readonly var r = ref world.GetComponentRO<RecentSenses>(self);
            double t = Math.Max(r.NearMiss, r.Hit);
            return t > 0 ? t : double.NegativeInfinity;
        }

        /// <summary>One frame of the reflex for <paramref name="self"/> (the system's body; public for the rails).</summary>
        public static unsafe void Step(EntityRepository world, Entity self, double now)
        {
            AskExposure(world, self, now);   // ⭐ CE-13015 — before the ref below: the ask may create its sensor
            ref var u = ref world.GetComponentRW<UnderFireMove>(self);
            u.Rushing = 0;   // ⭐ CE-2538 — re-earned below, only on a threatened move under way
            if (u.ActionInstanceId == 0 || !world.HasComponent<LocomotionChannel>(self)) return;
            ref readonly var ch = ref world.GetComponentRO<LocomotionChannel>(self);
            if (ch.ActiveAction != NavigationConstants.ActionIdMoveTo || ch.ActionInstanceId != u.ActionInstanceId || ch.Status != NodeStatus.Running)
            {
                // the play moved on (arrived, failed, another action): the reflex lets go — the next move re-stamps
                u.ActionInstanceId = 0;
                u.HoldIntentId = 0;
                if (u.Phase != UnderFirePhase.Moving) { u.Phase = UnderFirePhase.Moving; u.UpSince = (SimInstant)now; return; }
                // ⭐ CE-6595 — the BOUND (CE-13015) also at the END of a move: up longer than a bound, seen, in the open ⇒ down on arrival, as the bound's
                //   own drop (he rises into his next move after BoundDown). 📐 tut-m1-ground: a 13 m formation move ended inside ArrivingMetres before the bound
                //   came due, and he stood at the post in an enemy's sight until the next play — the bound timed ONE move, his exposure ran across moves.
                // ⛔⛔⛔ CE-13359 (R-4465) — ONLY A MOVE THAT ARRIVED BOUNDS. The branch above fires for three different things — "arrived, failed,
                //   another action" — and CE-6595's bound-on-arrival used to fire for ALL of them. ⇒ a man whose move was SUPERSEDED by another action
                //   was bounded as though he had got there.
                // 📐 Measured on usv-harbour-attack: the Deck Gunner's gun is on the ship, so his SetUpWeapon hands him to a DECK WALK
                //   (`WalkAboard`, ActionIdMoveAboard — EmbarkNodes.cs:169 / CE-19039). The reflex let the move go, then dropped him anyway, again and
                //   again: Crouched/Moving -> Prone/Down -> Crouched/Moving the whole way to his gun. That is the user's run-drop-run, and no gait on
                //   the order could reach it — the drop came AFTER the reflex had already released the move.
                // ⭐ CE-6595's own words are "down ON ARRIVAL" and "a 13 m formation move ENDED": this makes the code say that. A move that failed, or
                //   that another action replaced, is not an arrival.
                bool arrived = ch.ActiveAction == NavigationConstants.ActionIdMoveTo && ch.Status == NodeStatus.Success;
                if (arrived && BoundsOnArrival(world, self, in u, now))
                {
                    GoDown(world, self, ref u, now);
                    u.Bounding = 1;
                }
                return;
            }
            if (!world.HasComponent<NavigationIntent>(self) || !world.HasComponent<SimTransform>(self)) return;
            MoveToParams move;
            fixed (byte* src = ch.Params) move = *(MoveToParams*)src;
            var gait = (MoveGait)u.Gait;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            bool threatened = TacticalGait.Threatened(world, self);
            double lastFire = LastFire(world, self);
            uint intentId = world.GetComponentRO<NavigationIntent>(self).IntentId;

            switch (u.Phase)
            {
                case UnderFirePhase.Moving:
                {
                    if (u.CoverCrawl != 0) return;   // ⭐ CE-3810 — crawling to cover: nothing to add, and nothing may stand him up
                    // ── C: the drop — a fresh near miss or hit, out in the open, not straight after he rose, not carrying a man ──
                    //   ⭐ CE-2366 — IN THE OPEN only (R-2061: "a near miss in the open DROPS him"): inside a building his move stays the
                    //   crouched rush (📐 live bt-window-duel: a defender moving between two windows dropped and crawled the long way round
                    //   the stairwell, ~15 s for 4 m)
                    //   ⭐ CE-13049 — nor ON A TRENCH'S BOARDS (OnTrenchBoards): the earth is beside him; he goes on along the boards crouched. 📐 logged on
                    //   front-trench-clear: the clearing file dropped flat on the boards at the first near miss and, under the remnant's steady fire, never rose
                    if (lastFire > u.ReactedFireAt && now - lastFire <= FreshFireSeconds && now - u.UpSince >= UpBeforeDropSeconds
                        && Flat(move.Destination - at).Length() > ArrivingMetres && CarryLoad.Factor(world, self) >= 1f
                        && !Fdp.Toolkit.Combat.GrenadeRules.Indoors(world, at, out _) && !OnTrenchBoards(world, at))
                    {
                        u.ReactedFireAt = (SimInstant)lastFire;
                        GoDown(world, self, ref u, now);
                        return;
                    }
                    // ── ⭐ CE-13015 (D-16, Squad Tactics §7.6.5) — the BOUND: up BoundUp (3–5 s), seen by his own knowledge, in the open, not arriving ⇒ down ──
                    // ⭐ CE-13206 — the drop is due its blend EARLY, so the whole time off the ground (the drop's blend included) stays within the 3–5 s up.
                    //   📐 front-trench-assault-under-drone: a 5 s bound kept the B Rifleman up 5.4 s in an enemy's sight, crossing to his trench bay
                    if (threatened && now - u.UpSince >= BoundUp(self, u.UpSince) - DropBlendSeconds && Flat(move.Destination - at).Length() > ArrivingMetres
                        && CarryLoad.Factor(world, self) >= 1f && !Fdp.Toolkit.Combat.GrenadeRules.Indoors(world, at, out _) && !OnTrenchBoards(world, at)   // ⭐ CE-13049 — nor on the boards
                        && Exposed(world, self, in u, at))
                    {
                        GoDown(world, self, ref u, now);
                        u.Bounding = 1;
                        return;
                    }
                    // ── B + A: the threat changed mid-move ⇒ the gait and the pace follow it ──
                    byte t = threatened ? (byte)1 : (byte)0;
                    if (t != u.Threatened)
                    {
                        u.Threatened = t;
                        if (TacticalGait.StanceFor(world, self, gait) is StanceId stance)
                            StanceRequest.Set(world, self, stance, TacticalGait.BlendSeconds);
                        float pace = Pace(u.AskedSpeed, threatened);
                        if (MathF.Abs(pace - move.Speed) > 0.01f) Repace(world, self, ref move, pace);
                    }
                    // ⭐⭐ CE-2538 (R-2156) — a threatened move on his feet is a RUSH: his weapon holds (RushFire) unless nobody covers him or he
                    //   is closing on the enemy, and then it fires unaimed from the carry. 📐 uf-car-shootout: moving to cover while aiming he kept
                    //   0.6 of his pace (the strafe), firing blind 0.75 m/s — "slow like hell" in the enemy's fire
                    if (threatened && Keeps(gait))
                    {
                        u.Rushing = 1;
                        u.FiresOnTheRush = !FriendCovering(world, self, at, AloneMetres) || Closing(world, self, at, move.Destination) ? (byte)1 : (byte)0;
                    }
                    return;
                }
                case UnderFirePhase.Down:
                {
                    if (intentId != u.HoldIntentId)   // a new move was handed to a man down
                    {
                        u.HoldIntentId = MoveToExecutor.Halt(world, self);
                        // ⭐ CE-2593 — and he stays DOWN: the new move's issue asked its own gait's stance (LocomotionMoveTo.Issue), which
                        //   stood him up to a crouch where he was halted. ⛔ Was: halted but crouched, still, in the open — 📐 of-platoon-attack:
                        //   a play re-sending its move every few seconds raised a man down 103 times; Squad 3 Rifleman 1 crouched 7 s in the line's sight
                        StanceRequest.Set(world, self, StanceId.Prone, DropBlendSeconds);
                    }
                    if (lastFire > u.ReactedFireAt) u.ReactedFireAt = (SimInstant)lastFire;
                    // ⭐ CE-13015 — a BOUND's drop: up and on after BoundDown (2–3 s), even under fire (he never arrives if he waits for a lapse)
                    if (u.Bounding != 0)
                    {
                        if (now - u.DownSince >= BoundDown(self, u.DownSince)) Rise(world, self, ref u, ref move, now, threatened);
                        // ⭐ CE-6595 — a bound's drop KEEPS him down its 2–3 s: ⛔ the lapse rule below ("no fire on him ⇒ up") must not stand him up the next tick.
                        //   📐 tut-m1-ground probe: down 6.35 s, side-stepping crouched at 6.67 s — every bound with no round near him lasted one tick
                        return;
                    }
                    bool lapsed = now - lastFire >= LapseSeconds;
                    bool covered = u.CoveredUntil > now;
                    if (lapsed || covered)
                    {
                        // ⭐ CE-2343 (R-2066 C) — he crawled to cover and his move ends just past it, in the enemy's view: he does not
                        //   rise back into it (📌 live, pc-defend-house: crawl to the berm's safe face, up, back to the enemy face, down…)
                        if (u.Crawled != 0 && Exposed(move.Destination, u.SubTarget, u.CoverFacing))
                        {
                            move.Destination = u.SubTarget;
                            Rise(world, self, ref u, ref move, now, threatened: true);   // crouched, low behind it: the move ends where he is
                            return;
                        }
                        u.SubTarget = SideStep(at, move.Destination, self);
                        Sub(world, self, ref u, in move, u.SubTarget, UnderFirePhase.Shifting, now, (float)ShiftSeconds);
                        return;
                    }
                    if (u.Crawled == 0 && CoverNear(world, self, at, CrawlCoverMetres, out var cover, out var facing))
                    {
                        CrawlTo(world, self, ref u, in move, at, cover, facing, now);
                        return;
                    }
                    // ⭐⭐ CE-2363 (AQ102 R2-3) — still under fire, no cover near: he does not lie on one spot. After a seeded 6–12 s down
                    //   he scoots 2–4 m sideways to the shooter (alternating sides) and goes on firing from there; pinned 30 s with no friend
                    //   within 30 m, that move is a crawl to cover out to 30 m instead, when there is one. ⛔ Was: he stayed down for good.
                    if (u.Crawled == 0 && now - u.DownSince >= ScootAfter(self, u.DownSince))
                    {
                        if (now - u.PinnedSince >= AlonePinnedSeconds && !FriendNear(world, self, at, AloneMetres)
                            && CoverNear(world, self, at, FarCoverMetres, out cover, out facing))
                        {
                            CrawlTo(world, self, ref u, in move, at, cover, facing, now);
                            return;
                        }
                        u.SubTarget = Scoot(world, self, at, move.Destination, u.Scoots, u.DownSince);
                        u.Scoots++;
                        Sub(world, self, ref u, in move, u.SubTarget, UnderFirePhase.Scooting, now, ScootSeconds);
                    }
                    return;   // still under fire, nothing near: he stays down (his play keeps firing where it fires on the move)
                }
                case UnderFirePhase.Shifting:
                case UnderFirePhase.Crawling:
                case UnderFirePhase.Scooting:
                {
                    if (lastFire > u.ReactedFireAt) u.ReactedFireAt = (SimInstant)lastFire;
                    bool there = Flat(u.SubTarget - at).Length() < 0.6f || SubEnded(world, self, u.HoldIntentId)
                                 || now - u.SubSince > u.SubSeconds;
                    if (!there) return;
                    if (u.Phase != UnderFirePhase.Shifting)
                    {
                        u.HoldIntentId = MoveToExecutor.Halt(world, self);
                        u.Phase = UnderFirePhase.Down;
                        u.DownSince = (SimInstant)now;
                        return;
                    }
                    Rise(world, self, ref u, ref move, now, threatened);
                    return;
                }
            }
        }

        private static void GoDown(EntityRepository world, Entity self, ref UnderFireMove u, double now)
        {
            StanceRequest.Set(world, self, StanceId.Prone, DropBlendSeconds);
            u.HoldIntentId = MoveToExecutor.Halt(world, self);
            u.Phase = UnderFirePhase.Down;
            u.DownSince = (SimInstant)now;
            u.PinnedSince = (SimInstant)now;
            u.Crawled = 0;
            u.Scoots = 0;
            u.Bounding = 0;   // ⭐ CE-13015 — a reactive drop unless the bound marks it after
        }

        private static void CrawlTo(EntityRepository world, Entity self, ref UnderFireMove u, in MoveToParams move, Vector3 at, Vector3 cover, Vector2 facing, double now)
        {
            u.Crawled = 1;
            u.SubTarget = cover;
            u.CoverFacing = facing;
            // a far cover (CE-2363) takes longer than the near one's 12 s: its distance at the crawl, with room to start
            Sub(world, self, ref u, in move, cover, UnderFirePhase.Crawling, now,
                MathF.Max((float)CrawlSeconds, Flat(cover - at).Length() / CrawlSpeed * 1.5f + 2f));
        }

        private static void Sub(EntityRepository world, Entity self, ref UnderFireMove u, in MoveToParams move, Vector3 to, UnderFirePhase phase, double now,
                                float seconds)
        {
            var sub = move;
            sub.Destination = to;
            sub.ArrivalRadius = 0.5f;
            sub.Speed = RushSpeed;   // the prone cap makes it a crawl
            u.HoldIntentId = MoveToExecutor.WriteIntent(world, self, in sub);
            u.Phase = phase;
            u.SubSince = (SimInstant)now;
            u.SubSeconds = seconds;
        }

        /// <summary>⭐ <c>CE-13015</c> — a bound's time up (s): 3–5 s, the same for the same man on the same rise (seeded by his index and when he rose).</summary>
        public static double BoundUp(Entity self, double upSince)
        {
            var rng = Fdp.Toolkit.Determinism.SimRng.FromSim(self.Index, 0x13015, (float)upSince);
            return BoundUpMinSeconds + rng.NextSingle() * (BoundUpMaxSeconds - BoundUpMinSeconds);
        }

        /// <summary>⭐ <c>CE-13015</c> — a bound's time down (s): 2–3 s, seeded as <see cref="BoundUp"/>.</summary>
        public static double BoundDown(Entity self, double downSince)
        {
            var rng = Fdp.Toolkit.Determinism.SimRng.FromSim(self.Index, 0x13016, (float)downSince);
            return BoundDownMinSeconds + rng.NextSingle() * (BoundDownMaxSeconds - BoundDownMinSeconds);
        }

        /// <summary>⭐ <c>CE-13015</c> — exposure answers: 0 not known · 1 hidden from every known threat · 2 seen by one · 3 no known threat.</summary>
        public const byte ExposureUnknown = 0, ExposureHidden = 1, ExposureSeen = 2, ExposureNoThreat = 3;

        /// <summary>⭐ <c>CE-6595</c> — the bound's test at the end of a move: threatened, up at least a bound (<see cref="BoundUp"/>, timed from <c>UpSince</c> — it spans
        /// moves), on his feet, carrying nobody, outdoors, EXPOSED by his own knowledge (<see cref="Exposed(EntityRepository, Entity, in UnderFireMove, Vector3)"/>), and not arriving into cover — a dug fighting position
        /// (<c>FightingPositionOccupant</c>) or cover at hand (<c>StressModel.InCover</c>): a man who reaches his trench bay or his wall is not put on his face.</summary>
        public static bool BoundsOnArrival(EntityRepository world, Entity self, in UnderFireMove u, double now)
        {
            if (u.Phase != UnderFirePhase.Moving || u.CoverCrawl != 0 || !world.HasComponent<SimTransform>(self)) return false;
            if (now - u.UpSince < BoundUp(self, u.UpSince) || !StanceRequest.CanCarry(world, self) || CarryLoad.Factor(world, self) < 1f) return false;
            if (!TacticalGait.Threatened(world, self)) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>() && world.HasComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(self)) return false;
            if (Fdp.Toolkit.Combat.GrenadeRules.Indoors(world, at, out _) || StressModel.InCover(world, self, at)) return false;
            return Exposed(world, self, in u, at);
        }

        /// <summary>⭐ <c>CE-2614</c> — fire that reached him this recently (a near miss or a hit, s) proves someone sees him: he counts as SEEN out of cover, whatever
        /// the knowledge ask answered. The bound's own window (<see cref="BoundUpMaxSeconds"/>).</summary>
        public const double FiredOnSeenSeconds = BoundUpMaxSeconds;

        /// <summary>⭐ <c>CE-13015</c> (D-16) — is his spot EXPOSED by his own knowledge? Seen by a known threat (the EQS exposure on his spot) ⇒ yes; hidden
        /// from every known one ⇒ no; no known threat (only heard, a near miss) ⇒ open ground: no cover at hand. Not yet answered ⇒ no (no bound on a guess).
        /// ⭐⭐ <c>CE-2614</c> (user, `2026-12-28`: <i>"yes man who has been fired on recently counts as seen, so he moves in short rushes"</i>) — and FIRED ON within
        /// <see cref="FiredOnSeenSeconds"/>, out of cover ⇒ seen, even when every enemy he remembers is hidden from him or none is answered yet: being shot at proves
        /// someone sees him. 📌 <c>village-street-mg-flank</c>: the clearing stack walked 6 s+ to the gun house upright in the gunner's sight, the ask answering hidden.</summary>
        public static bool Exposed(EntityRepository world, Entity self, in UnderFireMove u, Vector3 at)
        {
            if (u.Exposure == ExposureSeen) return true;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;   // the reflex's own clock (Step's now)
            if (now - LastFire(world, self) <= FiredOnSeenSeconds && !StressModel.InCover(world, self, at)) return true;   // ⭐ CE-2614
            return u.Exposure == ExposureNoThreat && !StressModel.InCover(world, self, at);
        }

        /// <summary>⭐ <c>CE-13049</c> — how near a trench bay (m) a man stands ON the boards: bays lie every 2.5 m along them, so a man on the boards is within half that.</summary>
        public const float OnBoardsMetres = 1.6f;
        /// <summary>⭐ <c>CE-13049</c> — how near a bay's floor height (m) his feet are, to be ON the boards and not on the ground beside the trench.</summary>
        public const float OnBoardsHeightMetres = 0.6f;

        /// <summary>
        /// ⭐ <c>CE-13049</c> — he stands ON A TRENCH'S BOARDS (or a foxhole's floor): a fighting-position cover point (a bay, <see cref="CoverKind.FightingPosition"/>) within
        /// <see cref="OnBoardsMetres"/> at his feet's height. From the cover database the reflex already reads (the cover-near asks) — never the terrain
        /// (R-4405). No allocation.
        /// </summary>
        public static bool OnTrenchBoards(EntityRepository world, Vector3 at)
        {
            if (!world.HasSingletonManaged<ICoverProvider>()) return false;
            var provider = world.GetSingletonManaged<ICoverProvider>();
            if (provider == null) return false;
            Span<CoverPoint> points = stackalloc CoverPoint[16];
            // ⭐ the bays' own kind: a radius query returns ONE kind (Stage 7a), the plain one only Cover — 📐 asked plainly, it never saw a bay
            int n = provider.GetCoverPointsInRadius(new Vector2(at.X, at.Y), OnBoardsMetres, points, CoverKind.FightingPosition);
            for (int i = 0; i < n; i++)
                if (points[i].Kind == CoverKind.FightingPosition && MathF.Abs(points[i].PositionZ - at.Z) <= OnBoardsHeightMetres) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-13015</c> — the child sensor site of a moving man's exposure ask (<see cref="Fdp.Toolkit.Spatial.Eqs.MoverExposure"/>).</summary>
        public const int ExposureSite = 0x13015001;

        /// <summary>⭐ <c>CE-13015</c> — keeps a threatened, moving man's exposure answer fresh: reads an answered ask (once — the sensor goes), and asks again
        /// every <see cref="ExposureAskSeconds"/> while he is on a threatened move; a man not moving under threat keeps no sensor. Serial (the system's body).</summary>
        public static unsafe void AskExposure(EntityRepository world, Entity self, double now)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Spatial.Eqs.EqsSensor>()) return;
            var u = world.GetComponentRO<UnderFireMove>(self);   // a copy: the ask below may create an entity
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(world, self, ExposureSite);
            bool alive = !child.IsNull && world.IsAlive(child);
            if (alive && world.HasComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child))
            {
                ref readonly var buf = ref world.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child);
                if (!buf.IsReady || buf.LastUpdateTick == u.ExposureTick) return;   // pending, or already read (its drop is under way)
                byte answer = ExposureNoThreat;
                if (buf.Count > 0)
                {
                    var r = buf.GetSpanRO()[0];
                    if ((r.FlagsMeaningful & (1 << 5)) != 0) answer = (r.Flags & (1 << 5)) != 0 ? ExposureSeen : ExposureHidden;
                }
                ref var w = ref world.GetComponentRW<UnderFireMove>(self);
                w.Exposure = answer;
                w.ExposureTick = buf.LastUpdateTick;
                Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Destroy(world, child);
                return;
            }
            if (alive) return;
            bool moving = u.ActionInstanceId != 0 && u.Phase == UnderFirePhase.Moving && u.Threatened != 0;
            if (!moving || now - u.ExposureAskedAt < ExposureAskSeconds) return;
            var config = new Fdp.Toolkit.Spatial.Eqs.EqsSensor
            {
                BlueprintId = Fdp.Toolkit.Spatial.Eqs.MoverExposure.BlueprintId, Epoch = 1, SearchRadius = 1f,
                PublishPolicy = (byte)Fdp.Toolkit.Spatial.Eqs.EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
            };
            Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Ensure(world, self, ExposureSite, in config);
            world.GetComponentRW<UnderFireMove>(self).ExposureAskedAt = (SimInstant)now;
        }

        /// <summary>⭐ <c>CE-2363</c> — how long (s) a man pinned in the open lies before his next scoot: 6–12 s, the same for the same man
        /// on the same drop (seeded by his index and the time he lay down).</summary>
        public static double ScootAfter(Entity self, double downSince)
        {
            var rng = Fdp.Toolkit.Determinism.SimRng.FromSim(self.Index, 0x2363, (float)downSince);
            return ScootAfterMinSeconds + rng.NextSingle() * (ScootAfterMaxSeconds - ScootAfterMinSeconds);
        }

        /// <summary>⭐ <c>CE-2363</c> — where a scoot goes: 2–4 m (seeded) square to the line to his nearest remembered threat (to his line
        /// of advance when he knows none), on alternating sides — the first side his own (<see cref="SideStep"/>'s), then the other.</summary>
        public static Vector3 Scoot(EntityRepository world, Entity self, Vector3 at, Vector3 destination, byte scoots, double downSince)
        {
            var toward = NearestThreat(world, self, at, out var threat) ? Flat(threat - at) : Flat(destination - at);
            toward = toward.LengthSquared() > 1e-4f ? Vector3.Normalize(toward) : Vector3.UnitX;
            float side = (((self.Index + scoots) & 1) == 0) ? 1f : -1f;
            var rng = Fdp.Toolkit.Determinism.SimRng.FromSim(self.Index, 0x2364, (float)downSince);
            float metres = ScootMinMetres + rng.NextSingle() * (ScootMaxMetres - ScootMinMetres);
            return at + new Vector3(-toward.Y, toward.X, 0f) * (side * metres);
        }

        /// <summary>⭐ <c>CE-2363</c> — a living man of his force within <paramref name="radius"/> (not himself).</summary>
        /// <remarks>⭐ CE-2410 — answered from the per-frame <see cref="Fdp.Toolkit.Spatial.FrameEntityGrid"/> of the men (CE-2411 shared it):
        /// it scanned every entity per call, and StressModel / the callouts ask for every man every frame — 📐 9 % of the CGF node's thread
        /// on the CE-2408 stress world. Each candidate is re-read live (force, state, position); ⚠ a man who MOVED later in the same frame is
        /// found within <see cref="MovedSlackMetres"/> of where the frame placed him.</remarks>
        public static bool FriendNear(EntityRepository world, Entity self, Vector3 at, float radius)
        {
            if (!world.IsComponentTypeRegistered<EntityInfo>() || !world.HasComponent<EntityInfo>(self)) return false;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            var force = world.GetComponentRO<EntityInfo>(self).ForceId;
            float r2 = radius * radius;
            var men = Men.Of(world);
            // ⭐ M-5 (CE-4484) — the lock covers only the frame's build; the walk writes nothing to the grid (AnyCandidate), so the stress
            //   phase's men ask it in parallel. 📐 Measured (Windows, real cores): they queued on this lock around the whole walk.
            lock (men)
            {
                men.Query ??= world.Query().With<EntityInfo>().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build();
                men.Grid.EnsureFresh(world, men.Query, Men.Member);
            }
            var friend = new FriendTest { World = world, Self = self, Force = force, At = at, R2 = r2 };
            return men.Grid.AnyCandidate(new Vector2(at.X, at.Y), radius + MovedSlackMetres, ref friend);
        }

        /// <summary>⭐ <c>CE-16032</c> — does any man near <paramref name="at"/> pass <paramref name="test"/>: the same per-frame grid of the men as <see cref="FriendNear"/> (any side; the test re-reads him live).</summary>
        internal static bool AnyMan<T>(EntityRepository world, Vector2 at, float radius, ref T test) where T : struct, Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            if (!world.IsComponentTypeRegistered<EntityInfo>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            var men = Men.Of(world);
            lock (men)
            {
                men.Query ??= world.Query().With<EntityInfo>().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build();
                men.Grid.EnsureFresh(world, men.Query, Men.Member);
            }
            return men.Grid.AnyCandidate(at, radius + MovedSlackMetres, ref test);
        }

        /// <summary>The exact rule, applied LIVE to each candidate the grid gives (a friend, alive, not down, within the radius).</summary>
        private struct FriendTest : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Self; public ForceId Force; public Vector3 At; public float R2;
            public bool Stationary;   // ⭐ CE-2538 — only a friend who is NOT moving counts (he can cover)
            public bool Test(Entity e)
            {
                if (e.Equals(Self) || !World.IsAlive(e) || World.GetComponentRO<EntityInfo>(e).ForceId != Force) return false;
                if (Fdp.Toolkit.Combat.Injury.StateOf(World, e) >= Fdp.Toolkit.Combat.InjuryState.Incapacitated) return false;
                if (Stationary && !StandsToCover(World, e)) return false;
                return Flat(World.GetComponentRO<SimTransform>(e).Position - At).LengthSquared() < R2;
            }
        }

        /// <summary>⭐ <c>CE-2538</c> — a man who can cover a rush: his brain is here (a <see cref="LocomotionChannel"/>), he runs no move, and he sees an enemy. ⚠ A man whose
        /// channel this node cannot see does NOT count — when unsure, the rusher fires rather than holds.</summary>
        private static unsafe bool StandsToCover(EntityRepository world, Entity e)
        {
            if (!world.HasComponent<LocomotionChannel>(e)) return false;
            ref readonly var ch = ref world.GetComponentRO<LocomotionChannel>(e);
            if (ch.ActiveAction == NavigationConstants.ActionIdMoveTo && ch.Status == NodeStatus.Running) return false;
            // ⭐ … and he SEES an enemy: a man who cannot see the threat covers nobody (📐 bounding-overwatch: the overwatch stood, blind to the
            //   enemy the bounders met, and nobody fired for 15 s)
            if (!world.HasComponent<ActiveSensorTracks>(e)) return false;
            ref readonly var tr = ref world.GetComponentRO<ActiveSensorTracks>(e);
            for (int i = 0; i < tr.Count; i++) if (tr.Modalities[i] == (byte)SensorModality.Visual) return true;
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-2538</c> (R-2156, rebuilt `2026-12-12` — user: "rebuild it with 'covered = a stationary friend nearby'") — a living friend in the fight
        /// within <paramref name="radius"/> who is NOT moving: someone who covers his rush. ⛔ Was: any friend near, moving or not, so a squad in contact on
        /// the move held its fire entirely (📐 bounding-overwatch, ua-fire-distribution, uf-squad-under-fire). Serial (<see cref="UnderFireMoveSystem"/>
        /// steps men one by one), so reading the friend's channel is safe.
        /// </summary>
        public static bool FriendCovering(EntityRepository world, Entity self, Vector3 at, float radius)
        {
            if (!world.IsComponentTypeRegistered<EntityInfo>() || !world.HasComponent<EntityInfo>(self)) return false;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !world.IsComponentTypeRegistered<LocomotionChannel>()) return false;
            var men = Men.Of(world);
            lock (men)
            {
                men.Query ??= world.Query().With<EntityInfo>().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build();
                men.Grid.EnsureFresh(world, men.Query, Men.Member);
            }
            var friend = new FriendTest { World = world, Self = self, Force = world.GetComponentRO<EntityInfo>(self).ForceId, At = at, R2 = radius * radius, Stationary = true };
            return men.Grid.AnyCandidate(new Vector2(at.X, at.Y), radius + MovedSlackMetres, ref friend);
        }

        /// <summary>⭐ CE-2411 — how far a man may have moved within the frame and still be found where the frame's grid placed him.</summary>
        public const float MovedSlackMetres = 4f;

        private sealed class Men
        {
            private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EntityRepository, Men> s_of = new();
            public static Men Of(EntityRepository world) => s_of.GetValue(world, static _ => new Men());
            public readonly Fdp.Toolkit.Spatial.FrameEntityGrid Grid = new();
            public EntityQuery? Query;
            public static readonly Func<EntityRepository, Entity, bool> Member =
                static (w, e) => w.HasComponent<EntityInfo>(e) && w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e);
        }

        private static void Rise(EntityRepository world, Entity self, ref UnderFireMove u, ref MoveToParams move, double now, bool threatened)
        {
            var gait = (MoveGait)u.Gait;
            StanceRequest.Set(world, self, gait == MoveGait.Crouched || threatened ? StanceId.Crouched : StanceId.Standing, DropBlendSeconds);
            u.Threatened = threatened ? (byte)1 : (byte)0;
            u.HoldIntentId = 0;
            u.Phase = UnderFirePhase.Moving;
            u.UpSince = (SimInstant)now;
            u.Bounding = 0;
            u.CoveredUntil = (SimInstant)0;
            Repace(world, self, ref move, MathF.Max(Pace(u.AskedSpeed, threatened), RushSpeed));   // up and away: a rush
        }

        /// <summary>The move's own intent again, at <paramref name="speed"/> (a new intent id — the muscle re-plans once).</summary>
        private static unsafe void Repace(EntityRepository world, Entity self, ref MoveToParams move, float speed)
        {
            move.Speed = speed;
            ref var ch = ref world.GetComponentRW<LocomotionChannel>(self);
            fixed (byte* dst = ch.Params) *(MoveToParams*)dst = move;   // the move's params say what it now does; its instance is unchanged
            MoveToExecutor.WriteIntent(world, self, in move);
        }

        /// <summary>A side step of <see cref="ShiftMetres"/> across his line of advance (the side fixed per man).</summary>
        public static Vector3 SideStep(Vector3 at, Vector3 destination, Entity self)
        {
            var d = Flat(destination - at);
            d = d.LengthSquared() > 1e-4f ? Vector3.Normalize(d) : Vector3.UnitX;
            var side = new Vector3(-d.Y, d.X, 0f) * ((self.Index & 1) == 0 ? ShiftMetres : -ShiftMetres);
            return at + side;
        }

        /// <summary>The nearest cover point within <see cref="CrawlCoverMetres"/> that faces his nearest remembered threat (any, when he
        /// knows none), not where he lies.</summary>
        public static bool CoverNear(EntityRepository world, Entity self, Vector3 at, out Vector3 cover) => CoverNear(world, self, at, CrawlCoverMetres, out cover, out _);

        /// <summary><see cref="CoverNear(EntityRepository, Entity, Vector3, out Vector3)"/>, with the way the point's cover faces
        /// (<see cref="CoverPoint.DirectionX"/>: toward the obstacle).</summary>
        public static bool CoverNear(EntityRepository world, Entity self, Vector3 at, float radius, out Vector3 cover, out Vector2 facing)
            => CoverNear(world, self, at, radius, 1f, out cover, out facing);

        [ThreadStatic] private static System.Collections.Generic.List<CoverPoint>? _frameCover;   // ⭐ CE-3627 — per thread, reused

        /// <summary>⭐ <c>CE-2270</c> — the same, counting points from <paramref name="minMetres"/> out (0: the cover he is already at, the
        /// stress's "in cover"; 1: somewhere to go).</summary>
        public static bool CoverNear(EntityRepository world, Entity self, Vector3 at, float radius, float minMetres, out Vector3 cover, out Vector2 facing)
            => CoverNear(world, self, at, radius, minMetres, out cover, out facing, out _);

        /// <summary>⭐ <c>CE-3934</c> — the same, with the found point's <see cref="CoverPoint.StanceHeight"/> (the tallest stance it covers: 0 prone, 1 crouched,
        /// 2 standing) — what a man keeping the spot he stands on is covered AT (<c>PeekAndFireNodes.KeepsHisCover</c>).</summary>
        public static bool CoverNear(EntityRepository world, Entity self, Vector3 at, float radius, float minMetres, out Vector3 cover, out Vector2 facing,
                                     out byte stanceHeight)
        {
            cover = default;
            facing = default;
            stanceHeight = 0;
            if (!world.HasSingletonManaged<ICoverProvider>()) return false;
            var provider = world.GetSingletonManaged<ICoverProvider>();
            if (provider == null) return false;
            Span<CoverPoint> points = stackalloc CoverPoint[radius > CrawlCoverMetres ? 64 : 16];
            int n = provider.GetCoverPointsInRadius(new Vector2(at.X, at.Y), radius, points);
            // ⭐ CE-3627 — and the moving buildings' points (his own deck's; a standing other's only if nothing else is near)
            var framed = _frameCover ??= new System.Collections.Generic.List<CoverPoint>();
            framed.Clear();
            int own = FrameCover.Append(world, self, new Vector2(at.X, at.Y), radius, CoverKind.Cover, framed);
            bool threatKnown = NearestThreat(world, self, at, out var threat);
            float best = float.MaxValue;
            bool lastResort = true;
            for (int k = 0; k < n + framed.Count; k++)
            {
                var point = k < n ? points[k] : framed[k - n];
                bool resort = point.FrameId != 0 && point.FrameId != own;
                var p = new Vector3(point.PositionX, point.PositionY, point.PositionZ);
                var off = Flat(p - at);
                float d = off.Length();
                if (d < minMetres || (resort && !lastResort) || (resort == lastResort && d >= best)) continue;
                if (threatKnown)
                {
                    var toThreat = Flat(threat - p);
                    if (toThreat.X * point.DirectionX + toThreat.Y * point.DirectionY <= 0f) continue;   // it covers the other way
                }
                best = d;
                lastResort = resort;
                cover = p;
                facing = new Vector2(point.DirectionX, point.DirectionY);
                stanceHeight = point.StanceHeight;
            }
            return best < float.MaxValue;
        }

        /// <summary>⭐ <c>CE-2343</c> (R-2066 C) — <paramref name="destination"/> lies past the cover at <paramref name="cover"/> on the side it
        /// faces (the enemy's), and near it: rising back to it would walk him out of his cover into the fire.</summary>
        public static bool Exposed(Vector3 destination, Vector3 cover, Vector2 facing)
        {
            if (facing.LengthSquared() < 1e-4f) return false;
            var off = Flat(destination - cover);
            return off.Length() <= StayNearMetres && off.X * facing.X + off.Y * facing.Y > PastCoverMetres;
        }

        /// <summary>⭐ <c>CE-2538</c> — closing on the enemy (the assault through): the nearest remembered threat within this (m)…</summary>
        public const float AssaultMetres = 40f;
        /// <summary>… and the way he runs within this of it (degrees).</summary>
        public const float AssaultConeDegrees = 45f;

        /// <summary>⭐ <c>CE-2538</c> — close quarters: an enemy this near (m), in ANY direction, is fought on the move — the rush rule is for running
        /// between covers under fire from a distance, not for clearing a building. 📐 bc-house-clear: the clearing team held its fire moving between
        /// rooms with the insurgents a few metres to the side, and they lived (passes with the rule off).</summary>
        public const float CloseQuartersMetres = 15f;

        /// <summary>⭐ <c>CE-2538</c> (R-2156) — he runs AT the enemy, close (the assault fires on the move), or the enemy is in close quarters.</summary>
        public static bool Closing(EntityRepository world, Entity self, Vector3 at, Vector3 destination)
        {
            if (!NearestThreat(world, self, at, out var threat)) return false;
            var toThreat = Flat(threat - at); var way = Flat(destination - at);
            float d = toThreat.Length();
            if (d <= CloseQuartersMetres) return true;
            if (d > AssaultMetres || d < 1e-3f || way.LengthSquared() < 1e-6f) return false;
            return Vector3.Dot(toThreat / d, Vector3.Normalize(way)) >= MathF.Cos(AssaultConeDegrees * MathF.PI / 180f);
        }

        internal static unsafe bool NearestThreat(EntityRepository world, Entity self, Vector3 at, out Vector3 threat)
        {
            threat = default;
            if (!world.HasComponent<TargetMemory>(self)) return false;
            ref readonly var mem = ref world.GetComponentRO<TargetMemory>(self);
            float best = float.MaxValue;
            for (int i = 0; i < mem.Count; i++)
            {
                var p = new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]);
                float d = Flat(p - at).LengthSquared();
                if (d < best) { best = d; threat = p; }
            }
            return best < float.MaxValue;
        }

        private static bool SubEnded(EntityRepository world, Entity self, uint hold)
        {
            if (hold == 0 || !world.IsComponentTypeRegistered<NavigationStatus>() || !world.HasComponent<NavigationStatus>(self)) return false;
            ref readonly var s = ref world.GetComponentRO<NavigationStatus>(self);
            return s.IntentId == hold && s.Result != NavigationResult.InProgress && s.Result != NavigationResult.PathFound;
        }

        private static Vector3 Flat(Vector3 v) => new(v.X, v.Y, 0f);
    }

    /// <summary>
    /// ⭐ <c>CE-2319</c> / <c>CE-2320</c> (AQ96 §2c) — runs <see cref="UnderFire.Step"/> for every stamped move, on the brain host, AFTER the
    /// action dispatchers (so a move issued this frame already has its intent when the reflex halts it). Gated on the brain's authority.
    /// ⚠ The attributes are for the hosts that register the pack's systems one by one through the scheduler (the editor): without a phase
    /// the topology refuses to build, and the scheduler's sort, not the list order, decides the order there.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [UpdateAfter(typeof(Fdp.Toolkit.Behavior.Systems.LocomotionDispatcherSystem))]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class UnderFireMoveSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _movers;

        public UnderFireMoveSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<UnderFireMove>()) return;
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            _movers ??= repo.Query().With<UnderFireMove>().Build();
            foreach (var e in _movers)
            {
                if (_gateOnAuthority && !(repo.HasComponent<BehaviorState>(e) && repo.HasAuthority<BehaviorState>(e))) continue;
                UnderFire.Step(repo, e, now);
            }
        }
    }
}
