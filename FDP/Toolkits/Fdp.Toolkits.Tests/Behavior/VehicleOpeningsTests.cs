using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> (vehicle appearance VA-S2, VA-4 / VA-8; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — a vehicle's hatches,
    /// doors and ramps: the class template (the body profile by DIS class) and a type's sparse override; the boarding arbiter opens what serves the seat that
    /// changed hands and closes it once idle; first sight opens nothing; a list owned by another node is left to it; the animation is derived, never stored.
    /// </summary>
    public sealed class VehicleOpeningsTests : IDisposable
    {
        private const long Ifv = 300, Truck = 301, Man = 302, Lcm = 303, Liner = 390;
        private readonly EntityRepository _w = new();
        private readonly VehicleOpeningsSystem _sys = new();
        private double _t;

        public VehicleOpeningsTests()
        {
            _w.RegisterComponent<PassengerBuffer>();
            _w.RegisterComponent<CarrierSeats>();
            _w.RegisterComponent<VehicleOpenings>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterEvent<OpeningRequestEvent>();
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("IFV", Ifv) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 2 } });
            var truck = new TkbTemplate("Truck", Truck) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 6 } };
            truck.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto>
                {
                    new() { Id = 3, Remove = true },   // no tailgate on this one
                    new() { Id = 1, Kind = OpeningKind.Door, Roles = new() { SeatRole.Driver }, OpenSeconds = 2.5f, Socket = "door_l" },
                },
            });
            db.Register(truck);
            db.Register(new TkbTemplate("Man", Man) { DisType = new DISEntityType { Kind = 3, Domain = 1 } });
            // ⭐ CE-3746 — a landing craft: one bow RAMP with a shape, serving the passengers (the LCM's numbers)
            var lcm = new TkbTemplate("Lcm", Lcm) { DisType = new DISEntityType { Kind = 1, Domain = 3, Category = 11 } };
            lcm.AddDescriptor(new BodyGeometryDto { Length = 16.1f, Width = 4.9f });   // CE-13394 — "off the craft" is outside its body
            lcm.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto>
                {
                    new() { Id = 0, Kind = OpeningKind.Ramp, Roles = new() { SeatRole.Passenger }, OpenSeconds = 8f, Socket = "Ramp",
                            HingeX = 7.54f, HingeZ = 0.27f, LengthM = 2.6f, WidthM = 3.4f, DownDegrees = 95f },
                },
            });
            db.Register(lcm);
            // ⭐ CE-5087 — an OPEN-SEA hull (draught over the ships' 4 m) with a stern ramp: it opens only at a berth
            var liner = new TkbTemplate("Liner", Liner) { DisType = new DISEntityType { Kind = 1, Domain = 3, Category = 12 } };
            liner.AddDescriptor(new HullParamsDto { DraughtM = 8f });
            liner.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = new() { SeatRole.Passenger }, OpenSeconds = 2f, Socket = "Ramp", LengthM = 6f, WidthM = 4f, DownDegrees = 90f } },
            });
            db.Register(liner);
            _w.SetSingletonManaged<ITkbDatabase>(db);
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0 });
        }

        public void Dispose() => _w.Dispose();

        /// <summary>
        /// ⭐ <c>CE-19028</c> (DESIGN_Demo_Sea_Drones_Attack_A_Harbour §3a) — a vehicle with no seat for a person asks for its OWN hatch: it opens, stays open past the idle close,
        /// and shuts when asked; one with a driver's seat may not (a man asks there). 🔴 Red-proof: <c>SeatsPeople</c> ignored ⇒ the crewed one opens too; the self branch dropped ⇒ nothing opens.
        /// </summary>
        [Fact]
        public void CE19028_ACrewlessVehicle_AsksForItsOwnHatch_ACrewedOneMayNot()
        {
            const long Usv = 391;
            var type = new TkbTemplate("Usv", Usv) { DisType = new DISEntityType { Kind = 1, Domain = 3, Category = 50 } };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 4, Kind = OpeningKind.Hatch, OpenSeconds = 3f } } });
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            var alone = Vehicle(Usv, SeatRole.Station);
            var crewed = Vehicle(Usv, SeatRole.Driver);
            void Ask(Entity v, OpeningVerb verb) { _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = v, Verb = verb, DoorPlus1 = 5 }); _w.Bus.SwapBuffers(); }
            void Run(double seconds) { for (double until = _t + seconds; _t < until;) { _t += 0.1; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t }); _sys.Execute(_w, 0.1f); _w.Bus.SwapBuffers(); } }
            Run(0.2);
            Ask(alone, OpeningVerb.HeadOut);
            Run(0.1);
            Ask(crewed, OpeningVerb.HeadOut);
            Run(20);
            Assert.Equal(1f, _w.GetComponentRO<VehicleOpenings>(alone).ProgressAt(0, 3f, _t));
            Assert.Equal(0f, _w.GetComponentRO<VehicleOpenings>(crewed).ProgressAt(0, 3f, _t));
            Ask(alone, OpeningVerb.HeadIn);
            Run(4);
            Assert.Equal(0f, _w.GetComponentRO<VehicleOpenings>(alone).ProgressAt(0, 3f, _t));
        }

        /// <summary>⭐ CE-13409 — a small car: the driver (seat 0, front left), two men on the back seat who share the back right door, one who has no door of his own.</summary>
        private (Entity Car, System.Func<System.Numerics.Vector3, Entity> Man, System.Action<double> Run) Car(BoardingStyle style = default)
        {
            const long Sedan = 392, Person = 393;
            var db = _w.GetSingletonManaged<ITkbDatabase>();
            var type = new TkbTemplate("Sedan", Sedan) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 } };
            OpeningDto Door(byte id, DoorName name, float x, float y, params int[] seats)
                => new() { Id = id, Kind = OpeningKind.Door, Name = name, PointX = x, PointY = y, Seats = new(seats), OpenSeconds = 1f, Style = style };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto>
                { Door(1, DoorName.FrontLeft, 0.5f, 1.8f, 0), Door(2, DoorName.RearRight, -0.5f, -1.8f, 1, 2) with { ExitPointX = -0.6f, ExitPointY = -1.6f }, new() { Id = 3, Remove = true } } });
            var carrier = new CarrierDefDto();
            carrier.Seats.Add(new SeatDto { Role = SeatRole.Driver, X = 0.25f, Y = 0.42f, Z = 0.55f });
            carrier.Seats.Add(new SeatDto { X = -0.75f, Y = -0.45f, Z = 0.55f });
            carrier.Seats.Add(new SeatDto { X = -0.75f, Y = 0.01f, Z = 0.55f });
            type.AddDescriptor(carrier);
            db.Register(type);
            db.Register(new TkbTemplate("Person", Person) { DisType = new DISEntityType { Kind = 3, Domain = 1 } });
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<IsEmbarkedTag>(); _w.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _w.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>(); _w.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
            var car = Vehicle(Sedan, SeatRole.Driver, SeatRole.Passenger, SeatRole.Passenger);
            _w.AddComponent(car, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(car, new SimVelocity());
            Entity Man(System.Numerics.Vector3 local)
            {
                var e = _w.CreateEntity();
                _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)Person });
                _w.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0) + local, Rotation = System.Numerics.Quaternion.Identity });
                _w.AddComponent(e, new SimVelocity());
                _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
                return e;
            }
            var embark = new EmbarkationSystem(); var carry = new Fdp.Toolkit.Terrain.CarrySystem();
            void Run(double seconds)
            {
                for (double until = _t + seconds; _t < until - 1e-6;)
                {
                    _t += 0.1;
                    _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t, DeltaTime = 0.1f, TimeScale = 1f });
                    _w.Bus.SwapBuffers();
                    embark.Execute(_w, 0.1f);
                    _sys.Execute(_w, 0.1f);
                    // the walker's step plays the way OUT
                    foreach (var m in _w.Query().With<Fdp.Toolkit.Navigation.LinkTraversal>().Build())
                    {
                        if (_w.HasComponent<IsEmbarkedTag>(m)) continue;
                        var c = _w.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(m);
                        bool done = Fdp.Toolkit.Navigation.LinkTraversals.Advance(ref c, 0.1f, out var pos, out var faces);
                        _w.GetComponentRW<SimTransform>(m) = new SimTransform { Position = pos, Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, System.MathF.Atan2(faces.Y, faces.X)) };
                        if (done) _w.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(m); else _w.SetComponent(m, c);
                    }
                    carry.Execute(_w, 0.1f);
                }
            }
            return (car, Man, Run);
        }

        private float Leaf(Entity car, int slot) => _w.GetComponentRO<VehicleOpenings>(car).ProgressAt(slot, 1f, _t);
        private System.Numerics.Vector3 Local(Entity e) => _w.GetComponentRO<SimTransform>(e).Position.AsVector3 - new System.Numerics.Vector3(100, 50, 0);
        private bool Crossing(Entity man, Fdp.Toolkit.Navigation.TraversalKind kind) => BoardingDoors.On(_w, man, kind);

        /// <summary>
        /// ⭐⭐ <c>CE-13409</c> (📄 DESIGN_Vehicle_Appearance_State §6h) — the driver at his door is given his seat: the leaf opens BEFORE he is in, he moves from the door to the seat over
        /// <see cref="BoardingClipDto.Seconds"/>, seen all the way, the door shuts behind him, and then he sits, hidden. Only HIS door opens.
        /// 🔴 Red-proofs (compiling): the crossing not begun (<c>TryEnter</c> false) ⇒ he is in the seat at once · the leaf's plan dropped ⇒ it opens at 0 and shuts by the idle rule ·
        /// the crossing not asked in <c>PhysicalPresence</c> ⇒ he vanishes at the kerb.
        /// </summary>
        [Fact]
        public void CE13409_HeGetsInThroughHisDoor_TheLeafOpensFirst_AndShutsBehindHim()
        {
            var (car, man, run) = Car();
            var driver = man(new System.Numerics.Vector3(0.5f, 1.8f, 0));
            run(0.2);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = driver, Vehicle = car, Role = SeatRole.Driver });
            run(0.2);
            Assert.True(Crossing(driver, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            Assert.Equal((2, 1), ((int)_w.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(driver).OpeningIdPlus1, (int)_w.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(driver).Side));
            Assert.Equal(0f, Leaf(car, 0));                                           // his hand is not there yet
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsEnclosedPassenger(_w, driver));
            run(1.3);
            Assert.True(Leaf(car, 0) > 0f);                                           // ★ it opens (1.13 s) while he stands at the door (the IG's clip, step 2)
            Assert.InRange(Local(driver).Y, 1.79f, 1.81f);
            run(0.8);
            Assert.Equal((1f, 0f), (Leaf(car, 0), Leaf(car, 1)));                     // open, his only
            Assert.InRange(Local(driver).Y, 1.0f, 1.6f);                              // on the way
            Assert.InRange(Local(driver).Z, 0.1f, 0.4f);
            run(3.0);
            Assert.Equal(0f, Leaf(car, 0));                                           // shut behind him
            Assert.True(Crossing(driver, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            run(0.6);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(driver));
            Assert.True(Fdp.Toolkit.Perception.PhysicalPresence.IsEnclosedPassenger(_w, driver));
            Assert.True(Local(driver).Length() < 0.01f);
            run(5);
            Assert.Equal(0f, Leaf(car, 0));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13409</c> (§6h DB-3) — two men share the back right door: the second waits until the first sits, and getting out again they come one after the other, each set down at the door, not beside the hull.
        /// 🔴 Red-proof (compiling): <c>Busy</c> answering false ⇒ both are in the doorway at once.
        /// </summary>
        [Fact]
        public void CE13409_TwoMenAtOneDoor_GoOneAfterTheOther_InAndOut()
        {
            var (car, man, run) = Car();
            Entity a = man(new System.Numerics.Vector3(-0.5f, -1.8f, 0)), b = man(new System.Numerics.Vector3(-0.5f, -2.4f, 0));
            run(0.2);
            foreach (var m in new[] { a, b }) _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = m, Vehicle = car });
            run(1);
            Assert.True(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            Assert.False(_w.HasComponent<IsEmbarkedTag>(b));                          // ★ he waits
            run(5);
            Assert.False(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            Assert.True(Crossing(b, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            run(6);
            Assert.False(Crossing(b, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));

            foreach (var m in new[] { a, b }) _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = m, Vehicle = car });
            run(1.9);
            Assert.True(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle));
            Assert.True(_w.HasComponent<IsEmbarkedTag>(b));
            Assert.Equal(1f, Leaf(car, 1));   // open after 1.2 s from 0.4 s (CE-13418)
            Assert.True(System.Numerics.Vector3.Distance(Local(a), new System.Numerics.Vector3(-0.75f, -0.45f, 0.55f)) < 0.05f);   // ★ still in his seat while the door opens
            run(4.2);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(a));
            Assert.True(System.Numerics.Vector3.Distance(Local(a), new System.Numerics.Vector3(-0.6f, -1.6f, 0)) < 0.05f);   // on the ground, where the clip out ends (nearer the car than where he boards)
            Assert.True(Crossing(b, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle));
        }

        private float Heading(Entity e)
        {
            var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, _w.GetComponentRO<SimTransform>(e).Rotation);
            return System.MathF.Atan2(f.Y, f.X) * 180f / System.MathF.PI;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13418</c> ② ③ — a man climbs into a TRUCK's cab in 4.37 s and out of it in 6.00 s (a car's are 5.47 and 5.80), the leaf swinging at that clip's pace; he faces the door when he starts (−82° on the left)
        /// and has turned to walk away when he is out (+85°). 🔴 Red-proofs (compiling): the clip not set on the crossing ⇒ a car's length · <c>YawTurn</c> 0 ⇒ he ends facing the truck · the slot's <c>Seconds</c> dropped ⇒
        /// the leaf takes the type's 1 s.
        /// </summary>
        [Theory]
        [InlineData(BoardingStyle.Climb, 4.37, 6.00, -82f, 85f, 0.6f, 1.04f)]
        [InlineData(BoardingStyle.StepUp, 5.47, 5.80, -101f, 84f, 0.6f, 1.2f)]
        public void CE13418_EachStyle_HasItsOwnTimes_AndTheWayHeFaces(BoardingStyle style, double secondsIn, double secondsOut, float facesIn, float facesOut, float opensIn, float opensOut)
        {
            var (car, man, run) = Car(style);
            var driver = man(new System.Numerics.Vector3(0.5f, 1.8f, 0));
            run(0.2);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = driver, Vehicle = car, Role = SeatRole.Driver });
            run(0.2);
            Assert.InRange(Heading(driver), facesIn - 1f, facesIn + 1f);              // ★ he faces the door
            for (; Slot(car, 0).State != OpeningState.Opening; run(0.1)) Assert.True(_t < 10);
            Assert.Equal(opensIn, Slot(car, 0).Seconds, 2);                           // ★ at the clip's pace
            double began = _t - 0.1;
            for (; Crossing(driver, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle); run(0.1)) Assert.True(_t < 20);
            double opensAt = BoardingClipDto.Of(style, @out: false).OpensAt;
            Assert.InRange(_t - began + opensAt, secondsIn - 0.25, secondsIn + 0.25); // ★ in his seat

            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = driver, Vehicle = car });
            began = _t;
            run(0.2);
            for (; Slot(car, 0).State != OpeningState.Opening; run(0.1)) Assert.True(_t < 40);
            Assert.Equal(opensOut, Slot(car, 0).Seconds, 2);
            for (; Crossing(driver, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle); run(0.1)) Assert.True(_t < 40);
            Assert.InRange(_t - began, secondsOut - 0.25, secondsOut + 0.35);         // ★ on the ground
            Assert.InRange(Heading(driver), facesOut - 1f, facesOut + 1f);            // ★ facing away from it
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13418</c> ⑤ — an infantry fighting vehicle is boarded by its RAMP: a man walks to its foot, it comes down for him, and only then is he aboard; it goes up by itself behind him. A vehicle that drives takes him
        /// at once. 🔴 Red-proofs (compiling): <c>WaitsForRamp</c> false ⇒ aboard with the ramp up · <c>RampOf</c> not asked in <c>TryPointFor</c> ⇒ he walks to the hull's side.
        /// </summary>
        [Fact]
        public void CE13418_AnIfvsRamp_ComesDownBeforeHeIsAboard_AndGoesUpBehindHim()
        {
            var (_, man, run) = Car();
            const long Ifv = 39418;
            var type = new TkbTemplate("RampIfv", Ifv) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 } };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = { SeatRole.Passenger }, OpenSeconds = 3f, HingeX = -3f, HingeZ = 0.5f, LengthM = 1.5f, WidthM = 1.8f, DownDegrees = 110f, FacingDegrees = 180f } } });
            type.AddDescriptor(new VehicleParametersDto { Length = 7.6f, Width = 4f });
            type.AddDescriptor(CarrierDefDto.PassengerSeats(6));
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            var ifv = Vehicle(Ifv, SeatRole.Passenger, SeatRole.Passenger);
            _w.AddComponent(ifv, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(ifv, new SimVelocity());
            var foot = VehicleOpeningsCatalog.RampLipLocal(VehicleOpeningsCatalog.Of(type).First(o => o.Kind == OpeningKind.Ramp), 0f);
            Entity a = man(foot), b = man(foot + new System.Numerics.Vector3(-1, 0, 0));
            run(0.2);
            Assert.True(BoardingDoors.TryPointFor(_w, a, ifv, SeatRole.Passenger, out var at));
            Assert.True(System.Numerics.Vector3.Distance(at, foot + new System.Numerics.Vector3(100, 50, 0)) < 0.01f);   // ★ to the ramp's foot
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = a, Vehicle = ifv });
            run(2.5);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(a));                          // ★ it is still coming down
            Assert.Equal(OpeningState.Opening, Slot(ifv, 0).State);
            run(1);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(a));
            run(8);
            Assert.Equal(OpeningState.Closing, Slot(ifv, 0).State);                   // ★ up by itself
            run(4);
            _w.GetComponentRW<SimVelocity>(ifv).Linear = new System.Numerics.Vector3(5, 0, 0);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = b, Vehicle = ifv });
            run(0.3);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(b));                              // ★ CE-13470 — it drives: he is not put in it
        }

        private readonly struct Open : global::CarKinem.Controllers.HullRound.IGround { public bool Walkable(System.Numerics.Vector2 at) => true; }

        /// <summary>Where the walker's own step sends him on a straight way to <paramref name="goal"/> (CE-16047: the one way round a standing hull).</summary>
        private System.Numerics.Vector3 HeadsFor(Entity walker, System.Numerics.Vector3 goal)
        {
            var hulls = new Fdp.Toolkit.Navigation.VesselBoxes();
            hulls.FillStanding(_w, 0.6f);
            Assert.True(hulls.Count > 0);
            var at = _w.GetComponentRO<SimTransform>(walker).Position;
            var here = new System.Numerics.Vector2(at.X, at.Y);
            Span<System.Numerics.Vector2> path = stackalloc System.Numerics.Vector2[] { here, new(goal.X, goal.Y) };
            return global::CarKinem.Controllers.HullRound.Steer(hulls.Boxes, here, at.Z, path, new Open(), out var to) && to != path[1] ? new System.Numerics.Vector3(to, goal.Z) : goal;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13421</c> — over an infantry fighting vehicle's ramp men go ONE AFTER ANOTHER, in and out; all of them get there, and the ramp goes up after the last. And a man in front of it walks ROUND it to the
        /// ramp: no leg of his way crosses the hull. 🔴 Red-proofs (compiling): <c>RampTaken</c> false ⇒ all at once · <c>HullRound.Steer</c> false ⇒ straight through it.
        /// </summary>
        [Fact]
        public void CE13421_OverAnIfvsRamp_OneAfterAnother_AndRoundTheHullToIt()
        {
            var (_, man, run) = Car();
            const long Ifv = 39421;
            var type = new TkbTemplate("RampIfvSquad", Ifv) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 } };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = { SeatRole.Passenger }, OpenSeconds = 3f, HingeX = -3f, HingeZ = 0.5f, LengthM = 1.5f, WidthM = 1.8f, DownDegrees = 110f, FacingDegrees = 180f } } });
            type.AddDescriptor(new VehicleParametersDto { Length = 7.6f, Width = 4f });
            type.AddDescriptor(CarrierDefDto.PassengerSeats(6));
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            var ifv = Vehicle(Ifv, SeatRole.Passenger, SeatRole.Passenger, SeatRole.Passenger, SeatRole.Passenger);
            _w.AddComponent(ifv, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(ifv, new SimVelocity());
            var origin = new System.Numerics.Vector3(100, 50, 0);
            var foot = VehicleOpeningsCatalog.RampLipLocal(VehicleOpeningsCatalog.Of(type).First(o => o.Kind == OpeningKind.Ramp), 0f);
            var men = Enumerable.Range(0, 4).Select(k => man(foot + new System.Numerics.Vector3(-0.3f * k, 0, 0))).ToArray();
            int Aboard() => men.Count(m => _w.HasComponent<IsEmbarkedTag>(m));
            void OneByOne(int from, int to)
            {
                int was = from;
                for (int k = 0; k < 120 && was != to; k++)
                {
                    run(0.1);
                    int now = Aboard();
                    Assert.True(Math.Abs(now - was) <= 1, $"{was} aboard, then {now}");   // ★ never two at once
                    was = now;
                }
                Assert.Equal(to, was);
            }
            run(0.2);
            foreach (var m in men) _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = m, Vehicle = ifv });
            bool upIt = false, downIt = false;
            for (int k = 0; k < 40 && !upIt; k++) { run(0.1); upIt = men.Any(m => Crossing(m, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle) && _w.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(m) is { OpeningIdPlus1: 1, Side: 0 }); }
            Assert.True(upIt);                                                            // ★ CE-13447 DB-18 — he walks up it
            OneByOne(Aboard(), 4);
            foreach (var m in men) _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = m, Vehicle = ifv });
            for (int k = 0; k < 80 && !downIt; k++) { run(0.1); downIt = men.Any(m => Crossing(m, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle)); }
            Assert.True(downIt);                                                          // ★ and down it
            OneByOne(Aboard(), 0);
            Assert.NotEqual(OpeningState.Closing, Slot(ifv, 0).State);                    // ★ still down behind the last man
            run(8);
            Assert.NotEqual(OpeningState.Open, Slot(ifv, 0).State);                       // ★ and up by itself

            // round it: 3.8 × 2 m half extents
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            _w.AddComponent(ifv, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 4f });
            if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            _w.AddComponent(ifv, new global::CarKinem.Core.VehicleParams { Length = 7.6f, Width = 4f });
            var walker = man(new System.Numerics.Vector3(8, 1, 0));
            var goal = origin + foot;
            int legs = 0;
            for (; legs < 8; legs++)
            {
                var at = _w.GetComponentRO<SimTransform>(walker).Position.AsVector3;
                var next = HeadsFor(walker, goal);
                for (float f = 0f; f <= 1f; f += 0.02f)
                {
                    var q = at + (next - at) * f - origin;
                    Assert.False(MathF.Abs(q.X) < 3.8f && MathF.Abs(q.Y) < 2f, $"leg {legs} crosses the hull at ({q.X:0.0}, {q.Y:0.0})");   // ★
                }
                // ★ a walk ends up to 0.5 m short of its point: a corner as good as reached is behind him (📐 one of six stood at it until his boarding was given up)
                var way = next - at;
                _w.GetComponentRW<SimTransform>(walker).Position = next == goal ? next : next - way / way.Length() * 0.45f;
                if (next == goal) break;
            }
            Assert.InRange(legs, 1, 4);
            _w.GetComponentRW<SimTransform>(walker).Position = origin + new System.Numerics.Vector3(-4.23f, 3f, 0);   // ★ held up by the others just short of the corner: his line is clear, he goes
            Assert.Equal(goal, HeadsFor(walker, goal));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13421</c> (drone's NOTE, two corners in turn) — a man who starts CLOSE to the hull, 0 to 30 cm off any of its sides (he carried a casualty up to the door), is sent one way round it and keeps to it as he
        /// walks: never back to a point he was sent to before, never through the hull, and he gets there. 📐 <c>ir-traffic-accident</c>: a medic 6 cm off an ambulance's side was sent to two of its corners in turn for
        /// good, and the ambulance waited for him. 🔴 Red-proof: the way round chosen afresh by bearing (<c>OpenWaterSteer</c>, as built first) ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0.0f, -0.05f, 1.9f)]
        [InlineData(0.985386f, 0.170335f, 1.9f)]       // the ambulance's own heading there
        [InlineData(0.985386f, 0.170335f, -1.9f)]
        public void CE13421_BesideTheHull_HeKeepsToOneWayRound(float qz, float qw, float doorY)
        {
            const float L = 5.9f, W = 2.2f;
            var (_, man, _) = Car();
            if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var amb = _w.CreateEntity();
            var rot = System.Numerics.Quaternion.Normalize(new System.Numerics.Quaternion(0, 0, qz, qw));
            var origin = new System.Numerics.Vector3(118.808f, 146.820f, 0);
            _w.AddComponent(amb, new SimTransform { Position = origin, Rotation = rot });
            _w.AddComponent(amb, new SimVelocity());
            _w.AddComponent(amb, new global::CarKinem.Core.VehicleParams { Length = L, Width = W });
            _w.AddComponent(amb, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3f });
            System.Numerics.Vector3 World(float x, float y) => origin + System.Numerics.Vector3.Transform(new System.Numerics.Vector3(x, y, 0), rot);
            var goal = World(1.5f, doorY);
            var starts = new List<(float X, float Y)> { (-2.05f, -1.16f) };                       // drone's medic
            foreach (float off in new[] { 0f, 0.02f, 0.06f, 0.15f, 0.3f })
                for (float f = -1f; f <= 1.001f; f += 0.1f)
                    foreach (int side in new[] { -1, 1 }) { starts.Add((f * L / 2, side * (W / 2 + off))); starts.Add((side * (L / 2 + off), f * W / 2)); }
            var walker = man(default);
            foreach (var (x0, y0) in starts)
            {
                _w.GetComponentRW<SimTransform>(walker).Position = World(x0, y0);
                var sent = new List<System.Numerics.Vector3>();
                bool there = false;
                for (int k = 0; k < 400 && !there; k++)
                {
                    var at = _w.GetComponentRO<SimTransform>(walker).Position.AsVector3;
                    var next = HeadsFor(walker, goal);
                    if (sent.Count == 0 || System.Numerics.Vector3.Distance(sent[^1], next) > 0.05f)
                    {
                        Assert.DoesNotContain(sent, was => System.Numerics.Vector3.Distance(was, next) < 0.05f);   // ★ never back to it
                        sent.Add(next);
                    }
                    var way = next - at;
                    var to = way.Length() <= 0.1f ? next : at + way / way.Length() * 0.1f;
                    var l = System.Numerics.Vector3.Transform(to - origin, System.Numerics.Quaternion.Conjugate(rot));
                    Assert.False(MathF.Abs(l.X) < L / 2 - 0.02f && MathF.Abs(l.Y) < W / 2 - 0.02f, $"from ({x0:0.00}, {y0:0.00}) through the hull at ({l.X:0.00}, {l.Y:0.00})");   // ★
                    _w.GetComponentRW<SimTransform>(walker).Position = to;
                    there = System.Numerics.Vector3.Distance(to, goal) < 0.05f;
                }
                Assert.True(there, $"from ({x0:0.00}, {y0:0.00}) he never gets there: sent to {string.Join(" ", sent)}");
                Assert.True(sent.Count <= 4, $"from ({x0:0.00}, {y0:0.00}) sent to {sent.Count} points");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13418</c> ② — a CUFFED prisoner opens nothing: his escort holds the door open, and it shuts behind him all the same. 🔴 Red-proofs (compiling): <c>ShutsHeld</c> never set ⇒ it stays open until the car
        /// drives; <c>IsRestrained</c> not asked ⇒ the same.
        /// </summary>
        [Fact]
        public void CE13418_ACuffedMansDoor_IsHeldOpenForHim_AndShutsBehindHim()
        {
            _w.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();
            var (car, man, run) = Car();
            var prisoner = man(new System.Numerics.Vector3(-0.5f, -1.8f, 0));
            _w.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Restrained = 1 });
            run(0.2);
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = car, Man = prisoner, Verb = OpeningVerb.Lower, DoorPlus1 = 3 });
            run(1.5);
            Assert.True(Slot(car, 1).CrewExposed && Leaf(car, 1) >= 1f);              // held open
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = prisoner, Vehicle = car });
            run(3.4);
            Assert.True(Crossing(prisoner, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            Assert.Equal(1f, Leaf(car, 1));
            run(1.6);
            Assert.Equal((OpeningState.Closing, false, 0f), (Slot(car, 1).State, Slot(car, 1).CrewExposed, Leaf(car, 1)));   // ★ shut, though it was held
        }

        /// <summary>⭐⭐ <c>CE-13419</c> — "everyone out" of a car with doors: each by his own, one after another where two share one, nobody set down beside the hull; from a car that still
        /// rolls nobody, until it stands (CE-13447 DB-20). 🔴 Red-proof (compiling): the doors not asked ⇒ all three stand outside at once.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13419_EveryoneOut_GoesByTheDoors(bool rolling)
        {
            var (car, man, run) = Car();
            _w.RegisterEvent<Fdp.Toolkit.Behavior.Events.EjectPassengersCommand>();
            var men = new[] { man(default), man(default), man(default) };
            for (int i = 0; i < 3; i++) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, men[i], car, i));
            foreach (var m in men) Embarkation.PlaceInSeat(_w, m);
            run(0.3);
            if (rolling) _w.GetComponentRW<SimVelocity>(car).Linear = new System.Numerics.Vector3(3f, 0f, 0f);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EjectPassengersCommand { Vehicle = car });
            run(1);
            bool Out(Entity m) => !_w.HasComponent<IsEmbarkedTag>(m);
            if (rolling)
            {
                Assert.All(men, m => Assert.False(Out(m)));                                               // ★ they wait for it to stop
                _w.GetComponentRW<SimVelocity>(car).Linear = default;
                run(1);
            }
            Assert.True(Crossing(men[0], Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle) && Crossing(men[1], Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle));
            Assert.False(Out(men[2]));                                                                    // ★ his door is in use
            run(12);
            Assert.All(men, m => Assert.True(Out(m)));
            Assert.True(Local(men[0]).Y > 1.5f && Local(men[1]).Y < -1.5f && Local(men[2]).Y < -1.5f);    // each on his door's side
        }

        /// <summary>⭐ <c>CE-13409</c> — the car drives off with him half in: he is in his seat at once; a man who is down is loaded, he does not step in; one who stands on the far side is put in, as before.</summary>
        [Fact]
        public void CE13409_WhoCannotCross_IsPutInHisSeat_AsBefore()
        {
            var (car, man, run) = Car();
            Entity a = man(new System.Numerics.Vector3(-0.5f, -1.8f, 0)), far = man(new System.Numerics.Vector3(-0.5f, 4f, 0));
            run(0.2);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = a, Vehicle = car });
            run(1);
            Assert.True(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
            _w.GetComponentRW<SimVelocity>(car).Linear = new System.Numerics.Vector3(5, 0, 0);
            run(0.2);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(a));
            Assert.True(Local(a).Length() < 0.01f);
            _w.GetComponentRW<SimVelocity>(car).Linear = default;
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = far, Vehicle = car });
            run(0.3);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(far));
            Assert.True(_w.HasComponent<IsEmbarkedTag>(far) && Local(far).Length() < 0.01f);
        }

        /// <summary>⭐⭐ <c>CE-13447</c> DB-21 — "everyone out" with one man who cannot walk: the two who can go by their doors, only he is set down. 🔴 Red-proof: <c>butSeats</c> 0 ⇒ all three stand outside at once.</summary>
        [Fact]
        public void CE13447_EveryoneOut_WithOneManDown_TheOthersStillUseTheirDoors()
        {
            var (car, man, run) = Car();
            _w.RegisterEvent<Fdp.Toolkit.Behavior.Events.EjectPassengersCommand>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var men = new[] { man(default), man(default), man(default) };
            for (int i = 0; i < 3; i++) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, men[i], car, i));
            foreach (var m in men) Embarkation.PlaceInSeat(_w, m);
            _w.AddComponent(men[2], new Fdp.Toolkit.Combat.Components.Health { Current = 0, Max = 100 });
            run(0.3);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EjectPassengersCommand { Vehicle = car });
            run(1);
            Assert.True(Crossing(men[0], Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle) && Crossing(men[1], Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle));   // ★
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(men[2]));
            Assert.False(_w.HasComponent<IsEmbarkedTag>(men[2]));
            run(8);
            Assert.Equal(0, _w.GetComponentRO<PassengerBuffer>(car).Count);
        }

        /// <summary>⭐⭐ <c>CE-16047</c> — a helicopter ON THE GROUND is gone round, by its body (its rotor is 10 m across and its doors lie under it); in the air it is not there. 🔴 Red-proof: <c>TryLanded</c> false.</summary>
        [Fact]
        public void CE16047_ALandedHelicopter_IsGoneRound_ByItsBodyNotItsRotor()
        {
            var (_, man, _) = Car();
            const long Heli = 39447;
            var type = new TkbTemplate("LandedHeli", Heli) { DisType = new DISEntityType { Kind = 1, Domain = 2, Category = 21 } };
            type.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 12.2f, Width = 10.4f, Height = 3.9f,
                GroundContacts = { new() { X = 1.4f, Y = 1f }, new() { X = -1f, Y = 1f }, new() { X = 1.4f, Y = -1f }, new() { X = -1f, Y = -1f } } });
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) _w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightState>()) _w.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var heli = Vehicle(Heli, SeatRole.Passenger);
            _w.AddComponent(heli, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Rotorcraft });
            _w.AddComponent(heli, new Fdp.Toolkit.Motion.FlightState());
            _w.AddComponent(heli, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2f });
            var bearer = man(new System.Numerics.Vector3(-2f, -4f, 0));
            _w.GetComponentRW<SimTransform>(bearer).Position = new System.Numerics.Vector3(98, 46, 0);
            var door = new System.Numerics.Vector3(100.9f, 51.45f, 0);                                     // the far side's door, 1.45 m off its middle
            var next = HeadsFor(bearer, door);
            Assert.NotEqual(door, next);                                                                   // ★ round it
            Assert.True(next.X > 102.5f || next.X < 94f, $"{next}");                                       // ★ past the nose or the tail
            _w.GetComponentRW<Fdp.Toolkit.Motion.FlightState>(heli).Airborne = 1;
            Assert.False(Fdp.Toolkit.Navigation.VesselBoxes.InStanding(_w, new System.Numerics.Vector3(100, 50, 0), 0.6f, 0.1f));
            _w.GetComponentRW<Fdp.Toolkit.Motion.FlightState>(heli).Airborne = 0;
            Assert.True(Fdp.Toolkit.Navigation.VesselBoxes.InStanding(_w, new System.Numerics.Vector3(100, 50, 0), 0.6f, 0.1f));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16050</c> — a land vehicle whose ramp nobody measured: its shape comes from its own body, men cross it out and in, its gunner (no door names his seat) too, and nobody pops; a type's own shape is kept.
        /// 🔴 Red-proof: <c>Shaped</c> giving the entry back ⇒ they are set down beside the hull.
        /// </summary>
        [Fact]
        public void CE16050_ARampWithNoShape_GetsOneFromTheHull_AndMenCrossIt()
        {
            var (_, man, run) = Car();
            const long Apc = 39450;
            var type = new TkbTemplate("PlainApc", Apc) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 } };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = { SeatRole.Passenger }, OpenSeconds = 3f } } });
            type.AddDescriptor(new VehicleParametersDto { Length = 7f, Width = 3.5f });
            var seats = CarrierDefDto.PassengerSeats(2); seats.Seats.Add(new SeatDto { Role = SeatRole.Gunner });
            type.AddDescriptor(seats);
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            var ramp = VehicleOpeningsCatalog.Of(type).First(o => o.Kind == OpeningKind.Ramp && o.Id == 0);
            Assert.Equal((-3.5f, 180f), (ramp.HingeX, ramp.FacingDegrees));
            Assert.InRange(VehicleOpeningsCatalog.RampFootLocal(ramp, 0, 3).Z, -0.01f, 0.01f);             // ★ its lip lies on the ground
            Assert.True(VehicleOpeningsCatalog.RampLipLocal(ramp, 0f).X < -4.5f);                         // ★ behind the hull
            var apc = Vehicle(Apc, SeatRole.Passenger, SeatRole.Passenger, SeatRole.Gunner);
            _w.AddComponent(apc, new SimTransform { Position = new System.Numerics.Vector3(100, 50, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(apc, new SimVelocity());
            var men = new[] { man(default), man(default), man(default) };
            for (int i = 0; i < 3; i++) { Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, men[i], apc, i)); Embarkation.PlaceInSeat(_w, men[i]); }
            var watch = new SeatPops(); var now = new List<(Entity Man, Entity Vehicle, bool Out)>();
            run(0.1); watch.Note(_w, now);
            foreach (var m in men) _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = m, Vehicle = apc });
            var crossed = new HashSet<Entity>();
            for (int k = 0; k < 120; k++)
            {
                run(0.1); watch.Note(_w, now);
                Assert.Empty(now);                                                                        // ★ nobody appears beside it
                foreach (var m in men) if (Crossing(m, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle)) crossed.Add(m);
            }
            Assert.Equal(3, crossed.Count);                                                               // ★ the gunner too
            Assert.All(men, m => { Assert.False(_w.HasComponent<IsEmbarkedTag>(m)); Assert.True(_w.GetComponentRO<SimTransform>(m).Position.X < 95.5f); });   // ★ behind it
        }

        /// <summary>⭐ <c>CE-16050</c> — a swimming vehicle's ramp is no way out while its foot is in deep water; ashore it is. 🔴 Red-proof: <c>FootInReach</c> true.</summary>
        [Fact]
        public void CE16050_AfloatInDeepWater_TheRampIsNoWayOut()
        {
            var (_, _, _) = Car();
            const long Amph = 39451;
            var type = new TkbTemplate("PlainAmtrac", Amph) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 } };
            type.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = { SeatRole.Passenger }, OpenSeconds = 3f } } });
            type.AddDescriptor(new VehicleParametersDto { Length = 7.9f, Width = 3.3f });
            type.AddDescriptor(CarrierDefDto.PassengerSeats(2));
            _w.GetSingletonManaged<ITkbDatabase>().Register(type);
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","features":[
                 {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":3,"label":"sea 0"},
                  "geometry":{"type":"Polygon","coordinates":[[[0,0],[200,0],[200,200],[0,200],[0,0]]]}}]}
                """));
            var v = Vehicle(Amph, SeatRole.Passenger, SeatRole.Passenger);
            _w.AddComponent(v, new SimTransform { Position = new System.Numerics.Vector3(100, 100, 2), Rotation = System.Numerics.Quaternion.Identity });
            Assert.False(BoardingDoors.RampOf(_w, v, 0, out _, out _));                                    // ★ 3 m of water behind it
            _w.GetComponentRW<SimTransform>(v).Position = new System.Numerics.Vector3(300, 100, 0);
            Assert.True(BoardingDoors.RampOf(_w, v, 0, out _, out _));                                     // ★ on the beach
        }

        /// <summary>⭐⭐ <c>CE-13470</c> — a car that still rolls, however slowly: nobody begins to get in or out; once it stands, they do. 🔴 Red-proof: <c>StandsMps</c> 0.5 ⇒ he opens the door of a rolling car; the arbiter not asking ⇒ he is in his seat at once.</summary>
        [Theory]
        [InlineData(0.35f)]
        [InlineData(3f)]
        public void CE13470_NobodyGetsInOrOut_WhileTheCarRolls(float mps)
        {
            var (car, man, run) = Car();
            Entity a = man(default), b = man(new System.Numerics.Vector3(-0.5f, -1.8f, 0));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, a, car, 0));
            Embarkation.PlaceInSeat(_w, a);
            run(0.2);
            _w.GetComponentRW<SimVelocity>(car).Linear = new System.Numerics.Vector3(mps, 0f, 0f);
            void Ask()
            {
                _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = a, Vehicle = car });
                _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = b, Vehicle = car });
            }
            Ask();
            run(1);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(a) && !_w.HasComponent<IsEmbarkedTag>(b));          // ★
            Assert.False(_w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(a) || _w.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(b));
            _w.GetComponentRW<SimVelocity>(car).Linear = default;
            Ask();
            run(0.5);
            Assert.True(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle) && Crossing(b, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle));
        }

        /// <summary>⭐ <c>CE-13470</c> — the watcher behind <c>pops: moving</c> goes by the ground the vehicle covers, not by the speed it has on record.</summary>
        [Fact]
        public void CE13470_TheWatcher_SeesAVehicleThatMovesUnderAManInItsDoor()
        {
            var (car, man, run) = Car();
            var a = man(new System.Numerics.Vector3(0.5f, 1.8f, 0));
            var watch = new SeatPops(); var moving = new List<(Entity Man, Entity Vehicle)>();
            double t = 0;
            void Look() { t += 0.1; watch.NoteMoving(_w, t, moving); }
            run(0.2); Look();
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = a, Vehicle = car, Role = SeatRole.Driver });
            for (int i = 0; i < 10; i++) { run(0.1); Look(); Assert.Empty(moving); }
            _w.GetComponentRW<SimTransform>(car).Position += new System.Numerics.Vector3(0.1f, 0, 0);       // 1 m/s, and no speed on record
            Look();
            Assert.Equal((a, car), Assert.Single(moving));                                                 // ★
        }

        /// <summary>⭐ <c>CE-13447</c> — the watcher behind the scenarios' <c>pops</c> cue: in and out through the door, silent; put in a seat or set down at once, it names him. 🔴 Red-proof: the crossing not asked ⇒ the door is a pop.</summary>
        [Fact]
        public void CE13447_TheWatcher_NamesWhoPops_AndNobodyWhoUsesTheDoor()
        {
            var (car, man, run) = Car();
            var watch = new SeatPops();
            var now = new List<(Entity Man, Entity Vehicle, bool Out)>();
            var seen = new List<(Entity Man, bool Out)>();
            void Watched(double s) { for (double t = 0; t < s; t += 0.1) { run(0.1); watch.Note(_w, now); foreach (var p in now) seen.Add((p.Man, p.Out)); } }
            var a = man(new System.Numerics.Vector3(0.5f, 1.8f, 0)); var b = man(new System.Numerics.Vector3(-0.5f, -1.8f, 0));
            Watched(0.3);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand { Passenger = a, Vehicle = car, Role = SeatRole.Driver });
            Watched(7);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = a, Vehicle = car });
            Watched(7);
            Assert.Empty(seen);                                                                            // ★ by the door, both ways
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, b, car, 1));
            Embarkation.PlaceInSeat(_w, b);
            Watched(0.2);
            Assert.Equal((b, false), Assert.Single(seen));                                                 // ★ in at once
            var crew = man(default);
            watch.Note(_w, now);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, crew, car, 2));
            Embarkation.PlaceInSeat(_w, crew);
            watch.Note(_w, now);
            Assert.Empty(now);                                                                             // ★ a crew created into its seats pops nowhere
            Assert.True(Embarkation.Disembark(_w, crew, car, Fdp.Toolkit.Motion.ExitKind.StepOut));
            _w.DestroyEntity(crew);
            watch.Note(_w, now);
            seen.Clear();
            Assert.Equal(1, Embarkation.EjectAll(_w, car));
            Watched(0.2);
            Assert.Equal((b, true), Assert.Single(seen));                                                  // ★ out at once
        }

        /// <summary>⭐⭐ <c>CE-13447</c> DB-20 — told to get out of a car that drives, he is told no and keeps his seat; the order is not kept for the next halt. 🔴 Red-proof: <c>WaitsForStop</c> false ⇒ beside it at once.</summary>
        [Fact]
        public void CE13447_OutOfADrivingCar_HeIsToldNo_AndTheOrderIsNotKept()
        {
            var (car, man, run) = Car();
            var a = man(default);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, a, car, 0));
            Embarkation.PlaceInSeat(_w, a);
            _w.GetComponentRW<SimVelocity>(car).Linear = new System.Numerics.Vector3(3f, 0f, 0f);
            run(0.2);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = a, Vehicle = car });
            run(1);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(a));                                                // ★
            _w.GetComponentRW<SimVelocity>(car).Linear = default;
            run(2);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(a));                                                // ★ nobody asked again
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = a, Vehicle = car });
            run(0.5);
            Assert.True(Crossing(a, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle));
        }

        /// <summary>⭐⭐ <c>CE-13447</c> DB-23 — a parked vehicle stands in his door: he goes out by another; with one in every door he stays in. 🔴 Red-proof: <c>UnderHull</c> false ⇒ he steps into it.</summary>
        [Fact]
        public void CE13447_AParkedHullInHisDoor_HeTakesAnother_AndWithNoneFreeHeStays()
        {
            var (car, man, run) = Car();
            if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>()) _w.RegisterComponent<global::CarKinem.Core.VehicleState>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var a = man(default);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, a, car, 0));
            Embarkation.PlaceInSeat(_w, a);
            run(0.2);
            Assert.True(BoardingDoors.Of(_w, car, 0, out var his, out _));
            var at = BoardingDoors.ExitPointOf(_w, car, his);
            void Park(System.Numerics.Vector3 where)
            {
                var hull = _w.CreateEntity();
                _w.AddComponent(hull, new SimTransform { Position = where, Rotation = System.Numerics.Quaternion.Identity });
                _w.AddComponent(hull, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.PersonalCar, Length = 8f, Width = 1f });
                _w.AddComponent(hull, new global::CarKinem.Core.VehicleState());
                _w.AddComponent(hull, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 1f });
            }
            Park(at);
            Assert.True(BoardingDoors.DoorFor(_w, a, car, 0, out var other, out _, out bool blocked));
            Assert.False(blocked);
            Assert.NotEqual(his.Id, other.Id);                                                             // ★
            Park(BoardingDoors.ExitPointOf(_w, car, other));
            Assert.True(BoardingDoors.DoorFor(_w, a, car, 0, out _, out _, out blocked));
            Assert.True(blocked);
            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = a, Vehicle = car });
            run(1);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(a));                                                // ★ he stays in
        }

        private Entity Vehicle(long type, params SeatRole[] roles)
        {
            var v = _w.CreateEntity();
            _w.AddComponent(v, new TkbIdentity { TkbType = (TkbTypeId)type });
            var seats = new CarrierSeats { SeatCount = (byte)roles.Length };
            for (int i = 0; i < roles.Length; i++) seats.Roles[i] = roles[i];
            _w.AddComponent(v, seats);
            _w.AddComponent(v, new PassengerBuffer());
            return v;
        }

        private void Seat(Entity v, int seat, Entity who) => _w.GetComponentRW<PassengerBuffer>(v).Passengers[seat] = who;

        private void Step(double s = 0.5)
        {
            _t += s;
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t });
            _sys.Execute(_w, (float)s);
            _w.Bus.SwapBuffers();   // a frame ends: this frame's requests are read once
        }

        private OpeningSlot Slot(Entity v, int i) => _w.GetComponentRO<VehicleOpenings>(v).Slots[i];

        /// <summary>
        /// ⭐⭐ <c>CE-5087</c> (Open-Sea Navigation OS-R6) — an open-sea hull's ramp: a man leaving his seat at sea opens nothing and a Lower request is refused;
        /// moored, the next one opens it; a releasing ship shuts it. 🔴 Red-proof: the berth gate dropped (<c>MayOpenRamps</c> true) ⇒ it opens at sea.
        /// </summary>
        [Fact]
        public void CE5087_AnOpenSeaHullsRamp_OpensOnlyWhileMoored_AndShutsOnRelease()
        {
            _w.RegisterComponent<Fdp.Toolkit.Motion.Moored>();
            var v = Vehicle(Liner, SeatRole.Driver, SeatRole.Passenger, SeatRole.Passenger);
            var a = _w.CreateEntity(); var b = _w.CreateEntity();
            Seat(v, 1, a); Seat(v, 2, b);
            Step();
            Seat(v, 1, Entity.Null);                       // he leaves at sea
            Step();
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = b, Verb = OpeningVerb.Lower });
            _w.Bus.SwapBuffers();
            Step();
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);

            _w.AddComponent(v, new Fdp.Toolkit.Motion.Moored { State = Fdp.Toolkit.Motion.MooredState.Moored });
            Seat(v, 2, Entity.Null);                       // moored: the ramp serves him
            Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);

            _w.GetComponentRW<Fdp.Toolkit.Motion.Moored>(v).State = Fdp.Toolkit.Motion.MooredState.Releasing;
            Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-19038</c> (docs/designs/naval/DESIGN_Gangway.md G-4, G-5) — a ship's GANGWAY: down by itself after she has lain still for 3 s, never idles shut, no man raises it behind him, up when she
        /// is ordered to sail; none lowers it while she sails. 🔴 Red-proofs: the gangway left to the idle close ⇒ Closing at 60 s; <c>Sails</c> false ⇒ it stays down under way.
        /// </summary>
        [Fact]
        public void CE19038_AGangway_GoesDownByItself_StaysDown_AndComesUpBeforeSheSails()
        {
            const long Ship = 392;
            var db = _w.GetSingletonManaged<ITkbDatabase>()!;
            var t = new TkbTemplate("Ship", Ship) { DisType = new DISEntityType { Kind = 1, Domain = 3, Category = 16 } };
            t.AddDescriptor(new HullParamsDto { DraughtM = 3f });
            t.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, Roles = new() { SeatRole.Passenger }, OpenSeconds = 2f, FacingDegrees = 90f, HingeY = 5f, LengthM = 5f, WidthM = 1.5f, Gangway = true } },
            });
            ((TkbDatabase)db).Register(t);
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); _w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var v = Vehicle(Ship, SeatRole.Driver, SeatRole.Commander);
            _w.AddComponent(v, new SimTransform { Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(v, new SimVelocity());
            _w.AddComponent(v, new Fdp.Toolkit.Navigation.NavigationIntent());
            _w.AddComponent(v, new Fdp.Toolkit.Navigation.NavigationStatus());
            void At(double time) { _t = time; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = time }); _sys.Execute(_w, 0.1f); }
            void Say(OpeningVerb verb) { _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = _w.GetComponentRO<PassengerBuffer>(v).Passengers[0], Verb = verb, DoorPlus1 = 1 }); _w.Bus.SwapBuffers(); }
            At(0); At(1);
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);
            At(4.5);
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            At(60);                                         // long idle: it stays
            Assert.True(_w.GetComponentRO<VehicleOpenings>(v).IsOpenOrOpening(0));
            var mate = _w.CreateEntity(); Seat(v, 0, mate); Say(OpeningVerb.Raise); At(61);
            Assert.True(_w.GetComponentRO<VehicleOpenings>(v).IsOpenOrOpening(0), "no man shuts it behind him");

            _w.SetComponent(v, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint, IntentId = 7 });
            At(62);
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
            Assert.True(Fdp.Toolkit.Motion.Gangways.IsOut(_w, v), "she waits for it");
            _w.Bus.SwapBuffers(); Say(OpeningVerb.Lower); At(65);
            Assert.False(_w.GetComponentRO<VehicleOpenings>(v).IsOpenOrOpening(0));
            Assert.False(Fdp.Toolkit.Motion.Gangways.IsOut(_w, v), "it is up: she may go");
        }

        /// <summary>⭐ <c>CE-5123</c> (Vehicles_With_Decks §5n) — who waits CLEAR of a ramp's swing may ask it down: the ramp's own length (and half the asking vehicle's) counts into the reach, and the wash before the dry sand; farther off is refused.
        /// 🔴 Red-proof: the wash out of the reach ⇒ the first ask is refused.</summary>
        [Fact]
        public void CE5123_ARamp_IsAskedDown_FromClearOfItsSwing_NotFromAfar()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            var db = _w.GetSingletonManaged<ITkbDatabase>()!;
            Assert.True(db.TryGetByType(Lcm, out var type));
            type!.AddDescriptor(new VehicleParametersDto { Length = 15f, Width = 4.4f });   // the bow at 7.5
            OpeningState Ask(float x)
            {
                var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
                _w.AddComponent(v, new SimTransform { Rotation = System.Numerics.Quaternion.Identity });
                var jeep = _w.CreateEntity();
                _w.AddComponent(jeep, new SimTransform { Position = new System.Numerics.Vector3(x, 0f, 0f), Rotation = System.Numerics.Quaternion.Identity });
                _w.AddComponent(jeep, new global::CarKinem.Core.VehicleParams { Length = 4.8f, Width = 2f });
                Step();
                _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = jeep, Verb = OpeningVerb.Lower, DoorPlus1 = 1 });
                _w.Bus.SwapBuffers();
                Step();
                return Slot(v, 0).State;
            }
            Assert.Equal(OpeningState.Opening, Ask(7.5f + 2.6f + 1.5f + 2.4f + 10f));   // ramp + clearance + half the jeep + the wash it comes down in
            Assert.Equal(OpeningState.Closed, Ask(40f));

            // ⭐ CE-5132 — a MAN at the ramp's foot reaches it however long the ramp; beyond the foot he does not. 🔴 Red-proof: the ramp's length out of a man's reach ⇒ refused at 5.5 m
            OpeningState Man(float x)
            {
                var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
                _w.AddComponent(v, new SimTransform { Rotation = System.Numerics.Quaternion.Identity });
                var man = _w.CreateEntity();
                _w.AddComponent(man, new SimTransform { Position = new System.Numerics.Vector3(x, 0f, 0f), Rotation = System.Numerics.Quaternion.Identity });
                Step();
                _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = man, Verb = OpeningVerb.Lower, DoorPlus1 = 1 });
                _w.Bus.SwapBuffers();
                Step();
                return Slot(v, 0).State;
            }
            Assert.Equal(OpeningState.Opening, Man(7.5f + 5.5f));
            Assert.Equal(OpeningState.Closed, Man(7.5f + 9f));
        }

        /// <summary>⭐ The IFV class (DIS 1.1.*.2) has a rear ramp for the squad and three crew hatches; a type's override replaces one and drops another; a person has none.</summary>
        [Fact]
        public void CE4670_TheClassTemplate_AndATypesSparseOverride()
        {
            var db = _w.GetSingletonManaged<ITkbDatabase>()!;
            Assert.True(db.TryGetByType(Ifv, out var ifv));
            var o = VehicleOpeningsCatalog.Of(ifv);
            Assert.Equal(4, o.Length);
            Assert.Equal(OpeningKind.Ramp, o[0].Kind);
            Assert.Contains(SeatRole.Passenger, o[0].Roles);
            Assert.Equal(0b0001, VehicleOpeningsCatalog.ServingMask(o, SeatRole.Passenger));
            Assert.Equal(0b0010, VehicleOpeningsCatalog.ServingMask(o, SeatRole.Driver));

            Assert.True(db.TryGetByType(Truck, out var truck));
            var t = VehicleOpeningsCatalog.Of(truck);
            Assert.Equal(2, t.Length);                   // 3 class doors − the tailgate
            Assert.Equal(2.5f, t[0].OpenSeconds);        // the override replaced door 1
            Assert.Equal("door_l", t[0].Socket);

            Assert.True(db.TryGetByType(Man, out var man));
            Assert.Empty(VehicleOpeningsCatalog.Of(man));
        }

        /// <summary>
        /// ⭐ A squad already aboard at first sight opens nothing; a man leaving his passenger seat opens the RAMP (not the hatches) once — Opening since the moment;
        /// a second man leaving a moment later keeps it open without restarting it; idle for its open seconds + the hold, it starts Closing; the progress is
        /// derived. 🔴 Red-proof: drop the first-sight branch ⇒ the loaded squad opens the ramp at once ⇒ red; drop the close ⇒ it stays open ⇒ red.
        /// </summary>
        [Fact]
        public void CE4670_ADismountOpensTheRamp_OnceAndThenClosesIt()
        {
            var v = Vehicle(Ifv, SeatRole.Driver, SeatRole.Commander, SeatRole.Gunner, SeatRole.Passenger, SeatRole.Passenger);
            var a = _w.CreateEntity(); var b = _w.CreateEntity();
            Seat(v, 3, a); Seat(v, 4, b);
            Step();                                                        // first sight: the component, all closed
            Assert.Equal(4, _w.GetComponentRO<VehicleOpenings>(v).Count);
            Step();
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);

            Seat(v, 3, Entity.Null); Step();                               // t = 1.5: the first man out
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            Assert.Equal(1.5, Slot(v, 0).Since);
            Assert.Equal(OpeningState.Closed, Slot(v, 1).State);           // the driver's hatch stays shut

            Seat(v, 4, Entity.Null); Step();                               // t = 2.0: the second — still the same opening
            Assert.Equal(1.5, Slot(v, 0).Since);
            Assert.Equal(1L, _sys.Opened);
            Assert.Equal(0.125f, _w.GetComponentRO<VehicleOpenings>(v).ProgressAt(0, 4f, 2.0), 3);

            for (int i = 0; i < 11; i++) Step();                           // t = 7.5: idle 5.5 s < 4 + 2
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            Step();                                                        // t = 8.0: idle 6 s ⇒ closing
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
            Assert.Equal(8.0, Slot(v, 0).Since);
            Assert.Equal(0.5f, _w.GetComponentRO<VehicleOpenings>(v).ProgressAt(0, 4f, 10.0), 3);
        }

        /// <summary>⭐ Only the boarding arbiter writes: a vehicle whose passenger list another node owns is left alone; and the steady frame allocates nothing.</summary>
        [Fact]
        public void CE4670_OnlyTheArbiterWrites_AndTheSteadyFrameAllocatesNothing()
        {
            var remote = Vehicle(Ifv, SeatRole.Passenger);
            _w.AddComponent(remote, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            var mine = Vehicle(Ifv, SeatRole.Passenger);
            var a = _w.CreateEntity();
            Seat(mine, 0, a);
            Step();
            Assert.False(_w.HasComponent<VehicleOpenings>(remote));
            for (int i = 0; i < 5; i++) Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐ The one progress rule: closed 0, opening grows to 1 over its seconds, open 1, closing falls to 0; 0 s = instant.</summary>
        [Fact]
        public void CE4670_TheProgressRule()
        {
            Assert.Equal(0f, VehicleOpenings.Progress(OpeningState.Closed, 0, 2f, 10));
            Assert.Equal(0.5f, VehicleOpenings.Progress(OpeningState.Opening, 10, 2f, 11), 4);
            Assert.Equal(1f, VehicleOpenings.Progress(OpeningState.Opening, 10, 2f, 99));
            Assert.Equal(1f, VehicleOpenings.Progress(OpeningState.Open, 10, 2f, 10));
            Assert.Equal(0.25f, VehicleOpenings.Progress(OpeningState.Closing, 10, 2f, 11.5), 4);
            Assert.Equal(1f, VehicleOpenings.Progress(OpeningState.Opening, 10, 0f, 10));
        }

        private void Ask(Entity v, Entity man, bool @out)
        {
            Assert.True(VehicleRequests.HeadOut(_w, v, man, @out));
            _w.Bus.SwapBuffers();
        }

        /// <summary>
        /// ⭐ VA-4 — a crewman's head out (a request to the arbiter): the HATCH serving his seat opens and is marked exposed, and the idle close never shuts it
        /// while he is out; head in closes it at once. A passenger's head out (his seat has the ramp, no hatch), a man not aboard and a vehicle whose list another
        /// node owns change nothing. His seat changing hands while he is out clears the mark, and the hatch then closes after the hold.
        /// 🔴 Red-proof: drop <c>!CrewExposed</c> from the idle close ⇒ the hatch shuts 3.5 s after he put his head out ⇒ red.
        /// </summary>
        [Fact]
        public void CE4670_ACrewmansHeadOut_HoldsHisHatchOpen_UntilHeGoesIn()
        {
            var v = Vehicle(Ifv, SeatRole.Driver, SeatRole.Commander, SeatRole.Gunner, SeatRole.Passenger);
            var cdr = _w.CreateEntity(); var pax = _w.CreateEntity(); var stranger = _w.CreateEntity();
            Seat(v, 1, cdr); Seat(v, 3, pax);
            Step();                                                        // first sight
            Ask(v, cdr, true); Step();                                     // t = 1.0
            Assert.Equal(OpeningState.Opening, Slot(v, 2).State);         // id 3, the commander's hatch
            Assert.True(Slot(v, 2).CrewExposed);
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);           // the ramp stays up
            Assert.Equal(OpeningState.Closed, Slot(v, 1).State);           // the driver's hatch too
            for (int i = 0; i < 20; i++) Step();                           // t = 11: far past 1.5 + 2
            Assert.Equal(OpeningState.Opening, Slot(v, 2).State);
            Assert.Equal(1f, _w.GetComponentRO<VehicleOpenings>(v).ProgressAt(2, 1.5f, _t));

            Ask(v, pax, true); Step();                                     // a passenger: the ramp is no hatch
            Ask(v, stranger, true); Step();                                // not aboard
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);
            Assert.Equal(1L, _sys.Requests);

            Ask(v, cdr, false); Step();                                    // head in
            Assert.Equal(OpeningState.Closing, Slot(v, 2).State);
            Assert.Equal(_t, Slot(v, 2).Since);
            Assert.False(Slot(v, 2).CrewExposed);
            Assert.Equal(2L, _sys.Requests);

            Ask(v, cdr, true); Step();                                     // out again — and then he dismounts
            Assert.True(Slot(v, 2).CrewExposed);
            Seat(v, 1, Entity.Null); Step();
            Assert.False(Slot(v, 2).CrewExposed);
            for (int i = 0; i < 8; i++) Step();                            // 4 s idle > 1.5 + 2
            Assert.Equal(OpeningState.Closing, Slot(v, 2).State);

            var theirs = Vehicle(Ifv, SeatRole.Commander);
            _w.AddComponent(theirs, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            var c2 = _w.CreateEntity();
            Seat(theirs, 0, c2);
            Ask(theirs, c2, true); Step();
            Assert.False(_w.HasComponent<VehicleOpenings>(theirs));      // the transport carries it to its arbiter
        }

        /// <summary>
        /// ⭐ <c>CE-3745</c> (Vehicles_With_Decks H-8 ③) — a <c>Lower</c> request from a PASSENGER lowers the ramp serving his seat (Opening, held down past the idle
        /// close) and touches no hatch; <c>Raise</c> closes it; a <c>HeadOut</c> from the same passenger still opens nothing (the ramp is no hatch).
        /// 🔴 Red-proof: the verb's kind filter dropped (Lower filtered to hatches) ⇒ the ramp stays up ⇒ red.
        /// </summary>
        [Fact]
        public void CE3745_ALowerRequest_LowersTheRampServingHisSeat_AndRaiseClosesIt()
        {
            var v = Vehicle(Ifv, SeatRole.Driver, SeatRole.Commander, SeatRole.Gunner, SeatRole.Passenger);
            var pax = _w.CreateEntity();
            Seat(v, 3, pax);
            Step();
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.HeadOut }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);          // a head out opens no ramp
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Lower }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);         // the ramp
            Assert.Equal(OpeningState.Closed, Slot(v, 1).State);          // no hatch
            for (int i = 0; i < 20; i++) Step();                           // far past the idle close
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);         // held down
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Raise }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
        }

        /// <summary>
        /// ⭐ <c>CE-3749</c> (Vehicles_With_Decks C-5) — a lowered SHAPED ramp does not close while a man stands on it (Aboard the craft, his place beyond the hinge):
        /// a Raise is refused while he is there and obeyed once he has stepped back into the well. 🔴 Red-proof: the occupied check dropped ⇒ it closes on him.
        /// </summary>
        [Fact]
        public void CE3749_ARampWithAManOnIt_DoesNotClose()
        {
            _w.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            _w.RegisterComponent<NetworkIdentity>();
            var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
            _w.AddComponent(v, new NetworkIdentity { Value = 3749 });
            var pax = _w.CreateEntity();
            Seat(v, 1, pax);
            Step();
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Lower }); _w.Bus.SwapBuffers(); Step();
            for (int i = 0; i < 20; i++) Step();                                                         // down
            var walker = _w.CreateEntity();
            _w.AddComponent(walker, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3749), Local = new System.Numerics.Vector3(8.8f, 0.5f, 0.15f) });
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Raise }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);                                      // he is on it: it stays down
            _w.GetComponentRW<Fdp.Toolkit.Terrain.Aboard>(walker).Local = new System.Numerics.Vector3(3f, 0f, 0.27f);   // back in the well
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Raise }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13394</c> / <c>CE-15028</c> (Vehicles_With_Decks §5p) — a ramp lowered TO PASS stays down past its idle time while a man aboard is on his way to a place off the craft, though nobody
        /// stands on it, and a Raise is refused too; once his move has ended it comes up by itself. A man walking about the deck, one who has given up, or a craft under way holds nothing.
        /// 📐 nv-landing-craft-jeep: it rose at 20.2 s in the faces of four men 3 to 7 m from it. 🔴 Red-proofs: the leaving check dropped · LowerToPass held as Lower · the goal test dropped · the
        /// ended-move test dropped · the standing test dropped · CE-3794: the coming-aboard half dropped · the frame-local goal read as a map point.
        /// </summary>
        [Fact]
        public void CE13394_ARampStaysDown_ForAManOnHisWayOff_AndComesUpBehindHim()
        {
            _w.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
            _w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
            _w.AddComponent(v, new NetworkIdentity { Value = 3749 });
            _w.AddComponent(v, new SimTransform { Position = new System.Numerics.Vector3(100f, 50f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(v, new SimVelocity());
            var man = _w.CreateEntity();
            _w.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3749), Local = new System.Numerics.Vector3(3f, 0f, 0.27f) });
            _w.AddComponent(man, new SimTransform { Position = new System.Numerics.Vector3(103f, 50f, 0.27f), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(man, new Fdp.Toolkit.Navigation.NavigationIntent { IntentId = 7, Mode = Fdp.Toolkit.Navigation.NavigationMode.DirectPoint, FinalDestination = new System.Numerics.Vector3(150f, 50f, 0f) });
            _w.AddComponent(man, new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = 7, Result = Fdp.Toolkit.Navigation.NavigationResult.InProgress });
            void Ask(OpeningVerb verb) { _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = man, Verb = verb, DoorPlus1 = 1 }); _w.Bus.SwapBuffers(); Step(); }
            void Lowered() { Ask(OpeningVerb.LowerToPass); for (int i = 0; i < 20; i++) Step(); }   // far past the idle close
            Step();

            Lowered();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);                                      // ★ he is on his way: it stays down
            Ask(OpeningVerb.Raise);
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);                                      // ★ nobody raises it in his face
            _w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(man).Result = Fdp.Toolkit.Navigation.NavigationResult.FailedBlocked;
            for (int i = 0; i < 20; i++) Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);                                      // ★ his move is over: up by itself (it was lowered to pass)

            ref var intent = ref _w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationIntent>(man);
            intent.IntentId = 8; intent.FinalDestination = new System.Numerics.Vector3(97f, 50f, 0.27f);
            Lowered();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);                                      // ★ a walk about the deck holds nothing
            intent = ref _w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationIntent>(man);
            intent.IntentId = 9; intent.Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint; intent.RouteEntityId = 3749; intent.FinalDestination = new System.Numerics.Vector3(-3f, 0f, 0.27f);
            Lowered();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);                                      // ★ nor a walk to a place in the craft's OWN frame (never read as a map point)
            Ask(OpeningVerb.LowerToPass);
            _w.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(man);
            _w.GetComponentRW<SimTransform>(man).Position = new System.Numerics.Vector3(112f, 50f, 0f);
            for (int i = 0; i < 20; i++) Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);                                      // ★ CE-3794: the same move from the beach is a man coming aboard: it stays down
            _w.GetComponentRW<SimVelocity>(v).Linear = new System.Numerics.Vector3(2f, 0f, 0f);
            for (int i = 0; i < 20; i++) Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);                                      // ★ a craft under way holds nothing
        }

        /// <summary>
        /// ⭐ <c>CE-3801</c> — a lowered ramp does not close while a man is climbing onto it from the water (his over-the-side crossing ends on it; he is not yet
        /// <c>Aboard</c>). 📐 nv-board-from-deep-water: a man who had boarded asked it up and it rose under the next man mid-climb. 🔴 Red-proof: the climbing
        /// check dropped ⇒ it closes on him.
        /// </summary>
        [Fact]
        public void CE3801_ARampWithAManClimbingOntoIt_DoesNotClose()
        {
            _w.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            _w.RegisterComponent<Fdp.Core.SimTransform>();
            var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
            _w.AddComponent(v, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(100f, 50f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            var pax = _w.CreateEntity();
            Seat(v, 1, pax);
            Step();
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Lower }); _w.Bus.SwapBuffers(); Step();
            for (int i = 0; i < 20; i++) Step();                                                         // down
            var climber = _w.CreateEntity();
            _w.AddComponent(climber, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.OverSide, To = new System.Numerics.Vector3(109.7f, 50f, 0.1f) });
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Raise }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);                                      // he is climbing onto it: it stays down
            _w.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(climber);
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = pax, Verb = OpeningVerb.Raise }); _w.Bus.SwapBuffers(); Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
            // ⭐ the race: the raise was taken before his climb began ⇒ the closing ramp goes down again under him
            _w.AddComponent(climber, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.OverSide, To = new System.Numerics.Vector3(109.7f, 50f, 0.1f) });
            Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3746</c> (Vehicles_With_Decks H-8 ①②, C-6, slice A) — a seated man's step-out of a landing craft is HELD on the craft's owner until its ramp is
        /// DOWN: the ramp is asked down at once, he stays aboard while it lowers (8 s), and the frame it reaches 1 he leaves — at the ramp's FOOT in the craft's
        /// frame (the craft turned 90°: the foot is north of it), never over the side. 🔴 Red-proofs: the hold dropped ⇒ he is out at once; the foot dropped ⇒ he
        /// leaves over the side / beside the hull, not 60.73 north; ⭐ CE-3792 the side step dropped ⇒ he stands in the exit lane (x 100).
        /// </summary>
        [Fact]
        public void CE3746_AManLeavingALandingCraft_WaitsForTheRampDown_ThenStepsOffItsFoot()
        {
            _w.RegisterComponent<IsEmbarkedTag>();
            _w.RegisterComponent<Fdp.Core.SimTransform>();
            _w.RegisterComponent<ActorCapabilityState>();
            _w.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
            var embark = new EmbarkationSystem();
            var v = Vehicle(Lcm, SeatRole.Driver, SeatRole.Passenger);
            var yaw = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, MathF.PI / 2f);   // bow NORTH
            _w.AddComponent(v, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(100f, 50f, 0f), Rotation = yaw });
            var pax = _w.CreateEntity();
            _w.AddComponent(pax, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(100f, 50f, 0.5f), Rotation = yaw });
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, pax, v));
            Step();

            _w.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = pax, Vehicle = v });
            _w.Bus.SwapBuffers();
            double asked = _t, outAt = -1;
            for (int i = 0; i < 40 && outAt < 0; i++)
            {
                _t += 0.5;
                _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t });
                embark.Execute(_w, 0.5f);
                if (!_w.HasComponent<IsEmbarkedTag>(pax)) outAt = _t;
                _sys.Execute(_w, 0.5f);
                _w.Bus.SwapBuffers();
            }
            Assert.True(embark.Held > 0, "held");
            Assert.True(outAt - asked >= 8f, $"he left {outAt - asked:F1} s after asking — before the 8 s ramp was down");
            Assert.True(outAt - asked <= 9.5f, $"he left {outAt - asked:F1} s after asking");
            var at = _w.GetComponentRO<Fdp.Core.SimTransform>(pax).Position;
            Assert.InRange(at.Y, 60.6f, 60.9f);   // 7.54 + 2.6·sin 95° + 0.6 ahead of the bow, turned north
            // ⭐ CE-3792 — and BESIDE the ramp's lane, never in it: 3.4/2 + 1.0 m off its centre line (the craft turned north: the lane runs along y, he stands off in x)
            Assert.InRange(MathF.Abs(at.X - 100f), 2.6f, 2.8f);
        }

        // ── ⭐⭐ CE-3757 — a layout vehicle's doors ARE its openings ─────────────────────────────────

        private const long Bus = 304;

        /// <summary>A bus at the origin (front door on its right at x 4.85, the middle one at x 0) carrying <c>bus-saloon</c>, on a flat world.</summary>
        private (Entity Bus, Fdp.Toolkit.Terrain.TerrainWorld Terrain) CityBus(string template = "bus-saloon")
        {
            _w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>(); _w.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); _w.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            _w.RegisterComponent<IsEmbarkedTag>(); _w.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>(); _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""",
                "c3757", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            _w.SetSingletonManaged(terrain);
            var bus = new TkbTemplate("Bus", Bus) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 82 } };
            bus.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto>
                {
                    new() { Id = 0, Kind = OpeningKind.Door, Roles = new() { SeatRole.Driver, SeatRole.Passenger }, OpenSeconds = 1.5f },
                    new() { Id = 1, Kind = OpeningKind.Door, Roles = new() { SeatRole.Passenger }, OpenSeconds = 1.5f },
                },
            });
            _w.GetSingletonManaged<ITkbDatabase>()!.Register(bus);
            var v = Vehicle(Bus, SeatRole.Driver, SeatRole.Passenger);
            _w.AddComponent(v, new NetworkIdentity { Value = 3757 });
            _w.AddComponent(v, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32(template) });
            _w.AddComponent(v, new SimTransform { Position = System.Numerics.Vector3.Zero, Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(v, new SimVelocity());
            return (v, terrain);
        }

        private Entity OnFoot(float x, float y)
        {
            var m = _w.CreateEntity();
            _w.AddComponent(m, new SimTransform { Position = new System.Numerics.Vector3(x, y, 0f), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _w.AddComponent(m, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            return m;
        }

        private void Move(Entity e, float x, float y) { _w.Tick(); _w.SetComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, y, 0f), Rotation = System.Numerics.Quaternion.Identity }); }

        private void AskDoor(Entity v, Entity man, int id, OpeningVerb verb = OpeningVerb.Lower)
        {
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = man, Verb = verb, DoorPlus1 = (byte)(id + 1) });
            _w.Bus.SwapBuffers();
        }

        /// <summary>A line at chest height through the front doorway, from the kerb into the saloon.</summary>
        private bool FrontDoorwayBlocked(Fdp.Toolkit.Terrain.TerrainWorld t)
        {
            _w.Tick();
            return t.SegmentBlocked(new System.Numerics.Vector3(4.85f, -3f, 1.2f), new System.Numerics.Vector3(4.85f, 0f, 1.2f), Fdp.Toolkit.Terrain.DoorStates.Of(_w, t));
        }

        /// <summary>
        /// ⭐ §11e C — a closed bus door blocks; asked open it is a gap once it has turned; the door has NO door entity; a man by the doorway keeps it open past the
        /// hold, and it shuts once he has gone. 🔴 Red-proof: <c>InDoorway</c> answering false ⇒ it shuts on him ⇒ red.
        /// </summary>
        [Fact]
        public void CE3757_ABusDoor_IsItsOpening_ClosedBlocks_OpenIsAGap_AndItNeverShutsOnAManInIt()
        {
            var (v, t) = CityBus();
            _w.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            var man = OnFoot(4.85f, -2.2f);                                            // beside the hull, 1 m out
            Step();                                                                     // first sight
            var doorSpawn = new Fdp.Toolkit.Terrain.FrameDoorSpawnSystem();
            doorSpawn.Execute(_w, 0.1f);
            Assert.Equal(0, doorSpawn.Requested);                                       // both doors are openings: no door entity
            Assert.True(FrontDoorwayBlocked(t));

            AskDoor(v, man, 0); Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            Assert.False(Slot(v, 0).CrewExposed);                                       // not pinned: it closes by itself
            Assert.Equal(OpeningState.Closed, Slot(v, 1).State);
            Assert.True(FrontDoorwayBlocked(t));                                        // still turning
            Step(); Step(); Step();                                                     // 1.5 s
            Assert.False(FrontDoorwayBlocked(t));

            Move(man, 4.85f, -1.4f);                                                    // in the doorway
            for (int i = 0; i < 20; i++) Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            AskDoor(v, man, 0, OpeningVerb.Raise); Step();                              // nor on request
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);

            Move(man, 20f, 20f);
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(OpeningState.Closing, Slot(v, 0).State);
            for (int i = 0; i < 4; i++) Step();
            Assert.True(FrontDoorwayBlocked(t));
        }

        /// <summary>
        /// ⭐ §11e C — who may ask for a bus door: a man within 3 m of the hull, one standing Aboard or a seated one; not a man further off, not a non-seated man's
        /// by-his-seat request; and no door opens while the bus moves. 🔴 Red-proof: the speed test dropped ⇒ the moving bus opens ⇒ red.
        /// </summary>
        [Fact]
        public void CE3757_ABusDoorRequest_FromTheKerbOrAboard_NotFromFar_AndNotWhileItDrives()
        {
            var (v, _) = CityBus();
            var far = OnFoot(4.85f, -9f);
            var near = OnFoot(4.85f, -3.9f);                                            // 2.7 m from the side
            var aboard = OnFoot(0f, 0f);
            _w.AddComponent(aboard, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3757) });
            Step();
            AskDoor(v, far, 0); Step();
            _w.Bus.Publish(new OpeningRequestEvent { Vehicle = v, Man = near, Verb = OpeningVerb.Lower }); _w.Bus.SwapBuffers(); Step();   // by his seat: he has none
            Assert.Equal(0L, _sys.Requests);

            _w.GetComponentRW<SimVelocity>(v).Linear = new System.Numerics.Vector3(2f, 0f, 0f);
            AskDoor(v, near, 0); Step();
            AskDoor(v, aboard, 1); Step();
            Assert.Equal(OpeningState.Closed, Slot(v, 0).State);
            Assert.Equal(OpeningState.Closed, Slot(v, 1).State);

            // ⭐ CE-3759 — a man rising from his seat or sitting down uses no door, driving or parked. 🔴 Red-proof: the layout's doors left in the seat rule ⇒ both open at 10 m/s
            for (int parked = 0; parked < 2; parked++)
            {
                _w.GetComponentRW<SimVelocity>(v).Linear = parked == 1 ? default : new System.Numerics.Vector3(10f, 0f, 0f);
                _w.GetComponentRW<PassengerBuffer>(v).Passengers[3] = aboard; Step();
                _w.GetComponentRW<PassengerBuffer>(v).Passengers[3] = Entity.Null; Step();
                Assert.Equal(OpeningState.Closed, Slot(v, 0).State);
                Assert.Equal(OpeningState.Closed, Slot(v, 1).State);
            }

            AskDoor(v, near, 0); Step();
            AskDoor(v, aboard, 1); Step();
            Assert.Equal(OpeningState.Opening, Slot(v, 0).State);
            Assert.Equal(OpeningState.Opening, Slot(v, 1).State);
        }

        /// <summary>⭐ <c>CE-16006</c> — the box truck's two-leaf rear door is its opening 0: shut it blocks the way in, asked by a man behind the truck it is a gap across the whole doorway. 🔴 Red-proof: the template's
        /// door without <c>"opening": 0</c> ⇒ it never opens.</summary>
        [Fact]
        public void CE16006_TheBoxTrucksRearDoor_OpensForAManBehindIt()
        {
            var (v, t) = CityBus("box-truck-cargo");
            bool Blocked(float y) { _w.Tick(); return t.SegmentBlocked(new System.Numerics.Vector3(-8f, y, 2f), new System.Numerics.Vector3(-4f, y, 2f), Fdp.Toolkit.Terrain.DoorStates.Of(_w, t)); }
            var man = OnFoot(-6.8f, 0f);
            Step();
            Assert.True(Blocked(0f));
            AskDoor(v, man, 0);
            for (int i = 0; i < 4; i++) { Step(); AskDoor(v, man, 0); }
            Assert.False(Blocked(0f));
            Assert.False(Blocked(0.9f), "the whole 2.0 m");
            Assert.False(Blocked(-0.9f), "the whole 2.0 m");
        }
    }
}
