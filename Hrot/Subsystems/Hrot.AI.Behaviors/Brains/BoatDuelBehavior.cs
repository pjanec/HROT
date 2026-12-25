using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13149</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §7, §10 FA-16, §11e I) — <c>BoatDuel</c>: how a small craft fights another. The boat only STEERS — its gunners pick and fire for
    /// themselves (<c>FireFromSeat</c>, CE-13148). Its course is chosen by the angle it keeps the enemy OFF ITS BOW: outside the band it closes with him 50° off (both guns bear all the way in — never
    /// straight at him), in the band it runs with him on the beam, inside it opens the range with him abaft the beam. It never stops, and changes course and speed every 20–40 s. A boat whose guns
    /// cannot fire astern is fought from its quarter; one lying stopped is finished from close by; hurt below 40 % it turns away and runs.
    /// <para>⭐ Parallel contract: reads the target's transform, velocity, health and stations; writes its own channel only. No allocation.</para>
    /// </summary>
    public static class BoatDuelBehavior
    {
        public const float DefaultNearM = 600f, DefaultFarM = 900f;
        /// <summary>The enemy off the bow (degrees) while closing, in the band, opening the range, and breaking off.</summary>
        public const float ClosingDeg = 50f, BeamDeg = 90f, OpeningDeg = 125f, AwayDeg = 150f;
        /// <summary>The share of its health below which it breaks off, and the range (m) at which it has.</summary>
        public const float BreakOffHealth = 0.4f, ClearOfHimM = 1500f;
        /// <summary>An enemy slower than this (m/s) for this long (s) is finished from this range (m).</summary>
        public const float StoppedMps = 1f, StoppedSeconds = 15f, FinishM = 300f;
        /// <summary>The jink: the course changes by this much (degrees) and the speed to this share of full, for this long (s) at a time.</summary>
        public const float JinkMinDeg = 15f, JinkMaxDeg = 30f, JinkMinS = 20f, JinkMaxS = 40f, JinkMinSpeed = 0.65f;
        /// <summary>An enemy boat this far (m) below the water I float on has gone down.</summary>
        public const float SunkM = 3f;
        /// <summary>How far ahead (m) each leg is ordered, how often (s) the course is looked at, and the change (degrees) that is worth a new leg.</summary>
        public const float LegM = 200f, LookSeconds = 1.5f, WorthDeg = 8f;

        [StructLayout(LayoutKind.Sequential)]
        public struct BoatDuelParams
        {
            public Entity Target;
            public float NearM, FarM;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BoatDuelState
        {
            public SimInstant NextLook, NextJink, StoppedSince;
            /// <summary>The course of the running leg (radians) and where it was ordered from.</summary>
            public float Course, FromX, FromY;
            public float JinkDeg, SpeedShare;
            /// <summary>+1 the enemy to port, −1 to starboard; 0 not chosen yet.</summary>
            public sbyte Side;
            public byte Jinks, Started, BrokenOff;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BoatDuelBlackboard
        {
            public BoatDuelParams Order;
            public BoatDuelState State;
        }

        [BehaviorResolver(BehaviorNames.BoatDuel)]
        public static void Resolve(in BoatDuelParamsJsonDto authored, ref BoatDuelBlackboard block, EntityRepository world, Entity self)
        {
            float near = authored.NearM > 0f ? authored.NearM : DefaultNearM;
            block.Order = new BoatDuelParams { Target = authored.Target.Ref.Resolve(world), NearM = near, FarM = MathF.Max(authored.FarM > 0f ? authored.FarM : DefaultFarM, near + 50f) };
            block.State = default;
        }

        [Behavior(BehaviorNames.BoatDuel, Classes = new[] { "SurfacePlatform" }, Params = typeof(BoatDuelParamsJsonDto), Categories = BehaviorCategory.AllMilitary,
            Description = "Fights an enemy boat: holds the range band with both guns bearing, never stops, jinks, breaks off when badly hurt.")]
        [BTreeDefinition(BehaviorNames.BoatDuel, Curated = true, Group = "Library/Combat", ParamsType = typeof(BoatDuelBlackboard))]
        public static BTreeBuilder<BoatDuelBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<BoatDuelBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        /// <summary>One tick: Success when the enemy is gone or it has broken off and is clear of him; Failure without an enemy or a helm.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref BoatDuelParams p, ref BoatDuelState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            if (p.Target.IsNull || !world.IsAlive(p.Target) || !world.HasComponent<SimTransform>(p.Target) || HealthShare(world, p.Target) <= 0f || Sunk(world, self, p.Target))
            {
                LocomotionMoveTo.Stop(world, self);
                return ws.Started != 0 ? NodeStatus.Success : NodeStatus.Failure;
            }
            double now = world.SimulationTime;
            ws.Started = 1;
            var moving = LocomotionMoveTo.Status(world, self);
            bool blocked = moving == NodeStatus.Failure && ws.NextLook > 0;   // no water that way: the shore, the edge of the map
            if (now < ws.NextLook && moving == NodeStatus.Running) return NodeStatus.Running;
            ws.NextLook = (SimInstant)(now + LookSeconds);

            ref readonly var me = ref world.GetComponentRO<SimTransform>(self);
            ref readonly var him = ref world.GetComponentRO<SimTransform>(p.Target);
            var at = new Vector2(me.Position.X, me.Position.Y);
            var to = new Vector2(him.Position.X, him.Position.Y) - at;
            float range = to.Length(), bearing = MathF.Atan2(to.Y, to.X);
            if (HealthShare(world, self) < BreakOffHealth) ws.BrokenOff = 1;
            if (ws.BrokenOff != 0 && range >= ClearOfHimM) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Success; }

            // ① the jink: a new offset and speed every 20–40 s, the boat's own sequence (deterministic per boat)
            if (now >= ws.NextJink)
            {
                ws.Jinks++;
                float r = HitModel.Sequence((uint)self.Index * 7u + ws.Jinks), s = HitModel.RangeSequence((uint)self.Index * 13u + ws.Jinks);   // −1 … 1
                ws.JinkDeg = (r < 0f ? -1f : 1f) * (JinkMinDeg + (JinkMaxDeg - JinkMinDeg) * MathF.Abs(r));
                ws.SpeedShare = JinkMinSpeed + (1f - JinkMinSpeed) * (s + 1f) * 0.5f;
                ws.NextJink = (SimInstant)(now + JinkMinS + (JinkMaxS - JinkMinS) * (s + 1f) * 0.5f);
            }

            // ② which side he is kept on: the side he is on now; the other when no water lies that way
            float relative = MathF.IEEERemainder(bearing - Yaw(me.Rotation), 2f * MathF.PI);
            if (ws.Side == 0) ws.Side = relative >= 0f ? (sbyte)1 : (sbyte)-1;
            else if (blocked) ws.Side = (sbyte)-ws.Side;

            // ③ the angle he is kept off the bow
            float speed = ws.SpeedShare;
            float off = Off(ref p, ref ws, world, now, range, in him, at, ref speed);
            float course = bearing - ws.Side * (off * (MathF.PI / 180f));

            // ⭐⭐ CE-16023 — ⛔ BLOCKED ON BOTH SIDES IS A LIMIT CYCLE, and it leaves a gunboat DEAD IN THE WATER mid-duel.
            //   📐 Measured (gb-duel-vs-rhib, R1 red at t 190 s, the duel tick instrumented): `LocomotionMoveTo.Status` = Failure
            //   ("no water that way") ⇒ `blocked` ⇒ `ws.Side` flips ⇒ the course swings by 2 × off ⇒ THAT side is blocked too ⇒ it
            //   flips back, every tick (the `NextLook` early-out cannot fire while `moving != Running`): spd 0.00, travelled 0.0,
            //   course alternating 1.99 ↔ 3.81 to the end of the run. The real 7 m RHIB (CE-13178) only SURFACED it by changing
            //   the geometry so the Swift corners itself at ~390 m.
            //   ⭐ The fix keeps this behaviour's own promise — its header: "It never stops". When the water that way is refused,
            //   steer STRAIGHT AT HIM: he floats and we float, so the line between us is navigable by construction, and it is the
            //   design's own "beyond the band it closes straight at him" mode. `ws.Side` still flips, so the next UNBLOCKED look
            //   resumes on the other side — the "try the other side" rule is kept for the case it was written for (ONE side shut).
            if (blocked) course = ws.BrokenOff != 0 ? Escape(world, self, at, bearing, ref ws) : bearing;

            bool leg = moving != NodeStatus.Running || blocked
                       || MathF.Abs(MathF.IEEERemainder(course - ws.Course, 2f * MathF.PI)) > WorthDeg * (MathF.PI / 180f)
                       || Vector2.Distance(at, new Vector2(ws.FromX, ws.FromY)) > LegM * 0.5f;
            if (!leg) return NodeStatus.Running;
            ws.Course = course; ws.FromX = at.X; ws.FromY = at.Y;
            // ⭐ CE-16023 — when blocked, do not overshoot him onto the far shore: aim short of him, never past.
            float legM = blocked ? MathF.Min(LegM, MathF.Max(range - p.NearM, 50f)) : LegM;
            var there = at + new Vector2(MathF.Cos(course), MathF.Sin(course)) * legM;
            return LocomotionMoveTo.Issue(world, self, new Vector3(there, me.Position.Z), speed * TopSpeed(world, self), 20f) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3882</c> (zones' gb-duel handoff; R-3130) — a boat that has BROKEN OFF and finds the water ahead refused runs along the shore, never back at the
        /// gun that hurt it. 📐 Measured in <c>gb-duel</c>: Red, broken off at 46 s with its engine whole, met refused water at 55.65 s and CE-16023's
        /// <c>course = bearing</c> sent it straight at Blue for that look. ⭐ The break-off course first (150°), then straight away (180°), then 130°, 110°,
        /// 90° off his bearing, on the side it keeps and then the other: the first whose leg floats at its draught. Only when no water lies anywhere but
        /// toward him does CE-16023's line stand (he floats and we float — it never stops). ⭐ No terrain to ask (a unit test) ⇒ the side flipped, away.
        /// </summary>
        private static float Escape(EntityRepository world, Entity self, Vector2 at, float bearing, ref BoatDuelState ws)
        {
            var terrain = world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
            if (terrain is null) return bearing - ws.Side * (AwayDeg * (MathF.PI / 180f));
            float draught = (CombatTkb.TryGetTemplate(world, self, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HullParamsDto>() is { } hull ? hull.DraughtM : 1f) + 0.3f;
            for (int k = 0; k < EscapeDeg.Length; k++)
                for (int side = 0; side < 2; side++)
                {
                    sbyte s = side == 0 ? ws.Side : (sbyte)-ws.Side;
                    float c = bearing - s * (EscapeDeg[k] * (MathF.PI / 180f));
                    var dir = new Vector2(MathF.Cos(c), MathF.Sin(c));
                    if (!Fdp.Toolkit.Motion.NavalMotionModel.Floats(terrain, at.X + dir.X * LegM * 0.5f, at.Y + dir.Y * LegM * 0.5f, draught)
                        || !Fdp.Toolkit.Motion.NavalMotionModel.Floats(terrain, at.X + dir.X * LegM, at.Y + dir.Y * LegM, draught)) continue;
                    ws.Side = s;
                    return c;
                }
            return bearing;   // CE-16023 — the only water is toward him
        }

        /// <summary>⭐ CE-3882 — the escape courses tried, most away from him first (degrees off his bearing).</summary>
        private static readonly float[] EscapeDeg = { AwayDeg, 180f, 130f, 110f, BeamDeg };

        /// <summary>The angle (degrees) the enemy is kept off the bow now; <paramref name="speed"/> is raised to full when it runs or works round him.</summary>
        private static float Off(ref BoatDuelParams p, ref BoatDuelState ws, EntityRepository world, double now, float range, in SimTransform him, Vector2 at, ref float speed)
        {
            if (ws.BrokenOff != 0) { speed = 1f; return AwayDeg; }
            // a boat lying stopped is finished from close by
            float his = world.HasComponent<SimVelocity>(p.Target) ? world.GetComponentRO<SimVelocity>(p.Target).Linear.Length() : 0f;
            if (his >= StoppedMps) ws.StoppedSince = default;
            else if (ws.StoppedSince <= 0) ws.StoppedSince = (SimInstant)Math.Max(now, 1e-6);
            bool stopped = ws.StoppedSince > 0 && now - ws.StoppedSince >= StoppedSeconds;
            float near = stopped ? FinishM - 50f : p.NearM, far = stopped ? FinishM + 100f : p.FarM;

            float off = range > far ? ClosingDeg : range < near ? OpeningDeg : ClosingDeg + 20f + (OpeningDeg - ClosingDeg - 40f) * (far - range) / (far - near);
            if (!stopped && range <= far * 1.5f && BlindAstern(world, p.Target))
            {
                // ⭐ his guns do not bear astern: work round to his quarter. My bearing off HIS bow says how far there is to go — while it is under his beam, pass him the short way at full speed
                float mine = MathF.IEEERemainder(MathF.Atan2(at.Y - him.Position.Y, at.X - him.Position.X) - Yaw(him.Rotation), 2f * MathF.PI);
                if (MathF.Abs(mine) < 130f * (MathF.PI / 180f))
                {
                    speed = 1f;
                    ws.Side = mine >= 0f ? (sbyte)1 : (sbyte)-1;   // running opposite to him on that side: he is to port when I am to his port
                    return Math.Clamp(off, ClosingDeg, 100f);
                }
                off = Math.Clamp(off, ClosingDeg - 10f, BeamDeg);        // abaft his beam: follow him, he off the bow
            }
            return Math.Clamp(off + ws.JinkDeg, 40f, 140f);
        }

        /// <summary>True when no gun station of <paramref name="boat"/> bears astern (an RHIB's bow gun), and it has one.</summary>
        internal static bool BlindAstern(EntityRepository world, Entity boat)
        {
            if (!world.IsComponentTypeRegistered<CarrierStations>() || !world.HasComponent<CarrierStations>(boat)) return false;
            ref readonly var stations = ref world.GetComponentRO<CarrierStations>(boat);
            bool any = false;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                if (!stations.IsStation(i)) continue;
                ref readonly var s = ref stations.Seats[i];
                if (s.HasArc == 0 || WeaponSystems.InTraverse(MathF.PI, (float)s.TraverseMin, (float)s.TraverseMax)) return false;
                any = true;
            }
            return any;
        }

        /// <summary>He has gone down: well below the water I float on.</summary>
        private static bool Sunk(EntityRepository world, Entity self, Entity him)
            => world.GetComponentRO<SimTransform>(him).Position.Z < world.GetComponentRO<SimTransform>(self).Position.Z - SunkM;

        private static float HealthShare(EntityRepository world, Entity e)
        {
            if (!world.HasComponent<Health>(e)) return 1f;
            ref readonly var h = ref world.GetComponentRO<Health>(e);
            return h.Max > 0f ? h.Current / h.Max : 1f;
        }

        private static float TopSpeed(EntityRepository world, Entity self)
            => CombatTkb.TryGetTemplate(world, self, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HullParamsDto>() is { MaxSpeedMps: > 0f } hull ? hull.MaxSpeedMps : 10f;

        private static float Yaw(Quaternion q)
        {
            var x = Vector3.Transform(Vector3.UnitX, q);
            return MathF.Atan2(x.Y, x.X);
        }
    }
}
