using System;
using Fdp.Toolkit.Combat.Components;
using CarKinem.Convoy;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Xunit;

namespace Fdp.Toolkit.Scenario.Tests
{
    /// <summary>
    /// CE-1292 — a component may hold ±Infinity / NaN as a real value ("never": <c>SquadMemberSense.WindowStart = -Infinity</c>).
    /// The scenario serializer threw on it (".NET number values such as positive and negative infinity cannot be written as valid
    /// JSON"), so every entity dump, scenario save and checkpoint of such a unit failed — seven verify runs on 2026-10-23.
    /// </summary>
    public sealed class NonFiniteNumbersTests : IDisposable
    {
        // ⭐⭐ CE-16024 — PRODUCTION components, not a fixture. 497 was GlobalComponentIds.RadarEmission,
        //   a LIVE id. ⚠ THE TARGET WAS CHOSEN ON A MEASURED MECHANISM, after two failures:
        //     ① SquadMemberSense — the component this test's own comment names as the real case — is
        //       [DataPolicy(NoScenario)]: excluded from the scenario file by design.
        //     ② PositionGeodetic is [DataPolicy(NoPreview)], and that is ALSO unusable here, for a
        //       reason that turned out to be a PRODUCTION DEFECT (CE-16029): ScenarioSerializer picks
        //       components with GetSaveableMask() (!NoScenario) but EXTRACTS through FdpAutoSerializer,
        //       whose _entries is built from GetSnapshotableTypeIds() (clone || !NoPreview) — so a
        //       NoPreview component passes the mask, finds no entry, and is SILENTLY skipped.
        //   ⇒ a scenario test's component must be SNAPSHOTABLE **and** SAVEABLE, i.e. DataPolicy.Default:
        //     ConvoyProgress (double ArcS)  — carries the -Infinity
        //     WeaponState    (two floats)   — carries the NaN and the ordinary 1.5

        private readonly EntityRepository _repo;

        public NonFiniteNumbersTests()
        {
            ComponentTypeRegistry.Clear();
            _repo = new EntityRepository();
            _repo.RegisterComponent<ConvoyProgress>();
            _repo.RegisterComponent<WeaponState>();
        }

        public void Dispose() => _repo.Dispose();

        [Fact]
        public void CE1292_AComponentHoldingInfinityAndNaN_IsWrittenByName()
        {
            var e = _repo.CreateEntity();
            _repo.AddComponent(e, new ConvoyProgress { ArcS = double.NegativeInfinity });
            _repo.AddComponent(e, new WeaponState { CooldownSecondsRemaining = float.NaN, MuzzleVelocity = 1.5f });

            var dom = new ScenarioSerializerBuilder("TestSubsystem").Build().Serialize(_repo, new ScenarioHeader("TestSubsystem"));
            var json = dom.ToJsonString();

            Assert.Contains("-Infinity", json);
            Assert.Contains("NaN", json);
            Assert.Contains("1.5", json);
        }
    }
}
