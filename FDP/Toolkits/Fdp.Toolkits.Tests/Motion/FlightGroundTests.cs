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
