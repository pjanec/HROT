using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace CarKinem.Systems
{
    /// <summary>
    /// ⭐ CE-3293 S5 (R-3036 §1b; docs/blueprints/DESIGN_Paused_And_Stepped_Execution.md §8, approved "split") — the paused-time half
    /// of <see cref="CarKinematicsSystem"/>: a vehicle or person DRAGGED while time stands still lands on the surface under it at
    /// once, as it did when the movement model ran on paused frames too. On a frame that advances the movement model itself holds
    /// it to the surface, so this system does nothing then. Same bodies (owned, not carried, not descending) and the same per-entity
    /// clamping flag as the movement model.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class GroundClampWhilePausedSystem : IEcsModuleSystem
    {
        private readonly System.Func<EntityRepository, bool>? _terrainSettling;

        public GroundClampWhilePausedSystem() { }

        /// <summary>
        /// ⭐ <c>CE-3702</c> — <paramref name="terrainSettling"/> answers true while the world's terrain is still being made (the editor's live overlay has not committed its first bake): the clamp then does NOTHING, so a body authored under the
        /// ground (a man in a buried room) is not lifted onto the base world's ground before the room exists. Allocation-free by contract. Null ⇒ never settling, as before.
        /// </summary>
        public GroundClampWhilePausedSystem(System.Func<EntityRepository, bool>? terrainSettling) { _terrainSettling = terrainSettling; }

        /// <summary>The predicate this system holds (a rail reads it: the pack's module must not be built with null).</summary>
        public System.Func<EntityRepository, bool>? TerrainSettling => _terrainSettling;

        /// <summary>⭐ <c>CE-6707</c> (found walking tutorial T116) — a PERSON out of his depth rides the water, as the movement model has it: the clamp landed him on
        /// <paramref name="bedZ"/>, so a swimmer placed on the sea lay on its bed in the editor, and was saved there. Only from the bed (a deck or a tunnel
        /// is not the bed).</summary>
        private static float SwimmersSurface(EntityRepository repo, Entity e, System.Numerics.Vector3 at, float bedZ)
        {
            if (!repo.HasComponent<CarKinem.Core.VehicleParams>(e) || repo.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class != CarKinem.Core.VehicleClass.Pedestrian) return bedZ;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } world) return bedZ;
            var water = Fdp.Toolkit.Terrain.TerrainWater.Of(world);
            var p = new System.Numerics.Vector2(at.X, at.Y);
            if (!water.Any || !water.Contains(p) || !Fdp.Toolkit.Terrain.Swim.Deep(world, water, p)) return bedZ;
            if (System.MathF.Abs(bedZ - world.GroundHeightAt(p.X, p.Y)) > CarKinem.Controllers.HumanGait.OnFloorTolerance) return bedZ;
            float level = water.LevelAt(world, p);
            return float.IsNaN(level) ? bedZ : level;
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (deltaTime > 0f || view is not EntityRepository repo) return;   // advancing: the movement model clamps
            if (_terrainSettling != null && _terrainSettling(repo)) return;   // ⭐ CE-3702 — the terrain under the bodies is not final yet
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);
            if (terrain == null) return;
            bool clampFlags = repo.IsComponentTypeRegistered<Fdp.Modules.Geographic.Components.GroundClampingConfig>();
            foreach (var e in CarKinematicsSystem.MovedBodies(repo))   // built per run, as the movement model does (tables come late)
            {
                if (!CarKinematicsSystem.IsClamped(repo, e, clampFlags)) continue;
                // ⭐ CE-1480 G4 — READ first, take the write reference only when the height differs: GetComponentRW stamps the table's chunk
                //   version, and a paused world re-stamped every clamped body's chunk every frame though nothing moved — which kept every
                //   change gate downstream (map culling, the recorder, the view copy) permanently "changed".
                ref readonly var at = ref repo.GetComponentRO<SimTransform>(e);
                // ⭐⭐ CE-16003 (CE-3753's rule, H-5, which this system missed) — a vehicle never stands on its OWN floor: 📐 a parked bus climbed its saloon 0.35 m every paused frame (12 m up after a pause)
                float z;
                var before = Fdp.Toolkit.Terrain.TerrainWorld.Asker;
                Fdp.Toolkit.Terrain.TerrainWorld.Asker = e;
                try { z = terrain.SurfaceZ(at.Position.X, at.Position.Y, at.Position.Z); }
                finally { Fdp.Toolkit.Terrain.TerrainWorld.Asker = before; }
                z = SwimmersSurface(repo, e, at.Position, z);
                if (z != at.Position.Z) repo.GetComponentRW<SimTransform>(e).Position.Z = z;
            }
        }
    }
}
