using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13444</c> S-2 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.3) — a car at its garage: out with the door shut behind it; in, and gone only once the door IS shut. The door at x = 0,
    /// the garage on the minus side.</summary>
    public sealed class GarageNodesTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _car, _driver, _door;
        private double _t = 1;

        public GarageNodesTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            if (!_w.Bus.IsRegistered<DoorCommandEvent>()) _w.Bus.Register<DoorCommandEvent>();
            _door = _w.CreateEntity();
            _w.AddComponent(_door, new DoorState { State = TerrainDoorState.Closed });
            _driver = _w.CreateEntity();
            _car = _w.CreateEntity();
            _w.AddComponent(_car, new SimTransform { Position = new Vector3(-3.4f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(_car, new LocomotionChannel());
            _w.AddComponent(_car, new BehaviorState());
            _w.AddComponent(_car, new CarKinem.Core.VehicleParams { Length = 5.3f, Width = 2.2f });
            var seats = new PassengerBuffer { Count = 1 };
            seats.Passengers[0] = _driver;
            _w.AddComponent(_car, seats);
        }

        public void Dispose() => _w.Dispose();

        /// <summary>The garage as the terrain answered it (the ask itself: <c>GarageEndsTests</c>).</summary>
        private GarageState Known() => new() { Step = 1, Door = _door, DoorAt = Vector3.Zero, Inside = new Vector3(-3.35f, 0f, 0f), Outside = new Vector3(5.15f, 0f, 0f) };

        private void Put(float x) { var t = _w.GetComponent<SimTransform>(_car); t.Position = new Vector3(x, 0f, 0f); _w.SetComponent(_car, t); }
        private void Arrived() => _w.GetComponentRW<LocomotionChannel>(_car).Status = NodeStatus.Success;
        private void DoorIs(TerrainDoorState s) => _w.SetComponent(_door, new DoorState { State = s });
        private void Time(double by) { _t += by; _w.SetSimulationTime((float)_t); _w.SetSingleton(new GlobalTime { TotalTime = _t }); }
        private int ShutOrders()
        {
            _w.Bus.SwapBuffers();
            int n = 0;
            foreach (var e in _w.Bus.Read<DoorCommandEvent>()) { Assert.Equal((_door, DoorVerb.Close), (e.Door, e.Verb)); n++; }
            return n;
        }

        /// <summary>Out: driving while it is in the doorway, no word to the door; clear of it ⇒ the door told to shut, once, and it is done. 🔴 Red-proof: told to shut while its tail is under the door.</summary>
        [Fact]
        public void CE13444_Out_TheDoorIsShutBehindIt_OnceItIsClear()
        {
            var s = Known();
            Time(0);
            Assert.Equal(NodeStatus.Running, GarageNodes.Out(ref s, _car, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(_car).ActiveAction);
            DoorIs(TerrainDoorState.Open);
            Put(2.5f);   // its tail is 15 cm inside the door line
            Assert.Equal(NodeStatus.Running, GarageNodes.Out(ref s, _car, _w));
            Assert.Equal(0, ShutOrders());
            Put(3.2f);
            Assert.Equal(NodeStatus.Success, GarageNodes.Out(ref s, _car, _w));
            Assert.Equal(1, ShutOrders());
            Assert.Equal(NodeStatus.Success, GarageNodes.Out(ref s, _car, _w));
            Assert.Equal(0, ShutOrders());
        }

        /// <summary>
        /// In: to the apron, in, the door told to shut (again every 3 s while it stays open), and the car and its driver go ONLY when it is shut; a station gets its car back into its stock.
        /// 🔴 Red-proofs: gone once the door is told ⇒ red · the stock not given back ⇒ red · the apron skipped ⇒ red.
        /// </summary>
        [Fact]
        public void CE13444_In_ItIsGoneOnlyOnceTheDoorIsShut()
        {
            var station = _w.CreateEntity();
            var stock = new Fdp.Toolkit.Motion.DroneStock();
            Fdp.Toolkit.Motion.DroneStocks.Put(ref stock, 181, recovered: false);
            _w.AddComponent(station, stock);
            _w.AddComponent(_car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)181 });
            var s = Known(); s.Station = station;
            DoorIs(TerrainDoorState.Open);
            Put(20f); Time(0);
            Assert.Equal(NodeStatus.Running, GarageNodes.In(ref s, _car, _w));
            Assert.Equal(s.Outside.X, Goal().X, 2);   // first straight before the door
            Put(5.1f); Arrived();
            GarageNodes.In(ref s, _car, _w);
            Assert.Equal(s.Inside.X, Goal().X, 2);
            Put(-3.3f); Arrived();
            Assert.Equal(NodeStatus.Running, GarageNodes.In(ref s, _car, _w));
            Assert.Equal(1, ShutOrders());
            for (int i = 0; i < 4; i++) { Time(0.5); Assert.Equal(NodeStatus.Running, GarageNodes.In(ref s, _car, _w)); }
            Assert.Equal(0, ShutOrders());
            Time(2); GarageNodes.In(ref s, _car, _w);
            Assert.Equal(1, ShutOrders());                                    // asked again, still here
            Assert.True(_w.IsAlive(_car) && _w.IsAlive(_driver));
            DoorIs(TerrainDoorState.Closed);
            Time(0.1);
            Assert.Equal(NodeStatus.Success, GarageNodes.In(ref s, _car, _w));
            Assert.False(Here(_car)); Assert.False(Here(_driver));
            Assert.Equal(2, Fdp.Toolkit.Motion.DroneStocks.CountOf(_w.GetComponentRO<Fdp.Toolkit.Motion.DroneStock>(station), 181));
        }

        /// <summary>Stopped with its tail in the doorway: it drives on, the door is not told to shut on it. 🔴 Red-proof: the depth not asked.</summary>
        [Fact]
        public void CE13444_In_ItsTailInTheDoorway_TheDoorStays()
        {
            var s = Known();
            s.Step = 2;
            DoorIs(TerrainDoorState.Open);
            Put(-2.4f); Time(0);
            GarageNodes.In(ref s, _car, _w); Arrived();
            Assert.Equal(NodeStatus.Running, GarageNodes.In(ref s, _car, _w));
            Assert.Equal(0, ShutOrders());
            Assert.Equal(2, s.Step);
        }

        private bool Here(Entity e) => _w.IsAlive(e) && _w.GetLifecycleState(e) != EntityLifecycle.TearDown;
        private unsafe Vector3 Goal() { var l = _w.GetComponent<LocomotionChannel>(_car); return ((MoveToParams*)l.Params)->Destination; }
    }
}
