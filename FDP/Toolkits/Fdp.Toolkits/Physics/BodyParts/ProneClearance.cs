using System;
using System.Numerics;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>How a prone request resolves against the terrain.</summary>
    public enum ProneFitKind : byte { Fits = 0, Pushed = 1, Turned = 2, Blocked = 3 }

    /// <summary>The answer of <see cref="ProneClearance.Resolve"/>: where and how he lies (position / yaw are the START's when <see cref="Kind"/> is Fits or Blocked).</summary>
    public readonly record struct ProneFit(ProneFitKind Kind, Vector3 Position, float Yaw, float Shift);

    /// <summary>The lying body's footprint in its body frame (x forward, y left): metres ahead of the position, behind it, and to either side; <c>RestFrom</c> = where the forearms + rifle begin (the front of the head box) — that part may REST on something lower than his eye (rest rule, §7 A-16).</summary>
    public readonly record struct BodyExtent(float Front, float Back, float HalfWidth, float RestFrom = float.MaxValue);

    /// <summary>Tunables of <see cref="ProneClearance"/> (engine defaults, TKB-overridable later).</summary>
    public readonly record struct ProneClearanceParams(float MaxShift, float Step, float BandLow, float BandHigh, float ReAimDegrees, float MoveRetryMetres, float RestHeight)
    {
        /// <summary>PC-4 / PC-3 / PC-9 / PC-8 — the design's defaults.</summary>
        public static readonly ProneClearanceParams Default = new(MaxShift: 1.0f, Step: 0.05f, BandLow: 0.05f, BandHigh: 0.45f, ReAimDegrees: 20f, MoveRetryMetres: 0.5f, RestHeight: Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightProne);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-2…PC-5) — does a man LYING DOWN fit where he stands? Pure: the footprint is the
    /// <see cref="PersonBody"/> Prone table's extent (the hit model's own boxes — one source) plus the rifle; <see cref="Clear"/> asks the terrain whether the
    /// body band (floor + 0.05 … 0.45 m) is free along the whole lie; <see cref="Resolve"/> returns the order <b>Fits → PUSH BACK (keep the facing) → TURN
    /// (only when not aiming) → BLOCKED</b>. The floor / occupancy tests of the pushed spot are <see cref="TerrainCoverProvider"/>'s (the SetBack's) — shared, not copied.
    /// ⚠ No allocation: it runs on the muscle's prone request and re-resolve, never per frame in the steady state.
    /// </summary>
    public static class ProneClearance
    {
        /// <summary>Metres a rifle reaches along the lie from the shoulder pocket. ⚠ NO weapon length exists in the TKB (a mount's MuzzleOffsetX is a muzzle OFFSET for
        /// the shot, not a length) — measured: the drawn rifle is 1.12 m (<c>BlockFigureWeapons.ScopedRifleLength</c>, Hrot.Presentation — not referenced from here), the
        /// shot starts <c>CombatConstants.MuzzleOffsetMeters</c> = 1.0 m along the aim. A named constant until a weapon type carries its length.</summary>
        public const float RifleLength = 1.12f;

        /// <summary>The butt sits in the shoulder pocket, behind the upper-arm box's centre the table is read at (m) — so the muzzle lies ~1.2 m ahead of the position.</summary>
        public const float RifleStockInset = 0.3f;

        /// <summary>Sample spacing along and across the lie (PC-3).</summary>
        public const float SampleSpacing = 0.15f;

        /// <summary>The turns tried, in order, when not aiming (PC-5): ±90°, ±60°, ±120°.</summary>
        private static readonly float[] TurnDegrees = { 90f, -90f, 60f, -60f, 120f, -120f };

        /// <summary>The footprint of a lying man: the Prone box table's extent (armed) or the civilian prone one, the armed front reaching to the rifle's muzzle.</summary>
        public static BodyExtent Footprint(bool armed)
        {
            if (!armed)
            {
                var (cf, cb, cw) = PersonBody.Extent(PersonPose.CivilianProne);
                return new BodyExtent(cf, cb, cw, HeadFront(PersonPose.CivilianProne));
            }
            var (front, back, half) = PersonBody.Extent(PersonPose.Prone);
            foreach (var box in PersonBody.Boxes(PersonPose.Prone))
                if (box.Part == PersonPart.UpperArmR)
                    front = MathF.Max(front, box.Centre.X + RifleLength - RifleStockInset);
            return new BodyExtent(front, back, half, HeadFront(PersonPose.Prone));
        }

        /// <summary>The front of the head box of <paramref name="pose"/> (body frame): the forearms and the rifle lie beyond it.</summary>
        private static float HeadFront(PersonPose pose)
        {
            foreach (var box in PersonBody.Boxes(pose))
                if (box.Part == PersonPart.Head) return box.Centre.X + box.Half.X;
            return float.MaxValue;
        }

        /// <summary>
        /// The body band is free along the whole lie: no solid at the samples every <see cref="SampleSpacing"/> along the centreline and both sides, and no wall
        /// between the samples (a thin wall crossing the centreline 0.25 m up). <paramref name="yaw"/> in radians, counter-clockwise from +X.
        /// </summary>
        public static bool Clear(TerrainWorld world, Vector3 at, float floorZ, float yaw, in BodyExtent extent, in ProneClearanceParams p)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float zLo = floorZ + p.BandLow, zHi = floorZ + p.BandHigh, zRest = floorZ + p.RestHeight;
            float length = extent.Front + extent.Back;
            int steps = System.Math.Max(1, (int)MathF.Ceiling(length / SampleSpacing));
            for (int i = 0; i <= steps; i++)
            {
                float x = -extent.Back + length * i / steps;
                float lo = x >= extent.RestFrom ? MathF.Min(zRest, zHi) : zLo;   // the forearms + rifle REST on anything lower than his eye and aim over it
                if (Hit(world, at, c, s, x, 0f, lo, zHi)
                    || Hit(world, at, c, s, x, extent.HalfWidth, lo, zHi)
                    || Hit(world, at, c, s, x, -extent.HalfWidth, lo, zHi)) return false;
            }
            var tail = new Vector3(at.X - c * extent.Back, at.Y - s * extent.Back, floorZ + 0.25f);
            float restX = MathF.Min(extent.RestFrom, extent.Front);
            var mid = new Vector3(at.X + c * restX, at.Y + s * restX, floorZ + 0.25f);
            var head = new Vector3(at.X + c * extent.Front, at.Y + s * extent.Front, zRest);
            var midRest = new Vector3(mid.X, mid.Y, zRest);
            return !world.SegmentBlocked(tail, mid) && !world.SegmentBlocked(midRest, head);
        }

        private static bool Hit(TerrainWorld world, Vector3 at, float c, float s, float x, float y, float zLo, float zHi)
            => world.InsideFootprint(at.X + x * c - y * s, at.Y + x * s + y * c, zLo, zHi);

        /// <summary>
        /// PC-4 / PC-5 — how a man at <paramref name="at"/> (feet on <paramref name="floorZ"/>), facing <paramref name="yaw"/>, goes prone: Fits · PUSHED back along
        /// −facing by the smallest shift ≤ <c>MaxShift</c> that clears · TURNED (not <paramref name="aiming"/>) to the first of ±90°, ±60°, ±120° that clears, then
        /// the same with the push back · else BLOCKED. A pushed spot must also have floor, nothing standing on it and no wall between old and new (SetBack's tests).
        /// </summary>
        public static ProneFit Resolve(TerrainWorld world, Vector3 at, float floorZ, float yaw, bool aiming, bool armed, in ProneClearanceParams p)
        {
            var extent = Footprint(armed);
            if (Clear(world, at, floorZ, yaw, in extent, in p)) return new ProneFit(ProneFitKind.Fits, at, yaw, 0f);
            if (TryPush(world, at, floorZ, yaw, in extent, in p, out var pushed, out float shift))
                return new ProneFit(ProneFitKind.Pushed, pushed, yaw, shift);
            if (!aiming)
            {
                for (int i = 0; i < TurnDegrees.Length; i++)
                {
                    float y = yaw + TurnDegrees[i] * (MathF.PI / 180f);
                    if (Clear(world, at, floorZ, y, in extent, in p)) return new ProneFit(ProneFitKind.Turned, at, y, 0f);
                }
                for (int i = 0; i < TurnDegrees.Length; i++)
                {
                    float y = yaw + TurnDegrees[i] * (MathF.PI / 180f);
                    if (TryPush(world, at, floorZ, y, in extent, in p, out var pos, out float sh))
                        return new ProneFit(ProneFitKind.Turned, pos, y, sh);
                }
            }
            return new ProneFit(ProneFitKind.Blocked, at, yaw, 0f);
        }

        /// <summary>The smallest shift back along <paramref name="yaw"/>'s line (steps of <c>Step</c> up to <c>MaxShift</c>) at which the body clears.</summary>
        public static bool TryPush(TerrainWorld world, Vector3 at, float floorZ, float yaw, in BodyExtent extent, in ProneClearanceParams p, out Vector3 position, out float shift)
        {
            position = at; shift = 0f;
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            int n = (int)MathF.Round(p.MaxShift / p.Step);
            for (int k = 1; k <= n; k++)
            {
                float d = k * p.Step;
                var spot = new Vector3(at.X - c * d, at.Y - s * d, at.Z);
                var spot2 = new Vector2(spot.X, spot.Y);
                if (!Clear(world, spot, floorZ, yaw, in extent, in p)) continue;
                if (!TerrainCoverProvider.HasFloor(world, spot2, floorZ) || TerrainCoverProvider.Occupied(world, spot2, floorZ)) continue;
                if (world.SegmentBlocked(new Vector3(spot2, floorZ + 1f), new Vector3(at.X, at.Y, floorZ + 1f))) continue;
                position = spot; shift = d;
                return true;
            }
            return false;
        }
    }
}
