using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Parameters;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ Buildings §3d P2 (R-217) — a round through the TERRAIN, by the SAME rule as through armour (📄
    /// <c>docs/DESIGN_Building_Interiors.md</c> §3d, §3h): each piece the round crosses (<see cref="TerrainWorld.QueryFire(Vector3, Vector3)"/>)
    /// resists with its material's mm RHA per metre × the path inside it; the round passes with
    /// <see cref="ArmorModel.PenetrationChance"/>; along the line the chances MULTIPLY into the round's damage (the EXPECTED value,
    /// no dice — as <c>ArmorModel</c>), and its penetration is reduced by what it crossed. A crossing it cannot pass at all
    /// (chance ≤ <see cref="StopChance"/>) STOPS it there.
    /// <para>An UNKNOWN round (penetration ≤ 0) meets terrain with <see cref="EngineFallbacks.UnknownRoundTerrainPenetrationMm"/>
    /// and stays unknown afterwards (it still ignores armour — <see cref="ArmorModel.HitDamage"/>). A known round that is spent
    /// keeps <see cref="SpentPenetrationMm"/>, never 0 — 0 would turn it into an unknown round that ignores armour.</para>
    /// </summary>
    public static class TerrainPenetration
    {
        /// <summary>A crossing passed with at most this chance stops the round (the ramp is exactly 0 below pen/armour = 0.8).</summary>
        public const float StopChance = 1e-3f;

        /// <summary>What a KNOWN round that has spent its penetration keeps: it still kills a soft target, never armour.</summary>
        public const float SpentPenetrationMm = 1e-3f;

        [ThreadStatic] private static List<Fdp.Toolkit.World.TraceCrossing>? t_crossings;

        /// <summary>
        /// Carries a round of <paramref name="damage"/> and <paramref name="penetration"/> along <paramref name="from"/> →
        /// <paramref name="to"/> through <paramref name="world"/>, updating both to what arrives at the far end.
        /// </summary>
        /// <param name="stopT">Where the round stopped (0..1 along the segment) when the result is true; 1 otherwise.</param>
        /// <returns>True when a crossing stopped the round.</returns>
        /// <param name="log">⭐ T-4 — when given, each crossing is appended (what, where, the round's chance through it) for the shot log.</param>
        /// <param name="doors">⭐ R-219 — the door states of the caller's view (<see cref="DoorStates.Of(Fdp.ModuleHost.Abstractions.ISimulationView, TerrainWorld)"/>); null = as authored.</param>
        /// <param name="impacts">⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10 IM-2) — when given, the surfaces the round marks: an
        /// <see cref="ImpactKind.Entry"/> and an <see cref="ImpactKind.Exit"/> for each crossing it passes, a <see cref="ImpactKind.Stop"/>
        /// where it stops — each with the face's normal (zero = unknown).</param>
        /// <param name="panes">⭐ <c>CE-5033</c> GW-2 — when given, each window PANE the round passes: its query piece and where it crossed (the window's hit).</param>
        public static bool Carry(Fdp.Toolkit.World.IWorldQuery world, Vector3 from, Vector3 to, ref float damage, ref float penetration, out float stopT,
            List<ShotCrossing>? log = null, List<RoundImpact>? impacts = null, List<PaneHit>? panes = null, List<BodyHit>? bodies = null)
        {
            stopT = 1f;
            var crossings = t_crossings ??= new List<Fdp.Toolkit.World.TraceCrossing>();
            world.Trace(from, to, Fdp.Toolkit.World.TracePurpose.Fire, crossings);   // ⭐ CE-1035 Q1 — through the world query (its doors are bound)
            float length = Vector3.Distance(from, to);
            foreach (var c in crossings)
            {
                float roundPen = EngineFallbacks.TerrainPenetrationOrFallback(penetration);
                // ⭐ CE-3750 (Vehicles_With_Decks §3a) — a crossing of a vehicle's HULL: the round as it ARRIVES at the plate (the vehicle's own armour model takes it from there)
                if (bodies != null && !c.Body.IsNull && c.T > 1e-5f) bodies.Add(new BodyHit(c.Body, Vector3.Lerp(from, to, Math.Clamp(c.T, 0f, 1f)), damage, penetration));
                bool passed = Cross(c.Loss, ref damage, ref penetration);
                if (passed && c.Stop > 0f) damage *= 1f - c.Stop;   // ⭐ CE-4369 (S4) — a wood's trunks stop a share of rounds (expected value)
                var entry = Vector3.Lerp(from, to, Math.Clamp(c.T, 0f, 1f));
                log?.Add(new ShotCrossing(c.Kind, c.Label, c.Material ?? "", c.Loss, roundPen,
                    ArmorModel.PenetrationChance(roundPen, c.Loss) * (1f - c.Stop), passed, entry));
                if (!passed)
                {
                    stopT = Math.Clamp(c.T, 0f, 1f);
                    impacts?.Add(new RoundImpact(entry, c.EntryNormal, ImpactKind.Stop, ImpactMaterials.Of(c.Material), impacts == null ? -1 : Fdp.Toolkit.Terrain.TerrainObstacles.IndexOfLabel(c.Label)));
                    return true;
                }
                if (panes != null && c.Kind == Fdp.Toolkit.Terrain.TerrainWorld.PaneKind && c.Piece >= 0) panes.Add(new PaneHit(c.Piece, entry, c.Frame));   // ⭐ CE-5033
                // a piece the round was already inside at the segment's start was marked by the segment that entered it (its exit too:
                // the far face lies on the same straight line, past that segment's end)
                if (impacts != null && c.T > 1e-5f && c.Stop <= 0f && c.Kind != Fdp.Toolkit.Terrain.TerrainWorld.PaneKind)   // ⭐ CE-5032 — no decal on glass: its cracks are its window's state (GW-2/3)   // ⭐ CE-4369 — a wood is no surface: no entry / exit mark
                {
                    int obstacle = Fdp.Toolkit.Terrain.TerrainObstacles.IndexOfLabel(c.Label);   // ⭐ CE-11117 — a static obstacle's prism names its entity
                    impacts.Add(new RoundImpact(entry, c.EntryNormal, ImpactKind.Entry, ImpactMaterials.Of(c.Material), obstacle));
                    float exitT = length > 0f ? c.T + c.PathMetres / length : c.T;
                    impacts.Add(new RoundImpact(from + (to - from) * exitT, c.ExitNormal, ImpactKind.Exit, ImpactMaterials.Of(c.Material), obstacle));
                }
            }
            return false;
        }

        /// <summary>
        /// One crossing of <paramref name="resistanceMmRha"/>: the round passes with <see cref="ArmorModel.PenetrationChance"/>, its
        /// damage is scaled by that chance and a known round's penetration reduced by the resistance.
        /// </summary>
        /// <returns>False when the round cannot pass (it stops here).</returns>
        public static bool Cross(float resistanceMmRha, ref float damage, ref float penetration)
        {
            float effective = EngineFallbacks.TerrainPenetrationOrFallback(penetration);
            float chance = ArmorModel.PenetrationChance(effective, resistanceMmRha);
            if (chance <= StopChance) return false;
            damage *= chance;
            if (penetration > 0f) penetration = MathF.Max(penetration - resistanceMmRha, SpentPenetrationMm);
            return true;
        }
    }

    /// <summary>⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10 IM-2) — what a round did at a surface.</summary>
    public enum ImpactKind : byte
    {
        /// <summary>It entered a piece it then passed through.</summary>
        Entry = 0,
        /// <summary>It left a piece it passed through (the far side of a fence, a wall).</summary>
        Exit = 1,
        /// <summary>It stopped here (a wall it could not pass, the ground).</summary>
        Stop = 2,
    }

    /// <summary>⭐ <c>CE-1128</c> — one surface a round marked: where, the face's outward normal (zero = unknown), and what it did.</summary>
    public readonly record struct RoundImpact(Vector3 At, Vector3 Normal, ImpactKind Kind, ImpactMaterial Material = ImpactMaterial.Unknown, int Obstacle = -1);   // ⭐ CE-11117 — Obstacle: the entity index of the static obstacle whose prism it is (-1 none)   // ⭐ CE-11009 (RR-9) — what it struck

    /// <summary>⭐ <c>CE-5033</c> GW-2 — a window pane a round passed: the terrain query piece (<see cref="Fdp.Toolkit.Terrain.TerrainWorld.PaneOf"/> after the prisms) and where.</summary>
    public readonly record struct PaneHit(int Piece, Vector3 At, Fdp.Core.Entity Frame = default);

    /// <summary>⭐ <c>CE-3750</c> — a round met a vehicle's HULL (a crossing with a <c>Body</c>): which vehicle, where, and the round's damage and penetration as it arrived.</summary>
    public readonly record struct BodyHit(Fdp.Core.Entity Body, Vector3 At, float Damage, float Penetration);
}
