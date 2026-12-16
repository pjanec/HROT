using Fdp.Core;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Perception.Events;
using Fbt;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-2165</c> V8 — the shipped VEHICLE SOP (<c>Assets/BTrees/Library/Sop/BasicVehicleSop.btree.json</c>, DESIGN_Vehicle_Exposure_Cycle
    /// §8) run from the PRODUCTION registry through the real ingress and brain, the harness of <see cref="BasicInfantrySopTests"/>: a drone
    /// first (ShelterFromAir, UnderFire), then a hit (VehicleFightFromCover, Hit), then contact (VehicleFightFromCover, Contact), else Idle.
    /// </summary>
    public sealed class BasicVehicleSopTests
    {
        private const string Sop = "BasicVehicleSop";

        private sealed class World
        {
            public readonly EntityRepository Repo = new();
            public readonly BehaviorRegistry Registry = new();
            public readonly Entity Unit;
            private readonly BehaviorIngressSystem _ingress;
            private readonly BrainTickSystem _brain;
            private readonly RecentSensesSystem _senses = new();
            private readonly ChannelArbitrationSystem _arbitration = new();
            private double _time;
            private long _frame;

            public World()
            {
                SimHostComponentRegistry.RegisterAll(Repo);
                CognitiveComponentRegistry.RegisterAll(Repo);
                BlueprintTierTable.RegisterAll(Repo);
                if (!Repo.Bus.IsRegistered<SensorChangedEvent>()) Repo.Bus.Register<SensorChangedEvent>();
                var geo = UtmTransform.AtOrigin(0.0, 0.0, 0.0);
                Repo.SetSingletonManaged<IGeographicTransform>(geo);
                CgfBehaviorSetup.LoadFromAiAssembly(Registry);
                _ingress = new BehaviorIngressSystem(Registry);
                _brain   = new BrainTickSystem(Registry);

                Unit = Repo.CreateEntity();
                Repo.AddComponent(Unit, new BehaviorState());
                Repo.AddComponent(Unit, new LocomotionChannel());
                Repo.AddComponent(Unit, new WeaponChannel());
                Repo.AddComponent(Unit, new SimTransform { Position = System.Numerics.Vector3.Zero, Rotation = System.Numerics.Quaternion.Identity });
                Tick();
            }

            public BehaviorState Task => Repo.GetComponent<BehaviorState>(Unit);
            public string? TaskName => Registry.TryGetName(Task.ActiveBehaviorHash, out var n) ? n : null;

            /// <summary>One frame in production order: Input (senses, ingress) then Simulation (brain, arbitration).</summary>
            public void Tick()
            {
                _time += 0.016;
                Repo.SetSingleton(new GlobalTime { TotalTime = _time, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = ++_frame });
                Repo.SetSimulationTime((float)_time);
                Repo.Bus.SwapBuffers();
                _senses.Execute(Repo, 0.016f);
                _ingress.Execute(Repo, 0.016f);
                _brain.Execute(Repo, 0.016f);
                _arbitration.Execute(Repo, 0.016f);
            }

            public void Run(double seconds) { for (double t = 0; t < seconds; t += 0.016) Tick(); }

            public void Sense(SensorChange what) => Repo.Bus.Publish(new SensorChangedEvent { Unit = Unit, What = what });

            /// <summary>⭐ D6 (<c>CE-2094</c>): the reactions are the REAL <c>TakeCover</c> / <c>FallBack</c> trees, which run while
            /// the unit remembers a threat — so a reaction test gives it one, and ends it by forgetting it.</summary>
            public unsafe void Remember(bool threat)
            {
                if (!Repo.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(Unit))
                    Repo.AddComponent(Unit, new Fdp.Toolkit.Perception.Components.TargetMemory());
                ref var mem = ref Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(Unit);
                if (!threat) { mem.Count = 0; return; }
                mem.EntityIds[0] = (long)Repo.CreateEntity().PackedValue;
                mem.Freshness[0] = 10f;
                mem.Count = 1;
            }

            public void Order(string behaviour)
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Unit, BehaviorName = behaviour, JsonParams = "{}", Origin = BehaviorOrigin.Superior });

            public void StartSop()
                => Repo.Bus.PublishManaged(new AssignSopEvent { Entity = Unit, BehaviorName = Sop, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
        }

        [Fact]
        public void V8_TheShippedVehicleSop_IsRegistered_AndIdles()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId(Sop, out _), "the shipped vehicle SOP must be compiled and registered so a TKB template can name it");
            w.StartSop();
            w.Run(0.3);
            Assert.Equal(0, w.Repo.GetComponent<SopState>(w.Unit).SopFaulted);
            Assert.Equal("Idle", w.TaskName);
        }

        /// <summary>⭐⭐ The rows in order: an air threat shelters (UnderFire); a hit or a first contact fights from cover (Hit / Contact); and
        /// with a drone AND a hit both fresh the drone row wins — row order picks the reaction.</summary>
        [Fact]
        public void V8_ADrone_Shelters_AHitOrContact_FightsFromCover_AndTheDroneRowComesFirst()
        {
            ReactionUrgency? Urgency(World w) => w.Task.Origin == BehaviorOrigin.Reaction ? w.Task.Urgency : null;

            var air = new World();
            air.Order("Idle"); air.StartSop(); air.Run(0.3);
            air.Remember(true);
            air.Sense(SensorChange.AirThreat);
            air.Run(0.1);
            Assert.Equal("ShelterFromAir", air.TaskName);
            Assert.Equal(ReactionUrgency.UnderFire, Urgency(air));
            Assert.Equal("Idle", BehaviorIngressSystem.PausedTaskOf(air.Repo, air.Unit)!.BehaviorName);

            var hit = new World();
            hit.Order("Idle"); hit.StartSop(); hit.Run(0.3);
            hit.Remember(true);
            hit.Sense(SensorChange.Hit);
            hit.Run(0.1);
            Assert.Equal("VehicleFightFromCover", hit.TaskName);
            Assert.Equal(ReactionUrgency.Hit, Urgency(hit));

            var contact = new World();
            contact.Order("Idle"); contact.StartSop(); contact.Run(0.3);
            contact.Remember(true);
            contact.Sense(SensorChange.FirstThreat);
            contact.Run(0.1);
            Assert.Equal("VehicleFightFromCover", contact.TaskName);
            Assert.Equal(ReactionUrgency.Contact, Urgency(contact));

            var both = new World();
            both.Order("Idle"); both.StartSop(); both.Run(0.3);
            both.Remember(true);
            both.Sense(SensorChange.Hit);
            both.Sense(SensorChange.AirThreat);
            both.Run(0.1);
            Assert.Equal("ShelterFromAir", both.TaskName);
        }

        /// <summary>⭐⭐ <c>CE-4703</c> (user: "agree with the lean"; CE-2358 for vehicles) — a vehicle under a live commander leaves CONTACT to its
        /// commander's play: a first sight of the enemy orders nothing, the play's order runs on. Self-defence stays its own — a HIT still sends it
        /// to fight from cover. Its commander gone, contact is its own again. 📐 <c>ua-hill-attack</c>: Tank 1's contact row paused the platoon's move
        /// at 5.2 s and it fought alone. 🔴 Red-proof: the UnderCommand row removed ⇒ the contact starts VehicleFightFromCover ⇒ red.</summary>
        [Fact]
        public void CE4703_UnderACommander_ContactIsThePlays_AHitIsItsOwn_CommanderGone_ContactIsItsOwn()
        {
            var w = new World();
            var commander = w.Repo.CreateEntity();
            w.Repo.AddComponent(w.Unit, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = commander });
            w.Order("Idle"); w.StartSop(); w.Run(0.3);
            w.Remember(true);
            w.Sense(SensorChange.FirstThreat);
            w.Run(0.1);
            Assert.Equal("Idle", w.TaskName);                                  // the play's order runs on
            Assert.Equal(BehaviorOrigin.Superior, w.Task.Origin);

            w.Sense(SensorChange.Hit);
            w.Run(0.1);
            Assert.Equal("VehicleFightFromCover", w.TaskName);                 // self-defence: its own
            Assert.Equal(ReactionUrgency.Hit, w.Task.Urgency);

            var alone = new World();
            var gone = alone.Repo.CreateEntity();
            alone.Repo.AddComponent(alone.Unit, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = gone });
            alone.Repo.DestroyEntity(gone);
            alone.Order("Idle"); alone.StartSop(); alone.Run(0.3);
            alone.Remember(true);
            alone.Sense(SensorChange.FirstThreat);
            alone.Run(0.1);
            Assert.Equal("VehicleFightFromCover", alone.TaskName);             // no commander: contact is its own
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4975</c> (tutorial T3) — the SOP's "the task already runs the vehicle fight" row (<c>VehicleTaskConditions.TaskRunsTheVehicleFight</c>,
        /// placed above the contact row, below the hit / launch / air rows): TRUE while an ORDER runs <c>LandPlatformAttack</c> (the fight-from-cover cycle
        /// with a named target — it declares the cycle's conduct), so a first threat orders nothing; FALSE for the same behaviour running as a
        /// REACTION (the reaction rows decide), for an order that is not the fight (Idle — contact still reacts), and with no task. Read from the
        /// declared conduct, not a name list. ⚠ The attack cannot RUN in this terrain-less world (no hide ⇒ the cycle ends at once): the end-to-end
        /// proof is the scenario <c>va-attack-order-live</c>. 🔴 Red-proof: the attack's declared conduct removed ⇒ the first assert is false.
        /// </summary>
        [Fact]
        public void CE4975_TheTaskRunsTheVehicleFight_ForAnAttackOrder_NotForAReactionOrAnotherTask()
        {
            Hrot.AI.Behaviors.Orders.OrderKinds.Build();   // the conduct table, as a host installs it at load (CurrentOrders)
            var w = new World();
            bool Runs(string behaviour, BehaviorOrigin origin)
            {
                var bs = w.Repo.HasComponent<BehaviorState>(w.Unit) ? w.Repo.GetComponentRO<BehaviorState>(w.Unit) : default;
                bs.ActiveBehaviorHash = behaviour == "" ? BehaviorIds.None : Fdp.Toolkit.Behavior.BehaviorHash.FromName(behaviour);
                bs.Origin = origin;
                if (w.Repo.HasComponent<BehaviorState>(w.Unit)) w.Repo.SetComponent(w.Unit, bs); else w.Repo.AddComponent(w.Unit, bs);
                return Hrot.AI.Behaviors.Brains.VehicleTaskConditions.TaskRunsTheVehicleFight(w.Unit, w.Repo);
            }
            Assert.True(Runs("LandPlatformAttack", BehaviorOrigin.Superior));        // an attack order: the contact row adds nothing
            Assert.True(Runs("LandPlatformAttack", BehaviorOrigin.Operator));
            Assert.False(Runs("VehicleFightFromCover", BehaviorOrigin.Reaction));    // a reaction: the reaction rows decide
            Assert.False(Runs("Idle", BehaviorOrigin.Superior));                     // not the fight: contact still reacts
            Assert.False(Runs("", BehaviorOrigin.Superior));                         // no task
        }

        /// <summary>
        /// ⭐ <c>CE-3577</c> — the infantry twin (the soldier SOP's row, <c>BasicInfantrySop</c>): a man's attack order (<c>PersonAttack</c>, the
        /// <c>CombatPosture</c> fight with the target named) already does what <c>FightFromCover</c> does, so his contact row adds nothing; not for
        /// the reaction itself, another order or no task. The end-to-end proof is the scenario <c>ia-attack-order-live</c>.
        /// 🔴 Red-proof: <c>PersonAttack</c>'s declared conduct removed ⇒ the first assert is false.
        /// </summary>
        [Fact]
        public void CE3577_TheTaskRunsTheFight_ForAPersonAttackOrder_NotForAReactionOrAnotherTask()
        {
            Hrot.AI.Behaviors.Orders.OrderKinds.Build();
            var w = new World();
            bool Runs(string behaviour, BehaviorOrigin origin)
            {
                var bs = w.Repo.HasComponent<BehaviorState>(w.Unit) ? w.Repo.GetComponentRO<BehaviorState>(w.Unit) : default;
                bs.ActiveBehaviorHash = behaviour == "" ? BehaviorIds.None : Fdp.Toolkit.Behavior.BehaviorHash.FromName(behaviour);
                bs.Origin = origin;
                if (w.Repo.HasComponent<BehaviorState>(w.Unit)) w.Repo.SetComponent(w.Unit, bs); else w.Repo.AddComponent(w.Unit, bs);
                return Hrot.AI.Behaviors.Brains.CoverFightConditions.TaskRunsTheFight(w.Unit, w.Repo);
            }
            Assert.True(Runs("PersonAttack", BehaviorOrigin.Superior));               // an attack order: the contact row adds nothing
            Assert.True(Runs("PersonAttack", BehaviorOrigin.Operator));
            Assert.False(Runs("FightFromCover", BehaviorOrigin.Reaction));            // a reaction: the reaction rows decide
            Assert.False(Runs("PersonMove", BehaviorOrigin.Superior));                // not the fight: contact still reacts
            Assert.False(Runs("", BehaviorOrigin.Superior));                          // no task
        }

        /// <summary>A carrier: <paramref name="passenger"/> ⇒ a soldier aboard (a passenger seat); <paramref name="speed"/> its velocity
        /// east (m/s); <paramref name="mobile"/> false ⇒ a mobility kill (no CanMove).</summary>
        private static World Carrier(bool passenger, float speed, bool mobile = true, bool crewOnly = false, bool brainNode = false)
        {
            var w = new World();
            if (crewOnly)   // its only rider sits in a GUNNER seat — crew, not troops
            {
                var seats = new CarrierSeats { SeatCount = 1 };
                seats.Roles[0] = SeatRole.Gunner;
                w.Repo.AddComponent(w.Unit, seats);
            }
            if (passenger)
            {
                var man = w.Repo.CreateEntity();
                w.Repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                var buffer = new PassengerBuffer();
                buffer.Passengers[0] = man;
                w.Repo.AddComponent(w.Unit, buffer);
            }
            if (brainNode)   // ⭐ CE-2313 — as a brain node holds a vehicle SimHost drives: a stale VehicleState, the motion replicated
            {
                var r = w.Repo;
                if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkAuthority>()) r.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
                if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkTransform>()) r.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkTransform>();
                if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkVelocity>()) r.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkVelocity>();
                if (!r.IsComponentTypeRegistered<CarKinem.Core.VehicleState>()) r.RegisterComponent<CarKinem.Core.VehicleState>();
                r.AddComponent(w.Unit, new CarKinem.Core.VehicleState { Speed = 0f });
                r.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkTransform { LastPosition = System.Numerics.Vector3.Zero, LastRotation = System.Numerics.Quaternion.Identity });
                r.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkVelocity { Value = new System.Numerics.Vector3(speed, 0f, 0f) });
                r.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
                r.SetAuthority<SimTransform>(w.Unit, false);
                speed = 0f;   // this node's own SimVelocity is the zero it was given
            }
            w.Repo.AddComponent(w.Unit, new SimVelocity { Linear = new System.Numerics.Vector3(speed, 0f, 0f) });
            w.Repo.AddComponent(w.Unit, new ActorCapabilityState { Capabilities = mobile ? ActorCapabilities.CanMove | ActorCapabilities.CanShoot : ActorCapabilities.CanShoot });
            w.Order("Idle"); w.StartSop(); w.Run(0.3);
            w.Remember(true);
            w.Sense(SensorChange.Hit);
            w.Run(0.1);
            return w;
        }

        /// <summary>⭐⭐ <c>CE-2307</c> (CH-1…CH-4, Squad Tactics §5b) — a carrier with a soldier aboard, hit while it DRIVES east at 8 m/s,
        /// PUSHES THROUGH (urgency Hit): it drives to the point 150 m on along its velocity; standing, empty (its crew is no troops), or with a mobility kill it
        /// fights from cover as before. ✅ Red-proofs: the row missing / below the hit row ⇒ fight from cover · the standing test dropped ⇒ the
        /// standing carrier pushes · the passenger test dropped ⇒ the empty one · the crew counted ⇒ the gunner-only one · the CanMove test dropped ⇒ the immobile one
        /// · the heading from the facing, not the velocity ⇒ the point north.</summary>
        [Fact]
        public void CE2307_AHitCarrierThatDrivesWithTroops_PushesThrough_OtherwiseItFightsFromCover()
        {
            var push = Carrier(passenger: true, speed: 8f);
            Assert.Equal("PushThrough", push.TaskName);
            Assert.Equal(ReactionUrgency.Hit, push.Task.Urgency);
            var to = PushThroughBehavior.Ahead(push.Repo, push.Unit, 150f);
            Assert.True(System.Numerics.Vector3.Distance(to, new System.Numerics.Vector3(150f, 0f, 0f)) < 0.01f, $"ahead {to}");
            Assert.Equal(NodeStatus.Running, LocomotionMoveTo.Status(push.Repo, push.Unit));

            Assert.Equal("VehicleFightFromCover", Carrier(passenger: true, speed: 0f).TaskName);                 // standing
            Assert.Equal("VehicleFightFromCover", Carrier(passenger: false, speed: 8f).TaskName);                // empty
            Assert.Equal("VehicleFightFromCover", Carrier(passenger: true, speed: 8f, mobile: false).TaskName);  // a mobility kill
            Assert.Equal("VehicleFightFromCover", Carrier(passenger: true, speed: 8f, crewOnly: true).TaskName); // only its gunner aboard
        }

        /// <summary>⭐⭐ <c>CE-2313</c> — the same carrier as a BRAIN node holds it (found live, <c>uc-convoy-hit-ifv</c>): its VehicleState is the
        /// stale copy (Speed 0) and its own SimVelocity zero, but the motion replicated to the node says 8 m/s and the node does not own its
        /// transform ⇒ it is DRIVING: hit, it pushes through, along the replicated velocity. ✅ Red-proof: the replica branch dropped (the
        /// VehicleState first) ⇒ standing ⇒ it fights from cover.</summary>
        [Fact]
        public void CE2313_OnABrainNode_ADrivingCarrierReadsAsDriving_AndPushesThrough()
        {
            var push = Carrier(passenger: true, speed: 8f, brainNode: true);
            Assert.False(Fdp.Toolkit.Spatial.Eqs.VehicleCover.IsStanding(push.Repo, push.Unit));
            Assert.Equal("PushThrough", push.TaskName);
            var to = PushThroughBehavior.Ahead(push.Repo, push.Unit, 150f);
            Assert.True(System.Numerics.Vector3.Distance(to, new System.Numerics.Vector3(150f, 0f, 0f)) < 0.01f, $"ahead {to}");
        }
    }
}
