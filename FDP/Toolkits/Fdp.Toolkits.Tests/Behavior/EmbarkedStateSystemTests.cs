using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3110</c> I-2b (R-224, Q-1) — the passenger side DERIVED from the vehicle's list on a node that did not decide the boarding:
    /// the list arrives (here: written directly, as the ingress does), <see cref="EmbarkedStateSystem"/> tags and strips; the list empties,
    /// it untags, gives the capabilities back and places the body beside the hull — but only where the passenger's POSITION is owned.
    /// 📄 docs/DESIGN_Entity_Interactions.md §7.1c.
    /// </summary>
    public sealed class EmbarkedStateSystemTests : IDisposable
    {
        private const int Here = 1, Elsewhere = 2;
        private readonly EntityRepository _world = new();
        private readonly EmbarkedStateSystem _system = new();

        public EmbarkedStateSystemTests()
        {
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<ActorCapabilityState>();
            _world.RegisterComponent<PassengerBuffer>();
            _world.RegisterComponent<IsEmbarkedTag>();
            _world.RegisterComponent<NetworkAuthority>();
            _world.RegisterManagedComponent<DescriptorOwnership>();
        }

        public void Dispose() => _world.Dispose();

        private Entity Vehicle(Vector3 at)
        {
            var v = _world.CreateEntity();
            _world.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });   // facing east (+X)
            _world.AddComponent(v, new PassengerBuffer());
            return v;
        }

        /// <summary>A soldier whose position is owned by <paramref name="positionOwner"/> (this node is <see cref="Here"/>).</summary>
        private Entity Soldier(Vector3 at, int positionOwner = Here)
        {
            var s = _world.CreateEntity();
            _world.AddComponent(s, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _world.AddComponent(s, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
            _world.AddComponent(s, new NetworkAuthority(primaryOwnerId: Elsewhere, localNodeId: Here));
            var ownership = new DescriptorOwnership();
            ownership = ownership.WithOwner(Embarkation.PositionKey, positionOwner);
            _world.SetManagedComponent(s, ownership);
            return s;
        }

        /// <summary>The list as the ingress writes it — no tag, no capabilities touched.</summary>
        private void ListArrives(Entity vehicle, params Entity[] passengers)
        {
            var b = new PassengerBuffer();
            foreach (var p in passengers) b.Passengers[b.Count++] = p;
            _world.SetComponent(vehicle, b);
        }

        private ActorCapabilities Caps(Entity e) => _world.GetComponent<ActorCapabilityState>(e).Capabilities;

        [Fact]
        public void CE3110_I2b_AListThatArrives_TagsAndStripsThePassenger()
        {
            var apc = Vehicle(new Vector3(100, 50, 0));
            var a = Soldier(new Vector3(90, 50, 0));
            var b = Soldier(new Vector3(91, 50, 0));

            ListArrives(apc, a, b);
            _system.Execute(_world, 0f);

            foreach (var s in new[] { a, b })
            {
                Assert.Equal(apc, _world.GetComponentRO<IsEmbarkedTag>(s).VehicleEntity);
                Assert.Equal(ActorCapabilities.None, Caps(s) & Embarkation.StrippedAboard);
            }
            Assert.Equal(2, _system.Boarded);

            _system.Execute(_world, 0f);   // nothing new: idempotent
            Assert.Equal(2, _system.Boarded);
        }

        [Fact]
        public void CE3110_I2b_AnEmptiedList_Untags_GivesCapsBack_AndPlacesBesideTheHull_OnlyWhereThePositionIsOwned()
        {
            var apc = Vehicle(new Vector3(100, 50, 0));
            var ours = Soldier(new Vector3(90, 50, 0), positionOwner: Here);
            var theirs = Soldier(new Vector3(91, 50, 0), positionOwner: Elsewhere);
            ListArrives(apc, ours, theirs);
            _system.Execute(_world, 0f);

            ListArrives(apc);
            _system.Execute(_world, 0f);

            foreach (var s in new[] { ours, theirs })
            {
                Assert.False(_world.HasComponent<IsEmbarkedTag>(s));
                Assert.Equal(Embarkation.StrippedAboard, Caps(s) & Embarkation.StrippedAboard);
            }
            // the column on the right (south of an east-facing hull): beside it, not where it boarded
            var placed = _world.GetComponentRO<SimTransform>(ours).Position;
            Assert.Equal<System.Numerics.Vector3>(Embarkation.DismountPoint(_world, apc, 0, 2), placed);
            Assert.True(placed.Y < 50f);
            // the other node owns that body's position — a write here would be overwritten next frame, so none is made
            Assert.Equal<System.Numerics.Vector3>(new Vector3(91, 50, 0), _world.GetComponentRO<SimTransform>(theirs).Position);
            Assert.Equal(2, _system.Left);
        }

        [Fact]
        public void CE3110_I2b_TheDecidingNode_IsANoOp_ItsTagAndListAgreeAlready()
        {
            var apc = Vehicle(new Vector3(100, 50, 0));
            var a = Soldier(new Vector3(90, 50, 0));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, a, apc));

            _system.Execute(_world, 0f);
            Assert.Equal(0, _system.Boarded);
            Assert.Equal(0, _system.Left);
            Assert.Equal(apc, _world.GetComponentRO<IsEmbarkedTag>(a).VehicleEntity);
        }

        [Fact]
        public void CE3110_I2b_AMoveToAnotherVehicle_RetagsWithoutLeaving()
        {
            var first = Vehicle(new Vector3(100, 50, 0));
            var second = Vehicle(new Vector3(200, 50, 0));
            var a = Soldier(new Vector3(90, 50, 0));
            ListArrives(first, a);
            _system.Execute(_world, 0f);

            ListArrives(first);
            ListArrives(second, a);
            _system.Execute(_world, 0f);

            Assert.Equal(second, _world.GetComponentRO<IsEmbarkedTag>(a).VehicleEntity);
            Assert.Equal(ActorCapabilities.None, Caps(a) & Embarkation.StrippedAboard);
            Assert.Equal(0, _system.Left);
        }

        [Fact]
        public void CE3110_I2b_ADeadPassenger_LeavesWithoutItsCapabilitiesBack()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var apc = Vehicle(new Vector3(100, 50, 0));
            var a = Soldier(new Vector3(90, 50, 0));
            _world.AddComponent(a, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            ListArrives(apc, a);
            _system.Execute(_world, 0f);

            ListArrives(apc);
            _system.Execute(_world, 0f);

            Assert.False(_world.HasComponent<IsEmbarkedTag>(a));
            Assert.Equal(ActorCapabilities.None, Caps(a) & Embarkation.StrippedAboard);
        }

        // ── I-2c (R-271) — carried, killed with the vehicle, exposure ──────────────────────────────────────────────

        private void RegisterCombat()
        {
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _world.RegisterComponent<OpenPassengerCabin>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c — a passenger is CARRIED: where this node owns its position it takes the vehicle's position,
        /// rotation and velocity every frame; where another node owns it, it is left for that node's replicated position.</summary>
        [Fact]
        public void CE3110_I2c_APassenger_IsCarried_WhereItsPositionIsOwned()
        {
            RegisterCombat();
            var apc = Vehicle(new Vector3(100, 50, 0));
            _world.AddComponent(apc, new SimVelocity { Linear = new Vector3(8, 0, 0) });
            var ours = Soldier(new Vector3(90, 50, 0), positionOwner: Here);
            _world.AddComponent(ours, new SimVelocity());
            var theirs = Soldier(new Vector3(91, 50, 0), positionOwner: Elsewhere);
            ListArrives(apc, ours, theirs);
            _system.Execute(_world, 0f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0f);   // ⭐ CE-3719 — the ONE carry places him (after the movers), not EmbarkedStateSystem

            var heading = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.5f);
            _world.SetComponent(apc, new SimTransform { Position = new Vector3(140, 60, 0), Rotation = heading });
            _system.Execute(_world, 0f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0f);   // ⭐ CE-3719 — the ONE carry places him (after the movers), not EmbarkedStateSystem

            Assert.Equal<System.Numerics.Vector3>(new Vector3(140, 60, 0), _world.GetComponentRO<SimTransform>(ours).Position);
            Assert.Equal<System.Numerics.Quaternion>(heading, _world.GetComponentRO<SimTransform>(ours).Rotation);
            Assert.Equal(new Vector3(8, 0, 0), _world.GetComponentRO<SimVelocity>(ours).Linear);   // dead reckoning on the other nodes
            Assert.Equal<System.Numerics.Vector3>(new Vector3(91, 50, 0), _world.GetComponentRO<SimTransform>(theirs).Position);
        }

        /// <summary>
        /// ⭐⭐ Weapon systems WS-2 (R-2016; docs/designs/weapons/DESIGN_Weapon_Systems.md §6) — a weapon in a STATION seat stands at the
        /// seat's place, facing the seat's way, in the host's frame — as the host drives and turns (a plain passenger still rides at the
        /// reference point). The pickup's bed station: 1.5 m behind, 1.4 m up, facing aft. ✅ Red-proof: CarryAndKill without the station
        /// branch ⇒ the M2 sits at the pickup's reference point ⇒ red.
        /// </summary>
        [Fact]
        public void WS2_AStationWeapon_StandsAtItsStation_AsThePickupDrivesAndTurns()
        {
            RegisterCombat();
            _world.RegisterComponent<CarrierStations>();
            var pickup = Vehicle(new Vector3(100, 0, 0));
            var stations = new CarrierStations { StationMask = 0b10 };
            stations.Seats[1] = new StationSeat { Accepts = 2, X = -1.5f, Z = 1.4f, Facing = MathF.PI };
            _world.AddComponent(pickup, stations);
            var m2 = Soldier(new Vector3(0, 0, 0));   // any entity whose position this node owns
            var rider = Soldier(new Vector3(0, 0, 0));
            var b = new PassengerBuffer();
            b.Passengers[0] = rider;
            b.Passengers[1] = m2;
            b.Count = 2;
            _world.SetComponent(pickup, b);
            _system.Execute(_world, 0f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0f);   // ⭐ CE-3719 — the ONE carry places him (after the movers), not EmbarkedStateSystem

            static void Near(Vector3 want, Vector3 got) => Assert.True(Vector3.Distance(want, got) < 1e-4f, $"{want} vs {got}");
            Near(new Vector3(98.5f, 0, 1.4f), _world.GetComponentRO<SimTransform>(m2).Position);
            Near(-Vector3.UnitX, Vector3.Transform(Vector3.UnitX, _world.GetComponentRO<SimTransform>(m2).Rotation));   // facing aft (west)
            Near(new Vector3(100, 0, 0), _world.GetComponentRO<SimTransform>(rider).Position);

            var north = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);   // the pickup turns to face north (+Y)
            _world.SetComponent(pickup, new SimTransform { Position = new Vector3(120, 10, 0), Rotation = north });
            _system.Execute(_world, 0f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0f);   // ⭐ CE-3719 — the ONE carry places him (after the movers), not EmbarkedStateSystem
            Near(new Vector3(120, 8.5f, 1.4f), _world.GetComponentRO<SimTransform>(m2).Position);
            Near(-Vector3.UnitY, Vector3.Transform(Vector3.UnitX, _world.GetComponentRO<SimTransform>(m2).Rotation));   // still aft: south
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c (R-271: "if vehicle gets destroyed, all inside die") — the vehicle's Health reaching 0 makes the node
        /// that owns a passenger's Health publish ONE lethal damage event for it (into the one Health writer); a passenger whose Health
        /// another node owns gets none from here; the body stays aboard.</summary>
        [Fact]
        public void CE3110_I2c_AVehicleDestroyed_KillsThePassengers_OnTheNodeOwningTheirHealth()
        {
            RegisterCombat();
            var apc = Vehicle(new Vector3(100, 50, 0));
            _world.AddComponent(apc, new Fdp.Toolkit.Combat.Components.Health { Current = 300f, Max = 300f });
            var ours = Soldier(new Vector3(90, 50, 0));
            _world.AddComponent(ours, new Fdp.Toolkit.Combat.Components.Health { Current = 80f, Max = 100f });
            _world.SetAuthority<Fdp.Toolkit.Combat.Components.Health>(ours, true);
            var theirs = Soldier(new Vector3(91, 50, 0));
            _world.AddComponent(theirs, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _world.SetAuthority<Fdp.Toolkit.Combat.Components.Health>(theirs, false);
            ListArrives(apc, ours, theirs);
            _system.Execute(_world, 0f);
            _world.Bus.SwapBuffers();
            Assert.Empty(_world.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray());   // an intact vehicle kills nobody

            _world.SetComponent(apc, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 300f });
            _system.Execute(_world, 0f);
            _system.Execute(_world, 0f);   // said once, not every frame
            _world.Bus.SwapBuffers();

            var kill = Assert.Single(_world.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray());
            Assert.Equal(ours, kill.HitEntity);
            Assert.Equal(80f, kill.TotalDamage);   // exactly lethal
            Assert.Equal(1, _system.Killed);
            Assert.Equal(apc, _world.GetComponentRO<IsEmbarkedTag>(ours).VehicleEntity);   // the body stays aboard the wreck
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c — boarding an OPEN-cabin vehicle leaves the passenger exposed; an enclosed one hides it.</summary>
        [Fact]
        public void CE3110_I2c_BoardingAnOpenCabin_LeavesThePassengerExposed()
        {
            RegisterCombat();
            var heli = Vehicle(new Vector3(100, 50, 0));
            _world.AddComponent(heli, new OpenPassengerCabin());
            var apc = Vehicle(new Vector3(200, 50, 0));
            var a = Soldier(new Vector3(90, 50, 0));
            var b = Soldier(new Vector3(190, 50, 0));
            ListArrives(heli, a);
            ListArrives(apc, b);
            _system.Execute(_world, 0f);

            Assert.Equal(1, _world.GetComponentRO<IsEmbarkedTag>(a).Exposed);
            Assert.Equal(0, _world.GetComponentRO<IsEmbarkedTag>(b).Exposed);
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, a));
            Assert.True(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, b));
        }
    
        /// <summary>
        /// ⭐ B-4 (CE-4802, §17 B4-3) — a POP-UP target that is DOWN is hidden by the one rule (no round hits it, no AI sees it); the same one UP, a STATIC mechanism and a plain prop are not. 0 B per call (it runs per candidate in every hot path).
        /// 🔴 Red-proof: the lowered-pop-up case removed from <c>IsHidden</c> ⇒ red.
        /// </summary>
        [Fact]
        public void B4_ALoweredPopUp_IsHidden_ByTheOneRule_AnUpOne_AStaticOne_AndAPlainProp_AreNot_ZeroBytes()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.TargetMechanism>();
            Entity Make(byte kind, byte up)
            {
                var e = _world.CreateEntity();
                _world.AddComponent(e, new Fdp.Toolkit.Combat.TargetMechanism { Kind = kind, Up = up });
                return e;
            }
            var down = Make(Fdp.Toolkit.Combat.TargetMechanism.PopUp, 0);
            var up = Make(Fdp.Toolkit.Combat.TargetMechanism.PopUp, 1);
            var stat = Make(Fdp.Toolkit.Combat.TargetMechanism.Static, 0);
            var plain = _world.CreateEntity();
            Assert.True(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, down));
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, up));
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, stat));
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, plain));
            int sink = 0;
            for (int i = 0; i < 100; i++) sink += Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, down) ? 1 : 0;
            // ⭐ CE-2525 — the least of three windows (CE-3208's): a test that Clear()s the component registry in parallel re-registers every type once
            //   inside one window; a hot-path allocation shows in all three
            Assert.Equal(0L, Fdp.Toolkits.Tests.Squad.Systems.SquadCoordinationSystemTests.SteadyStateAllocation(() => sink += (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, down) ? 1 : 0) + (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, up) ? 1 : 0) + (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, plain) ? 1 : 0)));
            Assert.True(sink > 0);
        }

        /// <summary>
        /// ⭐ CE-2525 (CE-4866) — a MACRO INSTANCE (the container a macro's units were inserted from, at its anchor) is hidden by the one rule: not sensed,
        /// found, targeted or hit; a plain entity is not. 0 B per call (it runs per candidate in every hot path). 📐 city-battle: every defender's
        /// TargetMemory held the macro anchors ("1 Coy (D)", "Roadblock N", a militia platoon) at freshness ≈ 500, and its squad's pool with them.
        /// 🔴 Red-proof: the macro case removed from <c>IsHidden</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE2525_AMacroInstance_IsHidden_ByTheOneRule_APlainEntityIsNot_ZeroBytes()
        {
            _world.RegisterComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>();
            var macro = _world.CreateEntity();
            _world.AddComponent(macro, new Fdp.Toolkit.Scenario.MacroExpansionStatus { State = Fdp.Toolkit.Scenario.MacroExpansionState.Done });   // the marker every expanded instance carries
            var plain = _world.CreateEntity();
            Assert.True(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, macro));
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, plain));
            int sink = 0;
            for (int i = 0; i < 100; i++) sink += Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, macro) ? 1 : 0;
            Assert.Equal(0L, Fdp.Toolkits.Tests.Squad.Systems.SquadCoordinationSystemTests.SteadyStateAllocation(() => sink += (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, macro) ? 1 : 0) + (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_world, plain) ? 1 : 0)));   // least of three windows (CE-3208)
            Assert.True(sink > 0);
        }

        // ── ⭐ CE-4622 K-3 (DESIGN_Checkpoint_And_Ramming.md CP-6, KV-1) — the soft-skin rule and the stated driver ─────────────────────────────

        private static (EntityRepository W, Entity Car, Entity Driver, Entity Rider) Car(float sideArmourMm)
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<ActorCapabilityState>(); w.RegisterComponent<PassengerBuffer>(); w.RegisterComponent<IsEmbarkedTag>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); w.RegisterComponent<TkbIdentity>();
            w.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("car", 9902);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { ArmorFront = sideArmourMm, ArmorSide = sideArmourMm, ArmorRear = sideArmourMm, ArmorTop = sideArmourMm });
            db.Register(t);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var car = w.CreateEntity();
            w.AddComponent(car, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(car, new TkbIdentity { TkbType = (TkbTypeId)9902 });
            w.AddComponent(car, new Fdp.Toolkit.Combat.Components.Health { Current = 300f, Max = 300f });
            w.AddComponent(car, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove });
            Entity Man(int seat)
            {
                var m = w.CreateEntity();
                w.AddComponent(m, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                w.AddComponent(m, new IsEmbarkedTag { VehicleEntity = car, Seat = (byte)seat });
                return m;
            }
            var driver = Man(0); var rider = Man(1);
            var b = new PassengerBuffer { Count = 2 };
            b.Passengers[0] = driver; b.Passengers[1] = rider;
            w.AddComponent(car, b);
            return (w, car, driver, rider);
        }

        private static int OccupantHitsOf(float sideArmourMm, Fdp.Toolkit.Combat.HitEffect effect, out int onDriver, out int onRider, bool layout = false)
        {
            var (w, car, driver, rider) = Car(sideArmourMm);
            if (layout) { w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>(); w.AddComponent(car, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("bus-saloon") }); }
            var sys = new EmbarkedStateSystem();
            onDriver = onRider = 0;
            for (int f = 1; f <= 200; f++)
            {
                w.SetSingleton(new GlobalTime { FrameNumber = f });
                w.Bus.Publish(new Fdp.Toolkit.Combat.Events.DamageAssessedEvent { HitEntity = car, TotalDamage = 0.01f, Effect = effect });
                w.Bus.SwapBuffers();
                sys.Execute(w, 0.1f);
                w.Bus.SwapBuffers();
                foreach (var e in w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>())
                {
                    if (e.HitEntity == driver) onDriver++;
                    if (e.HitEntity == rider) onRider++;
                }
            }
            int n = sys.OccupantHits;
            w.Dispose();
            return n;
        }

        /// <summary>⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9.3) — two hulls crash: EVERYONE aboard loses the SHARE of health the car
        /// lost (never its absolute points, never one man by a roll), armour or not. 🔴 Red-proofs (compiling): the Collision branch dropped ⇒ nobody is hurt · the share
        /// not taken (TotalDamage passed on) ⇒ 120 points on a man of 100.</summary>
        [Theory]
        [InlineData(5f)]
        [InlineData(30f)]
        public void CE13364_ACrash_HurtsEveryoneAboard_ByTheCarsShare(float sideArmourMm)
        {
            var (w, car, driver, rider) = Car(sideArmourMm);
            using var _ = w;
            float max = w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(car).Max;
            w.SetSingleton(new GlobalTime { FrameNumber = 1 });
            w.Bus.Publish(new Fdp.Toolkit.Combat.Events.DamageAssessedEvent { HitEntity = car, TotalDamage = 0.4f * max, Effect = Fdp.Toolkit.Combat.HitEffect.Collision });
            w.Bus.SwapBuffers();
            new EmbarkedStateSystem().Execute(w, 0.1f);
            w.Bus.SwapBuffers();
            var hurt = new System.Collections.Generic.Dictionary<Entity, float>();
            foreach (var e in w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) hurt.Add(e.HitEntity, e.TotalDamage);
            Assert.Equal(2, hurt.Count);
            Assert.Equal(40f, hurt[driver], 2);
            Assert.Equal(40f, hurt[rider], 2);
        }

        /// <summary>⭐⭐ CP-6 — a PENETRATING round on a SOFT SKIN (side ≤ 10 mm) goes on into the cabin about 30 % of the time, ONE occupant at a time (both seats
        /// get some), the same count every run (seeded); an ARMOURED car's (30 mm) never, a BLUNT hit (a baton round) never. ✅ Red-proof: the armour test dropped
        /// ⇒ the armoured row gets hits ⇒ red.</summary>
        [Fact]
        public void CE4622_K3_APenetratingHitOnASoftSkin_MayHitAnOccupant_NeverThroughArmour()
        {
            int soft = OccupantHitsOf(5f, Fdp.Toolkit.Combat.HitEffect.Kinetic, out int d, out int r);
            Assert.InRange(soft, 40, 80);                                    // ≈ 30 % of 200
            Assert.True(d > 0 && r > 0, $"both seats can be hit: driver {d}, rider {r}");
            Assert.Equal(soft, d + r);
            Assert.Equal(soft, OccupantHitsOf(5f, Fdp.Toolkit.Combat.HitEffect.Kinetic, out _, out _));   // seeded: the same again
            Assert.Equal(0, OccupantHitsOf(30f, Fdp.Toolkit.Combat.HitEffect.Kinetic, out _, out _));
            Assert.Equal(0, OccupantHitsOf(5f, Fdp.Toolkit.Combat.HitEffect.Kinetic, out _, out _, layout: true));   // ⭐ CE-3758 — a layout vehicle's men are met where they sit
            Assert.Equal(0, OccupantHitsOf(5f, Fdp.Toolkit.Combat.HitEffect.Blunt, out _, out _));
        }

        /// <summary>⭐⭐ KV-1 — WHO DRIVES IS STATED: the car's seat-0 man; once he is out of the fight the car's move ends (CanMove cleared); a rider down does not
        /// stop it. ✅ Red-proof: the driver rule dropped ⇒ the car keeps CanMove ⇒ red.</summary>
        [Fact]
        public void CE4622_K3_TheDriverDown_EndsTheCarsMove_ARiderDownDoesNot()
        {
            var (w, car, driver, rider) = Car(5f);
            var sys = new EmbarkedStateSystem();
            w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(rider).Current = 0f;
            sys.Execute(w, 0.1f);
            Assert.True((w.GetComponent<ActorCapabilityState>(car).Capabilities & ActorCapabilities.CanMove) != 0, "a rider down does not stop the car");
            w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(driver).Current = 0f;
            sys.Execute(w, 0.1f);
            Assert.True((w.GetComponent<ActorCapabilityState>(car).Capabilities & ActorCapabilities.CanMove) == 0, "the driver down ends the move");
            w.Dispose();
        }
    }
}
