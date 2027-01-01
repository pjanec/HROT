using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Xunit;

namespace Fdp.Toolkit.Tests.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13329</c> (MD-2; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6) — TRIAGE: the incapacitated first,
    /// then the wounded, each nearest the medic first; the dead, the already stabilised and anyone beside a fire left out.
    /// </summary>
    public sealed class CasualtiesGeneratorTests : IDisposable
    {
        private const float Max = 100f;
        private readonly EntityRepository _w = new();

        public CasualtiesGeneratorTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<InjuryThresholds>();
            _w.RegisterComponent<EffectState>();
            _w.RegisterComponent<CasualtyClaim>();
            _w.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
        }

        public void Dispose() => _w.Dispose();

        /// <summary>A man at (x, 0) with that much health. 20 = incapacitated, 50 = wounded, 100 = Ok, 0 = dead.</summary>
        private Entity Man(float x, float health)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = health, Max = Max });
            _w.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            return e;
        }

        private EqsSensor Ask(Entity medic, Vector3 scene, float radius) => new()
        {
            ContextSlot0 = medic,
            ContextPoint1 = scene,
            ContextPointMask = EqsSensor.Point1Bit,
            SearchRadius = radius,
        };

        /// <summary>
        /// ⭐⭐ THE REALISM ROW: the INCAPACITATED come first however far away, and only then the wounded — a medic does not treat a limping man
        /// while one beside him bleeds out. Within each group, nearest the medic first.
        /// 🔴 Red-proof (compiles): drop the tier from <c>Key</c> (return the distance alone) ⇒ the near WOUNDED man is answered first.
        /// </summary>
        [Fact]
        public void CE13329_TheIncapacitatedComeFirst_ThenTheWounded_EachNearestFirst()
        {
            var medic = Man(0f, Max);
            var woundedNear = Man(5f, 50f);
            var downFar = Man(60f, 20f);
            var downNear = Man(20f, 20f);
            var woundedFar = Man(80f, 50f);

            var sensor = Ask(medic, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            int n = new CasualtiesGenerator().Generate(medic, ref sensor, _w, found);

            Assert.Equal(4, n);
            Assert.Equal((long)downNear.PackedValue, found[0].EntityId);      // incapacitated, nearer
            Assert.Equal((long)downFar.PackedValue, found[1].EntityId);       // incapacitated, further
            Assert.Equal((long)woundedNear.PackedValue, found[2].EntityId);   // only then the wounded
            Assert.Equal((long)woundedFar.PackedValue, found[3].EntityId);
        }

        /// <summary>⭐⭐ <c>CE-13379</c> — a shot ANIMAL is no casualty: nobody bandages or carries it. 📐 <c>s6-buffalo</c>: the officer's partner carried the buffalo off, `s6-dog-attack`: the dog.
        /// 🔴 Red-proof: the animal test dropped from <c>Generate</c> ⇒ two answers.</summary>
        [Fact]
        public void CE13379_AShotAnimal_IsNoCasualty()
        {
            var medic = Man(0f, Max);
            var beast = Man(5f, 20f);
            _w.AddComponent(beast, new Fdp.Toolkit.Animals.AnimalState());
            var man = Man(20f, 50f);

            var sensor = Ask(medic, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            Assert.Equal(1, new CasualtiesGenerator().Generate(medic, ref sensor, _w, found));
            Assert.Equal((long)man.PackedValue, found[0].EntityId);
        }

        /// <summary>
        /// ⭐ THE DEAD ARE PASSED BY, a healthy man is no casualty, and one already stabilised is somebody else's finished work.
        /// 🔴 Red-proof (compiles): drop the Stabilised test ⇒ the treated man is offered again and the medics loop on him for ever.
        /// </summary>
        [Fact]
        public void CE13329_TheWell_AndTheAlreadyStabilised_AreNotOffered_AndTheDeadComeLAST()
        {
            var medic = Man(0f, Max);
            var dead = Man(5f, 0f);
            Man(6f, Max);                       // an untouched passer-by
            var treated = Man(7f, 20f);
            Assert.Null(CombatLife.Stabilise(_w, treated));
            var live = Man(8f, 20f);

            var sensor = Ask(medic, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            int n = new CasualtiesGenerator().Generate(medic, ref sensor, _w, found);

            // ⭐⭐ CE-13354 (R-4462) — the DEAD are now OFFERED, but LAST: the well and the stabilised are still not offered at all.
            //   ⚠ This rail used to assert the dead were skipped entirely ("TheDead_...AreNotOffered"); that half is wrong BY DESIGN now
            //   (🔒 user: the dead go to the hospital too), so it is SPLIT rather than deleted — the live man must still come FIRST.
            Assert.Equal(2, n);                                                  // the living casualty AND the body
            Assert.Equal((long)live.PackedValue, found[0].EntityId);             // ⭐ the LIVING first, always
            Assert.Equal((long)dead.PackedValue, found[1].EntityId);             // ⭐ the body only after him
            Assert.DoesNotContain(found.ToArray().Take(n), r => r.EntityId == (long)treated.PackedValue);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14042</c> — A MAN ANOTHER MEDIC HAS TAKEN IS NOT OFFERED, so a second medic goes to the NEXT casualty instead of
        /// doubling up on the first. 📌 Measured in `ir-medics-treat` before this existed: both paramedics walked to the same man while
        /// another bled.
        /// 🔴 Red-proof (compiles): drop the ClaimedByAnother test ⇒ the claimed man is offered again and both medics take him.
        /// </summary>
        [Fact]
        public void CE14042_AManAnotherMedicHasTaken_IsNotOffered()
        {
            var mine = Man(0f, Max);
            var other = Man(1f, Max);
            var taken = Man(10f, 20f);
            var free = Man(30f, 20f);

            _w.AddComponent(other, new CasualtyClaim { Casualty = (long)taken.PackedValue, Until = 60.0, Since = 0.0 });

            var sensor = Ask(mine, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            int n = new CasualtiesGenerator().Generate(mine, ref sensor, _w, found);

            Assert.Equal(1, n);
            Assert.Equal((long)free.PackedValue, found[0].EntityId);   // ⭐ the next man, not the taken one
        }

        /// <summary>
        /// ⭐ <c>CE-14042</c> — but MY OWN claim never hides my own man from me (I must keep finding him to finish), and a LAPSED claim frees
        /// him for everyone: a medic who never arrives does not reserve a casualty for ever.
        /// </summary>
        [Fact]
        public void CE14042_MyOwnClaimDoesNotHideHim_AndALapsedClaimFreesHim()
        {
            var mine = Man(0f, Max);
            var other = Man(1f, Max);
            var him = Man(10f, 20f);

            _w.AddComponent(mine, new CasualtyClaim { Casualty = (long)him.PackedValue, Until = 60.0, Since = 0.0 });
            var sensor = Ask(mine, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            Assert.Equal(1, new CasualtiesGenerator().Generate(mine, ref sensor, _w, found));
            Assert.Equal((long)him.PackedValue, found[0].EntityId);

            // another medic's claim that has LAPSED (Until 0 at sim time 0) hides nobody
            _w.SetComponent(mine, default(CasualtyClaim));
            _w.AddComponent(other, new CasualtyClaim { Casualty = (long)him.PackedValue, Until = 0.0, Since = 0.0 });
            Assert.Equal(1, new CasualtiesGenerator().Generate(mine, ref sensor, _w, found));
            Assert.Equal((long)him.PackedValue, found[0].EntityId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13435</c> — two medics holding the SAME man (they asked in one tick): the OLDER claim keeps him, the other is outranked; claims of the same
        /// tick go to the lower entity index — the same answer on every thread; a lapsed or a different man's claim outranks nobody.
        /// 🔴 Red-proof: <c>OutrankedOn</c> always false ⇒ both keep him ⇒ red.
        /// </summary>
        [Fact]
        public void CE13435_TwoMedicsOnOneMan_TheOlderClaimKeepsHim_ATieGoesToTheLowerIndex()
        {
            var first = Man(0f, Max);
            var second = Man(1f, Max);
            var him = Man(10f, 20f);
            var other = Man(20f, 20f);
            long h = (long)him.PackedValue;

            _w.AddComponent(first, new CasualtyClaim { Casualty = h, Until = 60.0, Since = 0.0 });
            _w.AddComponent(second, new CasualtyClaim { Casualty = h, Until = 60.0, Since = 0.5 });
            Assert.False(CasualtiesGenerator.OutrankedOn(_w, first, him, 1.0), "the older claim keeps him");
            Assert.True(CasualtiesGenerator.OutrankedOn(_w, second, him, 1.0), "the younger one leaves him");

            _w.SetComponent(second, new CasualtyClaim { Casualty = h, Until = 60.0, Since = 0.0 });   // the same tick
            var (low, high) = first.Index < second.Index ? (first, second) : (second, first);
            Assert.False(CasualtiesGenerator.OutrankedOn(_w, low, him, 1.0), "a tie: the lower index keeps him");
            Assert.True(CasualtiesGenerator.OutrankedOn(_w, high, him, 1.0), "a tie: the higher index leaves him");

            _w.SetComponent(low, new CasualtyClaim { Casualty = h, Until = 0.5, Since = 0.0 });   // lapsed
            Assert.False(CasualtiesGenerator.OutrankedOn(_w, high, him, 1.0), "a lapsed claim outranks nobody");
            _w.SetComponent(low, new CasualtyClaim { Casualty = (long)other.PackedValue, Until = 60.0, Since = 0.0 });
            Assert.False(CasualtiesGenerator.OutrankedOn(_w, high, him, 1.0), "a claim on another man outranks nobody");
        }

        /// <summary>
        /// ⭐ <c>CE-13435</c> — a man another PERSON is carrying is not offered (he is in hands already); a man SEATED in a vehicle still is (CE-13364).
        /// 🔴 Red-proof: <c>CarriedByAnother</c> always false ⇒ the carried man is offered ⇒ red.
        /// </summary>
        [Fact]
        public void CE13435_AManAnotherIsCarrying_IsNotOffered_ASeatedOneIs()
        {
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            var medic = Man(0f, Max);
            var policeman = Man(9f, Max);
            _w.AddComponent(policeman, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
            var car = _w.CreateEntity();
            var carried = Man(10f, 20f);
            var seated = Man(12f, 20f);
            _w.AddComponent(carried, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = policeman });
            _w.AddComponent(seated, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = car });

            var sensor = Ask(medic, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            Assert.Equal(1, new CasualtiesGenerator().Generate(medic, ref sensor, _w, found));
            Assert.Equal((long)seated.PackedValue, found[0].EntityId);
        }

        /// <summary>⛔ Out of the scene's radius is out of the answer — a medic at THIS incident does not wander to the next one.</summary>
        [Fact]
        public void CE13329_BeyondTheScenesRadius_IsNotOffered()
        {
            var medic = Man(0f, Max);
            var near = Man(10f, 20f);
            Man(300f, 20f);

            var sensor = Ask(medic, Vector3.Zero, 50f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            int n = new CasualtiesGenerator().Generate(medic, ref sensor, _w, found);

            Assert.Equal(1, n);
            Assert.Equal((long)near.PackedValue, found[0].EntityId);
        }

        /// <summary>⭐ The triage key itself: the tier dominates the distance, and within a tier the nearer man sorts first.</summary>
        [Fact]
        public void CE13329_TheTriageKey_PutsTheTierAboveTheDistance()
        {
            long downFar = CasualtiesGenerator.Key(InjuryState.Incapacitated, 500f);
            long woundedNear = CasualtiesGenerator.Key(InjuryState.Wounded, 1f);
            long downNear = CasualtiesGenerator.Key(InjuryState.Incapacitated, 1f);

            Assert.True(downFar < woundedNear, "an incapacitated man 500 m away comes before a wounded man at arm's length");
            Assert.True(downNear < downFar, "within a tier, the nearer man first");
        }

        /// <summary>⛔ No scene given ⇒ the query cannot be evaluated (−1), and the solver publishes nothing.</summary>
        [Fact]
        public void CE13329_WithNoScene_TheQueryIsNotEvaluable()
        {
            var medic = Man(0f, Max);
            var sensor = new EqsSensor { ContextSlot0 = medic, SearchRadius = 50f };
            Span<EqsResult> found = stackalloc EqsResult[8];

            Assert.Equal(-1, new CasualtiesGenerator().Generate(medic, ref sensor, _w, found));
        }

        /// <summary>
        /// ⛔⛔ <c>CE-13329</c> — THE SAME QUERY ON THE SOLVER'S SNAPSHOT, which is what actually runs. The solver never reads the live world:
        /// it reads an <c>EntityRepository.SyncFrom</c> snapshot, and only SNAPSHOTABLE component tables travel. 📌 This rail exists because
        /// `ir-medics-treat` found nobody while this class's live-world rails were all green — the gap between the two IS the bug surface.
        /// </summary>
        [Fact]
        public void CE13329_TheQueryAnswersOnTheSolversSnapshot_NotOnlyOnTheLiveWorld()
        {
            var medic = Man(0f, Max);
            var downNear = Man(20f, 20f);
            Man(5f, 50f);

            using var snapshot = new EntityRepository();
            snapshot.SyncFrom(_w);   // exactly what the EQS solver reads

            Assert.True(snapshot.IsComponentTypeRegistered<Health>(), "Health must reach the solver's snapshot");
            Assert.True(snapshot.IsComponentTypeRegistered<InjuryThresholds>(), "InjuryThresholds must reach the solver's snapshot");

            var sensor = Ask(medic, Vector3.Zero, 200f);
            Span<EqsResult> found = stackalloc EqsResult[8];
            int n = new CasualtiesGenerator().Generate(medic, ref sensor, snapshot, found);

            Assert.True(n > 0, "the solver's snapshot must answer, not come back empty");
            Assert.Equal(2, n);
            Assert.Equal((long)downNear.PackedValue, found[0].EntityId);
        }

        /// <summary>⭐ The template is discovered by the production registry and its id is the canonical hash of its asset.</summary>
        [Fact]
        public void CE13329_TheTemplate_IsRegisteredUnderItsCanonicalId()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindCasualties.AssetId)), FindCasualties.BlueprintId);
            var registry = EqsTemplateRegistry.Discover(new[] { typeof(CasualtiesGenerator).Assembly });
            Assert.True(registry.TryGetTemplate(FindCasualties.BlueprintId, out var template));
            Assert.IsType<CasualtiesGenerator>(template.Generator);
        }
    }
}
