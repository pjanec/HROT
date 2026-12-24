using System;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Behavior.Devices;
using System.Collections.Generic;
using Xunit;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning;

namespace Fdp.Toolkit.NetworkSpawning.Tests
{
    // ⭐ CE-16024 — PRODUCTION components, not fixtures: WeaponState (int Ammo, so the exact ints
    //   survive) and the managed record DeviceParams (one init-only string). The tests only construct
    //   and read, so an immutable record is a faithful substitute for the old mutable class.

    public class EntityComponentReflectorTests
    {
        [Fact]
        public void SetComponent_NewComponent_AddsSuccessfully()
        {
            // Arrange
            using var world = new EntityRepository();
            world.RegisterComponent<WeaponState>();
            var entity = world.CreateEntity();
            var comp = new WeaponState { Ammo = 42 };

            // Act
            EntityComponentReflector.SetComponent(world, entity, comp);

            // Assert
            Assert.True(world.HasComponent<WeaponState>(entity));
            Assert.Equal(42, world.GetComponent<WeaponState>(entity).Ammo);
        }

        [Fact]
        public void SetComponent_ExistingComponent_Overwrites()
        {
            // Arrange
            using var world = new EntityRepository();
            world.RegisterComponent<WeaponState>();
            var entity = world.CreateEntity();
            world.AddComponent(entity, new WeaponState { Ammo = 1 });

            // Act
            EntityComponentReflector.SetComponent(world, entity, new WeaponState { Ammo = 99 });

            // Assert
            Assert.Equal(99, world.GetComponent<WeaponState>(entity).Ammo);
        }

        [Fact]
        public void SetComponent_NullComponent_DoesNotThrow()
        {
            // Arrange
            using var world = new EntityRepository();
            // No registration needed if component is null
            var entity = world.CreateEntity();

            // Act + Assert (no exception)
            EntityComponentReflector.SetComponent(world, entity, null);
        }

        [Fact]
        public void SetComponent_MultipleTypes_AllApplied()
        {
            // Arrange
            using var world = new EntityRepository();
            world.RegisterComponent<WeaponState>();
            world.RegisterComponent<DeviceParams>();
            var entity = world.CreateEntity();
            var items = new List<object>
            {
                new WeaponState { Ammo = 10 },
                new DeviceParams { Json = "alpha" }
            };

            // Act
            foreach (var c in items)
                EntityComponentReflector.SetComponent(world, entity, c);

            // Assert
            Assert.Equal(10,      world.GetComponent<WeaponState>(entity).Ammo);
            Assert.Equal("alpha", world.GetComponent<DeviceParams>(entity).Json);
        }
    }
}
