using System;
using System.Collections.Generic;
using Xunit;
using Fdp.Core;
using Fdp.Core.Internal;
using System.Runtime.InteropServices;

namespace Fdp.Core.Tests
{
    // ⭐ CE-16024 — PRODUCTION components (SimTransform / SimVelocity), not fixtures: a bare
    //   `new EntityRepository()` registers no systems, so nothing acts on them.

    public unsafe class EntityLifecycleTests : IDisposable
    {
        private EntityRepository _repo;
        private NativeEventStream<EntityLifecycleEvent> _lifecycleStream;

        public EntityLifecycleTests()
        {
            _repo = new EntityRepository();
            _repo.RegisterComponent<SimTransform>();
            _repo.RegisterComponent<SimVelocity>();

            _lifecycleStream = new NativeEventStream<EntityLifecycleEvent>(1024);
            _repo.RegisterLifecycleStream(_lifecycleStream);
        }

        public void Dispose()
        {
            _repo.Dispose();
            _lifecycleStream.Dispose();
        }

        [Fact]
        public void CreateEntity_EmitsEvent()
        {
            var e = _repo.CreateEntity();
            
            // Verify Event
            _lifecycleStream.Swap(); // Move to read buffer
            var events = _lifecycleStream.Read();
            
            Assert.Single(events.ToArray());
            Assert.Equal(LifecycleEventType.Created, events[0].Type);
            Assert.Equal(e, events[0].Entity);
        }
    }
}
