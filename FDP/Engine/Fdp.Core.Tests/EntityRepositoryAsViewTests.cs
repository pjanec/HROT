using Xunit;
using Fdp.Core;
using Fdp.Core.Internal; // For UnsafeShim in tests
using Fdp.ModuleHost.Abstractions;
using System;
using Fdp.Toolkit.Behavior.Devices;

namespace Fdp.Tests
{
    public class EntityRepositoryAsViewTests
    {
        // ⭐ CE-16024 — the PRODUCTION DeviceParams (a managed record, [DataPolicy(NoScenario)] so it IS
        //   recorded and replayed), not a fixture. Its one init-only string carries what Name carried.

        [Fact]
        public void EntityRepository_ImplementsISimulationView()
        {
            using var repo = new EntityRepository();
            Assert.True(repo is ISimulationView);
        }

        [Fact]
        public void Tick_ReturnsGlobalVersion()
        {
             using var repo = new EntityRepository();
             repo.SetGlobalVersion(42);
             var view = (ISimulationView)repo;
             Assert.Equal(42u, view.Tick);
        }
        
        [Fact]
        public void Time_ReturnsSimulationTime()
        {
             using var repo = new EntityRepository();
             repo.SetSimulationTime(123.45f);
             var view = (ISimulationView)repo;
             Assert.Equal(123.45f, view.Time);
        }

        [Fact]
        public void GetComponentRO_WorksThroughInterface()
        {
             using var repo = new EntityRepository();
             repo.RegisterUnmanagedComponent<SimTransform>();
             var e = repo.CreateEntity();
             
             var pos = new SimTransform { Position = new WorldPoint(10f, 20f, 0f) };
             // Call internal method directly (accessible via InternalsVisibleTo)
             repo.AddUnmanagedComponent(e, pos);
             
             var view = (ISimulationView)repo;
             ref readonly var p = ref view.GetComponentRO<SimTransform>(e);
             
             Assert.Equal(10, p.Position.X);
             Assert.Equal(20, p.Position.Y);
        }
        
        [Fact]
        public void GetManagedComponentRO_WorksThroughInterface()
        {
             using var repo = new EntityRepository();
             repo.RegisterManagedComponent<DeviceParams>();
             var e = repo.CreateEntity();
             
             var data = new DeviceParams { Json = "Test" };
             repo.AddManagedComponent(e, data);
             
             var view = (ISimulationView)repo;
             var retrieved = view.GetManagedComponentRO<DeviceParams>(e);
             
             Assert.Same(data, retrieved);
             Assert.Equal("Test", retrieved.Json);
        }
        
        [Fact]
        public void IsAlive_WorksThroughInterface()
        {
             using var repo = new EntityRepository();
             var e = repo.CreateEntity();
             
             var view = (ISimulationView)repo;
             Assert.True(view.IsAlive(e));
             
             repo.DestroyEntity(e);
             Assert.False(view.IsAlive(e));
        }
    }
}
