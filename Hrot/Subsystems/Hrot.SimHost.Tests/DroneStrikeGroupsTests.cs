using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13088</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10 DW-27…DW-29; user: "the drones are expendables like ammo … create the
    /// individual drone entities in the group when the play starts") — a drone HQ's STOCK and the strike GROUP each request creates: the stock falls by the drones asked
    /// for; ONE group and N drones are asked to be created beside the HQ; once they exist the drones go under the group and it gets its play; two requests make two groups
    /// at once; an unused drone landing home goes back into the stock; a group with no live drone dissolves.
    /// </summary>
    public sealed class DroneStrikeGroupsTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const long Fpv = TkbEntityTypes.Drone_Fpv, Recon = TkbEntityTypes.Drone_Recon;

        public DroneStrikeGroupsTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();   // ⭐ CE-13090
            _w.RegisterComponent<EntityInfo>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<DroneStock>();
            _w.RegisterComponent<DroneHqLink>();
            _w.RegisterComponent<DroneBattery>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<UnitRoster>();
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterManagedComponent<PendingStrikeGroups>();
            _w.Bus.RegisterManaged<EntityCreationRequest>();
            _w.Bus.RegisterManaged<AssignBehaviorEvent>();
            _w.Bus.Register<CmdAssignSubordinate>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Post(int fpv = 6, int recon = 2)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(100f, 100f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new EntityInfo { Name = "Post", ForceId = ForceId.Friend });
            _w.AddComponent(e, new NetworkIdentity { Value = 7001 });
            _w.AddComponent(e, new Health { Current = 800f, Max = 800f });
            _w.AddComponent(e, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = Fpv, Count = fpv }, new() { Type = Recon, Count = recon } },
            }));
            return e;
        }

        private EntityCreationRequest[] Asked()
        {
            _w.Bus.SwapBuffers();
            return _w.Bus.ReadManaged<EntityCreationRequest>().ToArray();
        }

        /// <summary>What the creation pipeline would do on this node: the entity, with the request's initial components and its type.</summary>
        private Entity Create(EntityCreationRequest r)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new TkbIdentity { TkbType = r.TkbType });
            foreach (var c in r.InitialComponents!)
                switch (c)
                {
                    case SimTransform t: _w.AddComponent(e, t); break;
                    case EntityInfo i: _w.AddComponent(e, i); break;
                    case DroneHqLink l: _w.AddComponent(e, l); break;
                }
            if (r.TkbType != TkbEntityTypes.Unit_InfantrySquad)
            {
                _w.AddComponent(e, new DroneBattery { Remaining01 = 1f });
                _w.AddComponent(e, new FlightState { Airborne = 0 });
                _w.AddComponent(e, new Health { Current = 10f, Max = 10f });
            }
            return e;
        }

        private DroneStock Stock(Entity hq) => _w.GetComponentRO<DroneStock>(hq);

        /// <summary>
        /// ⭐ DW-27 / DW-28 — a request TAKES from the stock and asks for ONE group (an infantry-squad unit, named after its HQ, the HQ's force) and N drones of the asked
        /// types beside the launch point, each naming its HQ; a request for more than the stock holds changes nothing. 🔴 Red-proof: the stock not lowered ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_ARequest_TakesFromTheStock_AndAsksForOneGroupAndItsDrones()
        {
            var post = Post();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 3), (Recon, 1) }, "DroneStrike", "{}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Equal(1, DroneStocks.CountOf(Stock(post), Recon));
            Assert.Equal(4, Stock(post).Launched);
            var asked = Asked();
            Assert.Equal(5, asked.Length);
            var group = asked.Single(r => r.TkbType == TkbEntityTypes.Unit_InfantrySquad);
            Assert.Equal("Post strike 1", (string)((EntityInfo)group.InitialComponents!.Single(c => c is EntityInfo)).Name);
            var drones = asked.Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad).ToArray();
            Assert.Equal(new long[] { Fpv, Fpv, Fpv, Recon }, drones.Select(r => (long)r.TkbType).ToArray());
            foreach (var d in drones)
            {
                Assert.Equal(7001, ((DroneHqLink)d.InitialComponents!.Single(c => c is DroneHqLink)).Hq.Ref.NetworkId);
                var at = ((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position;
                Assert.InRange(Vector3.Distance(at, new Vector3(106f, 100f, 0f)), 0f, 3f);   // 6 m ahead of the post, side by side
                Assert.Equal(ForceId.Friend, ((EntityInfo)d.InitialComponents!.Single(c => c is EntityInfo)).ForceId);
            }
            // more than it holds: nothing changes, nothing is asked
            Assert.False(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 4) }, "DroneStrike", "{}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Empty(Asked());
        }

        /// <summary>
        /// ⭐ <c>CE-13085</c> (DW-22, DW-28) — a drone POST answers a <c>Strike</c> (<c>CulturalFeatureStrike</c>): ONE strike group of FPVs, as many as its pilot
        /// seats (3 when its control model states none) and no more than its stock — 6 FPVs ⇒ two strikes of 3, the third finds none and fails.
        /// 🔴 Red-proof (compiling mutant): the seat cap dropped (the whole stock) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13085_APostAnswersAStrike_WithOneGroupOfAsManyFpvsAsItsSeats()
        {
            var post = Post();
            var a = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(400f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref a, post, _w));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            var asked = Asked();
            Assert.Equal(4, asked.Length);                                                      // the group and its 3 FPVs
            Assert.Equal(3, asked.Count(r => (long)r.TkbType == Fpv));
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref a, post, _w));   // asked once: no second group
            Assert.Empty(Asked());
            var b = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(0f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref b, post, _w));
            Assert.Equal(0, DroneStocks.CountOf(Stock(post), Fpv));
            var c = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(0f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Failure, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref c, post, _w));   // none left
        }

        /// <summary>
        /// ⭐⭐ DW-28 — TWO requests ⇒ TWO groups at once: nothing is assigned while they do not exist here; once they do, each group gets ITS drones (and only its) and its
        /// play, and the wait is over. 🔴 Red-proof: assigning without waiting for every drone ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_TwoRequests_TwoGroupsAtOnce_EachGivenItsOwnDronesAndPlayOnceTheyExist()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "DroneStrike", "{\"Target\":1}"));
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 1) }, "DroneStrike", "{\"Target\":2}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            var asked = Asked();
            Assert.Equal(5, asked.Length);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, sys.Assigned);

            // the first group and only one of its drones arrive: still waiting
            var g1 = Create(asked[0]);
            var d1 = Create(asked[1]);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, sys.Assigned);
            var d2 = Create(asked[2]);
            var g2 = Create(asked[3]);
            var d3 = Create(asked[4]);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            Assert.Equal(2, sys.Assigned);
            Assert.False(_w.HasManagedComponent<PendingStrikeGroups>(post));
            _w.Bus.SwapBuffers();
            var assign = _w.Bus.Read<CmdAssignSubordinate>().ToArray();
            Assert.Equal(3, assign.Length);
            Assert.Contains(assign, a => a.Subordinate == d1 && a.Commander == g1);
            Assert.Contains(assign, a => a.Subordinate == d2 && a.Commander == g1);
            Assert.Contains(assign, a => a.Subordinate == d3 && a.Commander == g2);
            var plays = _w.Bus.ReadManaged<AssignBehaviorEvent>().ToArray();
            Assert.Equal("{\"Target\":1}", plays.Single(p => p.Entity == g1).JsonParams);
            Assert.Equal("{\"Target\":2}", plays.Single(p => p.Entity == g2).JsonParams);
        }

        /// <summary>⭐ DW-29 — drones that never came within the wait go back into the stock (the ones that did are not counted twice).</summary>
        [Fact]
        public void CE13088_DronesThatNeverCame_GoBackIntoTheStock()
        {
            var post = Post(fpv: 4);
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 3) }, "DroneStrike", "{}"));
            var asked = Asked();
            Create(asked[1]);   // one drone came, the group and two did not
            _w.SetSingleton(new GlobalTime { TotalTime = DroneStrikeGroupSystem.GiveUpSeconds + 1 });
            sys.Execute(_w, 0.1f);
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.False(_w.HasManagedComponent<PendingStrikeGroups>(post));
        }

        /// <summary>
        /// ⭐⭐ DW-29 — an UNUSED drone back home (alive, on the ground, near the launch point, after it has flown) goes back into the stock and is removed; one that has not
        /// flown, one far away and a wreck stay as they are. 🔴 Red-proof: the "has flown" test dropped ⇒ a freshly created drone is taken back at once ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_AnUnusedDroneLandingHome_GoesBackIntoTheStock()
        {
            var post = Post(fpv: 2);
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "", ""));
            var asked = Asked();
            var fresh = Create(asked[1]);
            var back = Create(asked[2]);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, Stock(post).Recovered);   // nothing has flown yet
            Assert.True(_w.IsAlive(fresh));

            _w.SetComponent(back, new DroneBattery { Remaining01 = 0.7f });   // it flew and came back
            var far = Create(asked[1]);
            _w.SetComponent(far, new DroneBattery { Remaining01 = 0.7f });
            _w.SetComponent(far, new SimTransform { Position = new Vector3(400f, 100f, 0f), Rotation = Quaternion.Identity });
            var wreck = Create(asked[1]);
            _w.SetComponent(wreck, new DroneBattery { Remaining01 = 0.7f });
            _w.SetComponent(wreck, new Health { Current = 0f, Max = 10f });
            sys.Execute(_w, 0.1f);
            Assert.Equal(1, sys.Recovered);
            Assert.Equal(1, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Equal(1, Stock(post).Recovered);
            Assert.False(_w.IsAlive(back));
            Assert.True(_w.IsAlive(far) && _w.IsAlive(wreck) && _w.IsAlive(fresh));
        }

        /// <summary>
        /// ⭐ DW-29 — a strike group with no live drone left DISSOLVES; one with a drone still alive does not; a unit that is not a strike group (an authored squad) is never
        /// touched, even with no live member. 🔴 Red-proof: the name check dropped ⇒ the authored squad dissolves ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_AStrikeGroupWithNoLiveDrone_Dissolves()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Entity Unit(string name, Entity member)
            {
                var g = _w.CreateEntity();
                _w.AddComponent(g, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad });
                _w.AddComponent(g, new EntityInfo { Name = name, ForceId = ForceId.Friend });
                var roster = new UnitRoster();
                roster.SubordinateEntities[0] = member;
                roster.Count = 1;
                _w.AddComponent(g, roster);
                return g;
            }
            var dead = _w.CreateEntity();
            var live = _w.CreateEntity();
            _w.DestroyEntity(dead);
            var spent = Unit("Post strike 1", dead);
            var flying = Unit("Post strike 2", live);
            var authored = Unit("Second squad", dead);
            sys.Execute(_w, 0.1f);
            Assert.Equal(1, sys.Dissolved);
            Assert.False(_w.IsAlive(spent));
            Assert.True(_w.IsAlive(flying) && _w.IsAlive(authored));
            Assert.True(DroneStrikeGroups.IsStrikeGroupName("Post strike 12"));
            Assert.False(DroneStrikeGroups.IsStrikeGroupName("Post strike team"));
        }

        /// <summary>
        /// ⭐ §12.2 slice ③ (CE-13027 → CE-13088) — a damaged HQ launches nothing until its repair time has passed since it was first damaged; a destroyed one never.
        /// 🔴 Red-proof: the repair test dropped ⇒ the damaged post launches ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_ADamagedHq_LaunchesNothingUntilRepaired()
        {
            var post = Post();
            var type = new Fdp.Toolkit.Tkb.Domain.DroneHqDto { RepairSeconds = 120f };
            Assert.True(DroneHqs.CanLaunch(_w, post, 10.0, type));
            _w.SetComponent(post, new Health { Current = 500f, Max = 800f, StateSince = 100.0 });
            Assert.False(DroneHqs.CanLaunch(_w, post, 150.0, type));
            Assert.True(DroneHqs.CanLaunch(_w, post, 221.0, type));
            Assert.True(DroneHqs.CanLaunch(_w, post, 150.0, null));   // a launcher with no HQ data: while it stands
            _w.SetComponent(post, new Health { Current = 0f, Max = 800f, StateSince = 100.0 });
            Assert.False(DroneHqs.CanLaunch(_w, post, 900.0, type));
        }

        /// <summary>⭐⭐ R-2084 — a steady frame (drones in the air, a group flying, nothing pending) allocates nothing.</summary>
        [Fact]
        public void CE13088_ASteadyFrame_AllocatesNothing()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "DroneStrike", "{}"));
            foreach (var r in Asked()) Create(r);
            sys.Execute(_w, 0.1f);
            for (int i = 0; i < 5; i++) sys.Execute(_w, 0.1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) sys.Execute(_w, 0.1f);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ── ⭐ CE-13090 (Drone_War §14.11 DW-31) — any platform launches ─────────────────────────────────────────────────────────────────────────────────

        private Entity Carrier(bool airborne)
        {
            var e = Post(fpv: 4, recon: 0);
            _w.SetComponent(e, new SimTransform { Position = new Vector3(2_000f, 0f, 60f), Rotation = Quaternion.Identity });
            _w.SetComponent(e, new EntityInfo { Name = "Helicopter", ForceId = ForceId.Friend });
            _w.AddComponent(e, new FlightState { Airborne = airborne ? (byte)1 : (byte)0 });
            _w.AddComponent(e, new SimVelocity { Linear = new Vector3(30f, 0f, 0f) });
            return e;
        }

        /// <summary>
        /// ⭐⭐ DW-31 — a FLYING platform releases its drones IN THE AIR: under it (<see cref="DroneStrikeGroups.DropBelowM"/>), at its velocity; the group still forms at the
        /// platform. 🔴 Red-proof: the flight test dropped (every platform launches as on the ground) ⇒ the drones sit 6 m ahead at the heli's height with no velocity ⇒ red.
        /// </summary>
        [Fact]
        public void CE13090_AFlyingPlatform_ReleasesItsDronesUnderIt_AtItsSpeed()
        {
            var heli = Carrier(airborne: true);
            Assert.True(DroneStrikeGroups.Request(_w, heli, new[] { (Fpv, 4) }, "SwarmDefendArea", "{}"));
            Assert.Equal(0, DroneStocks.CountOf(Stock(heli), Fpv));
            var drones = Asked().Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad).ToArray();
            Assert.Equal(4, drones.Length);
            foreach (var d in drones)
            {
                var at = ((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position;
                Assert.Equal(60f - DroneStrikeGroups.DropBelowM, at.Z, 3);
                Assert.InRange(MathF.Abs(at.X - 2_000f), 0f, 0.01f);   // under it, side by side
                Assert.Equal(new Vector3(30f, 0f, 0f), ((SimVelocity)d.InitialComponents!.Single(c => c is SimVelocity)).Linear);
            }
        }

        /// <summary>⭐ DW-31 — the same carrier ON ITS GEAR launches as a truck does: beside it, ahead, with no velocity given.</summary>
        [Fact]
        public void CE13090_APlatformOnTheGround_ReleasesItsDronesBesideIt()
        {
            var heli = Carrier(airborne: false);
            Assert.True(DroneStrikeGroups.Request(_w, heli, new[] { (Fpv, 2) }, "SwarmDefendArea", "{}"));
            foreach (var d in Asked().Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad))
            {
                Assert.InRange(Vector3.Distance(((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position, new Vector3(2_006f, 0f, 60f)), 0f, 2f);
                Assert.DoesNotContain(d.InitialComponents!, c => c is SimVelocity);
            }
        }
    }
}
