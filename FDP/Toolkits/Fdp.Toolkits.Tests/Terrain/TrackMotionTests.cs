using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3613</c> (D1) / <c>CE-3614</c> (D2) — 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a, PLAN §2 stage D. The lift-house template
    /// (three storeys, a shaft at x 8–10 / y 2–4, a landing door <c>lift-&lt;n&gt;</c> on each storey at (8, 3)) placed at the origin; a Lift Car in its shaft at (9, 3) facing west.
    /// </summary>
    public sealed class TrackMotionTests : IDisposable
    {
        private const float Dt = 0.05f;
        private static readonly Quaternion West = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
        private readonly EntityRepository _w = new();
        private readonly TerrainWorld _world = LiftHouse();
        private readonly TrackMotionSystem _sys = new();

        public TrackMotionTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Track>();
            _w.RegisterComponent<TrackState>();
            _w.RegisterComponent<TrackCoupling>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<Aboard>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<DoorState>();
            _w.RegisterManagedComponent<TerrainObjectKey>();
            _w.RegisterEvent<TrackCallEvent>();
            _w.RegisterEvent<DoorCommandEvent>();
            _w.SetSingletonManaged(_world);
        }

        public void Dispose() => _w.Dispose();

        private static TerrainWorld LiftHouse()
        {
            var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range");
            const string json = """
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"lift-house","label":"L","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
                """;
            return TerrainWorldParser.Parse(json, "lift-test", TerrainAssets.ForFolder(folder));
        }

        private Entity Car(float z = 0f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(9f, 3f, z), Rotation = West });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Track { Kind = TrackKind.Vertical, Speed = 1.5f, DoorSeconds = 2f });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private Entity Body(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            return e;
        }

        private void Tick() { _sys.Execute(_w, Dt); _w.Bus.SwapBuffers(); }

        private void Call(Entity car, params byte[] stops) { foreach (var s in stops) _w.Bus.Publish(new TrackCallEvent { Car = car, Stop = s }); _w.Bus.SwapBuffers(); }

        private TrackState State(Entity car) => _w.GetComponentRO<TrackState>(car);

        private float Z(Entity e) => _w.GetComponentRO<SimTransform>(e).Position.Z;

        private List<Vector3> Stops()
        {
            var list = new List<Vector3>();
            TrackStops.Of(_world, TrackKind.Vertical, new Vector3(9f, 3f, 0f), MathF.PI, null, list);
            return list;
        }

        /// <summary>Runs until <paramref name="until"/> or <paramref name="seconds"/>; true when it held.</summary>
        private bool Run(Func<bool> until, float seconds)
        {
            for (float t = 0; t < seconds; t += Dt) { Tick(); if (until()) return true; }
            return false;
        }

        /// <summary>⭐ <c>CE-16015</c> — a same-terrain reload keeps the world instance: the car under this handle is another car, so its stops are found again.
        /// Here it stands where there are none. 🔴 Red-proof: the epoch check dropped ⇒ the old lift's stops are kept and it gets a track state.</summary>
        [Fact]
        public void CE16015_AfterARestore_ACarsStopsAreFoundAgain()
        {
            var car = Car();
            Tick();
            Assert.True(_w.HasComponent<TrackState>(car));
            _w.RemoveComponent<TrackState>(car);
            _w.SetComponent(car, new SimTransform { Position = new Vector3(40f, 40f, 0f), Rotation = West });
            Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(_w);
            Tick();
            Assert.False(_w.HasComponent<TrackState>(car), "no stops out there");
        }

        /// <summary>
        /// ⭐ D1 ① — the car's stops are FOUND from the building (TR-2): the three storeys' floors at its landing (the roof is none); called to the top, it arrives at that floor's
        /// height to within 1 cm. 🔴 Red-proof: the arrival not snapped (stopped where the step lands) ⇒ off by up to a step; the roof taken as a stop ⇒ four stops.
        /// </summary>
        [Fact]
        public void CE3613_ACarCalledToAStop_ArrivesAtItsFloorHeight_Within1cm()
        {
            var stops = Stops();
            Assert.Equal(3, stops.Count);
            Assert.True(stops[1].Z > stops[0].Z + 2.5f && stops[2].Z > stops[1].Z + 2.5f, $"three storeys up the shaft: {string.Join(", ", stops)}");
            var car = Car();
            Tick();
            Assert.Equal(0, State(car).At);
            Call(car, 2);
            Assert.True(Run(() => State(car).At == 2, 30f), "the car reaches the top stop");
            Assert.InRange(Z(car), stops[2].Z - 0.01f, stops[2].Z + 0.01f);
            Assert.Equal(TrackPhase.Opening, State(car).Phase);
        }

        /// <summary>
        /// ⭐ D1 ② — two calls are served in the order they came (FIFO): called to 2 then 1 from the ground, it goes to 2 first, then to 1.
        /// 🔴 Red-proof: serve the nearest call first ⇒ 1 before 2.
        /// </summary>
        [Fact]
        public void CE3613_TwoCalls_AreServedInOrder()
        {
            var car = Car();
            Tick();
            Call(car, 2, 1);   // both in one frame: the queue keeps their order
            var seen = new List<byte>();
            for (float t = 0; t < 60f && seen.Count < 2; t += Dt)
            {
                byte before = State(car).At;
                Tick();
                byte now = State(car).At;
                if (now != before && now != TrackState.None) seen.Add(now);
            }
            Assert.Equal(new byte[] { 2, 1 }, seen.ToArray());
        }

        /// <summary>
        /// ⭐ D1 ③ — 0 B per steady frame (R-2084): a car running and a car standing allocate nothing once warm. 🔴 Red-proof: a LINQ query in the step ⇒ bytes per frame.
        /// </summary>
        [Fact]
        public void CE3613_ASteadyFrame_AllocatesNothing()
        {
            var running = Car();
            var standing = Car();
            _w.SetComponent(standing, new SimTransform { Position = new Vector3(9f, 3f, 0f), Rotation = West });
            for (int i = 0; i < 5; i++) Tick();
            Call(running, 2);
            for (int i = 0; i < 70; i++) Tick();   // warm: the doors shut (2 s), then moving
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) _sys.Execute(_w, Dt);
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.Equal(TrackPhase.Moving, State(running).Phase);
            Assert.Equal(0L, after - before);
        }

        /// <summary>
        /// ⭐ D2 ① (TR-5) — a man standing in the car's doorway keeps its door from closing: the car stays at its stop, opening again; once he steps away it closes and leaves.
        /// 🔴 Red-proof: no doorway check ⇒ the car leaves with him in the doorway.
        /// </summary>
        [Fact]
        public void CE3614_AManInTheDoorway_KeepsTheDoorFromClosing()
        {
            var car = Car();
            Tick();
            Call(car, 0);   // open at the ground floor
            Assert.True(Run(() => State(car).Phase == TrackPhase.Open, 10f));
            var man = Body(new Vector3(8.0f, 3f, Stops()[0].Z));   // in the landing doorway
            Call(car, 2);
            Assert.False(Run(() => State(car).Phase == TrackPhase.Moving, 20f), "the car never moves with a man in its doorway");
            Assert.True(_sys.Held > 0);
            _w.SetComponent(man, new SimTransform { Position = new Vector3(5f, 3f, Stops()[0].Z), Rotation = Quaternion.Identity });
            Assert.True(Run(() => State(car).Phase == TrackPhase.Moving, 20f), "it closes and leaves once he stepped away");
        }

        /// <summary>
        /// ⭐ <c>CE-15027</c> (tutorial T80) — a man who steps into the doorway while the door is CLOSING on a departure (the call already taken off the queue) opens it again; once he steps away the car still
        /// goes where it was called. 🔴 Red-proof: the open car looks at the queue only ⇒ it never leaves ⇒ red.
        /// </summary>
        [Fact]
        public void CE15027_AManWhoStepsInWhileItCloses_DoesNotMakeItForgetItsCall()
        {
            var car = Car();
            Tick();
            Call(car, 2);
            Assert.True(Run(() => State(car).Phase == TrackPhase.Closing, 10f));
            var man = Body(new Vector3(8.0f, 3f, Stops()[0].Z));
            Assert.True(Run(() => State(car).Phase == TrackPhase.Open, 10f), "it opens again for him");
            Assert.False(Run(() => State(car).Phase == TrackPhase.Moving, 15f), "and waits while he stands there");
            _w.SetComponent(man, new SimTransform { Position = new Vector3(5f, 3f, Stops()[0].Z), Rotation = Quaternion.Identity });
            Assert.True(Run(() => State(car).At == 2, 30f), "then it goes to the floor it was called to");
        }

        /// <summary>
        /// ⭐ <c>CE-15027</c> (tutorial T80) — a landing door that did not shut (a man was still in its leaf's way) is told to close AGAIN, not once. 📐 live: the car stood in Closing for good.
        /// 🔴 Red-proof: drop the second <c>CloseDoors</c> ⇒ one Close command ⇒ red.
        /// </summary>
        [Fact]
        public void CE15027_ALandingDoorThatDidNotShut_IsToldAgain()
        {
            if (!_w.Bus.IsRegistered<DoorCommandEvent>()) _w.Bus.Register<DoorCommandEvent>();
            int idx = -1;
            for (int i = 0; i < _world.Doors.Count; i++) if (_world.Doors[i].Key.EndsWith("/lift-0", StringComparison.Ordinal)) idx = i;
            var door = _w.CreateEntity();
            _w.AddComponent(door, new DoorState { State = TerrainDoorState.Open });
            _w.SetManagedComponent(door, new TerrainObjectKey { Key = _world.Doors[idx].Key });
            var car = Car();
            Tick();
            Call(car, 2);
            int asked = 0;
            Run(() => { foreach (ref readonly var c in _w.ReadEvents<DoorCommandEvent>()) if (c.Door == door && c.Verb == DoorVerb.Close) asked++; return false; }, 12f);
            Assert.InRange(asked, 2, 8);   // again and again, not every tick
        }

        /// <summary>
        /// ⭐ D2 ② — the car does not leave while a landing door is OPEN (both shut, TR-5): the ground floor's landing door entity held open ⇒ the car stays; shut ⇒ it leaves.
        /// 🔴 Red-proof: leave without reading the doors (DoorsShut always true) ⇒ it leaves with the landing door open.
        /// </summary>
        [Fact]
        public void CE3614_TheCarLeavesOnlyWithTheLandingDoorShut()
        {
            int idx = -1;
            for (int i = 0; i < _world.Doors.Count; i++) if (_world.Doors[i].Key.EndsWith("/lift-0", StringComparison.Ordinal)) idx = i;
            Assert.True(idx >= 0, "the ground floor's landing door");
            var door = _w.CreateEntity();
            _w.AddComponent(door, new DoorState { State = TerrainDoorState.Open });
            _w.SetManagedComponent(door, new TerrainObjectKey { Key = _world.Doors[idx].Key });
            var car = Car();
            Tick();
            Call(car, 2);
            Assert.False(Run(() => State(car).Phase == TrackPhase.Moving, 15f), "the landing door is open: the car stays");
            _w.SetComponent(door, new DoorState { State = TerrainDoorState.Closed });
            Assert.True(Run(() => State(car).Phase == TrackPhase.Moving, 15f), "shut: it leaves");
        }

        /// <summary>
        /// ⭐ D2 ③ — the car stops for a thing in its path: a man standing in the shaft over its roof holds it going up; gone, it goes on.
        /// 🔴 Red-proof: no swept-path check ⇒ it runs into him.
        /// </summary>
        [Fact]
        public void CE3614_TheCarStopsForAThingInItsPath()
        {
            var car = Car();
            Tick();
            Call(car, 2);
            Assert.True(Run(() => State(car).Phase == TrackPhase.Moving, 15f));
            float z = Z(car);
            var man = Body(new Vector3(9.1f, 3f, z + TrackMotionSystem.CabinHeightM + 0.1f));
            Run(() => false, 3f);
            float held = Z(car);
            Assert.True(held < z + 0.2f, $"held under him: rose {held - z:0.00} m");
            _w.DestroyEntity(man);
            Assert.True(Run(() => State(car).At == 2, 30f), "on to the top once he is gone");
        }
    
        /// <summary>
        /// ⭐ D5 ② (CE-3617) — a two-car TRAIN: the lead car runs its route (a polyline, 40 m east; a shuttle dwelling 2 s at each station) and the trailing car, coupled 8.6 m behind it,
        /// keeps that spacing along the route within 5 cm at every tick — standing, starting, running, braking — and faces the way it runs. 🔴 Red-proof: the trailing car placed from
        /// its own old place (not the leader's) ⇒ it never moves.
        /// </summary>
        /// <summary>
        /// ⭐ CE-6625 (R-184; found walking T17) — a coupling is AUTHORED as the car in front's scenario GUID and resolved by the ONE load walker: the file's
        /// <c>{"Leader": "&lt;guid&gt;", "Behind": 8.6}</c> reads into <see cref="TrackCoupling"/> and <see cref="Fdp.Toolkit.Replication.EntityRefRemap.WalkObject"/> with the load's scope
        /// names the car's network id; a save writes the GUID back. 🔴 Red-proof: <c>Leader</c> back on an <see cref="Entity"/> handle ⇒ the walker finds nothing to resolve ⇒ red
        /// (and in a cluster load the scratch world's handle survived — a reloaded train's trailing car never moved).
        /// </summary>
        [Fact]
        public void CE6625_ACouplingAuthoredByGuid_IsResolvedByTheOneLoadWalker_ToTheLeadersNetworkId()
        {
            var lead = Guid.Parse("3af38c77-14e1-4303-a4d2-50552fe398a4");
            var opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var c = System.Text.Json.JsonSerializer.Deserialize<TrackCoupling>($"{{\"Leader\":\"{lead}\",\"Behind\":8.6}}", opts);
            Assert.True(c.Leader.Ref.IsNone);                            // authored, not yet resolved
            var scope = new Fdp.Toolkit.Scenario.ScenarioRefScope("rail");
            scope.Add(new Fdp.Toolkit.Replication.EntityRef(1005), null, lead, null);
            object boxed = c;
            Assert.True(Fdp.Toolkit.Replication.EntityRefRemap.WalkObject(boxed, new Fdp.Toolkit.Replication.RefResolve(scope)));
            c = (TrackCoupling)boxed;
            Assert.Equal(1005, c.Leader.Ref.NetworkId);
            Assert.Equal(8.6f, c.Behind, 3);
            Assert.Contains(lead.ToString(), System.Text.Json.JsonSerializer.Serialize(c, opts), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void CE3617_CoupledCars_KeepTheirSpacing_Within5cm()
        {
            _w.RegisterManagedComponent<TestAreaOutline>();
            var lead = _w.CreateEntity();
            _w.AddComponent(lead, new SimTransform { Position = new Vector3(-20f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(lead, new SimVelocity());
            _w.AddComponent(lead, new Track { Kind = TrackKind.Path, Speed = 8f, Dwell = 2f, DoorSeconds = 1f });
            _w.SetManagedComponent(lead, new TestAreaOutline { Points = new[] { Vector2.Zero, new Vector2(40f, 0f) } });
            _w.SetAuthority<SimTransform>(lead, true);
            var tail = _w.CreateEntity();
            _w.AddComponent(tail, new SimTransform { Position = new Vector3(-28.6f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(tail, new SimVelocity());
            _w.AddComponent(tail, new Track { Kind = TrackKind.Path, Speed = 8f, Dwell = 2f, DoorSeconds = 1f });
            _w.AddComponent(lead, new NetworkIdentity(77));   // ⭐ CE-6625 — the coupling names the car in front by its network id (an EntityLink, R-184)
            _w.AddComponent(tail, new TrackCoupling { Leader = new Fdp.Toolkit.Replication.EntityRef(77), Behind = 8.6f });
            _w.SetAuthority<SimTransform>(tail, true);
            float worst = 0f, farthest = 0f;
            for (int i = 0; i < 30 * 20; i++)
            {
                Tick();
                var a = _w.GetComponentRO<SimTransform>(lead).Position.AsVector3;
                var b = _w.GetComponentRO<SimTransform>(tail).Position.AsVector3;
                worst = MathF.Max(worst, MathF.Abs(Vector3.Distance(a, b) - 8.6f));
                farthest = MathF.Max(farthest, a.X);
            }
            Assert.True(farthest > 19.9f, $"the lead car ran its route to the far station (x {farthest:0.0})");
            Assert.True(worst < 0.05f, $"the cars kept 8.6 m within 5 cm (worst {worst:0.000} m)");
            var fwd = Vector3.Transform(Vector3.UnitX, (Quaternion)_w.GetComponentRO<SimTransform>(tail).Rotation);
            Assert.True(MathF.Abs(fwd.Y) < 0.01f, "it faces along the route");
        }
    
        /// <summary>
        /// ⭐ <c>CE-5075</c> (user <c>2026-12-22</c>: "wrecks stay standable") — a lift car DESTROYED while running stops where it is (its safety brake) and stays there whatever is
        /// called; it is still a wreck you stand in (it keeps its place, nothing removes it). 🔴 Red-proof: no destroyed check ⇒ it runs on to the top.
        /// </summary>
        [Fact]
        public void CE5075_ADestroyedLiftCar_StopsWhereItIs_AndAnswersNoCall()
        {
            var car = Car();
            _w.AddComponent(car, new Health { Current = 500f, Max = 500f });
            Tick();
            Call(car, 2);
            Assert.True(Run(() => Z(car) > Stops()[0].Z + 1f, 20f), "it is on its way up");
            _w.SetComponent(car, new Health { Current = 0f, Max = 500f });
            Tick();
            float held = Z(car);
            Call(car, 0);
            Run(() => false, 10f);
            Assert.InRange(Z(car), held - 0.01f, held + 0.01f);
            Assert.Equal(TrackPhase.Idle, State(car).Phase);
            Assert.True(_w.IsAlive(car), "the wreck stays");
        }

        /// <summary>
        /// ⭐ <c>CE-5075</c> — a train whose TRAILING car is destroyed stops whole (the lead car holds too): coupled cars never part. 🔴 Red-proof: only the destroyed car itself checked ⇒ the lead runs on.
        /// </summary>
        [Fact]
        public void CE5075_ATrainWithADestroyedCar_StopsWhole()
        {
            _w.RegisterManagedComponent<TestAreaOutline>();
            var lead = _w.CreateEntity();
            _w.AddComponent(lead, new SimTransform { Position = new Vector3(-20f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(lead, new Track { Kind = TrackKind.Path, Speed = 8f, Dwell = 1f, DoorSeconds = 0.5f });
            _w.SetManagedComponent(lead, new TestAreaOutline { Points = new[] { Vector2.Zero, new Vector2(40f, 0f) } });
            _w.SetAuthority<SimTransform>(lead, true);
            var tail = _w.CreateEntity();
            _w.AddComponent(tail, new SimTransform { Position = new Vector3(-28.6f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(tail, new Track { Kind = TrackKind.Path, Speed = 8f, Dwell = 1f, DoorSeconds = 0.5f });
            _w.AddComponent(lead, new NetworkIdentity(77));   // ⭐ CE-6625 — the coupling names the car in front by its network id (an EntityLink, R-184)
            _w.AddComponent(tail, new TrackCoupling { Leader = new Fdp.Toolkit.Replication.EntityRef(77), Behind = 8.6f });
            _w.AddComponent(tail, new Health { Current = 300f, Max = 300f });
            _w.SetAuthority<SimTransform>(tail, true);
            Assert.True(Run(() => _w.GetComponentRO<SimTransform>(lead).Position.X > -15f, 20f), "the train is running");
            _w.SetComponent(tail, new Health { Current = 0f, Max = 300f });
            Tick();
            float held = _w.GetComponentRO<SimTransform>(lead).Position.X;
            Run(() => false, 10f);
            Assert.InRange(_w.GetComponentRO<SimTransform>(lead).Position.X, held - 0.01f, held + 0.01f);
            Assert.InRange(Vector3.Distance(_w.GetComponentRO<SimTransform>(lead).Position.AsVector3, _w.GetComponentRO<SimTransform>(tail).Position.AsVector3), 8.55f, 8.65f);
        }
    }
}
