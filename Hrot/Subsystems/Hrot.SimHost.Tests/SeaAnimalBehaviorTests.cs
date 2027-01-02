using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13481</c> (docs/designs/animals/DESIGN_Sea_Animals.md SA-3…SA-5) — what an animal in the water decides; the whole stories are the <c>sa-*</c> scenarios.</summary>
    public sealed class SeaAnimalBehaviorTests : IDisposable
    {
        private const string Sea = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,400,600],"groundZ":0},"features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":6,"label":"sea 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[0,400],[0,0]]]}}]}
            """;

        private readonly EntityRepository _w = new();
        private double _t = 10;

        public SeaAnimalBehaviorTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<Locomotion>(); _w.RegisterComponent<AnimalState>(); _w.RegisterComponent<StanceStatus>();
            _w.RegisterComponent<Health>(); _w.RegisterComponent<LocomotionChannel>();
            _w.RegisterManagedComponent<TerrainWorld>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(Sea));
            if (!_w.Bus.IsRegistered<DamageAssessedEvent>()) _w.Bus.Register<DamageAssessedEvent>();
            Time(0);
        }

        public void Dispose() => _w.Dispose();
        private void Time(double dt) { _t += dt; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t, DeltaTime = 1f / 60f, TimeScale = 1f }); }

        private Entity At(Vector3 p, float yaw = 0f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = p, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            _w.AddComponent(e, new SimVelocity()); _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            return e;
        }

        private Entity Animal(Vector3 p, float yaw = 0f) { var e = At(p, yaw); _w.AddComponent(e, new AnimalState()); _w.AddComponent(e, new LocomotionChannel()); return e; }
        private Entity Swimmer(Vector3 p, float yaw = 0f) { var e = At(p, yaw); _w.AddComponent(e, new StanceStatus { Swimming = 1 }); return e; }
        private Entity Boat(Vector3 p, float speed) { var e = At(p); _w.AddComponent(e, new Locomotion { Class = LocomotionClass.Surface }); _w.SetComponent(e, new SimVelocity { Linear = new Vector3(speed, 0f, 0f) }); return e; }

        private static SeaAnimalBehavior.SeaParams Params(bool shark, float attack = 1f) => new() { RangeM = 60f, TravelMps = shark ? 1.8f : 4f, NoticeM = 70f, AttackChance = attack, Shark = (byte)(shark ? 1 : 0) };
        private unsafe Vector3 Goal(Entity e) { ref var c = ref _w.GetComponentRW<LocomotionChannel>(e); fixed (byte* b = c.Params) return ((MoveToParams*)b)->Destination; }

        /// <summary>🔴 Red-proof: the speed of the boat not asked ⇒ the dolphin rides one that lies still.</summary>
        [Theory]
        [InlineData(false, 6f, AnimalMode.BowRide)]
        [InlineData(false, 0f, AnimalMode.Curious)]
        [InlineData(true, 0f, AnimalMode.Circling)]
        [InlineData(true, 6f, AnimalMode.Calm)]
        public void CE13481_WhatABoatMakesItDo(bool shark, float boatSpeed, AnimalMode wants)
        {
            var a = Animal(new Vector3(200, 200, 5.3f)); Boat(new Vector3(230, 200, 6f), boatSpeed);
            var p = Params(shark); var ws = new SeaAnimalBehavior.SeaState();
            SeaAnimalBehavior.Cruise(ref p, ref ws, a, _w);
            Assert.Equal(wants, ws.Wants);
        }

        [Theory]
        [InlineData(1f, AnimalMode.Stalking)]
        [InlineData(0f, AnimalMode.Calm)]
        public void CE13481_ASwimmerInReach_IsStalked_OrNot(float chance, AnimalMode wants)
        {
            var a = Animal(new Vector3(200, 200, 5.3f)); Swimmer(new Vector3(230, 200, 6f));
            var p = Params(true, chance); var ws = new SeaAnimalBehavior.SeaState();
            SeaAnimalBehavior.Cruise(ref p, ref ws, a, _w);
            Assert.Equal(wants, ws.Wants);
        }

        /// <summary>⭐ SA-4 — it runs at him only from behind and with its nose on him; before his eyes it goes round. 🔴 Red-proof: its heading not asked ⇒ it lunges past him.</summary>
        [Theory]
        [InlineData(190f, 0f, AnimalMode.Lunge)]                 // behind him (he looks east), nose on him
        [InlineData(190f, 1.57f, AnimalMode.Stalking)]           // behind him, looking past
        [InlineData(210f, 3.14159f, AnimalMode.Stalking)]        // before his eyes
        public void CE13481_ItLungesFromBehindOnly(float x, float yaw, AnimalMode wants)
        {
            var a = Animal(new Vector3(x, 200, 3f), yaw); var man = Swimmer(new Vector3(200, 200, 6f));
            var p = Params(true); var ws = new SeaAnimalBehavior.SeaState { Who = man };
            SeaAnimalBehavior.Stalk(ref p, ref ws, a, _w);
            Assert.Equal(wants, ws.Wants);
            Assert.NotEqual(0, (int)(_w.GetComponentRO<AnimalState>(a).Flags & AnimalFlags.Dangerous));
            if (wants == AnimalMode.Stalking) Assert.InRange(Goal(a).Z, 2.9f, 3.1f);   // 3 m under
        }

        [Fact]
        public void CE13481_ItBitesOnce_ThenGoes()
        {
            var a = Animal(new Vector3(199, 200, 5.6f)); var man = Swimmer(new Vector3(200, 200, 6f));
            var p = Params(true); var ws = new SeaAnimalBehavior.SeaState { Who = man };
            SeaAnimalBehavior.Lunge(ref p, ref ws, a, _w);
            Assert.Equal(AnimalMode.Retreat, ws.Wants);
            Assert.Equal(1, ws.Bitten);
        }

        /// <summary>⭐ SA-5 — frightened out of his depth he makes for the nearest shore (here the north one, y 400), and only there is he done. 🔴 Red-proof: the swimmer not asked ⇒ he cowers in the water.</summary>
        [Fact]
        public void CE13481_AFrightenedSwimmer_MakesForTheShore()
        {
            _w.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>(); _w.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();
            var man = Swimmer(new Vector3(200, 340, 6f)); _w.AddComponent(man, new LocomotionChannel()); _w.AddComponent(man, new Fdp.Toolkit.Civilians.CivilianState());
            _w.AddComponent(man, new Fdp.Toolkit.Creatures.Fear { Value = 0.9f, HasFrightFrom = 1, FrightFrom = new Vector3(200, 320, 6f) });
            var p = CivilianBehavior.Defaults(); var ws = new CivilianBehavior.PanicState();
            CivilianBehavior.Panic(ref p, ref ws, man, _w);
            Assert.True(CivilianBehavior.MakesForTheShore(ref p, ref ws, man, _w));
            CivilianBehavior.SwimAshore(ref p, ref ws, man, _w);
            Assert.InRange(Goal(man).Y, 401f, 415f);
            Assert.False(CivilianBehavior.OutOfTheWater(ref p, ref ws, man, _w));
            _w.GetComponentRW<LocomotionChannel>(man).Status = Fbt.NodeStatus.Success;
            CivilianBehavior.SwimAshore(ref p, ref ws, man, _w);
            Assert.True(CivilianBehavior.OutOfTheWater(ref p, ref ws, man, _w));
        }
    }
}
