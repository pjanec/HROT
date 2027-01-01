using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13444</c> S-3 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.4) — one person's half of a drive: into the seat of his role, out by his door, and on to his place on foot.</summary>
    public sealed class RideNodesTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _man, _car;

        public RideNodesTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _car = _w.CreateEntity();
            _w.AddComponent(_car, new SimTransform { Position = new Vector3(20f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(_car, new PassengerBuffer());
            _man = _w.CreateEntity();
            _w.AddComponent(_man, new SimTransform { Rotation = Quaternion.Identity });
            _w.AddComponent(_man, new LocomotionChannel());
            _w.AddComponent(_man, new InteractionChannel());
            _w.AddComponent(_man, new BehaviorState());
        }

        public void Dispose() => _w.Dispose();

        private unsafe Vector3 Goal() { var l = _w.GetComponent<LocomotionChannel>(_man); return ((MoveToParams*)l.Params)->Destination; }
        private bool Walks => _w.GetComponentRO<LocomotionChannel>(_man).ActiveAction == NavigationConstants.ActionIdMoveTo;

        /// <summary>He walks to the car upright at a walker's pace, for the seat asked for; seated ⇒ done; the car gone ⇒ he cannot. 🔴 Red-proofs: the role not passed on · his seat not read.</summary>
        [Fact]
        public void CE13444_GetIn_ToTheSeatOfHisRole()
        {
            var s = default(RideStepState);
            Assert.Equal(NodeStatus.Running, RideNodes.GetIn(ref s, _car, SeatRole.Driver, _man, _w));
            Assert.Equal((_car, SeatRole.Driver, MoveGait.Upright, RideNodes.WalkMps), (s.Board.Vehicle, s.Board.Role, s.Board.Gait, s.Board.Speed));
            Assert.True(Walks);
            _w.AddComponent(_man, new IsEmbarkedTag { VehicleEntity = _car, Seat = 4 });
            Assert.Equal(NodeStatus.Success, RideNodes.GetIn(ref s, _car, SeatRole.Driver, _man, _w));
            _w.RemoveComponent<IsEmbarkedTag>(_man);
            _w.DestroyEntity(_car);
            Assert.Equal(NodeStatus.Failure, RideNodes.GetIn(ref s, _car, SeatRole.Driver, _man, _w));
        }

        /// <summary>
        /// Out first: seated he asks to get out and does not walk; while he steps through the door he does not walk either; on his feet he walks to his place, and there he is done.
        /// 🔴 Red-proofs: the walk given while he still crosses the door ⇒ red · done as soon as he is out ⇒ red.
        /// </summary>
        [Fact]
        public void CE13444_GetOut_ThenOnFootToHisPlace()
        {
            var s = new RideStepState { Spot = new Vector3(50f, 30f, 0f) };
            _w.AddComponent(_man, new IsEmbarkedTag { VehicleEntity = _car, Seat = 1 });
            Assert.Equal(NodeStatus.Running, RideNodes.GetOutAndWalkOn(ref s, _man, _w));
            Assert.Equal(BehaviorConstants.ActionIdDisembark, _w.GetComponentRO<InteractionChannel>(_man).ActiveAction);
            Assert.False(Walks);

            _w.RemoveComponent<IsEmbarkedTag>(_man);                                   // the vehicle's owner let him go …
            _w.AddComponent(_man, new LinkTraversal { Kind = TraversalKind.ExitVehicle, Duration = 4f, Vehicle = _car });   // … and he steps out
            _w.GetComponentRW<InteractionChannel>(_man).Status = NodeStatus.Success;
            for (int i = 0; i < 3; i++) Assert.Equal(NodeStatus.Running, RideNodes.GetOutAndWalkOn(ref s, _man, _w));
            Assert.False(Walks);

            _w.RemoveComponent<LinkTraversal>(_man);
            Assert.Equal(NodeStatus.Running, RideNodes.GetOutAndWalkOn(ref s, _man, _w));
            Assert.True(Walks);
            Assert.Equal(s.Spot, Goal());
            _w.GetComponentRW<LocomotionChannel>(_man).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Success, RideNodes.GetOutAndWalkOn(ref s, _man, _w));
        }
    }
}
