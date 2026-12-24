using System;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using Xunit;

namespace Fdp.Toolkit.ReplayBrowser.Audit
{
    // ⭐⭐ CE-16024 — PRODUCTION components (WeaponState / Health), not fixtures. This file is the
    //   programme's own case file, so its history is kept rather than deleted:
    //
    //   🔴 WeaponState sat on 200, and 200 WAS THIS SUITE'S LONG-RUNNING INTERMITTENT FAILURE.
    //     ScenarioComponentIds.ScenarioIgnoreTag also declares [ComponentId(200)]; the registry is
    //     PROCESS-GLOBAL and throws on a collision — "Component ID collision: WeaponState and
    //     ScenarioIgnoreTag both declare [ComponentId(200)]". Whichever type registered first won, so
    //     the failure moved with xUnit's collection order and NEVER reproduced in isolation. It cost
    //     ~6 red runs across a session before the assertion text was captured.
    //   ⚠ It was then moved to 290, which production later took (VehicleOpenings), and Health went
    //     201 -> 291 -> 507, with 291 later taken too (VehicleLights). THREE MOVES FOR ONE FIXTURE.
    //   ⇒ That is why the fix is not another id. These tests need "two registered types to audit",
    //     and a production component IS a registered type. Nothing here reads a name or an id value.
    //
    //   ⛔ The old note "Component IDs 290, 291 reserved for this file" was TRUE WHEN WRITTEN and
    //     rotted: a comment reserving an id is a claim about the whole PROCESS, not about one file.

    // Event IDs 99001-99002 reserved for this file
    [EventId(99001)]
    internal struct AuditEventA { public int Value; }

    [EventId(99002)]
    internal struct AuditEventB { public float Value; }

    public class RegistryAuditTests : IDisposable
    {
        public RegistryAuditTests()
        {
            ComponentTypeRegistry.Clear();
        }

        public void Dispose() { }

        [Fact]
        public void GetAllRegistered_ComponentTypes_ContainsRegisteredTypes()
        {
            // Trigger registration via ComponentType<T>.ID
            _ = ComponentType<WeaponState>.ID;
            _ = ComponentType<Health>.ID;

            var registered = ComponentTypeRegistry.GetAllRegistered();

            Assert.Contains(typeof(WeaponState), registered);
            Assert.Contains(typeof(Health), registered);
        }

        [Fact]
        public void GetAllRegistered_EventTypes_ContainsRegisteredTypes()
        {
            // Trigger registration via EventType<T>.Id (static readonly, registered once per process)
            _ = EventType<AuditEventA>.Id;
            _ = EventType<AuditEventB>.Id;

            var registered = EventType.GetAllRegistered();

            Assert.Contains(typeof(AuditEventA), registered);
            Assert.Contains(typeof(AuditEventB), registered);
        }

        [Fact]
        public void HasComponentByTypeId_ReturnsTrue_WhenComponentPresent()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<WeaponState>();
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new WeaponState { Ammo = 42 });
            int typeId = ComponentType<WeaponState>.ID;

            bool result = repo.HasComponentByTypeId(entity, typeId);

            Assert.True(result);
        }

        [Fact]
        public void HasComponentByTypeId_ReturnsFalse_WhenComponentAbsent()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<WeaponState>();
            repo.RegisterComponent<Health>();
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new WeaponState { Ammo = 1 });
            int typeId = ComponentType<Health>.ID;

            bool result = repo.HasComponentByTypeId(entity, typeId);

            Assert.False(result);
        }
    }
}
