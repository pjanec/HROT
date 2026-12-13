using Fdp.Testing;
using System.Numerics;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Vis3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-1033 S3 — gizmos in 3-D (<c>docs/DESIGN_Map_3D_Mode.md</c> §6e): the shared triage resolves anchored shapes in 3-D and
/// honours the map's filters; the drawer drapes z = 0 shapes over relief (M18, R-248), draws shapes with height as given,
/// counts what it cannot draw, and hands labels to the overlay, which lifts them onto the entity's body (M13).
/// </summary>
public sealed class Map3DGizmoTests
{
    private static readonly Rgba32 Red = new(255, 0, 0);
    private static readonly Rgba32 Blue = new(0, 0, 255);

    private sealed class CaptureSink : IGizmoSink3D
    {
        public readonly List<(Vector3 A, Vector3 B, Rgba32 Ca, Rgba32 Cb)> Lines = new();
        public readonly List<(Vector3 A, Vector3 B, Vector3 C)> Triangles = new();
        public readonly List<(Vector3 Centre, float Radius)> Spheres = new();
        public void Line(Vector3 a, Vector3 b, Rgba32 ca, Rgba32 cb) => Lines.Add((a, b, ca, cb));
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Rgba32 colour) => Triangles.Add((a, b, c));
        public void Sphere(Vector3 centre, float radius, Rgba32 colour, Rgba32 fill) => Spheres.Add((centre, radius));
    }

    private static List<TriagedPrimitive3D> Triage(DebugPrimitiveTriage3D triage, params DebugPrimitive[] prims)
    {
        var into = new List<TriagedPrimitive3D>();
        triage.Triage(prims, into);
        return into;
    }

    /// <summary>A slope: the ground rises half a metre per metre east (R-248 — never flat).</summary>
    private static float Slope(float x, float y) => 0.5f * x;

    [Fact]
    public void S3_Triage_ResolvesAnAnchoredLine_In3D_TurnedByHeading_AndLiftedByTheAnchorHeight()
    {
        var anchor = DebugPrimitive.MakeSpatialAnchor(77, 100f, 50f, 12f, headingDeg: 90f);
        var line = DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(10f, 0f, 2f), Red);
        line.Space = CoordinateSpace.EntityLocal;
        line.AnchorIndex = 77;

        var t = Assert.Single(Triage(new DebugPrimitiveTriage3D(), anchor, line));
        Assert.True(t.Anchored);
        Assert.Equal(77, t.AnchorId);
        Assert.Equal(CoordinateSpace.World, t.Primitive.Space);
        AssertNear(new Vector3(100f, 50f, 12f), t.Primitive.LineStart);
        AssertNear(new Vector3(100f, 60f, 14f), t.Primitive.LineEnd);   // heading 90°: local +X points north
    }

    [Fact]
    public void S3_Triage_TheMapsFilters_TargetView_LayerMask_Lod_AndAMissingAnchor_EachCounted()
    {
        var triage = new DebugPrimitiveTriage3D
        {
            AcceptedTargets = PipelineTarget.Map2D | PipelineTarget.Viewport3D,
            HonourLayerMask = true,
            ZoomAt = _ => 2f,   // 2 px per metre everywhere
        };
        var mask = new LayerMask256();
        mask.SetBit(0);
        var kept = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D);
        var graphOnly = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.NodeGraph);
        var hiddenLayer = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D, layer: 5);
        var closeOnly = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D);
        closeOnly.MinZoomLod = 40;   // needs 10 px/m
        var dangling = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D);
        dangling.Space = CoordinateSpace.EntityLocal;
        dangling.AnchorIndex = 999;

        var into = Triage(triage, DebugPrimitive.MakeLayerControlMask(mask), kept, graphOnly, hiddenLayer, closeOnly, dangling);
        Assert.Single(into);
        Assert.Equal((1, 1, 1, 1), (triage.CulledByTarget, triage.CulledByLayer, triage.CulledByLod, triage.DanglingAnchors));
    }

    /// <summary>⭐ AQ93 §12.4 — a 2-D symbol (<see cref="PipelineTarget.FlatOnly"/>, the SUMO road layer) is never drawn by the 3-D pass,
    /// where the triangle road mesh stands; a plain <see cref="PipelineTarget.Map2D"/> gizmo still is (§7).</summary>
    [Fact]
    public void FlatOnly_IsCulledBy3D_AndPlainMap2D_IsNot()
    {
        var triage = new DebugPrimitiveTriage3D { AcceptedTargets = PipelineTarget.Map2D | PipelineTarget.Viewport3D, ZoomAt = _ => 2f };
        var mapGizmo = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D);
        var roadSymbol = DebugPrimitive.MakeLine(Vector3.Zero, Vector3.UnitX, Red, target: PipelineTarget.Map2D | PipelineTarget.FlatOnly);

        var into = Triage(triage, mapGizmo, roadSymbol);

        Assert.Single(into);
        Assert.Equal(PipelineTarget.Map2D, into[0].Primitive.TargetView);
        Assert.Equal(1, triage.CulledByTarget);
    }

    [Fact]
    public void S3_AGroundLine_IsDrapedOverAHill_Subdivided_NotCutThroughIt()
    {
        var r = new GizmoRenderer3D { GroundHeight = Slope };
        var sink = new CaptureSink();
        var line = DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(30f, 0f, 0f), Red);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), line), _ => 10f, sink);

        Assert.True(sink.Lines.Count >= 10, $"30 m at a {GizmoRenderer3D.DrapeStep} m step — got {sink.Lines.Count} pieces");
        foreach (var (a, b, _, _) in sink.Lines)
        {
            Assert.InRange(a.Z - Slope(a.X, a.Y), 0.05f, 0.2f);   // on the ground there, a little above it
            Assert.InRange(b.Z - Slope(b.X, b.Y), 0.05f, 0.2f);
        }
    }

    /// <summary>
    /// ⭐ B-17 P7 ⑤ — a DASHED ground ring (the rotate ring, z = 0) is drawn dashed in 3-D by the path rule (8 px on / 8 px off): the drawn length is about half the circumference, a SOLID ring's is all of it.
    /// 🔴 Red-proof (compiles): <c>EmitClosed</c> given <c>LineStyle.Solid</c> ⇒ the dashed ring draws the full circumference ⇒ red.
    /// </summary>
    [Fact]
    public void P7_ADashedGroundRing_IsDashedIn3D_AtHalfTheCircumference()
    {
        float Drawn(LineStyle style)
        {
            var r = new GizmoRenderer3D();
            var sink = new CaptureSink();
            var ring = DebugPrimitive.MakeSphere(new Vector3(0f, 0f, 0f), 30f, Red, thickness: 1f, style: style);
            r.Draw(Triage(new DebugPrimitiveTriage3D(), ring), _ => 4f, sink);
            float sum = 0f;
            foreach (var (a, b, _, _) in sink.Lines) sum += Vector3.Distance(a, b);
            return sum;
        }
        float solid = Drawn(LineStyle.Solid), dashed = Drawn(LineStyle.Dashed);
        Assert.InRange(dashed / solid, 0.35f, 0.65f);
    }

    [Fact]
    public void S3_AShapeWithHeight_IsDrawnAsGiven_AFireTraceStaysAtTheMuzzle()
    {
        var r = new GizmoRenderer3D { GroundHeight = Slope };
        var sink = new CaptureSink();
        var trace = DebugPrimitive.MakeLine(new Vector3(0f, 0f, 2.4f), new Vector3(50f, 0f, 1.2f), Red);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), trace), _ => 10f, sink);

        var seg = Assert.Single(sink.Lines);
        AssertNear(new Vector3(0f, 0f, 2.4f), seg.A);
        AssertNear(new Vector3(50f, 0f, 1.2f), seg.B);
    }

    [Fact]
    public void S3_Spheres_ABurstWithHeightIsASphere_AGroundRingIsDraped_AFilledRingIsAFan()
    {
        var r = new GizmoRenderer3D { GroundHeight = Slope };
        var sink = new CaptureSink();
        var burst = DebugPrimitive.MakeSphere(new Vector3(10f, 0f, 7f), 20f, Red, thickness: 1.5f);
        var ring = DebugPrimitive.MakeSphere(new Vector3(40f, 0f, 0f), 3f, Red, thickness: 1f);
        var disc = DebugPrimitive.MakeSphere(new Vector3(80f, 0f, 0f), 2f, Red, fillColor: Blue);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), burst, ring, disc), _ => 10f, sink);

        var s = Assert.Single(sink.Spheres);
        Assert.Equal(20f, s.Radius);
        Assert.Contains(sink.Lines, l => MathF.Abs(l.A.X - 43f) < 0.2f && MathF.Abs(l.A.Z - Slope(43f, 0f)) < 0.2f);
        Assert.True(sink.Triangles.Count >= 20, "a filled ring is a fan of draped triangles");
        Assert.All(sink.Triangles, t => Assert.InRange(t.A.Z - Slope(t.A.X, t.A.Y), 0.05f, 0.2f));
    }

    [Fact]
    public void S3_ScreenPixelSizes_BecomeMetresAtTheShapesDistance()
    {
        var r = new GizmoRenderer3D();
        var sink = new CaptureSink();
        // a 6 px handle where the camera shows 2 px per metre ⇒ 3 m
        var handle = DebugPrimitive.MakeSphere(new Vector3(0f, 0f, 5f), 6f, Red, sizeMode: SizeMode.ScreenPixels);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), handle), _ => 2f, sink);
        Assert.Equal(3f, Assert.Single(sink.Spheres).Radius, 3);
    }

    [Fact]
    public void S3_WhatCannotBeDrawn_IsCounted_LabelsAndPanelsAreHandedOn()
    {
        var r = new GizmoRenderer3D();
        var sink = new CaptureSink();
        var anchor = DebugPrimitive.MakeSpatialAnchor(5, 0f, 0f, 0f, 0f);
        var body = DebugPrimitive.MakeSemanticShape(5, 5, 1ul, 6f, 3f, 0u);
        var sym = default(DebugPrimitive);
        sym.Shape = DebugPrimitiveShape.MilStd2525;
        sym.TargetView = PipelineTarget.All;
        var text = DebugPrimitive.MakeText(1f, 2f, new FixedString32("T-72"), Red);
        var panel = DebugPrimitive.MakeStructInspector(5, 0xABCu);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), anchor, body, sym, text, panel), _ => 1f, sink);

        Assert.Equal(1, r.Skipped[DebugPrimitiveShape.SemanticShape]);
        Assert.Equal(1, r.Skipped[DebugPrimitiveShape.MilStd2525]);
        Assert.Equal(2, r.Skipped.Total);
        Assert.Single(r.Labels);
        Assert.Single(r.Panels);
    }

    [Fact]
    public void S3_Labels_AnAnchoredNameSitsOnTopOfTheBody_AGroundLabelOnTheGround_BehindTheCameraIsNotDrawn()
    {
        var r = new GizmoRenderer3D { GroundHeight = Slope };
        var anchor = DebugPrimitive.MakeSpatialAnchor(42, 20f, 0f, 10f, 0f);
        var name = DebugPrimitive.MakeText(0f, 0f, new FixedString32("Leopard"), Red);
        name.Space = CoordinateSpace.EntityLocal;
        name.AnchorIndex = 42;
        var measure = DebugPrimitive.MakeText(30f, 0f, new FixedString32("120 m"), Red);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), anchor, name, measure), _ => 1f, new CaptureSink());

        Assert.Equal(2, r.Labels.Count);
        var onTank = r.Labels.Single(l => l.AnchorId == 42);
        AssertNear(new Vector3(20f, 0f, 10f), onTank.World);
        var onGround = r.Labels.Single(l => l.AnchorId == 0);
        Assert.Equal(Slope(30f, 0f), onGround.World.Z, 3);

        // the camera looks north at the tank from 60 m south, level with the body top
        var cam = new MapCamera3D { ViewportOverride = new Vector2(1280, 720), LookAt = new Vector3(20f, 0f, 12.5f), Distance = 60f, Pitch = 0f, Yaw = MathF.PI / 2f };
        var lifted = LabelOverlay3D.ScreenOf(in onTank, cam, id => id == 42 ? 2.5f : null);
        Assert.NotNull(lifted);
        Assert.InRange(lifted!.Value.Y, 355f, 365f);   // the body top (10 + 2.5 m) is the screen centre's height
        var unlifted = LabelOverlay3D.ScreenOf(in onTank, cam, _ => null);
        Assert.True(unlifted!.Value.Y > lifted.Value.Y, "an unknown body still lifts the label (default lift)");

        var behind = new GizmoLabel3D(name, new Vector3(20f, -200f, 10f), 0);
        Assert.Null(LabelOverlay3D.ScreenOf(in behind, cam, null));
    }

    /// <summary>⭐ CE-1160 — a selected tank's EQS search ring is 12 km in radius. 📐 Measured: ~3 600 lines from most cameras, but
    /// 101 232 for ONE ring with the camera near the point the dash length is taken from (8 px there is a few centimetres).</summary>
    [Fact]
    public void CE1160_AHugeDashedRing_IsCapped_WhereverTheCameraIs()
    {
        var ring = DebugPrimitive.MakeSphere(new Vector3(530f, 500f, 0f), 12000f, new Rgba32(0, 255, 255, 100), 1f, style: LineStyle.Dashed);
        foreach (var eye in new[] { new Vector3(530f, 200f, 300f), new Vector3(-11470f, 500f, 50f) })
        {
            var sink = new CaptureSink();
            var r = new GizmoRenderer3D();
            r.Draw(Triage(new DebugPrimitiveTriage3D(), ring), q => 1040f / MathF.Max(0.5f, Vector3.Distance(q, eye)), sink);
            Assert.InRange(sink.Lines.Count, 1, 3 * GizmoRenderer3D.MaxDashesPerPath + 40 * GizmoRenderer3D.MaxSegments);
        }
    }

    [Fact]
    public void S3_DashedLines_KeepPixelDashes_AndGradientsBlendAlongTheLine()
    {
        var r = new GizmoRenderer3D();
        var sink = new CaptureSink();
        var dashed = DebugPrimitive.MakeLine(new Vector3(0f, 0f, 5f), new Vector3(16f, 0f, 5f), Red, style: LineStyle.Dashed);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), dashed), _ => 1f, sink);   // 8 px on / 8 px off at 1 px/m ⇒ one 8 m dash
        var dash = Assert.Single(sink.Lines);
        Assert.Equal(8f, Vector3.Distance(dash.A, dash.B), 2);

        sink.Lines.Clear();
        var grad = DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(9f, 0f, 0f), Red);
        grad.EndColor = Blue;
        r.Draw(Triage(new DebugPrimitiveTriage3D(), grad), _ => 1f, sink);
        Assert.Equal(Red, sink.Lines[0].Ca);
        Assert.Equal(Blue, sink.Lines[^1].Cb);
    }

    [Fact]
    public void S4_AMetreWideLine_IsADrapedRibbonAtItsTrueWidth_ARoad()
    {
        var r = new GizmoRenderer3D { GroundHeight = Slope };
        var sink = new CaptureSink();
        var road = DebugPrimitive.MakeLine(new Vector3(0f, 10f, 0f), new Vector3(30f, 10f, 0f), Red, thickness: 7f, sizeMode: SizeMode.WorldMeters);
        r.Draw(Triage(new DebugPrimitiveTriage3D(), road), _ => 10f, sink);

        Assert.Empty(sink.Lines);
        Assert.True(sink.Triangles.Count >= 20, $"30 m in 3 m pieces, two triangles each — got {sink.Triangles.Count}");
        float minY = sink.Triangles.Min(t => MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y)));
        float maxY = sink.Triangles.Max(t => MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y)));
        Assert.Equal(7f, maxY - minY, 2);                                                    // the road's width
        Assert.All(sink.Triangles, t => Assert.InRange(t.A.Z - Slope(t.A.X, t.A.Y), 0.05f, 0.2f));   // on the slope
        // a pixel-wide line stays a line
        sink.Triangles.Clear();
        r.Draw(Triage(new DebugPrimitiveTriage3D(), DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(9f, 0f, 0f), Red, thickness: 7f)), _ => 10f, sink);
        Assert.Empty(sink.Triangles);
    }

    [Fact]
    public void S3_TheGizmoLayer_DrawsIn3D_WithTheMapsFilters_AndAttachMapLayersWiresGroundAndLabels()
    {
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var layer = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus());
        Assert.True(((Fdp.Toolkit.Vis2D.Abstractions.IMapLayer)layer).Has3D);
        layer.Renderer3D.GroundHeight = Slope;
        var sink = new CaptureSink();
        var area = DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(9f, 0f, 0f), Red, target: PipelineTarget.Map2D);
        var nodeGraph = DebugPrimitive.MakeLine(Vector3.Zero, new Vector3(9f, 0f, 0f), Red, target: PipelineTarget.NodeGraph);
        layer.Draw3D(new[] { area, nodeGraph }, _ => 10f, sink);
        Assert.Equal(1, layer.Triage3D.CulledByTarget);
        Assert.NotEmpty(sink.Lines);

        // the pack sets both seams on every host (the source rail EveryMapHostAttachesTheSharedLayers pins every host calls it)
        string pack = File.ReadAllText(Path.Combine(TestRepo.Root, "Hrot/Engine/Hrot.Presentation/ScenarioEditor/Map/MapInteractionPack.cs"));
        Assert.Contains("gizmoLayer.Renderer3D.GroundHeight = viewSwitch.Camera3D.GroundHeight;", pack);
        Assert.Contains("gizmoLayer.LabelLift = bodies.TopAbove;", pack);
    }

    // ── S5b — the entity CARD (§3.6, M14): one canvas per entity, the same in 2-D and 3-D ──

    private static DebugPrimitive[] CardFrame(long net, Action<IDebugDrawBuilder> draw)
    {
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        draw(buffer);
        return buffer.GetFrame().ToArray();
    }

    /// <summary>A text measure without a font: 7 px per character at any size.</summary>
    private static float Measure(string s, float px) => 7f * s.Length;

    [Fact]
    public void S5b_TheCardSugar_EmitsOrdinaryPrimitives_KeyedByTheNetworkId_RowInZIndex()
    {
        var prims = CardFrame(1043, d =>
        {
            var card = d.Card(1043, DebugTraceLayers.Labels);
            card.Row(0).Frame(Red);
            card.Row(10).Bar(0.25f, Blue, Red);
            card.Row(20).Text("T-72 #1043", Blue);
        });

        Assert.Equal(5, prims.Length);   // frame: back + outline · bar: back + fill · text
        Assert.All(prims, p =>
        {
            Assert.Equal(CoordinateSpace.EntityCard, p.Space);
            Assert.Equal(1043, p.AnchorIndex);
            Assert.Equal(DebugTraceLayers.Labels, p.DebugLayer);
        });
        Assert.Equal(new byte[] { 0, 0, 10, 10, 20 }, prims.Select(p => p.ZIndex).ToArray());
        Assert.Equal(0.25f, 2f * prims[3].BoxExtentX, 3);
        Assert.Equal(SizeMode.ScreenPercent, prims[3].SizeMode);
    }

    [Fact]
    public void S5b_Layout_StacksRowsByOrder_SizesToTheWidestRow_SitsAboveTheEntity_LeaderInTheFrameColour()
    {
        var prims = CardFrame(7, d =>
        {
            var card = d.Card(7);
            card.Row(20).Text("a name that is long", Blue);   // emitted first, still the LOWER row
            card.Row(10).Bar(1f, Blue, Red, heightPx: 4f);
            card.Row(0).Frame(Red);
        }).Concat(CardFrame(8, d => d.Card(8).Row(20).Text("off screen", Blue))).ToArray();
        var at = new Vector2(400f, 300f);

        var cards = new GizmoMap.Presentation.EntityCardRenderer().Layout(prims, id => id == 7 ? at : null, Measure);

        var c = Assert.Single(cards);   // entity 8 has no screen point ⇒ no card
        Assert.Equal(7, c.NetworkId);
        float textW = Measure("a name that is long", 13f);
        Assert.Equal(textW + 2f * GizmoMap.Presentation.EntityCardRenderer.Padding, c.Rect.Width, 3);
        Assert.Equal(at.X - c.Rect.Width / 2f, c.Rect.X, 3);                                            // centred over the entity
        Assert.Equal(at.Y - GizmoMap.Presentation.EntityCardRenderer.Leader, c.Rect.Y + c.Rect.Height, 3);   // a leader's length above it
        var bar = c.Items.First(i => i.Primitive.ZIndex == 10);
        var name = c.Items.First(i => i.Primitive.ZIndex == 20);
        Assert.True(bar.RowOrigin.Y < name.RowOrigin.Y, "row 10 is above row 20 whatever the emit order");
        Assert.Equal(bar.RowOrigin.Y + 4f + GizmoMap.Presentation.EntityCardRenderer.RowGap, name.RowOrigin.Y, 3);
        Assert.All(c.Items.Where(i => i.Primitive.ZIndex == 0), i => Assert.True(i.CardWide));
        Assert.Equal((byte)255, c.LeaderColour.R);   // the outline's colour (red), not the default grey
        Assert.Equal((byte)0, c.LeaderColour.G);
    }

    private static readonly Func<string, float, float> MeasureFn = Measure;
    private static readonly Func<long, Vector2?> AnchorFn = static id => new Vector2(100f + id, 300f);

    /// <summary>
    /// ⭐ CE-4957 (LC-29) — labels of units a few metres apart do not pile on one another: five cards whose units' points are 5 px apart are laid out with NO two rectangles overlapping (the later ones rise above
    /// the earlier, the leader to the unit's point grows), while a card with room keeps its place exactly. 🔴 Red-proof (compiles): <c>Declutter</c> returning its input ⇒ the rectangles overlap ⇒ red.
    /// </summary>
    [Fact]
    public void CE4957_FiveCardsAtNearPoints_DoNotOverlap_AndALoneCardStaysPut()
    {
        var prims = new List<DebugPrimitive>();
        for (int id = 1; id <= 5; id++)
            prims.AddRange(CardFrame(id, d => { var c = d.Card(id); c.Row(20).Text("Rifleman " + id, Blue); c.Row(0).Frame(Red); }));
        prims.AddRange(CardFrame(9, d => { var c = d.Card(9); c.Row(20).Text("Lone", Blue); c.Row(0).Frame(Red); }));
        Vector2? At(long id) => id == 9 ? new Vector2(900f, 300f) : new Vector2(400f + 5f * id, 300f);

        var cards = new GizmoMap.Presentation.EntityCardRenderer().Layout(prims, At, Measure);

        Assert.Equal(6, cards.Count);
        for (int i = 0; i < cards.Count; i++)
            for (int j = i + 1; j < cards.Count; j++)
            {
                var a = cards[i].Rect; var b = cards[j].Rect;
                bool overlap = a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                Assert.False(overlap, $"cards {cards[i].NetworkId} and {cards[j].NetworkId} overlap: {a.X},{a.Y},{a.Width},{a.Height} vs {b.X},{b.Y},{b.Width},{b.Height}");
            }
        var lone = cards.Single(c => c.NetworkId == 9);
        Assert.Equal(300f - GizmoMap.Presentation.EntityCardRenderer.Leader, lone.Rect.Y + lone.Rect.Height, 3);   // nothing near it: where it always sat
        Assert.Equal(new Vector2(405f, 300f), cards.Single(c => c.NetworkId == 1).Anchor);                         // the leader still ends at the unit's own point
    }

    [Fact]
    public void P4_Layout_OfAThousandCards_AllocatesNothingOnceWarm_AndKeepsTheRowOrder()
    {
        // ⭐ CE-1478 P4 — Layout was ~4 MB of garbage per frame of a 1 000-man scene (a dictionary + lists per entity, a sorted map per card, the card records, a string per text)
        var prims = new List<DebugPrimitive>();
        for (long n = 1; n <= 1000; n++)
            prims.AddRange(CardFrame((int)n, d =>
            {
                var card = d.Card((int)n);
                card.Row(20).Text("unit " + (n % 37), Blue);   // emitted first, still the LOWER row
                card.Row(10).Bar(1f, Blue, Red, heightPx: 4f);
                card.Row(0).Frame(Red);
            }));
        var r = new GizmoMap.Presentation.EntityCardRenderer();
        for (int i = 0; i < 3; i++) r.Layout(prims, AnchorFn, MeasureFn);   // warm: pools, caches, JIT

        long smallest = long.MaxValue;
        for (int window = 0; window < 6; window++)   // the smallest of several windows: a tiering JIT may allocate inside one
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) r.Layout(prims, AnchorFn, MeasureFn);
            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.Equal(0, smallest);

        var cards = r.Layout(prims, AnchorFn, MeasureFn);
        Assert.Equal(1000, cards.Count);
        var c = cards[41];
        Assert.Equal(42L, c.NetworkId);
        var bar = c.Items.First(i => i.Primitive.ZIndex == 10);
        var name = c.Items.First(i => i.Primitive.ZIndex == 20);
        Assert.True(bar.RowOrigin.Y < name.RowOrigin.Y, "row 10 is above row 20 whatever the emit order");
        Assert.True(c.Items.Count >= 3);
        Assert.True(c.Items[0].CardWide);   // the card-wide frame first
    }

    [Fact]
    public void S5b_Layout_AWorldShapeInACard_IsCounted_NotDrawn_AndAnEmptyCardIsAtLeastTheMinimumWidth()
    {
        var sphere = DebugPrimitive.MakeSphere(Vector3.Zero, 1f, Red);
        sphere.Space = CoordinateSpace.EntityCard;
        sphere.AnchorIndex = 3;
        var r = new GizmoMap.Presentation.EntityCardRenderer();
        var frameOnly = CardFrame(4, d => d.Card(4).Row(0).Frame(Blue));

        var cards = r.Layout(frameOnly.Append(sphere), _ => Vector2.Zero, Measure);

        Assert.Equal(1, r.Skipped[DebugPrimitiveShape.Sphere]);
        var c = Assert.Single(cards);
        Assert.Equal(4, c.NetworkId);
        Assert.Equal(GizmoMap.Presentation.EntityCardRenderer.MinWidth, c.Rect.Width, 3);
    }

    [Fact]
    public void S5b_In3D_CardPrimitives_AreHandedToTheCardPass_NotDrawnAsShapes_AndTheTriageAnswersTheEntitysAnchor()
    {
        var triage = new DebugPrimitiveTriage3D();
        var anchor = DebugPrimitive.MakeSpatialAnchor(1043, 100f, 50f, 12f, 0f);
        var card = CardFrame(1043, d => d.Card(1043).Row(10).Bar(0.5f, Blue, Red));
        var r = new GizmoRenderer3D();
        var sink = new CaptureSink();

        r.Draw(Triage(triage, card.Prepend(anchor).ToArray()), _ => 1f, sink);

        Assert.Equal(2, r.Cards.Count);
        Assert.Empty(sink.Triangles);
        Assert.Empty(sink.Lines);
        Assert.True(triage.TryGetAnchor(1043, out var at));
        AssertNear(new Vector3(100f, 50f, 12f), at);
        Assert.False(triage.TryGetAnchor(99, out _));
    }

    [Fact]
    public void S5b_In2D_TheCardSitsOverTheEntitysSymbol_ThroughTheNorthUpCamera()
    {
        var cam = new Fdp.Toolkit.Vis2D.Components.MapCamera();
        var target = new Vector2(0f, 100f);
        cam.ApplyCameraView(new Fdp.Toolkit.Vis2D.Components.MapCameraView { Target = target, Zoom = 2f, SmoothTarget = target, SmoothZoom = 2f });
        var frame = new[] { DebugPrimitive.MakeSpatialAnchor(5, 30f, 40f, 0f, 0f) };

        var anchorOf = Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer.CardAnchor2D(cam, frame);

        Assert.Null(anchorOf(6));
        var s = anchorOf(5)!.Value;
        var symbol = cam.WorldToScreen(new Vector2(30f, 40f));
        Assert.Equal(symbol.X, s.X, 3);
        Assert.Equal(symbol.Y - 6f, s.Y, 3);   // just above the symbol's centre
        Assert.True(cam.WorldToScreen(new Vector2(30f, 50f)).Y < symbol.Y, "north-up: a point further north is HIGHER on screen");
    }

    [Fact]
    public void S5b_TheCardGizmos_FrameInTheSideColour_NameWithTheId_HitPointsAndBehaviourRows()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Core.EntityInfo>();
        var e = w.CreateEntity();
        w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(1043));
        w.AddComponent(e, new Fdp.Core.EntityInfo { Name = new Fdp.Core.FixedString64("T-72"), ForceId = Fdp.Core.ForceId.Hostile });
        var unnamed = w.CreateEntity();
        w.AddComponent(unnamed, new Fdp.Toolkit.Replication.Components.NetworkIdentity(9));
        w.AddComponent(unnamed, new Fdp.Core.EntityInfo());
        var d = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();

        new Hrot.Common.Diagnostics.Gizmos.EntityCardFrameGizmo().Draw(w, e, d);
        new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo().Draw(w, e, d);
        new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo().Draw(w, unnamed, d);
        var prims = d.GetFrame().ToArray();

        var outline = prims.Single(p => p.ZIndex == 0 && p.ThicknessU16 > 0);
        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.SidePalette.Hostile, outline.Color);
        var names = prims.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToArray();
        Assert.Equal(new[] { "T-72 #1043", "#9" }, names);
        Assert.All(prims, p => Assert.Equal(DebugTraceLayers.Labels, p.DebugLayer));
    }

    /// <summary>
    /// ⭐ <c>CE-11031</c> (R-2084; measured by SimNetGateway T-059: 9 840 B a run for 110 cards, all of it <c>EntityNameGizmo</c>'s <c>$"{name} #{net}"</c>) — a steady frame of 110 cards (100 men with a frame, a name and a health bar, 10
    /// unit commanders with a frame and a name) drawn by HROT's card projectors allocates NOTHING; the text is the same as before (a blank name is just "#id", a 63-character name is cut to the card's 31). 🔴 Mutation: one
    /// <c>$"..."</c> string put back in <c>DrawName</c> ⇒ bytes.
    /// </summary>
    [Fact]
    public void CE11031_ASteadyFrameOf110Cards_AllocatesNothing_AndTheNamesAreUnchanged()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Core.EntityInfo>();
        w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        var ents = new System.Collections.Generic.List<Fdp.Core.Entity>();
        for (int k = 0; k < 110; k++)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(10000 + k));
            string name = k == 0 ? "   " : k == 1 ? new string('N', 63) : k < 100 ? "Man " + k : "Alpha squad";
            w.AddComponent(e, new Fdp.Core.EntityInfo { Name = new Fdp.Core.FixedString64(name), ForceId = Fdp.Core.ForceId.Friend });
            if (k < 100) w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 80, Max = 100 });
            else { w.AddComponent(e, new Fdp.Core.CommandHierarchy.UnitEntity()); w.AddComponent(e, new Fdp.Core.CommandHierarchy.UnitRoster()); }
            ents.Add(e);
        }

        var d = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(8192);
        var settings = new Fdp.Toolkit.Diagnostics.Gizmos.Settings.GizmoSettingsRegistry();
        var frame = new Hrot.Common.Diagnostics.Gizmos.EntityCardFrameGizmo();
        var namer = new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo();
        var bar = new Hrot.Common.Diagnostics.Gizmos.HealthBarGizmo(settings);
        void Frame()
        {
            d.EndFrame(0f);
            for (int i = 0; i < ents.Count; i++)
            {
                frame.Draw(w, ents[i], d);
                namer.Draw(w, ents[i], d);
                if (i < 100) bar.Draw(w, ents[i], d);
            }
        }

        for (int i = 0; i < 5; i++) Frame();
        var texts = d.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToArray();
        Assert.Equal(110, texts.Length);
        Assert.Equal("#10000", texts[0]);                                  // blank name: the id alone
        Assert.Equal(new string('N', 31), texts[1]);                        // a long name is cut to the card's 31
        Assert.Equal(new[] { "Man 2 #10002", "Alpha squad #10100" }, new[] { texts[2], texts[100] });

        long before = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++) Frame();
        Assert.Equal(0L, System.GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>⭐ CE-4388 (DESIGN_Map_View_Filter D-3, R-1049) — the card's rows stop at the map scales <c>CardZoom</c> names: the frame and the health bar at
    /// 1 m/px, the name at 2 m/px — read by the gizmo system once at registration (its zoom gate is railed in <c>StatelessGizmoSystemTests</c>). 📐 Measured: 1 247
    /// cards at the whole-terrain zoom, 6.6 ms a frame, none readable. 🔴 Red-proof (compiles): drop <c>MaxMetresPerPixel</c> from the frame's attribute ⇒ red.</summary>
    [Fact]
    public void CE4388_TheCardsRows_StopAtTheirMapScale()
    {
        static float Max(Type t) => ((Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute)Attribute.GetCustomAttribute(t, typeof(Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute))!).MaxMetresPerPixel;
        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.CardZoom.FrameMaxMetresPerPixel, Max(typeof(Hrot.Common.Diagnostics.Gizmos.EntityCardFrameGizmo)));
        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.CardZoom.FrameMaxMetresPerPixel, Max(typeof(Hrot.Common.Diagnostics.Gizmos.HealthBarGizmo)));
        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.CardZoom.NameMaxMetresPerPixel, Max(typeof(Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo)));
        Assert.True(Hrot.Common.Diagnostics.Gizmos.CardZoom.FrameMaxMetresPerPixel > 0f && Hrot.Common.Diagnostics.Gizmos.CardZoom.NameMaxMetresPerPixel >= Hrot.Common.Diagnostics.Gizmos.CardZoom.FrameMaxMetresPerPixel);
    }

    /// <summary>⭐ CE-1971 — an AIRCRAFT's name shows at every zoom (the ground's names stop at 2 m/px): <c>AircraftNameGizmo</c> has no zoom limit and draws
    /// the jet's and the helicopter's names, never a man's or a bird's; <c>EntityNameGizmo</c> leaves the aircraft to it (one name, not two). 🔒 User, 2026-11-17:
    /// <i>"without the label there is no way to find out where the aircraft is"</i>. 🔴 Red-proof: give <c>AircraftNameGizmo</c> the name's zoom limit ⇒ red.</summary>
    [Fact]
    public void CE1971_AnAircraftsName_ShowsAtEveryZoom()
    {
        var attr = (Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute)Attribute.GetCustomAttribute(typeof(Hrot.Common.Diagnostics.Gizmos.AircraftNameGizmo), typeof(Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute))!;
        Assert.Equal(0f, attr.MaxMetresPerPixel);
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Core.EntityInfo>();
        w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        Fdp.Core.Entity Make(int net, string name, Fdp.Toolkit.Tkb.Domain.LocomotionClass c)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net));
            w.AddComponent(e, new Fdp.Core.EntityInfo { Name = new Fdp.Core.FixedString64(name) });
            w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = c });
            return e;
        }
        var all = new[] { Make(1, "MiG", Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing), Make(2, "UH-60", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft),
                          Make(3, "Rifleman", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian), Make(4, "Duck", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Bird) };
        string[] Names(Fdp.Toolkit.Diagnostics.Gizmos.IStatelessGizmo g)
        {
            var d = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
            foreach (var e in all) g.Draw(w, e, d);
            return d.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToArray();
        }
        Assert.Equal(new[] { "MiG #1", "UH-60 #2" }, Names(new Hrot.Common.Diagnostics.Gizmos.AircraftNameGizmo()));
        Assert.Equal(new[] { "Rifleman #3", "Duck #4" }, Names(new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo()));
    }

    /// <summary>⭐ CE-11029 (SimNetGateway R-143 / R-144) — a SWARM member's name is not always-on: an aircraft whose direct commander is an air unit
    /// (every live member an aircraft) follows the ground's zoom-limited name; an aircraft under a mixed HQ, and one with no commander, keep the
    /// always-on name. 🔒 User: <i>"for expensive aircraft (scarse) each shoudl have a label"</i>, not each of <i>"a swarm of cheap drones"</i>.
    /// 🔴 Red-proof: <c>InAirUnit</c> returning false ⇒ the drones land in the always-on set.</summary>
    [Fact]
    public void CE11029_ASwarmMembersName_FollowsTheGroundsRule_ALoneOrHqAircraftKeepsItsAlwaysOnName()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Core.EntityInfo>();
        w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        Fdp.Core.Entity Make(int net, string name, Fdp.Toolkit.Tkb.Domain.LocomotionClass c)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net));
            w.AddComponent(e, new Fdp.Core.EntityInfo { Name = new Fdp.Core.FixedString64(name) });
            w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = c });
            return e;
        }
        Fdp.Core.Entity Unit(params Fdp.Core.Entity[] members)
        {
            var u = w.CreateEntity();
            w.AddComponent(u, new Fdp.Core.CommandHierarchy.UnitEntity());
            w.AddComponent(u, new Fdp.Core.CommandHierarchy.UnitRoster());
            foreach (var m in members)
            {
                Fdp.Core.CommandHierarchy.UnitRoster.Add(ref w.GetComponentRW<Fdp.Core.CommandHierarchy.UnitRoster>(u), m);
                w.AddComponent(m, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = u });
            }
            return u;
        }
        var fw = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing;
        var d1 = Make(1, "Drone", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
        var d2 = Make(2, "Drone", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
        Unit(d1, d2);                                                        // a swarm: every member an aircraft
        var apache = Make(3, "Apache", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
        var rifleman = Make(4, "Rifleman", Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian);
        Unit(apache, rifleman);                                              // a mixed HQ: no air unit
        var mig = Make(5, "MiG", fw);                                        // no commander
        var all = new[] { d1, d2, apache, rifleman, mig };
        string[] Names(Fdp.Toolkit.Diagnostics.Gizmos.IStatelessGizmo g)
        {
            var d = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
            foreach (var e in all) g.Draw(w, e, d);
            return d.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToArray();
        }
        Assert.Equal(new[] { "Apache #3", "MiG #5" }, Names(new Hrot.Common.Diagnostics.Gizmos.AircraftNameGizmo()));
        Assert.Equal(new[] { "Drone #1", "Drone #2", "Rifleman #4" }, Names(new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo()));
    }

    private static void AssertNear(Vector3 expected, Vector3 actual, float tol = 1e-3f)
        => Assert.True(Vector3.Distance(expected, actual) < tol, $"expected {expected}, got {actual}");
}
