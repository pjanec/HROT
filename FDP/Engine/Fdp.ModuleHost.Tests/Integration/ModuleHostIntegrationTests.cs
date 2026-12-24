using System;
using Xunit;
using Fdp.Core;
using Fdp.ModuleHost;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.ModuleHost.Tests.Integration
{
    public class ModuleHostIntegrationTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform).

        [Fact]
        public void EndToEnd_ModuleReceivesCorrectData()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            
            var entity = live.CreateEntity();
            live.AddComponent(entity, new SimTransform { Position = new WorldPoint(10, 20, 0f) });
            
            var accumulator = new EventAccumulator();
            using var kernel = new ModuleHostKernel(live, accumulator);
            
            // Fix: Register component schema for internal providers
            kernel.SetSchemaSetup(repo => 
            {
                repo.RegisterComponent<SimTransform>();
            });
            
            var testModule = new TestModule();
            kernel.RegisterModule(testModule);
            kernel.InitializeForTest(); // REQUIRED: Initialize kernel before updates
            
            // Sync initial state is needed?
            // Update logic: SyncFrom happens inside Update.
            // But Live should be Ticked usually to increment version?
            // SyncFrom checks version.
            live.Tick(); 
            
            // Run one frame
            kernel.Update(1.0f / 60.0f);
            
            // Verify module received correct data
            Assert.True(testModule.DidRun);
            Assert.Equal(1, testModule.EntityCount);
            Assert.Equal(10, testModule.LastSeenX);
        }

        [TickMode(TickPolicy.EveryFrame)]
        private class TestModule : IEcsModule
        {
            public string Name => "Test";
            public ModuleTier Tier => ModuleTier.Fast;
            public int UpdateFrequency => 1;
            
            // Fix: Override policy to prevent timeout on slow runners (which leads to zombie tasks and AVs)
            public ExecutionPolicy Policy => ExecutionPolicy.FastReplica().WithTimeout(2000);
            
            public bool DidRun { get; private set; }
            public int LastSeenX { get; private set; }
            public int EntityCount { get; private set; }
            
            public void Tick(ISimulationView view, float deltaTime)
            {
                DidRun = true;
                
                view.Query().With<SimTransform>().Build().ForEach(e => 
                {
                    EntityCount++;
                    var pos = view.GetComponentRO<SimTransform>(e);
                    LastSeenX = (int)pos.Position.X;
                });
            }
        }
    }
}

