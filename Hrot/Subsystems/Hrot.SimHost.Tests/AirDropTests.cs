using System;
using System.Collections.Generic;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13163</c> (📄 DESIGN_Airborne_Insertion §11.13) — a transport aircraft's drop run: the manifest in order, each load at its release point, the gaps, another run when it is off its line, done when empty.</summary>
    [Collection("SerialTests")]
    public sealed class AirDropTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _plane, _squad;
        private readonly Entity[] _cars = new Entity[2], _men = new Entity[3];
        private readonly List<(double T, Entity Who, float Along, Vector3 Land)> _out = new();
        private double _t;
        private Vector3 _at;

        public AirDropTests()
        {
            Hrot.SimHost.SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _at = new Vector3(-3000, 0, 400);
            _plane = Make(1, _at);
            _w.AddComponent(_plane, new SimVelocity { Linear = new Vector3(67, 0, 0) });
            _w.AddComponent(_plane, new Locomotion { Class = LocomotionClass.FixedWing });
            _w.AddComponent(_plane, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 165f, CruiseSpeedMps = 150f, StallSpeedMps = 50f, MaxBankDeg = 30f }));
            _w.AddComponent(_plane, new NavigationIntent()); _w.AddComponent(_plane, new LocomotionChannel()); _w.AddComponent(_plane, new BehaviorState { InstanceId = 2 });
            for (int i = 0; i < 2; i++)
            {
                _cars[i] = Make(10 + i, _at);
                _w.AddComponent(_cars[i], new SimVelocity());
                _w.AddComponent(_cars[i], new CargoRig { DeRigSeconds = 30 });
                _w.AddComponent(_cars[i], new Aboard { Frame = EntityRef.Of(_w, _plane), Local = new Vector3(-3 + 5 * i, 0, -1.65f) });
            }
            _squad = Make(20, _at);
            var roster = new UnitRoster(); var buffer = new PassengerBuffer();
            for (int i = 0; i < 3; i++)
            {
                _men[i] = Make(30 + i, _at);
                _w.AddComponent(_men[i], new Health { Current = 100, Max = 100 });
                _w.AddComponent(_men[i], new IsEmbarkedTag { VehicleEntity = _plane });
                UnitRoster.Add(ref roster, _men[i]);
                buffer.Passengers[i] = _men[i]; buffer.Count++;
            }
            _w.AddComponent(_squad, roster); _w.AddComponent(_plane, buffer);
        }

        public void Dispose() => _w.Dispose();

        private Entity Make(int id, Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new NetworkIdentity { Value = id });
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private AirDropParams Order(params int[] manifest)
        {
            var p = new AirDropParams { Height = 400, Speed = 67, Gap = (SimDuration)1.0, MenAfter = (SimDuration)8.0, RunInDeg = 90, BearingGiven = 1, Count = manifest.Length };
            for (int i = 0; i < manifest.Length; i++) p.Manifest[i] = manifest[i];
            return p;
        }

        /// <summary>One tick, the aircraft flown on along +x; what left it is noted.</summary>
        private NodeStatus Tick(ref AirDropParams p, ref AirDropState s, float dt = 0.1f)
        {
            _t += dt; _at.X += 67f * dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _t, DeltaTime = dt, TimeScale = 1f });
            _w.GetComponentRW<SimTransform>(_plane).Position = _at;
            var status = AirDropBehavior.Drop(ref p, ref s, _plane, _w);
            foreach (var c in _cars) if (_w.HasComponent<Descent>(c) && !_out.Exists(o => o.Who == c)) _out.Add((_t, c, _at.X, default));
            _w.Bus.SwapBuffers();
            foreach (var e in _w.Bus.Read<DisembarkEntityCommand>())
            {
                _out.Add((_t, e.Passenger, _at.X, e.Target));
                Assert.Equal((ExitKind.JumpOut, _plane, (byte)((_out.Count - 3) & 1)), (e.Exit, e.Vehicle, e.AnchorIndex));   // the doors in turn
                _w.RemoveComponent<IsEmbarkedTag>(e.Passenger);
                ref var b = ref _w.GetComponentRW<PassengerBuffer>(_plane);
                for (int i = 0; i < 3; i++) if (b.Passengers[i] == e.Passenger) { b.Passengers[i] = Entity.Null; b.Count--; }
            }
            return status;
        }

        /// <summary>
        /// Already on its line it flies the run at once (mode DropRun); the vehicles leave in the manifest's order a second apart, before the point by what their canopies carry them, no longer aboard and coming down from their own place in the hold; the men
        /// eight seconds after the last vehicle, a second apart, by the two doors in turn, each with a place in the ring round the point; then it is done. 🔴 Red-proofs: the men's wait dropped ⇒ a man in the vehicles' canopies · the release point
        /// ignored ⇒ out at once.
        /// </summary>
        [Fact]
        public void ItDropsTheManifestInOrder_EachAtItsReleasePoint()
        {
            var p = Order(10, 11, 20); var s = default(AirDropState);
            Assert.Equal(NodeStatus.Running, Tick(ref p, ref s));
            Assert.Equal((2, (byte)NavigationBackend.AirdropRun), (s.Stage, Move().BackendForce));
            var status = NodeStatus.Running;
            for (int i = 0; i < 1000 && status == NodeStatus.Running; i++) status = Tick(ref p, ref s);
            Assert.Equal(NodeStatus.Success, status);
            Assert.Equal(new[] { _cars[0], _cars[1], _men[0], _men[1], _men[2] }, _out.ConvertAll(o => o.Who));
            Assert.InRange(_out[0].Along, -220f, -80f);                                          // short of the point by the throw from the ramp
            for (int i = 1; i < 5; i++) Assert.InRange(_out[i].T - _out[i - 1].T, i == 2 ? 7.95 : 0.95, i == 2 ? 8.3 : 1.3);
            foreach (var c in _cars) { Assert.False(_w.HasComponent<Aboard>(c)); Assert.Equal(DescentKind.CargoDrop, _w.GetComponentRO<Descent>(c).Kind); }
            Assert.Equal(new Vector3(2, 0, -1.65f), _w.GetComponentRO<Descent>(_cars[1]).Target);   // its place in the hold
            for (int i = 2; i < 5; i++) Assert.InRange(new Vector2(_out[i].Land.X, _out[i].Land.Y).Length(), AirDropBehavior.RingM - 1, AirDropBehavior.RingM + 1);
        }

        /// <summary>⭐ The first flight's fault: a vehicle standing in the hold but not marked aboard yet (its own first step does that) is waited for, not crossed off; one far away is not waited for. 🔴 Red-proof: no wait ⇒ only the men leave.</summary>
        [Fact]
        public void AVehicleNotYetMarkedAboard_IsWaitedFor()
        {
            var place = _w.GetComponentRO<Aboard>(_cars[0]);
            _w.RemoveComponent<Aboard>(_cars[0]); _w.RemoveComponent<Aboard>(_cars[1]);
            _w.GetComponentRW<SimTransform>(_cars[1]).Position = new Vector3(5000, 0, 0);
            var p = Order(10, 11, 20); var s = default(AirDropState);
            for (int i = 0; i < 5; i++) { _w.GetComponentRW<SimTransform>(_cars[0]).Position = _at; Tick(ref p, ref s); Assert.Equal((0, 0), (s.Stage, s.Item)); }
            _w.AddComponent(_cars[0], place);
            Tick(ref p, ref s);                                                                  // (the far one is crossed off, the near one is the first load)
            Assert.Equal((2, 0), (s.Stage, s.Item));
        }

        /// <summary>A stick alone lands in a row about the point, one second of flight apart. 🔴 Red-proof: the row begun at the point ⇒ its middle 67 m past it.</summary>
        [Fact]
        public void AStickAlone_LandsInARowAboutThePoint()
        {
            var p = Order(20); var s = default(AirDropState); var status = NodeStatus.Running;
            _out.Add(default); _out.Add(default);                                                // (the door check counts two vehicles first)
            for (int i = 0; i < 1000 && status == NodeStatus.Running; i++) status = Tick(ref p, ref s);
            _out.RemoveRange(0, 2);
            Assert.Equal((NodeStatus.Success, 3), (status, _out.Count));
            for (int i = 0; i < 3; i++) Assert.InRange(_out[i].Land.X, (i - 1) * 67 - AirDropBehavior.RingM - 1, (i - 1) * 67 + AirDropBehavior.RingM + 1);
        }

        /// <summary>Off its line at the release point nothing leaves and it goes round, at most three runs, then fails with its loads still aboard. A dead man stays aboard. 🔴 Red-proof: the line not checked ⇒ a drop 400 m aside.</summary>
        [Fact]
        public void OffItsLine_NothingLeaves_AndItGoesRound()
        {
            var p = Order(10, 20); var s = default(AirDropState);
            Tick(ref p, ref s);
            Assert.Equal((2, 1), (s.Stage, s.Passes));
            _at.Y = 400;
            for (int i = 0; i < 500 && s.Stage == 2; i++) Tick(ref p, ref s);
            Assert.Empty(_out);
            Assert.Equal(0, s.Stage);
            Tick(ref p, ref s);
            Assert.Equal((1, 2), (s.Stage, s.Passes));                                           // to the run's start again
            s.Stage = 0; s.Passes = AirDropBehavior.MaxPasses;
            Assert.Equal(NodeStatus.Failure, Tick(ref p, ref s));
            foreach (var m in _men) _w.SetComponent(m, new Health { Current = 0, Max = 100 });
            var none = Order(20); s = default;
            Assert.Equal(NodeStatus.Success, Tick(ref none, ref s));
        }

        private unsafe MoveToParams Move() { var ch = _w.GetComponentRO<LocomotionChannel>(_plane); return *(MoveToParams*)ch.Params; }
    }
}
