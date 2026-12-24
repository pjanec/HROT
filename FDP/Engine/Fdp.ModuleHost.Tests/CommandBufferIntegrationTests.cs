using System;
using System.Threading;
using Xunit;
using Fdp.Core;
using Fdp.ModuleHost;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Providers;
using Fdp.Interfaces;

namespace Fdp.ModuleHost.Tests
{
    public class CommandBufferIntegrationTests
    {
        // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture. Value → Position.X.

        [TickMode(TickPolicy.EveryFrame)]
        private class CommandModule : IEcsModule
        {
            public string Name => "CommandModule";
            
            // We must override Policy to ensure 2000ms timeout is used.
            // Tier => Fast defaults to 15ms timeout otherwise.
            public ExecutionPolicy Policy => ExecutionPolicy.FastReplica().WithTimeout(2000);

            // Legacy properties (unused by Policy now)
            public ModuleTier Tier => ModuleTier.Fast; 
            public int UpdateFrequency => 1;
            
            public bool DidRun { get; private set; }
            public Action<ISimulationView, IEntityCommandBuffer>? OnTick;

            public void Tick(ISimulationView view, float deltaTime)
            {
                DidRun = true;
                var cmd = view.GetCommandBuffer();
                OnTick?.Invoke(view, cmd);
            }
        }

        [Fact]
        public void Module_CanAcquireCommandBuffer()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var module = new CommandModule();
            bool acquired = false;
            module.OnTick = (view, cmd) => 
            {
                Assert.NotNull(cmd);
                acquired = true;
            };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            kernel.Update(0.016f);
            
            Assert.True(module.DidRun);
            Assert.True(acquired);
        }

        [Fact]
        public void Module_CanQueueCreateEntity()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var module = new CommandModule();
            module.OnTick = (view, cmd) => 
            {
                cmd.CreateEntity();
            };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            kernel.Update(0.016f);

            Assert.Equal(1, live.EntityCount);
        }

        [Fact]
        public void Module_CanQueueAddComponent()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>(); // Must be registered on live
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            // Pre-create entity on live
            var e = live.CreateEntity();
            live.Tick();
            
            var module = new CommandModule();
            module.OnTick = (view, cmd) => 
            {
                // cmd.AddComponent takes Entity. In Module (View), we see Entity e.
                // We queue AddComponent to e.
                // Note: e in View matches e in Live (if GDB is synced)
                cmd.AddComponent(e, new SimTransform { Position = new WorldPoint(100, 0f, 0f) });
            };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            kernel.Update(0.016f);

            Assert.True(live.HasComponent<SimTransform>(e));
            Assert.Equal(100f, live.GetComponentRO<SimTransform>(e).Position.X);
        }

        [Fact]
        public void MultipleModules_IndependentCommandBuffers()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            // Fix: Register schema for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var m1 = new CommandModule { };
            m1.OnTick = (view, cmd) => cmd.CreateEntity();
            
            var m2 = new CommandModule { };
            m2.OnTick = (view, cmd) => cmd.CreateEntity();

            kernel.RegisterModule(m1);
            kernel.RegisterModule(m2);
            kernel.InitializeForTest();
            kernel.Update(0.016f);

            Assert.Equal(2, live.EntityCount);
        }

        [Fact]
        public void CommandPlayback_AppliesInOrder()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var module = new CommandModule();
            module.OnTick = (view, cmd) => 
            {
                var e = cmd.CreateEntity();
                cmd.AddComponent(e, new SimTransform { Position = new WorldPoint(1, 0f, 0f) });
                cmd.SetComponent(e, new SimTransform { Position = new WorldPoint(2, 0f, 0f) });
            };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            kernel.Update(0.016f);

            Assert.Equal(1, live.EntityCount);
            // Get first entity
            var entity = live.Query().Build().FirstOrNull();
            
            Assert.NotEqual(Entity.Null, entity);
            Assert.Equal(2f, live.GetComponentRO<SimTransform>(entity).Position.X);
        }

        [Fact]
        public void CommandBuffer_ClearsAfterPlayback_NoPersistence()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var module = new CommandModule();
            int callCount = 0;
            module.OnTick = (view, cmd) => 
            {
                // Only queue command on first frame
                if (callCount == 0)
                {
                    cmd.CreateEntity();
                }
                callCount++;
            };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            
            // Frame 1: Module runs, queues command. Kernel plays back.
            kernel.Update(0.016f);
            Assert.Equal(1, live.EntityCount); // Command executed
            
            // Frame 2: Module runs (no new commands). Kernel SHOULD play back empty buffer (no-op).
            // If buffer wasn't cleared, it would replay CreateEntity -> Count = 2.
            kernel.Update(0.016f);
            Assert.Equal(1, live.EntityCount); // Still 1
        }
    
        [Fact]
        public void EmptyCommandBuffer_NoOp()
        {
            using var live = new EntityRepository();
            var acc = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, acc);
            
            // Fix: Register component for internal providers (GDB)
            kernel.SetSchemaSetup(r => r.RegisterComponent<SimTransform>());
            
            var module = new CommandModule();
            module.OnTick = (view, cmd) => { /* Do nothing */ };

            kernel.RegisterModule(module);
            kernel.InitializeForTest();
            kernel.Update(0.016f);
            
            Assert.True(module.DidRun);
            Assert.Equal(0, live.EntityCount);
        }
    }
}
