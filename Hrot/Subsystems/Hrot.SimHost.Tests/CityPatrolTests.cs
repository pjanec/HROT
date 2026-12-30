using System.Numerics;
using Fdp.Core;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — the police patrol's CONTRACT: its district, and
    /// the rule that keeps it working the whole district instead of one corner. ⚠ The driving itself is the scenario's job (`ir-patrol`): a patrol needs a road
    /// graph, which a unit fixture does not have.
    /// </summary>
    public class CityPatrolTests
    {
        private readonly EntityRepository _w = new();

        public CityPatrolTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
        }

        /// <summary>⭐ SD-13 — an unauthored patrol gets the design's district (400 m), not zero.</summary>
        [Fact]
        public void CE13316_ByDefault_HisDistrictIsTheDesigns400Metres()
        {
            var block = default(CityPatrolBehavior.Blackboard);
            CityPatrolBehavior.Resolve(new CityPatrolParamsJsonDto(), ref block, _w, Entity.Null);
            Assert.Equal(CityPatrolBehavior.DefaultPatrolRadiusM, block.Patrol.Params.PatrolRadiusMetres);
            Assert.Equal(400f, CityPatrolBehavior.DefaultPatrolRadiusM);
        }

        /// <summary>⭐ An authored district is kept — a small town patrol is not forced to 400 m.</summary>
        [Fact]
        public void CE13316_AnAuthoredDistrict_IsKept()
        {
            var block = default(CityPatrolBehavior.Blackboard);
            CityPatrolBehavior.Resolve(new CityPatrolParamsJsonDto { PatrolRadiusMetres = 120f, Speed = 8f }, ref block, _w, Entity.Null);
            Assert.Equal(120f, block.Patrol.Params.PatrolRadiusMetres);
            Assert.Equal(8f, block.Patrol.Params.Speed);
        }

        /// <summary>⛔⛔ The parallel rule (R-4212): the behaviour keeps NO static scratch — every car's district and leg live in its own blackboard slice.
        /// ✅ Red-proof: give the class a `static CityPatrolParams` and this reds.</summary>
        [Fact]
        public void CE13316_ItKeepsNoStaticScratch_EveryCarHasItsOwn()
        {
            var statics = typeof(CityPatrolBehavior).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
                                                               | System.Reflection.BindingFlags.Public);
            foreach (var f in statics)
                Assert.True(f.IsLiteral || f.IsInitOnly, $"{f.Name} is mutable static scratch — every patrol car in the parallel phase would share it");
        }

        /// <summary>⭐ §24 — the patrol reuses the ONE road generator: its EQS template is built over <c>RoadPointsGenerator</c>, the same one the rendezvous uses.</summary>
        [Fact]
        public void CE13316_ItReusesTheOneRoadGenerator()
        {
            var built = Fdp.Toolkit.Spatial.Eqs.FindPatrolRoadPoint.Build(null!);
            Assert.IsType<Fdp.Toolkit.Spatial.Eqs.RoadPointsGenerator>(built.Generator);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindPatrolRoadPoint.BlueprintId, built.BlueprintId);
        }

        /// <summary>⭐ It is a curated library behaviour under its own name.</summary>
        [Fact]
        public void CE13316_ItIsRegisteredUnderItsName()
        {
            Assert.Equal("CityPatrol", BehaviorNames.CityPatrol);
            Assert.Equal(BehaviorNames.CityPatrol, CityPatrolParamsJsonDto.BehaviorId);
        }
        /// <summary>⭐⭐ <c>CE-13316</c> (SD-13) — THE DISPATCH RULE, on the constants that carry it: a car already out answers only if it could reach the scene
        /// within <c>PatrolAnswerSeconds</c>, judged at a town car's average. ⚠ The dispatch itself is proved by `ir-patrol`; this pins the numbers the design
        /// states, so a later edit cannot quietly drop the bound to zero (which would send a car from anywhere) or to a value that reaches nothing.</summary>
        [Fact]
        public void CE13316_APatrolAnswersOnlyWithinItsReach()
        {
            Assert.Equal(240f, SupportCommandBehavior.PatrolAnswerSeconds);
            Assert.InRange(SupportCommandBehavior.AnswerSpeedMps, 3f, 20f);          // a town car, not a jet and not a walker
            float reach = SupportCommandBehavior.PatrolAnswerSeconds * SupportCommandBehavior.AnswerSpeedMps;
            Assert.InRange(reach, CityPatrolBehavior.DefaultPatrolRadiusM, 5000f);   // it must at least cover a car's own district
        }

    }
}
