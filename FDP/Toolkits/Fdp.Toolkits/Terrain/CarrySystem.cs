using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3608</c> (underground stage C4; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.3, §7.9, §7.2a) — the CARRY
    /// for bodies standing in moving buildings, AFTER every mover of the frame (the walkers' step, the ground vehicles, the air bodies, a landing):
    /// each <see cref="Aboard"/> body is put at its frame's pose THIS frame × its <see cref="Aboard.Local"/>, so a rider and his frame agree at the end
    /// of every frame — no lag (§7.3: ~1 m at 70 m/s if he copied the frame's last move).
    /// <para>⭐ BY DEPTH (§7.9): bodies on frames that stand in nothing first, then bodies on frames that are themselves aboard — a man in a jeep in an
    /// aircraft is placed after the jeep, the jeep after the aircraft. A chain deeper than <see cref="MaxDepth"/> is placed at that depth.</para>
    /// <para>⭐ The occupants SEATED in a carried vehicle are seated again right after it, by the ONE seat formula
    /// (<see cref="Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose"/>), so they ride with it in the same frame.</para>
    /// <para>⭐ Posture (§7.2a): a man standing or crouched stays UPRIGHT (world vertical, his heading = the frame's + his local one); a man lying, a
    /// vehicle, a thing follows the deck's tilt.</para>
    /// <para>⭐ Only where the body's position is OWNED (the seat rule, §7.7). Writes only the body it places (and its seated occupants), serially.</para>
    /// <para>⚠ <b>Deviation from §7.3</b> (as built, §7.3a): the ordinary SEAT carry stays in <c>EmbarkedStateSystem</c> (Input, one frame behind, as
    /// before) — moving it would change every passenger's timing and the existing seat rails, which C4's first condition keeps unchanged. This
    /// system seats only the occupants of a vehicle that rides a frame. Both use the one formula.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    [UpdateAfter(typeof(global::CarKinem.Systems.CarKinematicsSystem))]
    [UpdateAfter(typeof(global::Fdp.Toolkit.CarKinem.Systems.LinearKinematicsSystem))]
    [UpdateAfter(typeof(Fdp.Toolkit.Motion.AirMotionSystem))]
    [UpdateAfter(typeof(Fdp.Toolkit.Motion.DescentLandingSystem))]
    public sealed class CarrySystem : IEcsModuleSystem
    {
        /// <summary>The deepest frame chain carried (§7.9: a deeper one is refused at boarding — E5).</summary>
        public const int MaxDepth = 4;

        [Fdp.Core.WorldDerived("per-frame scratch cleared at the start of Execute")]
        private readonly List<Entity>[] _byDepth = { new(8), new(8), new(8), new(8) };
        private EntityQuery? _query, _seated;
        private EntityRepository? _queryRepo;

        /// <summary>Bodies this system placed (rails).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Placed { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<Aboard>() || !repo.IsComponentTypeRegistered<SimTransform>()) return;
            if (!ReferenceEquals(repo, _queryRepo))
            {
                _query = repo.Query().With<Aboard>().With<SimTransform>().Build();
                _seated = repo.IsComponentTypeRegistered<IsEmbarkedTag>() ? repo.Query().With<IsEmbarkedTag>().With<SimTransform>().Build() : null;
                _queryRepo = repo;
            }
            for (int d = 0; d < MaxDepth; d++) _byDepth[d].Clear();
            foreach (var e in _query!)
            {
                if (!Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, e)) continue;
                _byDepth[DepthOf(repo, e) - 1].Add(e);
            }
            bool stance = repo.IsComponentTypeRegistered<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            bool kinds = repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>();
            for (int d = 0; d < MaxDepth; d++)
            {
                var list = _byDepth[d];
                for (int i = 0; i < list.Count; i++)
                    if (Place(repo, list[i], stance, kinds)) SeatOccupants(repo, list[i]);
            }
        }

        /// <summary>1 = on a frame that stands in nothing; 2 = on a frame that is itself aboard one; … (capped at <see cref="MaxDepth"/>).</summary>
        private static int DepthOf(EntityRepository repo, Entity e)
        {
            int depth = 1;
            var frame = repo.GetComponentRO<Aboard>(e).Frame.Resolve(repo);
            while (depth < MaxDepth && !frame.IsNull && repo.IsAlive(frame) && repo.HasComponent<Aboard>(frame))
            {
                depth++;
                frame = repo.GetComponentRO<Aboard>(frame).Frame.Resolve(repo);
            }
            return depth;
        }

        /// <summary>Puts <paramref name="e"/> at its frame's pose × its local place; false when its frame is gone (C6 drops it).</summary>
        private bool Place(EntityRepository repo, Entity e, bool stance, bool kinds)
        {
            var a = repo.GetComponentRO<Aboard>(e);
            var frame = a.Frame.Resolve(repo);
            if (frame.IsNull || !repo.IsAlive(frame) || !repo.HasComponent<SimTransform>(frame)) return false;
            var ft = repo.GetComponentRO<SimTransform>(frame);
            Quaternion fr = ft.Rotation;
            if (fr.LengthSquared() < 1e-12f) fr = Quaternion.Identity; else fr = Quaternion.Normalize(fr);
            var pos = ft.Position.AsVector3 + Vector3.Transform(a.Local, fr);
            Quaternion rot;
            if (Upright(repo, e, stance, kinds))
            {
                var x = Vector3.Transform(Vector3.UnitX, fr);
                rot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(x.Y, x.X) + a.LocalYaw);
            }
            else rot = Quaternion.Normalize(fr * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a.LocalYaw));   // lying, a vehicle, a thing: the deck's tilt
            ref readonly var at = ref repo.GetComponentRO<SimTransform>(e);
            Quaternion atRot = at.Rotation;
            if (at.Position.AsVector3 != pos || atRot != rot)   // written only when it moved (a paused world re-stamps nothing — CE-1480 G4's rule)
            {
                ref var t = ref repo.GetComponentRW<SimTransform>(e);
                t.Position = pos;
                t.Rotation = rot;
            }
            Placed++;
            return true;
        }

        /// <summary>A PERSON standing or crouched stays upright; a man lying, a vehicle, a thing follows the deck (§7.2a).</summary>
        private static bool Upright(EntityRepository repo, Entity e, bool stance, bool kinds)
        {
            if (!kinds || !repo.HasComponent<global::CarKinem.Core.VehicleParams>(e) || repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(e).Class != global::CarKinem.Core.VehicleClass.Pedestrian) return false;
            return !(stance && repo.HasComponent<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e)
                     && repo.GetComponentRO<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).CurrentStance == Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
        }

        /// <summary>The occupants seated in <paramref name="vehicle"/>, seated again by the one seat formula now that it moved (owned positions only).</summary>
        private void SeatOccupants(EntityRepository repo, Entity vehicle)
        {
            if (_seated == null) return;
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(vehicle);
            bool person = Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(repo, vehicle);
            foreach (var p in _seated)
            {
                var tag = repo.GetComponentRO<IsEmbarkedTag>(p);
                if (tag.VehicleEntity != vehicle || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, p)) continue;
                Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose(repo, vehicle, in tag, in v, person, out var pos, out var rot);
                ref var t = ref repo.GetComponentRW<SimTransform>(p);
                t.Position = pos;
                t.Rotation = rot;
                Placed++;
            }
        }
    }
}
