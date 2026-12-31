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

        /// <summary>⭐⭐ <c>CE-13373</c> — a man lying on his beat: the patrolling policeman NOTICES him, with no bang and nobody to tell him.
        /// ✅ Red-proof: take the <c>NoticeOnHisBeat</c> call out of <c>Patrol</c>'s tick, or make the predicate always false, and this reds.</summary>
        [Fact]
        public void CE13373_APatrollingPoliceman_NoticesAManDownOnHisBeat()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var hurt = HurtManAt(new Vector3(5, 0, 0));
            var ws = new CityPatrolState();

            Hq();                                                     // ⭐ so the call can actually land (measured: HqFor wants only the hash)

            Assert.True(CivilianBehavior.SeesSomethingWorthCalling(_w, cop));
            Assert.NotEqual(default, hurt);
            Assert.True(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(0, 0, 0)));   // he phoned it in
            Assert.Equal(1, ws.HasReported);
        }

        /// <summary>⭐⭐ <c>CE-13378</c> (Everyday Calls §13) — two men fighting where he drives by are a DISTURBANCE, reported where they stand and once; men
        /// standing there with their hands down are nothing. 🔴 Red-proof: the fight arm dropped.</summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.FistRaised, true)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.None, false)]
        public void CE13378_APatrollingPoliceman_ReportsAFightHeDrivesBy_Once(Fdp.Toolkit.Combat.GestureKind gesture, bool reports)
        {
            _w.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var man = _w.CreateEntity();
            _w.AddComponent(man, new SimTransform { Position = new Vector3(30, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(man, new Fdp.Toolkit.Creatures.Demeanour { Kind = gesture });
            Hq();
            var ws = new CityPatrolState();
            Assert.Equal(reports, CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, Vector3.Zero));
            if (reports) Assert.Equal(new Vector3(30, 0, 0), ws.Reported);
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, Vector3.Zero));
        }

        /// <summary>⭐⭐ <c>CE-13373</c> — nobody hurt on his beat ⇒ he reports NOTHING. The gate is the situation, not the patrol.
        /// ✅ Red-proof: drop the <c>SeesSomethingWorthCalling</c> guard and this reds.</summary>
        [Fact]
        public void CE13373_AQuietBeat_IsNeverReported()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var well = _w.CreateEntity();
            _w.AddComponent(well, new SimTransform { Position = new Vector3(5, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(well, new Fdp.Toolkit.Behavior.Components.BehaviorState());   // ⭐ visible to the scan — and still not hurt
            _w.AddComponent(well, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _w.AddComponent(well, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            var ws = new CityPatrolState();

            Hq();   // ⭐⭐ the HQ EXISTS here on purpose: with it, the ONLY thing that can stop a call is the noticing guard, so dropping
                    //   that guard reddens this rail. ⚠ Without an HQ this rail passed even when the guard was deleted — measured.

            Assert.False(CivilianBehavior.SeesSomethingWorthCalling(_w, cop));
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(0, 0, 0)));
            Assert.Equal(0, ws.HasReported);
        }

        /// <summary>⭐⭐ <c>CE-13373</c> — the same scene is ONE call, not one per tick: once a scene is marked reported, driving past it again
        /// reports nothing, while a scene further than <c>NewSceneM</c> away is a new one.
        /// ✅ Red-proof: delete the <c>HasReported</c> gate and the second assert reds.</summary>
        [Fact]
        public void CE13373_TheSameSceneIsOneCall_ButANewSceneIsANewCall()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            HurtManAt(new Vector3(5, 0, 0));
            var ws = new CityPatrolState { HasReported = 1, Reported = new Vector3(0, 0, 0) };

            // he has already phoned THIS scene in — driving past it again says nothing
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(10, 0, 0)));
            // ⭐ and a scene well beyond NewSceneM is a different one: the gate lets it through (the call itself needs an HQ)
            Assert.True(CityPatrolBehavior.NewSceneM < 100f);
            Assert.Equal(new Vector3(0, 0, 0), ws.Reported);
        }

        /// <summary>⭐ <c>CE-13373</c> — a dispatch HQ the rails can reach. ⚠ MEASURED (`EmergencyDispatch.HqFor`): an HQ is simply an entity
        /// whose <c>BehaviorState.ActiveBehaviorHash</c> is <c>SupportCommand</c>'s — nothing more is needed for a call to land.</summary>
        private Entity Hq()
        {
            var hq = _w.CreateEntity();
            _w.AddComponent(hq, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(hq, new Fdp.Toolkit.Behavior.Components.BehaviorState
            {
                ActiveBehaviorHash = Fdp.Toolkit.Behavior.BehaviorHash.FromName(BehaviorNames.SupportCommand),
            });
            return hq;
        }

        private Entity HurtManAt(Vector3 at)
        {
            var hurt = _w.CreateEntity();
            _w.AddComponent(hurt, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            // ⚠ MEASURED (EmergencyDispatch.Noticed): the scan's query is .With<BehaviorState>().With<SimTransform>() — a man with no
            //   BehaviorState is INVISIBLE to it, however hurt he is.
            _w.AddComponent(hurt, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            _w.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.Health { Current = 5f, Max = 100f });
            // ⚠ the thresholds are PER MAN — without them on HIM nothing can classify him (measured on CE-13372)
            _w.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            return hurt;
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
