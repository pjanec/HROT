using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.ScenarioEditor.Gizmos;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ CE-4961 (LC-34; docs/UX/floor-3d-visual.svg) (rail c) — the REAL placement tool through the REAL 3-D gizmo layer over a REAL <c>house-3f</c> (ground · 3 m · 6 m · roof 8.5 m): the cursor's 3-D pick on the roof reads <i>Roof (3 of 3)   PgUp / PgDn</i>;
/// PgDn twice reads <i>1st floor above ground (1 of 3)   PgUp / PgDn</i> and the green on-top marker (ring, dashed drop line, floor dot) is drawn at the chosen floor — green pixels appear around the projected floor point, and none while the level is not chosen
/// over open ground. 🔴 Red-proofs (compile): <c>Hover</c> re-reading only at Z == 0 ⇒ the hint stays the 2-D one / absent ⇒ the text asserts red; <c>DrawFloorMarker</c> not called ⇒ no green ⇒ red. 📷 <c>HROT_RAIL_SHOTS</c>/<c>placement-floor-*.png</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class PlacementFloorFrameRail
{
    private static bool Green(Color c) => c.G > 190 && c.R is > 40 and < 120 && c.B is > 90 and < 170;

    private static int GreenNear(Image image, Vector2 p, int radius)
    {
        int n = 0;
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = (int)p.X + dx, y = (int)p.Y + dy;
                if (x >= 0 && y >= 0 && x < image.Width && y < image.Height && Green(Raylib.GetImageColor(image, x, y))) n++;
            }
        return n;
    }

    private static TerrainWorld HouseTown()
    {
        string src = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
        string shared = Fdp.Toolkit.Orchestration.ContentLayout.BuildingAssets(src);
        string folder = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(src), "test-town");
        return TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 },
              "features": [ { "type": "Feature", "properties": { "kind": "building", "template": "house-3f", "label": "H" }, "geometry": { "type": "Point", "coordinates": [100, 100] } } ] }
            """, "range", TerrainAssets.ForFolder(folder, shared));
    }

    private static string HintOf(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer buffer)
    {
        foreach (var p in buffer.GetFrame())
        {
            if (p.Shape != Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Text) continue;
            string? t = p.StringHash != 0 ? buffer.InternMap.TryResolve(p.StringHash) : p.TextContent.ToString();   // a text over 31 characters is interned, a shorter one is inline
            if (t != null && t.Contains("PgUp")) return t;
        }
        return "";
    }

    [SkippableFact]
    public void CE4961_In3D_TheHintNamesTheFloor_AndTheMarkerStandsOnIt()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = HouseTown();
        var world = Map3DTests.WorldWith(terrain);
        var query = WorldQuery.Of(world)!;
        var surfaces = query.SurfacesAt(102f, 104f, out int ground);
        Assert.True(surfaces.Count >= 3 && ground == 0, $"the house stacks levels at (102, 104): {string.Join(",", surfaces)}");
        int above = surfaces.Count - 1;
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        canvas.AddLayer(terrainLayer);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true);
        frame.Step(canvas.Draw);
        Map3DFrameRail.StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 100);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }

        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var layer = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new FdpEventBus()) { CurrentCamera = () => canvas.Camera };
        layer.Renderer3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(layer);

        float roofZ = surfaces[above];
        var onRoof = new Vector3(102f, 104f, roofZ);
        sw.Camera3D.Pose = new CameraPose(new Vector3(102f, 100f, 3.5f), 24f, MathF.PI / 2f, -0.15f);   // from the south, 24 m off, looking north at the house's first floor

        var tool = new EntityPlacementGizmo(_ => { }, Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, autoPopOnPlace: false);
        void Draw()
        {
            buffer.Clear();
            tool.UpdateAndDraw(world, 0.016f, buffer);
            layer.Update(0.016f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
        }

        Draw();   // the tool learns its world on its first frame (as it does when armed)
        // ① the 3-D pick on the ROOF, nothing chosen: the hint names the level the click would land on
        tool.OnDragUpdate(onRoof);
        Draw();
        Assert.Equal($"Roof ({above} of {above})   PgUp / PgDn", HintOf(buffer));

        // ② PgDn: the author chose — the hint names the floor, and the marker stands at that floor's height
        int levels = above;
        for (int i = above; i > 1; i--) tool.OnKeyEvent((MapKeyboardKey)PlacementSession.KeyPageDown, true);
        Draw();
        Assert.Equal($"1st floor above ground (1 of {levels})   PgUp / PgDn", HintOf(buffer));
        Assert.Equal(surfaces[1], tool.Session.LevelZ);
        string path = Path.Combine(shots, "placement-floor-1st.png");
        frame.Screenshot(path);
        var chestPoint = sw.Camera3D.WorldToScreen(new Vector3(102f, 104f, surfaces[1] + 1.3f));   // the ring's centre
        var floorPoint = sw.Camera3D.WorldToScreen(new Vector3(102f, 104f, surfaces[1]));   // ⭐ CE-6551 — the dot at the floor, BEHIND the facade's wall
        var image = Raylib.LoadImage(path);
        try
        {
            Assert.True(GreenNear(image, chestPoint, 34) >= 20, $"the green marker is drawn at the chosen floor ({GreenNear(image, chestPoint, 34)} green pixels near {chestPoint})");
            Assert.True(GreenNear(image, floorPoint, 8) >= 6, $"the floor dot shows through the wall ({GreenNear(image, floorPoint, 8)} green pixels near {floorPoint})");
        }
        finally { Raylib.UnloadImage(image); }

        // ③ off the building: no choice, no hint line of ours
        tool.OnDragUpdate(new Vector3(20f, 20f, query.GroundHeightAt(20f, 20f)));
        Draw();
        Assert.Equal("", HintOf(buffer));
    }
}
