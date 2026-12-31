using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Radar;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Orders;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-2173</c> slice 5 (B4, B6, A6; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9c) — the ONE air attack: a plane with a
    /// bomb flies a level pass over the point and its weapon brain releases on the cue. The plane is flown here by a stand-in (straight at
    /// the MoveTo it was given, at a fixed speed) and the weapon by the real <see cref="FireAtPointExecutor"/>, so the rail proves the
    /// behaviour's geometry and the release, not the flight model (backend's <c>FixedWingModelTests</c>).
    /// </summary>
    public class AirAttackNodesTests
    {
        private const long Plane = 9407;
        private const long Heli = 9408;
        private const long RocketPlane = 9409;
        private const long GunPlane = 9410;
        /// <summary>⭐ Slice 6c — a plane with all three: the bomb rack (mount 0), a rocket pod (1), a fixed gun (2).</summary>
        private const long MultiPlane = 9411;
        private const float GunMuzzle = 1010f;
        private const float Dt = 1f / 60f;
        /// <summary>An A-10's turn radius (cruise² / g·tan 60° at 150 m/s, Air Operations §6a).</summary>
        private const float TurnRadius = 1300f;
        private readonly EntityRepository _w = new();

        public AirAttackNodesTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            if (!_w.Bus.IsRegistered<WeaponFireIntent>()) _w.Bus.Register<WeaponFireIntent>();
            if (!_w.IsComponentTypeRegistered<WeaponMountInfo>()) _w.RegisterComponent<WeaponMountInfo>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.PartMetadata>())
                _w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("attack-plane", Plane);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb, AmmoGuid = 6022, InitialAmmunition = 4, DamagePerHit = 1200 } } });
            db.Register(t);
            // ⭐ slice 6 — an attack helicopter (the AH-64's suite: a chin gun on a turret, a fixed rocket pod), a rocket plane, a gun plane
            var h = new Fdp.Interfaces.TkbTemplate("attack-heli", Heli);
            h.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun, TurretIndex = 0,
                    Range = 1000f, InitialAmmunition = 4000, DamagePerHit = 30 },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, FixedConeDeg = 8f, BoreDownDeg = 6f,   // ⭐ CE-2597 — as the AH-64's
                    Range = 4000f, InitialAmmunition = 38, DamagePerHit = 400 },
            } });
            db.Register(h);
            var r = new Fdp.Interfaces.TkbTemplate("rocket-plane", RocketPlane);
            r.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, FixedConeDeg = 8f, Range = 4000f, InitialAmmunition = 19, DamagePerHit = 400 } } });
            db.Register(r);
            var g = new Fdp.Interfaces.TkbTemplate("gun-plane", GunPlane);
            g.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon, FixedConeDeg = 5f, Range = 1200f, InitialAmmunition = 1100, DamagePerHit = 30,
                  MuzzleVelocity = GunMuzzle } } });
            db.Register(g);
            var m = new Fdp.Interfaces.TkbTemplate("multi-plane", MultiPlane);
            m.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb, AmmoGuid = 6022, InitialAmmunition = 4 },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, FixedConeDeg = 8f, Range = 4000f },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon, FixedConeDeg = 5f, Range = 1200f },
            } });
            db.Register(m);
            // the bomb's round: a Mk-82-like burst, 27 m injury radius (W3 reads it from the warhead)
            var bombRound = new Fdp.Interfaces.TkbTemplate("test bomb", 6022);
            bombRound.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { BlastInjuryRadiusM = 27f, BlastLethalRadiusM = 9f });
            db.Register(bombRound);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        }

        private Entity SpawnPlane(Vector3 at, long type = Plane, int ammo = 4,
            Fdp.Toolkit.Tkb.Domain.LocomotionClass locomotion = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = locomotion });
            _w.AddComponent(e, new LocomotionChannel());
            _w.AddComponent(e, new WeaponChannel());
            _w.AddComponent(e, new WeaponState { Ammo = ammo });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.FlightParams { TurnRadiusM = TurnRadius });
            return e;
        }

        /// <summary>The helicopter: its gun on the owner (mount 0), its rocket pod a mount child (mount 1), as CombatTkbTranslator spawns it.</summary>
        private Entity SpawnHeli(Vector3 at, out Entity pod)
        {
            var e = SpawnPlane(at, Heli, 4000, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            pod = _w.CreateEntity();
            _w.AddComponent(pod, new WeaponMountInfo { MountIndex = 1 });
            _w.AddComponent(pod, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = e, InstanceId = 1 });
            _w.AddComponent(pod, new WeaponState { Ammo = 38 });
            return e;
        }

        /// <summary>⭐ <c>Q94 A-3</c> (R-3018) — the stand-in muscle: every round a weapon ASKED is answered FIRED at once
        /// (<see cref="ShotLedger.Answer"/>), so the rounds the asserts count are spent as the real muscle's notifications would spend them.</summary>
        private void AnswerFired()
        {
            foreach (var e in _w.Query().With<WeaponState>().Build())
            {
                ref var w = ref _w.GetComponentRW<WeaponState>(e);
                while (ShotLedger.Pending(w) > 0) ShotLedger.Answer(_w, e, ref w, unchecked(w.LastAnsweredId + 1), FireRefusal.None);
            }
        }

        /// <summary>One frame of the attack with the real weapon executor (entered once per action instance, cooldowns drained, as
        /// WeaponDispatcherSystem does); returns the frame's rounds as (mount, horizontal distance to the point).</summary>
        private NodeStatus Step(ref AirAttackParams p, ref AirAttackState ws, Entity aircraft, FireAtPointExecutor executor, ref uint entered,
            System.Collections.Generic.List<(int Mount, float Distance)> shots, params Entity[] mounts)
        {
            var status = AirAttackNodes.Run(ref p, ref ws, aircraft, _w);
            ref var wc = ref _w.GetComponentRW<WeaponChannel>(aircraft);
            if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
            {
                if (wc.ActionInstanceId != entered) { executor.OnEnter(aircraft, ref wc, _w); entered = wc.ActionInstanceId; }
                executor.Execute(aircraft, ref wc, _w, Dt);
                AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
            }
            foreach (var m in mounts)
            {
                ref var w = ref _w.GetComponentRW<WeaponState>(m);
                w.CooldownSecondsRemaining = MathF.Max(0f, w.CooldownSecondsRemaining - Dt);
            }
            _w.Bus.SwapBuffers();
            var at = _w.GetComponentRO<SimTransform>(aircraft).Position;
            foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>())
            {
                shots.Add((i.WeaponIndex, new Vector2(i.TargetPoint.X - at.X, i.TargetPoint.Y - at.Y).Length()));
                _fired.Add((i.WeaponIndex, i.TargetPoint, at, _w.GetComponentRO<SimVelocity>(aircraft).Linear));
            }
            return status;
        }

        /// <summary>⭐ CE-4867 — every round <see cref="Step"/> saw asked: its mount, its aim, and the aircraft's place and velocity then.</summary>
        private readonly System.Collections.Generic.List<(int Mount, Vector3 Aim, Vector3 From, Vector3 Velocity)> _fired = new();

        /// <summary>The stand-in flight: straight at the MoveTo at <paramref name="speed"/>, the nose along the track (level), ARRIVED within the
        /// arrival radius (a helicopter then hovers) or — a plane — within its turn radius, and then it circles.</summary>
        private void FlyStandIn(Entity e, float speed, bool plane)
        {
            var move = MoveOf(e);
            ref var tr = ref _w.GetComponentRW<SimTransform>(e);
            var to = move.Destination - tr.Position;
            var flat = new Vector2(to.X, to.Y);
            Vector3 v;
            if (flat.Length() <= (plane ? MathF.Max(move.ArrivalRadius, TurnRadius) : MathF.Max(move.ArrivalRadius, 5f)))
            {
                _w.GetComponentRW<LocomotionChannel>(e).Status = NodeStatus.Success;
                if (plane)
                {
                    var heading = _w.GetComponentRO<SimVelocity>(e).Linear;
                    var h = new Vector2(heading.X, heading.Y);
                    h = h.LengthSquared() > 1e-3f ? Vector2.Normalize(h) : new Vector2(1f, 0f);
                    float turn = speed / TurnRadius * Dt;
                    h = new Vector2(h.X * MathF.Cos(turn) - h.Y * MathF.Sin(turn), h.X * MathF.Sin(turn) + h.Y * MathF.Cos(turn));
                    v = new Vector3(h * speed, 0f);
                }
                else v = Vector3.Zero;
            }
            else
            {
                _w.GetComponentRW<LocomotionChannel>(e).Status = NodeStatus.Running;
                v = Vector3.Normalize(new Vector3(flat, 0f)) * speed;
                if (MathF.Abs(to.Z) > 0.5f) v.Z = MathF.Sign(to.Z) * MathF.Min(MathF.Abs(to.Z) / Dt, 10f);
            }
            _w.GetComponentRW<SimVelocity>(e).Linear = v;
            tr.Position += v * Dt;
            if (v.X * v.X + v.Y * v.Y > 1e-3f)
                tr.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(v.Y, v.X));   // level, nose on the track
        }

        private unsafe MoveToParams MoveOf(Entity e)
        {
            var ch = _w.GetComponentRO<LocomotionChannel>(e);
            return *(MoveToParams*)ch.Params;
        }

        /// <summary>
        /// ⭐ LevelBomb, flown from 9 km out, off the line: the node steers at a point BEYOND the target on the line through it (never at the
        /// target, whose arrival circle would turn the plane before the release) at the pass height; the weapon holds the bomb until the
        /// cue and drops ONE where it lands on the point (within 15 m); then the plane flies on out and the attack succeeds on arrival.
        /// The stand-in flies a point as <c>FixedWingModel.ToPoint</c> does: arrived within the turn radius, then it circles.
        /// ✅ Red-proofs: steering AT the target ⇒ the plane starts circling 1.3 km out, before the release ⇒ no bomb on the point ⇒ red;
        /// the FireAtPoint release gate off ⇒ the bomb leaves at once, kilometres short ⇒ red.
        /// </summary>
        [Fact]
        public void B6_ALevelBombRun_HitsThePoint()
        {
            var plane = SpawnPlane(new Vector3(-9000f, 1200f, 500f));
            var target = new Vector3(0f, 0f, 0f);
            var p = new AirAttackParams { Point = target };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            const float Speed = 150f;
            uint entered = 0;
            int released = 0;
            Vector3 releaseAt = default, releaseVel = default;
            NodeStatus status = NodeStatus.Running;

            for (int frame = 0; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                status = AirAttackNodes.Run(ref p, ref ws, plane, _w);
                // the weapon: the real executor, entered once per action instance (as WeaponDispatcherSystem does)
                ref var wc = ref _w.GetComponentRW<WeaponChannel>(plane);
                if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
                {
                    if (wc.ActionInstanceId != entered) { executor.OnEnter(plane, ref wc, _w); entered = wc.ActionInstanceId; }
                    executor.Execute(plane, ref wc, _w, Dt);
                    AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
                }
                _w.Bus.SwapBuffers();
                if (_w.Bus.Read<WeaponFireIntent>().Length > 0 && released++ == 0)
                {
                    releaseAt = _w.GetComponentRO<SimTransform>(plane).Position;
                    releaseVel = _w.GetComponentRO<SimVelocity>(plane).Linear;
                }
                // the stand-in flight, as FixedWingModel.ToPoint flies a point: straight at it, and ARRIVED within
                // max(arrival radius, turn radius) — then it circles (a plane never stops)
                var move = MoveOf(plane);
                ref var tr = ref _w.GetComponentRW<SimTransform>(plane);
                var to = move.Destination - tr.Position;
                var flat = new Vector2(to.X, to.Y);
                Vector3 v;
                if (flat.Length() <= MathF.Max(move.ArrivalRadius, TurnRadius))
                {
                    _w.GetComponentRW<LocomotionChannel>(plane).Status = NodeStatus.Success;
                    var heading = _w.GetComponentRO<SimVelocity>(plane).Linear;
                    var h = new Vector2(heading.X, heading.Y);
                    h = h.LengthSquared() > 1e-3f ? Vector2.Normalize(h) : new Vector2(1f, 0f);
                    float turn = Speed / TurnRadius * Dt;                                   // circle left
                    h = new Vector2(h.X * MathF.Cos(turn) - h.Y * MathF.Sin(turn), h.X * MathF.Sin(turn) + h.Y * MathF.Cos(turn));
                    v = new Vector3(h * Speed, 0f);
                }
                else
                {
                    v = Vector3.Normalize(new Vector3(flat, 0f)) * Speed;
                    if (MathF.Abs(to.Z) > 0.5f) v.Z = MathF.Sign(to.Z) * MathF.Min(MathF.Abs(to.Z) / Dt, 10f);
                }
                _w.GetComponentRW<SimVelocity>(plane).Linear = v;
                tr.Position += v * Dt;
            }

            Assert.Equal(1, released);
            Assert.Equal(3, _w.GetComponentRO<WeaponState>(plane).Ammo);
            Assert.InRange(releaseAt.Z, 300f - 15f, 300f + 15f);                                       // the pass height above the point
            var (impact, _) = BombBallistics.Impact(releaseAt, BombBallistics.Launch(releaseVel), null, Dt);
            Assert.True(new Vector2(impact.X - target.X, impact.Y - target.Y).Length() <= 15f, $"impact {impact} vs {target}");
            Assert.Equal(NodeStatus.Success, status);                                                   // flown out
        }

        /// <summary>
        /// ⭐⭐ <c>CE-7027</c> (City Battle §11 R-1b) — HoverDrop: a bomber quadcopter (a rotorcraft whose only weapon is a drop rack) lifts off
        /// beside its operator, flies to hover 30 m over the point, drops ONE round once it stands over it (the real executor and the hover release
        /// cue — within 2 m), then flies back home and the strike succeeds. The rotorcraft is a stand-in that flies straight at its MoveTo and stops
        /// on the arrival radius. ✅ Red-proof: the hover release branch dropped ⇒ no drop ⇒ red.
        /// </summary>
        [Fact]
        public void CE7027_ABomberQuadcopter_HoversOverThePoint_DropsOne_AndFliesBack()
        {
            var home = new Vector3(-120f, 30f, 0f);
            var drone = SpawnPlane(home, Plane, 2, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            var target = new Vector3(0f, 0f, 0f);
            var p = new AirAttackParams { Point = target };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            Vector3 dropAt = default;
            NodeStatus status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 60 && status == NodeStatus.Running; frame++)
            {
                int before = shots.Count;
                status = Step(ref p, ref ws, drone, executor, ref entered, shots);
                if (shots.Count > before && before == 0) dropAt = _w.GetComponentRO<SimTransform>(drone).Position;
                // the stand-in rotorcraft: straight at the MoveTo at 15 m/s, climbing at up to 10 m/s, stopped (a hover) on its arrival radius
                var move = MoveOf(drone);
                ref var tr = ref _w.GetComponentRW<SimTransform>(drone);
                var to = move.Destination - tr.Position;
                var flat = new Vector2(to.X, to.Y);
                Vector3 v = Vector3.Zero;
                if (flat.Length() > MathF.Max(move.ArrivalRadius, 0.25f))
                {
                    v = new Vector3(Vector2.Normalize(flat) * MathF.Min(15f, flat.Length() / Dt), 0f);
                    _w.GetComponentRW<LocomotionChannel>(drone).Status = NodeStatus.Running;
                }
                else _w.GetComponentRW<LocomotionChannel>(drone).Status = NodeStatus.Success;
                if (MathF.Abs(to.Z) > 0.05f) v.Z = MathF.Sign(to.Z) * MathF.Min(MathF.Abs(to.Z) / Dt, 10f);
                _w.GetComponentRW<SimVelocity>(drone).Linear = v;
                tr.Position += v * Dt;
            }

            Assert.Single(shots);
            Assert.Equal(1, _w.GetComponentRO<WeaponState>(drone).Ammo);                                   // one of its two left
            Assert.True(new Vector2(dropAt.X - target.X, dropAt.Y - target.Y).Length() <= BombBallistics.HoverToleranceM, $"dropped at {dropAt}");
            Assert.InRange(dropAt.Z, AirAttackNodes.DefaultDropHeightAgl - 3f, AirAttackNodes.DefaultDropHeightAgl + 3f);
            Assert.Equal(NodeStatus.Success, status);                                                      // flown back
            var end = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(new Vector2(end.X - home.X, end.Y - home.Y).Length() <= AirOrderNodes.DefaultArrivalRadius + 1f, $"ended at {end}");
        }

        /// <summary>
        /// ⭐ <c>CE-13033</c> (Drone_War §5.3) — <c>DroneBomberRaid</c>: a bomber quadcopter (two rounds on its rack) raids an area: of a man its camera
        /// sees STANDING STILL (a hole's occupant) and a truck DRIVING through, it hovers over the still man and drops; with a round left it does NOT
        /// fly home — it searches on and drops its second; the rack empty, it flies home to re-arm.
        /// ✅ Red-proofs (compiling mutants): the still filter off ⇒ it may take the truck ⇒ red; home after every drop ⇒ red.
        /// </summary>
        [Fact]
        public void CE13033_ABomberRaid_DropsOnStillTargets_UntilItsRackIsEmpty_ThenFliesHomeToRearm()
        {
            var home = new Vector3(-120f, 30f, 0f);
            var drone = SpawnPlane(home, Plane, 2, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            var man = SpawnGround(new Vector3(10f, -10f, 0f), 100f, vehicle: false, ForceId.Friend);
            var truck = SpawnGround(new Vector3(-20f, 40f, 0f), 300f, vehicle: true, ForceId.Friend);
            _w.SetComponent(truck, new SimVelocity { Linear = new Vector3(6f, 0f, 0f) });
            var p = new DroneRaidParams { Area = Vector3.Zero, RadiusM = 150f };
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            var dropped = new System.Collections.Generic.List<Vector3>();
            byte afterFirst = 255;
            NodeStatus status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 120 && status == NodeStatus.Running && p.Stage != DroneRaidParams.StageRearm; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt, FrameNumber = frame });
                See(drone, frame, man, _w.GetComponentRO<SimTransform>(man).Position);
                _w.GetComponentRW<SimTransform>(truck).Position += new Vector3(6f * Dt, 0f, 0f);
                See(drone, frame, truck, _w.GetComponentRO<SimTransform>(truck).Position);
                int before = shots.Count;
                status = DroneBomberRaidBehavior.Raid(ref p, drone, _w);
                ref var wc = ref _w.GetComponentRW<WeaponChannel>(drone);
                if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
                {
                    if (wc.ActionInstanceId != entered) { executor.OnEnter(drone, ref wc, _w); entered = wc.ActionInstanceId; }
                    executor.Execute(drone, ref wc, _w, Dt);
                    AnswerFired();
                }
                _w.Bus.SwapBuffers();
                foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>()) { shots.Add((i.WeaponIndex, 0f)); dropped.Add(i.TargetPoint); }
                if (shots.Count == 1 && before == 0) afterFirst = 254;
                if (afterFirst == 254 && p.Stage != DroneRaidParams.StageDrop) afterFirst = p.Stage;
                // the stand-in rotorcraft (CE7027's): straight at the MoveTo at 15 m/s, climbing at up to 10 m/s, a hover on its arrival radius
                var move = MoveOf(drone);
                ref var tr = ref _w.GetComponentRW<SimTransform>(drone);
                var to = move.Destination - tr.Position;
                var flat = new Vector2(to.X, to.Y);
                Vector3 v = Vector3.Zero;
                if (flat.Length() > MathF.Max(move.ArrivalRadius, 0.25f))
                {
                    v = new Vector3(Vector2.Normalize(flat) * MathF.Min(15f, flat.Length() / Dt), 0f);
                    _w.GetComponentRW<LocomotionChannel>(drone).Status = NodeStatus.Running;
                }
                else _w.GetComponentRW<LocomotionChannel>(drone).Status = NodeStatus.Success;
                if (MathF.Abs(to.Z) > 0.05f) v.Z = MathF.Sign(to.Z) * MathF.Min(MathF.Abs(to.Z) / Dt, 10f);
                _w.GetComponentRW<SimVelocity>(drone).Linear = v;
                tr.Position += v * Dt;
            }
            Assert.Equal(2, dropped.Count);
            foreach (var d in dropped) Assert.True(new Vector2(d.X - 10f, d.Y + 10f).Length() < 3f, $"dropped on the still man: {d}");
            Assert.Equal(DroneRaidParams.StageSearch, afterFirst);   // a round left: it searched on, not home
            Assert.Equal(DroneRaidParams.StageRearm, p.Stage);
            Assert.Equal(0, _w.GetComponentRO<WeaponState>(drone).Ammo);
            for (int frame = 0; frame < 2; frame++) { _w.SetSingleton(new GlobalTime { TotalTime = (60 * 130 + frame) * Dt, FrameNumber = 60 * 130 + frame }); DroneBomberRaidBehavior.Raid(ref p, drone, _w); }
            var dest = MoveOf(drone).Destination;
            Assert.True(new Vector2(dest.X - home.X, dest.Y - home.Y).Length() < 1f, $"home to re-arm: {dest}");
        }

        /// <summary>⭐ The profile (Air Operations §7's table): a plane with a bomb ⇒ LevelBomb (that mount); a plane with a rocket pod ⇒
        /// RocketRun; a helicopter with rockets and a gun ⇒ RunningFire (the pod and the gun). A helicopter with only a bomb, or a plane with
        /// only a gun (GunRun, not built), has no profile ⇒ the attack fails at once (loudly) instead of flying somewhere and doing nothing;
        /// so does a GIVEN profile the aircraft has no weapon for.</summary>
        [Fact]
        public void B4_TheProfile_IsPickedFromTheAircraftAndItsWeapons()
        {
            var plane = SpawnPlane(Vector3.Zero);
            Assert.Equal(AirAttackProfile.LevelBomb, AirAttackProfiles.Pick(_w, plane, out byte mount));
            Assert.Equal(0, mount);

            // ⭐ CE-7027 — SUPERSEDES "a helicopter with only a bomb has no profile": a rotorcraft with only a drop rack (the bomber
            //   quadcopter) hovers over the point and drops (HoverDrop)
            var bombHeli = SpawnPlane(Vector3.Zero, locomotion: Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            Assert.Equal(AirAttackProfile.HoverDrop, AirAttackProfiles.Pick(_w, bombHeli, out mount));
            Assert.Equal(0, mount);
            AirAttackParams p;
            AirAttackState ws;

            var heli = SpawnHeli(Vector3.Zero, out _);
            Assert.Equal(AirAttackProfile.RunningFire, AirAttackProfiles.Pick(_w, heli, out mount, out byte gun));
            Assert.Equal(1, mount);
            Assert.Equal(0, gun);

            var rocketPlane = SpawnPlane(Vector3.Zero, RocketPlane, 19);
            Assert.Equal(AirAttackProfile.RocketRun, AirAttackProfiles.Pick(_w, rocketPlane, out mount, out gun));
            Assert.Equal(0, mount);
            Assert.Equal(AirAttackProfiles.None, gun);
            p = new AirAttackParams { Point = new Vector3(1000f, 0f, 0f), Profile = AirAttackProfile.LevelBomb };
            ws = default;
            Assert.Equal(NodeStatus.Failure, AirAttackNodes.Run(ref p, ref ws, rocketPlane, _w));   // no bomb for a bomb run

            // ⭐ slice 6c — a plane with only a gun now flies a GunRun (SUPERSEDES "no profile": GunRun is built)
            Assert.Equal(AirAttackProfile.GunRun, AirAttackProfiles.Pick(_w, SpawnPlane(Vector3.Zero, GunPlane, 1100), out mount, out gun));
            Assert.Equal(AirAttackProfiles.None, mount);
            Assert.Equal(0, gun);
        }

        /// <summary>
        /// ⭐⭐ Slice 6c (B12, W1; Air Operations §9e) — the weapon follows the target: an ENTITY draws the plane's gun first (GunRun), then
        /// rockets, the bomb last; a POINT draws the bomb first; a heavy point (a building) never the gun — with the bomb and the rockets gone
        /// it has no profile at all. A helicopter flies RunningFire either way. ✅ Red-proofs: the point order for an entity ⇒ LevelBomb ⇒ red;
        /// the gun allowed on a heavy point ⇒ GunRun ⇒ red.
        /// </summary>
        [Fact]
        public void S6c_TheWeaponFollowsTheTarget_DirectFireAtAnEntity_TheBombAtAPoint_NeverTheGunOnAHeavyPoint()
        {
            var plane = SpawnPlane(Vector3.Zero, MultiPlane);
            Assert.Equal(AirAttackProfile.GunRun,
                AirAttackProfiles.Pick(_w, plane, out _, out byte gun, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0));
            Assert.Equal(2, gun);
            Assert.Equal(AirAttackProfile.RocketRun,
                AirAttackProfiles.Pick(_w, plane, out byte mount, out _, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 1 << 2));
            Assert.Equal(1, mount);
            Assert.Equal(AirAttackProfile.LevelBomb,
                AirAttackProfiles.Pick(_w, plane, out mount, out _, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, (1 << 2) | (1 << 1)));
            Assert.Equal(0, mount);

            Assert.Equal(AirAttackProfile.LevelBomb, AirAttackProfiles.Pick(_w, plane, out mount, out _));
            Assert.Equal(AirAttackProfile.RocketRun,
                AirAttackProfiles.Pick(_w, plane, out _, out _, entity: false, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Building, 1 << 0));
            Assert.Null(AirAttackProfiles.Pick(_w, plane, out _, out _, entity: false, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Building, (1 << 0) | (1 << 1)));
            Assert.Equal(AirAttackProfile.GunRun,
                AirAttackProfiles.Pick(_w, plane, out _, out _, entity: false, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Personnel, (1 << 0) | (1 << 1)));

            var heli = SpawnHeli(Vector3.Zero, out _);
            Assert.Equal(AirAttackProfile.RunningFire,
                AirAttackProfiles.Pick(_w, heli, out _, out _, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0));
        }

        /// <summary>
        /// ⭐⭐ Slice 6c (W3) — a weapon whose burst would reach a friend or a NEUTRAL near the point is passed over: the bomb (27 m injury)
        /// with a friend 15 m from the point ⇒ the strike takes the next weapon (rockets, then the gun — neither has a burst here); a neutral
        /// does the same; DANGER CLOSE fires the bomb anyway; and on a building (no gun) with the bomb and rockets out of reach the attack
        /// fails loudly. ✅ Red-proof: the check skipped ⇒ LevelBomb with a friend inside the burst ⇒ red.
        /// </summary>
        [Fact]
        public void S6c_AWeaponWhoseBurstReachesAFriendOrANeutral_IsPassedOver_UnlessDangerClose()
        {
            var plane = SpawnPlane(new Vector3(-8000f, 0f, 300f), MultiPlane);
            _w.AddComponent(plane, new EntityInfo { ForceId = ForceId.Friend });
            var man = _w.CreateEntity();
            _w.AddComponent(man, new SimTransform { Position = new Vector3(15f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(man, new EntityInfo { ForceId = ForceId.Friend });
            _w.AddComponent(man, new Health { Current = 100f, Max = 100f });

            AirAttackProfile Picked(Hrot.AI.Behaviors.Orders.StrikeTargetKind kind, byte dangerClose, out NodeStatus status)
            {
                var p = new AirAttackParams { Point = Vector3.Zero, Kind = kind, DangerClose = dangerClose };
                var ws = default(AirAttackState);
                status = AirAttackNodes.Run(ref p, ref ws, plane, _w);
                return ws.Profile;
            }

            Assert.Equal(AirAttackProfile.RocketRun, Picked(Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0, out var s1));
            Assert.Equal(NodeStatus.Running, s1);
            Assert.Equal(AirAttackProfile.LevelBomb, Picked(Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 1, out _));
            _w.GetComponentRW<EntityInfo>(man).ForceId = ForceId.Neutral;
            Assert.Equal(AirAttackProfile.RocketRun, Picked(Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0, out _));
            _w.GetComponentRW<EntityInfo>(man).ForceId = ForceId.Hostile;
            Assert.Equal(AirAttackProfile.LevelBomb, Picked(Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0, out _));
        }

        /// <summary>
        /// ⭐⭐⭐ Slice 6c (B12–B14) — Attack on a MOVING entity: a plane with only a gun flies a GunRun at a technical driving across its path
        /// at 5 m/s. Every round is aimed at the LED point — a round flown from the muzzle at its own speed plus the plane's velocity (A4) passes
        /// within 1.5 m of the technical; the technical survives the first pass, so the plane comes round for a second; killed during it, the
        /// attack ends Success. ✅ Red-proofs: aiming at where the technical is ⇒ the rounds pass ~4 m behind ⇒ red; one pass only ⇒ no second
        /// pass ⇒ red; no "destroyed ⇒ Success" ⇒ the attack runs on ⇒ red; a burst cut short by the break not counted as fired ⇒ the plane
        /// turns back 1 km past the target as if it had fired nothing ⇒ red.
        /// </summary>
        [Fact]
        public void S6c_AGunRunOnAMovingTechnical_LeadsIt_ComesRound_AndEndsWhenItIsDestroyed()
        {
            var plane = SpawnPlane(new Vector3(-7000f, 0f, 60f), GunPlane, 1100);
            var tech = _w.CreateEntity();
            var techV = new Vector3(0f, 5f, 0f);
            _w.AddComponent(tech, new SimTransform { Position = new Vector3(0f, -150f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(tech, new SimVelocity { Linear = techV });
            _w.AddComponent(tech, new Health { Current = 100f, Max = 100f });
            var p = new AirAttackParams { Target = tech, Point = _w.GetComponentRO<SimTransform>(tech).Position };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            int shots = 0, shotsPass1 = 0;
            float worstMiss = 0f, farthestOut = 0f;
            var status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 400 && status == NodeStatus.Running; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });   // the run-in re-aims on sim time (every 0.5 s)
                status = AirAttackNodes.Run(ref p, ref ws, plane, _w);
                ref var wc = ref _w.GetComponentRW<WeaponChannel>(plane);
                if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
                {
                    if (wc.ActionInstanceId != entered) { executor.OnEnter(plane, ref wc, _w); entered = wc.ActionInstanceId; }
                    executor.Execute(plane, ref wc, _w, Dt);
                    AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
                }
                ref var w = ref _w.GetComponentRW<WeaponState>(plane);
                w.CooldownSecondsRemaining = MathF.Max(0f, w.CooldownSecondsRemaining - Dt);
                _w.Bus.SwapBuffers();
                var at = _w.GetComponentRO<SimTransform>(plane).Position;
                var pv = _w.GetComponentRO<SimVelocity>(plane).Linear;
                var tp = _w.GetComponentRO<SimTransform>(tech).Position;
                foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>())
                {
                    shots++;
                    // fly the round: from the plane at the muzzle speed along the aim plus the plane's velocity, against the moving target
                    var rv = Vector3.Normalize(i.TargetPoint - at) * GunMuzzle + pv;
                    float miss = float.MaxValue;
                    for (float t = 0f; t < 3f; t += 0.0005f) miss = MathF.Min(miss, Vector3.Distance(at + rv * t, tp + techV * t));
                    worstMiss = MathF.Max(worstMiss, miss);
                }
                if (ws.Passes == 0) { shotsPass1 = shots; farthestOut = MathF.Max(farthestOut, at.X); }
                if (ws.Passes >= 1 && shots > shotsPass1 && CombatLife.IsAlive(_w, tech))
                    _w.GetComponentRW<Health>(tech).Current = 0f;   // the second pass's rounds kill it
                FlyStandIn(plane, 150f, plane: true);
                _w.GetComponentRW<SimTransform>(tech).Position = tp + techV * Dt;
            }

            Assert.Equal(AirAttackProfile.GunRun, ws.Profile);
            Assert.True(shotsPass1 > 0, "the first pass fired");
            Assert.True(shots > shotsPass1, $"a second pass fired ({shots} rounds, {shotsPass1} in the first)");
            Assert.True(worstMiss < 1.5f, $"the worst round passed {worstMiss:F2} m from the technical — it must be led");
            // the pass that fired (its burst cut short by the 600 m break) flies OUT to the egress before it comes round — not the
            //   "overflown with nothing fired" turn-back 1 km past the target
            Assert.True(farthestOut > 2000f, $"the first pass turned back {farthestOut:F0} m past the target — it fired, so it flies out");
            Assert.Equal(NodeStatus.Success, status);
        }

        /// <summary>
        /// ⭐⭐ Slice 6 — RunningFire: a helicopter runs in low (60 m above the point) from 4 km, ⭐ CE-2597: climbs to its dive's top and ripples
        /// its 8 rockets down the dive (1.1 km down to the 400 m break, the line ≥ 9° — the pod points 6° down), then its gun from 900 m (0.9 × its range), and at 400 m it breaks away to the right — it is
        /// never nearer the point than the break; the attack succeeds when it reaches the break-away point.
        /// ✅ Red-proofs: no break (the run-in kept) ⇒ the helicopter flies over the point ⇒ red on the closest pass; the window's far edge
        /// at the pod's 4 km range instead of the fire range ⇒ rockets beyond 2.5 km ⇒ red; the gun not started after the rockets ⇒ red.
        /// ✅ CE-2597 red-proof: <c>DivesForRockets</c> false (the level run) ⇒ the first rocket from 60 m at 1.3 km (2.6°) ⇒ red.
        /// </summary>
        [Fact]
        public void S6_ARunningFire_RipplesTheRocketsThenTheGun_AndBreaksOffShort()
        {
            var heli = SpawnHeli(new Vector3(-4000f, 300f, 60f), out var pod);
            var target = Vector3.Zero;
            var p = new AirAttackParams { Point = target };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            uint entered = 0;
            float closest = float.MaxValue, heightAtFire = 0f;
            var status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 180 && status == NodeStatus.Running; frame++)
            {
                int before = shots.Count;
                status = Step(ref p, ref ws, heli, executor, ref entered, shots, heli, pod);
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                if (shots.Count > before && before == 0) heightAtFire = at.Z;
                closest = MathF.Min(closest, new Vector2(at.X, at.Y).Length());
                FlyStandIn(heli, 60f, plane: false);
            }

            var rockets = shots.FindAll(s => s.Mount == 1);
            var gun = shots.FindAll(s => s.Mount == 0);
            Assert.Equal(AirAttackNodes.DefaultRipple, rockets.Count);
            Assert.All(rockets, s => Assert.InRange(s.Distance, AirAttackNodes.DefaultBreakM, AirAttackNodes.RunningFireRocketM + 1f));   // ⭐ CE-2597: from the dive
            Assert.Equal(38 - AirAttackNodes.DefaultRipple, _w.GetComponentRO<WeaponState>(pod).Ammo);
            Assert.Equal(AirAttackNodes.GunBurst, gun.Count);
            Assert.All(gun, s => Assert.InRange(s.Distance, AirAttackNodes.DefaultBreakM, 900f));
            Assert.True(shots.FindLastIndex(s => s.Mount == 1) < shots.FindIndex(s => s.Mount == 0), "the rockets first, then the gun");
            // ⭐ CE-2597 — the rockets leave from the dive: the line to the point at least 9° down (the level 60 m run's was 1.6° at 2.2 km), inside the lowered pod's cone
            Assert.True(heightAtFire / rockets[0].Distance >= MathF.Tan(9f * MathF.PI / 180f), $"first rocket from {heightAtFire:F0} m at {rockets[0].Distance:F0} m");   // ⭐ CE-2597: the steeper dive the lowered pod allows
            Assert.True(closest >= AirAttackNodes.DefaultBreakM - 5f, $"closest {closest} m — it must break off at the 400 m break");
            Assert.Equal(NodeStatus.Success, status);
        }

        /// <summary>
        /// ⭐ <c>CE-2597</c> (user, `2026-12-21`: an Apache ordered to attack "turned back and flew away from the target") — a running fire
        /// ordered INSIDE the old steer freeze (2 km from a point) steers its run-in at once, at and beyond the point. 📐 Before: inside 2.5 km
        /// the run-in issued no move at all, so the helicopter flew on with whatever it was doing.
        /// From 1.1 km — no room to climb — it flies the low run, not down to the dive's floor.
        /// ✅ Red-proofs (mutants): no re-aim on a new dive leg ⇒ no move issued ⇒ red; the down leg without the climb ⇒ 30 m from 1.1 km ⇒ red.
        /// </summary>
        [Fact]
        public void CE2597_ARunningFireOrderedClose_SteersAtThePointAtOnce()
        {
            var heli = SpawnHeli(new Vector3(-2000f, 0f, 60f), out var pod);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            uint entered = 0;
            for (int frame = 0; frame < 3; frame++) Step(ref p, ref ws, heli, executor, ref entered, shots, heli, pod);
            var move = MoveOf(heli);
            Assert.True(move.Destination.X > 0f && MathF.Abs(move.Destination.Y) < 1f, $"the run-in steers {move.Destination}, not beyond the point on its line");
            Assert.True(AirAttackNodes.DivesForRockets(in p, in ws), "a running fire with rockets dives for them");
            Assert.Equal(AirAttackNodes.DiveTop(_w, heli, ws.Mount, p.Speed), move.Destination.Z, 1);   // 2 km out: room to climb to the dive's top
            Assert.InRange(move.Destination.Z, 150f, 400f);

            // from 1.1 km there is no room to climb: the low run, never down to the dive's floor (📐 sam-site: under the SAM's lock floor)
            var close = SpawnHeli(new Vector3(-1100f, 0f, 60f), out var pod2);
            var p2 = new AirAttackParams { Point = Vector3.Zero };
            var ws2 = default(AirAttackState);
            uint entered2 = 0;
            for (int frame = 0; frame < 3; frame++) Step(ref p2, ref ws2, close, executor, ref entered2, shots, close, pod2);
            Assert.Equal(AirAttackNodes.DefaultRunningFireHeightAgl, MoveOf(close).Destination.Z, 1);

            // the leg after a dive does not carry into the next pass: from 1.5 km after a break it is the low run again
            Assert.Equal((byte)3, AirAttackNodes.DiveLegAt(1500f, 0));
            Assert.Equal((byte)2, AirAttackNodes.DiveLegAt(1500f, 1));
        }

        /// <summary>
        /// ⭐ <c>CE-4867</c> — a rocket ripple at a POINT lands ON it: each rocket, flown from where the helicopter fired it at the round's own speed along
        /// the aim PLUS the helicopter's velocity (FireProcessingSystem, A4), comes down within 15 m of the point. 📐 ua-air-attack: aimed at the bare
        /// point, the Apache's rockets (700 m/s, ~80 m/s along) burst 240–390 m long. 🔴 Red-proof: the point's lead removed ⇒ every rocket long.
        /// </summary>
        [Fact]
        public void CE4867_ARocketRippleAtAPoint_IsLedByTheCarriersVelocity_AndLandsOnThePoint()
        {
            var heli = SpawnHeli(new Vector3(-4000f, 300f, 60f), out var pod);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 180 && status == NodeStatus.Running && shots.FindAll(s => s.Mount == 1).Count < AirAttackNodes.DefaultRipple; frame++)
            {
                status = Step(ref p, ref ws, heli, executor, ref entered, shots, heli, pod);
                FlyStandIn(heli, 60f, plane: false);
            }
            var rockets = _fired.FindAll(f => f.Mount == 1);
            Assert.Equal(AirAttackNodes.DefaultRipple, rockets.Count);
            float speed = AirAttackNodes.RoundSpeedOf(_w, heli, 1);
            foreach (var r in rockets)
            {
                Assert.True(r.Velocity.Length() > 30f, "the helicopter is moving when it fires");
                var v = Vector3.Normalize(r.Aim - r.From) * speed + r.Velocity;
                float t = (r.From.Z - p.Point.Z) / -v.Z;                                  // to the point's height
                var lands = r.From + v * t;
                Assert.True(new Vector2(lands.X, lands.Y).Length() < 15f, $"a rocket lands {new Vector2(lands.X, lands.Y).Length():F0} m from the point (aim {r.Aim})");
            }
        }

        /// <summary>
        /// ⭐ Slice 6 — RocketRun: a plane with a rocket pod (fixed, 8° cone) flies a low pass (150 m) from 9 km out, off the line, ripples
        /// its 8 rockets inside the window (2.5 km down to its 800 m pull-out) and flies through and out; the attack succeeds on arrival.
        /// ✅ Red-proofs: the run flown at the bomb run's 300 m ⇒ red on the pass height; the window's far edge at the pod's 4 km range
        /// ⇒ rockets beyond 2.5 km ⇒ red.
        /// </summary>
        [Fact]
        public void S6_ARocketRun_RipplesInsideTheWindow_AndFliesThrough()
        {
            var plane = SpawnPlane(new Vector3(-9000f, 1200f, 500f), RocketPlane, 19);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            uint entered = 0;
            float closest = float.MaxValue, heightAtFire = 0f;
            var status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 180 && status == NodeStatus.Running; frame++)
            {
                int before = shots.Count;
                status = Step(ref p, ref ws, plane, executor, ref entered, shots, plane);
                var at = _w.GetComponentRO<SimTransform>(plane).Position;
                if (shots.Count > before && before == 0) heightAtFire = at.Z;
                closest = MathF.Min(closest, new Vector2(at.X, at.Y).Length());
                FlyStandIn(plane, 150f, plane: true);
            }

            Assert.Equal(AirAttackNodes.DefaultRipple, shots.Count);
            Assert.All(shots, s => Assert.InRange(s.Distance, AirAttackNodes.DefaultPlaneBreakM, AirAttackNodes.DefaultRocketFireM));
            Assert.Equal(19 - AirAttackNodes.DefaultRipple, _w.GetComponentRO<WeaponState>(plane).Ammo);
            Assert.InRange(heightAtFire, AirAttackNodes.DefaultRocketRunHeightAgl - 15f, AirAttackNodes.DefaultRocketRunHeightAgl + 15f);
            Assert.True(closest < 200f, $"closest {closest} m — a plane flies through over the point");
            Assert.Equal(NodeStatus.Success, status);
        }

        /// <summary>
        /// ⭐ Slice 6c, found live (ua-air-attack ②, `2026-10-15`) — an entity attack's gun aims at the target's MIDDLE (its hull's half
        /// height, <see cref="AimPoint.Middle"/> — the height FireProcessingSystem aims at), not at its ground point: aimed at the ground in a
        /// 3° gun pass every 30 mm round burst ~7 m short of the truck. ✅ Red-proof: the middle dropped ⇒ every aim point at Z 0 ⇒ red.
        /// </summary>
        [Fact]
        public void S6c_AGunRunAimsAtTheTargetsMiddle_NotItsGroundPoint()
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            if (!_w.IsComponentTypeRegistered<Health>()) _w.RegisterComponent<Health>();
            var plane = SpawnPlane(new Vector3(-7000f, 0f, 50f), GunPlane, 1100);
            var truck = _w.CreateEntity();
            _w.AddComponent(truck, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(truck, new SimVelocity());
            _w.AddComponent(truck, new Health { Current = 1e6f, Max = 1e6f });
            _w.AddComponent(truck, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.5f, Height = 2f });
            var p = new AirAttackParams { Target = truck, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            var aims = new System.Collections.Generic.List<float>();
            for (int frame = 0; frame < 60 * 60 && aims.Count < 20; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
                AirAttackNodes.Run(ref p, ref ws, plane, _w);
                ref var wc = ref _w.GetComponentRW<WeaponChannel>(plane);
                if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
                {
                    if (wc.ActionInstanceId != entered) { executor.OnEnter(plane, ref wc, _w); entered = wc.ActionInstanceId; }
                    executor.Execute(plane, ref wc, _w, Dt);
                    AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
                }
                ref var w = ref _w.GetComponentRW<WeaponState>(plane);
                w.CooldownSecondsRemaining = MathF.Max(0f, w.CooldownSecondsRemaining - Dt);
                _w.Bus.SwapBuffers();
                foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>()) aims.Add(i.TargetPoint.Z);
                FlyStandIn(plane, 150f, plane: true);
            }
            Assert.True(aims.Count >= 5, $"the gun fired: {aims.Count} rounds");
            Assert.All(aims, z => Assert.InRange(z, 0.95f, 1.05f));   // the 2 m hull's middle — the plane flies level, so the lead adds no height
        }

        // ── ⭐ Slice 6d (Air Operations §9f) — DoorGunOrbit ─────────────────────────────────────────────────────────────────────────

        private const long DoorHeli = 9412, DoorGun = 9413;
        private const float DoorGunMuzzle = 850f;

        private void Reg<T>() where T : unmanaged { if (!_w.IsComponentTypeRegistered<T>()) _w.RegisterComponent<T>(); }

        /// <summary>The doors-off UH-60 as 404 has it (NedTkbCatalog DoorSeats): no weapon of its own; per side a door gunner (seat 8 left,
        /// 10 right) and a Door station operated by him (9, 11) holding an M134, its arc 20…160° on its side. The M134s are mounts 32 / 33.</summary>
        private Entity SpawnDoorHeli(Vector3 at, out Entity leftGun, out Entity rightGun, out Entity leftGunner, out Entity rightGunner)
        {
            Reg<Fdp.Toolkit.Combat.WeaponSystemParams>(); Reg<Fdp.Toolkit.Combat.Mountable>();
            Reg<IsEmbarkedTag>();
            Reg<PassengerBuffer>();
            Reg<CarrierStations>();
            Reg<Health>();
            var db = _w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() as Fdp.Toolkit.Tkb.TkbDatabase;
            if (!db!.TryGetByType(DoorGun, out _))
            {
                db.Register(new Fdp.Interfaces.TkbTemplate("door-heli", DoorHeli));
                var g = new Fdp.Interfaces.TkbTemplate("m134", DoorGun);
                g.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun, Range = 1000f, InitialAmmunition = 3000, DamagePerHit = 30,
                      MuzzleVelocity = DoorGunMuzzle } } });
                db.Register(g);
            }
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(DoorHeli) });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            _w.AddComponent(e, new LocomotionChannel());
            _w.AddComponent(e, new WeaponChannel());
            _w.AddComponent(e, new Fdp.Toolkit.Motion.FlightParams { TurnRadiusM = 60f });
            var stations = new CarrierStations { StationMask = (ushort)((1 << 9) | (1 << 11)) };
            float deg = MathF.PI / 180f;
            stations.Seats[9] = new StationSeat { OperatedBy = 8, NeedsGunner = 1, HasArc = 1, TraverseMin = (Fdp.Core.Angle)(20f * deg), TraverseMax = (Fdp.Core.Angle)(160f * deg),
                                                  ElevationMin = (Fdp.Core.Angle)(-90f * deg), ElevationMax = (Fdp.Core.Angle)(90f * deg) };
            stations.Seats[11] = new StationSeat { OperatedBy = 10, NeedsGunner = 1, HasArc = 1, TraverseMin = (Fdp.Core.Angle)(-160f * deg), TraverseMax = (Fdp.Core.Angle)(-20f * deg),
                                                   ElevationMin = (Fdp.Core.Angle)(-90f * deg), ElevationMax = (Fdp.Core.Angle)(90f * deg) };
            _w.AddComponent(e, stations);
            Entity Rider(byte seat, bool gun)
            {
                var r = _w.CreateEntity();
                _w.AddComponent(r, new IsEmbarkedTag { VehicleEntity = e, Seat = seat, Exposed = 1 });
                if (gun)
                {
                    _w.AddComponent(r, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); _w.AddComponent(r, new Fdp.Toolkit.Combat.Mountable());
                    _w.AddComponent(r, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(DoorGun) });
                    _w.AddComponent(r, new WeaponState { Ammo = 3000, MuzzleVelocity = DoorGunMuzzle });
                }
                else _w.AddComponent(r, new Health { Current = 100f, Max = 100f });
                return r;
            }
            leftGunner = Rider(8, false); leftGun = Rider(9, true); rightGunner = Rider(10, false); rightGun = Rider(11, true);
            var list = new PassengerBuffer { Count = 4 };
            list.Passengers[8] = leftGunner; list.Passengers[9] = leftGun; list.Passengers[10] = rightGunner; list.Passengers[11] = rightGun;
            _w.AddComponent(e, list);
            return e;
        }

        private Entity SpawnTechnical(Vector3 at)
        {
            var t = _w.CreateEntity();
            _w.AddComponent(t, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(t, new SimVelocity());
            _w.AddComponent(t, new Health { Current = 100f, Max = 100f });
            return t;
        }

        /// <summary>One frame of a door-gun orbit: the node, the real executor, the stand-in flight at 70 m/s; returns the frame's rounds
        /// as (the gun that fired, the closest the round — the aim's direction at the gun's speed PLUS the helicopter's velocity, A4 — passes
        /// the target).</summary>
        private NodeStatus OrbitStep(ref AirAttackParams p, ref AirAttackState ws, Entity heli, FireAtPointExecutor executor, ref uint entered,
            int frame, Vector3 target, System.Collections.Generic.List<(Entity Gun, float Miss)> shots, params Entity[] guns)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
            var status = AirAttackNodes.Run(ref p, ref ws, heli, _w);
            ref var wc = ref _w.GetComponentRW<WeaponChannel>(heli);
            if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
            {
                if (wc.ActionInstanceId != entered) { executor.OnEnter(heli, ref wc, _w); entered = wc.ActionInstanceId; }
                executor.Execute(heli, ref wc, _w, Dt);
                AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
            }
            foreach (var g in guns)
            {
                ref var w = ref _w.GetComponentRW<WeaponState>(g);
                w.CooldownSecondsRemaining = MathF.Max(0f, w.CooldownSecondsRemaining - Dt);
            }
            _w.Bus.SwapBuffers();
            var at = _w.GetComponentRO<SimTransform>(heli).Position;
            var v = _w.GetComponentRO<SimVelocity>(heli).Linear;
            foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>())
            {
                var round = Vector3.Normalize(i.TargetPoint - at) * DoorGunMuzzle + v;
                float miss = float.MaxValue;
                for (float t = 0f; t < 2f; t += 0.0005f) miss = MathF.Min(miss, Vector3.Distance(at + round * t, target));
                shots.Add((i.Shooter, miss));
            }
            FlyStandIn(heli, 70f, plane: false);
            return status;
        }

        /// <summary>
        /// ⭐ The doors-off UH-60 ordered to Attack a technical from 1.5 km: it picks <b>DoorGunOrbit</b> (it has no gun of its own), flies
        /// onto a 400 m circle round the target at 100 m and goes round COUNTER-CLOCKWISE, the target on its left door — never hovering
        /// (W4) — and only the LEFT M134 fires, every round (from the gun's aim at its speed plus the helicopter's 70 m/s, A4) passing within
        /// 2 m of the target; when the target is destroyed the attack ends, Success.
        /// ✅ Red-proofs (mutants): the turn's sign flipped ⇒ the target on the right door, whose gun is the one that fires ⇒ red; the lead
        /// without the helicopter's velocity ⇒ the rounds miss by ~30 m ⇒ red; the orbit steered AT the target ⇒ it arrives and hovers ⇒ red.
        /// </summary>
        [Fact]
        public void S6d_TheDoorsOffHelicopter_OrbitsTheTarget_ItsLeftDoorGunFires_UntilTheTargetIsDown()
        {
            var heli = SpawnDoorHeli(new Vector3(-1500f, 0f, 100f), out var leftGun, out var rightGun, out _, out _);
            var tech = SpawnTechnical(Vector3.Zero);
            Assert.Equal(AirAttackProfile.DoorGunOrbit, AirAttackProfiles.Pick(_w, heli, out _, out _, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0));
            var p = new AirAttackParams { Target = tech, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(Entity Gun, float Miss)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            bool onCircle = false;
            float nearest = float.MaxValue, farthest = 0f, turned = 0f, lowest = float.MaxValue, slowest = float.MaxValue;
            float last = MathF.Atan2(0f, -1500f);
            int frame = 0;
            for (; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                if (frame == 60 * 80) _w.GetComponentRW<Health>(tech).Current = 0f;   // the target is destroyed after ~2 turns
                status = OrbitStep(ref p, ref ws, heli, executor, ref entered, frame, Vector3.Zero, shots, leftGun, rightGun);
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                float r = new Vector2(at.X, at.Y).Length(), bearing = MathF.Atan2(at.Y, at.X);
                if (!onCircle && r < 1.1f * AirAttackNodes.DefaultOrbitRadiusM) onCircle = true;
                if (!onCircle) { last = bearing; continue; }
                nearest = MathF.Min(nearest, r);
                farthest = MathF.Max(farthest, r);
                lowest = MathF.Min(lowest, at.Z);
                slowest = MathF.Min(slowest, _w.GetComponentRO<SimVelocity>(heli).Linear.Length());
                turned += MathF.IEEERemainder(bearing - last, 2f * MathF.PI);
                last = bearing;
            }

            Assert.True(onCircle, "it reached the orbit");
            Assert.InRange(nearest, 0.75f * AirAttackNodes.DefaultOrbitRadiusM, AirAttackNodes.DefaultOrbitRadiusM);
            Assert.InRange(farthest, AirAttackNodes.DefaultOrbitRadiusM, 1.25f * AirAttackNodes.DefaultOrbitRadiusM);
            Assert.True(turned > 2f * MathF.PI, $"counter-clockwise, more than a full turn: {turned:F2} rad");
            Assert.True(slowest > 60f, $"never hovers (W4): slowest {slowest:F1} m/s on the circle");
            Assert.InRange(lowest, AirAttackNodes.DefaultOrbitHeightAgl - 10f, AirAttackNodes.DefaultOrbitHeightAgl + 10f);
            Assert.True(shots.Count >= 60, $"the door gun fired: {shots.Count} rounds");
            Assert.All(shots, s => Assert.Equal(leftGun, s.Gun));
            Assert.All(shots, s => Assert.True(s.Miss < 2f, $"a round passed {s.Miss:F1} m from the target"));
            Assert.Equal(NodeStatus.Success, status);
            Assert.InRange(frame, 60 * 80, 60 * 80 + 2);
        }

        /// <summary>
        /// ⭐ Vignette ⑤'s rule — <i>"a door gunner shot ⇒ his gun falls silent"</i>: the left gunner is hit mid-orbit ⇒ the left M134 never
        /// fires again, the orbit REVERSES (clockwise) and the right door's gun takes over; the right gunner hit too ⇒ every door gun is
        /// silent ⇒ the attack fails (logged), and no round leaves after it.
        /// ✅ Red-proof (mutant): no reversal ⇒ the right gun never bears ⇒ red.
        /// </summary>
        [Fact]
        public void S6d_ADoorGunnerShot_HisGunFallsSilent_TheOrbitTurnsTheOtherDoorIn()
        {
            var heli = SpawnDoorHeli(new Vector3(-1500f, 0f, 100f), out var leftGun, out var rightGun, out var leftGunner, out var rightGunner);
            var tech = SpawnTechnical(Vector3.Zero);
            var p = new AirAttackParams { Target = tech, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(Entity Gun, float Miss)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            int leftDown = 60 * 40, rightDown = 60 * 90, leftShotsBefore = 0, rightShotsBetween = 0, after = 0;
            float turnedBefore = 0f, turnedAfter = 0f, last = MathF.Atan2(0f, -1500f);
            int frame = 0;
            for (; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                if (frame == leftDown) _w.GetComponentRW<Health>(leftGunner).Current = 0f;
                if (frame == rightDown) _w.GetComponentRW<Health>(rightGunner).Current = 0f;
                int before = shots.Count;
                status = OrbitStep(ref p, ref ws, heli, executor, ref entered, frame, Vector3.Zero, shots, leftGun, rightGun);
                for (int i = before; i < shots.Count; i++)
                {
                    if (frame < leftDown && shots[i].Gun == leftGun) leftShotsBefore++;
                    if (frame >= leftDown && shots[i].Gun == leftGun) Assert.Fail($"the left gun fired at frame {frame}, its gunner down at {leftDown}");
                    if (frame >= leftDown && frame < rightDown && shots[i].Gun == rightGun) rightShotsBetween++;
                    if (frame >= rightDown) after++;
                }
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                float bearing = MathF.Atan2(at.Y, at.X), d = MathF.IEEERemainder(bearing - last, 2f * MathF.PI);
                last = bearing;
                if (frame > leftDown - 60 * 10 && frame < leftDown) turnedBefore += d;
                if (frame > leftDown + 60 * 20 && frame < rightDown) turnedAfter += d;
            }

            Assert.True(leftShotsBefore > 0, "the left gun fired while its gunner stood");
            Assert.True(turnedBefore > 0f, $"counter-clockwise before: {turnedBefore:F2}");
            Assert.True(turnedAfter < -1f, $"clockwise after the left gunner fell: {turnedAfter:F2}");
            Assert.True(rightShotsBetween > 0, "the right door's gun took over");
            Assert.Equal(0, after);
            Assert.Equal(NodeStatus.Failure, status);
            Assert.InRange(frame, rightDown, rightDown + 2);
        }

        /// <summary>
        /// ⭐ A STRIKE (a point, no entity) by the door guns ends after ONE full turn ON THE CIRCLE with rounds out — Success.
        /// ✅ Red-proofs (mutants): the end at two turns ⇒ red; the approach's own turning counted as orbit ⇒ it ends short of a turn
        /// on the circle ⇒ red.
        /// </summary>
        [Fact]
        public void S6d_ADoorGunOrbitOnAPoint_EndsAfterOneFullTurn()
        {
            var heli = SpawnDoorHeli(new Vector3(-1500f, 0f, 100f), out var leftGun, out var rightGun, out _, out _);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(Entity Gun, float Miss)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            int frame = 0;
            bool onCircle = false;
            float turned = 0f, last = 0f;
            for (; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                status = OrbitStep(ref p, ref ws, heli, executor, ref entered, frame, Vector3.Zero, shots, leftGun, rightGun);
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                float bearing = MathF.Atan2(at.Y, at.X);
                if (onCircle) turned += MathF.Abs(MathF.IEEERemainder(bearing - last, 2f * MathF.PI));
                else onCircle = new Vector2(at.X, at.Y).Length() < 1.1f * AirAttackNodes.DefaultOrbitRadiusM;
                last = bearing;
            }
            Assert.Equal(NodeStatus.Success, status);
            Assert.True(turned > 2f * MathF.PI - 0.15f, $"a full turn ON the circle before it ends: {turned:F2} rad");
            Assert.True(shots.Count > 0);
            Assert.InRange(ws.Swept, 2f * MathF.PI, 2f * MathF.PI + 0.1f);
        }

        // ── CE-2191 (§7e) — the aircraft's answer to a missile warning ──────────────────────────────────────────────────────────────

        private const long CmHeli = 9414, TestFlare = 9415, TestChaff = 9416;

        /// <summary>The attack helicopter of <see cref="SpawnHeli"/> with a flare / chaff dispenser as its LAST mount (2), as
        /// <c>NedTkbCatalog.Dispenser</c> gives the AH-64: 60 flares, 60 chaff, 120 rpm.</summary>
        private Entity SpawnCmHeli(Vector3 at, out Entity pod, out Entity dispenser)
        {
            Reg<AmmoLoadout>();
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (!db.TryGetByType(CmHeli, out _))
            {
                var h = new Fdp.Interfaces.TkbTemplate("countermeasure heli", CmHeli);
                h.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
                {
                    new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun, TurretIndex = 0,
                        Range = 1000f, InitialAmmunition = 4000, DamagePerHit = 30 },
                    new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, FixedConeDeg = 8f,
                        Range = 4000f, InitialAmmunition = 38, DamagePerHit = 400 },
                    new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Countermeasure, RateOfFire = 120f,
                        InitialAmmunition = 120, AmmoGuid = TestFlare,
                        Loadout = { new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = TestFlare, Rounds = 60 },
                                    new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = TestChaff, Rounds = 60 } } },
                } });
                db.Register(h);
                db.Register(new Fdp.Interfaces.TkbTemplate("test flare", TestFlare) { DisType = new DISEntityType { Kind = 8, Domain = 2, Category = 2 } });
                db.Register(new Fdp.Interfaces.TkbTemplate("test chaff", TestChaff) { DisType = new DISEntityType { Kind = 8, Domain = 2, Category = 1 } });
            }
            var e = SpawnPlane(at, CmHeli, 4000, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            pod = _w.CreateEntity();
            _w.AddComponent(pod, new WeaponMountInfo { MountIndex = 1 });
            _w.AddComponent(pod, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = e, InstanceId = 1 });
            _w.AddComponent(pod, new WeaponState { Ammo = 38 });
            dispenser = _w.CreateEntity();
            _w.AddComponent(dispenser, new WeaponMountInfo { MountIndex = 2 });
            _w.AddComponent(dispenser, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = e, InstanceId = 2 });
            _w.AddComponent(dispenser, new WeaponState { Ammo = 120, MaxAmmo = 120 });
            _w.AddComponent(dispenser, AmmoLoadout.From(new[]
            {
                new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = TestFlare, Rounds = 60 },
                new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = TestChaff, Rounds = 60 },
            }));
            return e;
        }

        /// <summary>The warning the SimHost's <c>MissileWarningSensingSystem</c> writes on the aircraft's brain: a missile launched from
        /// <paramref name="from"/> (the bearing to it from the aircraft, 0 = north, clockwise).</summary>
        private void Warn(Entity aircraft, Vector3 from, Fdp.Toolkit.Tkb.Domain.GuidanceKind seeker, float timeToImpact, double now)
        {
            Reg<MissileWarning>();
            var at = _w.GetComponentRO<SimTransform>(aircraft).Position;
            float bearing = MathF.Atan2(from.X - at.X, from.Y - at.Y) * (180f / MathF.PI);
            var w = new MissileWarning { At = (SimInstant)now, From = from, BearingDeg = bearing < 0f ? bearing + 360f : bearing, Seeker = seeker, TimeToImpactS = timeToImpact };
            if (_w.HasComponent<MissileWarning>(aircraft)) _w.GetComponentRW<MissileWarning>(aircraft) = w;
            else _w.AddComponent(aircraft, w);
        }

        /// <summary>One frame with the clock: the node, the real weapon executor, the cooldowns drained (the dispenser's too); every
        /// intent of the frame as (mount, ammo, frame).</summary>
        private NodeStatus TimedStep(ref AirAttackParams p, ref AirAttackState ws, Entity aircraft, FireAtPointExecutor executor, ref uint entered,
            int frame, System.Collections.Generic.List<(int Mount, long Ammo, int Frame)> intents, float speed, params Entity[] mounts)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
            var status = AirAttackNodes.Run(ref p, ref ws, aircraft, _w);
            ref var wc = ref _w.GetComponentRW<WeaponChannel>(aircraft);
            if (wc.ActiveAction == CombatConstants.ActionIdFireAtPoint)
            {
                if (wc.ActionInstanceId != entered) { executor.OnEnter(aircraft, ref wc, _w); entered = wc.ActionInstanceId; }
                executor.Execute(aircraft, ref wc, _w, Dt);
                AnswerFired();   // ⭐ Q94 A-3 — the muscle answers every ask "fired" (no FireProcessingSystem in this harness)
            }
            foreach (var m in mounts)
            {
                ref var w = ref _w.GetComponentRW<WeaponState>(m);
                w.CooldownSecondsRemaining = MathF.Max(0f, w.CooldownSecondsRemaining - Dt);
            }
            _w.Bus.SwapBuffers();
            foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>()) intents.Add((i.WeaponIndex, i.AmmoGuid, frame));
            FlyStandIn(aircraft, speed, plane: false);
            return status;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2191</c> (§7e) — a helicopter on a running-fire pass is warned of an infra-red missile launched off its left bow: its
        /// weapons stop at once (no round while it evades), it drops <see cref="AirAttackNodes.DecoySalvo"/> FLARES from its dispenser (one
        /// per 0.5 s interval, the dispenser's 120 rpm — never chaff, the seeker is infra-red), it turns to put the missile on its BEAM and a
        /// little away (its track within 35° of square to the line to the missile, never closing on it) and dives to
        /// <see cref="AirAttackNodes.EvadeHeightAglRotor"/>; when the missile is past it comes round — a fresh run-in, the aborted pass
        /// counted — fires its rockets and gun on the new pass and succeeds.
        /// ✅ Red-proofs (mutants): no evasion stage ⇒ the rockets ripple through the warning ⇒ red; chaff for an infra-red seeker ⇒ red;
        /// the break flown AT the missile ⇒ the track closes on it ⇒ red; no come-round ⇒ the attack ends without a rocket ⇒ red.
        /// </summary>
        // ── ⭐⭐ CE-4617 (B-4; docs/designs/air-attack/DESIGN_Radar_SAM.md RS-6 / RS-10 / RV-8 / RV-9) — the radar warning and the escape ─────

        private Entity Emitter(Vector3 at, ForceId force, RadarMode mode, Entity tracked, float range = 8000f)
        {
            Reg<RadarEmission>(); Reg<RadarWarning>(); Reg<EntityInfo>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new EntityInfo { Name = "SAM", ForceId = force });
            _w.AddComponent(e, new RadarEmission { Mode = mode, TrackedTarget = tracked, RangeM = range, EmitterClass = RadarEmitterClass.AirDefence });
            return e;
        }

        private RadarWarning WarningOf(Entity aircraft)
            => _w.HasComponent<RadarWarning>(aircraft) ? _w.GetComponentRO<RadarWarning>(aircraft) : default;

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-4, RS-10) — the aircraft's radar warning receiver DERIVES its warning from the emitters' replicated state: a radar
        /// of the other side searching with the aircraft in range ⇒ <b>searched</b> (with the bearing to it); tracking THIS aircraft ⇒ <b>tracked</b>;
        /// switched off ⇒ none; out of its range, or a radar of its own side (even tracking it) ⇒ none. 0 B per steady tick.
        /// ✅ Red-proofs (mutants): the side not compared ⇒ the friendly radar warns ⇒ red; the range not compared ⇒ 9 km away warns ⇒ red.
        /// </summary>
        [Fact]
        public void CE4617_TheRadarWarning_SearchedThenTracked_NoneWhenOff_OutOfRange_OrOwnSide()
        {
            Reg<RadarEmission>(); Reg<RadarWarning>(); Reg<EntityInfo>();
            var heli = SpawnHeli(new Vector3(0f, 0f, 150f), out _);
            _w.AddComponent(heli, new EntityInfo { Name = "heli", ForceId = ForceId.Friend });
            var rwr = new Fdp.Toolkit.Perception.Systems.RadarWarningReceiverSystem();
            void Tick() => rwr.Execute(_w, Dt);

            var sam = Emitter(new Vector3(4000f, 0f, 0f), ForceId.Hostile, RadarMode.Search, Entity.Null);
            Tick();
            Assert.Equal(RadarWarningLevel.Searched, WarningOf(heli).Level);
            Assert.Equal(sam, WarningOf(heli).Emitter);
            Assert.InRange(WarningOf(heli).BearingDeg, 89f, 91f);   // east

            ref var e = ref _w.GetComponentRW<RadarEmission>(sam);
            e.Mode = RadarMode.Track; e.TrackedTarget = heli;
            Tick();
            Assert.Equal(RadarWarningLevel.Tracked, WarningOf(heli).Level);

            for (int i = 0; i < 5; i++) Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Tick();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);

            _w.GetComponentRW<RadarEmission>(sam).Mode = RadarMode.Off;
            Tick();
            Assert.Equal(RadarWarningLevel.None, WarningOf(heli).Level);

            Emitter(new Vector3(9000f, 0f, 0f), ForceId.Hostile, RadarMode.Search, Entity.Null);   // beyond its 8 km
            Emitter(new Vector3(1000f, 0f, 0f), ForceId.Friend, RadarMode.Track, heli);             // its own side
            Tick();
            Assert.Equal(RadarWarningLevel.None, WarningOf(heli).Level);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-4, RS-6 / RV-9) — a helicopter on a running-fire pass TRACKED by a radar off its left bow: its weapons stop, it turns
        /// off the radar's bearing (never closing on it) and drops to <see cref="AirAttackNodes.RadarEvadeAglM"/> — below the clutter floor; 8 s
        /// after the track ends it comes round and fires on the new pass, and that aborted pass is NOT counted (a radar abort).
        /// ✅ Red-proofs (mutants): the radar stage removed ⇒ the rockets ripple while tracked ⇒ red; the pass counted ⇒ Passes 1 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4617_ATrackedHelicopter_LeavesTheBearing_DropsBelowTheFloor_ThenComesRound_UncountedPass()
        {
            Reg<RadarWarning>();
            var heli = SpawnCmHeli(new Vector3(-4000f, 300f, 60f), out var pod, out var dispenser);
            var p = new AirAttackParams { Point = Vector3.Zero, AttackHeightAgl = 60f /* CE-2597: the low run; this rail tests the evasion, not the rocket dive */ };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var intents = new System.Collections.Generic.List<(int Mount, long Ammo, int Frame)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            int trackedAt = -1, clearedAt = -1;
            var radar = new Vector3(-1500f, 1800f, 0f);   // off the left bow of a run-in flown east
            float maxCosToRadar = -1f, lowest = float.MaxValue;
            int frame = 0;
            for (; frame < 60 * 300 && status == NodeStatus.Running; frame++)
            {
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                if (trackedAt < 0 && new Vector2(at.X, at.Y).Length() < 3200f) trackedAt = frame;
                bool tracked = trackedAt >= 0 && frame < trackedAt + 60 * 3;
                if (trackedAt >= 0 && !tracked && clearedAt < 0) clearedAt = frame;
                float b = MathF.Atan2(radar.X - at.X, radar.Y - at.Y) * (180f / MathF.PI);
                var w = new RadarWarning { Level = tracked ? RadarWarningLevel.Tracked : RadarWarningLevel.None, From = radar, BearingDeg = b < 0f ? b + 360f : b };
                if (_w.HasComponent<RadarWarning>(heli)) _w.GetComponentRW<RadarWarning>(heli) = w; else _w.AddComponent(heli, w);
                status = TimedStep(ref p, ref ws, heli, executor, ref entered, frame, intents, 60f, heli, pod, dispenser);
                if (tracked && frame > trackedAt + 30)
                {
                    var v = _w.GetComponentRO<SimVelocity>(heli).Linear;
                    var flat = new Vector2(v.X, v.Y);
                    var now = _w.GetComponentRO<SimTransform>(heli).Position;
                    var toRadar = Vector2.Normalize(new Vector2(radar.X - now.X, radar.Y - now.Y));
                    if (flat.LengthSquared() > 1f) maxCosToRadar = MathF.Max(maxCosToRadar, Vector2.Dot(Vector2.Normalize(flat), toRadar));
                }
                if (trackedAt >= 0 && clearedAt < 0 || clearedAt >= 0 && frame < clearedAt + 60 * 8)
                    lowest = MathF.Min(lowest, _w.GetComponentRO<SimTransform>(heli).Position.Z);
            }

            Assert.True(trackedAt > 0, "the track came on the run-in");
            int resumeAt = clearedAt + (int)(AirAttackNodes.RadarClearS / Dt);
            Assert.DoesNotContain(intents, i => i.Frame >= trackedAt + 1 && i.Frame < resumeAt);   // no round while it escapes
            Assert.InRange(maxCosToRadar, -1f, 0.1f);   // off the bearing, never closing on the radar
            Assert.InRange(lowest, AirAttackNodes.RadarEvadeAglM - 3f, AirAttackNodes.RadarEvadeAglM + 4f);   // below the 15 m floor
            Assert.Equal(AirAttackNodes.DefaultRipple, intents.FindAll(i => i.Mount == 1 && i.Frame >= resumeAt).Count);   // the come-round pass fires
            Assert.Equal(0, ws.Passes);   // a radar abort is not a counted pass
            Assert.Equal(NodeStatus.Success, status);
        }

        [Fact]
        public void S7e_AWarnedHelicopter_StopsFiring_DropsFlares_BreaksOntoTheMissilesBeam_ThenComesRound()
        {
            var heli = SpawnCmHeli(new Vector3(-4000f, 300f, 60f), out var pod, out var dispenser);
            var p = new AirAttackParams { Point = Vector3.Zero, AttackHeightAgl = 60f /* CE-2597: the low run; this rail tests the evasion, not the rocket dive */ };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var intents = new System.Collections.Generic.List<(int Mount, long Ammo, int Frame)>();
            uint entered = 0;
            var status = NodeStatus.Running;
            int warnedAt = -1;
            var launcher = new Vector3(-1500f, 1800f, 0f);   // off the left bow of a run-in flown east
            float maxCosToMissile = -1f, lowest = float.MaxValue;
            int frame = 0;
            for (; frame < 60 * 300 && status == NodeStatus.Running; frame++)
            {
                var at = _w.GetComponentRO<SimTransform>(heli).Position;
                if (warnedAt < 0 && new Vector2(at.X, at.Y).Length() < 3200f)
                {
                    warnedAt = frame;
                    Warn(heli, launcher, Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 5f, frame * Dt);
                }
                status = TimedStep(ref p, ref ws, heli, executor, ref entered, frame, intents, 60f, heli, pod, dispenser);
                if (warnedAt >= 0 && frame > warnedAt + 60 * 2 && frame < warnedAt + 60 * 7)
                {
                    var v = _w.GetComponentRO<SimVelocity>(heli).Linear;
                    var flat = new Vector2(v.X, v.Y);
                    var now = _w.GetComponentRO<SimTransform>(heli).Position;
                    var toMissile = Vector2.Normalize(new Vector2(launcher.X - now.X, launcher.Y - now.Y));
                    if (flat.LengthSquared() > 1f) maxCosToMissile = MathF.Max(maxCosToMissile, Vector2.Dot(Vector2.Normalize(flat), toMissile));
                    lowest = MathF.Min(lowest, now.Z);
                }
            }

            Assert.True(warnedAt > 0, "the warning was raised on the run-in");
            int evadeEnd = warnedAt + (int)((5f + AirAttackNodes.EvadeMarginS) / Dt);
            var during = intents.FindAll(i => i.Frame >= warnedAt && i.Frame < evadeEnd);
            Assert.DoesNotContain(during, i => i.Mount != 2);   // no round while it evades
            var flares = intents.FindAll(i => i.Mount == 2);
            Assert.Equal(AirAttackNodes.DecoySalvo, flares.Count);
            Assert.All(flares, f => Assert.Equal(TestFlare, f.Ammo));
            Assert.All(flares, f => Assert.InRange(f.Frame, warnedAt, warnedAt + 60 * 3));
            Assert.Equal(60 - AirAttackNodes.DecoySalvo, Countermeasures.Left(_w, heli, DecoyKind.Flare));
            Assert.Equal(60, Countermeasures.Left(_w, heli, DecoyKind.Chaff));
            Assert.InRange(maxCosToMissile, -1f, MathF.Sin(35f * MathF.PI / 180f));   // on the beam, never closing on the missile
            Assert.InRange(lowest, AirAttackNodes.EvadeHeightAglRotor - 5f, AirAttackNodes.EvadeHeightAglRotor + 10f);
            var rocketsAfter = intents.FindAll(i => i.Mount == 1 && i.Frame >= evadeEnd);
            Assert.Equal(AirAttackNodes.DefaultRipple, rocketsAfter.Count);   // the come-round pass fires
            Assert.True(ws.Passes >= 1, "the aborted pass is counted");
            Assert.Equal(NodeStatus.Success, status);
        }

        /// <summary>
        /// ⭐ <c>CE-2191</c> — the decoy follows the seeker: a radar missile gets CHAFF; a command-guided one (a wire / beam rider no decoy
        /// fools) gets none — the break alone; and a warning older than its missile's flight (an attack that starts after it) is ignored.
        /// ✅ Red-proof (mutant): flares for every seeker ⇒ red.
        /// </summary>
        [Fact]
        public void S7e_TheDecoyFollowsTheSeeker_ChaffForRadar_NoneForCommand_AStaleWarningIsIgnored()
        {
            Assert.Equal(DecoyKind.Flare, AirAttackNodes.DecoyFor(Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed));
            Assert.Equal(DecoyKind.Chaff, AirAttackNodes.DecoyFor(Fdp.Toolkit.Tkb.Domain.GuidanceKind.Radar));
            Assert.Null(AirAttackNodes.DecoyFor(Fdp.Toolkit.Tkb.Domain.GuidanceKind.Command));
            Assert.Null(AirAttackNodes.DecoyFor(Fdp.Toolkit.Tkb.Domain.GuidanceKind.FireAndForget));

            foreach (var (seeker, ammo, decoys) in new[] { (Fdp.Toolkit.Tkb.Domain.GuidanceKind.Radar, TestChaff, AirAttackNodes.DecoySalvo),
                                                           (Fdp.Toolkit.Tkb.Domain.GuidanceKind.Command, 0L, 0) })
            {
                var heli = SpawnCmHeli(new Vector3(-4000f, 300f, 60f), out var pod, out var dispenser);
                var p = new AirAttackParams { Point = Vector3.Zero };
                var ws = default(AirAttackState);
                var executor = new FireAtPointExecutor();
                var intents = new System.Collections.Generic.List<(int Mount, long Ammo, int Frame)>();
                uint entered = 0;
                for (int frame = 0; frame < 60 * 8; frame++)
                {
                    if (frame == 60) Warn(heli, new Vector3(-3000f, 2000f, 0f), seeker, 5f, frame * Dt);
                    TimedStep(ref p, ref ws, heli, executor, ref entered, frame, intents, 60f, heli, pod, dispenser);
                }
                var released = intents.FindAll(i => i.Mount == 2);
                Assert.Equal(decoys, released.Count);
                Assert.All(released, r => Assert.Equal(ammo, r.Ammo));
                // ⭐ CE-4617 (B-2, RV-7) — chaff is held for the missile's END-GAME: warned at 1 s with 5 s to go, none before 3 s
                //   (2 s to go … ≤ CountermeasureSystem.ChaffEndGameS). 🔴 Red-proof: the hold removed ⇒ the first chaff at 1 s.
                if (seeker == Fdp.Toolkit.Tkb.Domain.GuidanceKind.Radar)
                    Assert.All(released, r => Assert.True(r.Frame >= 60 + 2 * 60 - 1, $"chaff at frame {r.Frame}: before the end-game"));
            }

            // a warning raised 30 s before the attack starts (its 5 s missile long gone) changes nothing
            var late = SpawnCmHeli(new Vector3(-4000f, 300f, 60f), out var pod2, out var dispenser2);
            Warn(late, new Vector3(-3000f, 2000f, 0f), Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 5f, 1.0);
            var p2 = new AirAttackParams { Point = Vector3.Zero };
            var ws2 = default(AirAttackState);
            var ex2 = new FireAtPointExecutor();
            var in2 = new System.Collections.Generic.List<(int Mount, long Ammo, int Frame)>();
            uint en2 = 0;
            for (int frame = 60 * 31; frame < 60 * 34; frame++)
                TimedStep(ref p2, ref ws2, late, ex2, ref en2, frame, in2, 60f, late, pod2, dispenser2);
            Assert.DoesNotContain(in2, i => i.Mount == 2);
        }

        /// <summary>
        /// ⭐ <c>CE-2191</c> — a door-gun orbit warned mid-circle breaks (its door gun stops) and, the missile past, goes back to the SAME
        /// orbit — its turn kept, no new pass counted — and its door gun fires again.
        /// ✅ Red-proof (mutant): resuming to a run-in instead of the orbit ⇒ the orbit's turn is lost ⇒ red.
        /// </summary>
        [Fact]
        public void S7e_ADoorGunOrbitWarnedMidCircle_Breaks_ThenResumesTheSameOrbit()
        {
            var heli = SpawnDoorHeli(new Vector3(-1500f, 0f, 100f), out var leftGun, out var rightGun, out _, out _);
            var tech = SpawnTechnical(Vector3.Zero);
            var p = new AirAttackParams { Target = tech, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            var shots = new System.Collections.Generic.List<(Entity Gun, float Miss)>();
            uint entered = 0;
            int warnedAt = -1, firedBefore = 0;
            float sweptAtWarn = 0f;
            for (int frame = 0; frame < 60 * 70; frame++)
            {
                if (warnedAt < 0 && ws.Swept > MathF.PI / 2f)
                {
                    warnedAt = frame;
                    sweptAtWarn = ws.Swept;
                    firedBefore = shots.Count;
                    Warn(heli, new Vector3(1500f, 1500f, 0f), Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 4f, frame * Dt);
                }
                OrbitStep(ref p, ref ws, heli, executor, ref entered, frame, Vector3.Zero, shots, leftGun, rightGun);
                if (warnedAt >= 0 && frame > warnedAt + 2 && frame < warnedAt + 60 * 6)
                    Assert.Equal(firedBefore, shots.Count);   // the door gun is silent while it breaks
            }
            Assert.True(warnedAt > 0, "warned on the circle");
            Assert.True(firedBefore > 0, "the gun fired before the warning");
            Assert.Equal(0, ws.Passes);
            Assert.True(ws.Swept > sweptAtWarn + MathF.PI / 2f, $"the same orbit carried on: swept {sweptAtWarn:F2} → {ws.Swept:F2} rad");
            Assert.True(shots.Count > firedBefore, "the door gun fires again on the resumed orbit");
        }
    
        // ═══════════════════════════════════════════════════════ ⭐ Slice 6e (§9i) — Dive: the FPV drone

        private const long Drone = 9412;
        private const float DroneSpeed = 30f, DroneClimb = 8f, DroneAccel = 15f;

        /// <summary>An FPV drone as <c>NedTkbCatalog.DefineFpvDrone</c> states it: a Rotorcraft that DETONATES on impact, 30 m/s, climbs 8 m/s,
        /// its warhead its mount 0 (450 damage); hostile.</summary>
        private Entity SpawnDrone(Vector3 at, float enduranceSeconds = 0f)
        {
            if (_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is Fdp.Toolkit.Tkb.TkbDatabase db && !db.TryGetByType(Drone, out _))
            {
                var t = new Fdp.Interfaces.TkbTemplate("test fpv drone", Drone);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { InitialAmmunition = 1, Range = 0.8f, DamagePerHit = 450 } } });
                db.Register(t);
            }
            var e = SpawnPlane(at, Drone, 1, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            // ⭐ the FPV drone's own catalogue data (NedTkbCatalog.DefineFpvDrone: 30 m/s, climb 8, 120°/s, 15 m/s², its warhead), flown by the
            //   REAL RotorcraftModel (FlyDrone) — 📐 a stand-in that changed velocity instantly hit an evading tank to 0.1 m while the live
            //   drone, flying along its nose at 15 m/s², overshot it by 10 m and looped into the ground (CE-2213)
            _w.SetComponent(e, Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto
            {
                MaxSpeedMps = DroneSpeed, ClimbMps = DroneClimb, AccelMps2 = DroneAccel, DetonatesOnImpact = true, EnduranceSeconds = enduranceSeconds,
            }));
            _w.AddComponent(e, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Health { Current = 10, Max = 10 });
            _w.SetAuthority<SimTransform>(e, true);   // the air system moves only owned bodies
            _w.AddComponent(e, new EntityInfo { ForceId = ForceId.Hostile });
            // ⭐ devices SD-S2b (D-108) — a drone with an endurance has its ONE battery, full (the flight translator gives a drone type one); FlyDrone drains it
            if (enduranceSeconds > 0f) _w.AddComponent(e, new Fdp.Toolkit.Motion.DroneBattery { Remaining01 = 1f });
            return e;
        }

        private Entity SpawnGround(Vector3 at, float health, bool vehicle, ForceId force)
        {
            var t = _w.CreateEntity();
            _w.AddComponent(t, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(t, new SimVelocity());
            _w.AddComponent(t, new Health { Current = health, Max = health });
            _w.AddComponent(t, new EntityInfo { ForceId = force });
            if (vehicle) _w.AddComponent(t, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Tank });
            return t;
        }

        private unsafe void Remember(Entity drone, params Entity[] contacts)
        {
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            foreach (var c in contacts)
            {
                var at = _w.GetComponentRO<SimTransform>(c).Position;
                mem.EntityIds[mem.Count] = (long)c.PackedValue;
                mem.PositionsX[mem.Count] = at.X; mem.PositionsY[mem.Count] = at.Y; mem.PositionsZ[mem.Count] = at.Z;
                mem.Freshness[mem.Count] = 1f;
                mem.Count++;
            }
            if (_w.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(drone)) _w.SetComponent(drone, mem);
            else _w.AddComponent(drone, mem);
        }

        /// <summary>The stand-in for <c>RotorcraftModel</c>'s point move: horizontal toward the point at up to its speed, braking √(2·a·d);
        /// vertical capped at ±ClimbMps — as the model flies it; ⭐ CE-2211 a strike (arrival radius 0) neither brakes nor caps the dive.</summary>
        private readonly Fdp.Toolkit.Motion.AirMotionSystem _air = new();
        private uint _droneIntent;

        /// <summary>The drone's MoveTo, flown by the real air motion system: the order becomes its NavigationIntent (a new id when it
        /// changes, as MoveToExecutor stamps one), the model moves it, and its status answers the channel.</summary>
        private void FlyDrone(Entity e)
        {
            var move = MoveOf(e);
            ref var intent = ref _w.GetComponentRW<NavigationIntent>(e);
            if (intent.Mode != NavigationMode.DirectPoint || intent.FinalDestination != move.Destination
                || intent.TargetSpeed != move.Speed || intent.ArrivalRadius != move.ArrivalRadius)
                intent = new NavigationIntent
                {
                    Mode = NavigationMode.DirectPoint, FinalDestination = move.Destination, TargetSpeed = move.Speed,
                    ArrivalRadius = move.ArrivalRadius, IntentId = ++_droneIntent,
                };
            _air.Execute(_w, Dt);
            if (_w.HasComponent<Fdp.Toolkit.Motion.DroneBattery>(e)) Fdp.Toolkit.Motion.DroneBatterySystem.Drain(_w, e, Dt);   // ⭐ SD-S2b — the brain's battery step
            var status = _w.GetComponentRO<NavigationStatus>(e);
            _w.GetComponentRW<LocomotionChannel>(e).Status = status.Result == NavigationResult.Arrived && status.IntentId == intent.IntentId
                ? NodeStatus.Success : NodeStatus.Running;
        }

        private NodeStatus DroneStep(ref AirAttackParams p, ref AirAttackState ws, Entity drone, int frame)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
            var status = AirAttackNodes.Run(ref p, ref ws, drone, _w);
            FlyDrone(drone);
            return status;
        }

        /// <summary>
        /// ⭐ §9i ① — an FPV drone ordered to Attack a tank 600 m off: it picks <b>Dive</b> (it detonates on impact), pursues at 60 m above
        /// the tank, begins the dive within height / tan 60° (≈ 35 m, horizontal), every dive point is ON the dive line over the tank's middle
        /// (never below it), it comes down on
        /// it from ABOVE (the last 5 m of descent steeper than 45°), and the attack ends — Success — the frame the tank is destroyed.
        /// ✅ Red-proofs (mutants): no Dive pick ⇒ no profile, Failure at once; the dive never begun (pursue only) ⇒ it hovers 60 m over
        /// the tank ⇒ red; the dive aimed at the pursuit height ⇒ it never comes down ⇒ red.
        /// </summary>
        [Fact]
        public void S6e_AnFpvDrone_PursuesATank_AndDivesOnItFromAbove_UntilItIsDestroyed()
        {
            var drone = SpawnDrone(new Vector3(-600f, 0f, 20f));
            var tank = SpawnGround(Vector3.Zero, 1000f, vehicle: true, ForceId.Friend);
            Assert.Equal(AirAttackProfile.Dive, AirAttackProfiles.Pick(_w, drone, out var mount, out _, entity: true, Hrot.AI.Behaviors.Orders.StrikeTargetKind.Unspecified, 0));
            Assert.Equal(0, mount);
            var p = new AirAttackParams { Target = tank, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var middle = Fdp.Toolkit.Combat.AimPoint.Middle(_w, tank, out _, out _);
            float maxPursuit = 0f, diveStartFlat = -1f;
            var track = new System.Collections.Generic.List<Vector3>();
            NodeStatus status = NodeStatus.Running;
            int frame = 0;
            for (; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                status = DroneStep(ref p, ref ws, drone, frame);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                var dest = MoveOf(drone).Destination;
                // down the dive line: a point on the 60° line over the tank (MC-4a: a look-ahead down it, toward the drone)
                float destFlat = new Vector2(dest.X - middle.X, dest.Y - middle.Y).Length();
                bool diving = ws.Stage == 8 && dest.Z < 59.9f;
                if (diving && ws.Committed == 0 && dest.Z > middle.Z + 0.01f)
                    Assert.InRange(dest.Z - middle.Z, destFlat * MathF.Tan(MathF.PI / 3f) - 0.5f, destFlat * MathF.Tan(MathF.PI / 3f) + 0.5f);
                // ⭐ CE-4621 MC-4a — the COMMITTED order is the one line from the drone through the middle into the ground; every order
                //   before it stays on the dive line, never below the tank's middle
                if (diving && ws.Committed == 0) Assert.True(dest.Z >= middle.Z - 0.01f, $"the dive line is never below the tank's middle: {dest}");
                if (!diving) maxPursuit = MathF.Max(maxPursuit, dest.Z);
                else
                {
                    if (diveStartFlat < 0f) diveStartFlat = new Vector2(at.X, at.Y).Length();
                    track.Add(at);
                }
                if (Vector3.Distance(at, middle) < 1f) break;   // the Muscle's impact would meet the hull here
            }
            Assert.Equal(AirAttackProfile.Dive, ws.Profile);
            Assert.InRange(maxPursuit, 59.9f, 60.1f);                                   // the pursuit at the cruise height above the tank
            Assert.InRange(diveStartFlat, 0f, 36f);                                     // ≤ 60 / tan 60° (+ one frame)
            Assert.True(track.Count > 0 && Vector3.Distance(track[^1], middle) < 1f, $"the drone came down on the tank — last at {(track.Count > 0 ? track[^1] : default)}");
            int k = track.FindIndex(q => q.Z <= middle.Z + 5f);
            var leg = track[^1] - track[Math.Max(0, k - 1)];
            Assert.True(-leg.Z >= new Vector2(leg.X, leg.Y).Length(), $"from above: the last leg {leg}");   // steeper than 45°
            _w.GetComponentRW<Health>(tank).Current = 0f;                               // the warhead's work (DroneImpactSystem)
            Assert.Equal(NodeStatus.Success, DroneStep(ref p, ref ws, drone, ++frame));
        }

        /// <summary>
        /// ⭐ §9i ④ (found live, ua-drone-shelter) — a tank FLEEING at 15 m/s is still hit, from above: the dive LEADS it (its velocity × the
        /// time to reach it) and follows the dive line over it, so the drone comes down on its roof within 40 s.
        /// ✅ Red-proof (mutant): no lead ⇒ red (measured, see §9i). 📐 Live before the fix: it trailed an M1 ~10 m behind at the hull's height
        /// for a minute — the model braked for the point and capped the dive at 8 m/s (CE-2211).
        /// </summary>
        [Fact]
        public void S6e_ADroneDivesOnAFleeingTank_LeadsIt_AndHitsItFromAbove()
        {
            var drone = SpawnDrone(new Vector3(400f, 0f, 60f));
            var tank = SpawnGround(Vector3.Zero, 1000f, vehicle: true, ForceId.Friend);
            var flee = new Vector3(-15f, 0f, 0f);
            _w.GetComponentRW<SimVelocity>(tank).Linear = flee;
            var p = new AirAttackParams { Target = tank, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var track = new System.Collections.Generic.List<Vector3>();
            bool hit = false;
            int frame = 0;
            for (; frame < 60 * 40 && !hit; frame++)
            {
                DroneStep(ref p, ref ws, drone, frame);
                _w.GetComponentRW<SimTransform>(tank).Position += flee * Dt;
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                var middle = Fdp.Toolkit.Combat.AimPoint.Middle(_w, tank, out _, out _);
                track.Add(at - middle);
                hit = Vector3.Distance(at, middle) < 1.5f;
            }
            Assert.True(hit, $"the drone reached the fleeing tank within 40 s — last offset {track[^1]}");
            int k = track.FindIndex(q => q.Z <= 5f);
            var leg = track[^1] - track[Math.Max(0, k - 1)];
            Assert.True(-leg.Z >= new Vector2(leg.X, leg.Y).Length(), $"from above (relative to the tank): the last leg {leg}");
        }

        /// <summary>
        /// ⭐ §9i ⑤ (CE-2212's live run) — a tank EVADING the drone (Exposure Cycle §8's legs: 40 m away from it, swerving ±35° on
        /// alternate sides) is still hit: at 7 and 10 m/s, from three points in its leg cycle, the drone comes within 1.5 m of its middle.
        /// 📐 Measured `2026-10-16`: closest 0.02–0.09 m in all six — so the ~5 m miss seen live is NOT the dive's guidance (the rails fly
        /// with no network between the brain and the flight). ⚠ Measured: the no-lead mutant leaves THIS rail green (at these speeds the 0.2 s
        /// re-aim follows the swerve alone; the fleeing rail is the lead's red-proof) — this rail guards the re-aim against a swerving target.
        /// </summary>
        [Fact]
        public void S6e_ADroneDivesOnAnEvadingTank_ZigZagLegs_AndStillHitsIt()
        {
            var sb = new System.Text.StringBuilder();
            bool all = true;
            int caseNo = 0, hits = 0;
            foreach (float speed in new[] { 7f, 10f })
            foreach (float phase in new[] { 0f, 1.5f, 3f })
            {
                var o = new Vector3(0f, 5000f * (++caseNo), 0f);
                var drone = SpawnDrone(o + new Vector3(400f, 0f, 60f));
                var tank = SpawnGround(o, 1000f, vehicle: true, ForceId.Friend);
                var p = new AirAttackParams { Target = tank, Point = o };
                var ws = default(AirAttackState);
                float best = float.MaxValue; double legT = phase; int side = 0;
                double lastSwerve = double.NegativeInfinity, bestAt = 0;
                for (int frame = 0; frame < 60 * 40; frame++)
                {
                    legT += Dt;
                    if (legT >= 40f / speed) { legT = 0; side ^= 1; lastSwerve = frame * Dt; }
                    float a = MathF.PI + (side == 0 ? 1f : -1f) * 35f * MathF.PI / 180f;   // away from the drone (+x), swerving
                    var v = new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * speed;
                    _w.GetComponentRW<SimVelocity>(tank).Linear = v;
                    DroneStep(ref p, ref ws, drone, frame);
                    _w.GetComponentRW<SimTransform>(tank).Position += v * Dt;
                    var at = _w.GetComponentRO<SimTransform>(drone).Position;
                    var middle = Fdp.Toolkit.Combat.AimPoint.Middle(_w, tank, out _, out _);
                    float d = Vector3.Distance(at, middle);
                    if (d < best) { best = d; bestAt = frame * Dt; }
                    if (at.Z < 0.5f) break;
                }
                // ⭐⭐ CE-4621 MC-4a (R-2122) — the drone re-aims only on what its operator saw OperatorDelaySeconds ago, and not at all after its
                //   commit: a swerve SEEN before that window is still hit (< 1.5 m); one inside it misses by at most the swerve's velocity
                //   change carried over the window, Δv·(commit + delay) — the design's ½·a·T² for an instant swerve
                float window = AirAttackNodes.CommitSeconds + AirAttackNodes.OperatorDelaySeconds;
                bool late = bestAt - lastSwerve < window + (float)AirAttackNodes.DiveSteerPeriod;
                float bound = late ? 2f * speed * MathF.Sin(35f * MathF.PI / 180f) * window : 1.5f;
                sb.Append($"speed {speed} phase {phase}: closest {best:F2} m (swerve {bestAt - lastSwerve:F2} s before, bound {bound:F1}); ");
                all &= best < bound;
                if (!late) hits++;
            }
            Assert.True(all, sb.ToString());
            Assert.True(hits >= 3, $"most dives see the last swerve in time: {sb}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> MC-4a (R-2122; Motorcycle MV-1) — the FPV is beaten only because it COMMITS. A bike crossing at 20 m/s
        /// is hit; the same target breaking sideways at 8 m/s² (a bike's road grip) at time-to-go ≈ 1 s is MISSED — by about ½·a·T² with
        /// T = commit + delay (the design's expected miss: 4.8 m; 📐 measured 4.53 m), at least 0.85 of it; breaking at 3 s out it is still hit (the drone
        /// sees the break in time). ✅ Red-proofs (mutants): no commit (re-aims to the end) ⇒ the late break is hit ⇒ red; the true
        /// operator delay 0 ⇒ the late break is seen in part and the miss falls under half the expected ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(-1f, true)]    // never breaks
        [InlineData(3.0f, true)]   // breaks 3 s out: seen in time
        [InlineData(1.0f, false)]  // breaks at time-to-go 1 s: inside commit + delay
        public void CE4621_MC4a_TheDrone_CommitsOnWhatItSawLate_ALateBreakIsMissed_AnEarlyOneIsHit(float breakAtTgo, bool hit)
        {
            var drone = SpawnDrone(new Vector3(500f, 0f, 60f));
            var bike = SpawnGround(Vector3.Zero, 100f, vehicle: true, ForceId.Friend);
            var p = new AirAttackParams { Target = bike, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var v = new Vector3(0f, 20f, 0f);   // crossing the drone's line of approach at 20 m/s
            const float a = 8f;
            bool broke = false;
            float best = float.MaxValue, turned = 0f;
            for (int frame = 0; frame < 60 * 120; frame++)
            {
                _w.GetComponentRW<SimVelocity>(bike).Linear = v;
                DroneStep(ref p, ref ws, drone, frame);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                var middle = Fdp.Toolkit.Combat.AimPoint.Middle(_w, bike, out _, out _);
                float tgo = Vector3.Distance(at, middle) / DroneSpeed;
                if (breakAtTgo > 0f && !broke && ws.Stage != 0 && tgo <= breakAtTgo && at.Z < 55f) broke = true;
                if (broke && turned < 1f) { v += new Vector3(a, 0f, 0f) * Dt; turned += Dt; }   // the break: 1 s hard across its own track
                _w.GetComponentRW<SimTransform>(bike).Position += v * Dt;
                best = MathF.Min(best, Vector3.Distance(at, middle));
                if (at.Z < 0.3f) break;
            }
            float expected = 0.5f * a * MathF.Pow(0.7f + 0.4f, 2f);   // the DESIGN's commit + delay (FPV §5e), not the constants under test
            if (hit) Assert.True(best < 1.5f, $"hit: closest {best:F2} m");
            else Assert.True(best >= 0.85f * expected, $"missed by about ½·a·T² = {expected:F1} m: closest {best:F2} m");   // 📐 4.53 m; no delay: 3.33
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> M-4 acceptance, the measured share (Motorcycle §6; seeded, in process — the REAL dive guidance and the REAL
        /// rotorcraft model against a bike driven here): 40 seeded dashes — the bike at 18–25 m/s on a random heading, the drone 400–600 m off
        /// within ±90° of that heading (so it can close); only dashes where it DOVE are counted; at the dash's trigger (time-to-go ≤ <c>DashRideBehavior.BreakAtSeconds</c>) the bike turns hard for 1.5 s, at
        /// road grip (8 m/s²) or off-road (4.4 m/s², 0.45 g). Unhurt = the drone's closest pass beyond the warhead's casualty radius (5 m, MV-1).
        /// 📐 Measured `2026-11-16` (status file): no break 0.1–0.8 m (every burst lethal); a road break 2.9–4.9 m (all beyond the 2 m lethal
        /// radius, none beyond the 5 m casualty one); off-road 1.7–2.8 m. ⚠ The design's "unhurt in a measured share" is 0 % at commit 0.7 +
        /// delay 0.4 (max ½·8·1.1² = 4.84 m) — a FINDING for the user, pinned here rather than tuned away.
        /// </summary>
        [Fact]
        public void CE4621_M4_SeededDashes_AgainstTheRealisticFpv_ABreakEscapesTheLethalRadius_NotTheCasualtyOne()
        {
            int Share(int config, float grip, bool breaks, System.Collections.Generic.List<float> found, out string misses)
            {
                var rnd = new System.Random(4621);
                int dived = 0, n = 40;
                var sb = new System.Text.StringBuilder();
                for (int k = 0; k < n; k++)
                {
                    var o = new Vector3(4000f * config, 4000f * k, 0f);
                    float heading = (float)(rnd.NextDouble() * 2 * Math.PI), speed = 18f + (float)rnd.NextDouble() * 7f;
                    // the drone comes from ahead or the side of the bike (within ±90° of its heading): it must be able to close on it
                    float bearing = heading + (float)(rnd.NextDouble() - 0.5) * MathF.PI, dist = 400f + (float)rnd.NextDouble() * 200f;
                    var drone = SpawnDrone(o + new Vector3(MathF.Cos(bearing) * dist, MathF.Sin(bearing) * dist, 60f));
                    var bike = SpawnGround(o, 100f, vehicle: true, ForceId.Friend);
                    var p = new AirAttackParams { Target = bike, Point = o };
                    var ws = default(AirAttackState);
                    var v = new Vector3(MathF.Cos(heading), MathF.Sin(heading), 0f) * speed;
                    float turned = -1f, best = float.MaxValue, side = rnd.Next(2) == 0 ? 1f : -1f;
                    bool dove = false;
                    for (int frame = 0; frame < 60 * 120; frame++)
                    {
                        _w.GetComponentRW<SimVelocity>(bike).Linear = v;
                        DroneStep(ref p, ref ws, drone, frame);
                        var at = _w.GetComponentRO<SimTransform>(drone).Position;
                        var middle = Fdp.Toolkit.Combat.AimPoint.Middle(_w, bike, out _, out _);
                        float tgo = Vector3.Distance(at, middle) / DroneSpeed;
                        dove |= ws.Stage == 8;
                        if (breaks && turned < 0f && ws.Stage == 8 && tgo <= Hrot.AI.Behaviors.Brains.DashRideBehavior.BreakAtSeconds) turned = 0f;
                        if (turned >= 0f && turned < 1.5f)
                        {
                            var lat = Vector3.Normalize(new Vector3(-v.Y, v.X, 0f)) * side;
                            v = Vector3.Normalize(v + lat * grip * Dt) * speed;   // a turn at the grip's lateral acceleration
                            turned += Dt;
                        }
                        _w.GetComponentRW<SimTransform>(bike).Position += v * Dt;
                        best = MathF.Min(best, Vector3.Distance(at, middle));
                        if (at.Z < 0.3f) break;
                    }
                    if (!dove) { sb.Append("- "); continue; }
                    dived++;
                    sb.Append($"{best:F1} ");
                    found.Add(best);
                }
                misses = $"{dived} dived: " + sb;
                return dived;
            }
            var road = new System.Collections.Generic.List<float>(); var dirt = new System.Collections.Generic.List<float>(); var none = new System.Collections.Generic.List<float>();
            Share(0, 8f, true, road, out var r); Share(1, 4.4f, true, dirt, out var d); Share(2, 8f, false, none, out var z);
            float Beyond(System.Collections.Generic.List<float> m, float radius) { int c = 0; foreach (var x in m) if (x > radius) c++; return m.Count > 0 ? c / (float)m.Count : 0f; }
            System.Console.WriteLine($"M-4 beyond 2 m (lethal) / 5 m (casualty): road break {Beyond(road, 2f):P0} / {Beyond(road, 5f):P0} [{r}] · off-road break {Beyond(dirt, 2f):P0} / {Beyond(dirt, 5f):P0} [{d}] · no break {Beyond(none, 2f):P0} / {Beyond(none, 5f):P0} [{z}]");
            Assert.True(road.Count >= 30 && dirt.Count >= 30 && none.Count >= 30, "the drone dove in most dashes");
            Assert.Equal(0f, Beyond(none, 2f));                        // riding on is a hit: every burst inside the lethal radius
            Assert.True(Beyond(road, 2f) >= 0.9f, $"a road break takes the burst out of the lethal radius: [{r}]");
            Assert.True(Beyond(dirt, 2f) >= 0.2f && Beyond(dirt, 2f) < Beyond(road, 2f) + 1e-3f, $"off-road, less: [{d}]");
            // ⚠ FINDING (status file): at commit 0.7 + delay 0.4 the largest miss is ½·8·1.1² = 4.84 m < the 5 m casualty radius ⇒ NO break
            //   leaves the riders UNHURT; the design's "unhurt in a measured share" is 0 % at these numbers — pinned, so a change is seen
            Assert.Equal(0f, Beyond(road, 5f));
        }

        /// <summary>
        /// ⭐ §9i ② — a drone sent to a POINT searches it and dives on what it remembers there: of a tank (1000 hp — its warhead's 450 is
        /// 0.45 of a kill, a vehicle ×1), a rifleman (100 hp — a whole kill, but a person ×0.3) and its OWN side's tank, it picks the
        /// enemy TANK; a contact outside the search radius is passed over.
        /// ✅ Red-proofs (mutants): the person weight 1 ⇒ the rifleman (1.0 &gt; 0.45) ⇒ red; no force test ⇒ its own tank (nearer the point,
        /// the same score) can win ⇒ red.
        /// </summary>
        [Fact]
        public void S6e_ADroneOnAPoint_SearchesIt_AndPicksTheEnemyTank_OverARiflemanAndItsOwnSide()
        {
            var drone = SpawnDrone(new Vector3(-600f, 0f, 60f));
            var own = SpawnGround(new Vector3(5f, 0f, 0f), 1000f, vehicle: true, ForceId.Hostile);
            var rifleman = SpawnGround(new Vector3(-30f, 10f, 0f), 100f, vehicle: false, ForceId.Friend);
            var tank = SpawnGround(new Vector3(80f, 40f, 0f), 1000f, vehicle: true, ForceId.Friend);
            var far = SpawnGround(new Vector3(400f, 0f, 0f), 1000f, vehicle: true, ForceId.Friend);
            Remember(drone, own, far, rifleman, tank);
            Assert.Equal(tank, DroneTargets.Pick(_w, drone, Vector3.Zero, AirAttackNodes.DefaultSearchRadiusM));
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            for (int frame = 0; frame < 5; frame++) DroneStep(ref p, ref ws, drone, frame);
            Assert.Equal(tank, p.Target);                                               // the search handed its pick to the pursuit
            Assert.Equal(Vector3.Zero + new Vector3(80f, 40f, 0f), p.Point);
        }

        private NodeStatus HuntStep(ref DroneHuntParams p, Entity drone, int frame)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt, FrameNumber = frame });   // the perception clock (LastSeenTick) is the frame
            var status = DroneFpvHuntBehavior.Hunt(ref p, drone, _w);
            FlyDrone(drone);
            return status;
        }

        /// <summary>The drone's camera sees <paramref name="contact"/> NOW (its slot stamped this frame) — or, <paramref name="heard"/>, only hears
        /// something at <paramref name="at"/> (an anonymous slot).</summary>
        private unsafe void See(Entity drone, int frame, Entity contact, Vector3 at, bool heard = false)
        {
            var mem = _w.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(drone)
                ? _w.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(drone) : new Fdp.Toolkit.Perception.Components.TargetMemory();
            long id = heard ? -7 : (long)contact.PackedValue;
            int i = 0;
            while (i < mem.Count && mem.EntityIds[i] != id) i++;
            if (i == mem.Count) mem.Count++;
            mem.EntityIds[i] = id;
            mem.PositionsX[i] = at.X; mem.PositionsY[i] = at.Y; mem.PositionsZ[i] = at.Z;
            mem.Freshness[i] = 1f;
            mem.LastSeenTick[i] = (uint)frame;
            mem.Anonymous[i] = heard ? (byte)1 : (byte)0;
            mem.Radius[i] = heard ? 10f : 0f;
            if (_w.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(drone)) _w.SetComponent(drone, mem); else _w.AddComponent(drone, mem);
        }

        /// <summary>
        /// ⭐ <c>CE-13032</c> (Drone_War §5.2) — the hunt TRANSITS low and fast (20 m) to an area 800 m off, then SEARCHES it high (60 m): every
        /// transit frame outside the area flies under 26 m; inside, it climbs over 50 m.
        /// ✅ Red-proof (compiling mutant): the transit at the search height ⇒ red.
        /// </summary>
        [Fact]
        public void CE13032_TheHunt_TransitsLow_ThenSearchesTheAreaHigh()
        {
            var drone = SpawnDrone(new Vector3(-800f, 0f, 20f));
            var p = new DroneHuntParams { Area = Vector3.Zero, RadiusM = 150f };
            float highOutside = 0f, highInside = 0f;
            for (int frame = 0; frame < 60 * 60; frame++)
            {
                Assert.Equal(NodeStatus.Running, HuntStep(ref p, drone, frame));
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                float r = new Vector2(at.X, at.Y).Length();
                if (frame > 60 && r > 250f) highOutside = MathF.Max(highOutside, at.Z);
                if (r < 140f) highInside = MathF.Max(highInside, at.Z);
            }
            Assert.True(highOutside is > 0f and < 26f, $"the transit flies low: {highOutside:F1} m");
            Assert.True(highInside > 50f, $"the search flies high: {highInside:F1} m");
            Assert.Equal(DroneHuntParams.StageSearch, p.Stage);
        }

        /// <summary>
        /// ⭐ <c>CE-13032</c> — a man the drone SEES is dived on; one it LOSES SIGHT OF before the commit (he dropped into a hole) is not dived on
        /// blind: the drone turns to LOITER over his last spot — circling it, never below 30 m — and when he shows again it dives once more. A man it
        /// saw minutes ago is never picked at all.
        /// ✅ Red-proofs (compiling mutants): the lost-sight check off ⇒ it dives on the stale spot ⇒ red; the fresh-only pick off ⇒ it picks the old
        /// contact ⇒ red.
        /// </summary>
        [Fact]
        public void CE13032_ATargetItLosesSightOf_IsLoiteredOver_ThenDivedOnWhenItShowsAgain()
        {
            var drone = SpawnDrone(new Vector3(0f, -700f, 60f));   // far enough that the lost sight comes before the commit
            var man = SpawnGround(new Vector3(40f, 0f, 0f), 100f, vehicle: false, ForceId.Friend);
            var old = SpawnGround(new Vector3(-40f, 0f, 0f), 100f, vehicle: false, ForceId.Friend);
            var p = new DroneHuntParams { Area = Vector3.Zero, RadiusM = 800f, Stage = DroneHuntParams.StageSearch, Started = 1 };
            int frame = 600;
            See(drone, 0, old, new Vector3(-40f, 0f, 0f));   // seen ten seconds ago: never picked
            for (int k = 0; k < 120; k++, frame++) Assert.Equal(NodeStatus.Running, HuntStep(ref p, drone, frame));
            Assert.Equal(DroneHuntParams.StageSearch, p.Stage);
            See(drone, frame, man, new Vector3(40f, 0f, 0f));
            HuntStep(ref p, drone, frame++);
            Assert.Equal(DroneHuntParams.StagePursue, p.Stage);
            Assert.Equal(man, p.Attack.Target);
            for (int k = 0; k < 30; k++, frame++) { See(drone, frame, man, new Vector3(40f, 0f, 0f)); HuntStep(ref p, drone, frame); }
            // he drops out of sight: no more sightings
            float lowest = float.MaxValue;
            for (int k = 0; k < 60 * 45; k++, frame++)   // ~600 m to come: 20 s at 30 m/s, then the circle
            {
                HuntStep(ref p, drone, frame);
                if (p.Stage == DroneHuntParams.StageLoiter) lowest = MathF.Min(lowest, _w.GetComponentRO<SimTransform>(drone).Position.Z);
            }
            Assert.Equal(DroneHuntParams.StageLoiter, p.Stage);
            Assert.Equal(man, p.Lost);
            Assert.True(new Vector2(p.Spot.X - 40f, p.Spot.Y).Length() < 0.5f, "it loiters over where it last saw him");
            Assert.True(lowest > 30f, $"it never dives on the stale spot: lowest {lowest:F1} m");
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(new Vector2(at.X - 40f, at.Y).Length() < 60f, "it circles his spot");
            See(drone, frame, man, new Vector3(40f, 0f, 0f));
            HuntStep(ref p, drone, frame++);
            Assert.Equal(DroneHuntParams.StagePursue, p.Stage);
            Assert.Equal(man, p.Attack.Target);
        }

        [Fact]
        public void CE17000_DroneFpvHunt_LoiterCircle_SweepsAroundTheLostTarget_InsteadOfHoveringStill()
        {
            var drone = SpawnDrone(new Vector3(40f + DroneFpvHuntBehavior.LoiterRadiusM, 0f, DroneFpvHuntBehavior.LoiterHeightAgl));
            var man = SpawnGround(new Vector3(40f, 0f, 0f), 100f, vehicle: false, ForceId.Friend);
            var p = new DroneHuntParams
            {
                Area = Vector3.Zero, RadiusM = 150f, Stage = DroneHuntParams.StageLoiter, Started = 1,
                Lost = man, Spot = new Vector3(40f, 0f, 0f), Until = (SimInstant)120.0,
            };
            float swept = 0f, last = float.NaN;
            for (int frame = 600; frame < 600 + 60 * 15; frame++)
            {
                HuntStep(ref p, drone, frame);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                float b = MathF.Atan2(at.Y, at.X - 40f);
                if (!float.IsNaN(last))
                {
                    float d = b - last;
                    if (d > MathF.PI) d -= 2f * MathF.PI;
                    if (d < -MathF.PI) d += 2f * MathF.PI;
                    swept += d;
                }
                last = b;
            }
            Assert.Equal(DroneHuntParams.StageLoiter, p.Stage);
            Assert.True(MathF.Abs(swept) > MathF.PI, $"the 30 m loiter circle sweeps round the spot instead of stalling on arrival: {swept:F2} rad");
        }

        /// <summary>
        /// ⭐ <c>CE-13032</c> — with nothing SEEN, a spot it only HEARD (an anonymous contact) is BAITED: the drone comes down to hover low (15 m) over
        /// it; the man who fires at it is seen and dived on. A heard spot it has baited is not baited again.
        /// ✅ Red-proof (compiling mutant): no bait (the heard spot ignored) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13032_AHeardSpot_IsBaitedLow_AndTheManWhoShowsIsDivedOn()
        {
            var drone = SpawnDrone(new Vector3(0f, -100f, 60f));
            var man = SpawnGround(new Vector3(30f, 30f, 0f), 100f, vehicle: false, ForceId.Friend);
            var p = new DroneHuntParams { Area = Vector3.Zero, RadiusM = 150f };
            int frame = 600;
            See(drone, frame, Entity.Null, new Vector3(30f, 30f, 0f), heard: true);
            HuntStep(ref p, drone, frame++);
            Assert.Equal(DroneHuntParams.StageBait, p.Stage);
            for (int k = 0; k < 60 * 15; k++, frame++) HuntStep(ref p, drone, frame);
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(at.Z < 20f && new Vector2(at.X - 30f, at.Y - 30f).Length() < 25f, $"it hovers low over the heard spot: {at}");
            See(drone, frame, man, new Vector3(30f, 30f, 0f));
            HuntStep(ref p, drone, frame++);
            Assert.Equal(DroneHuntParams.StagePursue, p.Stage);
            Assert.Equal(man, p.Attack.Target);
            var q = new DroneHuntParams { Area = Vector3.Zero, RadiusM = 150f, Stage = DroneHuntParams.StageSearch, Started = 1, BaitedCount = 1, Baited0 = new Vector3(30f, 30f, 0f) };
            _w.RemoveComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(drone);
            See(drone, frame, Entity.Null, new Vector3(35f, 28f, 0f), heard: true);
            HuntStep(ref q, drone, frame++);
            Assert.Equal(DroneHuntParams.StageSearch, q.Stage);   // the same spot: not baited twice
        }

        /// <summary>
        /// ⭐ <c>CE-13084</c> (Drone_War §14.3 DW-19) — THE attack choice: a tank DRIVING east, a drone north of it (its left) ⇒ STOP it — the LEFT
        /// running gear, low (15°), from its left rear quarter; a drone behind it ⇒ the engine, low, from behind; the same tank STOPPED (or a
        /// finisher's role) ⇒ FINISH it — the engine deck, steep (70°); a man ⇒ the middle. ✅ Red-proof (compiling mutant): moving ignored ⇒ red.
        /// </summary>
        [Fact]
        public void CE13084_TheAttackChoice_StopsAMovingVehicle_FinishesAStoppedOne()
        {
            var tank = SpawnGround(Vector3.Zero, 1000f, vehicle: true, ForceId.Friend);
            _w.SetComponent(tank, new SimVelocity { Linear = new Vector3(8f, 0f, 0f) });
            var a = DroneAttackPlan.For(_w, new Vector3(20f, 200f, 60f), tank, DroneStrikeRole.Any);
            Assert.True(a.Stops);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.VehiclePart.RunningGearL, a.Part);
            Assert.Equal(DroneAttackPlan.LowDiveDeg, a.DiveAngleDeg);
            Assert.True(a.From.Y > 0.5f && a.From.X < 0f, $"from its left rear quarter: {a.From}");
            var behind = DroneAttackPlan.For(_w, new Vector3(-300f, 5f, 60f), tank, DroneStrikeRole.Any);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine, behind.Part);
            Assert.True(behind.Stops && behind.From.X < -0.9f);
            var right = DroneAttackPlan.For(_w, new Vector3(20f, -200f, 60f), tank, DroneStrikeRole.Any);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.VehiclePart.RunningGearR, right.Part);
            var finisher = DroneAttackPlan.For(_w, new Vector3(20f, 200f, 60f), tank, DroneStrikeRole.Finisher);
            Assert.False(finisher.Stops);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine, finisher.Part);
            Assert.Equal(DroneAttackPlan.SteepDiveDeg, finisher.DiveAngleDeg);
            _w.SetComponent(tank, new SimVelocity());
            var stopped = DroneAttackPlan.For(_w, new Vector3(20f, 200f, 60f), tank, DroneStrikeRole.Any);
            Assert.False(stopped.Stops);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine, stopped.Part);
            var man = SpawnGround(new Vector3(50f, 0f, 0f), 100f, vehicle: false, ForceId.Friend);
            Assert.Equal(DroneAttack.NoPart, DroneAttackPlan.For(_w, new Vector3(20f, 200f, 60f), man, DroneStrikeRole.Any).Part);
        }

        /// <summary>
        /// ⭐ <c>CE-13034</c> (DW-4, research L167) — what an FPV picks first: of the enemy's drone team POST (a type carrying <c>DroneHqDto</c>, 800 hp:
        /// the warhead is 0.56 of its kill), a light truck it kills outright (300 hp, a vehicle) and a rifleman, it picks the POST; without the post, a
        /// JAMMER (<c>JammerDto</c>, 1000 hp) over the truck; without both, the truck over the man (unchanged).
        /// ✅ Red-proof (compiling mutant): <c>IsDroneCell</c> ⇒ false ⇒ the truck wins (1.0 &gt; 0.56) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13034_AnFpvPicksTheDroneCellFirst_ThenEw_ThenVehicles_ThenMen()
        {
            Reg<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            const long PostType = 9461, JammerType = 9462;
            var pt = new Fdp.Interfaces.TkbTemplate("test post", PostType); pt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto()); db.Register(pt);
            var jt = new Fdp.Interfaces.TkbTemplate("test jammer 3", JammerType); jt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 100f }); db.Register(jt);
            var drone = SpawnDrone(new Vector3(-600f, 0f, 60f));
            var post = SpawnGround(new Vector3(30f, 0f, 0f), 800f, vehicle: false, ForceId.Friend);
            _w.AddComponent(post, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)PostType });
            var jammer = SpawnGround(new Vector3(-30f, 0f, 0f), 1000f, vehicle: true, ForceId.Friend);
            _w.AddComponent(jammer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)JammerType });
            var truck = SpawnGround(new Vector3(0f, 30f, 0f), 300f, vehicle: true, ForceId.Friend);
            var man = SpawnGround(new Vector3(0f, -30f, 0f), 100f, vehicle: false, ForceId.Friend);
            // ⭐ CE-13294 — a hospital's station carries the launch offsets (Gen.DroneHq) for its ambulances: never a drone cell
            const long StationType = 9463;
            var st = new Fdp.Interfaces.TkbTemplate("test station", StationType);
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto()); st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Service = Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance });
            db.Register(st);
            var station = SpawnGround(new Vector3(20f, 20f, 0f), 800f, vehicle: false, ForceId.Friend);
            _w.AddComponent(station, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            Assert.False(DroneTargets.IsDroneCell(_w, station));
            Assert.True(DroneTargets.IsDroneCell(_w, post) && DroneTargets.IsDroneCell(_w, jammer) && !DroneTargets.IsDroneCell(_w, truck));
            Remember(drone, man, truck, jammer, post);
            Assert.Equal(post, DroneTargets.Pick(_w, drone, Vector3.Zero, AirAttackNodes.DefaultSearchRadiusM));
            Remember(drone, man, truck, jammer);
            Assert.Equal(jammer, DroneTargets.Pick(_w, drone, Vector3.Zero, AirAttackNodes.DefaultSearchRadiusM));
            Remember(drone, man, truck);
            Assert.Equal(truck, DroneTargets.Pick(_w, drone, Vector3.Zero, AirAttackNodes.DefaultSearchRadiusM));
        }

        /// <summary>
        /// ⭐ §9i ② (the search) — with nothing remembered in the area the drone CIRCLES the point at the cruise height (150 m round it), it
        /// does not hover on it; ⭐ ③ the battery — at <c>EnduranceSeconds</c> airborne its <c>DroneBattery</c> is empty (SD-S2b) and it dives straight down where it is.
        /// ✅ Red-proofs (mutants): the circle steered at the point ⇒ it hovers over it ⇒ red; no battery ⇒ it circles on ⇒ red.
        /// </summary>
        [Fact]
        public void S6e_ADroneFindingNothing_CirclesThePoint_ThenItsBatteryEndsInADiveStraightDown()
        {
            var drone = SpawnDrone(new Vector3(-600f, 0f, 60f), enduranceSeconds: 60f);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            float minR = float.MaxValue, maxR = 0f, swept = 0f, last = float.NaN;
            int frame = 0;
            for (; frame < 60 * 59; frame++)
            {
                DroneStep(ref p, ref ws, drone, frame);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                float r = new Vector2(at.X, at.Y).Length();
                if (frame > 60 * 30)   // well after the 600 m approach (20 s at 30 m/s)
                {
                    minR = MathF.Min(minR, r); maxR = MathF.Max(maxR, r);
                    float b = MathF.Atan2(at.Y, at.X);
                    if (!float.IsNaN(last)) { float d = b - last; if (d > MathF.PI) d -= 2f * MathF.PI; if (d < -MathF.PI) d += 2f * MathF.PI; swept += d; }
                    last = b;
                }
            }
            Assert.InRange(minR, 100f, 200f);
            Assert.InRange(maxR, 100f, 200f);
            Assert.True(MathF.Abs(swept) > MathF.PI / 2f, $"it went round: {swept:F2} rad");
            for (; frame < 60 * 62; frame++) DroneStep(ref p, ref ws, drone, frame);
            var here = _w.GetComponentRO<SimTransform>(drone).Position;
            var dest = MoveOf(drone).Destination;
            Assert.Equal(1, ws.BatteryOut);
            Assert.True(new Vector2(dest.X - here.X, dest.Y - here.Y).Length() < 30f * 0.25f && dest.Z <= 0.01f,
                $"straight down: dest {dest}, at {here}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-7028</c> (City Battle R-1c) — the RECON drone circles the area at its height (150 m round the point, it does not hover on it,
        /// it never dives), ⭐ CE-13031 turns HOME at its battery's reserve, and at its battery's end comes down where it is. ✅ Red-proof: the orbit steered at the point ⇒ it hovers on it ⇒ red.
        /// </summary>
        [Fact]
        public void CE7028_AReconDrone_CirclesTheArea_ThenItsBatteryBringsItDown()
        {
            var drone = SpawnDrone(new Vector3(-600f, 0f, 60f), enduranceSeconds: 60f);
            var p = new DroneReconParams { Point = Vector3.Zero, RadiusM = 150f, HeightAgl = 80f };
            float minR = float.MaxValue, maxR = 0f, swept = 0f, last = float.NaN, maxZ = 0f;
            int frame = 0;
            for (; frame < 60 * 47; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
                DroneReconBehavior.Recon(ref p, drone, _w);
                FlyDrone(drone);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                if (frame > 60 * 30)
                {
                    float r = new Vector2(at.X, at.Y).Length();
                    minR = MathF.Min(minR, r); maxR = MathF.Max(maxR, r); maxZ = MathF.Max(maxZ, at.Z);
                    float b = MathF.Atan2(at.Y, at.X);
                    if (!float.IsNaN(last)) { float d = b - last; if (d > MathF.PI) d -= 2f * MathF.PI; if (d < -MathF.PI) d += 2f * MathF.PI; swept += d; }
                    last = b;
                }
            }
            Assert.InRange(minR, 100f, 200f);
            Assert.InRange(maxR, 100f, 200f);
            Assert.True(MathF.Abs(swept) > MathF.PI / 2f, $"it went round: {swept:F2} rad");
            Assert.True(maxZ > 60f, $"at its height: {maxZ:F0} m");
            Assert.Equal(0, p.Down);
            // ⭐ CE-13031 — at its battery's reserve (20 %: 48 s of 60) it turns HOME (where it began, 600 m west); the battery ends on the way
            for (; frame < 60 * 50; frame++) { _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt }); DroneReconBehavior.Recon(ref p, drone, _w); FlyDrone(drone); }
            Assert.Equal(DroneReconParams.StageHome, p.Stage);
            Assert.True(MoveOf(drone).Destination.X < -500f, $"it flies home: dest {MoveOf(drone).Destination}");
            for (; frame < 60 * 62; frame++) { _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt }); DroneReconBehavior.Recon(ref p, drone, _w); FlyDrone(drone); }
            Assert.Equal(1, p.Down);
            var here = _w.GetComponentRO<SimTransform>(drone).Position;
            var dest = MoveOf(drone).Destination;
            Assert.True(new Vector2(dest.X - here.X, dest.Y - here.Y).Length() < 1f && dest.Z <= 0.01f, $"straight down: dest {dest}, at {here}");
        }

        private void ReconStep(ref DroneReconParams p, Entity drone, int frame)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt, FrameNumber = frame });
            DroneReconBehavior.Recon(ref p, drone, _w);
            FlyDrone(drone);
        }

        /// <summary>
        /// ⭐ <c>CE-13031</c> (Drone_War §5.1) — the recon drone FOLLOWS a man its camera sees MOVING (a walker at 2 m/s): its circle moves with him (60 m
        /// round him); when it has not seen him for 8 s it goes back to circling the area. A man standing still is not followed.
        /// ✅ Red-proof (compiling mutant): no Follow (the mover never picked) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13031_AReconDrone_FollowsAManItSeesMoving_ThenReturnsToTheArea()
        {
            var drone = SpawnDrone(new Vector3(150f, 0f, 80f));
            var still = SpawnGround(new Vector3(-50f, 0f, 0f), 100f, vehicle: false, ForceId.Friend);
            var walker = SpawnGround(new Vector3(50f, 50f, 0f), 100f, vehicle: false, ForceId.Friend);
            _w.SetComponent(walker, new SimVelocity { Linear = new Vector3(2f, 0f, 0f) });
            var p = new DroneReconParams { Point = Vector3.Zero, RadiusM = 150f, HeightAgl = 80f };
            int frame = 600;
            See(drone, frame, still, new Vector3(-50f, 0f, 0f));
            ReconStep(ref p, drone, frame++);
            Assert.Equal(DroneReconParams.StageOrbit, p.Stage);   // the still man: no follow
            for (int k = 0; k < 60 * 40; k++, frame++)
            {
                var w = _w.GetComponentRW<SimTransform>(walker).Position += new Vector3(2f * Dt, 0f, 0f);
                See(drone, frame, walker, w);
                ReconStep(ref p, drone, frame);
            }
            Assert.Equal(DroneReconParams.StageFollow, p.Stage);
            Assert.Equal(walker, p.Followed);
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            var wa = _w.GetComponentRO<SimTransform>(walker).Position;
            Assert.True(new Vector2(at.X - wa.X, at.Y - wa.Y).Length() < 100f, $"it keeps him in its circle: {at} vs {wa}");
            for (int k = 0; k < 60 * 10; k++, frame++) ReconStep(ref p, drone, frame);   // he is out of its sight
            Assert.Equal(DroneReconParams.StageOrbit, p.Stage);
        }

        /// <summary>
        /// ⭐ <c>CE-13031</c> — a spot it only HEARD in the area is LINGERED over (a 40 m circle round it) until the camera recognises a man there or 45 s
        /// pass; then back to the area, and that spot is not lingered over again. ✅ Red-proof (compiling mutant): no linger ⇒ red.
        /// </summary>
        [Fact]
        public void CE13031_AReconDrone_LingersOverASpotItOnlyHeard_UntilItRecognisesWhatIsThere()
        {
            var drone = SpawnDrone(new Vector3(150f, 0f, 80f));
            var man = SpawnGround(new Vector3(-60f, 40f, 0f), 100f, vehicle: false, ForceId.Friend);
            var p = new DroneReconParams { Point = Vector3.Zero, RadiusM = 150f, HeightAgl = 80f };
            int frame = 600;
            See(drone, frame, Entity.Null, new Vector3(-60f, 40f, 0f), heard: true);
            ReconStep(ref p, drone, frame++);
            Assert.Equal(DroneReconParams.StageLinger, p.Stage);
            for (int k = 0; k < 60 * 20; k++, frame++) ReconStep(ref p, drone, frame);
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(new Vector2(at.X + 60f, at.Y - 40f).Length() < 70f, $"it circles the heard spot: {at}");
            See(drone, frame, man, new Vector3(-60f, 40f, 0f));   // recognised
            ReconStep(ref p, drone, frame++);
            Assert.Equal(DroneReconParams.StageOrbit, p.Stage);
            for (int k = 0; k < 60; k++, frame++) ReconStep(ref p, drone, frame);
            Assert.Equal(DroneReconParams.StageOrbit, p.Stage);   // the same heard spot is not lingered over twice
        }

        /// <summary>
        /// ⭐ <c>CE-13031</c> — EVADE: a hostile JAMMER it knows of (a remembered contact whose type carries <c>JammerDto</c>, a 100 m bubble) beside its
        /// orbit: the orbit never takes it inside the bubble plus a 50 m margin. ✅ Red-proof (compiling mutant): no keep-out ⇒ red.
        /// </summary>
        [Fact]
        public void CE13031_AReconDrone_KeepsOutOfAKnownJammersBubble()
        {
            Reg<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            const long JammerType = 9463;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var jt = new Fdp.Interfaces.TkbTemplate("test jammer 4", JammerType); jt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 100f }); db.Register(jt);
            var jammer = SpawnGround(new Vector3(150f, 0f, 0f), 1000f, vehicle: true, ForceId.Friend);
            _w.AddComponent(jammer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)JammerType });
            var drone = SpawnDrone(new Vector3(-150f, 0f, 80f));
            var p = new DroneReconParams { Point = Vector3.Zero, RadiusM = 150f, HeightAgl = 80f };
            float nearest = float.MaxValue;
            for (int frame = 600; frame < 600 + 60 * 90; frame++)
            {
                See(drone, 600, jammer, new Vector3(150f, 0f, 0f));   // known (seen once, kept)
                ReconStep(ref p, drone, frame);
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                nearest = MathF.Min(nearest, new Vector2(at.X - 150f, at.Y).Length());
            }
            Assert.True(nearest > 120f, $"never inside the bubble: nearest {nearest:F0} m");
        }

        /// <summary>
        /// ⭐ <c>CE-13031</c> — RETURN HOME: at its battery's reserve (20 %) the recon drone flies to its drone post's LAUNCH POINT (the post's
        /// <c>DroneHqDto</c>: 6 m ahead of it) and lands there — Success. ✅ Red-proof (compiling mutant): home = where it began ⇒ red.
        /// </summary>
        [Fact]
        public void CE13031_AReconDrone_FliesHomeToItsPostAtItsReserve_AndLands()
        {
            Reg<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            const long PostType = 9464;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var pt = new Fdp.Interfaces.TkbTemplate("test post 2", PostType); pt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto()); db.Register(pt);
            var post = SpawnGround(new Vector3(300f, 300f, 0f), 800f, vehicle: false, ForceId.Hostile);
            _w.AddComponent(post, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)PostType });
            var drone = SpawnDrone(new Vector3(0f, -150f, 80f), enduranceSeconds: 600f);
            Reg<Fdp.Toolkit.Motion.DroneHqLink>();
            Reg<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            _w.AddComponent(post, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7700 });
            _w.AddComponent(drone, new Fdp.Toolkit.Motion.DroneHqLink { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(7700)) });
            _w.SetComponent(drone, new Fdp.Toolkit.Motion.DroneBattery { Remaining01 = 0.19f });
            var p = new DroneReconParams { Point = Vector3.Zero, RadiusM = 150f, HeightAgl = 80f };
            var status = NodeStatus.Running;
            for (int frame = 600; frame < 600 + 60 * 60 && status == NodeStatus.Running; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt, FrameNumber = frame });
                status = DroneReconBehavior.Recon(ref p, drone, _w);
                FlyDrone(drone);
                _w.SetComponent(drone, new Fdp.Toolkit.Motion.DroneBattery { Remaining01 = 0.19f });   // held: this rail is about the way home
                var at = _w.GetComponentRO<SimTransform>(drone).Position;
                if (at.Z < 0.3f) _w.SetComponent(drone, new Fdp.Toolkit.Motion.FlightState { Airborne = 0 });
            }
            Assert.Equal(DroneReconParams.StageHome, p.Stage);
            Assert.Equal(NodeStatus.Success, status);
            var home = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(new Vector2(home.X - 306f, home.Y - 300f).Length() < 15f, $"landed at the post's launch point: {home}");
        }

        /// <summary>⭐ <c>CE-7026</c> (City Battle R-1a) — a LANDED drone (its feet on the ground, <c>Airborne</c> 0) given a strike on a point takes off
        /// and flies to search it — the operator's launch. ✅ Red-proof: the drone type without ground contacts ⇒ it stays down ⇒ red.</summary>
        [Fact]
        public void CE7026_ALandedDrone_TakesOffOnItsStrikeOrder()
        {
            var drone = SpawnDrone(new Vector3(0f, 0f, 0f));
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            db.TryGetByType(Drone, out var t);
            t!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity, Length = 0.35f, Width = 0.35f, Height = 0.15f,
                GroundContacts = { new() { Name = "foot", X = 0.12f, Z = -0.075f, WheelRadius = 0.01f, StrutLength = 0.02f } },
            });
            _w.GetComponentRW<Fdp.Toolkit.Motion.FlightState>(drone).Airborne = 0;
            var p = new AirAttackParams { Point = new Vector3(400f, 0f, 0f) };
            var ws = default(AirAttackState);
            for (int frame = 0; frame < 60 * 8; frame++) DroneStep(ref p, ref ws, drone, frame);
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.Equal(1, _w.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(drone).Airborne);
            Assert.True(at.Z > 10f, $"it took off: z {at.Z:F1}");
            Assert.True(at.X > 20f, $"and flies to the point: x {at.X:F1}");
        }

        /// <summary>⭐⭐ <c>CE-2524</c> (CE-4866) — a drone PLACED on the ground beside its operator (<c>Airborne</c> left at the translator's 1 — no scenario can
        /// author it: <c>FlightState</c> is NoScenario) given a strike TAKES OFF too: its move reports <c>TakingOff</c> (the ground phase the impact system
        /// skips) and it climbs. 📐 City battle: all 8 FPVs launched got a plain point move from the ground and burst their warheads on the spot.
        /// 🔴 Red-proof: <c>RotorcraftModel.OnGear</c> back to <c>Airborne</c> 0 only ⇒ no <c>TakingOff</c> ⇒ red.</summary>
        [Fact]
        public void CE2524_APlacedDrone_StillAirborneByDefault_TakesOffOnItsStrikeOrder()
        {
            var drone = SpawnDrone(new Vector3(0f, 0f, 0f));
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            db.TryGetByType(Drone, out var t);
            if (t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>() == null)
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity, Length = 0.35f, Width = 0.35f, Height = 0.15f,
                    GroundContacts = { new() { Name = "foot", X = 0.12f, Z = -0.075f, WheelRadius = 0.01f, StrutLength = 0.02f } },
                });
            Assert.Equal(1, _w.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(drone).Airborne);   // placed: the default, as a scenario leaves it
            var p = new AirAttackParams { Point = new Vector3(400f, 0f, 0f) };
            var ws = default(AirAttackState);
            bool tookOff = false;
            for (int frame = 0; frame < 60 * 8; frame++)
            {
                DroneStep(ref p, ref ws, drone, frame);
                if (frame < 60 && _w.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(drone).Phase == Fdp.Toolkit.Navigation.NavigationPhase.TakingOff) tookOff = true;
            }
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(tookOff, "its first second reports TakingOff (the ground phase the impact system skips)");
            Assert.True(at.Z > 10f, $"it climbed: z {at.Z:F1}");
            Assert.True(at.X > 20f, $"and flies to the point: x {at.X:F1}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-7014</c> (City Battle R-2) — a JAMMER: an FPV pursuing a tank flies into the 200 m bubble of an ENEMY jammer (its TKB type carries
        /// <c>JammerDto</c>) and loses its link — it comes down WHERE IT IS (<c>BatteryOut</c> = jammed), never reaching the tank; outside the bubble it
        /// pursued as before; a jammer of its OWN side spares it. The bubbles are the serial pre-pass's index (<c>DroneJamming.PrepareFrame</c>, called
        /// here as <c>BrainPhase</c> does). ✅ Red-proof: the jammed check dropped ⇒ it pursues on ⇒ red.
        /// ⭐ <c>CE-13022</c> (§5f; was <c>CE-2436</c> A-6's switch) — the third case: the fibre-optic share 1 (also: no component = 1) spares it, the drone reaches the tank;
        /// the first two run at share 0 (every drone radio-guided).
        /// ⭐⭐ <c>CE-13044</c> (Trench_Fighting §11 U-1, R-4415) — ⛔ SUPERSEDED "its own side's jammer spares it": a jammer downs EVERY radio drone, its own side's too,
        /// unless the scenario is DECONFLICTED (<c>FibreOpticShare.Deconflicted</c>). 🔴 Red-proof: the own-side test kept ⇒ the own, not deconflicted row reaches the tank ⇒ red.
        /// The jammer transmits through its emission record (<c>JammerEmissionSystem</c> starts a vehicle jammer).
        /// </summary>
        [Theory]
        [InlineData(false, 0f, false)]
        [InlineData(true, 0f, false)]    // ⭐ U-1 — its own side's jammer downs it too
        [InlineData(true, 0f, true)]     // ⭐ U-1 — unless the scenario is deconflicted
        [InlineData(false, 1f, false)]
        [InlineData(false, -1f, false)]   // −1 = no FibreOpticShare component at all ⇒ 1.0
        public void CE7014_ADroneInAnEnemyJammersBubble_LosesItsLink_AndComesDownWhereItIs(bool ownSide, float share, bool deconflicted)
        {
            SetShare(share, deconflicted);
            JammerCase(ownSide, (ownSide && deconflicted) || share != 0f);
        }

        /// <summary>⭐ CE-13022 — the World Environment's share; a negative value leaves the world with none. ⭐ CE-13044 — and its deconfliction.</summary>
        private Entity SetShare(float share, bool deconflicted = false)
        {
            Reg<Fdp.Toolkit.Motion.FibreOpticShare>();
            if (share < 0f) return Entity.Null;
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Motion.FibreOpticShare { Share = share, Deconflicted = deconflicted ? (byte)1 : (byte)0 });
            return env;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13068</c> slice 2 (Combat_Ugv UG-11, R-4415's rule) — A ROBOT'S CONTROL LINK IS AN EMITTER: a radio robot DRIVEN (moving, its link up) makes its
        /// station — its HQ, the cell — radiate a control link (no radar: <c>IsOn</c> false, it jams nothing); stopped, the station goes quiet; and the ONE direction
        /// finding fixes the CELL after 30 s continuous, as a contact naming no equipment. 🔴 Red-proofs: the system not registering a station ⇒ no emission; the
        /// locator's class rule dropped ⇒ the cell reported as air defence.
        /// </summary>
        [Fact]
        public void CE13068_ADrivenRobotsControlLink_RadiatesFromItsCell_AndIsFixedAfter30s()
        {
            SetShare(0f);
            Reg<Fdp.Toolkit.Perception.Radar.RadarEmission>();
            Reg<Fdp.Toolkit.Motion.DroneLink>();
            Reg<Fdp.Toolkit.Motion.RadioLink>();
            Reg<Fdp.Toolkit.Motion.DroneHqLink>();
            Reg<SimVelocity>();
            Reg<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var hq = _w.CreateEntity();
            _w.AddComponent(hq, new SimTransform { Position = new Vector3(-300f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(hq, new EntityInfo { ForceId = ForceId.Friend });
            _w.AddComponent(hq, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 13068 });
            var robot = _w.CreateEntity();
            _w.AddComponent(robot, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(robot, new EntityInfo { ForceId = ForceId.Friend });
            Reg<Fdp.Toolkit.Scenario.EntityGuid>();
            _w.AddComponent(robot, new Fdp.Toolkit.Scenario.EntityGuid { Value = new System.Guid("13068000-0000-4000-8000-000000000001") });   // a radio robot (no GUID = fibre)
            _w.AddComponent(robot, new Fdp.Toolkit.Motion.DroneLink());
            _w.AddComponent(robot, new Fdp.Toolkit.Motion.RadioLink { Quality = 1f });
            _w.AddComponent(robot, new SimVelocity { Linear = new Vector3(2f, 0f, 0f) });
            _w.AddComponent(robot, new Fdp.Toolkit.Motion.DroneHqLink { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(13068)) });
            var sys = new Fdp.Toolkit.Motion.ControlLinkEmissionSystem();
            _w.SetSingleton(new GlobalTime { TotalTime = 5.0 });
            sys.Execute(_w, 0f);
            Assert.True(_w.HasComponent<Fdp.Toolkit.Perception.Radar.RadarEmission>(hq), "the driven robot's cell does not radiate");
            var e = _w.GetComponentRO<Fdp.Toolkit.Perception.Radar.RadarEmission>(hq);
            Assert.Equal((Fdp.Toolkit.Perception.Radar.RadarMode.Link, Fdp.Toolkit.Perception.Radar.RadarEmitterClass.ControlLink, 5.0), (e.Mode, e.EmitterClass, (double)e.OnSince));
            Assert.False(Fdp.Toolkit.Perception.Radar.RadarEmissions.IsOn(_w, hq));   // no radar
            Assert.True(Fdp.Toolkit.Perception.Radar.RadarEmissions.Radiates(_w, hq, in e));   // but radiating: the direction finding hears it

            _w.SetComponent(robot, new SimVelocity());                                        // it stops
            _w.SetSingleton(new GlobalTime { TotalTime = 6.0 });
            sys.Execute(_w, 0f);
            Assert.Equal(Fdp.Toolkit.Perception.Radar.RadarMode.Off, _w.GetComponentRO<Fdp.Toolkit.Perception.Radar.RadarEmission>(hq).Mode);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment, Fdp.Toolkit.Squad.Command.EmitterLocatingSystem.EquipmentOf(Fdp.Toolkit.Perception.Radar.RadarEmitterClass.ControlLink));
            Assert.NotEqual(Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment, Fdp.Toolkit.Squad.Command.EmitterLocatingSystem.EquipmentOf(Fdp.Toolkit.Perception.Radar.RadarEmitterClass.AirDefence));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13044</c> (Trench_Fighting §6, §11 R-1 / R-5) — a HAND jammer (its type <c>StartsOn = false</c>) jams NOTHING until it is switched on; switched on, its ONE
        /// emission record says <c>Jam</c>, class <c>Jammer</c>, its radius as range, and an enemy radio drone in its bubble is jammed; switched off, nothing again — and the
        /// start system never turns a silent jammer on. A jammer is no RADAR: the radar rule (<c>RadarEmissions.IsOn</c>) says off while it jams. 🔴 Red-proof: the
        /// on / off test dropped from <c>DroneJamming</c> ⇒ the silent jammer jams ⇒ red.
        /// </summary>
        [Fact]
        public void CE13044_AHandJammer_JamsOnlyWhileSwitchedOn_ThroughItsEmissionRecord()
        {
            SetShare(0f);
            Reg<Fdp.Toolkit.Perception.Radar.RadarEmission>();
            Reg<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            const long HandJammer = 9415;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var jt = new Fdp.Interfaces.TkbTemplate("test hand jammer", HandJammer);
            jt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 150f, StartsOn = false });
            db.Register(jt);
            var jammer = _w.CreateEntity();
            _w.AddComponent(jammer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(jammer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)HandJammer });
            _w.AddComponent(jammer, new EntityInfo { ForceId = ForceId.Friend });
            var drone = _w.CreateEntity();
            _w.AddComponent(drone, new EntityInfo { ForceId = ForceId.Hostile });
            var inside = new Vector3(100f, 0f, 30f);
            var start = new Fdp.Toolkit.Motion.JammerEmissionSystem();
            start.Execute(_w, 0f);
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, drone, inside));   // silent: the start system leaves a hand jammer off
            Assert.True(Fdp.Toolkit.Motion.JammerEmissions.Switch(_w, jammer, on: true, now: 12.0));
            var r = _w.GetComponentRO<Fdp.Toolkit.Perception.Radar.RadarEmission>(jammer);
            Assert.Equal((Fdp.Toolkit.Perception.Radar.RadarMode.Jam, Fdp.Toolkit.Perception.Radar.RadarEmitterClass.Jammer, 150f, 12.0),
                         (r.Mode, r.EmitterClass, r.RangeM, (double)r.OnSince));
            Assert.False(Fdp.Toolkit.Perception.Radar.RadarEmissions.IsOn(_w, jammer));   // no radar
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.True(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, drone, inside));
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, drone, new Vector3(200f, 0f, 30f)));   // outside its 150 m
            Fdp.Toolkit.Motion.JammerEmissions.Switch(_w, jammer, on: false, now: 30.0);
            start.Execute(_w, 0f);   // a record there, switched off: never turned back on
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, drone, inside));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13022</c> (DESIGN_FPV_Drone §5f FS-1…FS-3) — <c>DroneJamming.IsFibre</c>: share 1 ⇒ never jammed (in an enemy bubble); 0 ⇒ jammed in a bubble only
        /// (and not outside it); 0.5 ⇒ the draw is fixed per <c>EntityGuid</c> (asked twice, the same) and splits 200 drones near half; no component ⇒ 1.0;
        /// a drone with no <c>EntityGuid</c> is fibre; the share is read in <c>PrepareFrame</c> (a change after it takes effect at the next).
        /// ✅ Red-proofs: <c>Jammed</c> ignoring <c>IsFibre</c> ⇒ the share-1 row · the draw seeded by <c>Random</c> ⇒ the fixed-per-GUID row · the share read in
        /// <c>Jammed</c> instead of <c>PrepareFrame</c> ⇒ the cached row · a default 0 instead of 1 ⇒ the no-component row.
        /// </summary>
        [Fact]
        public void CE13022_TheFibreShare_DecidesWhichDronesAJammerCanDown_ByAFixedDrawPerGuid()
        {
            Reg<Fdp.Toolkit.Scenario.EntityGuid>();
            Reg<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            const long JammerType = 9414;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var jt = new Fdp.Interfaces.TkbTemplate("test jammer 2", JammerType);
            jt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 100f });
            db.Register(jt);
            var jammer = _w.CreateEntity();
            _w.AddComponent(jammer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(jammer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)JammerType });
            _w.AddComponent(jammer, new EntityInfo { ForceId = ForceId.Friend });
            if (_w.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Radar.RadarEmission>()) new Fdp.Toolkit.Motion.JammerEmissionSystem().Execute(_w, 0f);   // ⭐ CE-13044 — it transmits
            var inside = new Vector3(10f, 0f, 20f); var outside = new Vector3(500f, 0f, 20f);

            var d = _w.CreateEntity();
            _w.AddComponent(d, new EntityInfo { ForceId = ForceId.Hostile });
            _w.AddComponent(d, new Fdp.Toolkit.Scenario.EntityGuid(new Guid("f1302201-0000-4000-8000-0000000000aa")));

            // no component ⇒ 1.0
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.True(Fdp.Toolkit.Motion.DroneJamming.IsFibre(_w, d));
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, d, inside));

            // share 1 ⇒ never jammed; share 0 ⇒ jammed in the bubble only
            var env = SetShare(1f);
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, d, inside));
            // ⭐ read in PrepareFrame: a change after it does not take effect until the next
            _w.SetComponent(env, new Fdp.Toolkit.Motion.FibreOpticShare { Share = 0f });
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, d, inside));
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.True(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, d, inside));
            Assert.False(Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, d, outside));

            // 0.5 ⇒ fixed per GUID, ~half of 200
            _w.SetComponent(env, new Fdp.Toolkit.Motion.FibreOpticShare { Share = 0.5f });
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            int fibre = 0;
            var first = new bool[200];
            for (int i = 0; i < 200; i++)
            {
                var x = _w.CreateEntity();
                _w.AddComponent(x, new EntityInfo { ForceId = ForceId.Hostile });
                _w.AddComponent(x, new Fdp.Toolkit.Scenario.EntityGuid(new Guid(i, 7, 9, 1, 2, 3, 4, 5, 6, 7, 8)));
                first[i] = Fdp.Toolkit.Motion.DroneJamming.IsFibre(_w, x);
                Assert.Equal(first[i], Fdp.Toolkit.Motion.DroneJamming.IsFibre(_w, x));       // the same on a second ask
                Assert.Equal(first[i], !Fdp.Toolkit.Motion.DroneJamming.Jammed(_w, x, inside));   // jammed ⇔ radio
                if (first[i]) fibre++;
            }
            Assert.InRange(fibre, 70, 130);
            // a new frame, the same draw
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
            Assert.Equal(Fdp.Toolkit.Motion.DroneJamming.Hash01(new Guid(3, 7, 9, 1, 2, 3, 4, 5, 6, 7, 8)) < 0.5f, first[3]);

            // no EntityGuid ⇒ fibre
            var bare = _w.CreateEntity();
            _w.AddComponent(bare, new EntityInfo { ForceId = ForceId.Hostile });
            Assert.True(Fdp.Toolkit.Motion.DroneJamming.IsFibre(_w, bare));
        }

        private void JammerCase(bool ownSide, bool spared)
        {
            const long JammerType = 9413;
            var drone = SpawnDrone(new Vector3(-600f, 0f, 60f));
            var tank = SpawnGround(Vector3.Zero, 2500f, vehicle: true, ForceId.Friend);
            Remember(drone, tank);
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var jt = new Fdp.Interfaces.TkbTemplate("test jammer", JammerType);
            jt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 200f });
            db.Register(jt);
            var jammer = _w.CreateEntity();
            _w.AddComponent(jammer, new SimTransform { Position = new Vector3(-250f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(jammer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)JammerType });
            _w.AddComponent(jammer, new EntityInfo { ForceId = ownSide ? ForceId.Hostile : ForceId.Friend });
            // ⭐ CE-13044 — a vehicle jammer (StartsOn) transmits through its emission record, started by its system
            Reg<Fdp.Toolkit.Perception.Radar.RadarEmission>();
            new Fdp.Toolkit.Motion.JammerEmissionSystem().Execute(_w, 0f);
            Assert.True(Fdp.Toolkit.Motion.JammerEmissions.Transmits(_w, jammer));

            var p = new AirAttackParams { Target = tank, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            float closest = float.MaxValue;
            int frame = 0;
            for (; frame < 60 * 30 && ws.BatteryOut == 0; frame++)
            {
                Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w);
                DroneStep(ref p, ref ws, drone, frame);
                closest = MathF.Min(closest, new Vector2(_w.GetComponentRO<SimTransform>(drone).Position.X, _w.GetComponentRO<SimTransform>(drone).Position.Y).Length());
            }
            if (spared)
            {
                Assert.Equal(0, ws.BatteryOut);                          // its own side's jammer (or the unjammable rule) spares it: it reached the tank
                Assert.True(closest < 20f, $"it pursued to the tank: closest {closest:F0} m");
                return;
            }
            Assert.Equal(AirAttackNodes.BatteryOutJammed, ws.BatteryOut);
            var here = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.InRange(Vector3.Distance(here, new Vector3(-250f, 0f, here.Z)), 0f, 201f);   // lost inside the bubble
            for (int k = 0; k < 30; k++, frame++) { Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(_w); DroneStep(ref p, ref ws, drone, frame); }
            var dest = MoveOf(drone).Destination;
            var at = _w.GetComponentRO<SimTransform>(drone).Position;
            Assert.True(new Vector2(dest.X - at.X, dest.Y - at.Y).Length() < 30f * 0.25f && dest.Z <= 0.01f, $"straight down: dest {dest}, at {at}");
            Assert.True(new Vector2(at.X, at.Y).Length() > 40f, "it never reached the tank");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2311</c> (HQ-9, Command Chain §8d) — the ARMED SEARCH: an attack helicopter told to search (0, 0), 400 m, flies there at
        /// 150 m; once its memory holds a hostile tank inside the area (and a rifleman 1 km off, outside it) it attacks the TANK; the tank
        /// destroyed, it is back over the area; nothing there for 60 s ⇒ Success. ✅ Red-proofs: the radius ignored ⇒ the far rifleman ·
        /// the re-pick dropped (Success passed up) ⇒ it ends at the first kill · the quiet ignored ⇒ it never ends.
        /// </summary>
        [Fact]
        public void CE2311_AnArmedSearch_FliesThere_AttacksWhatItFindsInTheArea_ThenEndsWhenTheAreaIsQuiet()
        {
            var heli = SpawnHeli(new Vector3(0f, -2000f, 150f), out _);
            var tank = SpawnGround(new Vector3(30f, 20f, 0f), 900f, vehicle: true, ForceId.Hostile);
            var rifleman = SpawnGround(new Vector3(0f, 1000f, 0f), 100f, vehicle: false, ForceId.Hostile);
            var p = new AirArmedSearchParams { Centre = Vector3.Zero, RadiusM = 400f, QuietSeconds = 60f, HeightAgl = 150f };
            var ws = default(AirArmedSearchState);
            _w.SetSingleton(new GlobalTime { TotalTime = 1.0 });
            Assert.Equal(NodeStatus.Running, AirArmedSearchBehavior.Search(ref p, ref ws, heli, _w));
            Assert.Equal((byte)0, ws.Stage);
            Assert.True(Vector3.Distance(MoveOf(heli).Destination, new Vector3(0f, 0f, 150f)) < 0.01f, $"flies to {MoveOf(heli).Destination}");

            Remember(heli, rifleman, tank);
            Assert.Equal(NodeStatus.Running, AirArmedSearchBehavior.Search(ref p, ref ws, heli, _w));
            Assert.Equal((byte)1, ws.Stage);
            Assert.Equal(tank, ws.Attack.Target);

            _w.GetComponentRW<Health>(tank).Current = 0f;                         // destroyed
            _w.SetSingleton(new GlobalTime { TotalTime = 20.0 });
            Assert.Equal(NodeStatus.Running, AirArmedSearchBehavior.Search(ref p, ref ws, heli, _w));
            Assert.Equal((0, 1), (ws.Stage, ws.Kills));

            _w.SetSingleton(new GlobalTime { TotalTime = 40.0 });
            Assert.Equal(NodeStatus.Running, AirArmedSearchBehavior.Search(ref p, ref ws, heli, _w));   // over the area: quiet so far 20 s
            _w.SetSingleton(new GlobalTime { TotalTime = 81.0 });
            Assert.Equal(NodeStatus.Success, AirArmedSearchBehavior.Search(ref p, ref ws, heli, _w));
        }

        // ── ⭐⭐ CE-10002 (air combat AC-9, RV-2 / RV-3) — THE ONE missile defence, on its fighter path ───────────────────────────────

        private Entity Fighter(Vector3 at, Vector3 vel)
        {
            Reg<Fdp.Toolkit.Motion.FighterPilotState>(); Reg<Fdp.Toolkit.Motion.MissileDefenceState>(); Reg<Fdp.Toolkit.Motion.Locomotion>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity { Linear = vel });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
            _w.AddComponent(e, new Fdp.Toolkit.Motion.FighterPilotState { MinAgl = float.MaxValue });
            return e;
        }

        /// <summary>
        /// ⭐ CE-10002 (AC-9) — a fighter's defence: STARTED by the launch only after the pilot's reaction; it reads the LIVE threat from
        /// <see cref="Fdp.Toolkit.Motion.FighterPilotState"/> — an IR missile 6 s out is DRAGGED, at 3 s it is BEAMED; the motion node's reflex
        /// shows as LastDitch; it ENDS when nothing is inbound (not on the launch snapshot's time).
        /// (the mutant that reddens it, not run:) the snapshot's time instead of the live count ⇒ the defence still runs at the end ⇒ red.
        /// </summary>
        [Fact]
        public void CE10002_TheFighterDefence_DragsFar_BeamsNear_EndsWhenNothingIsInbound()
        {
            var jet = Fighter(new Vector3(0f, 0f, 2000f), new Vector3(220f, 0f, 0f));
            var flight = new MissileDefence.Flight { Fighter = true, ReactionS = 0.7f };
            ref var live = ref _w.GetComponentRW<Fdp.Toolkit.Motion.FighterPilotState>(jet);
            live.Inbound = 1; live.ThreatSeeker = Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed; live.ThreatTtiS = 6f; live.ThreatBearingDeg = 270f;
            Warn(jet, new Vector3(-3000f, 0f, 2000f), Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 30f, 10.0);
            var ds = default(Fdp.Toolkit.Motion.MissileDefenceState);

            Assert.False(MissileDefence.Run(_w, jet, ref ds, 10.3, in flight, out _, out _));        // inside the reaction: not yet
            Assert.True(MissileDefence.Run(_w, jet, ref ds, 10.8, in flight, out var m, out bool started));
            Assert.True(started);
            Assert.Equal(Fdp.Toolkit.Motion.Manoeuvre.Drag, m);
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.Drag, ds.Phase);

            _w.GetComponentRW<Fdp.Toolkit.Motion.FighterPilotState>(jet).ThreatTtiS = 3f;
            Assert.True(MissileDefence.Run(_w, jet, ref ds, 12.0, in flight, out m, out _));
            Assert.Equal(Fdp.Toolkit.Motion.Manoeuvre.Beam, m);

            _w.GetComponentRW<Fdp.Toolkit.Motion.FighterPilotState>(jet).LastDitchAt = (SimInstant)12.5;
            Assert.True(MissileDefence.Run(_w, jet, ref ds, 13.0, in flight, out m, out _));
            Assert.Equal(Fdp.Toolkit.Motion.Manoeuvre.LastDitch, m);

            _w.GetComponentRW<Fdp.Toolkit.Motion.FighterPilotState>(jet).Inbound = 0;   // beaten — the snapshot said 30 s
            Assert.False(MissileDefence.Run(_w, jet, ref ds, 14.0, in flight, out _, out _));
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.None, ds.Phase);
            Assert.Equal(1, ds.Count);
        }

        /// <summary>
        /// ⭐ CE-10005 (AC-12, R-10019) — skill on the DEFENCE: a radar missile 6 s out is BEAMED by a Veteran (AC-9), DRAGGED by an Ace (a far
        /// shot runs out of energy behind him); a Rookie never drags (an IR missile 6 s out is beamed). Red-proven: the Ace's reading forced
        /// back to the Veteran's ⇒ the Ace beams ⇒ red.
        /// </summary>
        [Fact]
        public void CE10005_SkillOnTheDefence_TheAceDragsARadarShot_TheRookieNeverDrags()
        {
            Fdp.Toolkit.Motion.MissileDefencePhase PhaseFor(MissileDefence.Reading read, Fdp.Toolkit.Tkb.Domain.GuidanceKind seeker)
            {
                var jet = Fighter(new Vector3(0f, 0f, 2000f), new Vector3(220f, 0f, 0f));
                ref var live = ref _w.GetComponentRW<Fdp.Toolkit.Motion.FighterPilotState>(jet);
                live.Inbound = 1; live.ThreatSeeker = seeker; live.ThreatTtiS = 6f; live.ThreatBearingDeg = 270f;
                Warn(jet, new Vector3(-3000f, 0f, 2000f), seeker, 30f, 10.0);
                var ds = default(Fdp.Toolkit.Motion.MissileDefenceState);
                var flight = new MissileDefence.Flight { Fighter = true, ReactionS = 0.3f, Read = read };
                Assert.True(MissileDefence.Run(_w, jet, ref ds, 10.5, in flight, out _, out _));
                return ds.Phase;
            }
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.Beam, PhaseFor(MissileDefence.Reading.Veteran, Fdp.Toolkit.Tkb.Domain.GuidanceKind.Radar));
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.Drag, PhaseFor(MissileDefence.Reading.Ace, Fdp.Toolkit.Tkb.Domain.GuidanceKind.Radar));
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.Beam, PhaseFor(MissileDefence.Reading.Rookie, Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed));
            Assert.Equal(Fdp.Toolkit.Motion.MissileDefencePhase.Drag, PhaseFor(MissileDefence.Reading.Veteran, Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed));
        }

        /// <summary>
        /// ⭐ CE-10005 (AC-10, R-10020) — the MERGE: the aim point passes the arena's centre 300 m to the pilot's RIGHT (two pilots from opposite
        /// sides pass left-to-left, 600 m apart); the merge ends at the pass (the bandit behind the wing line) or inside 1 km.
        /// </summary>
        [Fact]
        public void CE10005_TheMerge_PassesLeftToLeft_AndEndsAtThePass()
        {
            var arena = new Fdp.Toolkit.Motion.AirArena { Centre = new Vector3(0f, 0f, 100f), RadiusM = 4000f };
            var west = AirCombatNodes.MergePoint(new Vector3(-4000f, 0f, 2000f), in arena);
            var east = AirCombatNodes.MergePoint(new Vector3(4000f, 0f, 2000f), in arena);
            Assert.Equal(-AirCombatNodes.MergeOffsetM, west.Y, 1);   // heading east, its right is south
            Assert.Equal(AirCombatNodes.MergeOffsetM, east.Y, 1);
            Assert.False(AirCombatNodes.Passed(new Vector3(-2000f, -300f, 2000f), new Vector3(220f, 0f, 0f), new Vector3(2000f, 300f, 2000f)));
            Assert.True(AirCombatNodes.Passed(new Vector3(500f, -300f, 2000f), new Vector3(220f, 0f, 0f), new Vector3(-500f, 300f, 2000f)) );
            Assert.True(AirCombatNodes.Passed(new Vector3(-350f, -300f, 2000f), new Vector3(220f, 0f, 0f), new Vector3(350f, 300f, 2000f)));   // inside 1 km
        }

        /// <summary>⭐ <c>CE-18070</c> — the attack orders' own nodes carry the release, so a stopped fight reaches it. 🔴 Red-proof: the deactivator's name wrong ⇒ not found.</summary>
        [Fact]
        public void CE18070_TheAttackOrders_LetTheFightGoWhenStopped()
        {
            var actions = new Fbt.Runtime.ActionRegistry<byte, Fdp.Toolkit.Behavior.BTreeContext>();
            foreach (var blob in new[] { Hrot.AI.Behaviors.Generated.FbtTreeCatalog.GetAirPlatformAttack(null, actions), Hrot.AI.Behaviors.Generated.FbtTreeCatalog.GetAirPlatformStrike(null, actions) })
                Assert.True(actions.TryGetDeactivator(Assert.Single(blob.MethodNames), out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18070</c> — a fight that is over leaves no combat steer standing: he HOLDS (the level orbit, no bandit) — after a plain kill and once clear after a disengage, round a point beside him; stopped in mid-fight, the
        /// same. A hold already flown is left as it is. 🔴 Red-proofs (compiling): the disengage's Hold removed ⇒ Disengage stands · the kill holding only in an arena ⇒ None · the stop's Hold removed ⇒ LeadPursuit stands.
        /// </summary>
        [Theory]
        [InlineData("kill")]
        [InlineData("disengage")]
        [InlineData("stopped")]
        public void CE18070_TheFightOver_HeHoldsWhereHeIs(string end)
        {
            var me = SpawnPlane(new Vector3(1000f, 0f, 2000f));
            _w.GetComponentRW<SimVelocity>(me).Linear = new Vector3(200f, 0f, 0f);
            _w.AddComponent(me, new NavigationIntent { Mode = NavigationMode.AirCombat, IntentId = 3 });
            var bandit = SpawnPlane(new Vector3(3000f, 0f, 2000f));
            _w.AddComponent(bandit, new Health { Current = end == "kill" ? 0f : 100f, Max = 100f });
            _w.AddComponent(me, new Fdp.Toolkit.Motion.AirCombatSteer { Manoeuvre = end == "disengage" ? Fdp.Toolkit.Motion.Manoeuvre.Disengage : Fdp.Toolkit.Motion.Manoeuvre.LeadPursuit, Target = bandit, Throttle = 1f });
            _w.AddComponent(me, new Fdp.Toolkit.Motion.AirCombatState { StartedAt = (SimInstant)1.0, Target = bandit,
                Manoeuvre = end == "disengage" ? Fdp.Toolkit.Motion.Manoeuvre.Disengage : Fdp.Toolkit.Motion.Manoeuvre.LeadPursuit });
            var p = new AirAttackParams { Target = bandit };
            var ws = new AirAttackState { Profile = AirAttackProfile.AirCombat, Home = new Vector3(1500f, 0f, 2000f) };   // 500 m on: clear
            if (end == "stopped") AirAttackNodes.Deactivate_Attack(ref p, ref ws, me, _w);
            else Assert.Equal(NodeStatus.Success, AirCombatNodes.Fight(ref p, ref ws, me, _w, 60.0));

            var hold = _w.GetComponentRO<Fdp.Toolkit.Motion.AirCombatSteer>(me);
            Assert.Equal(Fdp.Toolkit.Motion.Manoeuvre.ReturnToArena, hold.Manoeuvre);
            Assert.True(hold.Target.IsNull);
            Assert.Equal(new Vector3(1000f, Fdp.Toolkit.Motion.FixedWingModel.HoldOrbitM, 2000f), hold.Point);   // to his left: the circle he is on already

            _w.GetComponentRW<SimTransform>(me).Position = new Vector3(5000f, 5000f, 2000f);
            AirAttackNodes.Deactivate_Attack(ref p, ref ws, me, _w);
            Assert.Equal(hold.Point, _w.GetComponentRO<Fdp.Toolkit.Motion.AirCombatSteer>(me).Point);   // the hold stands
        }

        /// <summary>
        /// ⭐ CE-10006 (AC-9, R-10030) — a ROUTE transit (<c>FollowRoute</c>, the shared route action) defends like a Move: a helicopter on its
        /// route is warned of an infra-red launch off its left bow ⇒ the route action stops writing the route, the one <c>MissileDefence</c>
        /// puts a beam break (a MoveTo at the helicopter's evade height, never closing on the missile) on the locomotion channel and asks the
        /// flares; once the missile is past, the route action RE-ACTIVATES (FollowRoute, a new action instance — the motion node resumes at
        /// the waypoint not yet passed, <c>AirRouteTests.CE10006_*</c>). A GROUND unit with the same warning keeps its route.
        /// ✅ Red-proof (mutant, run): the <c>DefendRoute</c> call removed ⇒ the channel stays FollowRoute through the warning ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE10006_ARouteTransit_IsWarned_BreaksOntoTheBeam_DropsFlares_ThenTheRouteResumes()
        {
            var heli = SpawnCmHeli(new Vector3(-4000f, 300f, 120f), out _, out var dispenser);
            _w.GetComponentRW<SimVelocity>(heli).Linear = new Vector3(60f, 0f, 0f);   // flying east
            var route = new CgfNodes.FollowRouteParams { RouteNetworkId = 77, TrajectoryId = 5 };
            _w.SetSingleton(new GlobalTime { TotalTime = 0d });
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteFollowRouteChannel(ref route, heli, _w));
            Assert.Equal(NavigationConstants.ActionIdFollowRoute, _w.GetComponentRO<LocomotionChannel>(heli).ActiveAction);
            uint routeInstance = _w.GetComponentRO<LocomotionChannel>(heli).ActionInstanceId;

            var launcher = new Vector3(-2500f, 1800f, 0f);
            var intents = new System.Collections.Generic.List<(int Mount, long Ammo, int Frame)>();
            bool sawBreak = false; float lowestZ = float.MaxValue, maxCos = -1f;
            int resumedAt = -1;
            for (int frame = 0; frame < 60 * 20; frame++)
            {
                _w.SetSingleton(new GlobalTime { TotalTime = frame * Dt });
                if (frame == 30) Warn(heli, launcher, Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 5f, frame * Dt);
                CgfNodes.Action_WriteFollowRouteChannel(ref route, heli, _w);
                AnswerFired();
                ref var dw = ref _w.GetComponentRW<WeaponState>(dispenser);
                dw.CooldownSecondsRemaining = MathF.Max(0f, dw.CooldownSecondsRemaining - Dt);
                _w.Bus.SwapBuffers();
                foreach (ref readonly var i in _w.Bus.Read<WeaponFireIntent>()) intents.Add((i.WeaponIndex, i.AmmoGuid, frame));
                var ch = _w.GetComponentRO<LocomotionChannel>(heli);
                if (ch.ActiveAction == NavigationConstants.ActionIdMoveTo)
                {
                    sawBreak = true;
                    FlyStandIn(heli, 60f, plane: false);
                    var at = _w.GetComponentRO<SimTransform>(heli).Position;
                    lowestZ = MathF.Min(lowestZ, MoveOf(heli).Destination.Z);
                    var v = _w.GetComponentRO<SimVelocity>(heli).Linear;
                    var toMissile = Vector2.Normalize(new Vector2(launcher.X - at.X, launcher.Y - at.Y));
                    if (v.X * v.X + v.Y * v.Y > 1f) maxCos = MathF.Max(maxCos, Vector2.Dot(Vector2.Normalize(new Vector2(v.X, v.Y)), toMissile));
                }
                else if (sawBreak && resumedAt < 0 && ch.ActiveAction == NavigationConstants.ActionIdFollowRoute) resumedAt = frame;
            }

            Assert.True(sawBreak, "the route transit broke off for the launch");
            Assert.Equal(AirAttackNodes.EvadeHeightAglRotor, lowestZ, 1);                         // the helicopter's evade height (flat ground)
            Assert.InRange(maxCos, -1f, MathF.Sin(35f * MathF.PI / 180f));                          // on the beam, never closing on the missile
            Assert.Contains(intents, i => i.Mount == 2 && i.Ammo == TestFlare);                    // flares, the seeker is infra-red
            Assert.True(resumedAt > 0, "the route re-activated once the missile was past");
            Assert.NotEqual(routeInstance, _w.GetComponentRO<LocomotionChannel>(heli).ActionInstanceId);   // a new route instance (the motion node resumes)

            // a GROUND unit warned on its route keeps the route (DefendRoute is the AIRCRAFT's)
            var tank = SpawnPlane(new Vector3(0f, -3000f, 0f), Plane, 4, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked);
            var groundRoute = new CgfNodes.FollowRouteParams { RouteNetworkId = 78, TrajectoryId = 6 };
            Warn(tank, new Vector3(0f, -1000f, 0f), Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 5f, 0d);
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteFollowRouteChannel(ref groundRoute, tank, _w));
            Assert.Equal(NavigationConstants.ActionIdFollowRoute, _w.GetComponentRO<LocomotionChannel>(tank).ActiveAction);
        }

        /// <summary>
        /// ⭐ CE-10003 (air combat RV-3) — a radar carried by an AIRCRAFT (a fighter's own) tracking a jet does not trigger RS-6's escape;
        /// a ground radar does. (the mutant that reddens it, not run:) the exemption removed ⇒ the aircraft emitter counts ⇒ red.
        /// </summary>
        [Fact]
        public void CE10003_AFightersRadar_DoesNotTriggerTheRadarEscape_AGroundRadarDoes()
        {
            Reg<RadarWarning>();
            var jet = Fighter(new Vector3(0f, 0f, 2000f), new Vector3(220f, 0f, 0f));
            var bandit = Fighter(new Vector3(4000f, 0f, 2000f), new Vector3(-220f, 0f, 0f));
            var ground = _w.CreateEntity();
            _w.AddComponent(ground, new SimTransform { Position = new Vector3(4000f, 0f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(jet, new RadarWarning { Level = RadarWarningLevel.Tracked, Emitter = bandit, BearingDeg = 90f });
            Assert.False(MissileDefence.RadarTracked(_w, jet));
            _w.GetComponentRW<RadarWarning>(jet).Emitter = ground;
            Assert.True(MissileDefence.RadarTracked(_w, jet));
        }
        // ─────────────────────────── ⭐⭐ CE-3490 — the breath attack (docs/designs/air-attack/DESIGN_Breath_Attack.md) ───────────────────────────
        private const long Dragonish = 9480, FlameHeli = 9481, DragonFuel = 9482;
        private const string Houses = """
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "building", "label": "Timber",
                  "building": { "footprint": [[0,0],[8,0],[8,6],[0,6]], "material": "timber",
                    "storeys": [ { "height": 2.8, "walls": [
                      { "from": [0,0], "to": [8,0], "thickness": 0.2 }, { "from": [8,0], "to": [8,6], "thickness": 0.2 },
                      { "from": [8,6], "to": [0,6], "thickness": 0.2 }, { "from": [0,6], "to": [0,0], "thickness": 0.2 } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [0, 0] } },
              { "type": "Feature", "properties": { "kind": "building", "label": "Brick",
                  "building": { "footprint": [[0,0],[8,0],[8,6],[0,6]], "material": "brick",
                    "storeys": [ { "height": 2.8, "walls": [
                      { "from": [0,0], "to": [8,0], "thickness": 0.3 }, { "from": [8,0], "to": [8,6], "thickness": 0.3 },
                      { "from": [8,6], "to": [0,6], "thickness": 0.3 }, { "from": [0,6], "to": [0,0], "thickness": 0.3 } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [0, 300] } } ] }
            """;

        /// <summary>A dragon-like flyer: a rotorcraft whose only weapon is a flamethrower (mount 0, a 50 m / 9° fuel); <paramref name="withGun"/> adds a
        /// machine gun (mount 1) — a "flame helicopter" (BA-8).</summary>
        private Entity SpawnFlyer(Vector3 at, bool withGun = false)
        {
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (!db.TryGetByType(Dragonish, out _))
            {
                var fuel = new Fdp.Interfaces.TkbTemplate("test dragon fire", DragonFuel);
                fuel.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Incendiary, FlameRangeM = 50f, FlameHalfAngleDeg = 9f,
                                                                           FlameIntensity = 1f, BurnSeconds = 60f });
                db.Register(fuel);
                Fdp.Toolkit.Tkb.Domain.WeaponMountDto Breath() => new() { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Flamethrower, AmmoGuid = DragonFuel,
                                                                           Range = 50f, InitialAmmunition = 600 };
                var d = new Fdp.Interfaces.TkbTemplate("test dragon", Dragonish);
                d.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { Breath() } });
                db.Register(d);
                var h = new Fdp.Interfaces.TkbTemplate("test flame helicopter", FlameHeli);
                h.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { Breath(), new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun, Range = 1000f, InitialAmmunition = 4000, DamagePerHit = 30 } } });
                db.Register(h);
            }
            var e = SpawnPlane(at, withGun ? FlameHeli : Dragonish, 600, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            _w.AddComponent(e, new EntityInfo { ForceId = ForceId.Friend });
            return e;
        }

        private Entity SpawnMan(Vector3 at, ForceId force = ForceId.Hostile)
        {
            var m = SpawnGround(at, 100f, vehicle: false, force);
            _w.AddComponent(m, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian });
            return m;
        }

        private void UseHouses() => _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(Houses, "range"));

        /// <summary>The stand-in rotorcraft: straight at the MoveTo at its speed (35 m/s when none), the climb at up to 8 m/s, a hover on its arrival radius.</summary>
        private void FlyRotor(Entity e)
        {
            var move = MoveOf(e);
            ref var tr = ref _w.GetComponentRW<SimTransform>(e);
            var to = move.Destination - tr.Position;
            var flat = new Vector2(to.X, to.Y);
            float speed = move.Speed > 0f ? move.Speed : 35f;
            Vector3 v = Vector3.Zero;
            if (flat.Length() > MathF.Max(move.ArrivalRadius, 0.25f))
            {
                v = new Vector3(Vector2.Normalize(flat) * MathF.Min(speed, flat.Length() / Dt), 0f);
                tr.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(v.Y, v.X));
            }
            if (MathF.Abs(to.Z) > 0.05f) v.Z = MathF.Sign(to.Z) * MathF.Min(MathF.Abs(to.Z) / Dt, 8f);
            bool arrived = flat.Length() <= MathF.Max(move.ArrivalRadius, 0.25f) && MathF.Abs(to.Z) <= 1f;
            _w.GetComponentRW<LocomotionChannel>(e).Status = arrived ? NodeStatus.Success : NodeStatus.Running;
            _w.GetComponentRW<SimVelocity>(e).Linear = v;
            tr.Position += v * Dt;
        }

        /// <summary>
        /// ⭐⭐ CE-3490 BA-1 / BA-5 / BA-8 — the breath is picked for what the flame can light: a dragon against a MAN strafes (BreathPass), against a
        /// TIMBER house hovers (BreathHover); against a BRICK house, an ARMOURED car or under a ROE forbidding incendiaries it has no profile and the attack
        /// fails at once (it never flies off to breathe on nothing). A flame helicopter with a gun breathes on the man and flies RunningFire at the armoured car.
        /// 🔴 Red-proofs: <c>Unlightable</c> returning 0 ⇒ the dragon "attacks" the brick house and the armoured car ⇒ red; the Pick's breath branch removed ⇒
        /// no profile for the man ⇒ red.
        /// </summary>
        [Fact]
        public void CE3490_TheBreath_IsPickedForWhatTheFlameCanLight()
        {
            UseHouses();
            var dragon = SpawnFlyer(new Vector3(-300f, 0f, 60f));
            var man = SpawnMan(new Vector3(0f, -50f, 0f));
            var armoured = SpawnGround(new Vector3(0f, -80f, 0f), 1000f, vehicle: true, ForceId.Hostile);
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var hull = new Fdp.Interfaces.TkbTemplate("test armoured car", 9483);
            hull.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { ArmorFront = 60f, ArmorSide = 45f, ArmorRear = 30f });
            db.Register(hull);
            _w.AddComponent(armoured, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9483L });

            AirAttackProfile? Flown(Entity flyer, Entity target, Vector3 point, StrikeTargetKind kind)
            {
                var p = new AirAttackParams { Target = target, Point = target.IsNull ? point : _w.GetComponentRO<SimTransform>(target).Position, Kind = kind };
                var ws = default(AirAttackState);
                return AirAttackNodes.Run(ref p, ref ws, flyer, _w) == NodeStatus.Failure ? null : ws.Profile;
            }
            Assert.Equal(AirAttackProfile.BreathPass, Flown(dragon, man, default, StrikeTargetKind.Unspecified));
            Assert.Equal(AirAttackProfile.BreathHover, Flown(dragon, Entity.Null, new Vector3(4f, 3f, 0f), StrikeTargetKind.Building));
            Assert.Null(Flown(dragon, Entity.Null, new Vector3(4f, 303f, 0f), StrikeTargetKind.Building));   // brick never burns
            Assert.Null(Flown(dragon, armoured, default, StrikeTargetKind.Unspecified));                     // an armoured hull never burns

            var heli = SpawnFlyer(new Vector3(-300f, 20f, 60f), withGun: true);
            Assert.Equal(AirAttackProfile.BreathPass, Flown(heli, man, default, StrikeTargetKind.Unspecified));
            Assert.Equal(AirAttackProfile.RunningFire, Flown(heli, armoured, default, StrikeTargetKind.Unspecified));   // its gun for what the flame cannot light

            _w.AddComponent(dragon, new Roe { Incendiary = RoeIncendiary.IncendiaryForbidden });
            Assert.Null(Flown(dragon, man, default, StrikeTargetKind.Unspecified));                          // BA-6: the ROE forbids the breath
        }

        /// <summary>
        /// ⭐⭐ CE-3490 BA-2 — the STRAFE: from 600 m out the dragon runs in at 60 m, drops to ~12 m and 10 m/s before the man, breathes ONLY while he is inside
        /// the 50 m reach (every fuel shot from ≤ 52 m, at 15 m up or lower), flies OVER him, climbs out to ≥ 50 m 150 m beyond, and comes back on a line 120°
        /// round — the second pass never on the first's line. 🔴 Red-proofs: the reach check dropped ⇒ shots from 200 m ⇒ red; the 120° turn dropped (the same
        /// line again) ⇒ red.
        /// </summary>
        [Fact]
        public void CE3490_TheBreathPass_StrafesLowOverTheMan_BreathesInReach_ClimbsOut_AndComesBack120DegreesRound()
        {
            var dragon = SpawnFlyer(new Vector3(-600f, 0f, 60f));
            var man = SpawnMan(Vector3.Zero);
            var p = new AirAttackParams { Target = man, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            var firstDir = Vector2.Zero;
            float lowestBreathZ = float.MaxValue, highestBreathZ = 0f, climbOutZ = 0f;
            int passesSeen = 0;
            for (int frame = 0; frame < 60 * 120 && passesSeen < 2; frame++)
            {
                int before = shots.Count;
                byte stage = ws.Stage;
                var status = Step(ref p, ref ws, dragon, executor, ref entered, shots, dragon);
                Assert.True(status == NodeStatus.Running, $"frame {frame}: {status} at stage {ws.Stage} (was {stage}), at {_w.GetComponentRO<SimTransform>(dragon).Position}, shots {shots.Count}, passes {ws.Passes}");
                var at = _w.GetComponentRO<SimTransform>(dragon).Position;
                if (shots.Count > before) { lowestBreathZ = MathF.Min(lowestBreathZ, at.Z); highestBreathZ = MathF.Max(highestBreathZ, at.Z); }
                if (firstDir == Vector2.Zero && ws.Dir != Vector2.Zero) firstDir = ws.Dir;
                if (stage == 13 && ws.Stage == 10)   // out → the next run-in: a pass is done
                {
                    passesSeen++;
                    climbOutZ = MathF.Max(climbOutZ, at.Z);
                }
                FlyRotor(dragon);
            }
            Assert.Equal(2, passesSeen);
            Assert.NotEmpty(shots);
            foreach (var (_, d) in shots) Assert.True(d <= 52f, $"a breath from {d:0} m — outside the 50 m reach");
            Assert.True(highestBreathZ <= 15f, $"breathed from {highestBreathZ:0.0} m up");
            Assert.True(climbOutZ >= 50f, $"climbed out only to {climbOutZ:0} m");
            float cos = Vector2.Dot(firstDir, ws.Dir);
            Assert.True(MathF.Abs(cos - MathF.Cos(2f * 120f * MathF.PI / 180f)) < 0.05f, $"third line {ws.Dir} vs first {firstDir}");
        }

        /// <summary>
        /// ⭐ CE-3490 BA-3 — the line through a GROUP: five hostile men it remembers standing in a north–south row put the pass ALONG the row (a line of men burns
        /// in one pass), though the dragon comes from the west; one man alone ⇒ straight in from where it is. 🔴 Red-proof: the group line dropped ⇒ the pass
        /// runs west–east ⇒ red.
        /// </summary>
        [Fact]
        public void CE3490_ThePass_RunsAlongTheRowOfMenItRemembers()
        {
            var dragon = SpawnFlyer(new Vector3(-600f, 10f, 60f));
            var row = new Entity[5];
            for (int i = 0; i < row.Length; i++) row[i] = SpawnMan(new Vector3(0f, -20f + 10f * i, 0f));
            Remember(dragon, row);
            var p = new AirAttackParams { Point = Vector3.Zero };
            var ws = default(AirAttackState);
            Assert.Equal(NodeStatus.Running, AirAttackNodes.Run(ref p, ref ws, dragon, _w));
            Assert.Equal(AirAttackProfile.BreathPass, ws.Profile);
            Assert.True(MathF.Abs(ws.Dir.Y) > 0.99f, $"the pass runs {ws.Dir}, not along the row");

            var lone = SpawnFlyer(new Vector3(-600f, 0f, 60f));
            Remember(lone, row[2]);
            var p2 = new AirAttackParams { Point = Vector3.Zero };
            var ws2 = default(AirAttackState);
            AirAttackNodes.Run(ref p2, ref ws2, lone, _w);
            Assert.True(ws2.Dir.X > 0.99f, $"a lone man: straight in, got {ws2.Dir}");
        }

        /// <summary>
        /// ⭐⭐ CE-3490 BA-4 — the HOVER on a timber house: the dragon arrives at its station 25 m off the nearest burnable wall, 8 m up, FACING the wall, breathes
        /// on the wall for 3 s (30 fuel shots, every one aimed at the wall), and flies home — Success there. 🔴 Red-proofs: the stand-off at the building's
        /// centre instead of its wall ⇒ red; the breath's 3 s cut to one shot ⇒ red.
        /// </summary>
        [Fact]
        public void CE3490_TheBreathHover_StandsOffTheTimberWall_Breathes3Seconds_AndFliesHome()
        {
            UseHouses();
            var home = new Vector3(-200f, 3f, 40f);
            var dragon = SpawnFlyer(home);
            var p = new AirAttackParams { Point = new Vector3(4f, 3f, 0f), Kind = StrikeTargetKind.Building };
            var ws = default(AirAttackState);
            var executor = new FireAtPointExecutor();
            uint entered = 0;
            var shots = new System.Collections.Generic.List<(int Mount, float Distance)>();
            Vector3 breathAt = default;
            var facing = Vector2.Zero;
            NodeStatus status = NodeStatus.Running;
            for (int frame = 0; frame < 60 * 120 && status == NodeStatus.Running; frame++)
            {
                int before = shots.Count;
                status = Step(ref p, ref ws, dragon, executor, ref entered, shots, dragon);
                if (shots.Count > before && before == 0)
                {
                    breathAt = _w.GetComponentRO<SimTransform>(dragon).Position;
                    facing = new Vector2(Vector3.Transform(Vector3.UnitX, _w.GetComponentRO<SimTransform>(dragon).Rotation).X,
                                         Vector3.Transform(Vector3.UnitX, _w.GetComponentRO<SimTransform>(dragon).Rotation).Y);
                }
                FlyRotor(dragon);
            }
            Assert.True(status == NodeStatus.Success, $"{status} at stage {ws.Stage}, at {_w.GetComponentRO<SimTransform>(dragon).Position}, shots {shots.Count}, hover {ws.HoverAt} wall {ws.WallAim}");
            Assert.Equal(30, shots.Count);
            // the west wall (x = 0) is the nearest from the west: the station 25 m off it, 8 m up, facing east
            Assert.InRange(breathAt.X, -26.5f, -23.5f);
            Assert.InRange(breathAt.Z, 6.5f, 9.5f);
            Assert.True(facing.X > 0.9f, $"facing {facing}, not the wall");
            foreach (var (_, d) in shots) Assert.InRange(d, 23f, 27f);   // every shot at the wall, 25 m off
            var end = _w.GetComponentRO<SimTransform>(dragon).Position;
            Assert.True(new Vector2(end.X - home.X, end.Y - home.Y).Length() <= AirOrderNodes.DefaultArrivalRadius + 1f, $"ended at {end}");
        }

        // ── ⭐⭐ CE-4619 (RS-6b; docs/designs/air-attack/DESIGN_Radar_SAM.md §8) — a transit and a drone escape a tracking radar ────────────

        private void Track(Entity aircraft, Vector3 radar, bool on)
        {
            Reg<RadarWarning>();
            var at = _w.GetComponentRO<SimTransform>(aircraft).Position;
            float b = MathF.Atan2(radar.X - at.X, radar.Y - at.Y) * (180f / MathF.PI);
            var w = new RadarWarning { Level = on ? RadarWarningLevel.Tracked : RadarWarningLevel.None, From = radar, BearingDeg = b < 0f ? b + 360f : b };
            if (_w.HasComponent<RadarWarning>(aircraft)) _w.GetComponentRW<RadarWarning>(aircraft) = w; else _w.AddComponent(aircraft, w);
        }

        private bool TransitDefend(Entity e, double now)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = now });
            return AirOrderNodes.Defend(e, _w, new Vector3(4000f, 0f, 120f), 120f, 60f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4619</c> RS-6b ①③ — a transit helicopter (no <c>MissileDefenceState</c> yet) TRACKED by a radar east of it: the state is ADDED WITH its
        /// value (the parallel rule), the issued point is ON to its goal (it flies on, low — under the clutter floor the radar cannot see it) at <see cref="AirAttackNodes.RadarEvadeAglM"/> above the ground; it
        /// keeps escaping for <see cref="AirAttackNodes.RadarClearS"/> after the track ends, then <c>Defend</c> is false (the leg resumes). A missile
        /// warning beats the radar (the missile's evade height, not the radar's).
        /// ✅ Red-proofs (mutants): <c>Transit</c> not called by <c>Defend</c> ⇒ no escape ⇒ red; <c>RadarUntil</c> not renewed ⇒ false at once ⇒ red.
        /// </summary>
        [Fact]
        public void CE4619_ATrackedTransit_FliesOnLowAt10mAgl_HoldsEightSeconds_AMissileBeatsTheRadar()
        {
            Reg<Fdp.Toolkit.Motion.MissileDefenceState>(); Reg<MissileWarning>();
            var heli = SpawnCmHeli(new Vector3(-1000f, 0f, 120f), out _, out _);
            var radar = new Vector3(2000f, 0f, 0f);   // east, dead ahead of an eastbound transit
            _w.GetComponentRW<SimVelocity>(heli).Linear = new Vector3(60f, 0f, 0f);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Motion.MissileDefenceState>(heli));
            Assert.False(TransitDefend(heli, 0d));   // not tracked: the transit's own leg
            Track(heli, radar, true);
            Assert.True(TransitDefend(heli, 1d));
            Assert.True(_w.HasComponent<Fdp.Toolkit.Motion.MissileDefenceState>(heli));   // added WITH its value
            Assert.Equal(1d + AirAttackNodes.RadarClearS, (double)_w.GetComponentRO<Fdp.Toolkit.Motion.MissileDefenceState>(heli).RadarUntil, 3);
            var move = MoveOf(heli);
            var at = _w.GetComponentRO<SimTransform>(heli).Position;
            Assert.Equal(AirAttackNodes.RadarEvadeAglM, move.Destination.Z, 2);   // 10 m above the (flat) ground
            // ⭐ a transit flies ON to its goal, low — under the clutter floor the radar cannot see it (rs-transit-react: turning away, it never arrived)
            Assert.Equal(4000f, move.Destination.X, 1); Assert.Equal(0f, move.Destination.Y, 1);
            // the track ends: it keeps escaping 8 s, then the leg resumes
            Track(heli, radar, false);
            // ⭐ still above the clutter floor: the escape COMPLETES its descent (the hold stays 8 s ahead) — a brief track never sends it back up
            Assert.True(TransitDefend(heli, 5d));   // a brain asks every tick: each ask above the floor renews the hold
            Assert.True(TransitDefend(heli, 1d + AirAttackNodes.RadarClearS + 0.1d));
            // down at 10 m: the hold ends 8 s after it last moved the clock, then the leg resumes
            _w.GetComponentRW<SimTransform>(heli).Position = new Vector3(-1000f, 0f, AirAttackNodes.RadarEvadeAglM);
            double held = (double)_w.GetComponentRO<Fdp.Toolkit.Motion.MissileDefenceState>(heli).RadarUntil;
            Assert.True(TransitDefend(heli, held - 0.1d));
            Assert.False(TransitDefend(heli, held + 0.1d));

            // a missile beats the radar: tracked AND warned ⇒ the missile defence (its evade height), not the radar's 10 m
            var heli2 = SpawnCmHeli(new Vector3(-4000f, 300f, 120f), out _, out _);
            Track(heli2, radar, true);
            Warn(heli2, new Vector3(-2500f, 1800f, 0f), Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, 5f, 1d);
            Assert.True(TransitDefend(heli2, 1.1d));   // tracked: the radar leg until the pilot has reacted to the launch
            Assert.True(TransitDefend(heli2, 3d));
            Assert.NotEqual(0, (int)_w.GetComponentRO<Fdp.Toolkit.Motion.MissileDefenceState>(heli2).Phase);
            Assert.Equal(AirAttackNodes.EvadeHeightAglRotor, MoveOf(heli2).Destination.Z, 1);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4619</c> RS-6b ② — a DIVE drone (an FPV) TRACKED before its commit escapes (on to its target, 10 m above the ground) and
        /// re-aims when the track is gone; past the commit (<c>ws.Committed</c>) a track changes nothing (MC-4a: the line into the ground is never re-aimed).
        /// ✅ Red-proof (mutant): the <c>Committed == 0</c> guard removed ⇒ the committed drone escapes ⇒ red.
        /// </summary>
        [Fact]
        public void CE4619_ADiveDroneTrackedBeforeItsCommit_Escapes_PastTheCommit_DoesNot()
        {
            Reg<Fdp.Toolkit.Motion.MissileDefenceState>(); Reg<MissileWarning>();
            var radar = new Vector3(0f, 3000f, 0f);   // north
            var drone = SpawnDrone(new Vector3(-300f, 0f, 60f));
            var tank = SpawnGround(Vector3.Zero, 1000f, vehicle: true, ForceId.Friend);
            var p = new AirAttackParams { Target = tank, Point = Vector3.Zero };
            var ws = default(AirAttackState);
            int frame = 0;
            for (; frame < 60 * 3; frame++) DroneStep(ref p, ref ws, drone, frame);   // pursuing, not tracked
            Assert.Equal(0, ws.Committed);
            Assert.True(MoveOf(drone).Destination.Z > 20f, "it pursues at height");
            Track(drone, radar, true);
            DroneStep(ref p, ref ws, drone, frame++);
            Assert.Equal(AirAttackNodes.RadarEvadeAglM, MoveOf(drone).Destination.Z, 2);   // escaping, 10 m AGL
            Assert.Equal(0f, MoveOf(drone).Destination.X, 1); Assert.Equal(0f, MoveOf(drone).Destination.Y, 1);   // on to its target, low
            Track(drone, radar, false);
            for (int i = 0; i < 60 * 30; i++, frame++) DroneStep(ref p, ref ws, drone, frame);   // down below the floor, the 8 s hold, then it re-aims at the tank
            Assert.True(MoveOf(drone).Destination.Z > 20f || ws.Committed != 0, "back on the pursuit");

            // past the commit: tracked ⇒ unchanged
            var drone2 = SpawnDrone(new Vector3(-300f, 0f, 60f));
            var p2 = new AirAttackParams { Target = tank, Point = Vector3.Zero };
            var ws2 = default(AirAttackState);
            for (int f = 0; f < 60 * 40 && ws2.Committed == 0; f++) DroneStep(ref p2, ref ws2, drone2, f);
            Assert.NotEqual(0, ws2.Committed);
            var committed = MoveOf(drone2).Destination;
            Track(drone2, radar, true);
            DroneStep(ref p2, ref ws2, drone2, 60 * 41);
            Assert.Equal(committed, MoveOf(drone2).Destination);
        }
    
        // ── ⭐ CE-2531 — a come-round's run-in on a line that clears the ground ─────────────────────────────────────────────────────

        /// <summary>A terrain made of a function; everything above the ground is open air.</summary>
        private sealed class RidgeWorld : Fdp.Toolkit.World.IWorldQuery
        {
            private readonly Func<float, float, float> _g;
            public RidgeWorld(Func<float, float, float> g) => _g = g;
            public float GroundHeightAt(float x, float y) => _g(x, y);
            public float SurfaceZ(float x, float y, float zHint) => _g(x, y);
            public System.Collections.Generic.IReadOnlyList<float> SurfacesAt(float x, float y, out int groundIndex) { groundIndex = 0; return new[] { _g(x, y) }; }
            public float ResolveLevel(float x, float y, int level) => _g(x, y);
            public bool TryStandAt(float x, float y, float zHint, out float z) { z = _g(x, y); return true; }
            public bool SightBlocked(Vector3 from, Vector3 to) => false;
            public void Trace(Vector3 from, Vector3 to, Fdp.Toolkit.World.TracePurpose purpose, System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing> into) { }
        }

        /// <summary>
        /// ⭐ <c>CE-2531</c> — after the missile break the A-10 is EAST of the truck, where a 283 m ridge stands 1.2 km off: the run-in from
        /// there (a 50 m gun run at the truck's height + 50) flies into it, so the come-round takes the last pass's clear line (from the west);
        /// on flat ground, or with no terrain, the line from where it is stands, as before; with no clear line at all the preferred stands
        /// (GCAS keeps it alive). 📐 ac-attack-evades: GCAS turned the A-10 away seven times and the third pass failed with the truck alive.
        /// 🔴 Red-proof: return the preferred always ⇒ the first assert fails.
        /// </summary>
        [Fact]
        public void CE2531_TheComeRound_RunsInOnALineThatClearsTheGround()
        {
            var truck = new Vector3(-700f, -700f, 112f);
            float height = AirAttackNodes.DefaultGunRunHeightAgl, z = truck.Z + height, runIn = 3000f;
            // the air-range's ridge on the truck's row: 283 m at x 500, falling to the plain (~110 m) 250 m either side
            var ridge = new RidgeWorld((x, y) => 110f + 173f * MathF.Max(0f, 1f - MathF.Abs(x - 500f) / 250f));
            var fromEast = new Vector2(-1f, 0f);   // flying west at the truck: it comes from the east
            var lastPass = new Vector2(1f, 0f);    // the first pass flew east, from the west
            Assert.Equal(lastPass, AirAttackNodes.ClearRunIn(ridge, fromEast, lastPass, truck, z, height, runIn));
            var flat = new RidgeWorld((x, y) => 110f);
            Assert.Equal(fromEast, AirAttackNodes.ClearRunIn(flat, fromEast, lastPass, truck, z, height, runIn));
            Assert.Equal(fromEast, AirAttackNodes.ClearRunIn((Fdp.Toolkit.World.IWorldQuery?)null, fromEast, lastPass, truck, z, height, runIn));
            var wall = new RidgeWorld((x, y) => MathF.Abs(x - truck.X) + MathF.Abs(y - truck.Y) > 400f ? 400f : 110f);
            Assert.Equal(fromEast, AirAttackNodes.ClearRunIn(wall, fromEast, lastPass, truck, z, height, runIn));
            // no last pass known: the first clear turn of the preferred (the ridge runs north-south: ±45° still crosses it, ±90° does not)
            var d = AirAttackNodes.ClearRunIn(ridge, fromEast, Vector2.Zero, truck, z, height, runIn);
            Assert.True(MathF.Abs(d.X) < 0.01f && MathF.Abs(MathF.Abs(d.Y) - 1f) < 0.01f, $"a line along the ridge's side, got {d}");
        }
    }
}
