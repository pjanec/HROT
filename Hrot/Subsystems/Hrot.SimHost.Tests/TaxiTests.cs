using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13444</c> stages 2–5 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.5, §9.6) — the taxi: its cruising leg, the dispatcher's choice, the fare's legs.</summary>
    public sealed class TaxiTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _station;
        private double _now;

        public TaxiTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _station = At(0f, 0f);
            Time(1);
        }

        public void Dispose() => _w.Dispose();

        private void Time(double t) { _now = t; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t }); _w.SetSimulationTime((float)t); }

        private Entity At(float x, float y)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            return e;
        }

        private Entity Taxi(float x, float y, TaxiPhase phase = TaxiPhase.Free, Entity station = default)
        {
            var t = At(x, y);
            _w.AddComponent(t, new LocomotionChannel());
            _w.AddComponent(t, new BehaviorState());
            _w.AddComponent(t, new SimVelocity());
            _w.AddComponent(t, new PassengerBuffer());
            _w.AddComponent(t, new TaxiJob { Station = station.IsNull ? _station : station, Phase = phase });
            return t;
        }

        private Entity Caller(float x, float y, double since)
        {
            var c = At(x, y);
            _w.AddComponent(c, new TaxiCall { Station = _station, Pickup = new Vector3(x, y, 0f), Dropoff = new Vector3(900f, 0f, 0f), Since = since });
            return c;
        }

        private TaxiJob Job(Entity t) => _w.GetComponentRO<TaxiJob>(t);

        private void Desk(ref TaxiDispatchState s) { Time(_now + 1); TaxiDispatchBehavior.Dispatch(ref s, _station, _w); }

        /// <summary>
        /// T-2 — the oldest caller gets the nearest free taxi of the station; a taxi with a fare, and another station's, are passed over; each caller once; the next look serves the next one.
        /// 🔴 Red-proofs: the newest first · the hired one nearest taken · a served caller served again.
        /// </summary>
        [Fact]
        public void CE13444_TheOldestCaller_GetsTheNearestFreeTaxi_Once()
        {
            var hired = Taxi(90f, 0f, TaxiPhase.ToDropoff);
            var other = Taxi(95f, 0f, station: At(5000f, 0f));
            var far = Taxi(400f, 0f);
            var near = Taxi(150f, 0f, TaxiPhase.GoingHome);   // on its way home it still takes a fare
            var second = Caller(110f, 0f, since: 20);
            var first = Caller(100f, 0f, since: 10);
            var s = default(TaxiDispatchState);
            Desk(ref s);
            Assert.Equal((first, TaxiPhase.ToPickup), (Job(near).Customer, Job(near).Phase));
            Assert.Equal(TaxiPhase.Free, Job(far).Phase);
            Desk(ref s);
            Assert.Equal((second, TaxiPhase.ToPickup), (Job(far).Customer, Job(far).Phase));
            Assert.NotEqual(Job(near).Fare, Job(far).Fare);
            Desk(ref s);
            Assert.Equal((uint)2, s.Fares);
            Assert.Equal((TaxiPhase.ToDropoff, TaxiPhase.Free), (Job(hired).Phase, Job(other).Phase));
        }

        /// <summary>An order reaches only a taxi that is still free and a man who still wants it (both may have changed between the look and the phase's end). 🔴 Red-proof: either test dropped.</summary>
        [Fact]
        public void CE13444_AnOrder_OnlyToAFreeTaxi_ForAManWhoStillCalls()
        {
            var taxi = Taxi(0f, 0f, TaxiPhase.ToPickup);
            var man = Caller(10f, 0f, 1);
            var call = _w.GetComponentRO<TaxiCall>(man);
            Assert.False(TaxiDispatchBehavior.Order(_w, taxi, man, call, 7));
            _w.SetComponent(taxi, new TaxiJob { Station = _station });
            _w.SetComponent(man, default(TaxiCall));
            Assert.False(TaxiDispatchBehavior.Order(_w, taxi, man, call, 7));
            _w.SetComponent(man, call);
            Assert.True(TaxiDispatchBehavior.Order(_w, taxi, man, call, 7));
            Assert.Equal((uint)7, Job(taxi).Fare);
        }

        private void Step(ref TaxiDriverState s, Entity taxi) { Time(_now + 0.5); TaxiDriverBehavior.Drive(ref s, taxi, _w); }
        private unsafe Vector3 Goal(Entity t) { var l = _w.GetComponent<LocomotionChannel>(t); return ((MoveToParams*)l.Params)->Destination; }
        private void Stands(Entity t, Vector3 at) { _w.GetComponentRW<SimTransform>(t).Position = at; _w.GetComponentRW<LocomotionChannel>(t).Status = NodeStatus.Success; }

        /// <summary>
        /// The fare's legs: to his kerb in traffic without priority; it stands until he SITS (not while he is still in the door); then to where he wants to go; it stands until he is out; free again.
        /// 🔴 Red-proofs: off while he crosses the door · off with him still aboard at the end · priority asked.
        /// </summary>
        [Fact]
        public void CE13444_TheFare_FromKerbToKerb()
        {
            var man = Caller(200f, 0f, 1);
            var taxi = Taxi(0f, 0f);
            var s = new TaxiDriverState { RadiusMetres = 400f };
            Step(ref s, taxi);
            Assert.True(TaxiDispatchBehavior.Order(_w, taxi, man, _w.GetComponentRO<TaxiCall>(man), 1));
            Step(ref s, taxi);
            Assert.Equal(200f, Goal(taxi).X);
            Stands(taxi, new Vector3(198.5f, 0f, 0f));
            Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Waiting, Job(taxi).Phase);

            _w.AddComponent(man, new LinkTraversal { Kind = TraversalKind.EnterVehicle, Duration = 4f, Vehicle = taxi });
            _w.AddComponent(man, new IsEmbarkedTag { VehicleEntity = taxi, Seat = 1 });
            Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Waiting, Job(taxi).Phase);
            _w.RemoveComponent<LinkTraversal>(man);
            Step(ref s, taxi); Step(ref s, taxi);
            Assert.Equal((TaxiPhase.ToDropoff, 900f), (Job(taxi).Phase, Goal(taxi).X));

            Stands(taxi, new Vector3(899f, 0f, 0f));
            Step(ref s, taxi);
            for (int i = 0; i < 20; i++) Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Dropping, Job(taxi).Phase);   // he still sits
            _w.RemoveComponent<IsEmbarkedTag>(man);
            for (int i = 0; i < 6; i++) Step(ref s, taxi);
            Assert.Equal((TaxiPhase.Free, Entity.Null), (Job(taxi).Phase, Job(taxi).Customer));
        }

        /// <summary>Nobody comes: the call is off ⇒ free at once; he never comes ⇒ free after <see cref="TaxiDriverBehavior.WaitSeconds"/>. 🔴 Red-proof: it waits for good.</summary>
        [Fact]
        public void CE13444_NobodyComes_AndItIsFreeAgain()
        {
            var man = Caller(0f, 0f, 1);
            var taxi = Taxi(0f, 0f);
            var s = new TaxiDriverState { RadiusMetres = 400f };
            Step(ref s, taxi);
            TaxiDispatchBehavior.Order(_w, taxi, man, _w.GetComponentRO<TaxiCall>(man), 1);
            Step(ref s, taxi); Stands(taxi, Vector3.Zero); Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Waiting, Job(taxi).Phase);
            Time(_now + TaxiDriverBehavior.WaitSeconds - 5); Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Waiting, Job(taxi).Phase);
            Time(_now + 10); Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Free, Job(taxi).Phase);
        }

        /// <summary>
        /// ⭐ The shared cruising: a leg is over when its MOVE is over. 📐 tx-cruise: SUMO ended a leg 14 m short of a goal in a junction and the car stood there for good. 🔴 Red-proof: only the distance asked.
        /// </summary>
        [Fact]
        public void CE13444_ACruisingLeg_EndsWithItsMove_NotOnlyAtItsGoal()
        {
            var car = Taxi(0f, 0f);
            var s = new CruiseLegState { HasLeg = 1, Leg = new Vector3(100f, 0f, 0f) };
            LocomotionMoveTo.Issue(_w, car, s.Leg, 0f, CruiseLegs.ArrivedM, roadUse: RoadUse.InTraffic);
            CruiseLegs.Next(ref s, car, _w, new Vector3(50f, 0f, 0f), Vector3.Zero, 400f, 0f);
            Assert.Equal(1, s.HasLeg);
            _w.GetComponentRW<LocomotionChannel>(car).Status = NodeStatus.Success;
            CruiseLegs.Next(ref s, car, _w, new Vector3(86f, 0f, 0f), Vector3.Zero, 400f, 0f);
            Assert.Equal(0, s.HasLeg);
        }

        /// <summary>⭐ CE-13487 — a cruising car on its own that stands 12 s on its leg gives the leg up and turns back; while it drives, or in the traffic's own queue, it does not. 🔴 Red-proof: the standing never judged ⇒ the leg is kept.</summary>
        [Theory]
        [InlineData(0f, NavigationMode.PathToPoint, true)]
        [InlineData(6f, NavigationMode.PathToPoint, false)]
        [InlineData(0f, NavigationMode.Traffic, false)]
        public void CE13487_ACruisingCarHeldForGood_TurnsBack(float speed, NavigationMode mode, bool gives)
        {
            var car = Taxi(0f, 0f);
            var s = new CruiseLegState { HasLeg = 1, Leg = new Vector3(100f, 0f, 0f) };
            LocomotionMoveTo.Issue(_w, car, s.Leg, 0f, CruiseLegs.ArrivedM, roadUse: RoadUse.InTraffic);
            if (!_w.HasComponent<NavigationIntent>(car)) _w.AddComponent(car, new NavigationIntent());
            _w.GetComponentRW<NavigationIntent>(car).Mode = mode;
            _w.GetComponentRW<SimVelocity>(car).Linear = new Vector3(speed, 0f, 0f);
            _w.GetComponentRW<LocomotionChannel>(car).Status = NodeStatus.Running;
            double t0 = _now;
            foreach (double dt in new[] { 1d, 6d, CruiseLegs.StandsSeconds + 2 })
            {
                Time(t0 + dt);
                CruiseLegs.Next(ref s, car, _w, new Vector3(50f, 0f, 0f), Vector3.Zero, 400f, 0f);
                if (dt < 7) Assert.Equal(1, s.HasLeg);
            }
            Assert.Equal(gives ? 2 : 0, s.Blocked);
            Assert.Equal(gives ? 50f - CruiseLegs.ArrivedM - CruiseLegs.BackUpM : 100f, s.Leg.X, 1f);   // he backs off first, along the way he stands
        }

        /// <summary>Whom he calls: the nearest station that dispatches — ordered to, or by its type's standing behaviour. 🔴 Red-proof: only the ordered one is seen ⇒ none.</summary>
        [Fact]
        public void CE13444_TheStationHeCalls_IsTheNearestThatDispatches()
        {
            var man = At(0f, 10f);
            _w.AddComponent(_station, new BehaviorState());
            Assert.True(EmergencyDispatch.HqFor(_w, man, TaxiDispatchBehavior.Hash).IsNull);
            var far = At(800f, 0f);
            _w.AddComponent(far, new BehaviorState { ActiveBehaviorHash = TaxiDispatchBehavior.Hash });
            Assert.Equal(far, EmergencyDispatch.HqFor(_w, man, TaxiDispatchBehavior.Hash));
            _w.AddComponent(_station, new SopState { SopHash = TaxiDispatchBehavior.Hash });
            Assert.Equal(_station, EmergencyDispatch.HqFor(_w, man, TaxiDispatchBehavior.Hash));
            Assert.True(EmergencyDispatch.HqFor(_w, man).IsNull);   // no incident HQ here
        }

        /// <summary>
        /// His side: he walks to HIS taxi only once it stands for him; seated, his call is answered (gone); he gets out only when it has stopped at his place; a fright on the way keeps him in it and the ride goes on.
        /// 🔴 Red-proofs: the call left standing ⇒ the station sends the taxi back (📐 tx-call-ride) · out before it stops · the ride forgotten after a fright.
        /// </summary>
        [Fact]
        public void CE13444_HisRide_TheCallEndsWhenHeSits_AndHeStaysInTillItStops()
        {
            var man = Caller(0f, 8f, 1);
            _w.AddComponent(man, new LocomotionChannel());
            _w.AddComponent(man, new InteractionChannel());
            _w.AddComponent(man, new BehaviorState());
            var taxi = Taxi(0f, 0f);
            _w.SetComponent(taxi, new TaxiJob { Station = _station, Customer = man, Phase = TaxiPhase.ToPickup, Fare = 1 });
            var p = CivilianBehavior.Defaults();
            var s = new TaxiRideState { Share = 1f, Phase = TaxiRidePhase.Wait, Spot = new Vector3(500f, 20f, 0f), Until = (SimInstant)9999.0 };
            void Tick() { Time(_now + 0.5); TaxiRide.Ride(ref p, ref s, man, _w); }
            void Phase(TaxiPhase to) { var j = Job(taxi); j.Phase = to; _w.SetComponent(taxi, j); }

            Tick();
            Assert.Equal((TaxiRidePhase.Wait, taxi), (s.Phase, s.Taxi));
            Phase(TaxiPhase.Waiting); Tick();
            Assert.Equal(TaxiRidePhase.Board, s.Phase);
            Assert.True(TaxiCall.Of(_w, man, out _));
            _w.AddComponent(man, new IsEmbarkedTag { VehicleEntity = taxi, Seat = 1 });
            Tick();
            Assert.Equal(TaxiRidePhase.Ride, s.Phase);
            Assert.False(TaxiCall.Of(_w, man, out _));

            Phase(TaxiPhase.ToDropoff); Tick(); Tick();
            Assert.Equal(TaxiRidePhase.Ride, s.Phase);
            TaxiRide.Deactivate_Ride(ref p, ref s, man, _w);   // a bang on the way: his fear takes over …
            Assert.True(TaxiRide.Due(ref p, ref s, man, _w));   // … and when it is gone he still sits in his taxi
            Tick();
            Assert.Equal(TaxiRidePhase.Ride, s.Phase);
            Phase(TaxiPhase.Dropping); Tick();
            Assert.Equal((TaxiRidePhase.Alight, s.Spot), (s.Phase, s.Step.Spot));
        }

        /// <summary>⭐ In a town with no traffic a taxi drives by itself; with traffic SUMO has it, without priority. 🔴 Red-proof: always in traffic ⇒ it stands still for good where SUMO does not run.</summary>
        [Fact]
        public void CE13444_WithNoTraffic_ItDrivesItself()
        {
            Assert.Equal(RoadUse.StronglyPrefer, CruiseLegs.Road(_w));
            _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { SumoNet = new Fdp.Toolkit.Terrain.TerrainSumoNet("town.net.xml", 0, 0) });
            _w.AddComponent(_w.CreateEntity(), new Fdp.Toolkit.Traffic.TrafficDemand { TargetCars = 5 });
            Assert.Equal(RoadUse.InTraffic, CruiseLegs.Road(_w));
        }

        /// <summary>⭐ Level with the kerb point in an inner lane is there; a drive that FAILED as far off is not: it is tried again. 🔴 Red-proof: 6 m for both ⇒ it asks again while his fare waits (📐 a minute, lc-showcase-taxi).</summary>
        [Fact]
        public void CE13444_ItArrivesInWhicheverLane()
        {
            var man = Caller(200f, 0f, 1);
            var taxi = Taxi(0f, 0f);
            var s = new TaxiDriverState { RadiusMetres = 400f };
            Step(ref s, taxi);
            TaxiDispatchBehavior.Order(_w, taxi, man, _w.GetComponentRO<TaxiCall>(man), 1);
            Step(ref s, taxi);
            Stands(taxi, new Vector3(200f, 8f, 0f));
            _w.GetComponentRW<LocomotionChannel>(taxi).Status = NodeStatus.Failure;
            Step(ref s, taxi);
            Assert.Equal(TaxiPhase.ToPickup, Job(taxi).Phase);
            Stands(taxi, new Vector3(200f, 8f, 0f));
            Step(ref s, taxi);
            Assert.Equal(TaxiPhase.Waiting, Job(taxi).Phase);
        }
    }
}
