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
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13120</c> / <c>CE-13121</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-7 / SR-8) — <c>BoatSupportByFire</c>: a gunboat supports by fire from the
    /// WATER. It asks the EQS for a station (<see cref="FindGunboatStation"/>: 300–1 000 m off the target, on water, seeing it, nearest first — the brain never reads the water,
    /// R-2037 / R-4405), goes there and holds; its gunners pick and fire for themselves on what they see (<c>FireFromSeat</c>, as in the duel). It is not a fixed target: a new
    /// station every <see cref="HoldSeconds"/>, and at once when it is hit. Success after its time; Failure when the first ask finds no station.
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
        [BTreeDefinition(BehaviorNames.BoatSupportByFire, Curated = true, Group = "Library/Naval", ParamsType = typeof(Blackboard))]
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
                        if (s.Asks == 0) return NodeStatus.Failure;   // nowhere on the water sees it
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

        private static void Close(EntityRepository world, Entity self, ref BoatSupportByFireState s)
        {
            var child = EqsChildSensor.Find(world, self, Site, s.Asks);
            if (!child.IsNull) EqsChildSensor.Destroy(world, child);
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
    }
}
