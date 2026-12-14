using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Map.Common;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ <c>CE-11116</c> (R-11025) — the 3-D frame of a COLLAPSED solid building beside a standing one: the BAKED world (a solid's prism swapped for its rubble mound, <see cref="TerrainObstacles.With(TerrainWorld, IReadOnlyList{TerrainPrism}, BuildingDamageTable?, CraterTable?, FelledTrees?, MinefieldSet?, IReadOnlyList{TerrainWalkable}?, CollapsedSolids?)"/>)
/// drawn by the real terrain layer into <c>HROT_RAIL_SHOTS</c> as <c>solid-collapse-*.png</c>. The standing garage keeps its box and pitched cap; the collapsed one is a low heap.
/// ⛔ Skips without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~SolidCollapseFrameRail</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class SolidCollapseFrameRail
{
    private const string Yard = """
        {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,100,100],"groundZ":0},"features":[
         {"type":"Feature","properties":{"kind":"building","label":"Garage A","height":2.6,"material":"brick"},"geometry":{"type":"Polygon","coordinates":[[[40,40],[46,40],[46,43.5],[40,43.5],[40,40]]]}},
         {"type":"Feature","properties":{"kind":"building","label":"Garage A-roof","height":0.9,"baseZ":2.6,"floors":0,"material":"brick"},"geometry":{"type":"Polygon","coordinates":[[[40,40],[46,40],[46,43.5],[40,43.5],[40,40]]]}},
         {"type":"Feature","properties":{"kind":"building","label":"Garage B","height":2.6,"material":"brick"},"geometry":{"type":"Polygon","coordinates":[[[52,40],[58,40],[58,43.5],[52,43.5],[52,40]]]}},
         {"type":"Feature","properties":{"kind":"building","label":"Garage B-roof","height":0.9,"baseZ":2.6,"floors":0,"material":"brick"},"geometry":{"type":"Polygon","coordinates":[[[52,40],[58,40],[58,43.5],[52,43.5],[52,40]]]}}]}
        """;

    [SkippableFact]
    public void ACollapsedGarage_IsALowHeap_BesideAStandingOne_InTheRealFrame()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = System.Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var field = TerrainWorldParser.Parse(Yard, "yard");
        var a = field.Prisms.First(p => p.Label == "Garage A");
        var records = new EntityRepository();
        records.RegisterComponent<SolidDamage>();
        var k = SolidBuildings.KeyOf(a);
        var rec = new SolidDamage(); (rec.CellX, rec.CellY) = SolidBuildings.CellOf(k);
        var item = new SolidCollapse { X = k.X, Y = k.Y, At = 3f, Cause = (byte)BreachCause.Detonation };
        SolidDamages.Add(ref rec, in item, out _);
        records.AddComponent(records.CreateEntity(), rec);
        var baked = TerrainObstacles.With(field, System.Array.Empty<TerrainPrism>(), null, null, null, null, null, CollapsedSolids.Of(records));
        Assert.Contains(baked.Prisms, p => p.Label == "Garage A (rubble)");
        Assert.Contains(baked.Prisms, p => p.Label == "Garage B");
        Assert.DoesNotContain(baked.Prisms, p => p.Label == "Garage A" || p.Label == "Garage A-roof");

        var world = Map3DTests.WorldWith(baked);
        var query = WorldQuery.Of(world)!;
        float G(float x, float y) => query.GroundHeightAt(x, y);
        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        sw.Set(true, animate: false);
        void Shot(string name, float yaw, float pitch, float dist)
        {
            sw.Camera3D.Pose = new CameraPose(new Vector3(49f, 41.7f, 1.2f), dist, yaw, pitch);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, name));
        }
        Shot("solid-collapse-1-front.png", MathF.PI * 0.5f, -0.12f, 22f);
        Shot("solid-collapse-2-front34.png", MathF.PI * 0.5f + 0.7f, -0.3f, 22f);
    }
}
