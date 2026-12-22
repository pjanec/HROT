using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using Fdp.Toolkit.NetworkSpawning;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common;
using Hrot.ScenarioEditor.Gizmos;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-13144</c> (docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §17; mockup <c>runway-editor.svg</c>) — the runway in the editor: the palette entry and what it draws, and a plane placed near a pad parking on a free spot.
/// The runway warnings' rails are the engine's (<c>RunwayChecksTests</c>). 🔴 Red-proof: the gizmo not handed the parking snap ⇒ the plane stays at the cursor.
/// </summary>
public sealed class TheRunwayAuthoringTests
{
    private static readonly TerrainRunway R = new("r", new Vector3(0, 0, 0), new Vector3(1200, 0, 0), 45f);

    private static EntityRepository World()
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TerrainFeature>();
        w.SetSingletonManaged(new TerrainWorld { Name = "t", BoundsMin = new Vector2(-9000), BoundsMax = new Vector2(9000), Runways = new[] { R } });
        return w;
    }

    [Fact]
    public void CE13144_TheRunway_IsInTheEarthworksPalette_DrawnAsALineWithAWidth()
    {
        var pick = TerrainPickCatalog.FeaturePicks().Single(p => p.FeatureKind == TerrainFeature.Runway);
        Assert.Equal((TerrainPickCatalog.Earthworks, "Runway", TerrainShape.Line, "terrain/runway"), (pick.Group, pick.Name, pick.Shape, pick.GlyphKey));
        Assert.True(NodeEditor.Core.Widgets.Icons.TryGet(pick.GlyphKey!, out _));
        var draw = TerrainDrawOptions.From(pick.Spec)!;
        Assert.True(draw.IsRunway && draw.HasPanel);
        Assert.False(draw.Snap);                                             // not laid along roads
        Assert.Equal(TerrainRunway.DefaultWidth, draw.HeightShown);
        draw.Height = 30f;
        var comps = new System.Collections.Generic.List<object>();
        draw.Born(comps);
        var f = comps.OfType<TerrainFeature>().Single();
        Assert.Equal((TerrainFeature.Runway, 30f), (f.Kind, f.Pad));        // the width IS the feature's Pad — no second field
        Assert.Equal("Runway", comps.OfType<EntityInfo>().Single().Name.ToString());
    }

    [Fact]
    public void CE13144_APlaneNearAPad_ParksOnTheNearestFreeSpot_NoseAlongTheRunway_CtrlFree()
    {
        using var w = World();
        var parking = new RunwayParking();
        var spot0 = R.Spot(0, 2);
        var near = new Vector2(spot0.X + 5f, spot0.Y - 8f);
        var hit = parking.Find(w, near)!.Value;
        Assert.Equal(new Vector2(spot0.X, spot0.Y), hit.At);
        Assert.Equal(0f, hit.Yaw, 3);                                        // end 0 rolls east
        var far = R.Spot(1, 0);
        Assert.Equal(MathF.PI, MathF.Abs(parking.Find(w, new Vector2(far.X, far.Y))!.Value.Yaw), 3);   // end 1 rolls west
        Assert.Null(parking.Find(w, new Vector2(600f, 400f)));               // nowhere near a pad

        var parked = w.CreateEntity();
        w.AddComponent(parked, new SimTransform { Position = spot0, Rotation = Quaternion.Identity });
        var next = parking.Find(w, near)!.Value.At;
        Assert.NotEqual(new Vector2(spot0.X, spot0.Y), next);                // taken: the next one
        Assert.InRange(Vector2.Distance(next, new Vector2(spot0.X, spot0.Y)), 24f, 26f);

        parking.Find(w, near);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 100; k++) parking.Find(w, near);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);    // asked every cursor move

        SpawnEntityCommand? born = null;
        var tool = new EntityPlacementGizmo(c => born = c, TkbEntityTypes.Jet_AttackA10, autoPopOnPlace: false, parkSnap: parking.Find);
        var draw = new Sink();
        tool.OnDragUpdate(new Vector3(near, 0f));
        tool.UpdateAndDraw(w, 0.016f, draw);
        Assert.Equal(next, new Vector2(tool.GhostAt.X, tool.GhostAt.Y));
        Assert.Contains(RunwayParking.Hint, draw.Texts);
        void Click() { tool.OnMouseEvent(MapMouseButton.Left, true, new Vector3(near, 0f)); tool.OnMouseEvent(MapMouseButton.Left, false, new Vector3(near, 0f)); }
        Click();
        var t = born!.Value.InitialTransform!.Value;
        Assert.Equal(next, new Vector2(t.Position.X, t.Position.Y));
        Assert.Equal(SpawnHeight.OnGround, born.Value.SpawnHeight);
        Assert.True(Vector3.Transform(Vector3.UnitX, t.Rotation).X > 0.99f, "nose east");

        tool.OnKeyEvent(MapKeyboardKey.LeftControl, true);
        Click();
        Assert.Equal(near, new Vector2(born!.Value.InitialTransform!.Value.Position.X, born.Value.InitialTransform.Value.Position.Y));   // Ctrl: where clicked
    }

    /// <summary>The PRODUCTION arm hands the plane's tool the parking snap (and no other type's): the silent-default rail.</summary>
    [Fact]
    public void CE13144_TheAdapter_GivesOnlyARunwayPlanesToolTheSnap()
    {
        using var world = new EntityRepository();
        var tkb = Map3DTests.BuiltIn();
        var adapter = new Hrot.UI.Common.Adapters.ScenarioSpawnAdapter(Hrot.TestShared.TestEntityCreation.For(world, tkb), tkbDb: tkb,
            globalGizmoManager: new Fdp.Toolkit.Diagnostics.Gizmos.Systems.GlobalGizmoManager(new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer()));
        adapter.StartPlacementMode(TkbEntityTypes.Jet_AttackA10, "");
        Assert.True(adapter.LastPlacementGizmo!.HasParkSnap);
        adapter.StartPlacementMode(TkbEntityTypes.Obstacle_Crate, "");
        Assert.False(adapter.LastPlacementGizmo!.HasParkSnap);
    }

    /// <summary>⭐ A draw sink that keeps the texts.</summary>
    private sealed class Sink : Fdp.Toolkit.Diagnostics.Gizmos.IDebugDrawBuilder
    {
        public bool Keep = true;
        public readonly HashSet<string> Texts = new();

        public void EmitRaw(in DebugPrimitive prim) { }
        public void DrawContextMenuBinding(int networkId, string menuJson) { }

        public void DrawLine(Vector3 s, Vector3 e, Rgba32 c, float t = 1f,
            SizeMode m = SizeMode.ScreenPixels,
            PipelineTarget tg = PipelineTarget.All, byte l = 0, LineStyle style = LineStyle.Solid) { }
        public void DrawLineGradient(Vector3 s, Vector3 e, Rgba32 sc, Rgba32 ec, float t = 1f,
            SizeMode m = SizeMode.ScreenPixels,
            PipelineTarget tg = PipelineTarget.All, byte l = 0, LineStyle style = LineStyle.Solid) { }
        public void DrawSphere(Vector3 c, float r, Rgba32 col,
            float thickness = 0f, SizeMode sm2 = SizeMode.WorldMeters,
            PipelineTarget tg = PipelineTarget.All, byte l = 0,
            Rgba32 fillColor = default, LineStyle style = LineStyle.Solid) { }
        public void DrawArrow(Vector3 f, Vector3 t, Rgba32 c, float h = 1f, byte l = 0) { }
        public void DrawText(float x, float y, Fdp.Core.FixedString32 t, Rgba32 c,
            CoordinateSpace sp = CoordinateSpace.World, byte l = 0, float fontSizePx = 0f, float lineOffsetPx = 0f, GizmoTextStyle style = GizmoTextStyle.Plain) { }
        public void DrawTextLong(float x, float y, string t, Rgba32 c,
            CoordinateSpace sp = CoordinateSpace.World, byte l = 0, float fontSizePx = 0f, float lineOffsetPx = 0f, GizmoTextStyle style = GizmoTextStyle.Plain) { if (Keep) Texts.Add(t); }
        public void DrawEntityBadge(Entity e, Fdp.Core.FixedString32 rt,
            PipelineTarget tg = PipelineTarget.All) { }
        public void DrawEntityLocal(int a, Vector3 ls, Vector3 le,
            Rgba32 c, float t = 1f, byte l = 0) { }
        public void DrawEntityLocalInteractive(int a, Vector3 ls, Vector3 le,
            Rgba32 c, ushort sid, float t = 1f, byte l = 0) { }
    }
}
