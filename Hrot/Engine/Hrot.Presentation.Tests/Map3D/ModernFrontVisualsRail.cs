using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-13060</c> (docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-5; NOTE_Coordinator_To_UI_Modern_Front_Map_Visuals) — the 3-D map draws the EARTHWORK parts in their own materials: <c>boards</c> wood, <c>branches</c> dark green-brown,
/// <c>log-earth</c> earth — no longer the default concrete grey — and the <c>anti-drone-net</c> TRANSLUCENT (it was an opaque box over the road): out of the opaque mesh, drawn by <see cref="NetLayer3D"/>. The pure half reads the material table; the frame half draws the
/// parts from above, with and without the net, and measures the colours and the net's alpha off the real frame. ⛔ The frame test SKIPS without a display (<c>xvfb-run -a</c>).
/// 🔴 Red-proof: <see cref="NetLayer3D.NetColour"/> made opaque ⇒ the alpha rail fails.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class ModernFrontVisualsRail
{
    private static bool Grey(Color c) => Math.Abs(c.R - c.G) < 10 && Math.Abs(c.G - c.B) < 10;

    [Fact]
    public void TheEarthworkMaterials_HaveTheirOwnColoursAndPatterns_NotTheDefaultConcrete()
    {
        var concrete = TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, "concrete");
        foreach (var m in new[] { "boards", "branches", "log-earth" })
        {
            Assert.NotEqual(concrete, TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, m));
            Assert.False(Grey(TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, m)), m + " is a coloured material, not a grey");
        }
        var wood = TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, "boards");
        Assert.True(wood.R > wood.G && wood.G > wood.B && wood.R > 130, $"boards are wood: {wood}");
        var branches = TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, "branches");
        Assert.True(branches.G >= branches.B && branches.R >= branches.B && branches.R + branches.G + branches.B < 330, $"branches are a dark green-brown: {branches}");
        Assert.Equal(244, TerrainLayer3D.MaterialCode(TerrainSurfaceKind.Wall, "boards"));      // the wood grain
        Assert.Equal(243, TerrainLayer3D.MaterialCode(TerrainSurfaceKind.Wall, "log-earth"));   // the mottled earth
        Assert.Equal(242, TerrainLayer3D.MaterialCode(TerrainSurfaceKind.Wall, "branches"));    // the leaf pattern
    }

    /// <summary>⭐ CE-6574 — the cut side of a trench or dugout (steep dug ground) is earth brown, the board floor wood; an ordinary wall with no material is unchanged.
    /// 🔴 Red-proof: drop the Wall + soil rule in <c>TerrainLayer3D.ColourOf</c> ⇒ the cut face is the wall white.</summary>
    [Fact]
    public void CE6574_ACutFaceOfDugGround_IsEarthBrown_AndAPlainWallStaysAsItWas()
    {
        foreach (var soil in new[] { "soil-1", "soil-2", "soil-3", "soil-4" })
        {
            var cut = TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, soil);
            Assert.True(cut.R > cut.G && cut.G > cut.B && cut.R < 150, $"a cut face is earth brown: {cut}");
            Assert.Equal(243, TerrainLayer3D.MaterialCode(TerrainSurfaceKind.Wall, soil));
        }
        Assert.Equal(TerrainLayer3D.WallColor, TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, null));
        foreach (var kind in new[] { TerrainSurfaceKind.Ground, TerrainSurfaceKind.Roof, TerrainSurfaceKind.Wall })
        {
            var floor = TerrainLayer3D.ColourOf(kind, "boards");
            Assert.True(floor.R > floor.G && floor.G > floor.B, $"the board floor is wood as a {kind}: {floor}");
        }
    }

    [Fact]
    public void TheNet_IsLeftOutOfTheOpaqueMesh_EverythingElseStays()
    {
        var verts = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1), new Vector3(0, 1, 1) };
        int[] idx = { 0, 1, 2, 3, 4, 5 };
        var kinds = new[] { TerrainSurfaceKind.Wall, TerrainSurfaceKind.Wall };
        TerrainLayer3D.BuildVertexData(verts, idx, kinds, new string?[] { FeatureExpander.NetMaterial, "boards" }, out var pos, out _, out var colours);
        Assert.Equal(3, pos.Length);                       // one triangle: the boards'
        Assert.Equal(244, colours[0].A);                   // …and it is the boards
        TerrainLayer3D.BuildVertexData(verts, idx, kinds, new string?[] { FeatureExpander.NetMaterial + "-scorched", "boards" }, out pos, out _, out _);
        Assert.Equal(3, pos.Length);                       // a burnt net is a net too
        TerrainLayer3D.BuildVertexData(verts, idx, kinds, null, out pos, out _, out _);
        Assert.Equal(6, pos.Length);                       // no materials: nothing is left out
    }

    [Fact]
    public void ADugoutsBranchRoof_IsDrawn_ButStaysOutOfTheNavmeshSoup_ASmokeCloudIsNeither()
    {
        var mats = Map3DTests.TestTown().Materials;
        TerrainPrism P(string m) => TerrainObstacles.PrismOf(Vector3.Zero, 0f, new ObstacleShape { Length = 2f, Width = 2f, Height = 0.05f }, mats.Get(m, "CE-13060 rail"));
        var roof = P("branches");
        Assert.True(TerrainWorldMesh.IsVolumeEffect(roof), "it is a volume effect for the soup (the boards under it stay walkable) …");
        Assert.False(TerrainWorldMesh.IsSolid(roof));
        Assert.True(TerrainWorldMesh.IsDrawn(roof), "… and it is drawn: a roofed foxhole is not drawn open");
        Assert.True(TerrainWorldMesh.IsDrawn(P("log-earth")));
    }

    [SkippableFact]
    public void TheRealFrame_DrawsBoardsWoodBranchesGreenBrownEarthEarth_AndTheNetSeeThrough()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var baseTerrain = Map3DTests.TestTown();
        var probe = Map3DTests.WorldWith(baseTerrain);
        var spot = BulldozerModelRail.OpenGround(baseTerrain, WorldQuery.Of(probe)!);
        var mats = baseTerrain.Materials;
        TerrainPrism Box(string material, float dx, float dy, float lx, float ly, float height, float lift = 0f)
        {
            float x = spot.X + dx, y = spot.Y + dy;
            float z = WorldQuery.Of(probe)!.GroundHeightAt(x, y) + lift;
            return TerrainObstacles.PrismOf(new Vector3(x, y, z), 0f, new ObstacleShape { Length = lx, Width = ly, Height = height }, mats.Get(material, "CE-13060 rail"));
        }
        var parts = new List<TerrainPrism>
        {
            Box("branches", -4.5f, -4f, 5f, 3f, 0.4f), Box("log-earth", 4.5f, -4f, 5f, 3f, 0.4f),   // (boards is a SLAB material, not a prism's: its colour is the pure rail's)
        };
        var net = Box("anti-drone-net", 0f, 6f, 16f, 6f, 0.1f, lift: 4.4f);   // a canopy over bare ground
        var ground = Box("concrete", 0f, 6f, 1f, 1f, 0.02f);                   // a marker on the ground under it, to be seen through the net

        Vector2 branchesAt = default, earthAt = default;
        byte[] Render(bool withNet, string png)
        {
            var terrain = TerrainObstacles.With(baseTerrain, withNet ? parts.Concat(new[] { net }).ToList() : parts);
            var world = Map3DTests.WorldWith(terrain);
            var query = WorldQuery.Of(world)!;
            using var frame = UiFrameHarness.Begin(1280, 720);
            LitShader.Reset();
            var canvas = new MapCanvas(input: null);
            var two = new MapCamera();
            canvas.Camera = two;
            var sw = new MapViewSwitch(canvas, two);
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
            var nets = new NetLayer3D(() => world, () => sw.Camera3D.Eye);
            canvas.AddLayer(nets);
            sw.Set(true, animate: false);
            float g = query.GroundHeightAt(spot.X, spot.Y);
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y + 1f, g), 30f, MathF.PI * 0.5f, -1.2f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, png));
            Assert.Equal(withNet ? 1 : 0, nets.PrismsDrawn);
            float top = g + 0.4f;
            branchesAt = sw.Camera3D.WorldToScreen(new Vector3(spot.X - 4.5f, spot.Y - 4f, top));
            earthAt = sw.Camera3D.WorldToScreen(new Vector3(spot.X + 4.5f, spot.Y - 4f, top));
            var image = Raylib.LoadImageFromScreen();
            var pixels = new byte[3 * 1280 * 720];
            for (int y = 0; y < 720; y++)
                for (int x = 0; x < 1280; x++) { var c = Raylib.GetImageColor(image, x, y); int o = 3 * (y * 1280 + x); pixels[o] = c.R; pixels[o + 1] = c.G; pixels[o + 2] = c.B; }
            Raylib.UnloadImage(image);
            return pixels;
        }
        var without = Render(false, "earthworks-1-no-net.png");
        var with = Render(true, "earthworks-2-net.png");

        // find the net's centre on screen: the pixels that differ most between the two frames, averaged
        long sx = 0, sy = 0, n = 0;
        for (int y = 0; y < 720; y++)
            for (int x = 0; x < 1280; x++)
            {
                int o = 3 * (y * 1280 + x);
                if (Math.Abs(with[o] - without[o]) + Math.Abs(with[o + 1] - without[o + 1]) + Math.Abs(with[o + 2] - without[o + 2]) > 12) { sx += x; sy += y; n++; }
            }
        Assert.True(n > 2000, $"the net is drawn: {n} pixels differ");
        int cx = (int)(sx / n), cy = (int)(sy / n);
        int c0 = 3 * (cy * 1280 + cx);
        var p0 = new Vector3(without[c0], without[c0 + 1], without[c0 + 2]);
        var p1 = new Vector3(with[c0], with[c0 + 1], with[c0 + 2]);
        var tint = new Vector3(NetLayer3D.NetColour.R, NetLayer3D.NetColour.G, NetLayer3D.NetColour.B);
        // the net's pixel is the ground's pulled toward the net's tint by about its alpha (72/255 = 0.28) — never the opaque tint, never untouched
        float t = Vector3.Dot(p1 - p0, tint - p0) / Vector3.Dot(tint - p0, tint - p0);
        Assert.InRange(t, 0.12f, 0.55f);
        Assert.True(Vector3.Distance(p1, p0) > 6f, "the net changes what is under it");

        // the parts' colours off the frame (their tops, seen from above, in the frame without the net): dark green-brown branches, earth-brown log-earth — neither the concrete grey
        Vector3 Px(Vector2 at) { int o = 3 * ((int)at.Y * 1280 + (int)at.X); return new Vector3(without[o], without[o + 1], without[o + 2]); }
        var b = Px(branchesAt); var e = Px(earthAt);
        var grass = Px(new Vector2(100f, 600f));   // the plain ground away from the parts
        Assert.True(b.Y >= b.Z && b.X >= b.Z + 12f && b.X + b.Y + b.Z < 300f && Vector3.Distance(b, grass) > 30f, $"branches: dark green-brown, not the grass {grass} — {b}");
        Assert.True(e.X > e.Z + 20f && e.X >= e.Y, $"log-earth: earth brown — {e}");

    }
}
