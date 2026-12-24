using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13121</c> — <c>BoatSupportByFire</c>'s order.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BoatSupportByFireParams
    {
        public Vector3 Target;
        public SimDuration Seconds;
        public float Speed;
        /// <summary>⭐ <c>CE-13122</c> — landing fires: the lane's beach point (zero = none), the wave's network id, when to shift and how far off.</summary>
        public Vector3 Lane;
        public int Wave;
        public float ShiftMetres, ShiftRadius;
    }

    /// <summary>⭐ <c>CE-13121</c> — what it keeps: the stage (0 asking for a station, 1 going there, 2 holding it), when the run and the stage began, its station, how many
    /// stations it has asked for, and its health a tick ago (a drop = fired on).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BoatSupportByFireState
    {
        public byte Started, Stage;
        public ushort Asks;
        public SimInstant StartedAt, Since;
        public Vector3 Station;
        public float LastHealth;
        /// <summary>⭐ <c>CE-13122</c> — 1 once its fire has shifted off the landing.</summary>
        public byte Shifted;
        /// <summary>⭐ <c>CE-13123</c> (SR-10) — the firing pass's two ends, how many legs it has run, and how many legs in a row failed.</summary>
        public Vector3 PassA, PassB;
        public ushort Passes;
        public byte FailedLegs;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13120</c> / <c>CE-13121</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-7 / SR-8) — <c>BoatSupportByFire</c>: a gunboat supports by fire from the
    /// WATER. It asks the EQS for a station (<see cref="FindGunboatStation"/>: 300–1 000 m off the target, on water, seeing it, nearest first — the brain never reads the water,
    /// R-2037 / R-4405), goes there and holds; its gunners pick and fire for themselves on what they see (<c>FireFromSeat</c>, as in the duel). It is not a fixed target: a new
    /// station every <see cref="HoldSeconds"/>, and at once when it is hit. Success after its time; ⭐ <c>CE-13123</c> (SR-10): when the first ask finds no station, a FIRING PASS — full speed between two ends of the water near the target that sees it (<see cref="FindGunRunWater"/>), back and forth until its time is up; Failure only when no water sees it at all.
    /// <para>⭐ Parallel contract: reads its own transform and health and its own child sensor; writes its own channel. No allocation in a steady tick.</para>
    /// </summary>
    public static class BoatSupportByFireBehavior
    {
        /// <summary>How long it holds a station (s) · how long an ask may take (s) · a new station lies at least this far from the old (m) · arrival (m).</summary>
        public const float HoldSeconds = 60f, AskSeconds = 10f, MoveOnMetres = 100f, ArriveMetres = 20f, DefaultSeconds = 120f;
        /// <summary>⭐ <c>CE-13122</c> (SR-9) — a transport this near the lane (m) shifts the fire · the circle it shifts off (m).</summary>
        public const float DefaultShiftMetres = 200f, DefaultShiftRadius = 250f;
        /// <summary>The child sensor's site.</summary>
        public const int Site = 0x13121;
        /// <summary>⭐ <c>CE-13123</c> (SR-10) — a pass is at least this long (m) · an end is reached this near (m): close, so the hull brakes into it and turns tight ·
        /// the turn-out point lies this far (m) off the end, away from the target · a turn-out point is reached this near (m) · this many legs failing in a row ends it.</summary>
        public const float PassMinMetres = 80f, PassEndMetres = 10f, TurnOutMetres = 20f, TurnOutArriveMetres = 8f;
        public const int MaxFailedLegs = 4;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public BoatSupportByFireParams Order;
            public BoatSupportByFireState State;
        }

        [BehaviorResolver(BehaviorNames.BoatSupportByFire)]
        public static void Resolve(in BoatSupportByFireParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Order = new BoatSupportByFireParams
            {
                Target = authored.Target,
                Seconds = authored.Seconds > 0f ? authored.Seconds : DefaultSeconds,
                Speed = authored.Speed,
                Lane = authored.Lane, Wave = authored.Wave,
                ShiftMetres = authored.ShiftMetres > 0f ? authored.ShiftMetres : DefaultShiftMetres,
                ShiftRadius = authored.ShiftRadius > 0f ? authored.ShiftRadius : DefaultShiftRadius,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.BoatSupportByFire, Classes = new[] { "SurfacePlatform" }, Params = typeof(BoatSupportByFireParamsJsonDto), Categories = BehaviorCategory.AllMilitary,
            Description = "A gunboat supports by fire from a station on the water that sees the target; it moves to a new one every minute or when hit.")]
        [BTreeDefinition(BehaviorNames.BoatSupportByFire, Curated = true, Group = "Library/Weapons and vehicles" /* ⭐ CE-6619 (ui, cross-lane): boats are vehicles — no Naval root folder (CE-6548, R-4184 Q-P4) */, ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        /// <summary>One tick.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref BoatSupportByFireParams p, ref BoatSupportByFireState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            double now = world.SimulationTime;
            float health = world.HasComponent<Health>(self) ? world.GetComponentRO<Health>(self).Current : 0f;
            if (s.Started == 0) { s.Started = 1; s.StartedAt = (SimInstant)now; s.Since = (SimInstant)now; s.LastHealth = health; }
            bool hit = health < s.LastHealth - 0.5f;
            s.LastHealth = health;
            if (now - (double)s.StartedAt >= p.Seconds) { Close(world, self, ref s); LocomotionMoveTo.Stop(world, self); return NodeStatus.Success; }
            ShiftIfNear(world, self, in p, ref s);

            switch (s.Stage)
            {
                case 0:   // asking for a station
                {
                    var child = EqsChildSensor.Find(world, self, Site, s.Asks);
                    if (child.IsNull)
                    {
                        EqsChildSensor.Ensure(world, self, Site, new EqsSensor
                        {
                            BlueprintId = FindGunboatStation.BlueprintId, Epoch = 1, SearchRadius = FindGunboatStation.OuterMetres,
                            PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
                            ContextPoint1 = p.Target, ContextPointMask = EqsSensor.Point1Bit,
                        }, s.Asks);
                        return NodeStatus.Running;
                    }
                    bool ready = world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
                    if (!ready && now - (double)s.Since < AskSeconds) return NodeStatus.Running;
                    var station = Vector3.Zero;
                    if (ready)
                    {
                        var answer = world.GetComponentRO<EqsCognitiveBuffer>(child);
                        var spots = answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, answer.GetSpanRO().Length)];
                        for (int i = 0; i < spots.Length && station == Vector3.Zero; i++)
                        {
                            if (spots[i].EntityId == -1L) continue;
                            var at = new Vector3(spots[i].PositionX, spots[i].PositionY, spots[i].PositionZ);
                            if (s.Asks > 0 && Vector2.Distance(Flat(at), Flat(s.Station)) < MoveOnMetres) continue;   // a NEW station, not the one it lies at
                            station = at;
                        }
                    }
                    EqsChildSensor.Destroy(world, child);
                    s.Since = (SimInstant)now;
                    if (station == Vector3.Zero)
                    {
                        if (s.Asks == 0) { s.Asks++; s.Stage = 3; return NodeStatus.Running; }   // no station sees it: a firing pass (SR-10)
                        s.Stage = 2;                                  // no other: it stays where it is a while longer
                        return NodeStatus.Running;
                    }
                    s.Station = station;
                    s.Stage = 1;
                    float z = world.GetComponentRO<SimTransform>(self).Position.Z;
                    return LocomotionMoveTo.Issue(world, self, new Vector3(station.X, station.Y, z), p.Speed, ArriveMetres) ? NodeStatus.Running : NodeStatus.Failure;
                }
                case 1:   // going there
                {
                    var moving = LocomotionMoveTo.Status(world, self);
                    if (moving == NodeStatus.Running) return NodeStatus.Running;
                    s.Since = (SimInstant)now;
                    if (moving == NodeStatus.Failure) { s.Stage = 0; s.Asks++; return NodeStatus.Running; }   // no way there: another station
                    s.Stage = 2;
                    return NodeStatus.Running;
                }
                case 3:   // ⭐ CE-13123 — asking for the water a pass runs on
                    return AskPass(world, self, in p, ref s, now);
                case 4:   // ⭐ CE-13123 — on a pass: full speed to one end, then back to the other; its gunners fire broadside as it goes
                {
                    var moving = LocomotionMoveTo.Status(world, self);
                    if (moving == NodeStatus.Running) return NodeStatus.Running;
                    if (moving == NodeStatus.Failure && s.Passes == 0) return NodeStatus.Failure;   // the first end cannot be reached
                    s.FailedLegs = moving == NodeStatus.Failure ? (byte)(s.FailedLegs + 1) : (byte)0;   // a turn-out point on land is skipped; ⛔ never re-issued every tick
                    if (s.FailedLegs >= MaxFailedLegs) return NodeStatus.Failure;
                    s.Passes++;
                    return Leg(world, self, in p, ref s) ? NodeStatus.Running : NodeStatus.Failure;
                }
                default:  // holding — its gunners fire on what they see; a new station after a while, or at once when hit
                    if (hit || now - (double)s.Since >= HoldSeconds) { s.Stage = 0; s.Asks++; s.Since = (SimInstant)now; }
                    return NodeStatus.Running;
            }
        }

        /// <summary>⭐ <c>CE-13122</c> (SR-9) — once a boat of the wave nears the lane, the fire shifts off it (once).</summary>
        public static void ShiftIfNear(EntityRepository world, Entity self, in BoatSupportByFireParams p, ref BoatSupportByFireState s)
        {
            if (s.Shifted == 0 && p.Lane != Vector3.Zero && WaveNear(world, p.Wave, p.Lane, p.ShiftMetres)) Shift(world, self, ref s, p.Lane, p.ShiftRadius);
        }

        /// <summary>⭐ <c>CE-13122</c> — a boat of the wave (its group's roster) lies within <paramref name="metres"/> of the lane.</summary>
        public static bool WaveNear(EntityRepository world, int wave, Vector3 lane, float metres)
        {
            if (wave == 0) return false;
            var group = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, wave);
            if (group.IsNull || !world.IsAlive(group) || !world.HasComponent<Fdp.Core.CommandHierarchy.UnitRoster>(group)) return false;
            ref readonly var roster = ref world.GetComponentRO<Fdp.Core.CommandHierarchy.UnitRoster>(group);
            for (int i = 0; i < roster.Count; i++)
            {
                var boat = roster.SubordinateEntities[i];
                if (boat.IsNull || !world.IsAlive(boat) || !world.HasComponent<SimTransform>(boat)) continue;
                if (Vector2.Distance(Flat(world.GetComponentRO<SimTransform>(boat).Position), Flat(lane)) <= metres) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13122</c> — its fire shifts off the landing: its OWN sector (the one fire-control measure, <see cref="EngagementArea"/>, through the one writer — a
        /// <see cref="SetEngagementAreaEvent"/> about ITSELF): fire only from <paramref name="radius"/> round the lane outward, all round. Its gunners take their boat's sector.</summary>
        private static void Shift(EntityRepository world, Entity self, ref BoatSupportByFireState s, Vector3 lane, float radius)
        {
            s.Shifted = 1;
            if (!world.Bus.IsRegistered<SetEngagementAreaEvent>()) return;
            world.Bus.Publish(new SetEngagementAreaEvent
            {
                Entity = self, Origin = BehaviorOrigin.Superior, ArcSet = 1, ArcOrigin = lane, LeftBearing = 0f, RightBearing = 360f, MinRange = radius, MaxRange = 0f,
            });
        }

        /// <summary>⭐ <c>CE-13123</c> (SR-10) — asks <see cref="FindGunRunWater"/> for the water near the target that sees it; the pass runs from the end nearest the boat
        /// (A) to the answer farthest from it (B). None, or too short a run ⇒ Failure: nowhere on the water sees it at all.</summary>
        private static NodeStatus AskPass(EntityRepository world, Entity self, in BoatSupportByFireParams p, ref BoatSupportByFireState s, double now)
        {
            var child = EqsChildSensor.Find(world, self, Site, s.Asks);
            if (child.IsNull)
            {
                EqsChildSensor.Ensure(world, self, Site, new EqsSensor
                {
                    BlueprintId = FindGunRunWater.BlueprintId, Epoch = 1, SearchRadius = FindGunRunWater.OuterMetres,
                    PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
                    ContextPoint1 = p.Target, ContextPointMask = EqsSensor.Point1Bit,
                }, s.Asks);
                return NodeStatus.Running;
            }
            bool ready = world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
            if (!ready && now - (double)s.Since < AskSeconds) return NodeStatus.Running;
            Vector3 a = Vector3.Zero, b = Vector3.Zero;
            if (ready)
            {
                var answer = world.GetComponentRO<EqsCognitiveBuffer>(child);
                PickPass(answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, answer.GetSpanRO().Length)], Flat(world.GetComponentRO<SimTransform>(self).Position), out a, out b);
            }
            EqsChildSensor.Destroy(world, child);
            s.Since = (SimInstant)now;
            if (a == Vector3.Zero) return NodeStatus.Failure;
            s.PassA = a; s.PassB = b; s.Passes = 0; s.Stage = 4;
            float z = world.GetComponentRO<SimTransform>(self).Position.Z;
            return LocomotionMoveTo.Issue(world, self, new Vector3(a.X, a.Y, z), 0f, PassEndMetres) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ <c>CE-13123</c> — the pass's ends from the answers: A the one nearest the boat, B the one farthest from A. False (both zero) when there is none or the run
        /// would be shorter than <see cref="PassMinMetres"/>.</summary>
        public static bool PickPass(ReadOnlySpan<EqsResult> spots, Vector2 here, out Vector3 a, out Vector3 b)
        {
            a = b = Vector3.Zero;
            float nearest = float.MaxValue, farthest = 0f;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].EntityId == -1L) continue;
                var at = new Vector3(spots[i].PositionX, spots[i].PositionY, spots[i].PositionZ);
                float d = Vector2.Distance(Flat(at), here);
                if (d < nearest) { nearest = d; a = at; }
            }
            for (int i = 0; nearest < float.MaxValue && i < spots.Length; i++)
            {
                if (spots[i].EntityId == -1L) continue;
                var at = new Vector3(spots[i].PositionX, spots[i].PositionY, spots[i].PositionZ);
                float d = Vector2.Distance(Flat(at), Flat(a));
                if (d > farthest) { farthest = d; b = at; }
            }
            if (farthest >= PassMinMetres) return true;
            a = b = Vector3.Zero;
            return false;
        }

        /// <summary>⭐ <c>CE-13123</c> — the next leg, at full speed (0 = its top speed): after the first approach to A the legs run B → turn out off B → A → turn out off A → …
        /// (<see cref="LegTarget"/>).</summary>
        private static bool Leg(EntityRepository world, Entity self, in BoatSupportByFireParams p, ref BoatSupportByFireState s)
        {
            var to = LegTarget(s.Passes, s.PassA, s.PassB, p.Target, out bool turnOut);
            float z = world.GetComponentRO<SimTransform>(self).Position.Z;
            return LocomotionMoveTo.Issue(world, self, new Vector3(to.X, to.Y, z), 0f, turnOut ? TurnOutArriveMetres : PassEndMetres);
        }

        /// <summary>⭐ <c>CE-13123</c> — leg <paramref name="leg"/>'s goal: 0 = A; then B, the turn-out off B, A, the turn-out off A, again. A turn-out point lies
        /// <see cref="TurnOutMetres"/> off its end, square to the run, on the side AWAY from the target — the boat turns out to seaward, ⛔ never toward the shore it fires
        /// at (📐 <c>sr-gun-run</c>: the shortest turn at the cove's closed end swung it onto the beach).</summary>
        public static Vector3 LegTarget(int leg, Vector3 a, Vector3 b, Vector3 target, out bool turnOut)
        {
            turnOut = false;
            if (leg == 0) return a;
            int k = (leg - 1) & 3;
            if (k == 0) return b;
            if (k == 2) return a;
            turnOut = true;
            var end = k == 1 ? b : a;
            var run = Flat(b) - Flat(a);
            var n = run.LengthSquared() > 1e-6f ? Vector2.Normalize(new Vector2(-run.Y, run.X)) : Vector2.UnitX;
            if (Vector2.Dot(n, Flat(target) - Flat(end)) > 0f) n = -n;   // away from the target
            var w = Flat(end) + n * TurnOutMetres;
            return new Vector3(w.X, w.Y, end.Z);
        }

        private static void Close(EntityRepository world, Entity self, ref BoatSupportByFireState s)
        {
            var child = EqsChildSensor.Find(world, self, Site, s.Asks);
            if (!child.IsNull) EqsChildSensor.Destroy(world, child);
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
    }
}
