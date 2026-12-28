using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.World
{
    /// <summary>What a trace is asked for — the same line, judged by a different rule (<c>docs/DESIGN_World_Query_Seam.md</c> WQ-A).</summary>
    public enum TracePurpose : byte
    {
        /// <summary>Can one see along the line: each crossing's <see cref="TraceCrossing.Loss"/> is a transmittance factor 0..1.</summary>
        Sight = 0,
        /// <summary>What a round or a fragment meets: each crossing's <see cref="TraceCrossing.Loss"/> is a resistance in mm RHA.</summary>
        Fire = 1,
        /// <summary>How much a sound loses: each crossing's <see cref="TraceCrossing.Loss"/> is an attenuation in dB (slice Q3).</summary>
        Sound = 2,
        /// <summary>⭐ <c>CE-4598</c> (B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7 V-1, V-5, D-4) — can a vehicle's HULL pass along the line (the
        /// hull guard, R-3025): <see cref="TraceCrossing.ClosedBarrier"/> marks EVERY wall panel — a building's and a free wall's (a garden wall,
        /// a fence, a hedge) — a door and a slab; a panel within <see cref="HullTrace.HullBandM"/> below the line is met even when the line runs over its top
        /// (a low wall is met, never climbed); a breach in a BUILDING's panel never opens for a hull (it never enters a building), a breach in a
        /// free wall does. <see cref="TraceCrossing.Loss"/> is the fire resistance (mm RHA), as for <see cref="Fire"/>.</summary>
        Hull = 3,
    }

    /// <summary>⭐ <c>CE-4598</c> (B-1) — the hull purpose's constants.</summary>
    public static class HullTrace
    {
        /// <summary>The height (m) below a hull trace's line that a wall panel still meets the hull: the hull's body from its wheels to the
        /// probe (<c>CarKinematicsSystem.HullProbeM</c>, the line's height above the ground). A panel whose top is within this below the line
        /// is crossed (D-4 — a 0.4 m garden wall is met, not passed over).</summary>
        public const float HullBandM = 0.5f;

        /// <summary>⭐ <c>R-4280</c> (R-5000 changed, user `2026-11-16`: <i>"vehicles should be able to cross the 10cm curb"</i>) — a wall panel LOWER
        /// than this (its own height, top − base) is a kerb or an edging: a hull rolls over it — never met, never a surface. A 0.4 m garden wall is
        /// still met (D-4). A constant beside <see cref="HullBandM"/> because the hull trace (the terrain world) sits below the breach table (R-5056).</summary>
        public const float MinPanelHeightM = 0.25f;
    }

    /// <summary>
    /// One thing a trace passes through, ordered by <see cref="T"/> along the line (0 = start, 1 = end).
    /// <para>🔒 R-252 — engine-neutral: <see cref="ClosedBarrier"/> is a meaning (part of an enclosure — a floor, a door, a building's
    /// wall), not a geometry type. <see cref="Kind"/>, <see cref="Label"/>, <see cref="Material"/>, <see cref="Building"/> and
    /// <see cref="Storey"/> are DESCRIPTIVE only (logs, debug reports): an implementation fills what it knows, and no caller may
    /// branch on their values.</para>
    /// </summary>
    public readonly record struct TraceCrossing(
        float T,
        float PathMetres,
        float Loss,
        float TopZ,
        bool ClosedBarrier,
        string Kind,
        string? Label,
        string? Material,
        string? Building,
        int Storey)
    {
        /// <summary>⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10 IM-4) — the outward normal of the face the line ENTERS; zero =
        /// unknown (an implementation that cannot tell). Geometry, not description: an impact mark lies on this face.</summary>
        public Vector3 EntryNormal { get; init; }

        /// <summary>⭐ <c>CE-1128</c> — the outward normal of the face the line LEAVES through; zero = unknown, or it does not leave.</summary>
        public Vector3 ExitNormal { get; init; }
        /// <summary>⭐ <c>CE-3754</c> — the moving building crossed (default: the world): its pane's <see cref="Piece"/> is in that building's own world.</summary>
        public Fdp.Core.Entity Frame { get; init; }
        /// <summary>⭐ <c>CE-3249</c> (WS-6) — a MEANING, like <see cref="ClosedBarrier"/>: an obscurant that will clear (smoke, gas), not a
        /// thing that stands. False = unknown or solid. 📄 <c>docs/DESIGN_World_Survey_Sensor.md</c> §5.</summary>
        public bool Obscurant { get; init; }
        /// <summary>⭐ <c>CE-4369</c> (S4, R-4190 T-6) — the fraction of rounds this crossing stops REGARDLESS of their penetration (a wood's
        /// trunks: <see cref="Loss"/> is 0, most rounds pass); 0 = none. A round's damage is scaled by <c>1 − Stop</c> (the expected value).</summary>
        public float Stop { get; init; }
        /// <summary>⭐ <c>CE-4600</c> (B-3; 📄 docs/DESIGN_Vehicle_Breaching.md §3.1 <c>BarrierHit</c>) — an OPAQUE id of the piece crossed, the implementation's own
        /// (the stand-in: its prism / door-leaf index); −1 = unknown. Only the implementation that made it may interpret it (the contact rule hands it back to the
        /// terrain); ⛔ no caller branches on its value.</summary>
        public int Piece { get; init; } = -1;

        /// <summary>⭐ <c>CE-3750</c> (Vehicles_With_Decks §3a) — a MEANING: this crossing is part of an entity's BODY (a vehicle's hull walls, its ramp) ⇒ a round crossing it
        /// is a hit on that entity, once. Null = none or unknown.</summary>
        public Fdp.Core.Entity Body { get; init; }
    }

    /// <summary>
    /// ⭐ THE WORLD-QUERY SEAM (<c>docs/DESIGN_World_Query_Seam.md</c>, <c>R-250</c>) — the questions the brain, the simulation stand-in
    /// and the editor ask about the 3-D world. The stand-in answers them from its own terrain (<c>TerrainWorldQuery</c>); a mature
    /// engine answers them from its scene. Obtain one per view with <see cref="WorldQuery.Of"/> — it is bound to that view's dynamic
    /// state (which doors are open), so no caller passes engine state in.
    /// <para>🔒 R-248 / R-252 — no answer may assume the stand-in's simplifications: the ground is not flat, surfaces stack (bridges,
    /// floors, overhangs), and materials are the implementation's business.</para>
    /// </summary>
    public interface IWorldQuery
    {
        /// <summary>The height of the ground (level 0) at (x, y).</summary>
        float GroundHeightAt(float x, float y);

        /// <summary>⭐ <c>CE-3593</c> (underground stage A) — is <paramref name="p"/> inside a BURIED volume (a room under the ground, where the earth does not count)? A world with none answers false.</summary>
        bool InVolume(System.Numerics.Vector3 p) => false;

        /// <summary>⭐ <c>CE-3593</c> — does the world hold any buried volume? (the readers' cheap gate: a world with none keeps every old answer, bit for bit.)</summary>
        bool HasBuried => false;

        /// <summary>⭐ <c>CE-3593</c> — THE ONE earth test: <paramref name="p"/> is under the ground and outside every buried volume.</summary>
        bool InEarth(System.Numerics.Vector3 p) => p.Z < GroundHeightAt(p.X, p.Y) - 0.05f && !InVolume(p);

        /// <summary>
        /// ⭐⭐ <c>CE-3744</c> (behaviors' NOTE_Behaviors_To_Backend_Grazing_Rocket_Under_The_Ground) — where the segment <paramref name="from"/>→<paramref name="to"/> first ENTERS earth
        /// (<paramref name="t"/>, 0…1 along it) — ANYWHERE on it, not only at its end: a round grazing into a rise, or clipping a crest, stops there. A start already in earth
        /// enters nothing. ONE rule over <see cref="InEarth"/> (flat ground, a height grid, craters, buried volumes alike): the segment is sampled every <see cref="GroundEntryStepM"/>,
        /// then the first sample in earth is bisected (12 steps). ⚠ A crest thinner than a step between two samples is missed. Allocation-free.
        /// </summary>
        bool GroundEntry(System.Numerics.Vector3 from, System.Numerics.Vector3 to, out float t)
        {
            t = 1f;
            if (InEarth(from)) return false;
            int n = Math.Max(1, (int)MathF.Ceiling(System.Numerics.Vector3.Distance(from, to) / GroundEntryStepM));
            float prev = 0f;
            int pieceEnd = 0; bool above = false;   // ⭐ CE-3425 — the current piece's last sample, and whether it is known above the ground
            for (int i = 1; i <= n; i++)
            {
                float s = (float)i / n;
                // ⭐ CE-3425 — a PIECE of GroundEntryPiece samples whose lowest point is above GroundCeiling of its shadow holds no sample in earth: skipped whole (the answer is the plain march's).
                //   📐 1 000 men fighting: the 1 m march was 86 % of BallisticsSystem (131 ms a SimHost frame), a round's segment being ~50 m a tick
                if (i > pieceEnd)
                {
                    pieceEnd = Math.Min(n, i + GroundEntryPiece - 1);
                    var pa = System.Numerics.Vector3.Lerp(from, to, (float)(i - 1) / n); var pb = System.Numerics.Vector3.Lerp(from, to, (float)pieceEnd / n);
                    above = MathF.Min(pa.Z, pb.Z) > GroundCeiling(pa, pb);
                }
                if (above) { prev = s; continue; }
                if (!InEarth(System.Numerics.Vector3.Lerp(from, to, s))) { prev = s; continue; }
                float lo = prev, hi = s;
                // the boundary is the SURFACE (under the ground, outside a volume — no tolerance): the round stops ON the ground, not 5 cm into it (CE-1128's mark faces up there)
                for (int k = 0; k < 12; k++)
                {
                    float mid = (lo + hi) * 0.5f;
                    var m = System.Numerics.Vector3.Lerp(from, to, mid);
                    if (m.Z < GroundHeightAt(m.X, m.Y) && !InVolume(m)) hi = mid; else lo = mid;
                }
                t = lo;
                return true;
            }
            return false;
        }

        /// <summary>⭐ CE-3744 — how finely (m) <see cref="GroundEntry"/> samples a segment.</summary>
        const float GroundEntryStepM = 1f;

        /// <summary>⭐ CE-3425 — how many samples of <see cref="GroundEntry"/> share one <see cref="GroundCeiling"/> test (16 m: one height block at 1 m posts).</summary>
        const int GroundEntryPiece = 16;

        /// <summary>
        /// ⭐ CE-3425 — an UPPER BOUND of the ground height over the ground shadow of <paramref name="from"/>→<paramref name="to"/>: a point above it is never <see cref="InEarth"/>. The default is +∞
        /// (no bound: <see cref="GroundEntry"/> samples every step); a world that knows its relief answers lower (<c>TerrainWorld.GroundCeiling</c>: the height grid's block maxima).
        /// </summary>
        float GroundCeiling(System.Numerics.Vector3 from, System.Numerics.Vector3 to) => float.PositiveInfinity;

        /// <summary>The surface something at (x, y) stands on when it is near <paramref name="zHint"/>: the ground, a roof, a floor.</summary>
        float SurfaceZ(float x, float y, float zHint);

        /// <summary>⭐ <c>CE-4598</c> (B-1, 📄 docs/DESIGN_Vehicle_Breaching.md §7 D-4) — the surface a vehicle's HULL rests on at (x, y): as
        /// <see cref="SurfaceZ"/>, except that a wall panel's top is never one (a low garden wall is met, never climbed onto). A world with no
        /// panels answers <see cref="SurfaceZ"/>.</summary>
        float HullSurfaceZ(float x, float y, float zHint) => SurfaceZ(x, y, zHint);

        /// <summary>⭐ <c>CE-4692</c> BL-12 — the surface a point of a vehicle's HULL (a corner, the nose) rests on: <see cref="HullSurfaceZ"/>, except that a point inside a standing laid
        /// bridge's deck (slab or ramp) is ON it whatever the hint — a vehicle is never under a deck. A world with no decks answers <see cref="HullSurfaceZ"/>.</summary>
        float HullPointZ(float x, float y, float zHint) => HullSurfaceZ(x, y, zHint);

        /// <summary>⭐ <c>CE-4692</c> BL-12 — true when something at (x, y) near <paramref name="z"/> stands on a laid bridge's DECK (a standing one): its edge is a kerb for a hull
        /// (<c>HullClearance</c> refuses the drop off it). <paramref name="z"/> NaN ⇒ at any height (inside a deck's plan footprint). A world with no decks answers false. Allocation-free.</summary>
        bool OnDeck(float x, float y, float z) => false;

        /// <summary>⭐ <c>CE-4649</c> part D (AN-21a/c) — the trees per hectare at (x, y) (<c>TerrainWoods</c>, 25 m cells); 0 outside every wood and for a world with none. Allocation-free.</summary>
        float WoodDensityAt(float x, float y) => 0f;

        /// <summary>The walkable surfaces stacked at (x, y), lowest first; <paramref name="groundIndex"/> is the ground's entry.</summary>
        IReadOnlyList<float> SurfacesAt(float x, float y, out int groundIndex);

        /// <summary>The height of level <paramref name="level"/> at (x, y): 0 = the ground, n = the n-th surface above it (clamped).</summary>
        float ResolveLevel(float x, float y, int level);

        /// <summary>Whether something can stand at (x, y) near <paramref name="zHint"/> — false inside a solid object; <paramref name="z"/> is where.</summary>
        bool TryStandAt(float x, float y, float zHint, out float z);

        /// <summary>
        /// ⭐ <c>CE-13021</c> (NR-3; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3) — would a flying munition on the segment <paramref name="p0"/> → <paramref name="p1"/> be CAUGHT by something that catches flyers
        /// (an anti-drone net)? <paramref name="t"/> is how far along the segment (0..1) the first catcher is. Asked ONLY by a flyer's impact arm; default: nothing catches. ⛔ Not a sight question: a net is not opaque.
        /// </summary>
        bool FlyerCaught(System.Numerics.Vector3 p0, System.Numerics.Vector3 p1, out float t) { t = 0f; return false; }

        /// <summary>The fast line-of-sight question: true when the line is blocked for seeing.</summary>
        bool SightBlocked(Vector3 from, Vector3 to);

        /// <summary>Everything the line passes through for <paramref name="purpose"/>, ordered along it. <paramref name="into"/> is cleared first.</summary>
        void Trace(Vector3 from, Vector3 to, TracePurpose purpose, List<TraceCrossing> into);
    }
}
