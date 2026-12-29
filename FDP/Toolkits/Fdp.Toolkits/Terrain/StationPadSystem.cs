using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3922</c> (R-2037, R-4405; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2) — the MUSCLE resolves each station's roof pad: for every station whose
    /// body this node owns and whose type carries a pad, the surface under the pad point (<see cref="TerrainWorld.SurfaceZ(float, float, float, DoorStates?)"/> asked from far above, the
    /// rule a rotorcraft lands by) is written as <see cref="StationPadSurface"/>. Resolved once; again when the terrain instance changes (a load, a rebake) or the pad point moves.
    /// <para>⭐ Parallel contract: a SERIAL post-movement system (it adds a component); it writes only the entity it reads; 0 B per steady frame. Off in a replay (the recording holds
    /// the component).</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class StationPadSystem : IEcsModuleSystem
    {
        /// <summary>How far above the station a pad's roof is searched for (m), and how high a surface there must be to be a roof at all.</summary>
        private const float SearchM = 1000f, RaisedM = 1f;

        [WorldDerived("the terrain the pads were last resolved on")]
        private TerrainWorld? _from;
        private EntityQuery? _stations;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<StationPadSurface>() || !repo.IsComponentTypeRegistered<DroneStock>()
                || Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            bool moved = !ReferenceEquals(world, _from);
            _from = world;
            _stations ??= repo.Query().With<SimTransform>().With<DroneStock>().Build();   // a station holds a stock; the type says whether it has a pad
            foreach (var e in _stations)
            {
                if (repo.HasComponent<NetworkAuthority>(e) && !repo.HasAuthority<SimTransform>(e)) continue;   // the body's owner writes it
                if (!CombatTkb.TryGetTemplate(repo, e, out var t) || t.GetDescriptor<StationDto>()?.Pad is not { } pad) continue;
                var at = DroneHqs.LaunchPointOf(repo, e, pad.ForwardM, pad.LeftM);
                bool had = repo.HasComponent<StationPadSurface>(e);
                if (had && !moved && repo.GetComponentRO<StationPadSurface>(e).At == at) continue;
                if (world == null) { if (had) repo.RemoveComponent<StationPadSurface>(e); continue; }
                float surface = world.SurfaceZ(at.X, at.Y, at.Z + SearchM, DoorStates.Of(repo));
                var now = new StationPadSurface { At = at, SurfaceZ = surface, Raised = surface > at.Z + RaisedM ? (byte)1 : (byte)0 };
                if (!had) repo.AddComponent(e, now);
                else if (repo.GetComponentRO<StationPadSurface>(e) is var was && (was.At != now.At || was.SurfaceZ != now.SurfaceZ || was.Raised != now.Raised)) repo.SetComponent(e, now);
            }
        }
    }
}
