using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §10.3 the rules, §13.4 the judge, MD-1) — THE REACTION JUDGE of a remotely piloted drone: a STEP of its own
    /// pilot's tick (no serial system, no cross-entity read — every rule reads the drone itself and the command it RECEIVED), writing its <see cref="MalfunctionReactions"/>.
    /// <list type="table">
    /// <item><c>drone.link-loss</c> — the clock starts when the link is BACK (the row ends); reacted = a NEW command arrives (the pilot's acted-on Seq moves). ≤ 15 s.</item>
    /// <item><c>drone.gps-loss</c> — reacted = LAND commanded (phase Land) or touchdown. ≤ 60 s.</item>
    /// <item><c>drone.fast-drain</c> — reacted = RTH or LAND commanded (phase ReturnHome / Land), or touchdown. ≤ 20 s.</item>
    /// <item><c>drone.motor-failure</c> — reacted = touchdown. ≤ 10 s. (⏳ the authored no-land zone of §10.3 does not exist — searched, none: every touchdown counts.)</item>
    /// <item><c>drone.wind-gust</c> — the clock starts when the gust ENDS; reacted = back within <see cref="GustBackM"/> of where the gust found it. ≤ 5 s.</item>
    /// </list>
    /// The row's own <c>WithinSeconds</c> (the type's / the scenario's) overrides the default standard. ⭐ A row the instructor ended (<c>Repaired</c>) before a reaction is MISSED; a
    /// run that ends first leaves it PENDING (the measure counts it as not met). Writes only when a verdict or a clock changes — a steady tick touches nothing RW; 0 B.
    /// </summary>
    public static class DroneReactions
    {
        /// <summary>The default standards (s) — §10.3.</summary>
        public const float LinkLossWithin = 15f, GpsLossWithin = 60f, FastDrainWithin = 20f, MotorFailureWithin = 10f, WindGustWithin = 5f;

        /// <summary>A gust's reaction: back within this (m, horizontal) of where it found the drone.</summary>
        public const float GustBackM = 5f;

        /// <summary>The default standard of a drone kind, or 0 (not a drone kind: not judged here).</summary>
        public static float DefaultWithin(int kind)
            => kind == DroneMalfunctions.LinkLoss ? LinkLossWithin : kind == DroneMalfunctions.GpsLoss ? GpsLossWithin : kind == DroneMalfunctions.FastDrain ? FastDrainWithin
             : kind == DroneMalfunctions.MotorFailure ? MotorFailureWithin : kind == DroneMalfunctions.WindGust ? WindGustWithin : 0f;

        /// <summary>
        /// One judging step for <paramref name="self"/>: its phase now, the station command it last acted on, where it is, whether it has touched down, sim time now.
        /// A no-op for an entity without both components.
        /// </summary>
        public static void Judge(EntityRepository w, Entity self, PilotPhase phase, uint ackSeq, Vector3 at, bool touchedDown, double now)
        {
            if (!w.IsComponentTypeRegistered<MalfunctionReactions>() || !w.HasComponent<MalfunctionReactions>(self)
                || !w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(self);
            if (m.Count == 0) return;
            ref readonly var ro = ref w.GetComponentRO<MalfunctionReactions>(self);
            // ① is there anything to do? (a steady tick writes nothing)
            bool work = false;
            for (int i = 0; i < Malfunctions.Capacity && !work; i++)
            {
                var r = m.Rows[i];
                if (r.Kind == 0 || DefaultWithin(r.Kind) == 0f) continue;
                int at_ = ro.IndexOf(r.RowId);
                if (at_ < 0) { work = r.IsLive || r.EndedAt >= now - 1e-6; continue; }   // a new row (or one that started and ended this very tick)
                var x = ro.Rows[at_];
                work = x.Met == (byte)ReactionVerdict.Pending && Decides(in r, in x, phase, ackSeq, at, touchedDown, now, out _, out _);
            }
            if (!work) return;
            // ② judge, on the RW copy
            ref var rx = ref w.GetComponentRW<MalfunctionReactions>(self);
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.Kind == 0) continue;
                float within = DefaultWithin(r.Kind);
                if (within == 0f) continue;
                int slot = rx.IndexOf(r.RowId);
                if (slot < 0)
                {
                    if (!r.IsLive && r.EndedAt < now - 1e-6) continue;   // ended before we ever saw it: nothing to judge
                    slot = Claim(ref rx);
                    rx.Rows[slot] = new MalfunctionReaction
                    {
                        RowId = r.RowId, Within = r.WithinSeconds > 0f ? r.WithinSeconds : within, AnchorSeq = ackSeq, AnchorX = at.X, AnchorY = at.Y,
                        Since = StartsAtTheEnd(r.Kind) ? 0d : r.StartedAt,
                    };
                }
                ref var x = ref rx.Rows[slot];
                if (x.Met != (byte)ReactionVerdict.Pending) continue;
                if (Decides(in r, in x, phase, ackSeq, at, touchedDown, now, out var verdict, out double since))
                {
                    x.Since = since;
                    if (verdict != ReactionVerdict.Pending)
                    {
                        x.Met = (byte)verdict;
                        if (Reacted(in r, in x, phase, ackSeq, at, touchedDown)) { x.ReactedAt = now; x.Seconds = (float)Math.Max(0d, now - since); }   // met, or LATE (the card says how late)
                    }
                }
            }
        }

        /// <summary>Whether the trainee has reacted now (the rule's event), whatever the clock says.</summary>
        private static bool Reacted(in MalfunctionRow r, in MalfunctionReaction x, PilotPhase phase, uint ackSeq, Vector3 at, bool touchedDown)
        {
            if (!r.IsLive && r.EndedBy == MalfunctionExit.Repaired && x.ReactedAt == 0d && !StartsAtTheEnd(r.Kind)) return false;
            if (r.Kind == DroneMalfunctions.LinkLoss) return !r.IsLive && ackSeq != x.AnchorSeq;
            if (r.Kind == DroneMalfunctions.WindGust) return !r.IsLive && new Vector2(at.X - x.AnchorX, at.Y - x.AnchorY).Length() <= GustBackM;
            if (r.Kind == DroneMalfunctions.GpsLoss) return phase == PilotPhase.Land || touchedDown;
            if (r.Kind == DroneMalfunctions.FastDrain) return phase is PilotPhase.ReturnHome or PilotPhase.Land || touchedDown;
            return touchedDown;
        }

        /// <summary>The kinds whose clock starts when the fault ENDS (the trainee can act only then).</summary>
        private static bool StartsAtTheEnd(int kind) => kind == DroneMalfunctions.LinkLoss || kind == DroneMalfunctions.WindGust;

        /// <summary>Whether this tick changes the reaction <paramref name="x"/> to row <paramref name="r"/> (a verdict, or the clock starting); the new verdict and clock start.</summary>
        private static bool Decides(in MalfunctionRow r, in MalfunctionReaction x, PilotPhase phase, uint ackSeq, Vector3 at, bool touchedDown, double now,
                                    out ReactionVerdict verdict, out double since)
        {
            verdict = ReactionVerdict.Pending;
            since = x.Since;
            bool ended = !r.IsLive && r.State != MalfunctionState.None;
            if (ended && r.EndedBy == MalfunctionExit.Repaired && x.ReactedAt == 0d) { verdict = ReactionVerdict.Missed; return true; }   // the instructor ended it first
            if (StartsAtTheEnd(r.Kind))
            {
                if (!ended) return false;                         // the fault still on: the trainee cannot react yet
                if (since == 0d) { since = r.EndedAt; }           // the clock starts at its end
                bool reacted = r.Kind == DroneMalfunctions.LinkLoss
                    ? ackSeq != x.AnchorSeq
                    : new Vector2(at.X - x.AnchorX, at.Y - x.AnchorY).Length() <= GustBackM;
                verdict = reacted ? (now - since <= x.Within + 1e-6 ? ReactionVerdict.Met : ReactionVerdict.Missed)
                        : now - since > x.Within ? ReactionVerdict.Missed : ReactionVerdict.Pending;
                return verdict != ReactionVerdict.Pending || since != x.Since;
            }
            bool done = r.Kind == DroneMalfunctions.GpsLoss ? phase == PilotPhase.Land || touchedDown
                      : r.Kind == DroneMalfunctions.FastDrain ? phase is PilotPhase.ReturnHome or PilotPhase.Land || touchedDown
                      : touchedDown;   // motor failure
            verdict = done ? (now - since <= x.Within + 1e-6 ? ReactionVerdict.Met : ReactionVerdict.Missed)
                    : now - since > x.Within ? ReactionVerdict.Missed : ReactionVerdict.Pending;
            return verdict != ReactionVerdict.Pending;
        }

        /// <summary>A free slot, else the oldest DECIDED one (a pending reaction is never evicted while a decided one is there), else slot 0.</summary>
        private static int Claim(ref MalfunctionReactions rx)
        {
            int oldest = -1;
            double t = double.MaxValue;
            for (int i = 0; i < MalfunctionReactions.Capacity; i++)
            {
                var x = rx.Rows[i];
                if (x.RowId == 0) return i;
                if (x.Met != (byte)ReactionVerdict.Pending && x.Since < t) { t = x.Since; oldest = i; }
            }
            return oldest >= 0 ? oldest : 0;
        }
    }
}
