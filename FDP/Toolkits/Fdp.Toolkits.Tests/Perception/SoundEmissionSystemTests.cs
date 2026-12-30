using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Perception.Signatures;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3062</c> — what an entity sounds like right now (R-205: "Moving entity also makes sound"):
    /// docs/DESIGN_Thermal_And_Acoustic_Sensing.md §6 B–C.
    /// </summary>
    public class SoundEmissionSystemTests
    {
        private static (EntityRepository w, Entity e) World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<AcousticEmitter>();
            w.RegisterEvent<WeaponFireNotification>();
            w.RegisterEvent<DetonationNotification>();
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(5f, 6f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(e, new AcousticEmitter
            {
                MovingAudibleRange = 200f, ReferenceSpeed = 10f, FiringAudibleRange = 800f, DetonationAudibleRange = 1000f,
            });
            return (w, e);
        }

        private static void Step(EntityRepository w, SoundEmissionSystem s, float dt = 0.1f)
        {
            s.Execute(w, dt);
            w.Bus.SwapBuffers();
        }

        private static void At(EntityRepository w, double t) => w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });

        /// <summary>
        /// ⭐⭐ <c>CE-3315</c> (restore design §1k) — the system keeps the world's count of sounds (<see cref="SoundTimeline"/>, which a checkpoint
        /// carries) and, when the world is PUT BACK, numbers on from it: a carried count from the restored moment wins; a count newer than the
        /// restored clock (a dry run puts no singleton back) gives way to what the ring had made before it. 🔴 Red-proof: drop the restore
        /// branch ⇒ the ring numbers on from 3 (the abandoned future's) — and in a fresh process from 0.
        /// </summary>
        [Fact]
        public void CE3315_AWorldPutBack_NumbersItsNextSoundWhereTheRestoredWorldStood()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            for (int i = 1; i <= 3; i++) { At(w, i); w.Bus.Publish(new WeaponFireNotification { Shooter = e }); w.Bus.SwapBuffers(); Step(w, s); }
            var ring = SoundEmissionRing.Of(w);
            Assert.Equal(3, ring.Places);
            Assert.Equal(3, w.GetSingleton<SoundTimeline>().Places);           // the world keeps the count beside the ring

            // a checkpoint restore at 1.5 s: the keyframe brought back the count of that moment
            w.SetSingletonUnmanaged(new SoundTimeline { Places = 1, At = (SimInstant)1.0 });
            At(w, 1.5);
            Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(w);
            Step(w, s);
            Assert.Equal(1, ring.Places);                                        // numbers on from 1, the abandoned 2 and 3 left behind

            // a dry-run exit at 1.2 s: no singleton put back — the count (1, at 1.0) is still the restored moment's; then one that is not
            At(w, 2.0); w.Bus.Publish(new WeaponFireNotification { Shooter = e }); w.Bus.SwapBuffers(); Step(w, s);
            Assert.Equal(2, w.GetSingleton<SoundTimeline>().Places);
            At(w, 1.8);                                                         // the world goes back to 1.8 s; the count says 2 at 2.0 s
            Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(w);
            Step(w, s);
            Assert.Equal(1, ring.Places);                                        // ⇒ the ring's own count before 1.8 s (place 1)
        }

        /// <summary>⭐ <c>CE-3063</c> (R-207) — the TKB authors what each sound sounds LIKE; a detonation with no class is an explosion.</summary>
        [Fact]
        public void TheTkbAuthorsTheSourceClass_AndADetonationDefaultsToAnExplosion_CE3063()
        {
            var w = new EntityRepository();
            w.RegisterComponent<AcousticEmitter>();
            var e = w.CreateEntity();
            var template = new Fdp.Interfaces.TkbTemplate("Tank", 3063);
            template.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.SignaturesDto
            {
                Acoustic = new Fdp.Toolkit.Tkb.Domain.AcousticSignatureDto
                {
                    MovingAudibleRange = 400f,
                    MovingClass = Fdp.Toolkit.Tkb.Domain.SoundSourceClass.TrackedEngine,
                    FiringClass = Fdp.Toolkit.Tkb.Domain.SoundSourceClass.HeavyWeapon,
                },
            });
            new SignatureTkbTranslator().Inject(w, e, template);

            var a = w.GetComponentRO<AcousticEmitter>(e);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.TrackedEngine, a.MovingClass);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.HeavyWeapon, a.FiringClass);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion, a.DetonationClass);
        }

        [Fact]
        public void Movement_CarriesInProportionToSpeed_AndStillIsSilent()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            Step(w, s);
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).CurrentMovingRange);

            ref var t = ref w.GetComponentRW<SimTransform>(e);
            t.Position += new Vector3(0.5f, 0f, 0f);                 // 5 m/s = half the reference speed
            Step(w, s);
            Assert.Equal(100f, w.GetComponentRO<AcousticEmitter>(e).CurrentMovingRange, 2);

            Step(w, s);                                               // stopped
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).CurrentMovingRange);
        }

        [Fact]
        public void AShot_StaysAudibleBriefly_FromWhereItWasFired()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            w.Bus.Publish(new WeaponFireNotification { Shooter = e });
            w.Bus.SwapBuffers();
            Step(w, s);
            var a = w.GetComponentRO<AcousticEmitter>(e);
            Assert.Equal(SoundEmissionSystem.SoundLingerSeconds, a.ShotTimeLeft, 3);
            Assert.Equal(5f, a.ShotX);
            for (int i = 0; i < 6; i++) Step(w, s);                  // 0.6 s later
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).ShotTimeLeft);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-9, R-3100) — an ARROW's shot (a munition whose warhead says <c>Silent</c>) is SILENT to the AI: no timer, no emission in the ring — while the SAME man's
        /// rifle shot, fired next, is heard as ever (the flag is per MUNITION). 🔴 Red-proof: the <c>IsSilent</c> skip removed ⇒ the arrow is heard ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_AnArrowsShot_IsSilent_TheSameMansRifleShotIsStillHeard()
        {
            const long Arrow = 9066, Rifle = 9001;
            var (w, e) = World();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var arrow = new Fdp.Interfaces.TkbTemplate("arrow", Arrow);
            arrow.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Kinetic, Indirect = true, Silent = true });
            db.Register(arrow);
            var rifle = new Fdp.Interfaces.TkbTemplate("ball", Rifle);
            rifle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Kinetic });
            db.Register(rifle);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var s = new SoundEmissionSystem();
            var ring = SoundEmissionRing.Of(w);

            w.Bus.Publish(new WeaponFireNotification { Shooter = e, AmmoGuid = Arrow });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).ShotTimeLeft);
            Assert.Equal(0, ring.Places);                                        // no shot sound for the AI's ring
            Assert.True(Fdp.Toolkit.Combat.Munitions.IsSilent(w, Arrow));
            Assert.False(Fdp.Toolkit.Combat.Munitions.IsSilent(w, Rifle));

            w.Bus.Publish(new WeaponFireNotification { Shooter = e, AmmoGuid = Rifle });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.True(w.GetComponentRO<AcousticEmitter>(e).ShotTimeLeft > 0f);   // the rifle from the same man is loud
            Assert.Equal(1, ring.Places);
        }

        /// <summary>⭐ <c>CE-3802</c> — ONE HE hit on a vehicle is ONE detonation heard, however many parts inside it met. 🔴 Red-proof: the skip dropped ⇒ three.</summary>
        [Fact]
        public void CE3802_OneHit_WithPartsMetInside_IsHeardOnce()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            var ring = SoundEmissionRing.Of(w);
            At(w, 1.0);
            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 1f, Ammo = 7 });
            for (int i = 0; i < 2; i++) w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 1f, Ammo = 7, HasBodyPart = DetonationNotification.OnInnerPart });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(1, ring.Places);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4635</c> (DESIGN_Flame_Weapons §6; ui NOTE flamethrower sound) — a flame burst is ONE continuous roar: the fuel shots come 10 a
        /// second, the ring hears the burst once a second (<see cref="SoundEmissionSystem.FlameRoarSeconds"/>) while it lasts, in the shooter's own
        /// firing class. A rifle's shots are still heard one by one. 🔴 Red-proof: the roar gate removed ⇒ 20 sounds in 2 s ⇒ red.
        /// </summary>
        [Fact]
        public void CE4635_AFlameBurst_IsHeardOnceASecond_NotOncePerFuelShot()
        {
            const long FlameMan = 9070, Rifleman = 9071;
            var (w, e) = World();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            foreach (var (id, cat) in new[] { (FlameMan, Fdp.Toolkit.Tkb.Domain.WeaponCategory.Flamethrower), (Rifleman, Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms) })
            {
                var t = new Fdp.Interfaces.TkbTemplate("t" + id, id);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = cat } } });
                db.Register(t);
            }
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)FlameMan });
            ref var a0 = ref w.GetComponentRW<AcousticEmitter>(e);
            a0.FiringClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Flame;
            var s = new SoundEmissionSystem();
            var ring = SoundEmissionRing.Of(w);

            for (int i = 1; i <= 20; i++)   // 2 s of flame: a fuel shot every 0.1 s
            {
                At(w, i * 0.1);
                w.Bus.Publish(new WeaponFireNotification { Shooter = e });
                w.Bus.SwapBuffers();
                Step(w, s);
            }
            Assert.Equal(2, ring.Places);                                          // a roar at the start, one a second on
            Assert.True(w.GetComponentRO<AcousticEmitter>(e).ShotTimeLeft > 0f);   // the hearing gizmo still shows the burst going on

            var r = w.CreateEntity();   // a rifleman beside him: each shot is a crack of its own
            w.AddComponent(r, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(r, new AcousticEmitter { FiringAudibleRange = 400f });
            w.AddComponent(r, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Rifleman });
            for (int i = 21; i <= 25; i++)
            {
                At(w, i * 0.1);
                w.Bus.Publish(new WeaponFireNotification { Shooter = r });
                w.Bus.SwapBuffers();
                Step(w, s);
            }
            Assert.Equal(7, ring.Places);
        }

        /// <summary>⭐ Q94 A-2 (R-3018) — a shot the muscle REFUSED never flew: nobody hears it. ✅ Red-proof: the <c>Fired</c> skip removed ⇒
        /// the refused shot is heard ⇒ red.</summary>
        [Fact]
        public void Q94_ARefusedShot_IsNotHeard()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            w.Bus.Publish(new WeaponFireNotification { Shooter = e, Refusal = Fdp.Toolkit.Combat.FireRefusal.Masked });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).ShotTimeLeft);
        }

        /// <summary>⭐ <c>CE-2628</c> (Living City SD-2) — a CHARGE's burst: its "shooter" (the man who carries it or set it off) states no burst,
        /// so the munition's own carry is heard, an Explosion where it burst; a munition that states none stays silent, and a shooter that
        /// states a burst keeps it (CE-3278, no second sound). 🔴 Red-proof: drop the munition fallback ⇒ the ring stays empty.</summary>
        [Fact]
        public void CE2628_AChargeBurst_IsHeard_FromItsMunition_WhenNoLauncherCarriesIt()
        {
            var (w, e) = World();
            w.GetComponentRW<AcousticEmitter>(e).DetonationAudibleRange = 0f;   // a man: footsteps, no burst
            const long Charge = 6043, Ball = 1;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var charge = new Fdp.Interfaces.TkbTemplate("charge", Charge);
            charge.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.SignaturesDto { Acoustic = new Fdp.Toolkit.Tkb.Domain.AcousticSignatureDto { DetonationAudibleRange = 6000f } });
            db.Register(charge);
            db.Register(new Fdp.Interfaces.TkbTemplate("ball", Ball));
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var s = new SoundEmissionSystem();
            var ring = SoundEmissionRing.Of(w);

            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 300f, HitY = 40f, Ammo = Ball });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(0, ring.Places);                                        // a round with no burst of its own: silent

            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 300f, HitY = 40f, Ammo = Charge });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(1, ring.Places);
            Assert.True(ring.TryGetAtPlace(1, out var heard));
            Assert.Equal((byte)SoundKind.Detonation, heard.Kind);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion, heard.Class);
            Assert.Equal(6000f, heard.Carry);
            Assert.Equal(new Vector3(300f, 40f, 0f), heard.At);

            w.GetComponentRW<AcousticEmitter>(e).DetonationAudibleRange = 1000f;   // a launcher that states its burst keeps it
            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 300f, HitY = 40f, Ammo = Charge });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(2, ring.Places);
            Assert.True(ring.TryGetAtPlace(2, out var launcher));
            Assert.Equal(1000f, launcher.Carry);
        }

        /// <summary>⭐ <c>CE-2631</c> — a burst that is no blast (tear gas, smoke, a baton round, water) makes no Explosion in the ring, though its launcher
        /// states a burst for its rounds; a high-explosive round from the same launcher still does. 🔴 Red-proof: drop <c>NoBlast</c> ⇒ the gas canister
        /// is an Explosion (📌 ua-armed-gas-throwback: the rioter dropped flat at it).</summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WarheadKind.Irritant, 0)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke, 0)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WarheadKind.Blunt, 0)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, 1)]
        public void CE2631_ABurstThatIsNoBlast_IsNoExplosion(Fdp.Toolkit.Tkb.Domain.WarheadKind kind, int heard)
        {
            var (w, e) = World();
            const long Round = 9001;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var round = new Fdp.Interfaces.TkbTemplate("round", Round);
            round.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = kind });
            db.Register(round);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var s = new SoundEmissionSystem();
            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 30f, Ammo = Round });
            w.Bus.SwapBuffers();
            Step(w, s);
            Assert.Equal(heard, SoundEmissionRing.Of(w).Places);
        }

        [Fact]
        public void ADetonation_IsHeardWhereItBurst()
        {
            var (w, e) = World();
            var s = new SoundEmissionSystem();
            w.Bus.Publish(new DetonationNotification { Shooter = e, HitX = 300f, HitY = 40f, HitZ = 1f });
            w.Bus.SwapBuffers();
            Step(w, s);
            var a = w.GetComponentRO<AcousticEmitter>(e);
            Assert.True(a.DetonationTimeLeft > 0f);
            Assert.Equal(300f, a.DetonationX);
            Assert.Equal(40f, a.DetonationY);
        }
    
        /// <summary>⭐ M7 (DESIGN_FPV_Drone §2, §5) — a flyer is heard at its full moving range while AIRBORNE, even hovering (a source
        /// below the audible speed was silent); once down (Airborne 0) the speed rule applies again.</summary>
        [Fact]
        public void M7_AHoveringDrone_IsHeard_AsRotor()
        {
            var (w, e) = World();
            w.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            w.AddComponent(e, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });
            var s = new SoundEmissionSystem();
            Step(w, s); Step(w, s);   // not moving
            Assert.Equal(200f, w.GetComponentRO<AcousticEmitter>(e).CurrentMovingRange);

            w.SetComponent(e, new Fdp.Toolkit.Motion.FlightState { Airborne = 0 });
            Step(w, s);
            Assert.Equal(0f, w.GetComponentRO<AcousticEmitter>(e).CurrentMovingRange);
            Assert.Equal((byte)7, (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Rotor);
        }

        // A closed 10 x 8 m room at (20,20); its one door ("front", 1.2 m) in the south wall, centre (25, 20).
        private const string OneDoorRoom = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,60,60],"groundZ":0},"features":[
              {"type":"Feature","properties":{"kind":"building","label":"R","doors":{"front":"closed"},"building":{
                 "footprint":[[0,0],[10,0],[10,8],[0,8]],
                 "storeys":[{"height":3,"walls":[
                      {"from":[0,0],"to":[10,0],"openings":[{"kind":"door","at":4.4,"width":1.2,"doorId":"front"}]},
                      {"from":[10,0],"to":[10,8]},{"from":[10,8],"to":[0,8]},{"from":[0,8],"to":[0,0]}]}]}},
               "geometry":{"type":"Point","coordinates":[20,20]}}]}
            """;

        /// <summary>
        /// ⭐ AQ104 E ③ (R-2079; Sensing §8.8) — a door makes a sound where it is, on every node, from its REPLICATED state: the first
        /// sight records it (no bang), opening it makes a 15 m Movement sound at the doorway of the side of the man standing at it, a
        /// lock 5 m, a breach 40 m; nothing while it stays put. ✅ Red-proof: the <c>HearDoors</c> call removed from
        /// <c>SoundEmissionSystem.Execute</c> ⇒ no ring entry ⇒ red.
        /// </summary>
        [Fact]
        public void AQ104E_ADoorOpened_ShutAndBroken_IsHeard_AtTheDoorway_OfTheSideOfTheManAtIt()
        {
            var (w, _) = World();
            w.RegisterComponent<EntityInfo>();
            w.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            w.RegisterComponent<DoorHeard>();
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(OneDoorRoom, "range"));
            var door = w.CreateEntity();
            w.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Closed });
            w.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = "range/R/front" });
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(25f, 18.8f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(man, new EntityInfo { ForceId = ForceId.Hostile });
            var s = new SoundEmissionSystem();
            var ring = SoundEmissionRing.Of(w);
            At(w, 1.0); Step(w, s);
            Assert.Equal(0L, ring.Head);   // first sight: recorded, silent

            void Set(Fdp.Toolkit.Terrain.TerrainDoorState st) => w.GetComponentRW<Fdp.Toolkit.Terrain.DoorState>(door).State = st;
            Set(Fdp.Toolkit.Terrain.TerrainDoorState.Open);
            At(w, 1.1); Step(w, s);
            At(w, 1.2); Step(w, s);   // stays open: no second sound
            Assert.Equal(1L, ring.Head);
            Span<SoundEmission> read = stackalloc SoundEmission[4];
            Assert.Equal(1, ring.ReadAfter(0, read, out _));
            Assert.Equal((byte)SoundKind.Movement, read[0].Kind);
            Assert.Equal(DoorSounds.SwingRange, read[0].Carry);
            Assert.Equal((byte)ForceId.Hostile, read[0].Force);
            Assert.Equal(man.PackedValue, read[0].Source);
            Assert.True(Vector2.Distance(new Vector2(read[0].At.X, read[0].At.Y), new Vector2(25f, 20f)) < 0.1f, $"at {read[0].At}");

            Set(Fdp.Toolkit.Terrain.TerrainDoorState.Closed); At(w, 1.3); Step(w, s);
            Set(Fdp.Toolkit.Terrain.TerrainDoorState.Locked); At(w, 1.4); Step(w, s);
            Set(Fdp.Toolkit.Terrain.TerrainDoorState.Destroyed); At(w, 1.5); Step(w, s);
            Assert.Equal(4, ring.ReadAfter(0, read, out _));
            Assert.Equal(new[] { DoorSounds.SwingRange, DoorSounds.SwingRange, DoorSounds.LockRange, DoorSounds.BreachRange },
                new[] { read[0].Carry, read[1].Carry, read[2].Carry, read[3].Carry });
        }
    
        /// <summary>
        /// ⭐ <c>CE-4600</c> (B-3b, V-17) — a vehicle BREAKING a barrier is heard: a Broke / Bumped <c>ContactBreachEvent</c> becomes one sound at the contact point, its hull's engine class,
        /// carried 300 m; a "too strong" cue or a push in progress makes none. 🔴 Red-proof: drop <c>HearBreaks</c> ⇒ nothing heard.
        /// </summary>
        [Fact]
        public void CE4600_AVehicleBreakingABarrier_IsHeard_AndATooStrongCueIsNot()
        {
            var (w, e) = World();
            w.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
            var s = new SoundEmissionSystem();
            At(w, 1.0);
            w.Bus.Publish(new Fdp.Toolkit.Terrain.ContactBreachEvent { Vehicle = e, Kind = (byte)Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong, X = 10f, Y = 0f, Z = 0f });
            w.Bus.Publish(new Fdp.Toolkit.Terrain.ContactBreachEvent { Vehicle = e, Kind = (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke, X = 12f, Y = 3f, Z = 0f });
            w.Bus.SwapBuffers();
            Step(w, s);
            var ring = SoundEmissionRing.Of(w);
            System.Span<SoundEmission> got = stackalloc SoundEmission[8];
            int n = ring.ReadAfter(0, got, out _);
            Assert.Equal(1, n);
            Assert.Equal(new Vector3(12f, 3f, 0f), got[0].At);
            Assert.Equal(SoundEmissionSystem.BreakAudibleMetres, got[0].Carry);
            Assert.Equal((byte)SoundKind.Movement, got[0].Kind);
        }
    }
}
