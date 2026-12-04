using System.Numerics;
using System.Text.RegularExpressions;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Interfaces;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Utility;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ rules S4 E-2 / E-3 (📄 docs/DESIGN_Scenario_Rules.md §00.11) — the measures of what the subject's men DID (HitRatio · Count · ReportLatency · TimeTo · Sample), scored by the ONE
    /// <c>ObjectiveRules.Score</c> (<c>lowerIsBetter</c> is its flag), and <c>common.group</c> on the status. Through the real load path, from synthetic events.</summary>
    public sealed partial class ScenarioRulesTests
    {
        private static void Shoot(ObjWorld w, Entity shooter, int n = 1)
        {
            if (!w.Repo.Bus.IsRegistered<WeaponFireIntent>()) w.Repo.Bus.Register<WeaponFireIntent>();
            for (int i = 0; i < n; i++) w.Repo.Bus.Publish(new WeaponFireIntent { Shooter = shooter });
        }

        private static string MeasureJson(ObjWorld w, Entity subject, string extra = "", string common = "")
            => $"{{{Common(w, subject, common)}{extra}}}";

        /// <summary>⭐⭐ <c>CE-4649</c> (BW-11) — ArcheryScore: Σ <c>ArcheryScoring.RingAt</c> over the subject's arrows that struck an archery target: a centre hit (ring 10), a hit 19 cm off (ring 7 - ⭐ B-2: 18 cm is exactly the ring 8 / 7 line, which the arrow's 4 mm RADIUS now touches: the line-cutter rule) and a centre hit struck 0.57 m in front of the target's origin (depth is no miss: ring 10) ⇒ Value 27
        /// over 3 arrows; another archer's arrow, a non-arrow round and a hit on a non-target prop add nothing; no arrow yet ⇒ Value 0, Score 0. ✅ Red-proof: <c>Add</c> counting every shooter's arrows ⇒ 37 ⇒ red.</summary>
        [Fact]
        public void CE4649_ArcheryScore_SumsTheRingsOfTheArrowsThatStruckATarget()
        {
            var w = new ObjWorld();
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(db);
            w.Repo.SetSingletonManaged<ITkbDatabase>(db);
            if (!w.Repo.Bus.IsRegistered<Fdp.Toolkit.Combat.Contracts.DetonationNotification>()) w.Repo.Bus.Register<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            var archer = w.Man(new Vector3(0, 0, 0), ForceId.Friend);
            var rival = w.Man(new Vector3(5, 0, 0), ForceId.Friend);
            var target = w.Man(new Vector3(30, 0, 0), ForceId.Hostile);
            w.Repo.AddComponent(target, new TkbIdentity { TkbType = (TkbTypeId)Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbArcheryTarget });
            var wall = w.Man(new Vector3(40, 0, 0), ForceId.Hostile);   // a prop that is no archery target
            var score = w.Objective("ArcheryScore", MeasureJson(w, archer));
            w.Run(1);
            Assert.Equal(0f, w.S(score).Value); Assert.Equal(0f, w.S(score).Score);   // no arrow yet is not a pass

            void Strike(Entity by, Entity at, float dz, long ammo)
                => w.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Shooter = by, Target = at, HitX = 30f, HitY = 0f, HitZ = 1.0f + dz, Ammo = ammo });
            Strike(archer, target, 0f, Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow);       // ring 10
            Strike(rival, target, 0f, Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow);        // another archer's
            w.Tick();
            Strike(archer, target, 0.19f, Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow);    // ring 7
            Strike(archer, target, 0f, 0);                                                // no munition type: not an arrow
            Strike(archer, wall, 0f, Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow);         // not an archery target
            // a dead-centre arrow that struck the front of the prop 0.57 m before its origin (travelling +Y): the depth is no miss ⇒ ring 10, not 0
            // ⭐ B-2: the face plane is the prop's own — turned to face the archer at -y (its front, local +X, points -y), so the arrow's LINE meets the plane through the origin at the centre
            w.Repo.GetComponentRW<SimTransform>(target).Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);
            w.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Shooter = archer, Target = target, HitX = 30f, HitY = -0.57f, HitZ = 1.0f, TravelY = 1f, Ammo = Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow });
            w.Tick();
            w.Run(1);
            Assert.Equal(27f, w.S(score).Value);
            Assert.Contains("3 arrow", w.S(score).Reason.ToString());
        }

        /// <summary>⭐⭐ <c>CE-4649</c> (BW-11) — the contest's composition: two archers' <c>ArcheryScore</c> under a <c>Points</c> root; the root sums them and a <c>Best</c> over it names the higher (Reason "name — value").</summary>
        [Fact]
        public void CE4649_ArcheryScore_UnderPoints_AndBest_NamesTheWinner()
        {
            var w = new ObjWorld(); w.WithHistory();   // the cadence as the cluster runs it
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(db);
            w.Repo.SetSingletonManaged<ITkbDatabase>(db);
            if (!w.Repo.Bus.IsRegistered<Fdp.Toolkit.Combat.Contracts.DetonationNotification>()) w.Repo.Bus.Register<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            var a1 = w.Man(new Vector3(0, 0, 0), ForceId.Friend); w.Repo.GetComponentRW<EntityInfo>(a1).Name = "Archer 1";
            var a2 = w.Man(new Vector3(5, 0, 0), ForceId.Friend); w.Repo.GetComponentRW<EntityInfo>(a2).Name = "Archer 2";
            var target = w.Man(new Vector3(30, 0, 0), ForceId.Hostile);
            w.Repo.AddComponent(target, new TkbIdentity { TkbType = (TkbTypeId)Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbArcheryTarget });
            var root = w.Objective("Points", $"{{\"common\":{{\"title\":\"Contest\",\"subject\":{w.Net(a1)},\"scored\":false}}}}");
            string Child(Entity who) => $"{{\"common\":{{\"title\":\"Archery score\",\"subject\":{w.Net(who)},\"parent\":{w.Net(root)},\"group\":\"score\"}}}}";
            var s1 = w.Objective("ArcheryScore", Child(a1));
            var s2 = w.Objective("ArcheryScore", Child(a2));
            var best = w.Objective("Best", $"{{\"common\":{{\"title\":\"Best\",\"parent\":{w.Net(root)},\"scored\":false}},\"among\":{w.Net(root)},\"measure\":\"Archery score\",\"min\":1}}");
            w.Run(1);
            void Strike(Entity by, float dz)
                => w.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Shooter = by, Target = target, HitX = 30f, HitY = 0f, HitZ = 1.0f + dz, Ammo = Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow });
            Strike(a1, 0f); Strike(a2, 0.19f);
            w.Tick();
            w.Run(1);
            Assert.Equal(17f, w.S(root).Value);        // 10 + 7
            Assert.Equal("Archer 1 — 10", w.S(best).Reason.ToString());
        }

        /// <summary>⭐⭐ <c>CE-3468</c> — the same contest with the strikes LATE (the rules asleep on their cadence by then, as in the scenario): the root still
        /// sums its children and the Best names the winner — under the parallel brain phase too (the product default).</summary>
        [Fact]
        public void CE3468_ArcheryScore_LateStrikes_TheRootStillSums()
        {
            var w = new ObjWorld(); w.WithHistory();
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(db);
            w.Repo.SetSingletonManaged<ITkbDatabase>(db);
            if (!w.Repo.Bus.IsRegistered<Fdp.Toolkit.Combat.Contracts.DetonationNotification>()) w.Repo.Bus.Register<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            var a1 = w.Man(new Vector3(0, 0, 0), ForceId.Friend); w.Repo.GetComponentRW<EntityInfo>(a1).Name = "Archer 1";
            var a2 = w.Man(new Vector3(5, 0, 0), ForceId.Friend); w.Repo.GetComponentRW<EntityInfo>(a2).Name = "Archer 2";
            var target = w.Man(new Vector3(30, 0, 0), ForceId.Hostile);
            w.Repo.AddComponent(target, new TkbIdentity { TkbType = (TkbTypeId)Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbArcheryTarget });
            var root = w.Objective("Points", $"{{\"common\":{{\"title\":\"Contest\",\"subject\":{w.Net(a1)},\"scored\":false}}}}");
            string Child(Entity who) => $"{{\"common\":{{\"title\":\"Archery score\",\"subject\":{w.Net(who)},\"parent\":{w.Net(root)},\"group\":\"score\"}}}}";
            w.Objective("ArcheryScore", Child(a1));
            w.Objective("ArcheryScore", Child(a2));
            var best = w.Objective("Best", $"{{\"common\":{{\"title\":\"Best\",\"parent\":{w.Net(root)},\"scored\":false}},\"among\":{w.Net(root)},\"measure\":\"Archery score\",\"min\":1}}");
            w.Run(5);
            void Strike(Entity by, float dz)
                => w.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Shooter = by, Target = target, HitX = 30f, HitY = 0f, HitZ = 1.0f + dz, Ammo = Hrot.Core.Tkb.MunitionTkbCatalog.TkbArrow });
            Strike(a1, 0f); Strike(a2, 0.19f);
            w.Tick();
            w.Run(5);
            Strike(a1, 0f);
            w.Tick();
            w.Run(5);
            Assert.Equal(27f, w.S(root).Value);        // 10 + 7 + 10
            Assert.Equal("Archer 1 — 20", w.S(best).Reason.ToString());
        }

        /// <summary>HitRatio — shots by the men ÷ hits on a hostile, per the CE-4155 attribute: <c>last</c> counts a hit whose Source is a man, <c>original</c> one whose OriginalSource is, <c>both</c> either;
        /// a shot by a stranger and a hit on a friend are no part of it; 0 shots ⇒ Value 0, Active, Score 0; default target 0.30. ✅ Red-proof: <c>NoHarmBehavior.Sources</c> returning the
        /// <c>Source</c> for every attribute ⇒ the <c>original</c> ratio is wrong ⇒ red.</summary>
        [Fact]
        public void HitRatio_HitsOverShots_ByAttribute_ZeroShotsScoresZero()
        {
            var w = new ObjWorld();
            var m1 = w.Man(Inside, ForceId.Friend); var m2 = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, m1, m2);
            var stranger = w.Man(Inside, ForceId.Friend); var foe = w.Man(Inside, ForceId.Hostile, health: 100f); var pal = w.Man(Inside, ForceId.Friend, health: 100f);
            var last = w.Objective("HitRatio", MeasureJson(w, squad));
            var orig = w.Objective("HitRatio", MeasureJson(w, squad, ",\"attribute\":\"original\""));
            var both = w.Objective("HitRatio", MeasureJson(w, squad, ",\"attribute\":\"both\""));
            w.Run(1);
            Assert.Equal((ObjectiveRole.Measure, "HitRatio", 0f, 0.30f, ObjectiveState.Active, 0f), (w.S(last).Role, w.S(last).Kind.ToString(), w.S(last).Value, w.S(last).Target, w.S(last).State, w.S(last).Score));

            Shoot(w, m1, 6); Shoot(w, m2, 4); Shoot(w, stranger, 5);              // 10 shots by the men
            w.Harm(foe, m1); w.Harm(foe, m2);                                      // E1, E2: direct
            w.Harm(foe, stranger, original: m1); w.Harm(foe, stranger, original: m2);   // E3, E3b: rethrown by a stranger, started by a man
            w.Harm(foe, m1, original: stranger);                                   // E4: a man's, started by a stranger
            w.Harm(foe, stranger);                                                 // a stranger's: nobody's
            w.Harm(pal, m1);                                                       // on a friend: no hit
            w.Tick();
            Assert.Equal(0.3f, w.S(last).Value, 3);    // E1 E2 E4
            Assert.Equal(0.4f, w.S(orig).Value, 3);    // E1 E2 E3 E3b
            Assert.Equal(0.5f, w.S(both).Value, 3);    // all five
            Assert.Equal(1f, w.S(last).Score, 3);      // 0.3 of 0.3
            Assert.Equal("3 hits / 10 shots", w.S(last).Reason.ToString());
        }

        private static (Entity Squad, Entity M, Entity Foe, Entity Pal, Entity Civ) FireWorld(ObjWorld w)
        {
            var m = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, m);
            return (squad, m, w.Man(Inside, ForceId.Hostile, health: 10f), w.Man(Inside, ForceId.Friend, health: 10f), w.Man(Inside, ForceId.Neutral, health: 10f));
        }

        /// <summary>Count — shots · hits · kills (a hostile out of the fight after a man's hit, once; a corpse shot again is no second kill) · fratricide (a hit on his own side, not himself) · civiliansHarmed ·
        /// reports (from the subject or anyone under it). fratricide / civiliansHarmed are lower-is-better, Target 0 (one is score 0, none score 1); the others higher-is-better against <c>target</c>.</summary>
        [Fact]
        public void Count_EveryWhat_FromEvents_FaultsAreLowerIsBetter()
        {
            var w = new ObjWorld();
            var (squad, m, foe, pal, civ) = FireWorld(w);
            var other = w.Man(Inside, ForceId.Friend);
            var c = new System.Collections.Generic.Dictionary<string, Entity>();
            foreach (var what in new[] { "shots", "hits", "kills", "fratricide", "civiliansHarmed", "reports" })
                c[what] = w.Objective("Count", MeasureJson(w, squad, $",\"what\":\"{what}\",\"target\":4"));
            w.Run(1);
            Assert.Equal((0f, 1f, 0f), (w.S(c["fratricide"]).Value, w.S(c["fratricide"]).Score, w.S(c["fratricide"]).Target));   // nothing yet: no fault, full score
            Assert.Equal(0f, w.S(c["kills"]).Score);

            Shoot(w, m, 3); Shoot(w, other, 2);
            w.Harm(foe, m); w.Harm(pal, m); w.Harm(pal, other); w.Harm(civ, m); w.Harm(m, m);   // a hit · a friend · NOT a man's · a civilian · himself
            if (!w.Repo.Bus.IsRegisteredManaged<SquadReportNotification>()) w.Repo.Bus.RegisterManaged<SquadReportNotification>();
            w.Repo.Bus.PublishManaged(new SquadReportNotification { FromUnit = squad, SentAt = (SimInstant)10 });
            w.Repo.Bus.PublishManaged(new SquadReportNotification { FromUnit = other, SentAt = (SimInstant)10 });
            w.Tick();
            Assert.Equal((3f, 1f, 0f, 1f, 1f, 1f), (w.S(c["shots"]).Value, w.S(c["hits"]).Value, w.S(c["kills"]).Value, w.S(c["fratricide"]).Value, w.S(c["civiliansHarmed"]).Value, w.S(c["reports"]).Value));
            Assert.Equal(0.75f, w.S(c["shots"]).Score, 3);                       // 3 of 4
            Assert.Equal(0f, w.S(c["fratricide"]).Score);                          // one fault ⇒ target 0 / value 1 = 0
            Assert.Equal(0f, w.S(c["civiliansHarmed"]).Score);

            w.Kill(foe, m);                                                        // the hostile goes down, by m's hit
            w.Tick();
            Assert.Equal(1f, w.S(c["kills"]).Value);
            w.Harm(foe, m); w.Tick();                                              // a corpse shot again
            Assert.Equal(1f, w.S(c["kills"]).Value);
            Assert.Equal(2f, w.S(c["hits"]).Value);
        }

        /// <summary>ReportLatency — the mean of SentAt − ObservedAt of the subject's reports so far, lower is better against 60 s: none ⇒ Score 0; mean 60 ⇒ 1; mean 80 ⇒ 0.75; another unit's report is ignored.</summary>
        [Fact]
        public void ReportLatency_MeanOfTheSubjectsReports_LowerIsBetter()
        {
            var w = new ObjWorld();
            var (squad, _, _, _, _) = FireWorld(w);
            var stranger = w.Squad(ForceId.Friend);
            var rl = w.Objective("ReportLatency", MeasureJson(w, squad));
            w.Run(1);
            Assert.Equal((0f, 60f, 0f), (w.S(rl).Value, w.S(rl).Target, w.S(rl).Score));   // nothing reported yet is not a pass
            if (!w.Repo.Bus.IsRegisteredManaged<SquadReportNotification>()) w.Repo.Bus.RegisterManaged<SquadReportNotification>();
            void Report(Entity from, double sent, double observed) => w.Repo.Bus.PublishManaged(new SquadReportNotification { FromUnit = from, SentAt = (SimInstant)sent, Report = new CommandReport { ObservedAt = (Fdp.Core.SimInstant)observed } });
            Report(squad, 100, 70); Report(squad, 200, 110); Report(stranger, 300, 0);
            w.Tick();
            Assert.Equal(60f, w.S(rl).Value, 3);       // (30 + 90) / 2
            Assert.Equal(1f, w.S(rl).Score);
            Report(squad, 300, 180);                   // +120 ⇒ mean 80
            w.Tick();
            Assert.Equal(80f, w.S(rl).Value, 3);
            Assert.Equal(0.75f, w.S(rl).Score, 3);
        }

        /// <summary>The scorer — lowerIsBetter is ONE flag of <c>ObjectiveRules.Score</c>, and a Counter (a pool, higher-is-better by construction) never asks for it: a Counter at 7 of 10 scores 0.7.
        /// ✅ Red-proof: <c>CounterBehavior</c> writing its score with lowerIsBetter ⇒ 1 ⇒ red.</summary>
        [Fact]
        public void LowerIsBetter_DoesNotChangeACountersScore()
        {
            var w = new ObjWorld();
            var pool = w.Objective("Counter", CounterJson(10, "", ""));
            w.Run(1);
            var s = w.S(pool);
            s.Value = 7f;
            Assert.Equal(0.7f, ObjectiveRules.Score(in s), 3);
            Assert.Equal(1f, ObjectiveRules.Score(in s, lowerIsBetter: true));     // the same numbers, the other way
            w.Repo.GetComponentRW<ObjectiveStatus>(pool).Value = 7f;
            w.Tick();
            Assert.Equal(0.7f, w.S(pool).Score, 3);
        }

        /// <summary>TimeTo — Value = the scenario time the objective became Achieved, lower is better against <c>target</c>; before then (and when it Failed) Value = now and Score 0.</summary>
        [Fact]
        public void TimeTo_AchievedTime_LowerIsBetter_NeverIsScoreZero()
        {
            var w = new ObjWorld();
            var man = w.Man(Outside, ForceId.Friend); var squad = w.Squad(ForceId.Friend, man);
            var reach = w.Objective("ReachArea", $"{{{Common(w, squad)},\"area\":{Circle0},\"minMen\":1}}");
            var doomed = w.Objective("ReachArea", $"{{{Common(w, squad, ",\"deadlineSeconds\":3")},\"area\":{{\"circle\":{{\"center\":[500,500,0],\"radius\":1}}}},\"minMen\":1}}");
            string TimeTo(Entity obj, float target) => $"{{{NoSubject.Replace("}", ",\"subject\":" + w.Net(squad) + "}")},\"objective\":{w.Net(obj)},\"target\":{target}}}";
            var roomy = w.Objective("TimeTo", TimeTo(reach, 10f)); var tight = w.Objective("TimeTo", TimeTo(reach, 2f)); var never = w.Objective("TimeTo", TimeTo(doomed, 10f));
            w.Run(2);
            Assert.Equal((0f, "not achieved yet"), (w.S(roomy).Score, w.S(roomy).Reason.ToString()));
            Assert.Equal(w.Time, w.S(roomy).Value, 3);                           // the time so far
            w.Move(man, Inside);
            w.Run(1);
            Assert.Equal(ObjectiveState.Achieved, w.S(reach).State);
            double at = w.S(reach).ChangedAt;
            Assert.Equal((float)at, w.S(roomy).Value);
            Assert.Equal(1f, w.S(roomy).Score);                                  // at ≤ 10
            Assert.Equal(2f / (float)at, w.S(tight).Score, 3);                   // 2 / at
            w.Run(5);
            Assert.Equal((float)at, w.S(roomy).Value);                           // frozen
            Assert.Equal(ObjectiveState.Failed, w.S(doomed).State);
            Assert.Equal((0f, (float)w.Time), (w.S(never).Score, w.S(never).Value));
        }

        /// <summary>Sample — a registered [UtilityInput] read on the subject through the utility reader store: mean · max · timeAbove over the ticks; an unregistered input reads nothing (Score 0, the reason
        /// says so); lowerIsBetter scores a stress-like input.</summary>
        [Fact]
        public void Sample_ReadsARegisteredInput_MeanMaxTimeAbove_AndLowerIsBetter()
        {
            StandardInputs.RegisterAll();
            var w = new ObjWorld();
            var man = w.Man(Inside, ForceId.Friend, health: 10f);
            string Json(string agg, string extra = "") => MeasureJson(w, man, $",\"input\":\"HealthFraction\",\"aggregate\":\"{agg}\",\"threshold\":0.5{extra}");
            var mean = w.Objective("Sample", Json("mean")); var max = w.Objective("Sample", Json("max")); var above = w.Objective("Sample", Json("timeAbove"));
            var lowOk = w.Objective("Sample", Json("max", ",\"lowerIsBetter\":true,\"target\":1"));
            var ghost = w.Objective("Sample", MeasureJson(w, man, ",\"input\":\"NoSuchInputAnywhere\",\"aggregate\":\"mean\""));
            w.Run(2);                                                            // full health: fraction 1
            int a = Readings(w, mean);
            w.Repo.GetComponentRW<Health>(man).Current = 0f;                     // fraction 0
            w.Run(2);
            int total = Readings(w, mean);
            Assert.Equal((float)a / total, w.S(mean).Value, 3);
            Assert.Equal(1f, w.S(max).Value);
            Assert.Equal((a - 1) * 0.5f, w.S(above).Value, 3);                   // the first reading has no dt
            Assert.Equal(1f, w.S(lowOk).Score);                                  // max 1 ≤ target 1
            Assert.Equal((0f, 0f), (w.S(ghost).Value, w.S(ghost).Score));
            Assert.Contains("no reading of 'NoSuchInputAnywhere'", w.S(ghost).Reason.ToString());
        }

        /// <summary>An input's id: FNV-1a 32 of its name, low 16 bits (the registry's own rule — <c>UtilityIdHash</c> is internal to the toolkit).</summary>
        private static ushort InputId(string name)
        {
            uint h = 0x811C9DC5;
            foreach (byte c in System.Text.Encoding.UTF8.GetBytes(name)) { h ^= c; h *= 0x01000193; }
            return (ushort)(h & 0xFFFF);
        }

        /// <summary>⭐ CE-2512 — a test input that reads the subject's health fraction until the subject's Health drops to zero, then NaN (does not apply).</summary>
        private static float HealthOrNotApplicable(in Fdp.Toolkit.Utility.UtilityInputCtx ctx)
        {
            if (!ctx.Repo.HasComponent<Health>(ctx.Self)) return 0f;
            var h = ctx.Repo.GetComponentRO<Health>(ctx.Self);
            return h.Current <= 0f ? float.NaN : h.Current / h.Max;
        }

        /// <summary>⭐ CE-2512 (drone DR-8) — <c>Sample</c>'s <c>min</c> aggregate (a margin: the lowest reading), and an input reading NaN makes the measure NOT APPLICABLE: Skipped (never
        /// Failed — excluded from every aggregate), its reason <c>n/a …</c>, and it stays so. 🔴 Red-proof (compiles): NaN read as a number ⇒ Active ⇒ red.</summary>
        [Fact]
        public unsafe void CE2512_Sample_Min_AndANaNReading_IsNotApplicable_Skipped()
        {
            StandardInputs.RegisterAll();
            UtilityInputReaderStore.Register(InputId("TestHealthOrNA"), &HealthOrNotApplicable);
            var w = new ObjWorld();
            var man = w.Man(Inside, ForceId.Friend, health: 10f);
            var min = w.Objective("Sample", MeasureJson(w, man, ",\"input\":\"HealthFraction\",\"aggregate\":\"min\""));
            var na = w.Objective("Sample", MeasureJson(w, man, ",\"input\":\"TestHealthOrNA\",\"aggregate\":\"min\",\"target\":0.2"));
            w.Run(2);
            w.Repo.GetComponentRW<Health>(man).Current = 4f;   // 0.4
            w.Run(2);
            w.Repo.GetComponentRW<Health>(man).Current = 7f;   // 0.7 — the minimum stays 0.4
            w.Run(2);
            Assert.Equal(0.4f, w.S(min).Value, 3);
            Assert.Equal(ObjectiveState.Active, w.S(na).State);
            w.Repo.GetComponentRW<Health>(man).Current = 0f;   // NaN: does not apply
            w.Run(1);
            Assert.Equal(ObjectiveState.Skipped, w.S(na).State);
            Assert.StartsWith("n/a", w.S(na).Reason.ToString());
            w.Repo.GetComponentRW<Health>(man).Current = 9f;   // sticky
            w.Run(1);
            Assert.Equal(ObjectiveState.Skipped, w.S(na).State);
        }

        /// <summary>
        /// ⭐ CE-2519 (drone §9.2c DC-7 / DC-14) — <c>RouteAdherence</c>: the mean horizontal distance of the NAMED drone (a kit names its own — the man operates nothing here) from the
        /// route ENTITY's polyline, while it flies and no malfunction is live; time outside the corridor counts. On the route ⇒ ≈ 0; a leg flown 15 m off (corridor 10) raises the mean and
        /// counts corridor time; on the ground nothing is sampled; not flown ⇒ Score 0. 🔴 Red-proof (compiles): the polyline distance taken to the FIRST waypoint only ⇒ the on-route
        /// leg reads far off ⇒ red.
        /// </summary>
        [Fact]
        public void CE2519_RouteAdherence_TheMeanDistanceFromTheRouteWhileFlying()
        {
            var w = new ObjWorld();
            var man = w.Man(Inside, ForceId.Friend, health: 10f);
            var drone = w.Man(new Vector3(0f, 0f, 20f), ForceId.Friend);   // a body with a position: the drone
            w.Repo.AddComponent(drone, new Fdp.Toolkit.Motion.FlightState { Airborne = 0 });
            w.Repo.AddComponent(drone, new Fdp.Toolkit.Motion.DroneLink { Phase = Fdp.Toolkit.Motion.PilotPhase.Grounded });
            var route = w.Repo.CreateEntity();
            w.Repo.AddComponent(route, new NetworkIdentity { Value = 7700 });
            w.Repo.SetManagedComponent(route, new Hrot.Map.Common.Components.RoutePlan
            {
                Waypoints = new[]
                {
                    new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(0f, 0f, 20f) },
                    new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(0f, 100f, 20f) },
                    new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(100f, 100f, 20f) },
                },
            });
            var m = w.Objective("RouteAdherence", MeasureJson(w, man, $",\"route\":7700,\"drone\":{w.Net(drone)},\"corridor\":10,\"target\":5"));
            w.Run(2);
            Assert.Equal(0f, w.S(m).Score);   // not flown is no pass
            Assert.Contains("not flown yet", w.S(m).Reason.ToString());

            void Fly(Vector3 at) { w.Repo.GetComponentRW<SimTransform>(drone).Position = at; }
            w.Repo.GetComponentRW<Fdp.Toolkit.Motion.FlightState>(drone).Airborne = 1;
            w.Repo.GetComponentRW<Fdp.Toolkit.Motion.DroneLink>(drone).Phase = Fdp.Toolkit.Motion.PilotPhase.Manual;
            for (int y = 10; y <= 90; y += 10) { Fly(new Vector3(0f, y, 20f)); w.Run(0.5); }   // up the first leg, ON the route
            Assert.InRange(w.S(m).Value, 0f, 0.01f);
            Assert.Equal(1f, w.S(m).Score, 3);
            for (int x = 10; x <= 90; x += 10) { Fly(new Vector3(x, 115f, 20f)); w.Run(0.5); }   // the second leg 15 m off
            Assert.InRange(w.S(m).Value, 5f, 10f);   // half the flown time 15 m off ⇒ ≈ 7.5 m
            Assert.Contains("outside the corridor", w.S(m).Reason.ToString());
            Assert.DoesNotContain(" 0 s outside", w.S(m).Reason.ToString());
            Assert.True(w.S(m).Score < 1f);

            float before = w.S(m).Value;   // grounded: nothing is sampled however far it is
            w.Repo.GetComponentRW<Fdp.Toolkit.Motion.FlightState>(drone).Airborne = 0;
            Fly(new Vector3(500f, 500f, 0f)); w.Run(2);
            Assert.Equal(before, w.S(m).Value, 3);
        }

        private static int Readings(ObjWorld w, Entity e) => int.Parse(Regex.Match(w.S(e).Reason.ToString(), @"over (\d+) reading").Groups[1].Value);

        /// <summary>group — <c>common.group</c> reaches the status (and is trimmed by FixedString32); none = empty.</summary>
        [Fact]
        public void Group_FromTheCommonBlock_ReachesTheStatus()
        {
            var w = new ObjWorld();
            var a = w.Objective("Counter", $"{{\"common\":{{\"title\":\"T\",\"group\":\"fire\"}},\"start\":1}}");
            var b = w.Objective("Counter", CounterJson(1));
            w.Run(1);
            Assert.Equal(("fire", ""), (w.S(a).Group.ToString(), w.S(b).Group.ToString()));
        }

        /// <summary>A tree of measures closes by its score — the root is WeightedMean over a measure child that never ends by itself; once the exercise closed (the measure's value frozen) the root is
        /// Achieved at score ≥ pass, not "Failed: not achieved by the end". ✅ Red-proof: the <c>Measure &amp;&amp; Closed</c> clause removed from <c>ObjectiveChildren.Of</c> ⇒ Failed ⇒ red.</summary>
        [Fact]
        public void ATreeOfMeasures_ClosesByItsScore()
        {
            var w = new ObjWorld();
            var root = w.Objective("WeightedMean", $"{{{NoSubject}}}");
            var m = w.Objective("Counter", $"{{\"common\":{{\"title\":\"T\",\"parent\":{w.Net(root)}}},\"start\":10}}");
            w.Run(2);
            Assert.Equal(ObjectiveState.Active, w.S(root).State);
            Assert.Equal(1f, w.S(root).Score, 3);
            w.Environment();
            var src = Cond(w);
            Fire(w, src, Do(Step("EndExercise", "{\"reason\":\"done\"}")));
            Flip(w, src, true);
            w.Run(4);
            Assert.Equal((byte)1, w.S(m).Closed);
            Assert.Equal(ObjectiveState.Achieved, w.S(root).State);
        }

        /// <summary>⭐ rules S4 ② — a pass mark on EVERY status (GO / NO-GO = <c>Score ≥ Pass</c>), written in one place (<c>ObjectiveRules.PassOf</c>) through the real load path:
        /// a measure 1 (its target met), a Counter 0 (a pool, no verdict), an ordinary objective 1, <c>AllMustPass</c> 1, <c>WeightedMean</c> 0.6 / its <c>passScore</c> (<c>Target</c> keeps the same number),
        /// <c>MemberEvaluation</c> 0.6; an authored <c>common.pass</c> wins on a measure. ✅ Red-proof: the measure default of <c>PassOf</c> changed to 0.5 ⇒ red.</summary>
        [Fact]
        public void Pass_OnEveryKind_OneDefaultEach_AnAuthoredPassWins()
        {
            var w = new ObjWorld();
            var m = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, m);
            var measure = w.Objective("Count", MeasureJson(w, squad, ",\"what\":\"shots\",\"target\":4"));
            var authored = w.Objective("Count", MeasureJson(w, squad, ",\"what\":\"shots\",\"target\":4", ",\"pass\":0.75"));
            var pool = w.Objective("Counter", CounterJson(10, "", ""));
            var reach = w.Objective("ReachArea", $"{{{Common(w, squad)},\"area\":{Circle0}}}");
            var all = w.Objective("AllMustPass", $"{{{NoSubject}}}");
            var mean = w.Objective("WeightedMean", $"{{{NoSubject}}}");
            var meanAuthored = w.Objective("WeightedMean", $"{{{NoSubject},\"passScore\":0.8}}");
            w.Run(1);
            Assert.Equal(1f, w.S(measure).Pass);
            Assert.Equal(0.75f, w.S(authored).Pass);
            Assert.Equal(0f, w.S(pool).Pass);
            Assert.Equal(1f, w.S(reach).Pass);
            Assert.Equal(1f, w.S(all).Pass);
            Assert.Equal(0.6f, w.S(mean).Pass);
            Assert.Equal(0.8f, w.S(meanAuthored).Pass);
            Assert.Equal(0.8f, w.S(meanAuthored).Target);   // Target keeps the number it had
            Shoot(w, m, 3); w.Tick();
            Assert.Equal(0.75f, w.S(measure).Score, 3);
            Assert.False(w.S(measure).Score >= w.S(measure).Pass);   // 3 of 4 shots: NO-GO at the default pass 1
            Assert.True(w.S(authored).Score >= w.S(authored).Pass);   // GO at the authored 0.75
        }

        /// <summary>⭐ rules S4 ⑥ — <c>Count assists</c>: a hostile the subject's man hit and somebody else finished counts ONCE, when he goes down within <c>assistSeconds</c> of the subject's last hit;
        /// not a kill (the killer's own victim is no assist), not after the window, never for a stranger's victim. ✅ Red-proof: the window test removed from <c>MeasureEvidence</c> ⇒ the late one counts ⇒ red.</summary>
        [Fact]
        public void Count_Assists_TheKillBySomebodyElse_OnceAndInsideTheWindow()
        {
            var w = new ObjWorld();
            var m = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, m);
            var buddy = w.Man(Inside, ForceId.Friend);                                  // not of the subject
            var quick = w.Man(Inside, ForceId.Hostile, health: 10f);                    // hit by m, finished by buddy in time: an assist
            var slow = w.Man(Inside, ForceId.Hostile, health: 10f);                     // hit by m, finished by buddy long after: none
            var mine = w.Man(Inside, ForceId.Hostile, health: 10f);                     // m's own kill: a kill, not an assist
            var theirs = w.Man(Inside, ForceId.Hostile, health: 10f);                   // only buddy hit him: nobody's assist
            var assists = w.Objective("Count", MeasureJson(w, squad, ",\"what\":\"assists\",\"target\":3"));
            var kills = w.Objective("Count", MeasureJson(w, squad, ",\"what\":\"kills\",\"target\":3"));
            w.Run(1);
            w.Harm(quick, m); w.Harm(slow, m); w.Harm(mine, m); w.Harm(theirs, buddy);
            w.Tick();
            w.Harm(quick, buddy); w.Harm(slow, buddy); w.Tick();                        // buddy's harm supersedes m's credit
            w.Kill(quick, buddy); w.Kill(mine, m); w.Kill(theirs, buddy);
            w.Tick();
            Assert.Equal((1f, 1f), (w.S(assists).Value, w.S(kills).Value));              // quick = assist, mine = kill
            w.Harm(quick, buddy); w.Tick();                                              // a corpse shot again: still one
            Assert.Equal(1f, w.S(assists).Value);
            w.Run(12);                                                                  // past the 10 s window
            w.Kill(slow, buddy); w.Tick();
            Assert.Equal((1f, 1f), (w.S(assists).Value, w.S(kills).Value));              // too late: not an assist, and not m's kill either
        }

        /// <summary>⭐ <c>CE-3364</c> — ONE kill authority: two men of one side, each with his own <c>Count kills</c> measure. A downs a hostile; B then shoots the corpse ⇒ A has 1 kill, B 0 (the credit is the
        /// <c>ManDownedEvent</c> of the hit that did it, never "a hit, then he is down"); the corpse shot by A again is no second kill; a rethrown round credits by <c>attribute</c>.
        /// ✅ Red-proof: kills credited from the <c>DamageAssessedEvent</c> + the victim's health instead ⇒ B's corpse hit is his kill ⇒ red.</summary>
        [Fact]
        public void CE3364_AKillIsCreditedToTheHitThatDownedHim_NotToASecondManShootingTheCorpse()
        {
            var w = new ObjWorld();
            var a = w.Man(Inside, ForceId.Friend); var b = w.Man(Inside, ForceId.Friend);
            var sa = w.Squad(ForceId.Friend, a); var sb = w.Squad(ForceId.Friend, b);
            var foe = w.Man(Inside, ForceId.Hostile, health: 10f);
            var ka = w.Objective("Count", MeasureJson(w, sa, ",\"what\":\"kills\",\"target\":3"));
            var kb = w.Objective("Count", MeasureJson(w, sb, ",\"what\":\"kills\",\"target\":3"));
            w.Run(1);
            w.Harm(foe, a); w.Kill(foe, a); w.Tick();                    // A's hit downs him
            w.Harm(foe, b); w.Tick();                                    // B shoots the corpse
            w.Harm(foe, a); w.Tick();                                    // …and A does again
            Assert.Equal((1f, 0f), (w.S(ka).Value, w.S(kb).Value));
        }

        /// <summary>⭐⭐ <c>CE-3364</c> D5 — a downing that ARRIVED over <c>dtManDowned</c> (<c>IsRemote</c>; the Health owner is another Brain node, so no Health was applied HERE) is a kill for the
        /// measure on THIS node, counted ONCE however many frames later it is read; a downing raised here counts once too. The own-sample echo is dropped by the ingress (ManDownedWireTests), so a
        /// node never sees one downing twice. ✅ Red-proof: the measure skipping <c>IsRemote</c> events ⇒ the remote kill is lost ⇒ red.</summary>
        [Fact]
        public void CE3364_ARemoteDowning_IsAKillOnThisNode_OnceOnly()
        {
            var w = new ObjWorld();
            var a = w.Man(Inside, ForceId.Friend);
            var sa = w.Squad(ForceId.Friend, a);
            var foe = w.Man(Inside, ForceId.Hostile, health: 10f);
            var ka = w.Objective("Count", MeasureJson(w, sa, ",\"what\":\"kills\",\"target\":3"));
            w.Run(1);
            w.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Events.ManDownedEvent { Victim = foe, Source = a, State = Fdp.Toolkit.Combat.InjuryState.Dead, VictimSide = ForceId.Hostile, IsRemote = true });
            w.Tick();
            w.Tick(); w.Tick();
            Assert.Equal(1f, w.S(ka).Value);
        }

        /// <summary>The exercise ends (EndExercise): every measure is closed — its value frozen.</summary>
        private static void CloseExercise(ObjWorld w)
        {
            w.Environment();
            var src = Cond(w);
            Fire(w, src, Do(Step("EndExercise", "{\"reason\":\"done\"}")));
            Flip(w, src, true);
            w.Run(4);
        }

        private static (Entity Root, Entity Measure, Entity Squad, Entity Man, Entity Pal) RequiredFratricide(ObjWorld w, bool required, string rootKind = "WeightedMean")
        {
            var (squad, m, _, pal, _) = FireWorld(w);
            var root = w.Objective(rootKind, $"{{{NoSubject}}}");
            var req = required ? ",\"required\":true" : "";
            var measure = w.Objective("Count", $"{{\"common\":{{\"title\":\"No fratricide\",\"subject\":{w.Net(squad)},\"parent\":{w.Net(root)}{req}}},\"what\":\"fratricide\",\"target\":0}}");
            w.Run(2);
            return (root, measure, squad, m, pal);
        }

        /// <summary>⭐ CE-2378 — a REQUIRED measure that the exercise closed below its pass fails its parent (one clause beside SR-117's required-Skipped): a required Count fratricide
        /// (target 0) with one fratricide ⇒ the evaluation's <c>WeightedMean</c> is Failed "required 'No fratricide' failed"; the measure's own state is untouched (a number, not a verdict).
        /// ✅ Red-proof: the <c>Required</c> guard removed ⇒ the not-required rail's parent fails for the same reason ⇒ red; the <c>Closed</c> guard removed ⇒ the before-the-close rail ⇒ red.</summary>
        [Fact]
        public void CE2378_ARequiredMeasure_ClosedBelowItsPass_FailsItsParent_ItsOwnStateUnchanged()
        {
            var w = new ObjWorld();
            var (root, measure, _, m, pal) = RequiredFratricide(w, required: true);
            w.Harm(pal, m); w.Tick();
            Assert.Equal(0f, w.S(measure).Score);
            var before = w.S(measure).State;
            CloseExercise(w);
            Assert.Equal((byte)1, w.S(measure).Closed);
            Assert.Equal(ObjectiveState.Failed, w.S(root).State);
            Assert.Contains("required 'No fratricide' failed", w.S(root).Reason.ToString());
            Assert.Equal(before, w.S(measure).State);                       // the measure itself is no verdict
        }

        /// <summary>CE-2378 — not required ⇒ the measure only moves the parent's score (no "required … failed"); a required measure that meets its pass ⇒ no failure.</summary>
        [Fact]
        public void CE2378_NotRequired_OnlyTheScore_AndARequiredOneMeetingItsPass_NoFailure()
        {
            var w1 = new ObjWorld();
            var (root1, _, _, m1, pal1) = RequiredFratricide(w1, required: false);
            w1.Harm(pal1, m1); w1.Tick();
            CloseExercise(w1);
            Assert.DoesNotContain("required", w1.S(root1).Reason.ToString());      // the mean's own verdict (score 0 of 0.60), not the required rule

            var wa = new ObjWorld();                                               // AllMustPass counts ANY failed child — a not-required measure is none (the Required guard)
            var (rootA, _, _, ma, pala) = RequiredFratricide(wa, required: false, "AllMustPass");
            wa.Harm(pala, ma); wa.Tick();
            CloseExercise(wa);
            Assert.DoesNotContain("No fratricide", wa.S(rootA).Reason.ToString());   // a not-required measure is no failed child (the close may still end the root "not achieved")

            var w2 = new ObjWorld();
            var (root2, measure2, _, _, _) = RequiredFratricide(w2, required: true);   // no fratricide: score 1 = its pass
            CloseExercise(w2);
            Assert.Equal(1f, w2.S(measure2).Score);
            Assert.Equal(ObjectiveState.Achieved, w2.S(root2).State);
        }

        /// <summary>CE-2378 — BEFORE the close the exercise is still running: a required measure below its pass fails nothing yet (the number may still recover); and a required <c>Counter</c> (Pass 0, a pool
        /// that gives no verdict) never fails its parent.</summary>
        [Fact]
        public void CE2378_BeforeTheClose_NoFailure_AndACounterNeverFails()
        {
            var w = new ObjWorld();
            var (root, _, _, m, pal) = RequiredFratricide(w, required: true);
            w.Harm(pal, m); w.Tick(); w.Run(2);
            Assert.NotEqual(ObjectiveState.Failed, w.S(root).State);
            Assert.DoesNotContain("required", w.S(root).Reason.ToString());

            var w2 = new ObjWorld();
            var root2 = w2.Objective("WeightedMean", $"{{{NoSubject}}}");
            var counter = w2.Objective("Counter", $"{{\"common\":{{\"title\":\"Pool\",\"parent\":{w2.Net(root2)},\"required\":true}},\"start\":0}}");
            w2.Run(2);
            CloseExercise(w2);
            Assert.Equal((byte)1, w2.S(counter).Closed);
            Assert.Equal(0f, w2.S(counter).Pass);
            Assert.DoesNotContain("required", w2.S(root2).Reason.ToString());
        }
    }
}
