using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Components;
using Hrot.AI.Behaviors.Brains;
using Xunit;
using Phase = Hrot.AI.Behaviors.Brains.AnimalControlBehavior.Phase;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13379</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17) — <c>AnimalControl</c>, the officer sent to an animal that attacks people.</summary>
    public sealed class AnimalControlTests
    {
        private sealed class Street
        {
            public readonly EntityRepository W = new();
            public readonly Entity Officer, Car, Dog;
            public AnimalControlBehavior.AnimalControlParams P;
            public AnimalControlBehavior.AnimalControlState S;
            public double T;

            public Street(bool gores = false)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                if (!W.IsComponentTypeRegistered<AnimalState>()) W.RegisterComponent<AnimalState>();
                if (!W.IsComponentTypeRegistered<ActiveSensorTracks>()) W.RegisterComponent<ActiveSensorTracks>();
                W.SetSingleton(new GlobalTime());
                Officer = W.CreateEntity();
                W.AddComponent(Officer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                W.AddComponent(Officer, new Health { Current = 100f, Max = 100f });
                W.AddComponent(Officer, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
                W.AddComponent(Officer, new LocomotionChannel());
                W.AddComponent(Officer, new WeaponChannel());
                W.AddComponent(Officer, new WeaponState { Ammo = 15, MaxAmmo = 15, MuzzleVelocity = 380f });
                W.AddComponent(Officer, new ActiveSensorTracks());
                Car = W.CreateEntity();
                W.AddComponent(Car, new SimTransform { Position = new Vector3(-3f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Car, new PassengerBuffer());
                Dog = W.CreateEntity();
                W.AddComponent(Dog, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Dog, new Health { Current = 80f, Max = 80f });
                W.AddComponent(Dog, new AnimalState { Flags = AnimalFlags.Dangerous });
                var stray = new Fdp.Interfaces.TkbTemplate("StrayDog", 717);
                stray.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = (byte)AnimalSpecies.Dog, Territorial = !gores, Fearless = !gores, GoesForPeople = !gores, Gores = gores });
                var db = new Fdp.Toolkit.Tkb.TkbDatabase(); db.Register(stray);
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                if (!W.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) W.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
                W.AddComponent(Dog, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)717 });
                P = new AnimalControlBehavior.AnimalControlParams { Vehicle = Car, Scene = new Vector3(30f, 0f, 0f) };
            }

            public unsafe void Sees(bool it)
            {
                var t = new ActiveSensorTracks { Count = it ? 1 : 0 };
                t.EntityIds[0] = (long)Dog.PackedValue; t.Modalities[0] = (byte)SensorModality.Visual;
                W.SetComponent(Officer, t);
            }

            public void Attacks(bool it) => W.SetComponent(Dog, new AnimalState { Flags = it ? AnimalFlags.Dangerous : 0 });
            public bool Shoots => W.GetComponentRO<WeaponChannel>(Officer).ActiveAction != 0;

            public NodeStatus Last;

            /// <summary>A dispatch HQ he can reach.</summary>
            public void Dispatch()
            {
                var hq = W.CreateEntity();
                W.AddComponent(hq, new SimTransform { Position = new Vector3(100f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(hq, new BehaviorState { ActiveBehaviorHash = Fdp.Toolkit.Behavior.BehaviorHash.FromName(Hrot.Map.Definitions.Behavior.BehaviorNames.SupportCommand) });
            }

            public void Clock()
            {
                T += 0.1;
                W.SetSingleton(new GlobalTime { TotalTime = T, DeltaTime = 0.1f, TimeScale = 1f });
                W.SetSimulationTime((float)T);
            }

            public void Run(double seconds)
            {
                for (int i = 0; i < (int)(seconds * 10); i++)
                {
                    T += 0.1;
                    W.SetSingleton(new GlobalTime { TotalTime = T, DeltaTime = 0.1f, TimeScale = 1f });
                    W.SetSimulationTime((float)T);
                    Last = AnimalControlBehavior.Tick(ref P, ref S, Officer, W);
                    W.FlushCommandBuffers(); W.Bus.SwapBuffers();
                }
            }
        }

        /// <summary>⭐⭐ He shoots at it while it attacks and he SEES it; it is down ⇒ he makes sure and goes back to his car. 🔴 Red-proof: the shot dropped · Settle never ends.</summary>
        [Fact]
        public void CE13379_HeShootsTheAttackingAnimalHeSees_AndGoesBackWhenItIsDown()
        {
            var s = new Street();
            s.Run(1.0);
            Assert.Equal((byte)Phase.Search, s.S.Phase);
            Assert.False(s.Shoots, "he has not seen it");
            s.Sees(true);
            s.Run(1.0);
            Assert.Equal((byte)Phase.Deal, s.S.Phase);
            Assert.True(s.Shoots);
            s.W.GetComponentRW<Health>(s.Dog).Current = 0f;
            s.Run(AnimalControlBehavior.SettleSeconds + 1.0);
            Assert.Equal((byte)Phase.Board, s.S.Phase);
        }

        /// <summary>⭐⭐ One that has calmed down is watched, not shot; after a while he goes back. 🔴 Red-proof: the Dangerous test dropped ⇒ he shoots a calm dog.</summary>
        [Fact]
        public void CE13379_ACalmAnimal_IsWatched_NotShot()
        {
            var s = new Street();
            s.Run(0.5);
            s.Sees(true);
            s.Run(0.2);
            s.Attacks(false);
            var fresh = s.W.GetComponentRO<WeaponChannel>(s.Officer).ActionInstanceId;
            s.Run(AnimalControlBehavior.WatchSeconds - 2.0);
            Assert.Equal((byte)Phase.Deal, s.S.Phase);
            Assert.Equal(fresh, s.W.GetComponentRO<WeaponChannel>(s.Officer).ActionInstanceId);
            s.Run(4.0);
            Assert.Equal((byte)Phase.Board, s.S.Phase);
        }

        /// <summary>⭐⭐ <c>CE-13465</c> (§17.3c) — a BUFFALO is nobody's to chase on foot: seen from the car, he stays aboard and reports it, again while he sees it, until it is down; met on foot, he goes back to the car and never shoots.
        /// 🔴 Red-proofs: the look from the car dropped ⇒ he gets out · <c>Gores</c> not asked on foot ⇒ he shoots.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13465_ABuffalo_IsWatchedFromTheCar_NobodyGoesAfterItOnFoot(bool aboard)
        {
            var s = new Street(gores: true);
            s.Dispatch();
            if (aboard) s.W.AddComponent(s.Officer, new IsEmbarkedTag { VehicleEntity = s.Car });
            s.Run(0.5);
            s.Sees(true);
            s.Run(1.0);
            Assert.False(s.Shoots);
            Assert.Equal((byte)(aboard ? Phase.Watch : Phase.Board), s.S.Phase);
            if (!aboard) return;
            s.Run(20.0);
            Assert.True(s.W.HasComponent<IsEmbarkedTag>(s.Officer));
            Assert.Equal((byte)Phase.Watch, s.S.Phase);
            Assert.InRange((double)s.S.ReportedAt, s.T - AnimalControlBehavior.ReportSeconds - 0.2, s.T);   // he goes on saying where it is
            s.W.GetComponentRW<Health>(s.Dog).Current = 0f;
            s.Run(0.2);
            Assert.Equal(NodeStatus.Success, s.Last);
        }

        /// <summary>⭐ A dog, from the car: he looks, then gets out as before. 🔴 Red-proof: every animal taken for a large one.</summary>
        [Fact]
        public void CE13465_ADogSeenFromTheCar_HeGetsOutAsBefore()
        {
            var s = new Street();
            s.W.AddComponent(s.Officer, new IsEmbarkedTag { VehicleEntity = s.Car });
            s.Sees(true);
            s.Run(AnimalControlBehavior.LookSeconds - 0.5);
            Assert.Equal((byte)Phase.Out, s.S.Phase);
            s.Run(2.0);
            Assert.Equal(0, s.S.Large);
            Assert.NotEqual((byte)Phase.Watch, s.S.Phase);
        }

        /// <summary>⭐⭐ <c>CE-13465</c> — his car follows it: it drives up while it is far, stands while it is near, waits where it last saw it, and is done when it is down.
        /// 🔴 Red-proofs: the near distance dropped ⇒ it drives at it · the end dropped ⇒ it follows a dead one.</summary>
        [Fact]
        public unsafe void CE13465_TheCarFollowsIt_AtADistance_UntilItIsDown()
        {
            var s = new Street(gores: true);
            s.W.AddComponent(s.Car, new LocomotionChannel());
            s.W.SetComponent(s.Car, Aboard(s.Officer));
            var f = new FollowAnimalBehavior.FollowAnimalState { Seen = new Vector3(200f, 0f, 0f) };
            NodeStatus Tick(double seconds) { var r = NodeStatus.Running; for (int i = 0; i < (int)(seconds * 10); i++) { s.Clock(); r = FollowAnimalBehavior.Follow(ref f, s.Car, s.W); s.W.FlushCommandBuffers(); } return r; }
            void AnimalAt(float x) => s.W.GetComponentRW<SimTransform>(s.Dog).Position = new Vector3(x, 0f, 0f);

            AnimalAt(200f); s.Sees(true);
            Assert.Equal(NodeStatus.Running, Tick(1.0));
            Assert.Equal(1, f.Driving);
            Assert.True(Vector3.Distance(f.DrivesTo, new Vector3(200f, 0f, 0f)) < 1f);
            AnimalAt(20f);
            Tick(1.0);
            Assert.Equal(0, f.Driving);                       // near: it stands
            s.Sees(false); AnimalAt(150f);
            Tick(3.0);
            Assert.True(CruiseLegs.Flat(f.Seen, new Vector3(20f, 0f, 0f)) < 1f);   // ⛔ it does not know where an unseen animal is
            s.Sees(true);
            Tick(3.0);
            Assert.Equal(1, f.Driving);
            s.W.GetComponentRW<Health>(s.Dog).Current = 0f;
            Assert.Equal(NodeStatus.Success, Tick(0.2));
            Assert.Equal(0, f.Driving);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13465</c> — the helicopter flies out, circles the animal COUNTER-CLOCKWISE (it is on the left, the sniper's side), tells him to shoot once it is near and seen; it is down ⇒ he is told to hold, and the machine goes
        /// back and sets down where it began. 🔴 Red-proofs: the circle flown the other way · the order dropped · the end dropped ⇒ it circles for ever.
        /// </summary>
        [Fact]
        public void CE13465_TheHelicopter_CirclesIt_TheSniperIsToldToShoot_ThenItFliesHomeAndLands()
        {
            var s = new Street(gores: true);
            s.W.AddComponent(s.Car, new LocomotionChannel());
            s.W.SetComponent(s.Car, Aboard(s.Officer));
            var stations = new CarrierStations { FiringMask = 1 };
            s.W.AddComponent(s.Car, stations);
            s.W.AddComponent(s.Dog, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 77 });
            if (!s.W.Bus.IsRegisteredManaged<AssignBehaviorEvent>()) s.W.Bus.RegisterManaged<AssignBehaviorEvent>();
            if (!s.W.Bus.IsRegistered<ClearBehaviorEvent>()) s.W.Bus.Register<ClearBehaviorEvent>();
            var home = new Vector3(-300f, 0f, 12f);
            s.W.GetComponentRW<SimTransform>(s.Car).Position = home;
            s.W.GetComponentRW<SimTransform>(s.Dog).Position = new Vector3(20f, 10f, 0f);
            var h = new AnimalHuntFromAirBehavior.HuntState { Seen = new Vector3(0f, 0f, 0f) };
            int told = 0, held = 0;
            float turned = 0f, last = float.NaN;
            NodeStatus Fly(double seconds)
            {
                var r = NodeStatus.Running;
                for (int i = 0; i < (int)(seconds * 10) && r == NodeStatus.Running; i++)
                {
                    s.Clock();
                    r = AnimalHuntFromAirBehavior.Hunt(ref h, s.Car, s.W);
                    s.W.FlushCommandBuffers(); s.W.Bus.SwapBuffers();
                    foreach (var e in s.W.Bus.ReadManaged<AssignBehaviorEvent>())
                        if (e.Entity == s.Officer) { Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.ShootAnimal, e.BehaviorName); Assert.Contains("77", e.JsonParams); told++; }
                    foreach (var e in s.W.Bus.Read<ClearBehaviorEvent>()) if (e.Entity == s.Officer) held++;
                    ref var tr = ref s.W.GetComponentRW<SimTransform>(s.Car);
                    Vector3 at = tr.Position, to = h.Steer - at;
                    float step = (h.Stage == (byte)AnimalHuntFromAirBehavior.Stage.Circle ? AnimalHuntFromAirBehavior.CircleMps : 35f) * 0.1f;
                    tr.Position = to.Length() <= step ? h.Steer : at + Vector3.Normalize(to) * step;
                    Vector3 off = (Vector3)tr.Position - s.W.GetComponentRO<SimTransform>(s.Dog).Position.AsVector3;
                    float bearing = System.MathF.Atan2(off.Y, off.X);
                    if (h.Stage == (byte)AnimalHuntFromAirBehavior.Stage.Circle && !float.IsNaN(last)) turned += System.MathF.IEEERemainder(bearing - last, 2f * System.MathF.PI);
                    last = bearing;
                }
                return r;
            }

            Fly(3.0);
            Assert.Equal((0, (byte)AnimalHuntFromAirBehavior.Stage.Out), (told, h.Stage));   // far: nobody is told anything
            s.Sees(true);
            Fly(40.0);
            Assert.Equal((byte)AnimalHuntFromAirBehavior.Stage.Circle, h.Stage);
            Assert.Equal((1, 0), (told, held));
            Assert.True(turned > System.MathF.PI, $"counter-clockwise: {turned:0.0} rad");
            Assert.InRange(CruiseLegs.Flat(s.W.GetComponentRO<SimTransform>(s.Car).Position, new Vector3(20f, 10f, 0f)), 40f, 75f);
            s.W.GetComponentRW<Health>(s.Dog).Current = 0f;
            Fly(AnimalHuntFromAirBehavior.SettleSeconds + 30.0);
            Assert.Equal((1, 1), (told, held));
            Assert.Equal((byte)AnimalHuntFromAirBehavior.Stage.Down, h.Stage);
            Assert.Equal(new Vector3(home.X, home.Y, 0f), h.Steer);   // down to the ground under its pad: a landing, not a hover at the pad's height (12 m)
        }

        /// <summary>⭐⭐ <c>CE-13465</c> — the sniper shoots it when he SEES it, calm or not, holds when he does not, and is done when it is down. 🔴 Red-proofs: not designated ⇒ his weapon would hold at a neutral (📐 s6-buffalo) ·
        /// fired unseen.</summary>
        [Fact]
        public void CE13465_TheSniper_ShootsTheAnimalHeWasToldOf_WhenHeSeesIt()
        {
            var s = new Street(gores: true);
            s.W.AddComponent(s.Officer, new BehaviorState { InstanceId = 3, Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior });
            s.Attacks(false);   // it stands there, calm
            var b = new ShootAnimalBehavior.ShootAnimalState { Animal = s.Dog };
            NodeStatus Tick() { s.Clock(); return ShootAnimalBehavior.Shoot(ref b, s.Officer, s.W); }
            Assert.Equal(NodeStatus.Running, Tick());
            Assert.False(s.Shoots);
            s.Sees(true);
            Assert.Equal(NodeStatus.Running, Tick());
            Assert.True(s.Shoots);
            Assert.True(ForceLevels.IsOrdered(s.W, s.Officer, s.Dog));
            s.Sees(false);
            Tick();
            Assert.False(s.Shoots);
            s.W.GetComponentRW<Health>(s.Dog).Current = 0f;
            Assert.Equal(NodeStatus.Success, Tick());
        }

        private static unsafe PassengerBuffer Aboard(Entity man)
        {
            var b = new PassengerBuffer();
            b.Passengers[0] = man;
            return b;
        }

        /// <summary>⭐⭐ A shot animal is not reported as a wounded man; a man is. (The officer's partner would go and fetch it.)
        /// 🔴 Red-proof: the animal test dropped from <c>EmergencyDispatch.Noticed</c>.</summary>
        [Theory]
        [InlineData(true, 0)]
        [InlineData(false, 1)]
        public void CE13379_AShotAnimal_IsNotAWoundedMan(bool animal, int reported)
        {
            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<AnimalState>()) w.RegisterComponent<AnimalState>();
            if (!w.IsComponentTypeRegistered<InjuryThresholds>()) w.RegisterComponent<InjuryThresholds>();
            var down = w.CreateEntity();
            w.AddComponent(down, new SimTransform { Position = new Vector3(5f, 0f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(down, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            w.AddComponent(down, new Health { Current = 5f, Max = 100f });
            w.AddComponent(down, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            if (animal) w.AddComponent(down, new AnimalState());
            Assert.Equal(reported, EmergencyDispatch.WoundedHeNoticed(w, Entity.Null, Vector3.Zero, 20f));
        }

        /// <summary>⭐⭐ <c>CE-13425</c> — he HEARS it and does not see it: he goes to where he hears it, and at arm's length he deals with it, whichever way he looks. 📐 lc-showcase-dog-attack: bitten three
        /// times by a dog he never turned to. 🔴 Red-proofs: only the eyes asked ⇒ he goes on searching · the sound not followed ⇒ he walks to the reported place.</summary>
        [Fact]
        public unsafe void CE13425_HeHearsIt_GoesToTheSound_AndAtArmsLengthHeDealsWithIt()
        {
            var s = new Street();
            if (!s.W.IsComponentTypeRegistered<TargetMemory>()) s.W.RegisterComponent<TargetMemory>();
            s.W.GetComponentRW<SimTransform>(s.Dog).Position = new Vector3(0f, 25f, 0f);   // reported at (30, 0)
            var m = new TargetMemory { Count = 1 };
            m.EntityIds[0] = (long)s.Dog.PackedValue; m.PositionsX[0] = 0f; m.PositionsY[0] = 25f; m.Modalities[0] = (byte)SensorModality.Acoustic;
            s.W.AddComponent(s.Officer, m);
            s.Run(1.0);
            Assert.Equal((byte)Phase.Search, s.S.Phase);
            Assert.True(s.S.WalkTo.Y > 20f && s.S.WalkTo.X < 5f, $"to the sound: {s.S.WalkTo}");
            Assert.False(s.Shoots);
            s.W.GetComponentRW<SimTransform>(s.Officer).Position = new Vector3(0f, 23f, 0f);
            s.Run(1.0);
            Assert.Equal((byte)Phase.Deal, s.S.Phase);
            Assert.False(s.Shoots, "he does not see it yet");
            Assert.True(s.S.Walking == 1 && Vector3.Distance(s.S.WalkTo, new Vector3(0f, 25f, 0f)) < 0.5f, $"up to it: {s.S.WalkTo}");
            s.Sees(true);
            s.Run(1.0);
            Assert.True(s.Shoots);
        }

        /// <summary>⭐⭐ <c>CE-13425</c> — a stand in a park is driven to over the scene's place on the ROAD, one beside a road directly. 🔴 Red-proof: always the stand ⇒ the first row (📐 round the
        /// block for four minutes).</summary>
        [Theory]
        [InlineData(90f, true)]
        [InlineData(5f, false)]
        public void CE13425_AStandOffTheRoad_IsReachedOverTheRoad(float off, bool overTheRoad)
        {
            using var w = new EntityRepository();
            var b = new CarKinem.Road.RoadNetworkBuilder();
            b.AddNode(new Vector2(0f, 0f)); b.AddNode(new Vector2(200f, 0f));
            b.AddSegment(new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(200f, 0f), new Vector2(100f, 0f), startNodeIdx: 0, endNodeIdx: 1);
            w.SetSingletonManaged(new CarKinem.Road.RoadNetworkHolder(b.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10), takeOwnership: true));
            var picture = new Fdp.Toolkit.Squad.Command.IncidentPicture { HasRvp = 1, Rvp = new Vector3(20f, 0f, 0f) };
            var stand = new Vector3(100f, off, 0f);
            Assert.Equal(overTheRoad ? picture.Rvp : stand, IncidentScene.FirstStop(w, in picture, stand));
        }

        /// <summary>⭐ He never sees it: he looks where it was reported and round it, and gives up in the end. 🔴 Red-proof: the time limit dropped ⇒ he looks for ever.</summary>
        [Fact]
        public void CE13379_HeNeverSeesIt_HeLooksAndGivesUp()
        {
            var s = new Street();
            s.Run(AnimalControlBehavior.SearchSeconds - 5.0);
            Assert.Equal((byte)Phase.Search, s.S.Phase);
            Assert.False(s.Shoots);
            s.Run(10.0);
            Assert.Equal((byte)Phase.Board, s.S.Phase);
        }
    }
}
