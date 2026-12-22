using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Motion;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-7028</c> — the recon drone's orbit and its working state.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneReconParams
    {
        public Vector3 Point;
        public float RadiusM;
        public float HeightAgl;
        public SimInstant NextSteer;
        public byte Started;
        /// <summary>1 once its battery (or, CE-7014, its link) is gone: it comes down where it is.</summary>
        public byte Down;

        /// <summary>⭐ <c>CE-13031</c> (§5.1) — Orbit · Follow a mover · Linger over a spot it only heard · fly Home at its battery's reserve.</summary>
        public const byte StageOrbit = 0, StageFollow = 1, StageLinger = 2, StageHome = 3;
        public byte Stage;
        public byte LingeredCount;
        /// <summary>Where it began (its home when no drone post names it).</summary>
        public Vector3 Home;
        public Entity Followed;
        public Vector3 Spot;
        public SimInstant Until;
        public Vector3 Lingered0, Lingered1;
        /// <summary>⭐ CE-13086 — since when its radio has been lost (0 = it is not).</summary>
        public SimInstant LinkLostSince;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-7028</c> (City Battle §11 R-1c) — the RECON drone over an area: it flies to the point and CIRCLES it at <see cref="DroneReconParams.HeightAgl"/>
    /// (the FPV's search orbit — straight at the point from afar, then the point 30° ahead on the circle), its camera filling its memory; at its
    /// battery's end (its <see cref="DroneBattery"/>, SD-S2b) — or in an enemy jammer's bubble (CE-7014) — it comes down where it is. ⭐ THE OBSERVER CHAIN IS UNCHANGED: as a member of its
    /// team's squad, its memory merges into the squad's pool (<c>SquadPerceptionMergeSystem</c>), the staff SPOTs the pool up, and an
    /// indirect-fire element there becomes a FireSupport request (<c>StaffComposerSystem.ComposeSupport</c>) the HQ routes to the guns.
    /// <para>⭐ Parallel (R-4212): the drone changes only its own locomotion channel; the jammer index is the serial pre-pass's.</para>
    /// </summary>
    public static class DroneReconBehavior
    {
        public const float DefaultRadiusM = 150f, DefaultHeightAgl = 80f, ApproachFactor = 1.2f;
        public const double SteerPeriod = 0.5;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public DroneReconParams Recon;
        }

        [BehaviorResolver(BehaviorNames.DroneRecon)]
        public static void Resolve(in DroneReconOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            var at = (Vector3)order.Location;
            block.Recon = new DroneReconParams
            {
                Point = new Vector3(at.X, at.Y, Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? at.Z),
                RadiusM = order.RadiusM > 0f ? order.RadiusM : DefaultRadiusM,
                HeightAgl = order.HeightAgl > 0f ? order.HeightAgl : DefaultHeightAgl,
            };
        }

        [Behavior(BehaviorNames.DroneRecon, Classes = new[] { "Uav" } /* CE-6558 */, Params = typeof(DroneReconOrder), Categories = BehaviorCategory.MilitaryApc,
                  Description = "Circles an area and watches it (a recon drone).")]
        [BTreeDefinition(BehaviorNames.DroneRecon, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Recon, Recon);

        /// <summary>One tick: circle the point at the height; battery or link gone ⇒ down where it is (Success once on the ground).</summary>
        [SharedAiAction]
        public static NodeStatus Recon(ref DroneReconParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0) { p.Started = 1; p.NextSteer = default; p.Home = at; }
            var flight = world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self) : default;
            float speed = flight.MaxSpeedMps > 0f ? flight.MaxSpeedMps : 20f;
            // ⭐ devices SD-S2b (§3.13c D-108) — the battery is the drone's ONE DroneBattery (drained airborne, frozen in pause), ⛔ no longer a clock from the order's start
            // ⭐ CE-13086 — the radio lost: THE link-loss rule (piloted: hold, then down · supervised: on, then home · autonomous: on)
            var link = p.Down != 0 ? DroneLinkAction.Fly : DroneLinkPolicy.Decide(world, self, ref p.LinkLostSince, now);
            if (p.Down == 0 && (DroneBatteries.Empty(world, self) || DroneJamming.Jammed(world, self, at) || link == DroneLinkAction.Down))
            {
                p.Down = 1;
                p.NextSteer = default;
            }
            if (link == DroneLinkAction.Home) p.Stage = DroneReconParams.StageHome;
            if (p.Down == 0 && link == DroneLinkAction.Hold)
            {
                if (now < p.NextSteer) return NodeStatus.Running;
                p.NextSteer = (SimInstant)(now + SteerPeriod);
                return LocomotionMoveTo.Issue(world, self, at, speed, 0f, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }
            // ⭐ CE-4619 (RS-6b) — a tracking radar / a missile: the ONE transit defence (down, it is no longer a target of either)
            if (p.Down == 0 && AirOrderNodes.Defend(self, world, p.Point + new Vector3(0f, 0f, p.HeightAgl), p.HeightAgl, speed))
            {
                p.NextSteer = default;
                return NodeStatus.Running;
            }
            if (now < p.NextSteer) return NodeStatus.Running;
            p.NextSteer = (SimInstant)(now + SteerPeriod);
            if (p.Down != 0)
            {
                if (world.HasComponent<FlightState>(self) && world.GetComponentRO<FlightState>(self).Airborne == 0) return NodeStatus.Success;
                float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f;
                return LocomotionMoveTo.Issue(world, self, new Vector3(at.X, at.Y, ground), speed, 0f, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }
            // ⭐ CE-13031 — at its battery's reserve it flies home (its post's launch point, else where it began) and lands
            if (p.Stage != DroneReconParams.StageHome && DroneBatteries.Remaining(world, self) <= ReserveShare) p.Stage = DroneReconParams.StageHome;
            Vector3 centre = p.Point;
            float radius = p.RadiusM;
            switch (p.Stage)
            {
                case DroneReconParams.StageHome:
                    return FlyHome(ref p, self, world, at, speed);
                case DroneReconParams.StageFollow:
                    if (!Seen(world, self, p.Followed, FollowLostSeconds, out var him)) { p.Stage = DroneReconParams.StageOrbit; p.Followed = Entity.Null; }
                    else { centre = him; radius = FollowRadiusM; }
                    break;
                case DroneReconParams.StageLinger:
                    if (now >= (double)p.Until || Recognised(world, self, p.Spot)) p.Stage = DroneReconParams.StageOrbit;
                    else { centre = p.Spot; radius = LingerRadiusM; }
                    break;
            }
            if (p.Stage == DroneReconParams.StageOrbit)
            {
                var mover = Mover(world, self, p.Point, p.RadiusM);
                if (!mover.IsNull && Seen(world, self, mover, FollowLostSeconds, out var where))
                {
                    p.Stage = DroneReconParams.StageFollow; p.Followed = mover; centre = where; radius = FollowRadiusM;
                }
                else if (Unrecognised(ref p, world, self, out var spot))
                {
                    p.Stage = DroneReconParams.StageLinger; p.Spot = spot; p.Until = (SimInstant)(now + LingerSeconds);
                    if (p.LingeredCount < 2) { if (p.LingeredCount == 0) p.Lingered0 = spot; else p.Lingered1 = spot; p.LingeredCount++; } else { p.Lingered0 = p.Lingered1; p.Lingered1 = spot; }
                    centre = spot; radius = LingerRadiusM;
                }
            }
            var to = KeepOutOfJammers(world, self, AirAttackNodes.SearchCircle(at, centre, radius));
            return LocomotionMoveTo.Issue(world, self, new Vector3(to.X, to.Y, p.Point.Z + p.HeightAgl), speed, AirAttackNodes.CircleArrivalM(radius), source: MoveSource.Order)
                ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ <c>CE-13031</c> — the battery share it turns home at · a followed mover is lost unseen this long (s) · the follow's circle (m) ·
        /// a linger's budget (s) and circle (m) · a heard spot is lingered over only this fresh (s) · two spots this close are one (m) · a mover is
        /// one faster than this (m/s) · the margin it keeps outside a known jammer's bubble (m) · home: the descent begins this close (m) · the approach's arrival radius (m).</summary>
        public const float ReserveShare = 0.2f, FollowLostSeconds = 8f, FollowRadiusM = 60f, LingerSeconds = 45f, LingerRadiusM = 40f,
                           HeardFreshSeconds = 30f, SameSpotM = 30f, MoverSpeedMps = 1.5f, JammerMarginM = 50f, LandNearM = 15f,
                           HomeArrivalM = 5f;   // inside LandNearM, or it stops short of where it lands

        private static NodeStatus FlyHome(ref DroneReconParams p, Entity self, EntityRepository world, Vector3 at, float speed)
        {
            var home = p.Home;
            var hq = DroneHqs.HqOf(world, self);
            if (!hq.IsNull && DroneHqs.Stands(world, hq) && LaunchForward(world, hq, out float forward))
                home = DroneHqs.LaunchPointOf(world, hq, forward);
            if (world.HasComponent<FlightState>(self) && world.GetComponentRO<FlightState>(self).Airborne == 0
                && new Vector2(at.X - home.X, at.Y - home.Y).Length() <= LandNearM) return NodeStatus.Success;
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(home.X, home.Y) ?? home.Z;
            bool near = new Vector2(at.X - home.X, at.Y - home.Y).Length() <= LandNearM;
            var to = near ? new Vector3(home.X, home.Y, ground) : KeepOutOfJammers(world, self, home);
            if (!near) to.Z = ground + p.HeightAgl;
            return LocomotionMoveTo.Issue(world, self, to, speed, near ? 0f : HomeArrivalM, source: MoveSource.Order)
                ? NodeStatus.Running : NodeStatus.Failure;
        }

        private static bool LaunchForward(EntityRepository world, Entity hq, out float forward)
        {
            forward = 0f;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() is not { } d) return false;
            forward = d.LaunchForwardM;
            return true;
        }

        /// <summary>Is <paramref name="e"/> seen by its camera within <paramref name="seconds"/> — and where.</summary>
        private static bool Seen(EntityRepository world, Entity self, Entity e, float seconds, out Vector3 where)
        {
            where = default;
            return !e.IsNull && world.IsAlive(e) && DroneTargets.LastSeen(world, self, e, seconds, out where, out bool fresh) && fresh;
        }

        /// <summary>A hostile contact its camera sees NOW inside the area that is MOVING (a man walking, a vehicle driving, an enemy drone flying
        /// home) — the nearest to the area's middle; Null none.</summary>
        private static unsafe Entity Mover(EntityRepository world, Entity self, Vector3 centre, float radius)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) return Entity.Null;
            ref readonly var memory = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            var best = Entity.Null;
            float bestD = float.MaxValue;
            for (int i = 0; i < memory.Count; i++)
            {
                if (Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in memory, i)) continue;
                if (!DroneTargets.SeenWithin(world, memory.LastSeenTick[i], 2f)) continue;
                var e = new Entity((ulong)memory.EntityIds[i]);
                if (!world.IsAlive(e) || !DroneTargets.IsHostile(world, self, e)) continue;
                float d = new Vector2(memory.PositionsX[i] - centre.X, memory.PositionsY[i] - centre.Y).Length();
                if (d > radius || d >= bestD) continue;
                if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, e, out _, out var v) || new Vector2(v.X, v.Y).Length() < MoverSpeedMps) continue;
                best = e; bestD = d;
            }
            return best;
        }

        /// <summary>A fresh spot it only HEARD (an anonymous contact) in the area it has not lingered over.</summary>
        private static unsafe bool Unrecognised(ref DroneReconParams p, EntityRepository world, Entity self, out Vector3 spot)
        {
            spot = default;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) return false;
            ref readonly var memory = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            for (int i = 0; i < memory.Count; i++)
            {
                if (!Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in memory, i)
                    || Fdp.Toolkit.Perception.Components.TargetMemory.IsBurst(in memory, i)) continue;
                var s = new Vector3(memory.PositionsX[i], memory.PositionsY[i], memory.PositionsZ[i]);
                if (new Vector2(s.X - p.Point.X, s.Y - p.Point.Y).Length() > p.RadiusM) continue;
                if (!DroneTargets.SeenWithin(world, memory.LastSeenTick[i], HeardFreshSeconds)) continue;
                if (p.LingeredCount > 0 && Vector2.Distance(new Vector2(s.X, s.Y), new Vector2(p.Lingered0.X, p.Lingered0.Y)) <= SameSpotM) continue;
                if (p.LingeredCount > 1 && Vector2.Distance(new Vector2(s.X, s.Y), new Vector2(p.Lingered1.X, p.Lingered1.Y)) <= SameSpotM) continue;
                spot = s;
                return true;
            }
            return false;
        }

        /// <summary>Has its camera now RECOGNISED something at <paramref name="spot"/> (a hostile it sees within the linger's circle)?</summary>
        private static unsafe bool Recognised(EntityRepository world, Entity self, Vector3 spot)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) return false;
            ref readonly var memory = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            for (int i = 0; i < memory.Count; i++)
            {
                if (Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in memory, i)) continue;
                if (!DroneTargets.SeenWithin(world, memory.LastSeenTick[i], 2f)) continue;
                if (new Vector2(memory.PositionsX[i] - spot.X, memory.PositionsY[i] - spot.Y).Length() > LingerRadiusM) continue;
                if (DroneTargets.IsHostile(world, self, new Entity((ulong)memory.EntityIds[i]))) return true;
            }
            return false;
        }

        /// <summary>⭐ EVADE — a point inside the bubble of a hostile JAMMER it knows of (an identified contact whose type carries <c>JammerDto</c>) is
        /// moved out to the bubble's edge plus <see cref="JammerMarginM"/>, along the line from the jammer.</summary>
        private static unsafe Vector3 KeepOutOfJammers(EntityRepository world, Entity self, Vector3 to)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) return to;
            ref readonly var memory = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            for (int i = 0; i < memory.Count; i++)
            {
                if (Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in memory, i)) continue;
                var e = new Entity((ulong)memory.EntityIds[i]);
                if (!world.IsAlive(e) || !DroneTargets.IsHostile(world, self, e)) continue;
                if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, e, out var t) || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.JammerDto>() is not { } j) continue;
                var c = new Vector2(memory.PositionsX[i], memory.PositionsY[i]);
                var d = new Vector2(to.X, to.Y) - c;
                float keep = j.RadiusM + JammerMarginM;
                if (d.Length() >= keep) continue;
                var u = d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
                var o = c + u * keep;
                to = new Vector3(o.X, o.Y, to.Z);
            }
            return to;
        }
    }

    /// <summary>⭐ <c>CE-7028</c> — the authored order: the area to watch; a zero field keeps its default.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneReconOrder
    {
        public const string BehaviorId = BehaviorNames.DroneRecon;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        /// <summary>The orbit's radius (m); 0 = 150.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("RadiusM")] public float RadiusM;
        /// <summary>Its height over the point (m); 0 = 80.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("HeightAgl")] public float HeightAgl;
    }
}
