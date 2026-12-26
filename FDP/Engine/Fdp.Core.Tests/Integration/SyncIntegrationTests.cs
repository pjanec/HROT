using Xunit;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Core;
using System.Linq;

namespace Fdp.Tests.Integration
{
    public class SyncIntegrationTests
    {
        // ⭐ CE-16024 — the PRODUCTION managed record DeviceParams, not a fixture. ⚠ 239 was
        //   GlobalComponentIds.AnimationExecutorState, a LIVE production id.

        [Fact]
         public void FullSystemSync_GDB_Scenario()
         {
             // Setup: Create live world with entities
             using var live = new EntityRepository();
             using var replica = new EntityRepository();
             
             live.RegisterComponent<SimTransform>();
             live.RegisterComponent<SimVelocity>();
             live.RegisterManagedComponent<DeviceParams>();
             
             replica.RegisterComponent<SimTransform>();
             replica.RegisterComponent<SimVelocity>();
             replica.RegisterManagedComponent<DeviceParams>();
             
             // Create 1000 entities in live
             for (int i = 0; i < 1000; i++)
             {
                 var e = live.CreateEntity();
                 live.AddComponent(e, new SimTransform { Position = new WorldPoint((float)(i), (float)(i * 2), (float)(0f)) });
                 live.AddComponent(e, new SimVelocity { Linear = new System.Numerics.Vector3((float)(1), (float)(1), (float)(0f)) });
                 live.AddComponent(e, new DeviceParams { Json = $"Unit_{i}" });
             }
             
             // Execute: GDB sync (full, no mask)
             replica.SyncFrom(live);
             
             // Verify: All data copied correctly
             for (int i = 0; i < 1000; i++)
             {
                 var liveEntity = new Entity(i, 1);
                 var replicaEntity = new Entity(i, 1); 
                 
                 Assert.True(replica.IsAlive(replicaEntity));
                 
                 var livePos = live.GetComponentRO<SimTransform>(liveEntity);
                 var replicaPos = replica.GetComponentRO<SimTransform>(replicaEntity);
                 Assert.Equal(livePos.Position.X, replicaPos.Position.X);
                 Assert.Equal(livePos.Position.Y, replicaPos.Position.Y);
                 
                 var liveIdentity = live.GetManagedComponentRO<DeviceParams>(liveEntity);
                 var replicaIdentity = replica.GetManagedComponentRO<DeviceParams>(replicaEntity);
                 Assert.Same(liveIdentity, replicaIdentity);  // Shallow copy!
             }
             
             // Verify: Global version matches
             Assert.Equal(live.GlobalVersion, replica.GlobalVersion);
         }
         
         [Fact]
         public void FilteredSync_SoD_Scenario()
         {
             // Similar test but with mask filtering
             using var live = new EntityRepository();
             using var snapshot = new EntityRepository(); // SoD
             
             live.RegisterComponent<SimTransform>();
             live.RegisterComponent<SimVelocity>();
             
             snapshot.RegisterComponent<SimTransform>();
             snapshot.RegisterComponent<SimVelocity>();
             
             var entity = live.CreateEntity();
             live.AddComponent(entity, new SimTransform { Position = new WorldPoint((float)(10), (float)(0f), (float)(0f)) });
             live.AddComponent(entity, new SimVelocity { Linear = new System.Numerics.Vector3((float)(5), (float)(0f), (float)(0f)) });
             
             var mask = new BitMask512();
             mask.SetBit(ComponentType<SimTransform>.ID);
             
             snapshot.SyncFrom(live, mask);
             
             // Verify: Only SimTransform copied, SimVelocity NOT copied
             // Reconstruct entity ID
             var snapEntity = new Entity(entity.Index, entity.Generation);
             
             Assert.True(snapshot.HasComponent<SimTransform>(snapEntity));
             Assert.False(snapshot.HasComponent<SimVelocity>(snapEntity));
             
             // Check data
             Assert.Equal(10f, snapshot.GetComponentRO<SimTransform>(snapEntity).Position.X);
         }
    }
}
