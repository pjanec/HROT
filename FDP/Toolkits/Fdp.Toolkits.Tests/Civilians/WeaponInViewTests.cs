using System;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tests.Combat;
using Fdp.Toolkit.Tests.Utility;
using Fdp.Toolkit.Creatures;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Civilians.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13380</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §11) — the fifth source of a civilian's fear: a weapon he SEES.
    /// 🔴 Red-proofs (compiling mutations): the uniform not asked ⇒ the policeman and the soldier frighten · the weapon not judged ⇒ the unarmed man frightens · added up, not a level ⇒ the minute's look panics him ·
    /// the posture's target not read ⇒ "aimed at him" is only "aimed".
    /// </summary>
    [Collection(ArmamentCounterCollection.Name)]
    public sealed class WeaponInViewTests : IDisposable
    {
        private const long Rifleman = 9301, PistolMan = 9302, Unarmed = 9303, Bullet = 9390;
        private readonly UtilityTestWorld _world = new();
        private readonly CivilianFearSystem _system = new();
        private EntityRepository W => _world.Repo;

        public WeaponInViewTests()
        {
            void Reg<T>() where T : unmanaged { if (!W.IsComponentTypeRegistered<T>()) W.RegisterComponent<T>(); }
            Reg<EntityInfo>(); Reg<CivilianState>(); Reg<Creatures.Fear>(); Reg<Home>(); Reg<GroupMember>(); Reg<Creatures.Demeanour>(); Reg<ActiveSensorTracks>(); Reg<WeaponPosture>(); Reg<VehicleParams>(); Reg<Custody>();
            if (!W.Bus.IsRegistered<SoundContactEvent>()) W.Bus.Register<SoundContactEvent>();
            static Fdp.Interfaces.TkbTemplate T(string n, long t, params WeaponMountDto[] m)
            {
                var x = new Fdp.Interfaces.TkbTemplate(n, t);
                if (m.Length > 0) { var s = new WeaponSuiteDto(); foreach (var k in m) s.Mounts.Add(k); x.AddDescriptor(s); }
                return x;
            }
            _world.UseTkb(
                T("Rifleman", Rifleman, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)Bullet }),
                T("Man with a pistol", PistolMan, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)Bullet, Appearance = new ItemAppearanceDto { Look = ItemLook.Pistol } }),
                T("Unarmed", Unarmed), T("Bullet", Bullet));
        }

        public void Dispose() => _world.Dispose();

        private static DISEntityType Dis(byte category) => new() { Kind = 3, Domain = 1, Category = category };

        private Entity Man(long type, byte dis, ForceId side, Vector3 at)
        {
            var e = W.CreateEntity();
            W.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            W.AddComponent(e, new Health { Current = 100, Max = 100 });
            W.AddComponent(e, new EntityInfo { ForceId = side });
            W.AddComponent(e, new VehicleParams { Class = VehicleClass.Pedestrian });
            if (type != Unarmed) W.AddComponent(e, new WeaponState { Ammo = 10, MaxAmmo = 10 });
            W.AddComponent(e, new WeaponPosture());
            _world.SetType(e, type);
            W.SetDisType(e, Dis(dis));
            return e;
        }

        /// <summary>A civilian who is (or is not) one of the fearful, looking at <paramref name="man"/>.</summary>
        private unsafe Entity Looks(Entity man, bool fearful = false)
        {
            Entity e;
            do e = W.CreateEntity(); while (WeaponInView.Fearful(e) != fearful);
            W.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            W.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            W.SetDisType(e, Dis(DisCodes.LifeFormCategory.Civilian));
            CivilianMind.Ensure(W, e);
            var t = new ActiveSensorTracks { Count = 1 };
            t.EntityIds[0] = (long)man.PackedValue;
            t.Modalities[0] = (byte)SensorModality.Visual;
            W.AddComponent(e, t);
            return e;
        }

        private void Run(double seconds)
        {
            for (double t = 0; t < seconds; t += 0.05)
            {
                W.SetSimulationTime(W.SimulationTime + 0.05f);
                W.Bus.SwapBuffers();
                _system.Execute(W, 0.05f);
            }
        }

        private Creatures.Fear Fear(Entity e) => W.GetComponentRO<Creatures.Fear>(e);

        /// <summary>Who frightens: a hostile man, and anyone in civilian clothes, with a weapon in view. ⛔ Not a policeman, not a soldier who is not hostile, not an unarmed man: the calm street stays calm.</summary>
        [Theory]
        [InlineData(Rifleman, DisCodes.LifeFormCategory.Army, ForceId.Hostile, true)]
        [InlineData(PistolMan, DisCodes.LifeFormCategory.Civilian, ForceId.Hostile, true)]
        [InlineData(PistolMan, DisCodes.LifeFormCategory.Civilian, ForceId.Neutral, true)]
        [InlineData(PistolMan, DisCodes.LifeFormCategory.LawEnforcement, ForceId.Friend, false)]
        [InlineData(PistolMan, DisCodes.LifeFormCategory.LawEnforcement, ForceId.Neutral, false)]
        [InlineData(PistolMan, DisCodes.LifeFormCategory.LawEnforcement, ForceId.Hostile, false)]
        [InlineData(Rifleman, DisCodes.LifeFormCategory.Army, ForceId.Friend, false)]
        [InlineData(Unarmed, DisCodes.LifeFormCategory.Civilian, ForceId.Hostile, false)]
        public void CE13380_AWeaponInView_Frightens_ButNeverAUniform(long type, byte dis, ForceId side, bool frightens)
        {
            var man = Man(type, dis, side, new Vector3(15f, 0f, 0f));
            var she = Looks(man);
            Run(1.0);
            Assert.Equal(frightens, Fear(she).Value > 0f);
            Assert.Equal(frightens, WeaponInView.Now(W, she));
            if (!frightens) return;
            Assert.Equal(new Vector3(15f, 0f, 0f), (Vector3)Fear(she).FrightFrom);
            Run(60.0);
            Assert.InRange(Fear(she).Value, WeaponInView.CarriedLevel - 0.05f, WeaponInView.CarriedLevel);   // a level: a minute of it is no worse
        }

        /// <summary>How much: carried · near a fearful one · aimed at somebody else · aimed at him; and it is over once he no longer sees it.</summary>
        [Fact]
        public void CE13380_ItGrowsWithTheThreat_AndEndsOutOfSight()
        {
            var man = Man(PistolMan, DisCodes.LifeFormCategory.Civilian, ForceId.Hostile, new Vector3(6f, 0f, 0f));
            var steady = Looks(man);
            var fearful = Looks(man, fearful: true);
            Run(0.5);
            Assert.InRange(Fear(steady).Value, 0.2f, WeaponInView.CarriedLevel);
            Assert.InRange(Fear(fearful).Value, 0.6f, WeaponInView.FearfulLevel);
            W.GetComponentRW<WeaponPosture>(man) = new WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = fearful };
            Run(0.5);
            Assert.InRange(Fear(steady).Value, 0.35f, WeaponInView.AimedLevel);
            Assert.False(WeaponInView.Now(W, steady, WeaponInView.AimedAtHim));
            Assert.InRange(Fear(fearful).Value, 0.85f, WeaponInView.AimedAtHimLevel);
            Assert.True(WeaponInView.Now(W, fearful, WeaponInView.AimedAtHim));
            W.GetComponentRW<ActiveSensorTracks>(steady).Count = 0;
            Run(1.5);
            Assert.False(WeaponInView.Now(W, steady));
            Run(10.0);
            Assert.Equal(0f, Fear(steady).Value);
        }

        /// <summary>A blast he has just heard stays what he is afraid of, and where it came from. 🔴 Red-proof: the sound's precedence dropped ⇒ he "heard" the bomb where the man stands.</summary>
        [Fact]
        public void CE13380_ABlastHeardJustNow_StaysTheFright()
        {
            var she = Looks(Man(PistolMan, DisCodes.LifeFormCategory.Civilian, ForceId.Hostile, new Vector3(15f, 0f, 0f)));
            W.Bus.Publish(new SoundContactEvent { Observer = she, X = 60f, Y = 0f, SourceClass = (byte)SoundSourceClass.Explosion });
            Run(1.0);
            Assert.Equal(60f, Fear(she).FrightFrom.X, 1);
            Assert.False(WeaponInView.Now(W, she));
        }

        /// <summary>Every civilian looks 4 times a second whatever the frame, and a steady second of it allocates nothing.</summary>
        [Fact]
        public void CE13380_FourLooksASecond_AndNoAllocation()
        {
            foreach (double dt in new[] { 0.016, 0.05, 0.1, 0.3 })
                for (int k = 0; k < 4; k++)
                {
                    var e = W.CreateEntity();
                    int n = 0, frames = (int)(10.0 / dt);
                    for (int i = 1; i <= frames; i++) if (WeaponInView.Due(e, 100.0 + i * dt, dt)) n++;
                    Assert.InRange(n, dt > 0.25 ? frames : 38, dt > 0.25 ? frames : 41);
                }
            var man = Man(PistolMan, DisCodes.LifeFormCategory.Civilian, ForceId.Hostile, new Vector3(15f, 0f, 0f));
            Looks(man); Looks(man, fearful: true);
            Run(2.0);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40; i++) _system.Execute(W, 0.3f);
            long after = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(after <= 40 * BaselinePerRun(), $"{after} B in 40 runs");
        }

        // what the system's other passes (their queries) allocate per run with no weapon in view at all
        private long BaselinePerRun()
        {
            foreach (var e in W.Query().With<ActiveSensorTracks>().Build()) W.GetComponentRW<ActiveSensorTracks>(e).Count = 0;
            _system.Execute(W, 0.3f);
            long b = GC.GetAllocatedBytesForCurrentThread();
            _system.Execute(W, 0.3f);
            return GC.GetAllocatedBytesForCurrentThread() - b;
        }
    }
}
