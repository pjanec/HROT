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

    /// <summary>⭐ CE-6592 (walking T15) — a drawn runway (its terrain label is the feature's guid) is named by its feature, not by the guid. 🔴 Red-proof: without the guid match the list reads the guid.</summary>
    [Fact]
    public void CE6592_ADrawnRunway_IsNamedByItsFeature_NotItsGuid()
    {
        using var w = World();
        w.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>(); w.RegisterComponent<EntityInfo>();
        var guid = Guid.NewGuid();
        var e = w.CreateEntity();
        w.AddComponent(e, new SimTransform { Position = new Vector3(600, 0, 0), Rotation = Quaternion.Identity });   // the middle of the line
        w.AddComponent(e, new Fdp.Toolkit.Scenario.EntityGuid { Value = guid });
        w.AddComponent(e, new EntityInfo { Name = new FixedString64("Runway 1") });
        var drawn = new TerrainRunway(guid.ToString(), new Vector3(0, 0, 0), new Vector3(1200, 0, 0), 45f);

        Assert.StartsWith("Runway 1 ·", HomeRunwayOps.Name(w, drawn));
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
        Assert.Equal(HomeRunwayOps.Of(R), born.Value.InitialComponents!.OfType<Fdp.Toolkit.Motion.HomeRunway>().Single());   // parked on R's pad ⇒ R is its home

        tool.OnKeyEvent(MapKeyboardKey.LeftControl, true);
        Click();
        Assert.Equal(near, new Vector2(born!.Value.InitialTransform!.Value.Position.X, born.Value.InitialTransform.Value.Position.Y));   // Ctrl: where clicked
        Assert.DoesNotContain(born.Value.InitialComponents ?? new(), c => c is Fdp.Toolkit.Motion.HomeRunway);   // not parked ⇒ none set
    }

    /// <summary>
    /// The Home runway write (<see cref="HomeRunwayOps"/>): canonical thresholds whichever end was drawn first, ONE undo step, "none" clears <c>IsSet</c>, and a scenario save / load keeps it.
    /// 🔴 Red-proof: the thresholds written as drawn (not through <c>RunwayClaimKey</c>) ⇒ the east end first.
    /// </summary>
    /// <summary>
    /// ⭐ CE-6630 (found walking tutorial T19) — a HELICOPTER takes a home too (Return to base fits it and needs one), and the home can be a CARRIER'S DECK: with a CVN-65 frame
    /// in the world the runways offered are the terrain's plus her flight deck's, and a home set on it is found again.
    /// 🔴 Red-proofs (compile): <c>Applies</c> without the rotorcraft arm ⇒ the helicopter refused; <c>Runways</c> = the terrain's alone ⇒ one runway ⇒ red.
    /// </summary>
    [Fact]
    public void CE6630_AHelicopter_TakesAHome_AndACarriersDeck_IsOffered()
    {
        var strip = new TerrainRunway("r", new Vector3(1200, 0, 0), Vector3.Zero, 45f);
        using var w = World();
        w.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>(); w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());
        var terrain = new TerrainWorld { Name = "t", BoundsMin = new Vector2(-9000), BoundsMax = new Vector2(9000), Runways = new[] { strip } };
        w.SetSingletonManaged(terrain);
        var helo = w.CreateEntity();
        w.AddComponent(helo, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Heli_UH60_DoorsOff });
        Assert.True(HomeRunwayOps.Applies(w, helo));
        Assert.Single(HomeRunwayOps.Runways(w, terrain));                       // no deck yet: the terrain's own
        var ship = w.CreateEntity();
        w.AddComponent(ship, new SimTransform { Position = new Vector3(3000, 500, 0), Rotation = Quaternion.Identity });
        w.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new Fdp.Core.FixedString32("cvn65-flight-deck") });
        var runways = HomeRunwayOps.Runways(w, terrain);
        Assert.Equal(2, runways.Count);
        var deck = runways[1];
        Assert.InRange(deck.A.Z, 19f, 20f);                                     // her flight deck, posed where she is
        var home = HomeRunwayOps.Of(deck);
        Assert.Same(deck, HomeRunwayOps.Find(terrain, in home, w));
        Assert.Null(HomeRunwayOps.Find(terrain, in home));                      // the terrain alone does not have it
    }

    [Fact]
    public void CE13144_TheHomeRunway_IsWrittenCanonical_NoneClearsIt_AndAReloadKeepsIt()
    {
        var east = new Vector3(1200, 0, 0);
        var drawnFromEast = new TerrainRunway("r", east, Vector3.Zero, 45f);
        using var w = World();
        w.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>(); w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); w.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());
        w.SetSingletonManaged(new TerrainWorld { Name = "t", BoundsMin = new Vector2(-9000), BoundsMax = new Vector2(9000), Runways = new[] { drawnFromEast } });
        var plane = w.CreateEntity();
        w.AddComponent(plane, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Jet_AttackA10 });
        w.AddComponent(plane, new Fdp.Toolkit.Scenario.EntityGuid(new Guid(13144, 0, 0, new byte[8])));
        var crate = w.CreateEntity();
        w.AddComponent(crate, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Crate });
        w.AddComponent(crate, new Fdp.Toolkit.Scenario.EntityGuid(new Guid(13144, 0, 1, new byte[8])));
        Assert.True(HomeRunwayOps.Applies(w, plane));
        Assert.False(HomeRunwayOps.Applies(w, crate));
        var rec = new Steps(); Fdp.Toolkit.Replication.Edits.EditSteps.Install(w, rec);

        Assert.True(HomeRunwayOps.Set(w, plane, HomeRunwayOps.Of(drawnFromEast)));
        var home = HomeRunwayOps.Read(w, plane);
        Assert.Equal((Vector3.Zero, east), (home.RunwayA, home.RunwayB));
        Assert.Equal(new[] { "begin Set home runway", "end" }, rec.Log);
        Assert.Same(drawnFromEast, HomeRunwayOps.Find(w.GetSingletonManaged<TerrainWorld>(), in home));
        Assert.Equal("r · 27/09 (1200 m)", HomeRunwayOps.Name(w, drawnFromEast));
        Assert.False(HomeRunwayOps.Set(w, plane, home));                       // unchanged: no step

        var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Test.Scenario").Build();
        var dom = serializer.Serialize(w, new Fdp.Toolkit.Scenario.ScenarioHeader("Test.Scenario"));
        using var fresh = new EntityRepository();
        fresh.RegisterComponent<SimTransform>(); fresh.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>(); fresh.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();
        fresh.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); fresh.RegisterComponent<TerrainFeature>();
        serializer.Deserialize(fresh, dom);
        var loaded = Entity.Null;
        foreach (var e in fresh.Query().With<Fdp.Toolkit.Motion.HomeRunway>().WithLifecycle(EntityLifecycle.All).Build()) loaded = e;
        Assert.Equal(home, fresh.GetComponentRO<Fdp.Toolkit.Motion.HomeRunway>(loaded));

        var born = w.CreateEntity();                                            // the spawn path's write of a birth component (the snap's)
        Fdp.Toolkit.NetworkSpawning.EntityComponentReflector.SetComponent(w, born, (object)HomeRunwayOps.Of(drawnFromEast));
        Assert.Equal(home, w.GetComponentRO<Fdp.Toolkit.Motion.HomeRunway>(born));

        Assert.True(HomeRunwayOps.Set(w, plane, default));                     // "none"
        Assert.False(HomeRunwayOps.Read(w, plane).IsSet);
    }

    private sealed class Steps : Fdp.Toolkit.Replication.Edits.IEditStepRecorder
    {
        public readonly List<string> Log = new();
        public void Begin(EntityRepository repo, string label) => Log.Add("begin " + label);
        public void End(EntityRepository repo) => Log.Add("end");
        public void Cancel(EntityRepository repo) => Log.Add("cancel");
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
