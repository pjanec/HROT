using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Hrot.Presentation.Tests.Map3D;
using Hrot.ScenarioEditor.Gizmos;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ <c>CE-6641</c> (📄 docs/DESIGN_Building_Interiors.md §3j "5f", mockup A) — a door is clickable on the 2-D map: <see cref="DoorPickGizmo"/> emits ONE pick
/// segment on the door's leaf, identified by the door's network id (so a click selects it and a right-click opens its menu), along the wall when shut and
/// swung when open; a selected door's leaf is drawn again in the selection blue. 🔴 Red-proof (compiles): the segment emitted along the closed leaf whatever
/// the state ⇒ the open door's centre does not move ⇒ red.
/// </summary>
public sealed class DoorPickGizmoTests
{
    [Fact]
    public void CE6641_ADoor_IsPickedByItsLeaf_ShutOrOpen()
    {
        var terrain = Map3DTests.BtRange();
        using var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<DoorState>(); world.RegisterManagedComponent<TerrainObjectKey>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var def = terrain.Doors[0];
        var door = world.CreateEntity();
        world.AddComponent(door, new DoorState { State = TerrainDoorState.Closed });
        world.AddComponent(door, new TerrainObjectKey { Key = def.Key });
        world.AddComponent(door, new NetworkIdentity { Value = 1017 });
        var gizmo = new DoorPickGizmo();

        var shut = Picks(gizmo, world, door);
        var p = Assert.Single(shut.Picks);
        Assert.Equal(1017, p.BoxAnchorId);
        var (hinge, closedTip) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[0].Footprint);
        AssertNear((hinge + closedTip) * 0.5f, new Vector2(p.BoxCenterX, p.BoxCenterY));
        Assert.Empty(shut.Lines);   // not selected: the doors layer draws the leaf

        world.GetComponentRW<DoorState>(door).State = TerrainDoorState.Open;
        world.AddComponent(door, new Hrot.Map.Common.Components.SelectionState { IsSelected = true });
        var open = Picks(gizmo, world, door);
        var q = Assert.Single(open.Picks);
        AssertNear((hinge + DoorLeafGizmo.OpenTip(hinge, closedTip)) * 0.5f, new Vector2(q.BoxCenterX, q.BoxCenterY));
        Assert.Equal(DoorPickGizmo.SelectedColour, Assert.Single(open.Lines));
    }

    private static void AssertNear(Vector2 want, Vector2 got) => Assert.True(Vector2.Distance(want, got) < 0.01f, $"{want} vs {got}");

    private static Sink Picks(DoorPickGizmo gizmo, EntityRepository world, Entity door)
    {
        var sink = new Sink();
        gizmo.Draw(world, door, sink);
        return sink;
    }

    private sealed class Sink : IDebugDrawBuilder
    {
        public readonly List<DebugPrimitive> Picks = new();
        public readonly List<Rgba32> Lines = new();
        public void EmitRaw(in DebugPrimitive prim) => Picks.Add(prim);
        public void DrawContextMenuBinding(int networkId, string menuJson) { }
        public void DrawLine(Vector3 s, Vector3 e, Rgba32 c, float t = 1f, SizeMode m = SizeMode.ScreenPixels, PipelineTarget tg = PipelineTarget.All, byte l = 0, LineStyle style = LineStyle.Solid) => Lines.Add(c);
        public void DrawLineGradient(Vector3 s, Vector3 e, Rgba32 sc, Rgba32 ec, float t = 1f, SizeMode m = SizeMode.ScreenPixels, PipelineTarget tg = PipelineTarget.All, byte l = 0, LineStyle style = LineStyle.Solid) { }
        public void DrawSphere(Vector3 c, float r, Rgba32 col, float thickness = 0f, SizeMode sm2 = SizeMode.WorldMeters, PipelineTarget tg = PipelineTarget.All, byte l = 0, Rgba32 fillColor = default, LineStyle style = LineStyle.Solid) { }
        public void DrawArrow(Vector3 f, Vector3 t, Rgba32 c, float h = 1f, byte l = 0) { }
        public void DrawText(float x, float y, Fdp.Core.FixedString32 t, Rgba32 c, CoordinateSpace sp = CoordinateSpace.World, byte l = 0, float fontSizePx = 0f, float lineOffsetPx = 0f, GizmoTextStyle style = GizmoTextStyle.Plain) { }
        public void DrawTextLong(float x, float y, string t, Rgba32 c, CoordinateSpace sp = CoordinateSpace.World, byte l = 0, float fontSizePx = 0f, float lineOffsetPx = 0f, GizmoTextStyle style = GizmoTextStyle.Plain) { }
        public void DrawEntityBadge(Entity e, Fdp.Core.FixedString32 rt, PipelineTarget tg = PipelineTarget.All) { }
        public void DrawEntityLocal(int a, Vector3 ls, Vector3 le, Rgba32 c, float t = 1f, byte l = 0) { }
        public void DrawEntityLocalInteractive(int a, Vector3 ls, Vector3 le, Rgba32 c, ushort sid, float t = 1f, byte l = 0) { }
    }
}
