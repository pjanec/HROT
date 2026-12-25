using Xunit;
using Fdp.Core;
using Fdp.ModuleHost.Providers;
using System.Threading.Tasks;
using System.Collections.Generic;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.ModuleHost.Tests.Concurrency
{
    public class ProviderConcurrencyTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform).
        //   Nothing here reads a component NAME or asserts a literal id: the id is taken through
        //   ComponentType<T>.ID / ComponentTypeRegistry.GetId, which is R-16000's own pattern and
        //   works the same for a production type.
        
        [Fact]
        public async Task OnDemandProvider_ConcurrentAcquire_ThreadSafe()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            
            for (int i = 0; i < 100; i++)
            {
                var e = live.CreateEntity();
                live.AddComponent(e, new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
            }
            
            var acc = new EventAccumulator();
            var mask = new BitMask512();
            mask.SetBit(ComponentType<SimTransform>.ID);
            
            var provider = new OnDemandProvider(live, acc, mask);
            
            // 10 threads concurrently acquiring and releasing
            var tasks = new Task[10];
            var views = new List<ISimulationView>[10];
            
            for (int i = 0; i < 10; i++)
            {
                views[i] = new List<ISimulationView>();
                int threadId = i;
                
                tasks[i] = Task.Run(() =>
                {
                    // Each thread acquires 5 views
                    for (int j = 0; j < 5; j++)
                    {
                        var view = provider.AcquireView();
                        lock (views[threadId]) 
                        {
                            views[threadId].Add(view);
                        }
                        
                        // Verify view has data
                        int count = view.Query().Build().Count();
                        
                        Assert.Equal(100, count);
                    }
                });
            }
            
            await Task.WhenAll(tasks);
            
            // Release all views
            for (int i = 0; i < 10; i++)
            {
                foreach (var view in views[i])
                {
                    provider.ReleaseView(view);
                }
            }
            
            // No exceptions = thread-safe ✅
        }
    }
}

