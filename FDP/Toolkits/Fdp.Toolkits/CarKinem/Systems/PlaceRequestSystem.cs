using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;

namespace CarKinem.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-6512</c> (docs/designs/training/DESIGN_Training_Data_And_Rules.md §48 LR-1) — applies a brain's <see cref="PlaceRequest"/> on the node that owns the body's <c>SimTransform</c> (the muscle; on the
    /// editor the same node): when a body's <c>Seq</c> is one this node has not applied, it PUTS the body at the point and facing, zeroes its velocity and speed, and remembers the <c>Seq</c> — once per number, so a
    /// repeated sample does nothing. The move is the drag hook's pattern (<c>SimHostApp.TestHook_SimulateDrag</c>): write <c>SimTransform</c>; the movement model reads it back on its next pass (its
    /// "bridge from SimTransform to 2D locals"), and the position egress compares it with the shadow, so nothing else needs marking. ONE writer of the body's place for a reset.
    /// <para>Serial, in the Simulation phase before the move (a paused world places too: <see cref="TickPolicy.EveryFrame"/>). 0 B in the steady state: the query is built once per world, the memo is a field,
    /// and an index walk over the (few) bodies that carry a request.</para>
    /// <para>⚠ The memo is per body and per node. A world REPLACED in place (a restore) ⇒ every request then present is ADOPTED as applied, never applied again — a restored man stays where he was saved.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.EveryFrame)]
    [Fdp.Core.NotState("a system; its per-body memo of the last applied Seq is rebuilt (adopted) when the world is replaced")]
    public sealed class PlaceRequestSystem : IEcsModuleSystem
    {
        private readonly Dictionary<Entity, uint> _applied = new();
        private EntityQuery? _query;
        private EntityRepository? _queryWorld;
        private int _epoch;
        private bool _adopt = true;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<PlaceRequest>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // a replay: the recording owns the world
            if (!ReferenceEquals(repo, _queryWorld) || _query is null)
            {
                _query = repo.Query().With<PlaceRequest>().With<SimTransform>().WithOwned<SimTransform>().Build();
                _queryWorld = repo; _applied.Clear(); _adopt = true;
            }
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(repo, ref _epoch)) { _applied.Clear(); _adopt = true; }

            bool adopt = _adopt; _adopt = false;
            foreach (var e in _query)
            {
                ref readonly var req = ref repo.GetComponentRO<PlaceRequest>(e);
                if (adopt) { _applied[e] = req.Seq; continue; }
                if (_applied.TryGetValue(e, out uint seen) ? seen == req.Seq : req.Seq == 0) continue;   // once per Seq; a body first seen with Seq 0 asks for nothing
                _applied[e] = req.Seq;
                Place(repo, e, in req);
            }
        }

        /// <summary>Puts <paramref name="e"/> at <paramref name="req"/>'s point and facing, standing still.</summary>
        internal static void Place(EntityRepository repo, Entity e, in PlaceRequest req)
        {
            ref var tf = ref repo.GetComponentRW<SimTransform>(e);
            tf.Position = req.Pos;
            tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, req.Yaw);
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(e)) repo.GetComponentRW<SimVelocity>(e) = default;
            if (repo.IsComponentTypeRegistered<VehicleState>() && repo.HasComponent<VehicleState>(e)) repo.GetComponentRW<VehicleState>(e).Speed = 0f;
        }
    }
}
