using System;
using System.Linq;
using Fdp.Core;
using Fdp.Testing;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Scenario;
using Hrot.CGF.Orchestration;
using Hrot.Common.Macros;
using Hrot.Core.Network;
using Hrot.Map.Common;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; marksmanship design section 19 CH2-1) — the SHIPPED course macros (<c>macros/courses/</c>) through the REAL expander and <see cref="FileMacroLibrary"/>: each expands into ONE controller (a managed
    /// <see cref="CourseDefinition"/> + a <see cref="CourseProgress"/>), one silhouette per row carrying its authored <see cref="TargetMechanism"/>, and the site MemberEvaluation; every row's <c>Target</c> link is rebased to
    /// ITS silhouette's network id (the expander's one reference walker) — so the controller drives the targets of ITS OWN instance, never another lane's.
    /// </summary>
    public sealed class CourseMacrosTests
    {
        private static readonly NodeId Owner = (NodeId)3;
        private readonly ITestOutputHelper _out;

        static CourseMacrosTests()
        {
            using var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(repo);
        }

        public CourseMacrosTests(ITestOutputHelper output) => _out = output;

        private static MacroExpander.Result Expand(string macro)
        {
            var registry = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            Hrot.CGF.Configuration.CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var serializer = Hrot.SimHost.Serializers.HrotScenarioSerializerFactory.Build(registry, null, UnknownComponentPolicy.WarnAndSkip);
            var expander = new MacroExpander(new FileMacroLibrary(TestRepo.Root), new StagingEntityExtractor(), serializer, Hrot.CGF.Configuration.CgfBehaviorSetup.CreateBehaviorRemapper(registry));
            return expander.Expand(new MacroInstance { Macro = macro, ArgsJson = "{}" }, 500, Guid.NewGuid(),
                                   Owner, new SimTransform { Position = new WorldPoint(1000, 1000, 0), Rotation = WorldRotation.FromHeadingDeg(0) }, outside: null, new SequentialIdAllocator());
        }

        [Theory]
        [InlineData("courses/mk-field-fire", 6, true)]
        [InlineData("courses/mk-qualification", 8, false)]
        public void TheCourse_ExpandsIntoAControllerAndItsSilhouettes_EveryRowLinkedToItsOwnTarget(string macro, int rows, bool shuffle)
        {
            var r = Expand(macro);
            Assert.True(r.Ok, r.Failure);
            var targets = r.Children.Where(c => (long)c.TkbType == 2024).ToList();
            Assert.Equal(rows, targets.Count);
            Assert.All(targets, t => Assert.Contains(t.InitialComponents!, o => o is TargetMechanism));
            var ctl = r.Children.Single(c => c.InitialComponents!.OfType<CourseDefinition>().Any());
            Assert.Contains(ctl.InitialComponents!, o => o is CourseProgress);
            var def = ctl.InitialComponents!.OfType<CourseDefinition>().Single();
            Assert.Equal(rows, def.Rows.Count);
            Assert.Equal(shuffle, def.Shuffle);
            var guids = targets.Select(t => t.InitialComponents!.OfType<EntityGuid>().Single().Value).ToHashSet();
            for (int i = 0; i < rows; i++)
            {
                Assert.Equal(RefForm.Exact, def.Rows[i].Target.Spec.Form);
                Assert.True(guids.Contains(def.Rows[i].Target.Spec.Exact), $"row {i}: its Target {def.Rows[i].Target.Spec} is none of this instance's silhouettes");
            }
            Assert.Equal(rows, def.Rows.Select(w => w.Target.Spec.Exact).Distinct().Count());   // each row its own silhouette
        }
    }
}
