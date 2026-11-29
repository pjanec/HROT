using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Math;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices S1c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.8, LS-15 / LS-12 / R5-9 / R5-10) — THE LASER'S SPOT, on
    /// the MUSCLE (the node that owns the bodies; registered beside the round path in <c>CombatModule</c>): for every <see cref="LaserPointing"/>
    /// that is on, a SYNCHRONOUS trace from the device's world pose (<see cref="DevicePoses.TryWorld"/>) along its direction — against the
    /// terrain (<see cref="IWorldQuery.Trace"/> for <see cref="TracePurpose.Fire"/>: what is solid, the ground included) and against the bodies
    /// (the entity grid's <see cref="SpatialHashGrid.QuerySegment"/>, then the part test a round makes, <see cref="BodyPartRay.TryHit"/>, else
    /// the collider's cylinder) — nearest first, into the device's <see cref="LaserSpot"/> (its ONE writer).
    /// <para>⛔ Never the combat ray-cast EVENTS (<c>RaycastRequestEvent</c> is solved <c>WhenTimeAdvances</c> and would never answer in pause).
    /// ⭐ Every frame, paused or not: a spot written on a paused frame is a <see cref="LaserSpot.Preview"/> (R5-10). ⚠ The entity grid is the last
    /// advanced tick's — an entity moved in pause is met where it was (accepted for a preview, LS-15). ⛔ Nothing while a replay plays (the
    /// recording owns the spot). 0 B per steady frame (R-2084): the candidate and box buffers are on the stack, the crossing list is reused,
    /// a component is written only when its value changed.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class LaserSpotSystem : IEcsModuleSystem
    {
        /// <summary>The broad phase's candidate buffer per beam.</summary>
        public const int MaxCandidates = SightTrace.MaxCandidates;

        private EntityQuery? _lasers;
        private EntityRepository? _queryFor;
        [Fdp.Core.FrameScratch("the terrain crossings of the beam being traced, cleared per trace")]
        private readonly List<TraceCrossing> _crossings = new(32);

        /// <summary>Traces made (a rail reads it; never reset).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter, a rail reads it")]
        public long Traces { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<LaserPointing>() || !repo.IsComponentTypeRegistered<LaserSpot>()) return;
            if (_lasers == null || !ReferenceEquals(repo, _queryFor))
            {
                _lasers = repo.Query().With<LaserPointing>().Build();
                _queryFor = repo;
            }
            bool preview = deltaTime <= 0f;
            IWorldQuery? terrain = null;
            bool terrainAsked = false;
            foreach (var e in _lasers)
            {
                ref readonly var pointing = ref repo.GetComponentRO<LaserPointing>(e);
                LaserSpot next = default;
                if (pointing.On != 0)
                {
                    if (!terrainAsked) { terrain = WorldQuery.Of(view); terrainAsked = true; }
                    next.PointingSeq = pointing.Seq;
                    next.Preview = preview ? (byte)1 : (byte)0;
                    if (DevicePoses.TryWorld(repo, e, out var origin, out var rotation))
                    {
                        var local = pointing.Direction.LengthSquared() > 1e-12f ? Vector3.Normalize(pointing.Direction) : Vector3.UnitX;
                        var dir = Vector3.Normalize(Vector3.Transform(local, rotation));
                        Trace(repo, terrain, e, origin, dir, pointing.Power, ref next);
                    }
                }
                Store(repo, e, in next);
            }
            Designations.Rebuild(repo);
        }

        private void Trace(EntityRepository repo, IWorldQuery? terrain, Entity device, Vector3 origin, Vector3 dir, float power, ref LaserSpot spot)
        {
            Traces++;
            var end = origin + dir * LaserSpots.MaxRangeM;
            // SD-S4c (D-181) - the trace is SightTrace's: the ONE line the weapon's own ranging uses too
            if (!SightTrace.Trace(repo, terrain, device, origin, end, _crossings, out float bestT, out var bestEntity, out int bestPart)) return;   // no return within range: Count stays 0, the request answered
            float range = bestT * LaserSpots.MaxRangeM;
            spot.Points[0] = new LaserSpotPoint
            {
                Point = origin + (end - origin) * bestT, Range = range, Strength = LaserSpots.StrengthAt(power, range), Hit = bestEntity, Part = bestPart,
            };
            spot.Count = 1;
        }
        private static void Store(EntityRepository repo, Entity e, in LaserSpot next)
        {
            if (repo.HasComponent<LaserSpot>(e))
            {
                ref readonly var now = ref repo.GetComponentRO<LaserSpot>(e);
                if (Same(in now, in next)) return;   // unchanged: no chunk version bump, nothing re-sent
                repo.SetComponent(e, next);
                return;
            }
            if (next.PointingSeq == 0 && next.Count == 0) return;   // never lit: nothing to add
            repo.AddComponent(e, next);
        }

        private static bool Same(in LaserSpot a, in LaserSpot b)
        {
            if (a.Count != b.Count || a.Preview != b.Preview || a.PointingSeq != b.PointingSeq) return false;
            for (int i = 0; i < a.Count; i++)
            {
                var p = a.Points[i]; var q = b.Points[i];
                if (p.Point != q.Point || p.Range != q.Range || p.Strength != q.Strength || p.Hit != q.Hit || p.Part != q.Part) return false;
            }
            return true;
        }
    }
}
