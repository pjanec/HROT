using System;
using System.Numerics;
using Xunit;
using Fdp.Core;

namespace Fdp.Tests
{
    [Collection("ComponentTests")]
    public class AuthorityTests
    {
        public AuthorityTests()
        {
            ComponentTypeRegistry.Clear();
        }

        [Fact]
        public void SetAuthority_UpdatesMask()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform());
            
            Assert.False(repo.HasAuthority<SimTransform>(e));
            
            repo.SetAuthority<SimTransform>(e, true);
            Assert.True(repo.HasAuthority<SimTransform>(e));
            
            repo.SetAuthority<SimTransform>(e, false);
            Assert.False(repo.HasAuthority<SimTransform>(e));
        }
        
        [Fact]
        public void SetAuthority_ThrowsIfComponentMissing()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e = repo.CreateEntity();
            // No component added
            
            Assert.Throws<InvalidOperationException>(() => repo.SetAuthority<SimTransform>(e, true));
        }
        
        [Fact]
        public void Query_WithOwned_FiltersCorrectly()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform());
            repo.SetAuthority<SimTransform>(e1, true); // Owned
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform());
            // Not owned (default)
            
            int count = 0;
            foreach (var e in repo.Query().WithOwned<SimTransform>().Build())
            {
                count++;
                Assert.Equal(e1, e);
            }
            
            Assert.Equal(1, count);
        }
        
        [Fact]
        public void Query_WithoutOwned_FiltersCorrectly()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e1 = repo.CreateEntity();
            repo.AddComponent(e1, new SimTransform());
            repo.SetAuthority<SimTransform>(e1, true); // Owned
            
            var e2 = repo.CreateEntity();
            repo.AddComponent(e2, new SimTransform());
            // Not owned
            
            int count = 0;
            // Should match e2
            foreach (var e in repo.Query().With<SimTransform>().WithoutOwned<SimTransform>().Build())
            {
                count++;
                Assert.Equal(e2, e);
            }
            
            Assert.Equal(1, count);
        }
    }
}
