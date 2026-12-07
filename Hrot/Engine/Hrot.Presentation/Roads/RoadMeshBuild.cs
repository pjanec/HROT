using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.Traffic;
using Raylib_cs;
using Sim.Scene;

namespace Hrot.UI.Common.Roads;

/// <summary>
/// ⭐ CE-6515 S-2 (docs/DESIGN_Map2D_Relief_Background.md RB-7) — the road scene's GEOMETRY, shared: <c>TrafficLayer3D</c> (3-D: lifted, coloured per kind, then flipped to Raylib's axes)
/// and <c>RoadFill2D</c> (2-D: flat XY) build their vertex streams from the same <see cref="TrafficRoadScene.Meshes"/> through this one class, so the two roads cannot drift.
/// Pure: no GL, no allocation beyond its outputs — built on a worker, uploaded on the frame thread.
/// </summary>
public static class RoadMeshBuild
{
    /// <summary>The welding grid (metres) <see cref="BoundaryEdges"/> snaps vertices to: the asphalt and the junction meshes have their own vertices for one seam, a few millimetres apart.</summary>
    public const float DefaultWeld = 0.05f;

    /// <summary>The kinds that make up the carriageway's surface (the casing is their outline).</summary>
    public static bool IsSurface(SceneKind kind) => kind is SceneKind.Asphalt or SceneKind.Junction;

    /// <summary>The kinds painted on it.</summary>
    public static bool IsPaint(SceneKind kind) => kind is SceneKind.LaneMarking or SceneKind.Crosswalk;

    /// <summary>
    /// The un-indexed vertex stream (three vertices a triangle, terrain-local metres, Z up) and one colour per vertex of the kinds <paramref name="include"/> keeps, each mesh lifted by its
    /// style's lift. ⭐ This is <c>TrafficLayer3D.BuildVertexData</c>'s loop, unchanged — the 3-D layer then flips the axes.
    /// </summary>
    public static void Unindexed(TrafficRoadScene roads, Func<SceneKind, bool> include, Func<TrafficRoadMesh, (Color Colour, float Lift)> style,
                                 out Vector3[] positions, out Color[] colors)
    {
        int tris = 0;
        foreach (var m in roads.Meshes)
            if (include(m.Kind)) tris += m.TriangleCount;
        positions = new Vector3[tris * 3];
        colors = new Color[tris * 3];
        int o = 0;
        foreach (var m in roads.Meshes)
        {
            if (!include(m.Kind)) continue;
            var (colour, lift) = style(m);
            var lifted = new Vector3(0f, 0f, lift);
            for (int i = 0; i < m.Indices.Length; i++, o++)
            {
                positions[o] = m.Vertices[m.Indices[i]] + lifted;
                colors[o] = colour;
            }
        }
    }

    /// <summary>
    /// ⭐ The casing's edges: every edge used by EXACTLY ONE triangle of the union of the surface kinds (<see cref="IsSurface"/>: asphalt, sidewalks and junction fills together).
    /// Vertices are welded by position (snapped to <paramref name="weld"/> metres) because the asphalt and the junction meshes do not share vertices — an edge on the seam between them
    /// is used by two triangles, one of each mesh, and is NOT an outline. Returned in XY, terrain-local metres; degenerate edges are dropped.
    /// </summary>
    public static (Vector2 A, Vector2 B)[] BoundaryEdges(TrafficRoadScene roads, float weld = DefaultWeld)
    {
        // ⚠ (int, int) keys, never a packed long: a long's hash is lo ^ hi, which for (x << 32) ^ y collapses a whole town onto a few thousand buckets (measured: 112 s for Štěchovice's 141 000 triangles)
        var ids = new Dictionary<(int, int), int>();
        var points = new List<Vector2>();
        var edgeIndex = new Dictionary<(int, int), int>();
        var a = new List<int>(); var b = new List<int>(); var uses = new List<int>();

        int Weld(Vector3 v)
        {
            var key = ((int)MathF.Round(v.X / weld), (int)MathF.Round(v.Y / weld));
            if (ids.TryGetValue(key, out int id)) return id;
            id = points.Count; points.Add(new Vector2(v.X, v.Y)); ids[key] = id;
            return id;
        }
        void Edge(int p, int q)
        {
            if (p == q) return;
            var key = p < q ? (p, q) : (q, p);
            if (edgeIndex.TryGetValue(key, out int e)) { uses[e]++; return; }
            edgeIndex[key] = a.Count; a.Add(p); b.Add(q); uses.Add(1);
        }

        foreach (var m in roads.Meshes)
        {
            if (!IsSurface(m.Kind)) continue;
            var welded = new int[m.Vertices.Length];
            for (int i = 0; i < welded.Length; i++) welded[i] = Weld(m.Vertices[i]);
            for (int t = 0; t + 2 < m.Indices.Length; t += 3)
            {
                int p = welded[m.Indices[t]], q = welded[m.Indices[t + 1]], r = welded[m.Indices[t + 2]];
                if (p == q || q == r || p == r) continue;   // a sliver collapsed by the weld
                Edge(p, q); Edge(q, r); Edge(r, p);
            }
        }
        int n = 0;
        for (int e = 0; e < uses.Count; e++) if (uses[e] == 1) n++;
        var result = new (Vector2, Vector2)[n];
        n = 0;
        for (int e = 0; e < uses.Count; e++) if (uses[e] == 1) result[n++] = (points[a[e]], points[b[e]]);
        return result;
    }
}
