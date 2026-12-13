using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Services;
using Hrot.ScenarioEditor.Map;
using Hrot.Traffic;
using Hrot.UI.Common.Map2D;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐⭐ <c>CE-1227</c> (docs/DESIGN_Terrain_World.md §10, R-1013) — the 2-D terrain is a retained layer and takes no slot in the map's
/// gizmo buffer. 🔒 User, 2026-10-20: <i>"When i load scenario uc convoy hit, on that terrain in 2d the entity symbols are not shown and
/// neither the selecgion maraquee … What limits number of gizmos? The terrain has msny houses."</i>
/// </summary>
public sealed class TerrainLayer2DTests
{
    internal static EntityRepository DemoCity()
    {
        var root = Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!);
        var world = new EntityRepository();
        var residency = new TerrainResidency(new TerrainCatalog(new[] { root }), new CarKinem.Road.RoadNetworkHolder());
        residency.AttachContent(new SumoNetTerrainLoader());
        residency.Commit(world, residency.Prepare("demo-city"));
        return world;
    }

    /// <summary>
    /// 🔴 The defect, through the PRODUCTION composition: one frame of every map projector over demo-city, into the editor's default
    /// buffer. ⭐ Nothing is dropped and no terrain primitive is in the frame. 📐 Before: the terrain projector alone emitted 73 188
    /// primitives into 16 384 slots. Red-proof: put <c>[GizmoProjector]</c> and <c>IGlobalStatelessGizmo</c> back on
    /// <see cref="Hrot.ScenarioEditor.Gizmos.TerrainPlan2D"/> ⇒ the frame overflows.
    /// </summary>
    [Fact]
    public void CE1227_DemoCity_TheMapFrame_DropsNothing_AndHoldsNoTerrain()
    {
        using var world = DemoCity();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<NetworkIdentity>();
        var plan = TerrainLayer2D.PlanOf(world.GetSingletonManaged<TerrainWorld>());
        Assert.True(plan.FillTriangles + plan.Strokes.Length > MapInteractionContext.DefaultBufferCapacity,
            $"anti-vacuity: demo-city's plan ({plan.FillTriangles} + {plan.Strokes.Length}) must exceed the buffer it used to fill");

        var mi = MapInteractionPack.Build(new MapInteractionContext { World = world, StartEnabled = true });
        mi.StatelessSystem.Execute(world, 0.016f);
        var frame = mi.Buffer.GetFrame().ToArray();

        Assert.True(mi.Buffer.DroppedCount == 0, $"dropped {mi.Buffer.DroppedCount}, frame {frame.Length}: "
            + string.Join(", ", frame.GroupBy(p => (p.DebugLayer, p.Shape)).OrderByDescending(g => g.Count()).Take(8).Select(g => $"L{g.Key.DebugLayer}/{g.Key.Shape}={g.Count()}")));
        Assert.DoesNotContain(frame, p => p.Shape == DebugPrimitiveShape.FilledTriangle);
        Assert.DoesNotContain(frame, p => p.DebugLayer == DebugTraceLayers.Terrain2D);
    }

    /// <summary>⭐ The look moved, not changed: the plan holds the fills, the outlines and the labels, all on the Terrain (2-D) layer.</summary>
    [Fact]
    public void CE1227_ThePlan_HoldsFillsOutlinesAndLabels_OnTheTerrainLayer()
    {
        using var world = DemoCity();
        var plan = TerrainLayer2D.PlanOf(world.GetSingletonManaged<TerrainWorld>());

        Assert.True(plan.FillTriangles > 1000, $"fills {plan.FillTriangles}");
        Assert.Equal(plan.FillTriangles * 3, plan.FillVertices.Length);
        Assert.Contains(plan.Strokes, p => p.Shape == DebugPrimitiveShape.Line);
        Assert.Contains(plan.Strokes, p => p.Shape == DebugPrimitiveShape.Text);
        Assert.All(plan.Strokes, p => Assert.Equal(DebugTraceLayers.Terrain2D, p.DebugLayer));
        Assert.DoesNotContain(plan.Strokes, p => p.Shape == DebugPrimitiveShape.FilledTriangle);
    }

    /// <summary>
    /// ⭐ O-4 (CE-4415) — the plan's building text is the DISPLAY name, never the stable key: an overlay house (label <c>&lt;key&gt;/&lt;i&gt;</c> — short here: a 32-byte text field would cut a guid-long one, <c>"name": ""</c>) draws NO text, a base house still
    /// draws "&lt;name&gt; &lt;n&gt;F" (a building with no <c>name</c> falls back to its label). 🔴 Red-proof: print <c>Label</c> again in <c>TerrainPlan2D</c> ⇒ the '/' text appears.
    /// </summary>
    [Fact]
    public void O4_AnOverlayHouse_DrawsNoText_ABaseHouseStillDrawsItsNameAndStoreys()
    {
        const string Hut = """{"footprint":[[0,0],[10,0],[10,8],[0,8]],"storeys":[{"height":3,"walls":[{"from":[0,0],"to":[10,0]},{"from":[10,0],"to":[10,8]},{"from":[10,8],"to":[0,8]},{"from":[0,8],"to":[0,0]}]}]}""";
        var w = TerrainWorldParser.Parse("""
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,100],"groundZ":0},"features":[
              {"type":"Feature","properties":{"kind":"building","label":"Block D","building":HUT},"geometry":{"type":"Point","coordinates":[20,20]}},
              {"type":"Feature","properties":{"kind":"building","label":"k1/3","name":"","building":HUT},"geometry":{"type":"Point","coordinates":[100,20]}}]}
            """.Replace("HUT", Hut), "t");
        Assert.Equal("Block D", w.Buildings[0].Name);   // no "name": the label
        Assert.Equal("", w.Buildings[1].Name);
        Assert.Equal("k1/3", w.Buildings[1].Label);   // the identity is untouched
        var texts = TerrainLayer2D.PlanOf(w).Strokes.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToList();
        Assert.Contains("Block D 1F", texts);
        Assert.DoesNotContain(texts, t => t.Contains('/'));
        Assert.Single(texts.Where(t => t.EndsWith("F")));   // the overlay house prints nothing at all — not even its storeys
    }

    /// <summary>⭐ Culling: what the view shows, in emission order; an outline shorter than a pixel and labels below
    /// <see cref="TerrainLayer2D.LabelMinZoom"/> are left out.</summary>
    [Fact]
    public void CE1227_Cull_KeepsWhatTheViewShows()
    {
        var ink = new Rgba32(30, 30, 30);
        var strokes = new[]
        {
            DebugPrimitive.MakeLine(new Vector3(10, 10, 0), new Vector3(20, 10, 0), ink, layer: DebugTraceLayers.Terrain2D),     // in view
            DebugPrimitive.MakeLine(new Vector3(900, 10, 0), new Vector3(910, 10, 0), ink, layer: DebugTraceLayers.Terrain2D),   // far east
            DebugPrimitive.MakeLine(new Vector3(30, 30, 0), new Vector3(30.1f, 30, 0), ink, layer: DebugTraceLayers.Terrain2D), // 0.1 m
            DebugPrimitive.MakeText(40, 40, new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32("6m 2F"), ink, layer: DebugTraceLayers.Terrain2D),               // a label
        };
        var plan = new TerrainLayer2D.Plan(Array.Empty<Vector2>(), Array.Empty<Rgba32>(), strokes);
        var into = new DebugPrimitive[strokes.Length];
        var view = (new Vector2(0, 0), new Vector2(100, 100));

        // zoom 4: 0.1 m is 0.4 px (left out), the label shows
        int close = TerrainLayer2D.Cull(plan, view, 4f, into);
        Assert.Equal(2, close);
        Assert.Equal(DebugPrimitiveShape.Line, into[0].Shape);
        Assert.Equal(10f, into[0].LineStart.X);
        Assert.Equal(DebugPrimitiveShape.Text, into[1].Shape);

        // zoom 1: below LabelMinZoom — only the in-view outline
        int far = TerrainLayer2D.Cull(plan, view, 1f, into);
        Assert.Equal(1, far);
        Assert.Equal(DebugPrimitiveShape.Line, into[0].Shape);

        // zoom 40: the 0.1 m piece is 4 px now — drawn
        Assert.Equal(3, TerrainLayer2D.Cull(plan, view, 40f, into));
    }

    /// <summary>
    /// ⭐ CE-4874 — the plan of a LARGE terrain is emitted at most twice (the second time at exactly the size the first counted) and filled into its final arrays: what it
    /// allocates stays within a few times the plan it returns. 📐 Measured on Štěchovice before: the first 2-D frame took 2.6 s and allocated 1.21 GB (a doubling buffer
    /// re-emitting the whole plan, List growth, ToArray copies). 🔴 Red-proof: the doubling loop ⇒ the ratio well above the bound ⇒ red.
    /// </summary>
    [Fact]
    public void CE4874_ALargeTerrainsPlan_AllocatesAFewTimesItsSize_NotADoublingCascade()
    {
        var folder = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "city-battle");
        var terrain = TerrainWorldParser.Parse(File.ReadAllText(Directory.GetFiles(folder, "*.world.geojson").Single()), "city-battle", TerrainAssets.ForFolder(folder));
        TerrainLayer2D.PlanOf(terrain);   // warm (types, statics)
        long before = GC.GetAllocatedBytesForCurrentThread();
        var plan = TerrainLayer2D.PlanOf(terrain);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        long primitive = System.Runtime.CompilerServices.Unsafe.SizeOf<DebugPrimitive>();
        long planBytes = plan.FillVertices.Length * 8L + plan.FillColors.Length * 4L + plan.Strokes.Length * primitive + (plan.FillColors.Length + plan.Strokes.Length) * 4L;
        long emitted = (plan.FillColors.Length + plan.Strokes.Length) * primitive;   // the emission buffer it had to hold
        double ratio = (double)allocated / (planBytes + emitted);
        Console.WriteLine($"CE-4874 city-battle: {plan.FillColors.Length} fills + {plan.Strokes.Length} strokes, plan {planBytes / 1024} KB, allocated {allocated / 1024} KB (×{ratio:0.00} of plan + buffer)");
        Assert.True(plan.FillColors.Length + plan.Strokes.Length > 65_536, "the terrain must outgrow the first buffer, or the rail proves nothing");
        Assert.True(ratio < 3.0, $"allocated {allocated / 1024} KB for a plan of {planBytes / 1024} KB + a buffer of {emitted / 1024} KB (×{ratio:0.00})");
    }
}
