using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using System.IO;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐ <c>CE-2436</c> AU-5 — an aircraft ON THE GROUND is no air contact (<see cref="FlightGround.OnTheGround"/>, read by
    /// <see cref="AirContacts.IsAir"/>): a drone parked on the ground — though it reads <c>Airborne</c> 1, the translator's default (measured live:
    /// Red's outpost sheltered from Blue's parked drones at t = 0) — and one its model has put down (<c>Airborne</c> 0) are not; the same drone
    /// 30 m up, or skimming 0.5 m over the ground at 10 m/s, is. ✅ Red-proof: the ground test dropped from <c>IsAir</c> ⇒ the parked drone is air ⇒ red.
    /// </summary>
    public sealed unsafe class FlightGroundTests
    {
        [Fact]
        public void CE2436_AParkedDrone_IsNoAirContact_OneInTheAirIs()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<Locomotion>();
            w.RegisterComponent<FlightState>();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SimVelocity>();
            w.RegisterComponent<TargetMemory>();

            Entity Drone(Vector3 at, byte airborne, Vector3 velocity)
            {
                var d = w.CreateEntity();
                w.AddComponent(d, new Locomotion { Class = LocomotionClass.Rotorcraft });
                w.AddComponent(d, new FlightState { Airborne = airborne });
                w.AddComponent(d, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                w.AddComponent(d, new SimVelocity { Linear = velocity });
                return d;
            }
            bool Air(Entity d)
            {
                var mem = new TargetMemory();
                mem.EntityIds[0] = (long)d.PackedValue;
                mem.Count = 1;
                return AirContacts.IsAir(w, in mem, 0);
            }

            Assert.False(Air(Drone(Vector3.Zero, 1, Vector3.Zero)));                            // parked, Airborne still 1
            Assert.False(Air(Drone(new Vector3(5f, 0f, 0f), 0, Vector3.Zero)));                 // put down by its model
            Assert.True(Air(Drone(new Vector3(10f, 0f, 30f), 1, Vector3.Zero)));                // hovering 30 m up
            Assert.True(Air(Drone(new Vector3(15f, 0f, 0.5f), 1, new Vector3(10f, 0f, 0f))));  // skimming low, fast
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14005</c> / <c>CE-14004</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R1, SA-R2) — A HELICOPTER STANDING ON A
        /// MOVING BUILDING'S DECK IS ON THE GROUND, AND IS NO AIR CONTACT. 📐 The defect this pins: <see cref="FlightGround.OnTheGround"/> asks
        /// <c>GroundHeightAt</c> — the BARE TERRAIN — though the query it already holds (<c>WorldQuery.Of</c> hands it a
        /// <see cref="TerrainWorldQuery"/> whose <c>Doors</c> carry the frame poses) can answer the deck. ⇒ an airframe PLACED on a carrier's deck
        /// (<c>Airborne</c> 1, the translator's default — only a flying order lands one) reads as flying 6 m up, so
        /// <see cref="AirContacts.IsAir"/> calls it an air contact and its own side's air defence may be cued at it.
        /// ⚠ An airframe its own model put down (<c>Airborne</c> 0) is already fine — the defect is the PLACED case, which is exactly
        /// <c>CE-3819</c>'s (a UH-60 placed on the carrier's flight deck). 🔴 Red before CE-14004's surface reader.
        /// </summary>
        /// <summary>
        /// ⭐⭐⭐ <c>CE-14027</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §36) — A PLACED AIRFRAME RESTS ON ITS GEAR, AND A DRONE DOES NOT.
        /// 🔒 <c>OnTheGround</c>'s first arm (<c>Airborne == 0</c>) answers for a LANDED aircraft; a PLACED one reads <c>Airborne = 1</c> (CE-3819)
        /// and only the HEIGHT arm answers for it. ⛔ With a flat 1 m a UH-60 standing on a deck on its 1.75 m gear read as airborne, so
        /// <c>AirContacts.IsAir</c> made it an air contact its own side could be cued at — the bug CE-14005 set out to kill.
        /// <para>⛔⛔ And a flat BIGGER constant would be worse: a helicopter and a quadcopter share one <c>LocomotionClass</c>, so 5 m would call a
        /// drone hovering still at 4 m "on the ground". ⭐ This rail pins BOTH ends, which is the whole point: the answer is per-TYPE gear height,
        /// and <c>RestingHeight</c> is 0 without gear contacts.</para>
        /// 🔴 Red-proof: the clearance put back to a flat <c>GroundClearanceM</c> ⇒ the parked helicopter is an air contact ⇒ red.
        /// </summary>
        [Fact]
        public void CE14027_APlacedHelicopterOnItsGear_IsOnTheGround_ButAHoveringDroneIsNot()
        {
            var assets = TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));
            var terrain = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "ce14027", assets);
            using var w = new EntityRepository();
            w.RegisterComponent<Locomotion>();
            w.RegisterComponent<FlightState>();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SimVelocity>();
            w.RegisterComponent<TargetMemory>();
            w.RegisterComponent<DoorState>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            w.RegisterManagedComponent<TerrainObjectKey>();
            w.RegisterComponent<FramedBuilding>();
            w.SetSingletonManaged(terrain);
            var ship = w.CreateEntity();
            w.AddComponent(ship, new FramedBuilding { Template = new FixedString32("frame-platform") });
            w.AddComponent(ship, new SimTransform { Position = new Vector3(0f, 0f, 6f), Rotation = Quaternion.Identity });
            float deck = terrain.SurfaceZ(5f, 3f, 6.3f, DoorStates.Of(w, terrain));

            // ⭐ a REAL airframe type: the UH-60's gear of the CE-14004 fixture, so RestingHeight is its own 1.75 m and not a guess
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var tmpl = new Fdp.Interfaces.TkbTemplate("heli", (Fdp.Core.TkbTypeId)9404);
            tmpl.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                GroundContacts =
                {
                    new Fdp.Toolkit.Tkb.Domain.GroundContactPoint { Name = "main left",  X = 2.6f,  Y = 1.35f,  Z = -1.75f },
                    new Fdp.Toolkit.Tkb.Domain.GroundContactPoint { Name = "main right", X = 2.6f,  Y = -1.35f, Z = -1.75f },
                    new Fdp.Toolkit.Tkb.Domain.GroundContactPoint { Name = "tail",       X = -6.2f, Y = 0f,     Z = -1.75f },
                },
            });
            db.Register(tmpl);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            Assert.Equal(1.75f, Fdp.Toolkit.Tkb.Domain.BodyGeometry.RestingHeight(tmpl.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!), 2);   // the fixture itself

            // a UH-60 PLACED on the deck, standing on its gear: its reference point rides 1.75 m up
            var heli = w.CreateEntity();
            w.AddComponent(heli, new Locomotion { Class = LocomotionClass.Rotorcraft });
            w.AddComponent(heli, new FlightState { Airborne = 1 });   // PLACED, never flown (CE-3819)
            w.AddComponent(heli, new SimTransform { Position = new Vector3(5f, 3f, deck + 1.75f), Rotation = Quaternion.Identity });
            w.AddComponent(heli, new SimVelocity { Linear = Vector3.Zero });
            w.AddComponent(heli, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9404 });

            var mem = new TargetMemory();
            mem.EntityIds[0] = (long)heli.PackedValue; mem.Count = 1;
            Assert.True(FlightGround.OnTheGround(w, heli), "a helicopter standing on a deck ON ITS GEAR is on the ground");
            Assert.False(AirContacts.IsAir(w, in mem, 0), "and is no air contact its own side can be cued at");

            // ⭐ CE-15029 (found walking tutorial T82) — an aircraft BORN on the ground (Add Entity, a runway's parking spot) stands on that gear too; a soldier's feet are at 0.
            //   🔴 Red-proof: drop the RestHeightOf line in SpawnLevels.Apply ⇒ 0 instead of 1.75 ⇒ red.
            float BornAt(LocomotionClass cls)
            {
                var born = w.CreateEntity();
                w.AddComponent(born, new Locomotion { Class = cls });
                w.AddComponent(born, new SimTransform { Position = new Vector3(200f, 200f, 77f), Rotation = Quaternion.Identity });
                w.AddComponent(born, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9404 });
                Fdp.Toolkit.NetworkSpawning.SpawnLevels.Request(w, born, Fdp.Toolkit.NetworkSpawning.SpawnHeight.OnGround);
                return w.GetComponentRO<SimTransform>(born).Position.Z;
            }
            Assert.Equal(1.75f, BornAt(LocomotionClass.Rotorcraft), 2);
            Assert.Equal(0f, BornAt(LocomotionClass.Pedestrian), 2);

            // ⛔ a body with NO gear contacts - a quadcopter - hovering still 4 m up is NOT on the ground.
            //   ⚠ Deliberately over OPEN GROUND, not over the deck: 4 m above a deck, SurfaceZ answers the ground BENEATH her, so a drone there is
            //   excluded by the surface and not by the clearance - measured, a first version of this rail stayed green under a flat 5 m and proved
            //   nothing. Over open ground the clearance is the ONLY thing that can exclude it, which is what this must pin.
            var drone = w.CreateEntity();
            w.AddComponent(drone, new Locomotion { Class = LocomotionClass.Rotorcraft });   // the SAME class as the helicopter
            w.AddComponent(drone, new FlightState { Airborne = 1 });
            w.AddComponent(drone, new SimTransform { Position = new Vector3(120f, 120f, 4f), Rotation = Quaternion.Identity });
            w.AddComponent(drone, new SimVelocity { Linear = Vector3.Zero });              // hovering: STILL
            var mem2 = new TargetMemory();
            mem2.EntityIds[0] = (long)drone.PackedValue; mem2.Count = 1;
            Assert.False(FlightGround.OnTheGround(w, drone), "a drone hovering 4 m up is NOT on the ground, whatever a helicopter's gear is");
            Assert.True(AirContacts.IsAir(w, in mem2, 0), "air defence must still see it");
        }

        [Fact]
        public void CE14005_AHelicopterStandingOnAFramesDeck_IsOnTheGround_AndNoAirContact()
        {
            var assets = TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));
            var terrain = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "ce14005", assets);

            using var w = new EntityRepository();
            w.RegisterComponent<Locomotion>();
            w.RegisterComponent<FlightState>();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SimVelocity>();
            w.RegisterComponent<TargetMemory>();
            w.RegisterComponent<DoorState>();
            w.RegisterManagedComponent<TerrainObjectKey>();
            w.RegisterComponent<FramedBuilding>();
            w.SetSingletonManaged(terrain);

            // the frame: a 10 x 6 m deck, 6 m up — the carrier's deck in miniature, same machinery (FramedBuilding + FramePoses)
            var ship = w.CreateEntity();
            w.AddComponent(ship, new FramedBuilding { Template = new FixedString32("frame-platform") });
            w.AddComponent(ship, new SimTransform { Position = new Vector3(0f, 0f, 6f), Rotation = Quaternion.Identity });

            // where the deck actually is, asked the way a man on it is answered (the doors view carries the frame)
            float deck = terrain.SurfaceZ(5f, 3f, 6.3f, DoorStates.Of(w, terrain));
            // the fixture itself, not the claim: a frame's lowest floor IS its origin (FramedBuildings baseZ 0), so the deck is the frame's z —
            // and the point is that it is 6 m over the bare ground, which is what the old bare-ground test could not see
            Assert.Equal(6f, deck, 2);

            var heli = w.CreateEntity();
            w.AddComponent(heli, new Locomotion { Class = LocomotionClass.Rotorcraft });
            w.AddComponent(heli, new FlightState { Airborne = 1 });   // PLACED, never flown — the translator's default (CE-3819)
            w.AddComponent(heli, new SimTransform { Position = new Vector3(5f, 3f, deck), Rotation = Quaternion.Identity });
            w.AddComponent(heli, new SimVelocity { Linear = Vector3.Zero });

            var mem = new TargetMemory();
            mem.EntityIds[0] = (long)heli.PackedValue;
            mem.Count = 1;

            Assert.True(FlightGround.OnTheGround(w, heli), "a helicopter standing on a deck is on the ground");
            Assert.False(AirContacts.IsAir(w, in mem, 0), "and is no air contact");

            // and the terrain's own answer is still the terrain's: 6 m below, which is why the bare-ground test fails it
            Assert.True(deck - terrain.GroundHeightAt(5f, 3f) > FlightGround.GroundClearanceM,
                "the deck must be further above the bare ground than the clearance, or this rail proves nothing");
        }
    }
}
