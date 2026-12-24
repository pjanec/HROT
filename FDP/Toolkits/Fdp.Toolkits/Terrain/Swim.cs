using System.Numerics;
using Fdp.Core;
using Hrot.MuscleCharacter.Animation.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13095</c> (NV-1, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §5, §9c) — THE swim rule: a man in water deeper than <see cref="DeepM"/> SWIMS —
    /// at most <see cref="SpeedMps"/>, his position on the water's surface (<see cref="WaterSurface.HeightAt"/>; the IG lowers the body so the head sits at the
    /// water line), no weapon (<c>LinkTraversals.HandsFree</c>). Shallower he wades and walks. The muscle's walker step applies it
    /// (<c>CarKinematicsSystem.FinishMove</c>) and marks <see cref="StanceStatus.Swimming"/>, which rides the stance message to every node and the IG.
    /// </summary>
    public static class Swim
    {
        /// <summary>Deeper than this (m) a man swims; shallower he wades.</summary>
        public const float DeepM = 1.2f;

        /// <summary>A swimmer's top speed (m/s).</summary>
        public const float SpeedMps = 0.7f;

        /// <summary>⭐ User, <c>2026-12-21</c>: <i>"When soldier jumps out of a boat landing on the shore he should not switch to swimming when the depth is low. You should be
        /// wading … Same when he is swimming to the beach. He should stand up when the depth allows for it and be wading."</i> — in water deeper than this (m, about the knee)
        /// and no deeper than <see cref="DeepM"/> a man WADES: on the bed, at most <see cref="WadeSpeedMps"/>.</summary>
        public const float WadeDepthM = 0.5f;

        /// <summary>A wading man's top speed (m/s).</summary>
        public const float WadeSpeedMps = 1.0f;

        /// <summary>Whether a man at <paramref name="p"/> wades (knee deep or more, still in his depth).</summary>
        public static bool Wading(TerrainWorld world, TerrainWater water, Vector2 p)
        {
            float d = water.DepthAt(world, p);
            return d > WadeDepthM && d <= DeepM;
        }

        /// <summary>Whether a man at <paramref name="p"/> is out of his depth.</summary>
        public static bool Deep(TerrainWorld world, TerrainWater water, Vector2 p) => water.DepthAt(world, p) > DeepM;

        /// <summary>⭐ CE-3753 / ⭐ CE-3824 (DESIGN_Swimmers_On_The_Navmesh §9 T2) — how far above the still water a body must stand to be on a DECK over it (m); at the surface or below it, he is IN the water.</summary>
        public const float DeckClearanceM = 0.1f;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §9 T2) — is a PERSON at <paramref name="at"/> in the water (not merely over it)? Under a water polygon AND no higher
        /// than its level + <see cref="DeckClearanceM"/> — ⛔ a man standing on a deck over the open sea is NOT in the water (the 2-D test walked him overboard). The caller adds "not aboard"
        /// where it knows it (a frame's floor, the <c>Aboard</c> mark). Allocation-free.
        /// </summary>
        public static bool InTheWater(TerrainWorld world, TerrainWater water, Vector3 at)
        {
            var p = new Vector2(at.X, at.Y);
            if (water.At(p) is not { } body) return false;
            return at.Z <= TerrainWater.LevelOf(world, body) + DeckClearanceM;
        }

        /// <summary>Whether <paramref name="e"/> is swimming now (its muscle marked it).</summary>
        public static bool IsSwimming(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<StanceStatus>() && repo.HasComponent<StanceStatus>(e) && repo.GetComponentRO<StanceStatus>(e).Swimming != 0;
    }
}
