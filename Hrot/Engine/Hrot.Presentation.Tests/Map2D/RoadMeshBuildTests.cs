using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Hrot.Traffic;
using Hrot.UI.Common.Map3D;
using Hrot.UI.Common.Roads;
using Raylib_cs;
using Sim.Scene;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>A hand-made crossroads (one place for the road rails): four 8 m wide arms 4..100 m long, a Junction square ±4 m between them with its OWN vertices (a few millimetres off the arms'),
/// the arms' centre paint, one signal-free scene. Exact numbers, so a rail can measure pixels against metres.</summary>
public static class CrossroadsScene
{
    public const float Half = 4f, Length = 100f;

    private static void Quad(List<Vector3> v, List<int> i, float x0, float y0, float x1, float y1, float dx = 0f)
    {
        int o = v.Count;
        v.Add(new Vector3(x0 + dx, y0, 0f)); v.Add(new Vector3(x1 + dx, y0, 0f)); v.Add(new Vector3(x1 + dx, y1, 0f)); v.Add(new Vector3(x0 + dx, y1, 0f));
        i.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });   // counter-clockwise from above
    }

    public static TrafficRoadScene Build(float junctionJitter = 0.004f, float rotationDeg = 0f)
    {
        var av = new List<Vector3>(); var ai = new List<int>();
        Quad(av, ai, Half, -Half, Length, Half); Quad(av, ai, -Length, -Half, -Half, Half);   // east, west
        Quad(av, ai, -Half, Half, Half, Length); Quad(av, ai, -Half, -Length, Half, -Half);   // north, south
        var jv = new List<Vector3>(); var ji = new List<int>();
        Quad(jv, ji, -Half, -Half, Half, Half, junctionJitter);
        var mv = new List<Vector3>(); var mi = new List<int>();
        Quad(mv, mi, Half, -0.4f, Length, 0.4f); Quad(mv, mi, -Length, -0.4f, -Half, 0.4f); Quad(mv, mi, -0.4f, Half, 0.4f, Length); Quad(mv, mi, -0.4f, -Length, 0.4f, -Half);
        Vector3[] Turn(List<Vector3> v)
        {
            float c = MathF.Cos(rotationDeg * MathF.PI / 180f), s = MathF.Sin(rotationDeg * MathF.PI / 180f);
            return v.Select(p => new Vector3(p.X * c - p.Y * s, p.X * s + p.Y * c, p.Z)).ToArray();   // a slanted net: its edges are diagonal on the screen
        }
        return new TrafficRoadScene(new[]
        {
            new TrafficRoadMesh(SceneKind.Asphalt, Turn(av), ai.ToArray()),
            new TrafficRoadMesh(SceneKind.Junction, Turn(jv), ji.ToArray()),
            new TrafficRoadMesh(SceneKind.LaneMarking, Turn(mv), mi.ToArray()),
        }, Array.Empty<TrafficSignal>());
    }
}

/// <summary>
/// ⭐ CE-6515 S-2 (docs/DESIGN_Map2D_Relief_Background.md RB-7) — the shared road geometry: ① the 3-D layer's vertex streams are EXACTLY what they were before the split (a reference copy of the
/// old loop, compared on a synthetic scene); ② the casing is the outline of asphalt + junction — twelve outer edges of the crossroads — and the four seams between the arms and the junction
/// square (their vertices a few millimetres apart) are NOT casing; ③ paint and the ambient ground never become casing.
/// 🔴 Red-proof (compile): welding per mesh (a separate weld table for each mesh) ⇒ the seams become casing ⇒ ② goes red.
/// </summary>
public sealed class RoadMeshBuildTests
{
    [Fact]
    public void TheThreeDLayersStreams_AreUnchangedBySplittingTheGeometryOut()
    {
        var roads = CrossroadsScene.Build();
        TrafficLayer3D.BuildVertexData(roads, true, out var positions, out var normals, out var colors);
        // the reference: the loop as TrafficLayer3D had it before CE-6515
        int tris = roads.Meshes.Sum(m => m.TriangleCount);
        var refPos = new Vector3[tris * 3]; var refNormals = new Vector3[tris * 3]; var refColors = new Color[tris * 3];
        int o = 0; var up = Fdp.Toolkit.Vis3D.HrotToRaylib.Position(Vector3.UnitZ);
        foreach (var m in roads.Meshes)
        {
            var (colour, lift) = TrafficLayer3D.Style(m); var lifted = new Vector3(0f, 0f, lift);
            for (int i = 0; i < m.Indices.Length; i++, o++)
            { refPos[o] = Fdp.Toolkit.Vis3D.HrotToRaylib.Position(m.Vertices[m.Indices[i]] + lifted); refNormals[o] = up; refColors[o] = colour; }
        }
        Assert.Equal(refPos, positions); Assert.Equal(refNormals, normals); Assert.Equal(refColors, colors);
        Assert.True(positions.Length > 30);
    }

    [Fact]
    public void TheCasing_IsTheOutlineOfAsphaltAndJunction_TheSeamsAreNotCasing()
    {
        var edges = RoadMeshBuild.BoundaryEdges(CrossroadsScene.Build());
        Assert.Equal(12, edges.Length);   // per arm: two long sides and the far end
        const float h = CrossroadsScene.Half, l = CrossroadsScene.Length;
        foreach (var (a, b) in edges)
        {
            // an outline edge lies on |y| = 4 beyond the junction, |x| = 4 beyond it, or at the arm's end |x| or |y| = 100 — never on the seam (|x| or |y| = 4 INSIDE ±4)
            bool Seam(Vector2 p) => Math.Abs(p.X) <= h + 0.02f && Math.Abs(p.Y) <= h + 0.02f;
            Assert.False(Seam(a) && Seam(b), $"the seam edge {a}–{b} became casing");
            bool onOuter = (Math.Abs(a.Y - b.Y) < 0.02f && (Math.Abs(Math.Abs(a.Y) - h) < 0.02f || Math.Abs(Math.Abs(a.Y) - l) < 0.02f))
                        || (Math.Abs(a.X - b.X) < 0.02f && (Math.Abs(Math.Abs(a.X) - h) < 0.02f || Math.Abs(Math.Abs(a.X) - l) < 0.02f));
            Assert.True(onOuter, $"{a}–{b} is on the outline");
        }
    }

    [Fact]
    public void ThePaintAndTheAmbientGround_AreNeverCasing()
    {
        var withoutPaint = RoadMeshBuild.BoundaryEdges(CrossroadsScene.Build());
        var scene = CrossroadsScene.Build();
        var extra = new TrafficRoadMesh(SceneKind.AmbientGround, new[] { new Vector3(-500, -500, 0), new Vector3(500, -500, 0), new Vector3(500, 500, 0) }, new[] { 0, 1, 2 });
        var with = new TrafficRoadScene(scene.Meshes.Append(extra).ToArray(), Array.Empty<TrafficSignal>());
        Assert.Equal(withoutPaint.Length, RoadMeshBuild.BoundaryEdges(with).Length);
        Assert.True(scene.Meshes.Any(m => m.Kind == SceneKind.LaneMarking), "anti-vacuity: the scene has paint");
    }

    [Fact]
    public void AGapBiggerThanTheWeld_IsNotASeam()
    {
        var edges = RoadMeshBuild.BoundaryEdges(CrossroadsScene.Build(junctionJitter: 0.5f));   // the junction square shifted half a metre: it no longer meets the arms
        Assert.True(edges.Length > 12, $"the shifted junction has its own outline ({edges.Length})");
    }
}
