using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Xunit;

namespace Fdp.Toolkits.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; docs/designs/training/DESIGN_Marksmanship_Training.md §19 CH2-2) — <see cref="CourseSystem"/> over real <see cref="TargetMechanismSystem"/>: the rows run in their order, each writes ONE exposure into its target's mechanism from now and rises the same tick; the next row starts its <c>Start</c> seconds AFTER the previous target is down
    /// (a strike or its hold running out); <c>Shuffle</c> permutes each group's rows among the group's slots by the recorded <c>Seed</c> (repeatable, no shared Random); <see cref="CourseProgress.Done"/> after the last; a target that is gone is skipped; 0 B per steady tick.
    /// 🔴 Red-proof (compiles): the exposure's <c>Origin</c> left unwritten (a stale origin) ⇒ the row never rises in <see cref="TheRows_RunInOrder_EachOneExposureFromNow_TheNextStartsAfterThePreviousFalls_DoneAfterTheLast"/>.
    /// </summary>
    public sealed class CourseSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly NetworkEntityMap _map = new();
        private readonly CourseSystem _course = new();
        private readonly TargetMechanismSystem _mech = new();
        private double _now;

        public CourseSystemTests()
        {
            _w.RegisterComponent<TargetMechanism>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<CourseProgress>();
            _w.RegisterManagedComponent<CourseDefinition>();
            _w.Bus.Register<DetonationNotification>();
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 0.1f });
            _w.SetSingletonManaged(_map);
        }

        public void Dispose() => _w.Dispose();

        private Entity Target(int net, byte falls = 1)
        {
            var t = _w.CreateEntity();
            _w.AddComponent(t, new TargetMechanism { Kind = TargetMechanism.PopUp, FallsWhenHit = falls });   // authored: a pop-up that is down, no exposures of its own
            _w.AddComponent(t, new NetworkIdentity { Value = net });
            _map.Register(net, t);
            return t;
        }

        private Entity Course(CourseDefinition def)
        {
            var c = _w.CreateEntity();
            _w.AddComponent(c, new CourseProgress());
            _w.SetManagedComponent(c, def);
            return c;
        }

        private static CourseRow Row(int net, float start, float up, int group = 0, bool falls = true) => new() { Target = new EntityLink(new EntityRef(net)), Start = start, Up = up, Group = group, FallsWhenHit = falls };

        private void Step(double dt = 0.1d)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            _w.Bus.SwapBuffers();
            _course.Execute(_w, (float)dt);
            _mech.Execute(_w, (float)dt);
        }

        private void RunTo(double t) { while (_now < t - 1e-9) Step(); }

        private CourseProgress P(Entity c) => _w.GetComponentRO<CourseProgress>(c);
        private TargetMechanism M(Entity t) => _w.GetComponentRO<TargetMechanism>(t);

        [Fact]
        public void TheRows_RunInOrder_EachOneExposureFromNow_TheNextStartsAfterThePreviousFalls_DoneAfterTheLast()
        {
            var a = Target(1); var b = Target(2); var c = Target(3);
            var course = Course(new CourseDefinition { Rows = new[] { Row(1, 2f, 4f), Row(2, 1f, 4f), Row(3, 0f, 3f) } });
            Step();                                                                  // the first tick builds the order
            Assert.Equal(1, P(course).Built); Assert.Equal(0, M(a).Up);
            RunTo(1.9); Assert.Equal(0, M(a).Up);                                    // row 1 starts 2 s after the course began
            RunTo(2.3); Assert.Equal(1, M(a).Up); Assert.Equal(1u, M(a).Exposure);   // …and rises in the same tick the course wrote it
            Assert.Equal(0, M(b).Up);
            _w.Bus.Publish(new DetonationNotification { Target = a });               // a strike: it falls (FallsWhenHit)
            Step(); Step();
            Assert.Equal(0, M(a).Up); Assert.Equal(CourseProgress.DownByHit, P(course).State[0]);
            double fell = _now;
            RunTo(fell + 0.8); Assert.Equal(0, M(b).Up);                              // the next waits its Start AFTER the previous fell
            RunTo(fell + 1.4); Assert.Equal(1, M(b).Up);
            RunTo(fell + 1.4 + 4.3);                                                  // nobody hits it: its hold runs out
            Assert.Equal(0, M(b).Up); Assert.Equal(CourseProgress.DownByTimeout, P(course).State[1]);
            Step(); Step();                                                           // Start 0: the last rises at once
            Assert.Equal(1, M(c).Up);
            Assert.Equal(0, P(course).Done);
            RunTo(_now + 3.4);
            Assert.Equal(0, M(c).Up); Step(); Step();
            Assert.Equal(1, P(course).Done); Assert.Equal(-1, P(course).ActiveSlot);
            Assert.Equal(1u, M(a).Exposure); Assert.Equal(1u, M(b).Exposure);        // ONE exposure each, never a second
        }

        /// <summary>
        /// ⭐ <c>CE-3895</c> — a course loaded from a file (its <c>CourseDefinition</c> through <see cref="CourseDefinitionTranslator"/>) gets a fresh <see cref="CourseProgress"/>, so
        /// <c>CourseSystem</c> runs it: the progress is runtime state a scenario does not keep (CE-168 ignores it on load), so the DEFINITION brings it. 🔴 Red-proof: the translator
        /// adds no progress ⇒ the entity has none (mk-qualification / mk-positions never shot).
        /// </summary>
        [Fact]
        public void CE3895_ACourseLoadedFromAFile_GetsItsProgress_FromItsDefinition()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<CourseProgress>();
            var e = w.CreateEntity();
            var data = new System.Collections.Generic.Dictionary<string, object>
            {
                ["CourseDefinition"] = System.Text.Json.Nodes.JsonNode.Parse("""{"Rows":[{"Group":1,"Start":2,"Up":5}],"Shuffle":false,"Seed":7}""")!.AsObject(),
            };
            new CourseDefinitionTranslator().Inject(w, e, data, null!);
            Assert.True(w.HasManagedComponent<CourseDefinition>(e));
            Assert.Equal(1, ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<CourseDefinition>(e)!.Rows.Count);
            Assert.True(w.HasComponent<CourseProgress>(e), "the definition brings its progress");
            Assert.Equal(0, w.GetComponent<CourseProgress>(e).Built);
        }

        private int[] OrderOf(uint seed, int rows, bool shuffle = true, params int[] groups)
        {
            using var w = new EntityRepository();
            w.RegisterManagedComponent<CourseDefinition>();
            var list = new System.Collections.Generic.List<CourseRow>();
            for (int i = 0; i < rows; i++) list.Add(new CourseRow { Group = i < groups.Length ? groups[i] : 1, Up = 5f });
            var def = new CourseDefinition { Shuffle = shuffle, Seed = seed, Rows = list };
            var p = new CourseProgress();
            CourseSystem.Build(ref p, def, 0d);
            var o = new int[rows];
            for (int i = 0; i < rows; i++) o[i] = p.Order[i];
            return o;
        }

        [Fact]
        public void Shuffle_PermutesEachGroupAmongItsOwnSlots_ByTheSeed_RepeatablyAndNotAlways()
        {
            var a = OrderOf(7, 6); var b = OrderOf(7, 6);
            Assert.Equal(a, b);                                                      // the same seed: the same order, every time
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, a.OrderBy());   // a permutation
            var distinct = new HashSet<string>();
            for (uint s = 1; s <= 12; s++) distinct.Add(string.Join(",", OrderOf(s, 6)));
            Assert.True(distinct.Count >= 8, $"twelve seeds give {distinct.Count} different orders");
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, OrderOf(7, 6, shuffle: false));  // no shuffle: the authored order
            // rows of group 0 keep their slot; groups 1 and 2 permute only among their own slots
            var g = OrderOf(5, 6, true, 0, 1, 2, 1, 2, 0);
            Assert.Equal(0, g[0]); Assert.Equal(5, g[5]);
            Assert.Equal(new[] { 1, 3 }, new[] { g[1], g[3] }.OrderBy());
            Assert.Equal(new[] { 2, 4 }, new[] { g[2], g[4] }.OrderBy());
        }

        [Fact]
        public void ATargetThatIsGoneOrHasNoMechanism_IsSkipped_AndTheCourseStillEnds()
        {
            var a = Target(1);
            var plain = _w.CreateEntity(); _w.AddComponent(plain, new NetworkIdentity { Value = 2 }); _map.Register(2, plain);                  // a target with no mechanism
            var course = Course(new CourseDefinition { Rows = new[] { Row(2, 0f, 3f), Row(9, 0f, 3f), Row(1, 0f, 1f) } });   // 9 names nothing
            RunTo(0.6);
            Assert.Equal(CourseProgress.Skipped, P(course).State[0]); Assert.Equal(CourseProgress.Skipped, P(course).State[1]);
            RunTo(2.0);
            Assert.Equal(1, P(course).Done);
            Assert.Equal(CourseProgress.DownByTimeout, P(course).State[2]);
        }

        [Fact]
        public void ASteadyTick_AllocatesNothing()
        {
            Target(1); Target(2);
            var course = Course(new CourseDefinition { Shuffle = true, Seed = 3, Rows = new[] { Row(1, 1f, 5f, 1), Row(2, 1f, 5f, 1) } });
            for (int i = 0; i < 100; i++) Step();                                    // warm: the order built, row 1 up
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++) { _now += 0.01; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 0.01f }); _w.Bus.SwapBuffers(); _course.Execute(_w, 0.01f); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(0, P(course).Done);
        }
    }

    internal static class CourseTestExt
    {
        public static int[] OrderBy(this int[] a) { var c = (int[])a.Clone(); Array.Sort(c); return c; }
    }
}
