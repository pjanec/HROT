using System.Collections.Generic;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, FP-4; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md §3) — the MUSCLE tells a man he is in a hole: each tick, every person whose
    /// body this node owns and who stands in a fighting position (<see cref="FightingPositions.TryStandingIn"/> over <see cref="FightingPositions.Of"/> — the one derivation the
    /// EQS points use) gets <see cref="FightingPositionOccupant"/>; leaving it removes it. The component is replicated, so the brain on CGF reads it — never the terrain.
    /// <para>⭐ Parallel contract (CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL"): a SERIAL post-movement system (it adds and removes a component — never in a parallel phase); it
    /// writes only the entity it reads; its state is the positions of the current terrain (rebuilt when the terrain instance changes) — 0 B per steady frame. Off in a replay
    /// (the recording holds the component).</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class FightingPositionOccupancySystem : IEcsModuleSystem
    {
        [WorldDerived("the fighting positions of the current terrain, rebuilt when it changes")]
        private readonly List<FightingPosition> _positions = new();
        [WorldDerived("the terrain the positions were derived from")]
        private TerrainWorld? _from;
        private EntityQuery? _people;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FightingPositionOccupant>() || Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (!ReferenceEquals(world, _from))
            {
                _from = world;
                _positions.Clear();
                if (world != null) FightingPositions.Of(world, _positions);
            }
            _people ??= repo.Query().With<SimTransform>().With<VehicleParams>().Build();
            foreach (var e in _people)
            {
                if (repo.GetComponentRO<VehicleParams>(e).Class != VehicleClass.Pedestrian) continue;
                if (repo.HasComponent<NetworkAuthority>(e) && !repo.HasAuthority<SimTransform>(e)) continue;   // the body's owner writes it
                bool had = repo.HasComponent<FightingPositionOccupant>(e);
                if (_positions.Count == 0) { if (had) repo.RemoveComponent<FightingPositionOccupant>(e); continue; }
                var tf = repo.GetComponentRO<SimTransform>(e);
                var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var facing = new Vector2(f3.X, f3.Y);
                if (FightingPositions.TryStandingIn(_positions, tf.Position, facing, out var p))
                {
                    var now = new FightingPositionOccupant { At = p.At, LipFacing = p.LipFacing, Depth = p.Depth, Kind = p.Kind };
                    if (!had) repo.AddComponent(e, now);
                    else if (repo.GetComponentRO<FightingPositionOccupant>(e) is var was && (was.At != now.At || was.LipFacing != now.LipFacing)) repo.SetComponent(e, now);
                }
                else if (had) repo.RemoveComponent<FightingPositionOccupant>(e);
            }
        }
    }
}
