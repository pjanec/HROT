using System.Numerics;
using System.Linq;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Events;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> D-10 (user-approved `2026-11-19`; 📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6a/§6b) — the
    /// vehicle SOP's two side steps: A the commander's hatch (out while calm, in on a threat, out after 30 s quiet; one ask per change) and B the
    /// light discipline (the standing one, an order's while it runs, the standing one again after).
    /// </summary>
    public sealed class VehicleCrewNodesTests : System.IDisposable
    {
        private readonly EntityRepository _w = new();
        private double _now;

        public VehicleCrewNodesTests()
        {
            _w.RegisterComponent<PassengerBuffer>();
            _w.RegisterComponent<CarrierSeats>();
            _w.RegisterComponent<RecentSenses>();
            _w.RegisterComponent<VehicleLights>();
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterManagedComponent<BehaviorStartRecord>();
            _w.RegisterEvent<OpeningRequestEvent>();
            _w.RegisterEvent<LightsRequestEvent>();
            At(0);
        }

        public void Dispose() => _w.Dispose();

        private void At(double t) { _now = t; _w.SetSingleton(new GlobalTime { TotalTime = _now, TimeScale = 1f }); }

        private (Entity Vehicle, Entity Commander) Tank()
        {
            var tank = _w.CreateEntity();
            var commander = _w.CreateEntity();
            var buffer = new PassengerBuffer();
            buffer.Passengers[1] = commander;
            _w.AddComponent(tank, buffer);
            var seats = new CarrierSeats();
            seats.Roles[0] = SeatRole.Driver; seats.Roles[1] = SeatRole.Commander;
            _w.AddComponent(tank, seats);
            _w.AddComponent(tank, new RecentSenses());
            return (tank, commander);
        }

        private OpeningRequestEvent[] Hatches() { _w.Bus.SwapBuffers(); var r = _w.Bus.Read<OpeningRequestEvent>().ToArray(); return r; }
        private LightsRequestEvent[] Lights() { _w.Bus.SwapBuffers(); var r = _w.Bus.Read<LightsRequestEvent>().ToArray(); return r; }

        /// <summary>
        /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10 F-3) — a SUBMARINE's crew: an enemy its lookout sees ⇒ deep, quickly; a friend or a neutral ⇒ nothing; quiet for a minute ⇒ periscope
        /// depth; a look round that shows nobody ⇒ the surface, one that shows the enemy ⇒ deep again; a standing order overrides it all.
        /// 🔴 Red-proofs: <c>Danger</c> always false ⇒ it never dives; the look skipped ⇒ it surfaces blind.
        /// </summary>
        [Fact]
        public unsafe void CE19010_ASubmarine_DivesFromAnEnemy_LooksRound_AndSurfacesWhenNobodyIsThere()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>(); _w.RegisterComponent<Fdp.Toolkit.Motion.DiveOrder>(); _w.RegisterComponent<Fdp.Toolkit.Motion.HullFlooding>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); _w.RegisterComponent<EntityInfo>(); _w.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var type = new Fdp.Interfaces.TkbTemplate("sub", 9128);
            type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DiveParamsDto { AxisBelowWaterM = 2.5f, PeriscopeDepthM = 10f, DeepM = 25f });
            db.Register(type);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            Entity Other(ForceId side) { var o = _w.CreateEntity(); _w.AddComponent(o, new EntityInfo { Name = "other", ForceId = side }); return o; }
            Entity friend = Other(ForceId.Hostile), neutral = Other(ForceId.Neutral), enemy = Other(ForceId.Friend);
            var sub = _w.CreateEntity();
            _w.AddComponent(sub, new SimTransform { Position = new Vector3(400f, 400f, 57.5f), Rotation = Quaternion.Identity });
            _w.AddComponent(sub, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Subsurface });
            _w.AddComponent(sub, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9128 });
            _w.AddComponent(sub, new EntityInfo { Name = "sub", ForceId = ForceId.Hostile });
            _w.AddComponent(sub, new RecentSenses()); _w.AddComponent(sub, new Fdp.Toolkit.Perception.Components.ActiveSensorTracks());
            void Sees(Entity e)
            {
                var t = new Fdp.Toolkit.Perception.Components.ActiveSensorTracks();
                if (!e.IsNull) { t.Count = 1; t.EntityIds[0] = (long)e.PackedValue; t.Modalities[0] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual; }
                _w.SetComponent(sub, t);
            }
            void Depth(float d) => _w.SetComponent(sub, new Fdp.Toolkit.Motion.HullFlooding { DepthM = d });   // what the muscle reports; ⛔ no terrain in this world (R-2037)
            var p = new SubmarineDepthParams();
            Fdp.Toolkit.Motion.DiveOrder Tick(double at) { At(at); Assert.Equal(NodeStatus.Success, SubmarineCrewNodes.DepthByThreat(ref p, sub, _w)); return _w.GetComponentRO<Fdp.Toolkit.Motion.DiveOrder>(sub); }

            Sees(friend); Assert.Equal(0f, Tick(1).DepthM);
            Sees(neutral); Assert.Equal(0f, Tick(2).DepthM);
            Sees(enemy); var down = Tick(10);
            Assert.Equal((25f, (byte)1), (down.DepthM, down.Quick));
            Sees(Entity.Null); Depth(25f);
            Assert.Equal(25f, Tick(69).DepthM);
            Assert.Equal(10f, Tick(71).DepthM);
            Assert.Equal(10f, Tick(200).DepthM);   // still coming up: the look has not begun
            Depth(10f);
            Tick(201); Assert.Equal(10f, Tick(210).DepthM);
            Sees(enemy); Assert.Equal(25f, Tick(212).DepthM);
            Sees(Entity.Null); Tick(273); Tick(274);
            Assert.Equal(0f, Tick(290).DepthM);

            _w.SetComponent(sub, new Fdp.Toolkit.Motion.DiveOrder { Standing = Fdp.Toolkit.Motion.DiveStanding.Surface });
            Sees(enemy); Assert.Equal(0f, Tick(300).DepthM);
            _w.SetComponent(sub, new Fdp.Toolkit.Motion.DiveOrder { Standing = Fdp.Toolkit.Motion.DiveStanding.Periscope });
            Assert.Equal(10f, Tick(301).DepthM);
        }

        /// <summary>
        /// A — calm: the commander is asked OUT once (a second tick asks nothing); a near miss: IN; 29 s later still in (nothing asked); 31 s after
        /// it, OUT again. ✅ Red-proof: <c>Threatened</c> always false ⇒ the IN row red.
        /// </summary>
        [Fact]
        public void CE4670_D10A_TheCommanderIsOutWhileCalm_InOnAThreat_OutAgainAfterAQuietSpell()
        {
            var (tank, commander) = Tank();
            var p = new CrewHatchParams();

            Assert.Equal(NodeStatus.Success, VehicleCrewNodes.HatchByThreat(ref p, tank, _w));
            var ask = Assert.Single(Hatches());
            Assert.Equal(commander, ask.Man);
            Assert.Equal(OpeningVerb.HeadOut, ask.Verb);
            VehicleCrewNodes.HatchByThreat(ref p, tank, _w);
            Assert.Empty(Hatches());                                                   // one ask per change

            At(10);
            _w.GetComponentRW<RecentSenses>(tank).Record(SensorChange.NearMiss, 10);
            VehicleCrewNodes.HatchByThreat(ref p, tank, _w);
            Assert.Equal(OpeningVerb.HeadIn, Assert.Single(Hatches()).Verb);

            At(39);
            VehicleCrewNodes.HatchByThreat(ref p, tank, _w);
            Assert.Empty(Hatches());                                                   // 29 s: still buttoned up

            At(41);
            VehicleCrewNodes.HatchByThreat(ref p, tank, _w);
            Assert.Equal(OpeningVerb.HeadOut, Assert.Single(Hatches()).Verb);
        }

        /// <summary>A — a vehicle with no man in a Commander seat asks nothing.</summary>
        [Fact]
        public void CE4670_D10A_NoCommander_NoAsk()
        {
            var (tank, _) = Tank();
            _w.GetComponentRW<PassengerBuffer>(tank).Passengers[1] = Entity.Null;
            var p = new CrewHatchParams();
            VehicleCrewNodes.HatchByThreat(ref p, tank, _w);
            Assert.Empty(Hatches());
        }

        private void RunOrder(Entity v, uint instance, string json)
        {
            _w.AddComponent(v, new BehaviorState { InstanceId = instance, Origin = BehaviorOrigin.Superior, ActiveBehaviorHash = 7 });
            _w.SetManagedComponent(v, new BehaviorStartRecord { BehaviorName = "PlatformMove", JsonParams = json, InstanceId = instance });
        }

        /// <summary>
        /// B — the authored discipline (Blackout here) stands: nothing asked; an order carrying <c>"Lights":"Convoy"</c> ⇒ Convoy asked once; the
        /// order ends (an SOP task) ⇒ Blackout asked back. ✅ Red-proof: the override never read ⇒ the Convoy row red.
        /// </summary>
        [Fact]
        public void CE4670_D10B_AnOrdersLights_OverrideTheStandingDiscipline_WhileItRuns()
        {
            var (tank, _) = Tank();
            _w.AddComponent(tank, new VehicleLights { Discipline = LightDiscipline.Blackout });
            var p = new CrewLightsParams();

            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Empty(Lights());                                                    // the standing discipline: nothing to ask

            RunOrder(tank, 5, "{\"Location\":[100,0,0],\"Lights\":\"Convoy\"}");
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Equal(LightDiscipline.Convoy, Assert.Single(Lights()).Discipline);
            _w.GetComponentRW<VehicleLights>(tank).Discipline = LightDiscipline.Convoy; // the owner applied it
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Empty(Lights());

            _w.GetComponentRW<BehaviorState>(tank) = new BehaviorState { InstanceId = 6, Origin = BehaviorOrigin.Sop, ActiveBehaviorHash = 9 };
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Equal(LightDiscipline.Blackout, Assert.Single(Lights()).Discipline);  // the standing one again
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);                             // in flight: not taken for an outside change
            Assert.Empty(Lights());
            _w.GetComponentRW<VehicleLights>(tank).Discipline = LightDiscipline.Blackout;
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Empty(Lights());
        }

        /// <summary>B — an order WITHOUT <c>Lights</c> changes nothing; a trigger that blacks the vehicle out becomes its new standing discipline.</summary>
        [Fact]
        public void CE4670_D10B_AnOrderWithoutLights_KeepsTheStanding_AnOutsideChangeBecomesIt()
        {
            var (tank, _) = Tank();
            _w.AddComponent(tank, new VehicleLights { Discipline = LightDiscipline.Normal });
            var p = new CrewLightsParams();
            RunOrder(tank, 5, "{\"Location\":[100,0,0]}");
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Empty(Lights());

            _w.GetComponentRW<BehaviorState>(tank) = new BehaviorState { InstanceId = 6, Origin = BehaviorOrigin.Sop, ActiveBehaviorHash = 9 };
            _w.GetComponentRW<VehicleLights>(tank).Discipline = LightDiscipline.Blackout;   // a trigger
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            VehicleCrewNodes.LightsByOrder(ref p, tank, _w);
            Assert.Empty(Lights());                                                      // kept: it is the standing one now
        }

        // ── ⭐ CE-4670 VA-S5 — "pop smoke" ──

        private const long TankType = 9900, SmokeGrenade = 9901;

        /// <summary>A tank of a type whose mount 0 is its gun and mount 1 its smoke dischargers (<paramref name="salvos"/> salvos); a launch
        /// warning store, the fire intent on the bus.</summary>
        private Entity SmokeTank(int salvos = 2, bool dischargers = true)
        {
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.MissileWarning>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.UnderFire>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterEvent<Fdp.Toolkit.Combat.Events.WeaponFireIntent>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var type = new Fdp.Interfaces.TkbTemplate("tank", TankType);
            var suite = new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto();
            suite.Mounts.Add(new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.TankGun, Range = 3000f });
            if (dischargers)
                suite.Mounts.Add(new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmokeDischarger,
                    AmmoGuid = SmokeGrenade, InitialAmmunition = salvos, MuzzleVelocity = 30f, Range = 30f, Pellets = 8, PelletSpreadMils = 1955f });
            type.AddDescriptor(suite);
            db.Register(type);
            var grenade = new Fdp.Interfaces.TkbTemplate("vehicle smoke grenade", SmokeGrenade);
            grenade.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke, Indirect = true,
                CloudRadiusM = 10f, CloudHeightM = 6f, CloudSeconds = 60f, SmokeBlocksInfrared = true });
            db.Register(grenade);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var (tank, _) = Tank();
            _w.AddComponent(tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TankType });
            _w.AddComponent(tank, new SimTransform { Position = new System.Numerics.Vector3(0f, 0f, 0f) });
            _w.AddComponent(tank, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 40, MaxAmmo = 40 });
            if (dischargers)
            {
                var tubes = _w.CreateEntity();
                _w.AddComponent(tubes, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = tank, InstanceId = 1 });
                _w.AddComponent(tubes, new Fdp.Toolkit.Combat.Components.WeaponMountInfo { MountIndex = 1 });
                _w.AddComponent(tubes, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = salvos, MaxAmmo = salvos, MuzzleVelocity = 30f });
            }
            return tank;
        }

        private void Launch(Entity tank, double t, float fromX)
        {
            At(t);
            var w = new Fdp.Toolkit.Combat.Components.MissileWarning { At = (SimInstant)t, From = new System.Numerics.Vector3(fromX, 0f, 1f) };
            if (_w.HasComponent<Fdp.Toolkit.Combat.Components.MissileWarning>(tank)) _w.GetComponentRW<Fdp.Toolkit.Combat.Components.MissileWarning>(tank) = w;
            else _w.AddComponent(tank, w);
            _w.GetComponentRW<RecentSenses>(tank).Record(SensorChange.MissileWarning, t);
        }

        /// <summary>A round hits the hull: the Muscle stamps it UnderFire and the brain senses the Hit (a bump does only the latter).</summary>
        private void ShotHit(Entity tank, double t)
        {
            At(t);
            Fdp.Toolkit.Combat.HitModel.StampUnderFire(_w, tank, t);
            _w.GetComponentRW<RecentSenses>(tank).Record(SensorChange.Hit, t);
        }

        private Fdp.Toolkit.Combat.Events.WeaponFireIntent[] Salvos()
        { _w.Bus.SwapBuffers(); return _w.Bus.Read<Fdp.Toolkit.Combat.Events.WeaponFireIntent>().ToArray(); }

        /// <summary>
        /// A missile launched at the tank from the east ⇒ ONE salvo of its dischargers (mount 1, at the launcher's point); the next tick
        /// nothing; a second launch 10 s later nothing (the cool-down); one 35 s after the first ⇒ a second salvo; a launch the crew learned of
        /// 4 s ago (stale) ⇒ nothing. ✅ Red-proofs: the cool-down test removed ⇒ the t 20 row red; the freshness test removed ⇒ the stale row red.
        /// </summary>
        [Fact]
        public void CE4670_PopSmoke_ALaunchAtTheTank_FiresOneSalvoAtTheLauncher_ThenACooldown()
        {
            var tank = SmokeTank(salvos: 3);
            var p = new CrewSmokeParams();

            Launch(tank, 10, 1200f);
            Assert.Equal(NodeStatus.Success, VehicleCrewNodes.SmokeByThreat(ref p, tank, _w));
            var salvo = Assert.Single(Salvos());
            Assert.Equal(1, salvo.WeaponIndex);
            Assert.True(salvo.AtPoint);
            Assert.Equal(1200f, salvo.TargetPoint.X, 0.01f);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());                                                    // one salvo per launch

            Launch(tank, 20, 1200f);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());                                                    // the cool-down

            Launch(tank, 45, 1200f);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Single(Salvos());

            Launch(tank, 80, 1200f);
            At(84);                                                                    // learned 4 s ago: history
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4698</c> — a survived HIT is screened only by a hull that can back out of the cloud: while its fight-from-cover cycle STANDS AND
        /// FIGHTS (<c>FiringPositionMemory.NoHide</c>) the hit fires nothing; with a hide to go to the same hit fires the salvo at the threat; a LAUNCH
        /// still smokes either way. 📐 <c>ua-tank-ammo</c>: smoked in the open desert, the M1 sat blind in its own cloud past 60 s.
        /// 🔴 Red-proof: the NoHide gate removed ⇒ the standing hull smokes ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE4698_ASurvivedHit_SmokesOnlyAHullThatCanBackOutOfSight_ALaunchAlways()
        {
            var tank = SmokeTank(salvos: 3);
            Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(_w);   // the unit-memory store
            _w.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, -1, 800f, 0f, 10f, 1);   // the threat, heard at (800, 0)
            mem.Anonymous[0] = 1;
            _w.AddComponent(tank, mem);
            void Hit(double t) => ShotHit(tank, t);

            UnitMemory.Ref<Fdp.Toolkit.Combat.FiringPositionMemory>(_w, tank).NoHide = 1;   // standing and fighting: nowhere to back out
            var p = new CrewSmokeParams();
            Hit(10);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());                                                    // the cloud would blind its own gun
            Launch(tank, 11, 1200f);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Single(Salvos());                                                   // a launch still smokes

            UnitMemory.Ref<Fdp.Toolkit.Combat.FiringPositionMemory>(_w, tank).NoHide = 0;   // a hide to back into
            var q = new CrewSmokeParams();
            Hit(50);
            VehicleCrewNodes.SmokeByThreat(ref q, tank, _w);
            var salvo = Assert.Single(Salvos());
            Assert.Equal(800f, salvo.TargetPoint.X, 0.01f);                            // at the threat
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2575</c> — the running fight HOLDS the crew's smoke (<c>FiringPositionMemory.HoldSmoke</c>, set by the hill attack's hull-down run):
        /// neither a survived hit nor a launch fires a salvo while it is set; cleared, the same hit smokes as before. The flag is the run's
        /// (<c>HillAttackTankNodes.ResolveHullDownAttackRun</c> sets <c>HoldSmoke = 1</c>), the reflex only honours it. 🔒 User, 2026-12-15:
        /// <i>"the hill attack behavior sets a no-smoke flag which is honored by the usual smoke-firing reflex"</i>. 🔴 Red-proof: the reflex's
        /// HoldSmoke check removed ⇒ the held hull smokes ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE2575_AFightThatHoldsSmoke_NoSalvoOnAHitOrALaunch_ClearedTheReflexIsBack()
        {
            var tank = SmokeTank(salvos: 3);
            Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(_w);
            _w.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, -1, 800f, 0f, 10f, 1);
            mem.Anonymous[0] = 1;
            _w.AddComponent(tank, mem);
            void Hit(double t) => ShotHit(tank, t);

            UnitMemory.Ref<Fdp.Toolkit.Combat.FiringPositionMemory>(_w, tank).HoldSmoke = 1;   // the hill attack's run holds it
            var p = new CrewSmokeParams();
            Hit(10);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());
            Launch(tank, 11, 1200f);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());

            UnitMemory.Ref<Fdp.Toolkit.Combat.FiringPositionMemory>(_w, tank).HoldSmoke = 0;   // the run ended
            var q = new CrewSmokeParams();
            Hit(50);
            VehicleCrewNodes.SmokeByThreat(ref q, tank, _w);
            Assert.Single(Salvos());

            var cfg = new HullDownRunConfig();
            HillAttackTankNodes.ResolveHullDownAttackRun(new HullDownAttackParams(), ref cfg, _w, tank);
            Assert.Equal((byte)1, cfg.fight.HoldSmoke);                                  // the run sets it
        }

        /// <summary>
        /// ⭐ <c>CE-13339</c> — a hull that bumps another loses health and senses a Hit, but nothing fired at it: no smoke. A stale fire stamp (an earlier
        /// fight) does not make a bump a hit either. 🔒 User: <i>"When tanks bump to another tank, it doesn't fire smoke, does it?"</i>
        /// 🔴 Red-proof: the reflex's FromFire condition removed ⇒ the bump smokes ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE13339_ABumpThatOnlyHurts_FiresNoSmoke()
        {
            var tank = SmokeTank(salvos: 3);
            Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(_w);
            _w.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, -1, 800f, 0f, 10f, 1);
            mem.Anonymous[0] = 1;
            _w.AddComponent(tank, mem);
            void Bump(double t) { At(t); _w.GetComponentRW<RecentSenses>(tank).Record(SensorChange.Hit, t); }

            var p = new CrewSmokeParams();
            Bump(10);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());                                                    // never fired at

            Fdp.Toolkit.Combat.HitModel.StampUnderFire(_w, tank, 20);
            Bump(50);
            VehicleCrewNodes.SmokeByThreat(ref p, tank, _w);
            Assert.Empty(Salvos());                                                    // fired at long ago: this hit is not it
        }

        /// <summary>A vehicle with no dischargers, or with none left, pops nothing (and the gun's mount 0 is never fired).</summary>
        [Fact]
        public void CE4670_PopSmoke_NoDischargers_OrNoneLeft_FiresNothing()
        {
            var bare = SmokeTank(dischargers: false);
            var p = new CrewSmokeParams();
            Launch(bare, 10, 1200f);
            VehicleCrewNodes.SmokeByThreat(ref p, bare, _w);
            Assert.Empty(Salvos());
        }
    }
}
