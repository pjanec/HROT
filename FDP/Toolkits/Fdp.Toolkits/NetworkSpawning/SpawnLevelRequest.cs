using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.NetworkSpawning
{
    /// <summary>
    /// ⭐ <c>CE-3271</c> (Q94 D, R-3018 — 📄 docs/blueprints/Architect_Question_94_Brain_Geometry_Sites.md §5.2a) — a spawn's birth level,
    /// asked by the creator and resolved by the node that OWNS THE POSITION (it has the live terrain: a floor destroyed before the spawn is
    /// seen there). Muscle group, replicated as <c>dtSpawnLevel</c>. It stays on the entity once <see cref="Resolved"/>, so a late or
    /// repeated request can never re-snap a man who has since moved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.SpawnLevelRequest)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct SpawnLevelRequest
    {
        public SpawnHeightMode Mode;
        public short Level;
        /// <summary>1 once the position's owner applied it (or found no terrain); 0 while it waits.</summary>
        public byte Resolved;

        public readonly SpawnHeight Height => new(Mode, Level);
    }

    /// <summary>⭐ <c>CE-3271</c> — the one place a birth level is asked for and applied.</summary>
    public static class SpawnLevels
    {
        /// <summary>Asks for <paramref name="height"/> on <paramref name="entity"/> (no terrain read here). A world without the component
        /// type (a host that does not register it) resolves in place, as before CE-3271.</summary>
        public static void Request(EntityRepository world, Entity entity, SpawnHeight height)
        {
            if (height.Mode == SpawnHeightMode.Absolute || !world.HasComponent<SimTransform>(entity)) return;
            if (!world.IsComponentTypeRegistered<SpawnLevelRequest>())
            {
                Apply(world, entity, height);
                return;
            }
            world.AddComponent(entity, new SpawnLevelRequest { Mode = height.Mode, Level = height.Level });
        }

        /// <summary>
        /// ⭐ CE-4961 (LC-34, Add Entity D6c) — MOVE a placed entity to <paramref name="level"/> (0 = the ground, +n above, −n below) of the building it stands in: its Z becomes that surface at its own
        /// (x, y) and — the motion model reads the entity's current Z as its <c>zHint</c> — it STAYS there. The ONE place a level is applied to a standing entity (the birth path above is the same
        /// <c>OnLevel</c> rule). Returns null when moved, else the whole reason it was not. The caller must own the position (<c>Edits.Submit</c> routes it to the owner).
        /// </summary>
        public static string? MoveToLevel(EntityRepository world, Entity entity, int level)
        {
            if (!world.IsAlive(entity) || !world.HasComponent<SimTransform>(entity)) return "it has no position";
            if (Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain) return "there is no terrain here";
            var xf = world.GetComponent<SimTransform>(entity);
            var surfaces = terrain.SurfacesAt(xf.Position.X, xf.Position.Y, out int ground);
            int index = ground + level;
            if (index < 0 || index >= surfaces.Count) return "there is no such level here";
            xf.Position.Z = terrain.ResolveLevel(xf.Position.X, xf.Position.Y, level);
            world.SetComponent(entity, xf);
            return null;
        }

        /// <summary>Resolves <paramref name="entity"/>'s waiting request if THIS node owns its position; true when it did.</summary>
        public static bool TryResolve(EntityRepository world, Entity entity)
        {
            ref var request = ref world.GetComponentRW<SpawnLevelRequest>(entity);
            if (request.Resolved != 0 || !world.HasComponent<SimTransform>(entity) || !world.HasAuthority<SimTransform>(entity)) return false;
            Apply(world, entity, request.Height);
            request.Resolved = 1;
            return true;
        }

        /// <summary>Replaces the sent Z with the level's surface at the entity's (x, y); no terrain resident ⇒ the sent Z stands.</summary>
        private static void Apply(EntityRepository world, Entity entity, SpawnHeight height)
        {
            if (Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain) return;   // ⭐ CE-1035 Q2
            var xf = world.GetComponent<SimTransform>(entity);
            float levelZ = terrain.ResolveLevel(xf.Position.X, xf.Position.Y, height.Level);
            if (height.Mode != SpawnHeightMode.Absolute && height.Level == 0) levelZ = RestingOn(world, terrain, entity, xf.Position.X, xf.Position.Y, levelZ);   // ⭐ CE-6629 — on it, or a height above it (an aircraft placed airborne: 30 m over the SEA, not over its bed)
            // ⭐ CE-15029 (found walking tutorial T82) — an aircraft put ON something stands on its GEAR: 📐 a jet parked on a runway's pad was born with its reference point on the concrete, 1.75 m too low
            if (height.Mode == SpawnHeightMode.OnLevel && Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, entity)) levelZ += Fdp.Toolkit.Motion.FlightGround.RestHeightOf(world, entity);
            xf.Position.Z = height.Apply(levelZ, xf.Position.Z);
            world.SetComponent(entity, xf);
        }

        /// <summary>
        /// ⭐ <c>CE-6629</c> (found walking tutorial T18/T19, CE-13183; 📄 DESIGN_Vehicles_With_Decks §8a) — what a body born on "the ground" there actually RESTS on, when that is
        /// above the ground: the WATER's surface (a ship placed on the sea was born on the sea bed, 25 m down — the sim floated it at once, but in Edit it lay
        /// submerged and anything placed on it was wrong) and, above that, the highest DECK of a moving building whose box holds (x, y) (an aircraft placed on a
        /// carrier's flight deck was born on the sea bed under it and never boarded). The deck is the frame's OWN world's highest surface under (x, y) (its pieces, in its coordinates —
        /// the same pieces the air step's <c>FloorFrameAt</c> marks <c>Aboard</c> by), never its own frame. A birth, so the surface list may allocate.
        /// </summary>
        private static float RestingOn(EntityRepository world, Fdp.Toolkit.World.IWorldQuery terrain, Entity entity, float x, float y, float groundZ)
        {
            if (terrain is not Fdp.Toolkit.Terrain.TerrainWorldQuery q) return groundZ;
            float z = groundZ;
            float water = Fdp.Toolkit.Terrain.TerrainWater.Of(q.World).LevelAt(q.World, new System.Numerics.Vector2(x, y));
            if (!float.IsNaN(water) && water > z) z = water;
            // ⭐ the frame table read from the world itself, not the tick's Doors.Frames: a birth in Edit has no running tick (measured live — the deck was missed)
            var frames = Fdp.Toolkit.Terrain.FramePoses.Of(world, q.World.FrameAssets);
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (f.Entity == entity || x < f.WorldMin.X || x > f.WorldMax.X || y < f.WorldMin.Y || y > f.WorldMax.Y) continue;
                var local = f.ToLocal(new System.Numerics.Vector3(x, y, f.Position.Z));
                var surfaces = f.Pieces.Local.SurfacesAt(local.X, local.Y, out _, f.Doors);   // the frame's OWN world: its floors in its coordinates (a birth allocates)
                float top = float.NegativeInfinity;
                for (int k = 0; k < surfaces.Length; k++) if (surfaces[k] > top) top = surfaces[k];
                if (float.IsNegativeInfinity(top)) continue;
                float deck = f.ToWorld(new System.Numerics.Vector3(local.X, local.Y, top)).Z;
                if (deck > z + DeckOverGroundM) z = deck;
            }
            return z;
        }

        /// <summary>⭐ CE-6629 — a frame floor counts only this far above what is under it (a step): a vehicle's floor at the ground is the ground.</summary>
        private const float DeckOverGroundM = 0.3f;


    }
}
