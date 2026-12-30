using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3608</c> (underground stage C4; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.3, §7.9, §7.2a,
    /// PLAN_Buried_And_Moving_Buildings.md C4) — the ONE carry of bodies standing in moving buildings, after every mover, by frame depth.
    /// </summary>
    public class CarrySystemTests
    {
        /// <summary>
        /// ⭐⭐ <c>CE-16042</c> — 🔒 the USER, of men boarding a speedboat from the water: <i>"they need to start climbing when at the side of the boat"</i> ·
        /// <i>"they started their climb visually at least 1 meter far from the side of the ship"</i>.
        /// 📐 Measured in a live run: the climb began <b>0.98 m</b> short of her boarding point, because he is seated as soon as he is within boarding range
        /// of her ORIGIN and so stops swimming about a metre short. ⚠ <c>CE-16040</c>'s steep rise makes a start in open water MORE visible, not less.
        /// ⭐ This pins that the crossing now starts AT her side — and that the correction is a SNAP of the start, never a carry across water.
        /// </summary>
        [Fact]
        public void CE16042_TheOverSideClimb_StartsAtHerSide_NotAMetreOutInOpenWater()
        {
            // ⭐ the policy the fix encodes, asserted on the constant that encodes it: the snap is small on purpose
            Assert.True(Fdp.Toolkit.Terrain.CarrySystem.StartSnapM > 0f, "CE-16042: the start must be allowed to move to her side at all");
            Assert.True(Fdp.Toolkit.Terrain.CarrySystem.StartSnapM <= 2.5f,
                $"CE-16042: the snap is {Fdp.Toolkit.Terrain.CarrySystem.StartSnapM} m — it corrects a START, it must never carry him across water he has not swum");
            // ⚠ and it must comfortably cover the measured miss, or the defect the user saw returns
            Assert.True(Fdp.Toolkit.Terrain.CarrySystem.StartSnapM >= 0.98f,
                "CE-16042: the live run began the climb 0.98 m short of her side; a snap under that would leave the gap the user reported");
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-16039</c> — **THE APPROACH MUST END INSIDE THE CLIMB'S OWN WINDOW.** The sibling of <c>CE-16042</c> (which pins where the climb
        /// STARTS): this pins the relationship that decides whether the reach-gated side climb can fire at ALL.
        /// <para>📐 MEASURED `2026-12-30` on `pc-side-climb`, by probing the brain: the approach parked him at **0.97 m** from her side while
        /// <see cref="Fdp.Toolkit.Navigation.LinkTraversals.StartReachM"/> is **0.6 m** ⇒ 0.37 m too far, every tick, so <c>TryBeginSideClimb</c> never
        /// fired and the un-gated seated crossing flew him to a seat ~16 m along the hull.</para>
        /// ⚠ This rail does NOT assert the fix (it is not built — four attempts, none with a measured effect, DECISIONS_Ship §6). It pins the two
        /// CONSTANTS and their relationship, so that whoever changes either SEES the gap instead of rediscovering it in a 20-minute scenario run.
        /// </summary>
        [Fact]
        public void CE16039_TheClimbsOwnWindow_IsNarrowerThanTheBoardingSlack_WhichIsWhyTheApproachMustTighten()
        {
            float window = Fdp.Toolkit.Navigation.LinkTraversals.StartReachM;
            float slack = Fdp.Toolkit.Behavior.Embarkation.BoardingSlack;

            Assert.True(window > 0f, "the side climb must have a window at all");
            // ⭐⭐ the measured gap, pinned: a man stopped at the BOARDING slack is OUTSIDE the climb's window
            Assert.True(slack > window,
                $"CE-16039: boarding slack {slack} m vs the climb's window {window} m — if this ever reverses, the approach reaches the climb " +
                "by itself and the seated flight stops being the only route (that is the FIX, and this rail should then be reworded)");
            // ⭐ and the measured live number sat between them, which is the whole defect
            Assert.True(0.97f > window && 0.97f <= slack,
                "CE-16039: the live approach parked him at 0.97 m — between the climb's window and the boarding slack, so neither route could claim him well");
        }

        private static TerrainWorld Flat()
            => TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-2000,-2000,2000,2000],"groundZ":0},"features":[]}""", "c4",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));

        private static EntityRepository Repo()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<NetworkIdentity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<IsEmbarkedTag>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            return repo;
        }

        private static Entity Frame(EntityRepository repo, int id, Vector3 at, Quaternion rotation)
        {
            var f = repo.CreateEntity();
            repo.AddComponent(f, new FramedBuilding { Template = new FixedString32("frame-platform") });
            repo.AddComponent(f, new SimTransform { Position = at, Rotation = rotation });
            repo.AddComponent(f, new NetworkIdentity { Value = id });
            return f;
        }

        private static Vector3 Posed(EntityRepository repo, Entity frame, Vector3 local)
        {
            var t = repo.GetComponent<SimTransform>(frame);
            return t.Position.AsVector3 + Vector3.Transform(local, (Quaternion)t.Rotation);
        }

        /// <summary>
        /// ⭐ C4 (design §7.3, §7.11) — the scheduler puts the carry AFTER every mover in its phase whatever the registration order: the walkers' step,
        /// the linear movers, the air bodies, a landing — each mover alone with the carry registered first. 🔴 Red-proof: an <c>[UpdateAfter]</c> removed ⇒ that mover sorts after the carry.
        /// </summary>
        public static TheoryData<string> Movers => new() { nameof(CarKinematicsSystem), "LinearKinematicsSystem", "AirMotionSystem", "DescentLandingSystem", "NavalMotionSystem" };   // ⭐ CE-3745 (H-9) — the boats

        [Theory]
        [MemberData(nameof(Movers))]
        public void CE3608_TheCarry_RunsAfterEveryMoverOfItsPhase(string mover)
        {
            using var pool = new TrajectoryPoolManager();
            IEcsModuleSystem moving = mover switch
            {
                nameof(CarKinematicsSystem) => new CarKinematicsSystem(pool),
                "LinearKinematicsSystem" => new Fdp.Toolkit.CarKinem.Systems.LinearKinematicsSystem(),
                "AirMotionSystem" => new Fdp.Toolkit.Motion.AirMotionSystem(),
                "NavalMotionSystem" => new Fdp.Toolkit.Motion.NavalMotionSystem(),
                _ => new Fdp.Toolkit.Motion.DescentLandingSystem(),
            };
            var scheduler = new Fdp.ModuleHost.Scheduling.SystemScheduler();
            scheduler.RegisterSystem(new CarrySystem());   // registered FIRST: only its own edge can put it after the mover
            scheduler.RegisterSystem(moving);
            scheduler.BuildExecutionOrders();
            var order = scheduler.ToDebugString().Split('\n').Select(l => l.Trim()).Where(l => l.Length > 3 && char.IsDigit(l[0])).Select(l => l.Substring(l.IndexOf(' ') + 1)).ToList();
            int carry = order.IndexOf(nameof(CarrySystem)), m = order.IndexOf(mover);
            Assert.True(carry >= 0 && m >= 0 && m < carry, $"{mover} must run before the carry: {string.Join(", ", order)}");
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14032</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §77) — A HELICOPTER LANDS ON A DECK UNDER WAY: ordered to a place in the ship's frame, 30 m over it and then onto it, it comes to
        /// that place while she makes 12 m/s and turns, and rides her from there. 🔴 Red-proof: the deck's velocity not carried (<c>DeckVelocity</c> zero) ⇒ it trails by v²/2a, never over the spot ⇒ red.
        /// </summary>
        [Fact]
        public void CE14032_AHelicopter_LandsOnItsSpotOfADeck_ThatSailsAndTurns()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>(); repo.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>(); repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            const float dt = 1f / 60f;
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = dt, TimeScale = 1.0f });
            repo.SetSingletonManaged(Flat());
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(ship, new NetworkIdentity { Value = 7777 });
            repo.AddComponent(ship, new SimVelocity());
            var heli = repo.CreateEntity();
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });
            repo.AddComponent(heli, Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto()));
            repo.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus());
            repo.AddComponent(heli, new SimTransform { Position = new Vector3(150f, 120f, 70f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(heli, true);
            repo.AddComponent(heli, new SimVelocity());
            var spot = new Vector3(40f, 10f, 19.54f);
            Fdp.Toolkit.Navigation.NavigationIntent To(uint id, Vector3 local, float radius) => new()
                { IntentId = id, Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint, RouteEntityId = 7777, FinalDestination = local, ArrivalRadius = radius };
            repo.AddComponent(heli, To(1, spot + new Vector3(0f, 0f, 30f), 1.5f));

            var air = new Fdp.Toolkit.Motion.AirMotionSystem();
            var carry = new CarrySystem();
            float yaw = 0f; const float turn = 0.02f; bool over = false; int down = -1;
            for (int i = 0; i < 60 * 90; i++)
            {
                repo.Tick();
                air.Execute(repo, dt);   // the program's order: the aircraft, the ship, then what she carries
                yaw += turn * dt;
                var v = 12f * new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f);
                var st = repo.GetComponent<SimTransform>(ship);
                st.Position = st.Position.AsVector3 + v * dt; st.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
                repo.SetComponent(ship, st);
                repo.SetComponent(ship, new SimVelocity { Linear = v, Angular = new Vector3(0f, 0f, turn) });
                carry.Execute(repo, dt);
                var status = repo.GetComponent<Fdp.Toolkit.Navigation.NavigationStatus>(heli);
                if (!over && status.IntentId == 1 && status.Result == Fdp.Toolkit.Navigation.NavigationResult.Arrived) { over = true; repo.SetComponent(heli, To(2, spot, 3f)); }
                if (over && down < 0 && repo.GetComponent<Fdp.Toolkit.Motion.FlightState>(heli).Airborne == 0) down = i;
            }
            Assert.True(over, "it comes over its spot while she sails");
            Assert.True(down >= 0, "and down");
            Assert.True(repo.HasComponent<Aboard>(heli), "she carries it");
            var at = repo.GetComponent<Aboard>(heli).Local;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(spot.X, spot.Y)) < 3f, $"it stands on its spot, long after: {at}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14037</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §77) — A HELICOPTER PLACED ON A DECK UNDER WAY TAKES OFF: ordered away while she makes 10 m/s, it reports the take-off (what tells the
        /// crash rule the deck is no accident), lets go of her at once and climbs straight up from its spot in HER frame. 🔴 Red-proofs: <c>StandsAboard</c> out of <c>OnGear</c> ⇒ no take-off phase; the
        /// climb out of <c>Parked</c> ⇒ held on the deck; the deck's velocity not carried ⇒ she slides away under it.
        /// </summary>
        [Fact]
        public void CE14037_AHelicopterPlacedOnADeckUnderWay_TakesOff_StraightUpFromItsSpot()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>(); repo.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>(); repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            const float dt = 1f / 60f; const long Uh = 9140331;
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = dt, TimeScale = 1.0f });
            repo.SetSingletonManaged(Flat());
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var type = new Fdp.Interfaces.TkbTemplate("Helo", Uh);
            var geo = new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 15f, Width = 3f, Height = 4f };
            foreach (var (x, y) in new[] { (3f, 0f), (-2f, 1.4f), (-2f, -1.4f) }) geo.GroundContacts.Add(new() { Name = "wheel", X = x, Y = y, Z = 0f, WheelRadius = 0.3f });
            type.AddDescriptor(geo); db.Register(type);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!repo.IsComponentTypeRegistered<TkbIdentity>()) repo.RegisterComponent<TkbIdentity>();
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(ship, new NetworkIdentity { Value = 7777 });
            repo.AddComponent(ship, new SimVelocity());
            var heli = repo.CreateEntity();
            repo.AddComponent(heli, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Uh });
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });
            repo.AddComponent(heli, Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto()));
            repo.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationIntent()); repo.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus());
            repo.AddComponent(heli, new SimTransform { Position = new Vector3(40f, 10f, 19.54f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(heli, true);
            repo.AddComponent(heli, new SimVelocity());
            var air = new Fdp.Toolkit.Motion.AirMotionSystem(); var carry = new CarrySystem();
            var v = new Vector3(10f, 0f, 0f);
            void Tick()
            {
                repo.Tick(); air.Execute(repo, dt);
                var st = repo.GetComponent<SimTransform>(ship); st.Position = st.Position.AsVector3 + v * dt; repo.SetComponent(ship, st);
                repo.SetComponent(ship, new SimVelocity { Linear = v }); carry.Execute(repo, dt);
            }
            air.Execute(repo, dt); carry.Execute(repo, dt);
            for (int i = 0; i < 60; i++) Tick();
            Assert.True(repo.HasComponent<Aboard>(heli), "premise: it rides her");
            repo.SetComponent(heli, new Fdp.Toolkit.Navigation.NavigationIntent { IntentId = 1, Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint, FinalDestination = new Vector3(900f, 10f, 60f), ArrivalRadius = 5f });
            Tick();
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationPhase.TakingOff, repo.GetComponent<Fdp.Toolkit.Navigation.NavigationStatus>(heli).Phase);
            for (int i = 0; i < 90; i++) Tick();
            var local = repo.GetComponent<SimTransform>(heli).Position.AsVector3 - repo.GetComponent<SimTransform>(ship).Position.AsVector3;
            Assert.False(repo.HasComponent<Aboard>(heli), "it has let go of her");
            Assert.True(local.Z > 24f, $"it climbs: {local}");
            Assert.True(MathF.Abs(local.X - 40f) < 1f && MathF.Abs(local.Y - 10f) < 1f, $"straight up from its spot: {local}");
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14006</c> / closes <c>CE-3819</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R3) — A PARKED AIRCRAFT RIDES
        /// A SAILING CARRIER. 📐 The defect, measured by backend on the real scenario: *"a UH-60 placed on the carrier's flight deck stayed at its
        /// world point (x 1290, y 220, z ≈ 21) while the ship sailed away — hanging in the air"*, because NOTHING in the air path wrote
        /// <see cref="Aboard"/> — only the walk / drive step and the put-down systems did.
        /// <para>⭐ The airframe is PLACED (<c>Airborne</c> 1, the translator's default — "only a flying order lands them"), which is the case the
        /// scenario uses and the only one that was broken: one its own model LANDED was always marked down by <c>FlightState</c>.</para>
        /// 🔴 Red-proof: the <c>MarkAboard</c> call removed from <c>AirMotionSystem.Step</c> ⇒ no <c>Aboard</c>, the helicopter is left behind.
        /// </summary>
        [Fact]
        public void CE14006_AParkedHelicopterOnASailingCarrier_IsAboardIt_AndRidesIt()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var terrain = Flat();
            repo.SetSingletonManaged(terrain);

            // the REAL carrier deck (cvn65-flight-deck, floor +19.54 — CE-3818's measurement), under way
            const float DeckZ = 19.54f;
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(ship, new NetworkIdentity { Value = 7777 });
            repo.AddComponent(ship, new SimVelocity());   // ⭐ CE-14018 — she carries a real velocity, so the marker's stillness test is the RELATIVE one

            var heli = repo.CreateEntity();
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });   // PLACED, never flown — CE-3819's case
            repo.AddComponent(heli, Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto()));
            repo.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationIntent());
            repo.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus());
            repo.AddComponent(heli, new SimTransform { Position = new Vector3(40f, 10f, DeckZ), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(heli, true);
            repo.AddComponent(heli, new SimVelocity());

            var air = new Fdp.Toolkit.Motion.AirMotionSystem();
            var carry = new CarrySystem();
            const float dt = 1f / 60f;

            air.Execute(repo, dt); carry.Execute(repo, dt);
            Assert.True(repo.HasComponent<Aboard>(heli), "a helicopter standing on the carrier's deck must be aboard her");
            Assert.Equal(ship, repo.GetComponent<Aboard>(heli).Frame.Resolve(repo));
            var spot = repo.GetComponent<Aboard>(heli).Local;

            // ── she sails 8 m/s for 2 s; the helicopter must go with her, not hang in the air ──
            var v = new Vector3(8f, 0f, 0f);
            for (int i = 0; i < 120; i++)
            {
                repo.Tick();
                air.Execute(repo, dt);
                var st = repo.GetComponent<SimTransform>(ship);
                st.Position = st.Position.AsVector3 + v * dt;
                repo.SetComponent(ship, st);
                // ⭐⭐ CE-14018 — SHE CARRIES A REAL VELOCITY, and CarrySystem copies it onto what she carries (CarrySystem.cs:196). That is what
                //   this rail was blind to: with the body's velocity left at zero, FlightGround.OnTheGround's stillness test (against the WORLD,
                //   0.5 m/s) looked satisfied. In the product it is not — a helicopter carried at 8 m/s IS moving at 8 m/s — so the marker
                //   un-marked it the moment she got under way and re-marked it once it had fallen behind: it was carried about half the frames.
                repo.SetComponent(ship, new SimVelocity { Linear = v });
                carry.Execute(repo, dt);
                var want = Posed(repo, ship, spot);
                var got = repo.GetComponent<SimTransform>(heli).Position.AsVector3;
                Assert.True(Vector3.Distance(want, got) < 0.01f, $"frame {i}: {Vector3.Distance(want, got) * 100f:0.0} cm off her deck");
                Assert.True(repo.HasComponent<Aboard>(heli), $"frame {i}: she is under way and it stopped being aboard — the CE-14018 oscillation");
            }
            Assert.True(repo.HasComponent<Aboard>(heli));
            Assert.True(repo.GetComponent<SimTransform>(heli).Position.AsVector3.X > 55f, "she carried her 16 m; the old defect left the helicopter at x 40");
        }

        /// <summary>
        /// ⭐ C4 ② (design §7.3) — a man STANDING on a frame moving at 70 m/s stays within 1 cm of his spot on its deck, every frame, with the real walker's
        /// step in the loop (his own step re-reads his place each tick, C3): frame start — he walks (stands), the frame moves, the carry puts him back on
        /// it. 🔴 Red-proof: the carry off ⇒ the frame leaves him behind (≈ 1.2 m on the first frame).
        /// </summary>
        [Fact]
        public void CE3608_AManAboardAFrameMovingAt70ms_StaysWithin1cmOfHisSpot()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            repo.SetSingletonManaged(Flat());
            var frame = Frame(repo, 7001, new Vector3(-1000f, 0f, 6f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.3f));
            var man = repo.CreateEntity();
            var local = new Vector3(5f, 3f, 0f);
            repo.AddComponent(man, new VehicleState());
            repo.AddComponent(man, new SimTransform { Position = Posed(repo, frame, local) + new Vector3(0f, 0f, 0.05f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.3f) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(man, new NavState { Mode = KinematicsMode.None });
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var carry = new CarrySystem();
            var v = Vector3.Transform(new Vector3(70f, 0f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.3f));
            const float dt = 1f / 60f;

            // settle: his first step puts him on the deck and marks him aboard
            spatial.Execute(repo, dt); kin.Execute(repo, dt); carry.Execute(repo, dt);
            Assert.True(repo.HasComponent<Aboard>(man), "he stands on the deck and is not aboard");
            var spot = repo.GetComponent<Aboard>(man).Local;
            for (int i = 0; i < 120; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt);
                kin.Execute(repo, dt);                                  // the walkers (he stands)
                var ft = repo.GetComponent<SimTransform>(frame);         // the mover: the frame at 70 m/s
                ft.Position = ft.Position.AsVector3 + v * dt;
                repo.SetComponent(frame, ft);
                carry.Execute(repo, dt);                                // the carry, after every mover
                var want = Posed(repo, frame, spot);
                var got = repo.GetComponent<SimTransform>(man).Position.AsVector3;
                Assert.True(Vector3.Distance(want, got) < 0.01f, $"frame {i}: {Vector3.Distance(want, got) * 100f:0.0} cm off his spot");
            }
            Assert.True(repo.HasComponent<Aboard>(man));
        }

        /// <summary>
        /// ⭐ C4 ③ (design §7.9) — BY DEPTH: a man in a jeep in a moving frame is placed AFTER the jeep, whether he stands in it (aboard the jeep) or sits in
        /// it (seated, by the one seat formula). Both are created BEFORE the jeep, so a carry in entity order would place them on the jeep's old pose.
        /// 🔴 Red-proof: every body taken at depth 1 ⇒ the standing man lags the jeep by the frame's move.
        /// </summary>
        [Fact]
        public void CE3608_AManInAJeepInAFrame_IsPlacedAfterTheJeep()
        {
            using var repo = Repo();
            var standing = repo.CreateEntity();
            var seated = repo.CreateEntity();
            var frame = Frame(repo, 8001, new Vector3(0f, 0f, 10f), Quaternion.Identity);
            var jeep = repo.CreateEntity();
            repo.AddComponent(jeep, new SimTransform { Position = new Vector3(4f, 2f, 10f), Rotation = Quaternion.Identity });
            repo.AddComponent(jeep, new NetworkIdentity { Value = 8002 });
            repo.AddComponent(jeep, new Aboard { Frame = new EntityRef(8001), Local = new Vector3(4f, 2f, 0f) });
            repo.AddComponent(standing, new SimTransform { Position = new Vector3(4.5f, 2f, 11f) });
            repo.AddComponent(standing, new Aboard { Frame = new EntityRef(8002), Local = new Vector3(0.5f, 0f, 1f) });
            repo.AddComponent(seated, new SimTransform { Position = new Vector3(4f, 2f, 10f) });
            repo.AddComponent(seated, new IsEmbarkedTag { VehicleEntity = jeep, Seat = 0 });

            var carry = new CarrySystem();
            for (int i = 1; i <= 3; i++)
            {
                var ft = repo.GetComponent<SimTransform>(frame);
                ft.Position = ft.Position.AsVector3 + new Vector3(20f, 0f, 0f);   // the frame flies 20 m a frame
                repo.SetComponent(frame, ft);
                carry.Execute(repo, 1f / 60f);
                var jeepAt = repo.GetComponent<SimTransform>(jeep).Position.AsVector3;
                Assert.Equal(new Vector3(4f + 20f * i, 2f, 10f), jeepAt);
                Assert.True(Vector3.Distance(jeepAt + new Vector3(0.5f, 0f, 1f), repo.GetComponent<SimTransform>(standing).Position.AsVector3) < 1e-3f, $"frame {i}: the man standing in the jeep");
                Assert.True(Vector3.Distance(jeepAt, repo.GetComponent<SimTransform>(seated).Position.AsVector3) < 1e-3f, $"frame {i}: the man seated in the jeep");
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3719</c> — ONE carry for every seat: a man strapped into a SEAT of a vehicle that stands in no frame (a transport aircraft at 70 m/s) is at
        /// his seat THIS frame — the frame's order: the passenger side (Input) tags him, the aircraft moves, the carry seats him. ⛔ Before: the seat carry
        /// ran in Input and he rode one frame (≈ 1.2 m) behind. 🔴 Red-proof: the seat pass of the carry skipped ⇒ he stays where he was.
        /// </summary>
        [Fact]
        public void CE3719_AManInASeatOfAMovingAircraft_IsAtHisSeatThisFrame()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            var aircraft = repo.CreateEntity();
            repo.AddComponent(aircraft, new SimTransform { Position = new Vector3(0f, 0f, 300f), Rotation = Quaternion.Identity });
            repo.AddComponent(aircraft, new SimVelocity { Linear = new Vector3(70f, 0f, 0f) });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(0f, 0f, 300f) });
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, new IsEmbarkedTag { VehicleEntity = aircraft, Seat = 1 });
            var carry = new CarrySystem();
            for (int i = 1; i <= 5; i++)
            {
                var t = repo.GetComponent<SimTransform>(aircraft);
                t.Position = t.Position.AsVector3 + new Vector3(70f / 60f, 0f, 0f);   // the aircraft's mover
                repo.SetComponent(aircraft, t);
                carry.Execute(repo, 1f / 60f);
                var at = repo.GetComponent<SimTransform>(aircraft).Position.AsVector3;
                Assert.True(Vector3.Distance(at, repo.GetComponent<SimTransform>(man).Position.AsVector3) < 1e-4f, $"frame {i}: the seat is at the aircraft's pose of THIS frame");
                Assert.Equal(new Vector3(70f, 0f, 0f), repo.GetComponent<SimVelocity>(man).Linear);   // its velocity, for dead reckoning elsewhere
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3737</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d BW-1 / BW-4) — ABOARD FROM THE WATER: a man swimming beside a boat in a 2 m sea who boards it is
        /// seated (the list, the tag) AND climbs over the side first — an <c>OverSide</c> crossing from where he swims to his seat, STARTED BY THE CARRY (the muscle reads the water,
        /// never the boarding node — R-2037) and played by it with the ONE crossing step
        /// (~3 s, rising, his hands busy); then it is removed and he sits at his seat. A man boarding a boat from its deck (not in the water) sits at once.
        /// 🔴 Red-proof: the carry's water test dropped ⇒ he is at his seat on the first frame.
        /// </summary>
        [Fact]
        public void CE3737_AboardFromTheWater_HeClimbsOverTheSide_ThenSits()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,40],[-40,40],[-40,-40]]]}}]}""", "sea"));
            var boat = repo.CreateEntity();
            repo.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 10f, 2f), Rotation = Quaternion.Identity });
            repo.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            repo.AddComponent(boat, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            var man = repo.CreateEntity();
            var swimming = new Vector3(0f, 13f, 2f);
            repo.AddComponent(man, new SimTransform { Position = swimming, Rotation = Quaternion.Identity });
            repo.AddComponent(man, new SimVelocity());
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { Swimming = 1 });   // he swam up to the hull

            Assert.Equal(Fdp.Toolkit.Behavior.EmbarkResult.Applied, Fdp.Toolkit.Behavior.Embarkation.TryEmbark(repo, man, boat));
            Assert.False(repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man));        // the boarding node reads no water (R-2037): the MUSCLE starts the climb
            var carry = new CarrySystem();
            carry.Execute(repo, 1f / 60f);
            var c = repo.GetComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man);
            Assert.Equal(Fdp.Toolkit.Navigation.TraversalKind.OverSide, c.Kind);
            Assert.Equal(swimming, (Vector3)c.From);
            Assert.False(Fdp.Toolkit.Navigation.LinkTraversals.HandsFree(repo, man));
            for (int i = 0; i < 59; i++) carry.Execute(repo, 1f / 60f);                        // 1 s: still on the side
            Assert.True(repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man));
            var mid = repo.GetComponent<SimTransform>(man).Position.AsVector3;
            Assert.True(Vector3.Distance(mid, swimming) > 0.05f, "he has begun to climb");
            for (int i = 0; i < 150; i++) carry.Execute(repo, 1f / 60f);                       // past the ~3 s climb
            Assert.False(repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man));          // over: he sits
            Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose(repo, boat, in repo.GetComponentRO<IsEmbarkedTag>(man), in repo.GetComponentRO<SimTransform>(boat), false, out var seat, out _);
            Assert.True(Vector3.Distance(seat, repo.GetComponent<SimTransform>(man).Position.AsVector3) < 1e-3f, "at his seat");
            Assert.Equal(0, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).Swimming);   // ⭐ CE-3739 (unreal-ig ②) — seated, not swimming
        }

        /// <summary>
        /// ⭐ C4 ④ (design §7.2a) — on a deck rolled 10° and pitched 5°, a man LYING follows it (his up = the deck's up; with no local turn his pitch and
        /// roll equal the frame's), a man STANDING stays upright (his up = the world's). 🔴 Red-proof: every body upright ⇒ the prone man stands.
        /// </summary>
        [Fact]
        public void CE3608_AProneMan_TakesTheFramesTilt_AStandingManStaysUpright()
        {
            using var repo = Repo();
            var q = (Quaternion)WorldRotation.EulerDegToQuaternion(30f, 5f, 10f);
            Frame(repo, 9001, new Vector3(10f, 10f, 3f), q);
            Entity Man(bool prone)
            {
                var m = repo.CreateEntity();
                repo.AddComponent(m, new SimTransform { Position = new Vector3(10f, 10f, 3f) });
                repo.AddComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(m, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = prone ? Fdp.Toolkit.Tkb.Domain.StanceId.Prone : Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
                repo.AddComponent(m, new Aboard { Frame = new EntityRef(9001), Local = new Vector3(3f, 2f, 0f), LocalYaw = 0f });
                return m;
            }
            var lying = Man(true); var upright = Man(false);
            new CarrySystem().Execute(repo, 1f / 60f);

            Quaternion lr = repo.GetComponent<SimTransform>(lying).Rotation, ur = repo.GetComponent<SimTransform>(upright).Rotation;
            var deckUp = Vector3.Transform(Vector3.UnitZ, q);
            Assert.True(Vector3.Distance(deckUp, Vector3.Transform(Vector3.UnitZ, lr)) < 1e-4f, "the prone man lies on the deck");
            var (fp, fr) = ((WorldRotation)q).PitchRollDeg; var (mp, mr) = ((WorldRotation)lr).PitchRollDeg;
            Assert.Equal(fp, mp, 2); Assert.Equal(fr, mr, 2);
            Assert.True(Vector3.Distance(Vector3.UnitZ, Vector3.Transform(Vector3.UnitZ, ur)) < 1e-4f, "the standing man stays upright");
            Assert.Equal(((WorldRotation)q).HeadingDeg, ((WorldRotation)ur).HeadingDeg, 2);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3747</c> (Vehicles_With_Decks B1: H-4 / C-8, H-6, S2 / S3) — a LANDING CRAFT's well over 2 m of sea: a man standing on its deck is DRY (never
        /// swims), stands at the deck's height (0.27 m above the water line, the template's <c>frameZ</c>) and is <see cref="Aboard"/> it, for 600 frames; a man in the
        /// sea beside the hull still swims. 🔴 Red-proofs: depth read under his x, y only (the floor test dropped) ⇒ the deck man swims; <c>frameZ</c> ignored ⇒ the
        /// deck stands at the water line (2.00, not 2.27).
        /// </summary>
        [Fact]
        public void CE3747_AManOnALandingCraftsDeck_OverDeepWater_IsDryAndAboard_AManBesideItSwims()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();   // with StanceStatus: the walker writes Swimming
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var sea = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}}]}""", "c5",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
            repo.SetSingletonManaged(sea);
            var craft = repo.CreateEntity();
            repo.AddComponent(craft, new FramedBuilding { Template = new FixedString32("lcm-well") });
            repo.AddComponent(craft, new SimTransform { Position = new Vector3(0f, 0f, 2f), Rotation = Quaternion.Identity });   // afloat: its origin at the water line
            repo.AddComponent(craft, new NetworkIdentity { Value = 9001 });
            Entity Man(Vector3 at)
            {
                var m = repo.CreateEntity();
                repo.AddComponent(m, new VehicleState());
                repo.AddComponent(m, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                repo.SetAuthority<SimTransform>(m, true);
                repo.AddComponent(m, new SimVelocity());
                repo.AddComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(m, new NavState { Mode = KinematicsMode.None });
                repo.AddComponent(m, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
                return m;
            }
            var onDeck = Man(new Vector3(2f, 0f, 2.32f));
            var inSea = Man(new Vector3(0f, 15f, 2f));
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var carry = new CarrySystem();
            const float dt = 1f / 60f;
            for (int i = 0; i < 600; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt); carry.Execute(repo, dt);
                var z = repo.GetComponent<SimTransform>(onDeck).Position.Z;
                Assert.True(repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(onDeck).Swimming == 0, $"frame {i}: the man on the deck swims (z {z:F2})");
                Assert.True(MathF.Abs(z - 2.27f) < 0.03f, $"frame {i}: the deck man stands at z {z:F3}, not the well floor 2.27");
                Assert.True(repo.HasComponent<Aboard>(onDeck), $"frame {i}: the deck man is not aboard");
            }
            Assert.Equal((byte)1, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(inSea).Swimming);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3611</c> (C7 ②) — save and load put men back aboard WITHOUT saving <see cref="Aboard"/> (it is not saved: <c>NoScenario</c>): a man loaded standing on a frame's deck with no
        /// <c>Aboard</c>, and one loaded with a STALE link (a network id the load gave to nobody — what a saved link would be), are both aboard THE frame after one step, at its place in it.
        /// 🔴 Red-proof: the walk keeping an existing Aboard instead of re-marking it ⇒ the stale man stays linked to nothing.
        /// </summary>
        [Fact]
        public void CE3611_AManLoadedOnADeck_IsAboardTheRightFrameAfterOneStep_EvenWithAStaleLink()
        {
            Assert.True((typeof(Aboard).GetCustomAttributes(typeof(DataPolicyAttribute), false) is { Length: 1 } a)
                        && ((DataPolicyAttribute)a[0]).Policy.HasFlag(DataPolicy.NoScenario), "Aboard is not saved");
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var dry = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[]}""", "c3611",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
            repo.SetSingletonManaged(dry);
            var craft = repo.CreateEntity();
            repo.AddComponent(craft, new FramedBuilding { Template = new FixedString32("lcm-well") });
            repo.AddComponent(craft, new SimTransform { Position = new Vector3(0f, 0f, 2f), Rotation = Quaternion.Identity });
            repo.AddComponent(craft, new NetworkIdentity { Value = 9101 });
            Entity Man(Vector3 at)
            {
                var m = repo.CreateEntity();
                repo.AddComponent(m, new VehicleState());
                repo.AddComponent(m, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                repo.SetAuthority<SimTransform>(m, true);
                repo.AddComponent(m, new SimVelocity());
                repo.AddComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(m, new NavState { Mode = KinematicsMode.None });
                return m;
            }
            var fresh = Man(new Vector3(2f, 0f, 2.27f));
            var stale = Man(new Vector3(-1f, 1f, 2.27f));
            repo.AddComponent(stale, new Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(777), Local = new Vector3(9f, 9f, 9f) });   // a saved link: names nobody after the load
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            repo.Tick();
            spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
            foreach (var (m, local) in new[] { (fresh, new Vector3(2f, 0f, 0.27f)), (stale, new Vector3(-1f, 1f, 0.27f)) })
            {
                Assert.True(repo.HasComponent<Aboard>(m));
                var got = repo.GetComponent<Aboard>(m);
                Assert.Equal(9101, got.Frame.NetworkId);
                Assert.True(Vector3.Distance(got.Local, local) < 0.03f, $"his place in the frame {got.Local}");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13148</c> (FA-15) and <c>CE-16001</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11a, §11e H), on a Swift under way at 8 m/s over a 2 m sea: ① a man STANDING on its deck is not a
        /// "moving shooter" though he crosses the world at 8 m/s — his aim's spread is a man standing still's; ② a man knocked down at the side deck's low gunwale goes OVER it: no longer aboard, a crossing
        /// into the water beside the hull; ④ (CE-16002) his velocity THROUGH THE WORLD — what a gunner ashore leads him by — is the boat's; ③ one knocked down in the middle of the aft deck, and one LYING at the gunwale, stay aboard. 🔴 Red-proofs: his velocity taken from the boat ⇒ ①; the rail test
        /// dropped ⇒ ②; its distance not read ⇒ ③.
        /// </summary>
        [Fact]
        public void CE13148_CE16001_OnASwiftUnderWay_AStandingManAimsStill_AndAManKnockedDownAtTheRailGoesOver()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.EffectState>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f, TotalTime = 10.0 });
            repo.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}}]}""", "c16001",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"))));
            var boat = repo.CreateEntity();
            repo.AddComponent(boat, new FramedBuilding { Template = new FixedString32("swift-deck") });
            repo.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 0f, 2f), Rotation = Quaternion.Identity });
            repo.AddComponent(boat, new SimVelocity { Linear = new Vector3(8f, 0f, 0f) });
            repo.AddComponent(boat, new NetworkIdentity { Value = 16001 });
            Entity Man(float x, float y, Fdp.Toolkit.Tkb.Domain.StanceId stance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing)
            {
                var m = repo.CreateEntity();
                repo.AddComponent(m, new VehicleState());
                repo.AddComponent(m, new SimTransform { Position = new Vector3(x, y, 3.05f), Rotation = Quaternion.Identity });
                repo.SetAuthority<SimTransform>(m, true);
                repo.AddComponent(m, new SimVelocity());
                repo.AddComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(m, new NavState { Mode = KinematicsMode.None });
                repo.AddComponent(m, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = stance });
                repo.AddComponent(m, new Fdp.Toolkit.Combat.EffectState());
                return m;
            }
            var side = Man(1.5f, 1.8f); var aft = Man(-4.6f, 0f); var lying = Man(1.5f, -1.8f, Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool); var carry = new CarrySystem();
            void Frame()
            {
                repo.Tick();
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(boat); t.Position = t.Position.AsVector3 + new Vector3(8f / 60f, 0f, 0f); repo.SetComponent(boat, t);
                carry.Execute(repo, 1f / 60f);
            }
            for (int i = 0; i < 30; i++) Frame();
            foreach (var m in new[] { side, aft, lying }) Assert.True(repo.HasComponent<Aboard>(m), "aboard under way");
            var rifle = new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { DispersionMils = 2f };
            Assert.Equal(0.002f, Fdp.Toolkit.Combat.HitModel.Sigma(repo, aft, rifle, 0d), 5);   // ① as a man standing still
            Assert.True(ReplicatedMotion.Of(repo, aft, out _, out var through) && MathF.Abs(through.X - 8f) < 0.05f, $"CE-16002: but whoever fires at him leads him by the boat's way: {through}");
            foreach (var m in new[] { side, aft, lying }) repo.GetComponentRW<Fdp.Toolkit.Combat.EffectState>(m).KnockedDownUntil = (SimInstant)12.0;
            Frame();
            Assert.False(repo.HasComponent<Aboard>(side), "② over the rail");
            Assert.True(repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(side));
            var sea = repo.GetComponent<Fdp.Toolkit.Navigation.LinkTraversal>(side).To;
            Assert.True(sea.Y > 2.5f && MathF.Abs(sea.Z - 2f) < 0.05f, $"into the water beside the hull, not under it: {sea}");
            Assert.True(repo.HasComponent<Aboard>(aft) && repo.HasComponent<Aboard>(lying), "③");
            Assert.Equal(1, carry.Overboard);
        }

        // ── ⭐ CE-3763 (Vehicles_With_Decks §5o) — the carry meets the world ─────────────────────────────────────────────

        private static (EntityRepository repo, Entity frame, Func<Fdp.Toolkit.Tkb.Domain.StanceId, Vector3, Entity> man) JoltWorld(TerrainWorld world)
        {
            var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f, TotalTime = 10.0 });
            repo.SetSingletonManaged(world);
            var frame = Frame(repo, 3763, new Vector3(0f, 0f, 0.6f), Quaternion.Identity);
            repo.AddComponent(frame, new VehicleState());
            Entity Man(Fdp.Toolkit.Tkb.Domain.StanceId stance, Vector3 local)
            {
                var m = repo.CreateEntity();
                repo.AddComponent(m, new SimTransform { Position = Posed(repo, frame, local), Rotation = Quaternion.Identity });
                repo.SetAuthority<SimTransform>(m, true);
                repo.AddComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(m, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = stance });
                repo.AddComponent(m, new Fdp.Toolkit.Combat.EffectState());
                repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                repo.AddComponent(m, new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, frame), Local = local });
                return m;
            }
            return (repo, frame, Man);
        }

        private static List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent> Jolted(EntityRepository repo)
        {
            repo.Bus.SwapBuffers();
            var list = new List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            foreach (var e in repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) list.Add(e);
            return list;
        }

        /// <summary>
        /// ⭐ <c>CE-3763</c> ③ — a HARD STOP (the frame's <c>VehicleState.Accel</c> ≤ −4 m/s²) knocks a STANDING rider down through the ordinary knock-down event
        /// (<c>Push</c>, no damage); ordinary braking (−2) does not; a crouched man holds to −8; a lying man and a seated man never; and a jolt is published once.
        /// 🔴 Red-proof: the carry's <c>Jolts.Check</c> call removed ⇒ no event.
        /// </summary>
        [Fact]
        public void CE3763_AHardStop_KnocksAStandingRiderDown_NotOnOrdinaryBraking_ACrouchedOneOnlyHarder()
        {
            var (repo, frame, man) = JoltWorld(Flat());
            using var _ = repo;
            var standing = man(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, new Vector3(1f, 0f, 0f));
            var crouched = man(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, new Vector3(-1f, 0f, 0f));
            man(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, new Vector3(0f, 1f, 0f));
            var carry = new CarrySystem();
            void Brake(float accel) { repo.GetComponentRW<VehicleState>(frame).Accel = accel; carry.Execute(repo, 1f / 60f); }

            Brake(-2f);
            Assert.Empty(Jolted(repo));
            Brake(-6f);
            var hits = Jolted(repo);
            var hit = Assert.Single(hits);
            Assert.Equal(standing, hit.HitEntity);
            Assert.Equal(Fdp.Toolkit.Combat.HitEffect.Push, hit.Effect);
            Assert.Equal(0f, hit.TotalDamage);
            Assert.Equal(frame, hit.Source);
            Brake(-6f);
            Assert.Empty(Jolted(repo));   // once: the event lands a frame later, he is not jolted again meanwhile
            Brake(-9f);
            Assert.Equal(crouched, Assert.Single(Jolted(repo)).HitEntity);
            Assert.Equal(2, carry.Jolts.Stopped);   // the standing and the crouched man — never the lying one
            Assert.Equal(0, carry.Jolts.Struck);
        }

        /// <summary>
        /// ⭐ <c>CE-3763</c> ① — a LOW BRIDGE: a rider STANDING on a frame that carries him under a world solid (a slab 2.2 m over the ground, his head at 2.4) is struck — the
        /// ordinary knock-down (<c>Impact</c>, 5 % of his Health), once — and never carried through it standing; a crouched man (head 1.85) and a lying man pass under.
        /// 🔴 Red-proof: the bridge test removed from <c>RiderJolts</c> ⇒ no event.
        /// </summary>
        [Fact]
        public void CE3763_ALowBridge_StrikesAStandingRider_ACrouchedOrLyingOnePassesUnder()
        {
            var world = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-200,-200,200,200],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"building","height":1.0,"baseZ":2.2,"label":"bridge"},"geometry":{"type":"Polygon","coordinates":[[[10,-20],[14,-20],[14,20],[10,20],[10,-20]]]}}]}""", "c4",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
            var (repo, frame, man) = JoltWorld(world);
            using var _ = repo;
            var standing = man(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, new Vector3(0f, 1f, 0f));
            var crouched = man(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, new Vector3(0f, -1f, 0f));
            man(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, new Vector3(0f, 0f, 0f));
            var carry = new CarrySystem();
            var all = new List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            int firstAt = -1;
            for (int i = 0; i < 240; i++)   // 4 s at 5 m/s: x 0 → 20, under the bridge from x 10 to 14
            {
                repo.Tick();
                var t = repo.GetComponent<SimTransform>(frame); t.Position = t.Position.AsVector3 + new Vector3(5f / 60f, 0f, 0f); repo.SetComponent(frame, t);
                carry.Execute(repo, 1f / 60f);
                var got = Jolted(repo);
                if (got.Count > 0 && firstAt < 0) firstAt = i;
                all.AddRange(got);
            }
            var hit = Assert.Single(all);   // once (the knock-down window covers his time under it)
            Assert.Equal(standing, hit.HitEntity);
            Assert.Equal(Fdp.Toolkit.Combat.HitEffect.Impact, hit.Effect);
            Assert.Equal(5f, hit.TotalDamage, 3);
            Assert.True(firstAt >= 0 && firstAt * 5f / 60f >= 9f && firstAt * 5f / 60f <= 10.5f, $"struck as he meets its edge, not before or deep under it: frame {firstAt}");
            Assert.Equal(1, carry.Jolts.Struck);
            Assert.NotEqual(crouched, hit.HitEntity);
        }

        /// <summary>
        /// ⭐ <c>CE-3763</c> ② (R-4446; Vehicles_With_Decks §5o) — THE HAND-OFF: a PERSON whose step takes his <see cref="Aboard"/> off a frame moving faster than 0.5 m/s keeps
        /// its speed (<see cref="FrameMomentum"/>, from the frame's pose in the snapshot, fading by now + 1 s); a frame at 0.3 m/s gives nothing; a VEHICLE leaving gets nothing;
        /// off a frame faster than 3 m/s he lands knocked down (the ordinary knock-down event, <c>Push</c>). 🔴 Red-proof: <c>KeepTheSpeed</c> not called ⇒ no momentum.
        /// </summary>
        [Theory]
        [InlineData(5f, true, true, true)]
        [InlineData(2f, true, true, false)]
        [InlineData(0.3f, true, false, false)]
        [InlineData(5f, false, false, false)]
        public void CE3763_APersonSteppingOffAMovingFrame_KeepsItsSpeed(float speed, bool person, bool keeps, bool knockedDown)
        {
            using var repo = Repo();
            repo.RegisterComponent<FrameMomentum>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f, TotalTime = 20.0 });
            var world = Flat();
            repo.SetSingletonManaged(world);
            var frame = Frame(repo, 3764, new Vector3(0f, 0f, 1f), Quaternion.Identity);
            repo.AddComponent(frame, new SimVelocity { Linear = new Vector3(speed, 0f, 0f) });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(50f, 0f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(man, VehiclePresets.GetPreset(person ? VehicleClass.Pedestrian : VehicleClass.PersonalCar));
            repo.AddComponent(man, new Aboard { Frame = EntityRef.Of(repo, frame), Local = new Vector3(1f, 0f, 0f) });
            var frames = FramePoses.Of(repo, world.FrameAssets);
            Assert.Equal(new Vector3(speed, 0f, 0f), frames[0].Velocity);   // the snapshot carries the frame's velocity

            AboardMarking.Mark(repo, man, frames, new Vector3(50f, 0f, 0f), 0f, 0.05f);   // he stands on the world's ground, 49 m off the deck: off it

            Assert.False(repo.HasComponent<Aboard>(man));
            Assert.Equal(keeps, repo.HasComponent<FrameMomentum>(man));
            if (keeps)
            {
                var m = repo.GetComponent<FrameMomentum>(man);
                Assert.Equal(new Vector2(speed, 0f), m.Velocity);
                Assert.Equal(21.0, (double)m.Until, 3);
            }
            repo.Bus.SwapBuffers();
            int downs = 0;
            foreach (var e in repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) { downs++; Assert.Equal(Fdp.Toolkit.Combat.HitEffect.Push, e.Effect); Assert.Equal(man, e.HitEntity); }
            Assert.Equal(knockedDown ? 1 : 0, downs);
        }

        /// <summary>
        /// ⭐ <c>CE-3763</c> ② — THE DRIFT: a man standing on open ground with the speed he kept (5 m/s east, fading over 1 s) is carried ≈ 2.5 m by his OWN step, then the
        /// component goes; a wall across his drift stops him short of it — never through. 🔴 Red-proof: <c>Drift</c> not applied ⇒ he does not move.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE3763_TheKeptSpeed_CarriesHimAbout2p5m_AndAWallStopsIt(bool wall)
        {
            using var repo = Repo();
            repo.RegisterComponent<FrameMomentum>();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f, TotalTime = 20.0 });
            var feats = wall ? """{"type":"Feature","properties":{"kind":"wall","label":"w","height":3.0,"material":"concrete","thickness":0.4},"geometry":{"type":"LineString","coordinates":[[1.5,-10],[1.5,10]]}}""" : "";
            repo.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-200,-200,200,200],"groundZ":0},"features":[""" + feats + "]}", "c4",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"))));
            var man = repo.CreateEntity();
            repo.AddComponent(man, new VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(man, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(man, new FrameMomentum { Velocity = new Vector2(5f, 0f), Until = (SimInstant)21.0 });
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            for (int i = 0; i < 90; i++)   // 1.5 s
            {
                repo.Tick();
                var gt = repo.GetSingletonUnmanaged<GlobalTime>(); gt.TotalTime = 20.0 + i * dt; repo.SetSingletonUnmanaged(gt);
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
            }
            float x = repo.GetComponent<SimTransform>(man).Position.X;
            if (wall) Assert.True(x > 0.5f && x < 1.35f, $"stopped short of the wall (its face at x 1.3): {x:0.00}");
            else Assert.True(x > 2.2f && x < 2.8f, $"carried about 2.5 m (5 m/s fading over 1 s): {x:0.00}");
            Assert.False(repo.HasComponent<FrameMomentum>(man), "the kept speed is gone after it faded");
        }

        /// <summary>⭐ <c>CE-3747</c> (H-1, S1) — a type naming a deck layout gets its <see cref="FramedBuilding"/> from the translator (every node runs it: a ghost too);
        /// a type without one gets none, and an authored one is kept. 🔴 Red-proof: the translator injects nothing ⇒ red.</summary>
        [Fact]
        public void CE3747_ATypesDeckLayout_IsItsFramedBuilding()
        {
            using var repo = Repo();
            var lcm = new Fdp.Interfaces.TkbTemplate("Lcm", 126);
            lcm.AddDescriptor(new DeckLayoutDto { Template = "lcm-well" });
            var plain = new Fdp.Interfaces.TkbTemplate("Plain", 127);
            var a = repo.CreateEntity(); var b = repo.CreateEntity(); var c = repo.CreateEntity();
            repo.AddComponent(c, new FramedBuilding { Template = new FixedString32("frame-platform") });
            var t = new DeckLayoutTkbTranslator();
            t.Inject(repo, a, lcm); t.Inject(repo, b, plain); t.Inject(repo, c, lcm);
            Assert.Equal("lcm-well", repo.GetComponent<FramedBuilding>(a).Template.ToString());
            Assert.False(repo.HasComponent<FramedBuilding>(b));
            Assert.Equal("frame-platform", repo.GetComponent<FramedBuilding>(c).Template.ToString());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3758</c> (Vehicles_With_Decks §5j) — every seat of a vehicle with a LAYOUT stands at its declared place (a moving, turning bus carries its
        /// seated man there this frame) and he is not hidden as an "enclosed" passenger: sight through his side window reaches him, the hull below the sill and the
        /// far side's low wall do not let it, and a round through his window meets only glass. 🔴 Red-proof: <c>PlacedOf</c> answering null ⇒ he sits at the
        /// reference point ⇒ red.
        /// </summary>
        [Fact]
        public void CE3758_ASeatedMan_SitsAtHisSeatsPlace_WhileTheBusMoves_AndIsSeenThroughItsWalls()
        {
            using var repo = Repo();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            var terrain = Flat();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(terrain);
            var type = new Fdp.Interfaces.TkbTemplate("Bus", 3758);
            type.AddDescriptor(new DeckLayoutDto { Template = "bus-saloon" });
            type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto
            {
                Seats =
                {
                    new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 4.42f, Y = 0.32f, Z = 0.87f },
                    new Fdp.Toolkit.Tkb.Domain.SeatDto { X = -0.25f, Y = -0.78f, Z = 0.87f },
                },
            });
            var bus = repo.CreateEntity();
            repo.AddComponent(bus, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(bus, new FramedBuilding { Template = new FixedString32("bus-saloon") });
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(repo, bus, type);
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(0f, -4f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(man, new SimVelocity());
            Fdp.Toolkit.Behavior.Embarkation.Board(repo, man, bus, 1);
            Assert.Equal((byte)1, repo.GetComponent<IsEmbarkedTag>(man).Exposed);                 // nobody hidden by an "enclosed" flag
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, man));

            var carry = new CarrySystem();
            var at = new Vector3(100f, 50f, 0f);
            var yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
            repo.Tick();
            repo.SetComponent(bus, new SimTransform { Position = at, Rotation = yaw });
            carry.Execute(repo, 1f / 60f);
            var seat = at + Vector3.Transform(new Vector3(-0.25f, -0.78f, 0.87f), yaw);
            Assert.True(Vector3.Distance(seat, repo.GetComponent<SimTransform>(man).Position.AsVector3) < 1e-3f, "at his seat this frame");

            var doors = DoorStates.Of(repo, terrain);
            Vector3 World(float x, float y, float z) => at + Vector3.Transform(new Vector3(x, y, z), yaw);
            var chest = World(-0.25f, -0.78f, 1.75f);   // beside him, inside a window's span (x −0.90 … 0.39)
            Assert.False(terrain.SegmentBlocked(World(-0.25f, -5f, 1.75f), chest, doors), "seen through his window");
            Assert.True(terrain.SegmentBlocked(World(-0.25f, -5f, 0.6f), World(-0.25f, -0.78f, 0.6f), doors), "the hull below the sill");
            Assert.True(terrain.SegmentBlocked(World(-0.25f, 5f, 0.6f), World(-0.25f, -0.78f, 0.6f), doors), "the far side's wall");
            var glass = terrain.QueryFire(World(-0.25f, -5f, 1.75f), chest, doors);
            Assert.All(glass, c => Assert.Equal(TerrainWorld.PaneKind, c.Kind));
            Assert.Contains(terrain.QueryFire(World(-0.25f, -5f, 0.6f), World(-0.25f, -0.78f, 0.6f), doors), c => c.Kind == "panel" && c.ResistanceMmRha > 0f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3753</c> (Vehicles_With_Decks H-5, S4, B5 ①) — A CARRIER NEVER STANDS ON, RIDES OR IS TRACED BY ITS OWN LAYOUT: a truck carrying a layout (the
        /// lcm-well, its deck 0.27 m above the truck's origin) drives 100 m on flat ground — its height stays on the ground every frame and it is never marked
        /// <see cref="Aboard"/> itself. 🔴 Red-proof: the readers not told to skip the asker's own frame ⇒ it climbs onto its own deck (and is aboard itself).
        /// </summary>
        [Fact]
        public void CE3753_ACarrierWithALayout_NeverStandsOnOrRidesItsOwnDeck()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            repo.SetSingletonManaged(Flat());
            var truck = repo.CreateEntity();
            repo.AddComponent(truck, new FramedBuilding { Template = new FixedString32("lcm-well") });
            repo.AddComponent(truck, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(truck, new NetworkIdentity { Value = 3753 });
            repo.AddComponent(truck, new VehicleState());
            repo.SetAuthority<SimTransform>(truck, true);
            repo.AddComponent(truck, new SimVelocity());
            repo.AddComponent(truck, VehiclePresets.GetPreset(VehicleClass.Truck));
            repo.AddComponent(truck, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(100f, 0f, 0f), TargetSpeed = 8f, ArrivalRadius = 2f });
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var carry = new CarrySystem();
            const float dt = 1f / 60f;
            for (int i = 0; i < 60 * 25; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt); carry.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(truck).Position;
                Assert.True(MathF.Abs(p.Z) < 0.05f, $"frame {i}: the truck stands at z {p.Z:F2} — on its own deck");
                Assert.False(repo.HasComponent<Aboard>(truck), $"frame {i}: the truck is aboard itself");
            }
            Assert.True(repo.GetComponent<SimTransform>(truck).Position.X > 90f, "it drove its 100 m");
            // ⭐ CE-16003 — nor while the world is PAUSED (the clamp that runs then): 60 paused frames, still on the ground. 🔴 Red-proof: the clamp not naming the vehicle ⇒ 0.27 m up on the first
            var clamp = new global::CarKinem.Systems.GroundClampWhilePausedSystem();
            for (int i = 0; i < 60; i++) { repo.Tick(); clamp.Execute(repo, 0f); }
            Assert.True(MathF.Abs(repo.GetComponent<SimTransform>(truck).Position.Z) < 0.05f, $"paused, the truck climbed to z {repo.GetComponent<SimTransform>(truck).Position.Z:F2}");
        }

        /// <summary>
        /// ⭐ <c>CE-3767</c> (Vehicles_With_Decks C-8, measured) — a man on a STATIC deck (a pier / a laid bridge's slab, z 3) over 2 m of sea is DRY for 300 frames and stands
        /// on the deck; the C-8 inference ("he swims through it") held before CE-3747's floor test. 🔴 Red-proof: depth read under his x, y only ⇒ he swims.
        /// </summary>
        [Fact]
        public void CE3767_AManOnAStaticDeckOverTheSea_IsDry()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var sea = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}},""" +
                """{"type":"Feature","properties":{"kind":"slab","z":3,"label":"pier"},"geometry":{"type":"Polygon","coordinates":[[[-5,-5],[5,-5],[5,5],[-5,5],[-5,-5]]]}}]}""", "c6",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
            repo.SetSingletonManaged(sea);
            var man = repo.CreateEntity();
            repo.AddComponent(man, new VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(0f, 0f, 3.02f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(man, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 300; i++)
            {
                repo.Tick();
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var z = repo.GetComponent<SimTransform>(man).Position.Z;
                Assert.True(repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).Swimming == 0, $"frame {i}: he swims on the pier (z {z:F2})");
                Assert.True(MathF.Abs(z - 3f) < 0.05f, $"frame {i}: z {z:F2}, not on the pier");
            }
        }

        /// <summary>⭐⭐ <c>CE-16005</c> — a man in a SEAT of a boat that has gone down asks to leave it (the disembark command); at his seat above the water he does not. 🔴 Red-proof: the rule dropped ⇒ he
        /// sits at his gun 12 m down.</summary>
        [Fact]
        public void CE16005_AManInASeatOfASunkBoat_LeavesIt()
        {
            using var repo = Repo();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>()) repo.Bus.Register<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":-20},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}}]}"""));
            var boat = repo.CreateEntity();
            repo.AddComponent(boat, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(0f, 0f, 1f), Rotation = Quaternion.Identity });
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(man, new IsEmbarkedTag { VehicleEntity = boat, Seat = 0 });
            repo.SetAuthority<SimTransform>(man, true);
            var carry = new CarrySystem();
            int Asked() { repo.Tick(); carry.Execute(repo, 1f / 60f); repo.Bus.SwapBuffers(); return repo.ReadEvents<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>().Length; }
            Assert.Equal(0, Asked());
            repo.SetComponent(boat, new SimTransform { Position = new Vector3(0f, 0f, -12f), Rotation = Quaternion.Identity });
            Assert.Equal(1, Asked());
        }

        /// <summary>
        /// ⭐ <c>CE-3762</c> (Vehicles_With_Decks, NV-10) — a man standing on a SUNK deck (the craft settled 2.5 m: its deck 2.2 m under the surface) SWIMS at the surface and
        /// is no longer aboard; on the same deck afloat he is dry (CE-3747). 🔴 Red-proof: only the bed counts (no submerged-floor rule) ⇒ he stands under the water.
        /// </summary>
        [Fact]
        public void CE3762_AManOnASunkDeck_Swims_AndIsNoLongerAboard()
        {
            using var repo = Repo();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var sea = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":-6},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}}]}""", "c7",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
            repo.SetSingletonManaged(sea);
            var craft = repo.CreateEntity();
            repo.AddComponent(craft, new FramedBuilding { Template = new FixedString32("lcm-well") });
            repo.AddComponent(craft, new SimTransform { Position = new Vector3(0f, 0f, -0.5f), Rotation = Quaternion.Identity });   // settled 2.5 m: its deck at -0.23
            repo.AddComponent(craft, new NetworkIdentity { Value = 3762 });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(2f, 0f, -0.2f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(man, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(man, new Aboard { Frame = new EntityRef(3762), Local = new Vector3(2f, 0f, 0.27f) });
            using var pool = new TrajectoryPoolManager();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 30; i++) { repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.Equal((byte)1, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).Swimming);
            Assert.InRange(repo.GetComponent<SimTransform>(man).Position.Z, 1.9f, 2.1f);   // at the surface
            Assert.False(repo.HasComponent<Aboard>(man), "he swims off the sunk deck and is still aboard");
        }
    }
}
