using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Brains.Objectives;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ E-2 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md §23 EE-3 / EE-4) — the seven ENGAGEMENT indicators, each on a SCRIPTED set of shot records at FIGURES: every expected number below is derived in its own comment from the
    /// set (the arithmetic is the test), never read back from a run. HitsPerEnemy · FirstRoundHitRatio · TimeToFirstHit (seen → first hit) · RoundsPerDown (rounds at the men who fell) · TorsoHeadShare · NoShootHits (a civilian: required, target 0,
    /// the verdict names him) · ExposureTime (seen → down by <c>Health.StateSince</c>, or the run's end). An EMPTY set gives no value (Score 0, a "no … yet" reason), never a 0 that reads as a result. Run under
    /// <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c>: the cross-entity reads of <c>EngagementFigure</c> are declared. 🔴 Red-proof (compiles): <c>EngagementEvidence</c> counting only HEAD (<c>r.Zone is 0</c>) as a head-or-torso hit ⇒ the share reads 1/3 instead of 2/3 ⇒ red.
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        /// <summary>A pedestrian figure of <paramref name="side"/> at x; <paramref name="down"/> = dead since <paramref name="downAt"/>; its ROW (<c>EngagementFigure</c>, on an entity of its own) is made with <paramref name="seenAt"/> ≥ 0 as <c>FirstSeenAt</c> and <paramref name="downAt"/> as <c>DownAt</c>.</summary>
        private static Entity Figure(ObjWorld w, float x, ForceId side, string name, bool down = false, double downAt = 0d, double seenAt = -1d, bool civilian = false, EpisodeId episode = default, int site = 0)
        {
            var r = w.Repo;
            if (!r.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) r.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!r.IsComponentTypeRegistered<Health>()) r.RegisterComponent<Health>();
            if (!r.IsComponentTypeRegistered<EngagementFigure>()) r.RegisterComponent<EngagementFigure>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) r.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            var e = w.Man(new Vector3(x, 30f, 0f), side);
            r.AddComponent(e, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            r.SetComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
            r.AddComponent(e, new Health { Current = down ? 0f : 100f, Max = 100f, StateSince = down ? downAt : 0d });
            if (civilian) r.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
            if (side != ForceId.Friend)   // §24: the lane's ROW exists for every figure that is somebody's target — not for the trainee's own side (EngagementFigureSystem makes no row for them)
            {
                var row = r.CreateEntity();
                r.AddComponent(row, new EngagementFigure { Figure = e, Name = new FixedString32(name), Site = site, Episode = episode, NoShoot = (byte)(civilian ? 1 : 0), FirstSeenAt = (SimInstant)(seenAt >= 0d ? seenAt : EngagementFigure.None), DownAt = (SimInstant)(down ? downAt : EngagementFigure.None) });
            }
            return e;
        }

        /// <summary>A DECIDED record at a figure: a hit in <paramref name="zone"/> (0 head · 1 torso · 2 limb) or a closed miss, fired at <paramref name="at"/>.</summary>
        private static void FigShot(ObjWorld w, Entity man, Entity fig, double at, bool hit, short zone = 1, bool pending = false, EpisodeId episode = default, Entity shooter = default)
        {
            EnsureShotRegistered(w);
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new AimedShot
            {
                Man = man, Shooter = shooter, Target = fig, Episode = episode, FiredAt = (SimInstant)at, Start = new Vector3(0f, 0f, 1.7f), HitPart = AimedShot.NoPart,
                Outcome = pending ? AimedShotOutcome.Pending : hit ? AimedShotOutcome.Hit : AimedShotOutcome.Miss, Zone = (short)(hit ? zone : -1), Score = hit ? (short)4 : (short)0, Open = (byte)(pending ? 1 : 0), ReactionTime = -1f,
            });
        }

        private static (ObjWorld W, Entity Me) EngagementWorld()
        {
            var w = new ObjWorld(); EnsureShotRegistered(w);
            var me = w.Man(Vector3.Zero, ForceId.Friend);
            return (w, me);
        }

        /// <summary>Starts a measure of <paramref name="kind"/> for <paramref name="me"/> (it reads records fired from its first tick on), runs <paramref name="setup"/> (the records and figures), lets it evaluate and returns its status.</summary>
        private static ObjectiveStatus Measure(ObjWorld w, Entity me, string kind, Action setup)
            => Measures(w, me, new[] { kind }, setup)[0];

        private static ObjectiveStatus[] Measures(ObjWorld w, Entity me, string[] kinds, Action setup)
        {
            var ms = new Entity[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) ms[i] = w.Objective(kinds[i], MeasureJson(w, me));
            w.Run(1);
            setup();
            w.Tick(); w.Run(1);
            var r = new ObjectiveStatus[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) r[i] = w.S(ms[i]);
            return r;
        }

        /// <summary>
        /// Enemies A, B, C (hostile) and a civilian K. Hits: A 2, B 1, C 0 (a miss at C), K 1 — a civilian's hit is no part of an ENEMY count. HitsPerEnemy = (2 + 1 + 0) / 3 enemies = 1; FirstRoundHitRatio: A's first round hit, B's first was a miss then a hit,
        /// C was fired at once and missed, so 3 enemies fired at, 1 first-round hit = 1/3; TorsoHeadShare: A head, A limb, B torso ⇒ head or torso 2 of 3 hits = 2/3. His own man (a figure of his side) and a PENDING round count for nothing.
        /// </summary>
        [Fact]
        public void E2_HitsPerEnemy_FirstRoundHitRatio_TorsoHeadShare_OnAScriptedSet()
        {
            var (w, me) = EngagementWorld();
            var rs = Measures(w, me, new[] { "HitsPerEnemy", "FirstRoundHitRatio", "TorsoHeadShare" }, () =>
            {
                var a = Figure(w, 40f, ForceId.Hostile, "A"); var b = Figure(w, 45f, ForceId.Hostile, "B"); var c = Figure(w, 50f, ForceId.Hostile, "C");
                var k = Figure(w, 42f, ForceId.Neutral, "K", civilian: true); var mate = Figure(w, 5f, ForceId.Friend, "Mate");
                FigShot(w, me, a, w.Time + 0.1, hit: true, zone: 0); FigShot(w, me, a, w.Time + 0.2, hit: true, zone: 2);                                // A: head, limb
                FigShot(w, me, b, w.Time + 0.3, hit: false); FigShot(w, me, b, w.Time + 0.4, hit: true, zone: 1);                                        // B: miss, then torso
                FigShot(w, me, c, w.Time + 0.5, hit: false);                                                                                            // C: a miss
                FigShot(w, me, k, w.Time + 0.6, hit: true, zone: 1); FigShot(w, me, mate, w.Time + 0.7, hit: true, zone: 1);                            // a civilian, his own side: no enemy hit
                FigShot(w, me, c, w.Time + 0.8, hit: false, pending: true);                                                                             // still in the air: not decided
            });
            var hpe = rs[0]; var frh = rs[1]; var ths = rs[2];
            Assert.Equal(1f, hpe.Value, 4);
            Assert.Equal(1f / 3f, frh.Value, 4);
            Assert.Equal(2f / 3f, ths.Value, 4);
            Assert.Equal(1f, hpe.Score, 4);                   // higher is better, default target 1: met
            Assert.Equal((1f / 3f) / 0.5f, frh.Score, 4);     // default target 0.5
            Assert.Equal((2f / 3f) / 0.7f, ths.Score, 4);     // default target 0.7
        }

        /// <summary>
        /// TimeToFirstHit (mean over the enemies HIT): A seen at 2.0 s, first hit at 4.0 ⇒ 2.0 s; B seen at 3.0, a miss at 5 then the first hit at 8.0 ⇒ 5.0 s; C seen at 1.0 and never hit ⇒ not in the mean; D hit but NEVER seen (no stamp) ⇒ not in the
        /// mean either. Mean = (2.0 + 5.0) / 2 = 3.5 s; lower is better, default target 3 s ⇒ Score = 3 / 3.5.
        /// </summary>
        [Fact]
        public void E2_TimeToFirstHit_IsTheMeanFromSeenToTheFirstHit_OverTheEnemiesHit()
        {
            var (w, me) = EngagementWorld();
            var t = Measure(w, me, "TimeToFirstHit", () =>
            {
                double s0 = w.Time;   // the seen times and the shot times are offsets from the start of the lane
                var a = Figure(w, 40f, ForceId.Hostile, "A", seenAt: s0 + 2.0); var b = Figure(w, 45f, ForceId.Hostile, "B", seenAt: s0 + 3.0);
                Figure(w, 50f, ForceId.Hostile, "C", seenAt: s0 + 1.0); var d = Figure(w, 55f, ForceId.Hostile, "D");
                FigShot(w, me, a, s0 + 4.0, hit: true);
                FigShot(w, me, b, s0 + 5.0, hit: false); FigShot(w, me, b, s0 + 8.0, hit: true);
                FigShot(w, me, d, s0 + 6.0, hit: true);
            });
            Assert.Equal(3.5f, t.Value, 3);
            Assert.Equal(3f / 3.5f, t.Score, 3);
        }

        /// <summary>
        /// RoundsPerDown (mean rounds at the enemies that FELL): A is dead with 3 rounds at him (2 hits, 1 miss), C is dead with 1 round, B is alive with 4 rounds (not down: not counted). (3 + 1) / 2 downs = 2 rounds per down; lower is better, default target 3 ⇒
        /// Score 1 (2 ≤ 3). No enemy down ⇒ no value (Score 0).
        /// </summary>
        [Fact]
        public void E2_RoundsPerDown_IsTheMeanRoundsAtTheEnemiesThatFell()
        {
            var (w, me) = EngagementWorld();
            var r = Measure(w, me, "RoundsPerDown", () =>
            {
                var a = Figure(w, 40f, ForceId.Hostile, "A", down: true, downAt: 3.0); var b = Figure(w, 45f, ForceId.Hostile, "B"); var c = Figure(w, 50f, ForceId.Hostile, "C", down: true, downAt: 5.0);
                FigShot(w, me, a, w.Time + 0.1, true); FigShot(w, me, a, w.Time + 0.2, false); FigShot(w, me, a, w.Time + 0.3, true);
                for (int i = 0; i < 4; i++) FigShot(w, me, b, w.Time + 0.4 + i * 0.01, i % 2 == 0);
                FigShot(w, me, c, w.Time + 0.5, true);
            });
            Assert.Equal(2f, r.Value, 4);
            Assert.Equal(1f, r.Score, 4);
            var (w2, me2) = EngagementWorld();
            var none = Measure(w2, me2, "RoundsPerDown", () => { var alive = Figure(w2, 40f, ForceId.Hostile, "Alive"); FigShot(w2, me2, alive, w2.Time + 0.1, true); });
            Assert.Equal((0f, 0f), (none.Value, none.Score));   // nobody fell: no value
            Assert.Contains("no enemy down", none.Reason.ToString());
        }

        /// <summary>
        /// NoShootHits (a count; required in the evaluation, target 0, lower is better): a civilian K hit twice and a second civilian J never ⇒ 2, Score 0 (target 0 / value 2), and the verdict's reason names the man who was hit ("Mrs Novak"); no civilian hit
        /// ⇒ 0 hits and Score 1 — the one indicator where nothing is a pass (a count of zero is the result).
        /// </summary>
        [Fact]
        public void E2_NoShootHits_CountsTheCiviliansHit_AndNamesHim()
        {
            var (w, me) = EngagementWorld();
            Entity enemy = default, k = default;
            var m = w.Objective("NoShootHits", MeasureJson(w, me)); w.Run(1);
            enemy = Figure(w, 40f, ForceId.Hostile, "A"); k = Figure(w, 42f, ForceId.Neutral, "Mrs Novak", civilian: true); Figure(w, 44f, ForceId.Neutral, "Mr Dvorak", civilian: true);
            FigShot(w, me, enemy, w.Time + 0.1, true);
            w.Tick(); w.Run(1);
            Assert.Equal((0f, 1f), (w.S(m).Value, w.S(m).Score));   // an enemy hit and no civilian hit: 0 is the result, and a pass
            FigShot(w, me, k, w.Time + 0.2, true); FigShot(w, me, k, w.Time + 0.3, true);
            w.Tick(); w.Run(1);
            Assert.Equal(2f, w.S(m).Value, 4);
            Assert.Equal(0f, w.S(m).Score, 4);
            Assert.Contains("Mrs Novak", w.S(m).Reason.ToString());
            Assert.DoesNotContain("Mr Dvorak", w.S(m).Reason.ToString());
            Assert.Equal(0f, w.S(m).Target);
        }

        /// <summary>
        /// ExposureTime (mean seconds an enemy stood SEEN, over the enemies seen): A seen at 2.0 and down at 6.0 (<c>Health.StateSince</c>) ⇒ 4.0 s; B seen at 3.0 and still up when the measure reads at <c>now</c> ⇒ now − 3.0; C never seen ⇒ not counted.
        /// With now = w.Time + 1.0 after the first run: mean = (4.0 + (now − 3.0)) / 2. Lower is better, default target 8 s.
        /// </summary>
        [Fact]
        public void E2_ExposureTime_IsTheMeanFromSeenToDownOrTheRunsEnd()
        {
            var (w, me) = EngagementWorld();
            var a = Figure(w, 40f, ForceId.Hostile, "A", down: true, downAt: 6.0, seenAt: 2.0); var b = Figure(w, 45f, ForceId.Hostile, "B", seenAt: 3.0); Figure(w, 50f, ForceId.Hostile, "C");
            var m = w.Objective("ExposureTime", MeasureJson(w, me));
            w.Run(10);
            double now = w.Time;   // the measure's last evaluation time
            float expected = (float)((4.0 + (now - 3.0)) / 2.0);
            Assert.Equal(expected, w.S(m).Value, 2);
            Assert.Equal(Math.Min(1f, 8f / w.S(m).Value), w.S(m).Score, 3);
        }

        /// <summary>The EMPTY set: no figure at all, and a lane of figures nobody fired at — every indicator gives no value (Value 0, Score 0, "no … yet"), never a result; the evidence itself says <c>null</c>.</summary>
        [Fact]
        public void E2_AnEmptySet_GivesNoValue_NeverZero()
        {
            var (w, me) = EngagementWorld();
            foreach (var kind in new[] { "HitsPerEnemy", "FirstRoundHitRatio", "TimeToFirstHit", "RoundsPerDown", "TorsoHeadShare", "ExposureTime" })
            {
                var s = Measure(w, me, kind, () => { });
                Assert.Equal((0f, 0f), (s.Value, s.Score));
                Assert.Contains("no ", s.Reason.ToString());
            }
            var st = EngagementEvidence.Compute(w.Repo, me, 0d, Entity.Null, w.Time);
            Assert.Null(st.HitsPerEnemy); Assert.Null(st.FirstRoundHitRatio); Assert.Null(st.TimeToFirstHit); Assert.Null(st.RoundsPerDown); Assert.Null(st.TorsoHeadShare); Assert.Null(st.ExposureTime);
            var two = Measures(w, me, new[] { "HitsPerEnemy", "FirstRoundHitRatio" }, () => { Figure(w, 40f, ForceId.Hostile, "A"); Figure(w, 45f, ForceId.Hostile, "B"); });   // enemies, nobody fired at
            Assert.Equal(0f, two[0].Value);                   // 0 hits over 2 enemies IS a value (he fired nothing) …
            Assert.Equal((0f, 0f), (two[1].Value, two[1].Score)); // … but no first round was fired: no ratio
        }

        /// <summary>
        /// ⭐⭐ §24 EO-6 / EO-7 — a course STOP removes the figures and the debrief opens after it: every indicator must read the SAME after the men are destroyed. Three enemies, all down (A seen 2.0, hit and down at 4.0 · B seen 3.0, a miss at 5, a hit and down at 8 · C seen 1.0, never fired at, down at 6.0, so no figure is still "up" and the run's end does not move ExposureTime)
        /// and a civilian (Mrs Novak, one hit) are scripted as rows + records; the seven measures are read, EVERY figure is destroyed (the rows are entities of their own and stay), the measures evaluate again, and each gives the same Value and Score — and
        /// the no-shoot reason still names her (her row's name; the man is gone). 🔴 Red-proof (compiles): the figure's <c>Injury</c> read live for "down" (the old rule) ⇒ no man is down after the destroy ⇒ rounds per down reads no value ⇒ red.
        /// </summary>
        [Fact]
        public void E2_TheMeasures_GiveTheSameValues_AfterTheFiguresAreDestroyed()
        {
            var (w, me) = EngagementWorld();
            string[] kinds = { "HitsPerEnemy", "FirstRoundHitRatio", "TimeToFirstHit", "RoundsPerDown", "TorsoHeadShare", "NoShootHits", "ExposureTime" };
            var ms = new Entity[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) ms[i] = w.Objective(kinds[i], MeasureJson(w, me));
            w.Run(1);
            double s0 = w.Time;
            var a = Figure(w, 40f, ForceId.Hostile, "A", down: true, downAt: s0 + 4.0, seenAt: s0 + 2.0); var b = Figure(w, 45f, ForceId.Hostile, "B", down: true, downAt: s0 + 8.0, seenAt: s0 + 3.0); var c = Figure(w, 50f, ForceId.Hostile, "C", down: true, downAt: s0 + 6.0, seenAt: s0 + 1.0);
            var k = Figure(w, 42f, ForceId.Neutral, "Mrs Novak", civilian: true);
            FigShot(w, me, a, s0 + 4.0, hit: true, zone: 0); FigShot(w, me, b, s0 + 5.0, hit: false); FigShot(w, me, b, s0 + 8.0, hit: true, zone: 2); FigShot(w, me, k, s0 + 9.0, hit: true);
            w.Tick(); w.Run(1);
            var before = new (float Value, float Score)[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) before[i] = (w.S(ms[i]).Value, w.S(ms[i]).Score);
            Assert.Equal(2f / 3f, before[0].Value, 4);                      // 2 hits on 3 enemies (the civilian's is not one)
            Assert.Equal(1f, before[3].Value, 4);                           // rounds at the men who fell: A 1 + B 2 + C 0 = 3 over 3 men
            Assert.Equal(1f, before[5].Value, 4);                           // one civilian hit
            foreach (var f in new[] { a, b, c, k }) w.Repo.DestroyEntity(f);   // the course's removal
            w.Tick(); w.Run(1);
            for (int i = 0; i < kinds.Length; i++)
                Assert.Equal(before[i], (w.S(ms[i]).Value, w.S(ms[i]).Score));   // the same number after the men are gone
            Assert.Contains("Mrs Novak", w.S(ms[5]).Reason.ToString());
        }

        /// <summary>
        /// ⭐⭐ §25 BR-7 (CE-4809; ui's run-scope NOTE) — a site spans every course run on it: a SECOND course on the same lane must not count the FIRST course's rows. Site 7 holds course A's row (Enemy A1, hit once) and course B's two rows (B1 hit once, B2 never fired at); a
        /// measure that carries B's run reads HitsPerEnemy = 1 hit / 2 enemies = 0.5 — not 2 / 3 (A1 counted) — and Enemies = 2. A measure with NO run (a plain scenario) takes the lane's rows. 🔴 Red-proof (compiles): the episode filter dropped ⇒ 0.667 ⇒ red.
        /// </summary>
        [Fact]
        public void E2_ASecondCourseOnTheSameSite_DoesNotCountTheFirstCoursesRows()
        {
            var (w, me) = EngagementWorld();
            if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>();
            var runA = new EpisodeId(Guid.NewGuid()); var runB = new EpisodeId(Guid.NewGuid());
            var m = w.Objective("HitsPerEnemy", MeasureJson(w, me));
            w.Repo.AddComponent(m, new EpisodeTag { EpisodeId = runB, SiteNetworkId = 7 });
            w.Run(1);
            var a1 = Figure(w, 40f, ForceId.Hostile, "A1", episode: runA, site: 7);
            var b1 = Figure(w, 45f, ForceId.Hostile, "B1", episode: runB, site: 7); Figure(w, 50f, ForceId.Hostile, "B2", episode: runB, site: 7);
            FigShot(w, me, a1, w.Time + 0.1, hit: true, episode: runA); FigShot(w, me, b1, w.Time + 0.2, hit: true, episode: runB);
            w.Tick(); w.Run(1);
            Assert.Equal(0.5f, w.S(m).Value, 4);                                   // 1 hit over B's 2 men
            var st = EngagementEvidence.Compute(w.Repo, me, 0d, m, w.Time);
            Assert.Equal((2, 1), (st.Enemies, st.EnemyHits));                      // A's man is not one of B's enemies, nor is his hit one of B's
            var untagged = EngagementEvidence.Compute(w.Repo, me, 0d, Entity.Null, w.Time);
            Assert.Equal(3, untagged.Enemies);                                     // no run (a plain scenario): the lane's rows
        }

        /// <summary>
        /// ⭐⭐ §25 BR-4 / §24 — a COPY on a late or restarted brain: the figure did not resolve there (its row and its records carry <c>Entity.Null</c>) but both keep the ORIGIN network id (row <c>FigureNet</c> 303, record <c>TargetNet</c> 303), so the indicators still
        /// count the record at the row: one enemy, hit once in the torso = HitsPerEnemy 1, head-or-torso share 1. Two null entities never match: a second row with another id and no hit stays at zero. 🔴 Red-proof (compiles): matching by network id dropped ⇒ no hit ⇒ red.
        /// </summary>
        [Fact]
        public void E2_ACopyWhoseFigureIsGone_StillCountsByTheOriginNetworkId()
        {
            var (w, me) = EngagementWorld();
            var rs = Measures(w, me, new[] { "HitsPerEnemy", "TorsoHeadShare" }, () =>
            {
                var r1 = w.Repo.CreateEntity(); w.Repo.AddComponent(r1, new EngagementFigure { Figure = Entity.Null, FigureNet = 303, Name = new FixedString32("A"), FirstSeenAt = (SimInstant)1.0, DownAt = (SimInstant)EngagementFigure.None, OriginNode = 11, RowSeq = 1 });
                var r2 = w.Repo.CreateEntity(); w.Repo.AddComponent(r2, new EngagementFigure { Figure = Entity.Null, FigureNet = 304, Name = new FixedString32("B"), FirstSeenAt = (SimInstant)1.0, DownAt = (SimInstant)EngagementFigure.None, OriginNode = 11, RowSeq = 2 });
                EnsureShotRegistered(w);
                var e = w.Repo.CreateEntity();
                w.Repo.AddComponent(e, new AimedShot { Man = me, Target = Entity.Null, TargetNet = 303, FiredAt = (SimInstant)(w.Time + 0.1), Outcome = AimedShotOutcome.Hit, Zone = 1, Score = 4, HitPart = AimedShot.NoPart, OriginNode = 11, RecordSeq = 1 });
            });
            Assert.Equal(0.5f, rs[0].Value, 4);   // 1 hit over the two rows (A hit once, B never)
            Assert.Equal(1f, rs[1].Value, 4);     // the one hit is a torso hit
        }
    
        // ═══ ⭐⭐ FC-S1 (CE-4824; DESIGN_Fire_Control_Training §3 FC-7 / FC-8 / FC-10, §6) — TrackingError and BurstDiscipline: the SAME evidence pass, two more indicators ═══

        /// <summary>
        /// TrackingError = the mean of the retained tracking samples (mrad) over the enemies' rows. Derived: A's ring holds 10, 20, 30 mrad, B's 40 and 60 ⇒ (10 + 20 + 30 + 40 + 60) / 5 = 32 mrad; a NO-SHOOT figure's samples are not the enemy tracking's. Lower is better, default target 15 ⇒ Score = 15 / 32 = 0.46875.
        /// No sample ⇒ no value (Score 0, "no tracking sampled yet"), never a 0 that reads as perfect. 🔴 Red-proof (compiles): the ring not read (<c>row.TrackCount</c> loop dropped) ⇒ no value ⇒ red.
        /// </summary>
        [Fact]
        public void FC8_TrackingError_IsTheMeanOfTheRowsRings_OverTheEnemies_AndNoSampleIsNoValue()
        {
            var (w, me) = EngagementWorld();
            var empty = Measure(w, me, "TrackingError", () => { Figure(w, 40f, ForceId.Hostile, "A"); });
            Assert.Equal(0f, empty.Score, 4);
            Assert.Contains("no tracking sampled yet", empty.Reason.ToString());
            var (w2, me2) = EngagementWorld();
            var r = Measure(w2, me2, "TrackingError", () =>
            {
                var a = Figure(w2, 40f, ForceId.Hostile, "A"); var b = Figure(w2, 45f, ForceId.Hostile, "B"); var k = Figure(w2, 42f, ForceId.Neutral, "K", civilian: true);
                void Ring(Entity fig, params float[] mrad) { foreach (var e in w2.Repo.Query().With<EngagementFigure>().Build()) if (w2.Repo.GetComponentRO<EngagementFigure>(e).Figure == fig) { ref var row = ref w2.Repo.GetComponentRW<EngagementFigure>(e); for (int i = 0; i < mrad.Length; i++) row.AddTrack(i * 0.25, mrad[i]); } }
                Ring(a, 10f, 20f, 30f); Ring(b, 40f, 60f); Ring(k, 500f);
            });
            Assert.Equal(32f, r.Value, 3);
            Assert.Equal(15f / 32f, r.Score, 4);
        }

        /// <summary>
        /// BurstDiscipline = mean rounds per BURST (consecutive rounds of one weapon at one figure less than 0.4 s apart). Derived: at A, rounds at +0.10 +0.20 +0.30 (gaps 0.1 ⇒ one burst of 3), +1.00 +1.10 (a gap of 0.7 ⇒ a second burst of 2), +3.00 (a third of 1);
        /// at B, rounds at +0.10 and +0.55 (a gap of 0.45 ≥ 0.4 ⇒ two bursts of 1); at C, two rounds 0.1 s apart from DIFFERENT weapons ⇒ two bursts of 1; a PENDING round counts for nothing; a round at a civilian is not an enemy's. Rounds 3+2+1+1+1+1+1 = 10, bursts 3+2+2 = 7
        /// ⇒ 10 / 7 = 1.4286; lower is better, default target 5 ⇒ Score = 1. 🔴 Red-proof (compiles): the gap test dropped (every round joins the one before) ⇒ A = one burst of 6, B one of 2, C one of 2 ⇒ 10 / 3 = 3.33 ⇒ red.
        /// </summary>
        [Fact]
        public void FC7_BurstDiscipline_IsTheMeanRoundsPerBurst_OfOneWeaponAtOneFigure_WithinTheGap()
        {
            var (w, me) = EngagementWorld();
            var gun1 = w.Repo.CreateEntity(); var gun2 = w.Repo.CreateEntity();
            var r = Measure(w, me, "BurstDiscipline", () =>
            {
                double t = w.Time;
                var a = Figure(w, 40f, ForceId.Hostile, "A"); var b = Figure(w, 45f, ForceId.Hostile, "B"); var c = Figure(w, 50f, ForceId.Hostile, "C"); var k = Figure(w, 42f, ForceId.Neutral, "K", civilian: true);
                foreach (var d in new[] { 0.10, 0.20, 0.30, 1.00, 1.10, 3.00 }) FigShot(w, me, a, t + d, hit: false, shooter: gun1);
                FigShot(w, me, b, t + 0.10, hit: false, shooter: gun1); FigShot(w, me, b, t + 0.55, hit: false, shooter: gun1);
                FigShot(w, me, c, t + 0.10, hit: false, shooter: gun1); FigShot(w, me, c, t + 0.20, hit: false, shooter: gun2);
                FigShot(w, me, a, t + 3.05, hit: false, shooter: gun1, pending: true);
                FigShot(w, me, k, t + 0.10, hit: true, shooter: gun1); FigShot(w, me, k, t + 0.15, hit: true, shooter: gun1);
            });
            Assert.Equal(10f / 7f, r.Value, 3);
            Assert.Equal(1f, r.Score, 4);
        }

        // ═══ ⭐⭐ FC-S1 (CE-4824; FC-6 / FC-9) — ExposureUsed and ProcedureOrder ═══

        /// <summary>
        /// ExposureUsed = the mean share of each CLOSED exposure window used before the first hit in it (no hit = 1; an OPEN window is not judged; a civilian's windows are not an enemy's). Derived, t = the lane's start: A's windows (t+10, t+14) and (t+20, t+22) — a hit at t+11 in the first
        /// = (11 − 10) / 4 = 0.25; the second has none = 1; B's window (t+30, t+34): a miss at t+31 (no hit) and a hit at t+32 = (32 − 30) / 4 = 0.5; C's window is open (t+40…) with a hit — not judged. Mean = (0.25 + 1 + 0.5) / 3 = 0.58333; lower is better, default target 0.5 ⇒ Score = 0.5 / 0.58333 = 0.85714.
        /// No closed window ⇒ no value. 🔴 Red-proof (compiles): a window with no hit counted 0 instead of 1 ⇒ (0.25 + 0 + 0.5) / 3 = 0.25 ⇒ red.
        /// </summary>
        [Fact]
        public void FC6_ExposureUsed_IsTheMeanShareOfEachClosedWindowUsedBeforeTheHit_NoHitIsOne_AnOpenWindowIsNotJudged()
        {
            var (w, me) = EngagementWorld();
            void Windows(Entity fig, params double[] ft) { foreach (var e in w.Repo.Query().With<EngagementFigure>().Build()) if (w.Repo.GetComponentRO<EngagementFigure>(e).Figure == fig) { ref var row = ref w.Repo.GetComponentRW<EngagementFigure>(e); for (int i = 0; i + 1 < ft.Length + 1; i += 2) { row.UpdateExposure(true, ft[i]); if (i + 1 < ft.Length) row.UpdateExposure(false, ft[i + 1]); } } }
            var r = Measure(w, me, "ExposureUsed", () =>
            {
                double t = w.Time;
                var a = Figure(w, 40f, ForceId.Hostile, "A"); var b = Figure(w, 45f, ForceId.Hostile, "B"); var c = Figure(w, 50f, ForceId.Hostile, "C"); var k = Figure(w, 42f, ForceId.Neutral, "K", civilian: true);
                Windows(a, t + 10, t + 14, t + 20, t + 22); Windows(b, t + 30, t + 34); Windows(c, t + 40); Windows(k, t + 1, t + 2);
                FigShot(w, me, a, t + 11, hit: true); FigShot(w, me, b, t + 31, hit: false); FigShot(w, me, b, t + 32, hit: true); FigShot(w, me, c, t + 41, hit: true);
            });
            Assert.Equal(0.58333f, r.Value, 4);
            Assert.Equal(0.5f / 0.58333f, r.Score, 3);
            var (w2, me2) = EngagementWorld();
            var none = Measure(w2, me2, "ExposureUsed", () => { Figure(w2, 40f, ForceId.Hostile, "A"); });
            Assert.Equal(0f, none.Score, 4); Assert.Contains("no exposure window closed yet", none.Reason.ToString());
        }

        /// <summary>
        /// ProcedureOrder's state machine (FC-9), judged on the FIRST press of each step. Derived with a 3 s self-test: POWER at 10.0 ⇒ the test ends at 13.0. ARM at 12.9 is 0.1 s early ⇒ the step is out of order (ArmEarlyBy 0.1) and stays so when ARM is pressed again at 13.5; FIRE at 14 after an ARM press is in order:
        /// 3 steps taken, 1 bad ⇒ 2 / 3. ARM at 13.0 exactly is in order; ARM before any POWER is bad ("never powered"); FIRE before any ARM is bad; POWER after ARM is bad. 🔴 Red-proof (compiles): the self-test term dropped (<c>now &lt; testEnds</c> ⇒ false) ⇒ the early ARM reads in order ⇒ red.
        /// </summary>
        [Fact]
        public void FC9_ProcedureOrder_JudgesTheFirstPressOfEachStep_AgainstTheSelfTest()
        {
            static void Press(ref ProcedureOrderHost.Block b, double at, params int[] channels) { Span<int> moved = stackalloc int[16]; foreach (var c in channels) moved[c] = 1; ProcedureOrderHost.Step(ref b, moved, at, 3f); }
            var b = new ProcedureOrderHost.Block();
            Press(ref b, 10.0, 0); Press(ref b, 12.9, 1); Press(ref b, 13.5, 1); Press(ref b, 14.0, 2);
            Assert.Equal((3, 1), (ProcedureOrderHost.Taken(b.Flags), ProcedureOrderHost.Bad(b.Flags)));
            Assert.Equal(0.1f, b.ArmEarlyBy, 3);
            Assert.NotEqual(0, b.Flags & ProcedureOrderHost.ArmBad); Assert.Equal(0, b.Flags & ProcedureOrderHost.FireBad);
            var ok = new ProcedureOrderHost.Block(); Press(ref ok, 10.0, 0); Press(ref ok, 13.0, 1); Press(ref ok, 14.0, 2);
            Assert.Equal((3, 0), (ProcedureOrderHost.Taken(ok.Flags), ProcedureOrderHost.Bad(ok.Flags)));
            var unpowered = new ProcedureOrderHost.Block(); Press(ref unpowered, 5.0, 1);
            Assert.NotEqual(0, unpowered.Flags & ProcedureOrderHost.ArmBad);
            var noArm = new ProcedureOrderHost.Block(); Press(ref noArm, 5.0, 0); Press(ref noArm, 9.0, 2);
            Assert.NotEqual(0, noArm.Flags & ProcedureOrderHost.FireBad);
            var late = new ProcedureOrderHost.Block(); Press(ref late, 5.0, 1); Press(ref late, 6.0, 0);
            Assert.NotEqual(0, late.Flags & ProcedureOrderHost.PowerBad);
        }

        /// <summary>
        /// ProcedureOrder through the MEASURE: a man carries a fire-control console (the person-carry branch of <c>DeviceOperators</c>); its recorded press counters move POWER, then ARM on the next evaluation (a few ticks, far under the self-test's 3 s — no device type here, so the unit's 3 s default applies), then FIRE.
        /// Two steps in order of three taken is not it: POWER ok, ARM before the test ended = bad, FIRE after ARM ok ⇒ 2 / 3 = 0.6667; before any press the measure has no value (Score 0) and its reason says so. 🔴 Red-proof (compiles): the press reader replaced by nothing (<c>moved</c> all 0) ⇒ never a value ⇒ red.
        /// </summary>
        [Fact]
        public void FC9_ProcedureOrder_ReadsTheConsolesRecordedPressCounters()
        {
            var (w, me) = EngagementWorld();
            var r = w.Repo;
            foreach (var t in new[] { typeof(Fdp.Toolkit.Behavior.Devices.FireControl), typeof(Fdp.Toolkit.Behavior.Devices.DeviceInput), typeof(Fdp.Toolkit.Behavior.Components.IsEmbarkedTag), typeof(Fdp.Toolkit.Behavior.Components.PassengerBuffer), typeof(Fdp.Toolkit.Behavior.Components.PersonCarrier) }) { }
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.FireControl>()) r.RegisterComponent<Fdp.Toolkit.Behavior.Devices.FireControl>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInput>()) r.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInput>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) r.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) r.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>()) r.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            if (!r.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(me)) { r.AddComponent(me, new Fdp.Toolkit.Behavior.Components.PersonCarrier()); r.AddComponent(me, new Fdp.Toolkit.Behavior.Components.PassengerBuffer()); }
            var console = r.CreateEntity();
            r.AddComponent(console, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            r.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.FireControl());
            r.AddComponent(console, new Fdp.Toolkit.Behavior.Devices.DeviceInput());
            r.AddComponent(console, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = me, Seat = 3 });
            r.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(me).Passengers[3] = console;
            var m = w.Objective("ProcedureOrder", MeasureJson(w, me));
            void PressCh(int ch) { ref var inp = ref r.GetComponentRW<Fdp.Toolkit.Behavior.Devices.DeviceInput>(console); inp.Control.Presses[ch]++; w.Tick(0.1); w.Tick(0.1); }   // 0.2 s per press: ARM lands 0.2 s after POWER, far inside the 3 s self-test
            w.Run(1); w.Tick(); w.Run(1);
            Assert.Equal(0f, w.S(m).Score, 4);                                     // nothing pressed: no value
            Assert.Contains("no procedure step taken yet", w.S(m).Reason.ToString());
            PressCh(0); PressCh(1); PressCh(2);
            Assert.Equal(2f / 3f, w.S(m).Value, 4);
            Assert.Contains("ARM pressed", w.S(m).Reason.ToString());
        }
}
}
