using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ CH-1 (CE-4800; docs/designs/training/DESIGN_Marksmanship_Training.md §18 CH1-1) — THE ONE READER of the shot records for every marksmanship MEASURE (T-35, T-77): it walks the <see cref="AimedShot"/> entities and keeps those of the SUBJECT's men
    /// (<c>ObjectiveCensus.MenOf</c>: <c>Man</c> ∈ his men) fired at or after <c>since</c> (the measure's run start), optionally on ONE face and the LAST N only, oldest first. A measure never reads an event a second time — the measures, the indicators, the debrief and the gizmo
    /// all read these same records.
    /// <para>⭐ The records are written only by the SERIAL <see cref="Systems.AimedShotSystem"/> (PostSimulation), never in the brain phase ⇒ a declared STABLE read (<c>BrainReads</c>). ⭐ 0 B per steady tick: the query and the buffers are per THREAD (the brains tick in parallel, N-11), grown never shrunk.
    /// ⚠ The returned span is the thread's own scratch: valid until the next <see cref="Collect"/> on this thread.</para>
    /// </summary>
    public static class MarksmanshipEvidence
    {
        /// <summary>The newest records a measure ever reads (a bound on the O(n²) extreme spread; a string is 5–30 rounds).</summary>
        public const int MaxShots = 256;

        /// <summary>One record's numbers, copied (the record itself may be gone next tick).</summary>
        public struct Shot
        {
            public double FiredAt; public Entity Target; public int TargetNet; public byte Outcome;
            /// <summary>⭐ FC-7 (CE-4824) — the weapon that fired it (or, on a copy that did not resolve, its network id): a burst is one weapon's.</summary>
            public Entity Shooter; public int ShooterNet;
            public short FaceX, FaceY, Zone, Score; public float ReactionTime; public Vector3 Start;
            /// <summary>⭐ P-6 (CE-4813) — the device's steadiness at the shot (mil), the man's stance (<c>StanceId</c> as a byte) and whether the record is still open (its trace not yet closed).</summary>
            public float Steadiness; public byte Stance, Open;
            /// <summary>The round STRUCK the face's scoring extent (a hit that is on the face: in a zone or between them).</summary>
            public readonly bool OnFace => Outcome == AimedShotOutcome.Hit && Zone >= -1;
        }

        [ThreadStatic] private static Shot[]? t_shots;
        [ThreadStatic] private static List<Entity>? t_men;
        [ThreadStatic] private static EntityRepository? t_world;
        [ThreadStatic] private static EntityQuery? t_query;

        /// <summary>The subject's men's records (⭐ CH-2: only at the faces of the <paramref name="measure"/>'s own episode when it carries an <c>EpisodeTag</c>) since <paramref name="since"/>; <paramref name="face"/> non-null ⇒ that face only; <paramref name="lastN"/> &gt; 0 ⇒ only the newest N. Oldest first.</summary>
        public static ReadOnlySpan<Shot> Collect(EntityRepository world, Entity subject, double since, int lastN, Entity face, Entity measure = default, int stance = -1)
        {
            var shots = t_shots ??= new Shot[64];
            int n = 0;
            if (subject.IsNull || !world.IsComponentTypeRegistered<AimedShot>()) return ReadOnlySpan<Shot>.Empty;
            var men = t_men ??= new List<Entity>();
            men.Clear();
            ObjectiveCensus.MenOf(world, subject, men);
            if (men.Count == 0) return ReadOnlySpan<Shot>.Empty;
            if (!ReferenceEquals(world, t_world) || t_query is null) { t_world = world; t_query = world.Query().With<AimedShot>().Build(); }
            // ⭐ CH-2 (CE-4803 CH2-4a) — a measure that sits in an EPISODE reads only the shots at that episode's own faces (two lanes of one course never count each other's rounds); no tag ⇒ no filter
            bool tagged = !measure.IsNull && world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(measure);
            EpisodeId episode = tagged ? world.GetComponentRO<EpisodeTag>(measure).EpisodeId : default;
            foreach (var e in t_query)
            {
                ref readonly var r = ref world.GetComponentRO<AimedShot>(e);
                if ((double)r.FiredAt < since || !(men.Contains(r.Man) || (r.ManNet != 0 && HasNet(world, men, r.ManNet)))) continue;   // ⭐ §25 BR-4: a copy whose man did not resolve names him by network id
                if (!face.IsNull && r.Target != face) continue;
                if (stance >= 0 && r.Stance != stance) continue;   // ⭐ P-6 (CE-4813) — only the shots taken in this stance
                if (tagged && !r.Episode.Equals(episode)) continue;   // ⭐ §25 BR-7 — the RECORD's own run (stamped while it was open), not its live target: a course stop removes the target and the record must still count
                if (n == shots.Length) { Array.Resize(ref shots, n * 2); t_shots = shots; }
                // insertion keeps the buffer oldest-first (the query order is entity order, which is creation order — nearly sorted, so this is O(n))
                int at = n++;
                while (at > 0 && shots[at - 1].FiredAt > (double)r.FiredAt) { shots[at] = shots[at - 1]; at--; }
                shots[at] = new Shot { FiredAt = (double)r.FiredAt, Target = r.Target, TargetNet = r.TargetNet, Shooter = r.Shooter, ShooterNet = r.ShooterNet, Outcome = r.Outcome, FaceX = r.FaceX, FaceY = r.FaceY, Zone = r.Zone, Score = r.Score, ReactionTime = r.ReactionTime, Start = r.Start, Steadiness = r.Steadiness, Stance = r.Stance, Open = r.Open };
            }
            men.Clear();
            int cap = lastN > 0 ? Math.Min(lastN, MaxShots) : MaxShots;
            return n > cap ? new ReadOnlySpan<Shot>(shots, n - cap, cap) : new ReadOnlySpan<Shot>(shots, 0, n);
        }

        private static bool HasNet(EntityRepository world, List<Entity> men, int net)
        {
            for (int i = 0; i < men.Count; i++)
                if (world.IsAlive(men[i]) && world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(men[i]) && world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(men[i]).Value == net) return true;
            return false;
        }

        /// <summary>The EXTREME SPREAD of the on-face hits among <paramref name="shots"/> that are on <paramref name="face"/> (the face of the first on-face hit when <paramref name="face"/> is null): the largest centre-to-centre distance, mm (T-85); the count in <paramref name="n"/>, the face used in <paramref name="used"/>.</summary>
        public static float ExtremeSpreadMm(ReadOnlySpan<Shot> shots, Entity face, out int n, out Entity used)
        {
            used = face; n = 0;
            if (used.IsNull) for (int i = 0; i < shots.Length; i++) if (shots[i].OnFace) { used = shots[i].Target; break; }
            float best = 0f;
            for (int i = 0; i < shots.Length; i++)
            {
                if (!shots[i].OnFace || shots[i].Target != used) continue;
                n++;
                for (int j = i + 1; j < shots.Length; j++)
                {
                    if (!shots[j].OnFace || shots[j].Target != used) continue;
                    float dx = shots[i].FaceX - shots[j].FaceX, dy = shots[i].FaceY - shots[j].FaceY;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > best) best = d;
                }
            }
            return best;
        }
    }
}
