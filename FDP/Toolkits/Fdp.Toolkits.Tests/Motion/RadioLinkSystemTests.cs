using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13027</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.2 slice ②) — an AI drone's link to its HQ (the drone team post): <see cref="DroneLinkSystem"/>
    /// writes the drone's own <see cref="DroneLink"/> from the ONE station rule (<see cref="DroneHqs.StationOf"/>) and the ONE link rule (<see cref="RemoteLinks.Of"/>):
    /// quality 1 near the post · lost beyond the type's range (default 3 000 m) · lost once the post is destroyed (health 0) · a drone no HQ names is left alone ·
    /// a steady frame allocates nothing. 🔴 Red-proofs: StationOf ignoring the HQ ⇒ the near drone is lost; <c>Stands</c> ignoring health ⇒ the destroyed post still links.
    /// </summary>
    public sealed class DroneLinkSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();

        public DroneLinkSystemTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<DroneLink>();
            _w.RegisterComponent<DroneHqLink>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Post(Vector3 at, float health = 800f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            _w.AddComponent(e, new NetworkIdentity { Value = 7000 + e.Index });
            _w.AddComponent(e, new Health { Current = health, Max = 800f });
            return e;
        }

        private Entity Drone(Vector3 at, Entity hq)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            if (!hq.IsNull) _w.AddComponent(e, new DroneHqLink { Hq = new EntityLink(new EntityRef(_w.GetComponentRO<NetworkIdentity>(hq).Value)) });
            return e;
        }

        private void Tick() { ControlledBy.PrepareFrame(_w); new DroneLinkSystem().Execute(_w, 1f / 60f); }

        [Fact]
        public void CE13027_AnAiDronesLink_RunsToItsPost_LostBeyondRangeOrWhenThePostIsDestroyed()
        {
            var post = Post(new Vector3(0f, 0f, 2f));
            var near = Drone(new Vector3(500f, 0f, 60f), post);
            var far = Drone(new Vector3(3500f, 0f, 60f), post);
            var loose = Drone(new Vector3(10f, 0f, 60f), Entity.Null);
            Tick();
            Assert.Equal((1f, (byte)0), (_w.GetComponentRO<DroneLink>(near).Quality, _w.GetComponentRO<DroneLink>(near).Lost));
            Assert.Equal((byte)1, _w.GetComponentRO<DroneLink>(far).Lost);
            Assert.False(_w.HasComponent<DroneLink>(loose), "a drone no HQ names is not this system's");
            Assert.Equal(post, DroneHqs.StationOf(_w, near).Station);

            _w.SetComponent(post, new Health { Current = 0f, Max = 800f });   // the post destroyed (DW-10)
            Tick();
            Assert.Equal((byte)1, _w.GetComponentRO<DroneLink>(near).Lost);
            Assert.Null(DroneHqs.StationOf(_w, near).At);
        }

        /// <summary>⭐ An HQ named but not on this node yet (a load still arriving) is unknown, not gone: no link is written (📐 front-team-post's first frame read "lost").
        /// 🔴 Red-proof: drop the unresolved check ⇒ the drone is written lost.</summary>
        [Fact]
        public void CE13027_AnHqNotArrivedYet_WritesNoLink()
        {
            var drone = _w.CreateEntity();
            _w.AddComponent(drone, new SimTransform { Position = new Vector3(10f, 0f, 60f) });
            _w.AddComponent(drone, new DroneHqLink { Hq = new EntityLink(new EntityRef(9999)) });   // a network id no entity here has
            Tick();
            Assert.False(_w.HasComponent<DroneLink>(drone));
        }

        [Fact]
        public void CE13027_ASteadyFrame_AllocatesNothing()
        {
            var post = Post(new Vector3(0f, 0f, 2f));
            for (int i = 0; i < 8; i++) Drone(new Vector3(100f * i, 0f, 60f), post);
            var sys = new DroneLinkSystem();
            ControlledBy.PrepareFrame(_w); sys.Execute(_w, 1f / 60f); sys.Execute(_w, 1f / 60f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) sys.Execute(_w, 1f / 60f);   // this system's frames (the device pre-pass is ControlledBy's own, railed there)
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
