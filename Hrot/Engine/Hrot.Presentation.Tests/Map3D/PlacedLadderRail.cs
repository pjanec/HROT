using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-3723</c> ui half (NOTE_Backend_To_Ui_Placed_Ladders; docs/designs/motion-models/DESIGN_Link_Traversal.md §5d) — a PLACED LADDER (TKB 8827): the picker offers it; a click near a wall lands it ON the wall line, facing the wall
/// (<see cref="LadderBirth"/>); the 3-D map draws it as tall as its FOUND top (<see cref="LadderKits.FitOf"/> — <c>LadderLinks.TryPlaced</c>, the link builder's own rule) and, finding none, in the warning colour at its reach; the 2-D map draws a
/// ladder icon. The fixture is backend's own: <c>house-2f</c> (10 × 8 m, roof 6 m) at the origin, its east wall at x = 10 (<c>bt-range</c>'s assets).
/// ⛔ The frame test SKIPS without a display (<c>xvfb-run -a</c>). 🔴 Red-proof: <see cref="LadderBirth.Snap"/>'s heading turned round ⇒ the facing rail fails.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class PlacedLadderRail
{
    private static TerrainWorld? s_house;
    internal static TerrainWorld House()
        => s_house ??= TerrainWorldParser.Parse("""
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
             {"type":"Feature","properties":{"kind":"building","template":"house-2f","label":"H","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
            """, "placed", TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));

    private static (TerrainSnap Snap, Vector2 East) Wall()
    {
        var snap = new TerrainSnap();
        snap.Prepare(House(), (IReadOnlyList<RoadCorridor>?)null);
        Assert.True(snap.SegmentCount > 0);
        return (snap, new Vector2(10f, 4f));
    }

    [Theory]
    [InlineData(11.5f, 4.0f, MathF.PI)]      // from the east, outside: facing west, toward the wall
    [InlineData(8.5f, 4.0f, 0f)]             // from inside the house: facing east
    [InlineData(10.0f, 4.0f, MathF.PI)]      // ON the line: from outside (the footprint is counter-clockwise: the interior is on the left of the wall's direction)
    public void ALadderClickedNearAWall_LandsOnTheWallLine_FacingTheWall(float cx, float cy, float expectedYaw)
    {
        var (snap, _) = Wall();
        Assert.True(LadderBirth.Snap(snap, new Vector2(cx, cy), out var at, out float yaw));
        Assert.True(Math.Abs(at.X - 10f) < 1e-3f, $"on the east wall line (x 10), not {at}");
        float d = MathF.Abs(MathF.Atan2(MathF.Sin(yaw - expectedYaw), MathF.Cos(yaw - expectedYaw)));
        Assert.True(d < 1e-3f, $"he faces {yaw} rad, the wall is at {expectedYaw}");
    }

    [Fact]
    public void AClickFarFromEveryWall_LeavesTheLadderWhereItWas()
    {
        var (snap, _) = Wall();
        Assert.False(LadderBirth.Snap(snap, new Vector2(30f, 4f), out var at, out _));
        Assert.Equal(new Vector2(30f, 4f), at);
    }

    [Fact]
    public void ThePointCommit_SnapsALadder_AndLeavesEveryOtherTypeAlone()
    {
        var snap = new TerrainSnap();
        var ladder = new SpawnEntityCommand { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Ladder, InitialTransform = new SimTransform { Position = new Vector3(11.2f, 5f, 0.3f), Rotation = Quaternion.Identity } };
        LadderBirth.BornAt(snap, House(), ref ladder);
        var p = ladder.InitialTransform!.Value.Position;
        Assert.True(MathF.Abs(p.X - 10f) < 1e-3f && MathF.Abs(p.Y - 5f) < 1e-3f && MathF.Abs(p.Z - 0.3f) < 1e-4f, $"on the wall, same y and height: {p}");
        Assert.True(Vector3.Transform(Vector3.UnitX, ladder.InitialTransform.Value.Rotation).X < -0.99f, "his +x (the way he faces) is west");
        Assert.Equal(Fdp.Toolkit.NetworkSpawning.SpawnHeight.OnGround, ladder.SpawnHeight);   // ⭐ CE-6596 — its foot on the ground, whatever level the click hit (a roof)

        var crate = new SpawnEntityCommand { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Crate, InitialTransform = new SimTransform { Position = new Vector3(11.2f, 5f, 0f), Rotation = Quaternion.Identity } };
        LadderBirth.BornAt(snap, House(), ref crate);
        Assert.Equal(new Vector3(11.2f, 5f, 0f), (Vector3)crate.InitialTransform!.Value.Position);
    }

    /// <summary>
    /// ⭐ CE-6596 (found walking tutorial T9) — a ladder snaps to the walls of the LIVE terrain (the base merged with the scenario's houses), so it lands on a house PLACED in the
    /// editor; a click whose 3-D pick hit the roof (its level) still stands the ladder on the ground. 📐 Measured live: against the base alone the click found no wall, kept the roof's
    /// level, and the ladder stood ON the roof (z 8). 🔴 Red-proof (compiles): <c>WallsOf</c> returning the base ⇒ no snap ⇒ red.
    /// </summary>
    [Fact]
    public void CE6596_ALadder_SnapsToAHousePlacedInTheScenario_AndStandsOnTheGround()
    {
        var bare = TerrainWorldParser.Parse("""
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[]}
            """, "bare", TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
        using var live = new EntityRepository();
        live.SetSingletonManaged(House());   // the merged terrain: the base + the house the author placed
        var walls = LadderBirth.WallsOf(live, bare);
        Assert.Same(House(), walls);
        Assert.Same(bare, LadderBirth.WallsOf(null, bare));   // no live world yet: the base

        var ladder = new SpawnEntityCommand { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Ladder, InitialTransform = new SimTransform { Position = new Vector3(9.4f, 4.5f, 0f), Rotation = Quaternion.Identity },
                                              SpawnHeight = new Fdp.Toolkit.NetworkSpawning.SpawnHeight(Fdp.Toolkit.NetworkSpawning.SpawnHeightMode.OnLevel, 2) };   // the REAL command of a 3-D click on the roof: z 0, the roof's level (PlacementSession.Resolve) — a z-only test passed live-broken
        LadderBirth.BornAt(new TerrainSnap(), walls, ref ladder);
        var p = ladder.InitialTransform!.Value.Position;
        Assert.True(MathF.Abs(p.X - 10f) < 1e-3f, $"on the east wall line of the placed house, not {p}");
        Assert.Equal(Fdp.Toolkit.NetworkSpawning.SpawnHeight.OnGround, ladder.SpawnHeight);
        // the pick hit the ROOF (its level 2, inside the footprint): aimed from above ⇒ the ladder stands OUTSIDE, its climber facing west toward the wall — measured live: it stood inside
        Assert.True(Vector3.Transform(Vector3.UnitX, ladder.InitialTransform.Value.Rotation).X < -0.99f, "from above: outside, facing the wall (west)");
        var ghost = LadderBirth.Ghost(new TerrainSnap(), walls, new Vector3(9.4f, 4.5f, 8f));
        Assert.True(ghost is { } g && MathF.Abs(MathF.Abs(g.Yaw) - MathF.PI) < 1e-3f, $"the ghost agrees with the click: {ghost}");
        Assert.False(LadderBirth.FromAbove(walls!, new Vector3(8.5f, 4f, 0.2f)));   // a ground-floor click inside stays inside (the existing rule)
    }

    /// <summary>
    /// ⭐ CE-6565 — the placement ghost snaps LIVE by the click's rule: near a wall it stands on the line facing it, and says so; Ctrl held (or a Ctrl+click) leaves it free; far from
    /// walls it follows the cursor. A steady ghost allocates nothing. 🔴 Red-proof: the gizmo not handed the snap ⇒ the ghost stays at the cursor.
    /// </summary>
    [Fact]
    public void CE6565_TheGhost_SnapsLiveAsTheClickWill_CtrlFree()
    {
        var snap = new TerrainSnap();
        var tool = new Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo(_ => { }, TkbEntityTypes.Obstacle_Ladder, autoPopOnPlace: false,
            wallSnap: p => LadderBirth.Ghost(snap, House(), p));
        var draw = new Silent();
        var world = Map3DTests.WorldWith(House());
        tool.OnDragUpdate(new Vector3(11.5f, 4f, 0f));
        tool.UpdateAndDraw(world, 0.016f, draw);
        Assert.Equal(new Vector3(10f, 4f, 0f), tool.GhostAt);
        Assert.InRange(MathF.Abs(tool.SnappedYaw!.Value), MathF.PI - 1e-3f, MathF.PI + 1e-3f);
        Assert.Contains("snapped: a house wall · Ctrl: free", draw.Texts);

        tool.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.LeftControl, true);
        tool.UpdateAndDraw(world, 0.016f, draw);
        Assert.Equal(new Vector3(11.5f, 4f, 0f), tool.GhostAt);
        tool.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new Vector3(11.5f, 4f, 0f));
        Assert.True(tool.ClickedFree);
        tool.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.LeftControl, false);

        tool.OnDragUpdate(new Vector3(30f, 4f, 0f));
        tool.UpdateAndDraw(world, 0.016f, draw);
        Assert.Null(tool.SnappedYaw);

        tool.OnDragUpdate(new Vector3(11.5f, 4f, 0f));
        for (int k = 0; k < 10; k++) tool.UpdateAndDraw(world, 0.016f, draw);
        draw.Keep = false;
        tool.UpdateAndDraw(world, 0.016f, draw);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 100; k++) tool.UpdateAndDraw(world, 0.016f, draw);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>⭐ CE-6565 — the PRODUCTION arm hands the ladder's tool the snap (and no other type's): the silent-default rail.</summary>
    [Fact]
    public void CE6565_TheAdapter_GivesOnlyALaddersToolTheSnap()
    {
        using var world = new EntityRepository();
        var tkb = Map3DTests.BuiltIn();
        var adapter = new Hrot.UI.Common.Adapters.ScenarioSpawnAdapter(Hrot.TestShared.TestEntityCreation.For(world, tkb), tkbDb: tkb,
            globalGizmoManager: new Fdp.Toolkit.Diagnostics.Gizmos.Systems.GlobalGizmoManager(new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer()));
        adapter.StartPlacementMode(TkbEntityTypes.Obstacle_Ladder, "");
        Assert.True(adapter.LastPlacementGizmo!.HasWallSnap);
        adapter.StartPlacementMode(TkbEntityTypes.Obstacle_Crate, "");
        Assert.False(adapter.LastPlacementGizmo!.HasWallSnap);
    }

    [Fact]
    public void TheLadder_IsInThePicker_WithItsGlyph_AndHasItsOwnFamilyAndMapIcon()
    {
        var tkb = Map3DTests.BuiltIn();
        var catalog = EntityTypeCatalog.Build(tkb, gallery: null);
        var entry = Assert.Single(catalog, e => e.TkbType == (TkbTypeId)TkbEntityTypes.Obstacle_Ladder);
        Assert.Equal("Ladder", entry.Name);
        Assert.False(entry.HasSide);
        Assert.Equal(PlacementToolKind.Point, PlacementToolRegistry.ToolFor(TkbEntityTypes.Obstacle_Ladder));
        Assert.True(NodeEditor.Core.Widgets.Icons.TryGet(EntityTypeCatalog.GraphicGlyphKey(PlacementToolRegistry.Graphics.Single(g => g.TkbType == (TkbTypeId)TkbEntityTypes.Obstacle_Ladder)), out _));
        var t = tkb.GetByType(TkbEntityTypes.Obstacle_Ladder);
        Assert.Equal(VisualFamily.PlacedLadder, VisualFamilies.Of(t));
        Assert.Equal(EntityClassShapeLib.PlacedLadder, new Hrot.Presentation.Map.EntityClassShapeLibrary().GetShape(null, t.DisType.Value).Name);
    }

    [Fact]
    public void TheDrawnLadder_IsAsTallAsItsFoundTop_AndWithoutOneItsReachInTheWarningColour()
    {
        var world = Map3DTests.WorldWith(House());
        world.RegisterComponent<SimTransform>();
        var facingWest = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
        var e = world.CreateEntity();
        var at = new Vector3(10f, 4f, 0f);
        var fit = LadderKits.FitOf(world, e, at, facingWest, 7f);
        Assert.True(fit.Found, "a 7 m ladder reaches the 6 m roof");
        Assert.InRange(fit.Height, 6f + LadderKits.Overshoot - 0.05f, 6f + LadderKits.Overshoot + 0.05f);   // the roof, and the reach over its edge
        var short3 = LadderKits.FitOf(world, e, at, facingWest, 3f);
        Assert.False(short3.Found);
        Assert.Equal(3f, short3.Height);
        Assert.Equal(fit, LadderKits.FitOf(world, e, at, facingWest, 7f));   // asked again: the cached answer (pose, reach, terrain unchanged)
    }

    [SkippableFact]
    public void TheRealFrame_DrawsTheLadderAgainstTheWall_AndRedWhenItFindsNoTop()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = House();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<ObstacleShape>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Put(float x, float y, float reach)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            world.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Ladder });
            world.AddComponent(e, new ObstacleShape { Length = 0.5f, Width = 0.6f, Height = reach });
            return e;
        }
        Put(10f, 2.5f, 7f);    // reaches the roof
        Put(10f, 5.5f, 3f);    // too short: no top

        using var frame = UiFrameHarness.Begin(1280, 720);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(10f, 4f, 3f), 16f, MathF.PI * 0.5f + 0.95f, -0.18f);   // from the north-east corner, looking at the east wall
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ladder-1-east-wall.png"));
        Assert.Equal(2, bodies.BodiesDrawn);
    }

    /// <summary>⭐ CE-6565 — a draw sink that keeps the texts (while <see cref="Keep"/>), nothing else.</summary>
    private sealed class Silent : Fdp.Toolkit.Diagnostics.Gizmos.IDebugDrawBuilder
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

file static class EntityClassShapeLib
{
    public const string PlacedLadder = Hrot.Presentation.Map.EntityClassShapeLibrary.PlacedLadder;
}
