using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Behavior.Components;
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

            public void Run(double seconds)
            {
                for (int i = 0; i < (int)(seconds * 10); i++)
                {
                    T += 0.1;
                    W.SetSingleton(new GlobalTime { TotalTime = T, DeltaTime = 0.1f, TimeScale = 1f });
                    W.SetSimulationTime((float)T);
                    AnimalControlBehavior.Tick(ref P, ref S, Officer, W);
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

        /// <summary>⭐⭐ A calm BUFFALO is not left loose: he goes up to it, does not shoot it while it is calm, shoots when it turns on him, and gives the hunt up in the end. 📐 s6-buffalo: watched 20 s and left.
        /// 🔴 Red-proof: <c>Gores</c> not asked ⇒ he is back in his car.</summary>
        [Fact]
        public void CE13379_ACalmBuffalo_IsGoneAfter_ShotOnlyWhenItIsDangerous()
        {
            var s = new Street(gores: true);
            s.Run(0.5);
            s.Attacks(false); s.Sees(true);
            s.Run(AnimalControlBehavior.WatchSeconds + 10.0);
            Assert.Equal((byte)Phase.Deal, s.S.Phase);
            Assert.Equal(1, s.S.Walking);   // 30 m off: he walks up to it
            Assert.False(s.Shoots);
            s.Attacks(true);
            s.Run(1.0);
            Assert.True(s.Shoots);
            s.Attacks(false);
            s.Run(AnimalControlBehavior.HuntSeconds);
            Assert.Equal((byte)Phase.Board, s.S.Phase);
        }

        /// <summary>⭐⭐ A shot animal is not reported as a wounded man; a man is. 📐 s6-buffalo: the buffalo down, the call became a MAJOR incident and the car left without the officer.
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
