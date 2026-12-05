using System;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Brains.Objectives;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CH-1 (CE-4800; docs/designs/training/DESIGN_Marksmanship_Training.md §18 CH1-1…CH1-5) — the four MARKSMANSHIP measures over the <see cref="AimedShot"/> records, each on a fixed record set: <c>TargetScore</c> (Σ zone score), <c>Dispersion</c>
    /// (the extreme spread of the hits on one face, mm / MOA, lower is better), <c>MissBias</c> (the signed mean point of impact along an axis) and <c>ReactionTime</c> (the mean pop-up reaction, lower is better); the subject's men's records only,
    /// since the measure began, the last N; no evidence ⇒ Score 0; every number invariant under cs-CZ. Run under <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c>: the read of <see cref="AimedShot"/> is DECLARED (a stable read).
    /// 🔴 Red-proof (compiles): <c>MarksmanshipEvidence.ExtremeSpreadMm</c> measuring from the first hit instead of every pair ⇒ the group's 57 mm reads smaller ⇒ <see cref="CH1_Dispersion_IsTheExtremeSpreadOfTheHits_OnOneFace"/> goes red.
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        /// <summary>The Proof's ten rounds (mm right, mm up): two strings of five, extreme spread 57 mm, mean point 30 mm right and 0 up.</summary>
        private static readonly (short Right, short Up)[] ProofShots =
        {
            (2, 0), (30, 10), (30, -10), (18, 5), (42, -5),     // string 1
            (59, 0), (30, 8), (30, -8), (30, 0), (29, 0),       // string 2
        };

        private static void EnsureShotRegistered(ObjWorld w) { if (!w.Repo.IsComponentTypeRegistered<AimedShot>()) w.Repo.RegisterComponent<AimedShot>(); }

        /// <summary>A closed record of <paramref name="man"/>'s round on <paramref name="face"/>: a hit at (right, up) mm scoring <paramref name="score"/> (a miss when <paramref name="hit"/> is false).</summary>
        private static Entity ShotRecordOf(ObjWorld w, Entity man, Entity face, short right, short up, short score, double at, bool hit = true, float reaction = -1f, float steadiness = 0f, byte stance = 0, bool open = false)
        {
            EnsureShotRegistered(w);
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new AimedShot
            {
                Man = man, Target = face, FiredAt = (SimInstant)at, Start = new Vector3(0f, 0f, 1.7f), Outcome = hit ? AimedShotOutcome.Hit : AimedShotOutcome.Miss,
                FaceX = right, FaceY = up, Zone = (short)(hit ? 0 : -1), Score = hit ? score : (short)0, ReactionTime = reaction, Points = 15, Steadiness = steadiness, Stance = stance, Open = (byte)(open ? 1 : 0),
                // ⭐ CE-4822 — the record carries its RUN as production stamps it (§25 BR-7, AimedShotSystem.Maintain): the face's EpisodeTag episode; the measures filter by the record's own run
                Episode = w.Repo.IsComponentTypeRegistered<EpisodeTag>() && w.Repo.HasComponent<EpisodeTag>(face) ? w.Repo.GetComponentRO<EpisodeTag>(face).EpisodeId : EpisodeId.Empty,
            });
            return e;
        }

        private static Entity Face(ObjWorld w, float x = 0f) { var f = w.Man(new Vector3(x, 0f, 0f), ForceId.Hostile); return f; }

        private static void ProofShotsOn(ObjWorld w, Entity man, Entity face, double at)
        {
            foreach (var (r, u) in ProofShots) ShotRecordOf(w, man, face, r, u, 9, at);
        }

        /// <summary>TargetScore: Σ the zone score of his hits (a miss adds 0, another man's record and one fired before the measure began are no part of it); no hit yet ⇒ Value 0, Score 0; default target 50.</summary>
        [Fact]
        public void CH1_TargetScore_SumsTheZoneScoresOfHisHits()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var other = w.Man(new Vector3(5, 0, 0), ForceId.Friend); var face = Face(w, 25f);
            ShotRecordOf(w, me, face, 0, 0, 10, 0.1);                       // fired before the measure began: not part of it
            var score = w.Objective("TargetScore", MeasureJson(w, me));
            w.Run(1);
            Assert.Equal((0f, 0f, 50f), (w.S(score).Value, w.S(score).Score, w.S(score).Target));   // no hit yet is not a pass
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time); ShotRecordOf(w, me, face, 30, 0, 8, w.Time); ShotRecordOf(w, me, face, 90, 0, 0, w.Time, hit: false);
            ShotRecordOf(w, other, face, 0, 0, 10, w.Time);                // another man's
            w.Tick(); w.Run(1);
            Assert.Equal(18f, w.S(score).Value);
            Assert.Equal(18f / 50f, w.S(score).Score, 4);
            Assert.Equal(ObjectiveState.Active, w.S(score).State);
            Assert.Contains("2 hit", w.S(score).Reason.ToString());
        }

        /// <summary>Dispersion: the EXTREME SPREAD (the largest centre-to-centre distance) of his hits on one face — the Proof's ten rounds read 57 mm; lower is better (Score = target / value past the target); one hit is no group (Value 0,
        /// Score 0); a miss and another face are no part of it; <c>unit: "moa"</c> divides by the range.</summary>
        [Fact]
        public void CH1_Dispersion_IsTheExtremeSpreadOfTheHits_OnOneFace()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f); var elsewhere = Face(w, 60f);
            var mm = w.Objective("Dispersion", MeasureJson(w, me));
            var moa = w.Objective("Dispersion", MeasureJson(w, me, ",\"unit\":\"moa\""));
            w.Run(1);
            ShotRecordOf(w, me, face, 2, 0, 10, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal((0f, 0f), (w.S(mm).Value, w.S(mm).Score));   // one hit: no group yet
            foreach (var (r, u) in ProofShots[1..]) ShotRecordOf(w, me, face, r, u, 9, w.Time);   // the other nine of the Proof's ten (the first is the one above)
            ShotRecordOf(w, me, face, 500, 0, 0, w.Time, hit: false);       // a miss: not part of a group
            ShotRecordOf(w, me, elsewhere, -400, 0, 5, w.Time);            // another face: not this group
            w.Tick(); w.Run(1);
            Assert.Equal(57f, w.S(mm).Value, 0.5f);
            Assert.Equal(50f / 57f, w.S(mm).Score, 3);               // lower is better: target 50 mm over the value
            Assert.Equal(57f / (DispersionBehavior.MmPerMoaPerMetre * 25f), w.S(moa).Value, 0.05f);   // 7.84 MOA at 25 m
            Assert.Equal(2f / w.S(moa).Value, w.S(moa).Score, 3);       // 7.84 MOA against the default target of 2 MOA
        }

        /// <summary>MissBias: the signed mean point of impact along the axis — the Proof's ten rounds read +30 mm right and 0 up; Score 1 while |Value| ≤ the tolerance (25 mm), else tolerance / |Value|; the left bias is negative.</summary>
        [Fact]
        public void CH1_MissBias_IsTheSignedMeanPointOfImpact_OnOneAxis()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f);
            var right = w.Objective("MissBias", MeasureJson(w, me, ",\"axis\":\"right\""));
            var up = w.Objective("MissBias", MeasureJson(w, me, ",\"axis\":\"up\""));
            w.Run(1);
            Assert.Equal((0f, 0f), (w.S(right).Value, w.S(right).Score));   // no hit yet
            ProofShotsOn(w, me, face, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal(30f, w.S(right).Value, 0.01f);
            Assert.Equal(25f / 30f, w.S(right).Score, 3);
            Assert.Equal(0f, w.S(up).Value, 0.01f);
            Assert.Equal(1f, w.S(up).Score);                                 // level: inside the tolerance
            var w2 = new ObjWorld(); EnsureShotRegistered(w2);
            var m2 = w2.Man(Vector3.Zero, ForceId.Friend); var f2 = Face(w2, 25f);
            var left = w2.Objective("MissBias", MeasureJson(w2, m2, ",\"axis\":\"right\",\"target\":10"));
            w2.Run(1);
            ShotRecordOf(w2, m2, f2, -40, 0, 8, w2.Time); ShotRecordOf(w2, m2, f2, -20, 0, 9, w2.Time);
            w2.Tick(); w2.Run(1);
            Assert.Equal(-30f, w2.S(left).Value, 0.01f);                     // signed
            Assert.Equal(10f / 30f, w2.S(left).Score, 3);
        }

        /// <summary>ReactionTime: the mean reaction time of the records that carry one (a pop-up that was up); lower is better against its target (2 s); none yet ⇒ Value 0, Score 0. <c>last</c> reads only the newest N records.</summary>
        [Fact]
        public void CH1_ReactionTime_IsTheMeanOfThePopUpReactions_AndLastNLimitsTheRecords()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f);
            var all = w.Objective("ReactionTime", MeasureJson(w, me));
            var last = w.Objective("ReactionTime", MeasureJson(w, me, ",\"last\":2"));
            var scoreLast = w.Objective("TargetScore", MeasureJson(w, me, ",\"last\":2"));
            w.Run(1);
            Assert.Equal((0f, 0f), (w.S(all).Value, w.S(all).Score));
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time, reaction: 1.0f);
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time + 0.1, reaction: 3.0f);
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time + 0.2, reaction: 5.0f);
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time + 0.3);               // no pop-up: no reaction
            w.Tick(); w.Run(1);
            Assert.Equal(3f, w.S(all).Value, 0.001f);
            Assert.Equal(2f / 3f, w.S(all).Score, 3);
            Assert.Equal(5f, w.S(last).Value, 0.001f);                    // the newest two records: 5.0 and none ⇒ only 5.0 carries one
            Assert.Equal(20f, w.S(scoreLast).Value);                       // and its points: the newest two hits
        }

        /// <summary>⭐ CH-3a — RoundsFired: the NUMBER of his men's shot records, hit or miss (a pending one too), since the measure began; another man's and an earlier one are no part of it; Score = Value / Target (clamped) — the value a step's end trigger reads.</summary>
        [Fact]
        public void CH3a_RoundsFired_CountsHisRecords_HitOrMiss()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var other = w.Man(new Vector3(5, 0, 0), ForceId.Friend); var face = Face(w, 25f);
            ShotRecordOf(w, me, face, 0, 0, 10, 0.1);                         // before the measure began
            var rounds = w.Objective("RoundsFired", MeasureJson(w, me, ",\"target\":4"));
            w.Run(1);
            Assert.Equal((0f, 0f, 4f), (w.S(rounds).Value, w.S(rounds).Score, w.S(rounds).Target));
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time); ShotRecordOf(w, me, face, 500, 0, 0, w.Time, hit: false); ShotRecordOf(w, other, face, 0, 0, 10, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal(2f, w.S(rounds).Value); Assert.Equal(0.5f, w.S(rounds).Score, 3);
            ShotRecordOf(w, me, face, 3, 0, 10, w.Time); ShotRecordOf(w, me, face, 4, 0, 10, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal(4f, w.S(rounds).Value); Assert.Equal(1f, w.S(rounds).Score);
            Assert.Contains("4 round", w.S(rounds).Reason.ToString());
        }

        /// <summary>
        /// ⭐ P-6 (CE-4813; marksmanship §21 P6-2) — Steadiness: the MEAN steadiness (mil) of his men's CLOSED records, filtered by <c>stance</c> (the record's byte: prone 2; the <c>face</c> filter is <c>Collect</c>'s, shared with every measure); another man's, an earlier one and an OPEN
        /// record are no part of it; lower is better (Score 1 while ≤ target 2, else target / value); no shot in the filter ⇒ Value 0, Score 0 (never a pass). The reason carries a decimal POINT under cs-CZ (R-4221).
        /// 🔴 Red-proof (compiles): the stance filter dropped from <c>Collect</c> ⇒ the prone mean reads the whole string's ⇒ red.
        /// </summary>
        [Fact]
        public void P6_Steadiness_IsTheMeanOfTheClosedShots_FilteredByStance()
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("cs-CZ");
            try
            {
                var w = new ObjWorld(); EnsureShotRegistered(w);
                var me = w.Man(Vector3.Zero, ForceId.Friend); var other = w.Man(new Vector3(5, 0, 0), ForceId.Friend); var faceA = Face(w, 25f); var faceB = Face(w, 50f);
                ShotRecordOf(w, me, faceA, 0, 0, 10, 0.1, steadiness: 99f, stance: 2);                  // before the measure began
                var prone = w.Objective("Steadiness", MeasureJson(w, me, ",\"stance\":\"prone\""));
                var standing = w.Objective("Steadiness", MeasureJson(w, me, ",\"stance\":\"standing\""));
                var kneelingB = w.Objective("Steadiness", MeasureJson(w, me, ",\"stance\":\"kneeling\""));
                var any = w.Objective("Steadiness", MeasureJson(w, me));
                w.Run(1);
                Assert.Equal((0f, 0f), (w.S(prone).Value, w.S(prone).Score));                              // nothing measured is never a pass
                ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time, steadiness: 1.0f, stance: 2); ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time, steadiness: 2.0f, stance: 2);
                ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time, steadiness: 4.0f, stance: 0); ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time, steadiness: 6.0f, stance: 0);
                ShotRecordOf(w, me, faceB, 0, 0, 10, w.Time, steadiness: 3.0f, stance: 1);
                ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time, steadiness: 100f, stance: 2, open: true);     // still open: no part of it
                ShotRecordOf(w, other, faceA, 0, 0, 10, w.Time, steadiness: 50f, stance: 2);               // another man's
                w.Tick(); w.Run(1);
                Assert.Equal(1.5f, w.S(prone).Value, 3); Assert.Equal(1f, w.S(prone).Score, 3);            // ≤ the 2 mil target
                Assert.Equal(5f, w.S(standing).Value, 3); Assert.Equal(2f / 5f, w.S(standing).Score, 3);   // lower is better: target / value
                Assert.Equal(3f, w.S(kneelingB).Value, 3);                                                 // kneeling reads as crouched
                Assert.Equal((1.0f + 2.0f + 4.0f + 6.0f + 3.0f) / 5f, w.S(any).Value, 3);                  // no filter: every closed shot
                Assert.Contains("1.50 mil over 2 shot", w.S(prone).Reason.ToString(), StringComparison.Ordinal);   // a decimal point under cs-CZ
            }
            finally { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = before; }
        }

        /// <summary>Every number a measure writes is invariant: under cs-CZ the reason carries a decimal POINT, never a comma (R-4221).</summary>
        [Fact]
        public void CH1_TheMeasures_AreLanguageNeutral_UnderCsCz()
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("cs-CZ");
            try
            {
                var w = new ObjWorld(); EnsureShotRegistered(w);
                var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f);
                var mm = w.Objective("Dispersion", MeasureJson(w, me, ",\"unit\":\"moa\""));
                var bias = w.Objective("MissBias", MeasureJson(w, me));
                var reaction = w.Objective("ReactionTime", MeasureJson(w, me));
                var hits = w.Objective("Hits", MeasureJson(w, me, ",\"target\":3"));   // ⭐ CH-2 — the Hits measure under cs-CZ too
                w.Run(1);
                ShotRecordOf(w, me, face, 3, 0, 10, w.Time, reaction: 1.25f); ShotRecordOf(w, me, face, 61, 0, 8, w.Time, reaction: 1.5f);
                w.Tick(); w.Run(1);
                foreach (var o in new[] { mm, bias, reaction, hits }) Assert.DoesNotContain(',', w.S(o).Reason.ToString());
                Assert.Contains("hit(s) of", w.S(hits).Reason.ToString());
                Assert.Contains('.', w.S(mm).Reason.ToString());
            }
            finally { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = before; }
        }

        /// <summary>⭐ 0 B per steady read: the ONE reader (<see cref="MarksmanshipEvidence.Collect"/> + the extreme spread) allocates nothing once warm (the query and the buffers are per thread).</summary>
        [Fact]
        public void CH1_TheEvidenceReader_AllocatesNothing_InASteadyTick()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f);
            ProofShotsOn(w, me, face, 1.0);
            for (int i = 0; i < 50; i++) { var s = MarksmanshipEvidence.Collect(w.Repo, me, 0.0, 0, Entity.Null); MarksmanshipEvidence.ExtremeSpreadMm(s, Entity.Null, out _, out _); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            float spread = 0f;
            for (int i = 0; i < 1000; i++) { var s = MarksmanshipEvidence.Collect(w.Repo, me, 0.0, 0, Entity.Null); spread = MarksmanshipEvidence.ExtremeSpreadMm(s, Entity.Null, out _, out _); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(57f, spread, 0.5f);
        }

        /// <summary>⭐ CH-2 (CE-4803) — Hits: the NUMBER of his men's shot records ON a face (a miss is none); another man's and an earlier one are no part of it; Score = Value / Target.</summary>
        [Fact]
        public void CH2_Hits_CountsTheRecordsThatStruckAFace()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var other = w.Man(new Vector3(5, 0, 0), ForceId.Friend); var face = Face(w, 25f);
            ShotRecordOf(w, me, face, 0, 0, 10, 0.1);                         // before the measure began
            var hits = w.Objective("Hits", MeasureJson(w, me, ",\"target\":4"));
            w.Run(1);
            Assert.Equal((0f, 0f, 4f), (w.S(hits).Value, w.S(hits).Score, w.S(hits).Target));
            ShotRecordOf(w, me, face, 0, 0, 10, w.Time); ShotRecordOf(w, me, face, 500, 0, 0, w.Time, hit: false); ShotRecordOf(w, other, face, 0, 0, 10, w.Time); ShotRecordOf(w, me, face, 7, 0, 9, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal(2f, w.S(hits).Value); Assert.Equal(0.5f, w.S(hits).Score, 3);   // two hits, one miss, the other man's not counted
            Assert.Contains("2 hit", w.S(hits).Reason.ToString());
        }

        private static void EnsureTagRegistered(ObjWorld w) { if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>(); }
        private static void Tag(ObjWorld w, Entity e, Guid episode) { EnsureTagRegistered(w); w.Repo.AddComponent(e, new EpisodeTag { EpisodeId = new EpisodeId(episode), SiteNetworkId = 1 }); }

        /// <summary>⭐⭐ CH-2 (CH2-4a) — ISOLATION: a measure that carries an <c>EpisodeTag</c> reads only the records at faces of the SAME episode (the same man fires at two episodes' faces: each episode's measures count only its own); a measure with no tag reads every face.
        /// 🔴 Red-proof (compiles): the episode comparison dropped in <c>MarksmanshipEvidence.Collect</c> ⇒ both measures count 4.</summary>
        [Fact]
        public void CH2_AMeasureInAnEpisode_ReadsOnlyTheRecordsAtThatEpisodesFaces()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var faceA = Face(w, 25f); var faceB = Face(w, 30f); var faceNone = Face(w, 35f);
            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            Tag(w, faceA, a); Tag(w, faceB, b);
            var inA = w.Objective("RoundsFired", MeasureJson(w, me)); var inB = w.Objective("Hits", MeasureJson(w, me)); var free = w.Objective("RoundsFired", MeasureJson(w, me));
            Tag(w, inA, a); Tag(w, inB, b);
            w.Run(1);
            ShotRecordOf(w, me, faceA, 0, 0, 10, w.Time); ShotRecordOf(w, me, faceA, 5, 0, 10, w.Time, hit: false); ShotRecordOf(w, me, faceB, 0, 0, 10, w.Time); ShotRecordOf(w, me, faceNone, 0, 0, 10, w.Time);
            w.Tick(); w.Run(1);
            Assert.Equal(2f, w.S(inA).Value);    // its own episode's two rounds (a hit and a miss)
            Assert.Equal(1f, w.S(inB).Value);    // B's one hit
            Assert.Equal(4f, w.S(free).Value);   // no tag, no filter
        }

        /// <summary>⭐ The isolating reader still allocates nothing in a steady tick.</summary>
        [Fact]
        public void CH2_TheTaggedEvidenceReader_AllocatesNothing_InASteadyTick()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend); var face = Face(w, 25f); var measure = Face(w, 40f); var ep = Guid.NewGuid();
            Tag(w, face, ep); Tag(w, measure, ep);
            ProofShotsOn(w, me, face, 1.0);
            for (int i = 0; i < 50; i++) MarksmanshipEvidence.Collect(w.Repo, me, 0.0, 0, Entity.Null, measure);
            long before = GC.GetAllocatedBytesForCurrentThread();
            int n = 0;
            for (int i = 0; i < 1000; i++) n = MarksmanshipEvidence.Collect(w.Repo, me, 0.0, 0, Entity.Null, measure).Length;
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(10, n);
        }

        // ═══ ⭐ CE-4810 G-4b (marksmanship §28 G4b-3 / G4b-4) — HeartRate and MuzzleSafety ═══

        private static (Entity Man, Entity Belt) ManWithBelt(ObjWorld w)
        {
            if (!w.Repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) w.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            var man = w.Man(Vector3.Zero, ForceId.Friend);
            w.Repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
            w.Repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            var belt = w.Repo.CreateEntity();
            w.Repo.AddComponent(belt, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_HeartRateBelt });
            w.Repo.AddComponent(belt, new Fdp.Toolkit.Behavior.Devices.DevicePanel());
            w.Repo.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man).Passengers[4] = belt;
            return (man, belt);
        }

        private static void Bpm(ObjWorld w, Entity belt, float v) => w.Repo.GetComponentRW<Fdp.Toolkit.Behavior.Devices.DevicePanel>(belt).Values[0] = v;

        /// <summary>
        /// ⭐ G4b-3 — HeartRate reads the subject's belt through the ONE reader (<c>DeviceOutputs</c>), weighted by sim dt: 100 bpm for 4 s then 150 for 2 s ⇒ max 150, mean 100..150 (a third of the run at 150: 116.7 +/- 4), seconds above 120 = 2 (+/- one 0.5 s tick);
        /// LOWER is better, default target 120 (the mean 116.7 passes: Score 1; max 150 vs target 120 ⇒ 0.8); no belt ⇒ Value 0, Score 0 (nothing measured is never a pass). The reason carries no comma (R-4221: whole numbers).
        /// 🔴 Red-proof (compiles): <c>b.Max</c> never updated ⇒ the max aspect reads 0 ⇒ red.
        /// </summary>
        [Fact]
        public void G4b_HeartRate_IsTheMeanMaxAndSecondsAboveOfTheBeltsOutput_LowerIsBetter()
        {
            var w = new ObjWorld();
            var (me, belt) = ManWithBelt(w);
            var lone = w.Man(new Vector3(9, 0, 0), ForceId.Friend);                               // no belt in his kit
            var mean = w.Objective("HeartRate", MeasureJson(w, me));
            var max = w.Objective("HeartRate", MeasureJson(w, me, ",\"aspect\":\"max\",\"target\":120"));
            var above = w.Objective("HeartRate", MeasureJson(w, me, ",\"aspect\":\"secondsAbove\",\"zone\":120"));
            var none = w.Objective("HeartRate", MeasureJson(w, lone));
            Bpm(w, belt, 100f);
            w.Run(4);
            Bpm(w, belt, 150f);
            w.Run(2);
            Assert.InRange(w.S(mean).Value, 110f, 121f); Assert.InRange(w.S(mean).Score, 0.99f, 1f);
            Assert.Equal(150f, w.S(max).Value, 1); Assert.Equal(120f / 150f, w.S(max).Score, 3);
            Assert.InRange(w.S(above).Value, 1.4f, 2.6f); Assert.Equal(0f, w.S(above).Target);
            Assert.Equal((0f, 0f), (w.S(none).Value, w.S(none).Score));
            Assert.DoesNotContain(',', w.S(max).Reason.ToString());
        }

        /// <summary>
        /// ⭐ G4b-4 — MuzzleSafety reads <c>MuzzleSweep.Seconds</c> on the subject: none yet ⇒ Value 0, Score 1 (target 0, nothing swept — the safe default); 1.0 s swept in one sweep ⇒ Value 1.0, Score 0 against target 0 and 1 against target 2.
        /// 🔴 Red-proof (compiles): the measure reading <c>Count</c> instead of <c>Seconds</c> ⇒ Value 1 for a 1.5 s sweep ⇒ the 1.5 row reads 1 ⇒ red.
        /// </summary>
        [Fact]
        public void G4b_MuzzleSafety_IsTheSecondsTheBoreSweptAFriend_LowerIsBetter()
        {
            var w = new ObjWorld();
            if (!w.Repo.IsComponentTypeRegistered<MuzzleSweep>()) w.Repo.RegisterComponent<MuzzleSweep>();
            var me = w.Man(Vector3.Zero, ForceId.Friend);
            var strict = w.Objective("MuzzleSafety", MeasureJson(w, me));
            var lenient = w.Objective("MuzzleSafety", MeasureJson(w, me, ",\"target\":2"));
            w.Run(1);
            Assert.Equal((0f, 1f), (w.S(strict).Value, w.S(strict).Score));
            w.Repo.AddComponent(me, new MuzzleSweep { Seconds = 1.5f, Count = 1, Sweeping = 0 });
            w.Tick(); w.Run(1);
            Assert.Equal(1.5f, w.S(strict).Value, 3); Assert.Equal(0f, w.S(strict).Score, 3);
            Assert.Equal(1.5f, w.S(lenient).Value, 3); Assert.Equal(1f, w.S(lenient).Score, 3);
            Assert.Contains("1.50 s in 1 sweep", w.S(strict).Reason.ToString(), StringComparison.Ordinal);
        }
    }
}
