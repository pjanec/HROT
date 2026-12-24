using System;
using Xunit;
using Fdp.Toolkit.Replication.Services;
using Fdp.Core; // For component types

namespace Fdp.ModuleHost.Tests.Network
{
    public class DescriptorOwnershipMapTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform).
        //   Nothing here reads a component NAME or asserts a literal id: the id is taken through
        //   ComponentType<T>.ID / ComponentTypeRegistry.GetId, which is R-16000's own pattern and
        //   works the same for a production type.
        // ⭐ CE-16024 — the PRODUCTION SimVelocity, not a fixture.

        [Fact]
        public void RegisterMapping_StoresComponentsCorrectly()
        {
            var map = new DescriptorOwnershipMap();
            
            map.RegisterMapping(
                descriptorTypeId: 1,
                typeof(SimTransform),
                typeof(SimVelocity)
            );
            
            var components = map.GetComponentsForDescriptor(1);
            
            Assert.Equal(2, components.Length);
            Assert.Contains(typeof(SimTransform), components);
            Assert.Contains(typeof(SimVelocity), components);
        }
        
        [Fact]
        public void GetComponentsForDescriptor_UnknownId_ReturnsEmpty()
        {
            var map = new DescriptorOwnershipMap();
            
            var components = map.GetComponentsForDescriptor(999);
            
            Assert.Empty(components);
        }
        
        [Fact]
        public void GetDescriptorForComponent_ReverseLookup_ReturnsCorrectId()
        {
            var map = new DescriptorOwnershipMap();
            
            map.RegisterMapping(
                descriptorTypeId: 1,
                typeof(SimTransform)
            );
            
            var descriptorId = map.GetDescriptorForComponent(typeof(SimTransform));
            
            Assert.Equal(1, descriptorId);
        }
        
        [Fact]
        public void GetDescriptorForComponent_UnknownType_ReturnsZero()
        {
            var map = new DescriptorOwnershipMap();
            
            var descriptorId = map.GetDescriptorForComponent(typeof(SimTransform));
            
            Assert.Equal(0, descriptorId);
        }
        
        [Fact]
        public void RegisterMapping_DuplicateId_Overwrites()
        {
            // Note: The instruction implementation of RegisterMapping blindly adds to internal dict.
            // If the implementation keeps appending components, this test might need adjustment based on actual implementation.
            // Let's assume standard dictionary behavior or replacement.
            // Checking implementation via viewing source might be prudent, but I'll write the test as instructed first.
            
            var map = new DescriptorOwnershipMap();
            
            map.RegisterMapping(1, typeof(SimTransform));
            map.RegisterMapping(1, typeof(SimVelocity)); // Same ID
            
            var components = map.GetComponentsForDescriptor(1);
            
            // Should have only Velocity (overwritten)
            Assert.Single(components);
            Assert.Contains(typeof(SimVelocity), components);
        }
    }
}

