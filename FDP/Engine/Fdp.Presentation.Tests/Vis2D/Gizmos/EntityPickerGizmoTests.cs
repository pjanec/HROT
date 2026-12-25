using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Gizmos;
using Moq;
using Xunit;

namespace Fdp.Toolkit.Vis2D.Tests.Gizmos;

/// <summary>
/// Unit tests for <see cref="EntityPickerGizmo"/> crosshair rendering color logic.
/// </summary>
public class EntityPickerGizmoTests
{
    private static EntityPickerGizmo CreateGizmo(bool hoveredValid = false)
    {
        var filter = new Mock<IEntityFilter>();
        filter.Setup(f => f.IsMatch(It.IsAny<Entity>())).Returns(hoveredValid);

        var gizmo = new EntityPickerGizmo(
            hitTest:     _ => Entity.Null,
            filter:      filter.Object,
            onPicked:    _ => { },
            onCancelled: () => { },
            onRemove:    () => { });

        return gizmo;
    }

    // ⭐ CE-1065 — the crosshair is HALF the size it was (user, 2026-10-14: "make … the entity picker gizmo 2 times smaller"):
    //   arms reach 6 m from the cursor (were 12), the centre circle is 2 m (was 4); the line width stays in pixels.
    [Fact]
    public void CE1065_TheCrosshair_IsHalfTheOldSize()
    {
        var gizmo = CreateGizmo();
        var buffer = new DebugPrimitiveBuffer();
        gizmo.UpdateAndDraw(new Moq.Mock<ISimulationView>().Object, 0f, buffer);
        float reach = 0f, circle = -1f;
        foreach (var p in buffer.GetFrame())
        {
            if (p.Shape == DebugPrimitiveShape.Sphere) circle = p.SphereRadius;
            if (p.Shape == DebugPrimitiveShape.Line)
                reach = MathF.Max(reach, MathF.Max(MathF.Abs(p.LineStart.X), MathF.Max(MathF.Abs(p.LineEnd.X), MathF.Max(MathF.Abs(p.LineStart.Y), MathF.Abs(p.LineEnd.Y)))));
        }
        Assert.Equal(3f, reach, 3);   // CE-1337 — halved again
        Assert.Equal(1f, circle);
    }

    [Fact]
    public void UpdateAndDraw_NoHoveredEntity_DrawsAmberCrosshair()
    {
        // hoveredValid = false -> no valid pick target under cursor.
        var gizmo = CreateGizmo(hoveredValid: false);
        var draw  = new Mock<IDebugDrawBuilder>();

        gizmo.UpdateAndDraw(new Moq.Mock<ISimulationView>().Object, 0f, draw.Object);

        Assert.NotNull(gizmo.TestHook_LastDrawColor);
        var color = gizmo.TestHook_LastDrawColor!.Value;
        Assert.Equal(255, color.R);
        Assert.Equal(161, color.G);
        Assert.Equal(0,   color.B);
        Assert.Equal(255, color.A);
    }

    [Fact]
    public void UpdateAndDraw_HoveredEntityValid_DrawsRedCrosshair()
    {
        // Use TestHook_ForceHoveredValid to simulate a valid entity under the cursor.
        var gizmo = CreateGizmo(hoveredValid: false);
        gizmo.TestHook_ForceHoveredValid = true;

        var draw = new Mock<IDebugDrawBuilder>();
        gizmo.UpdateAndDraw(new Moq.Mock<ISimulationView>().Object, 0f, draw.Object);

        Assert.NotNull(gizmo.TestHook_LastDrawColor);
        var color = gizmo.TestHook_LastDrawColor!.Value;
        Assert.Equal(255, color.R);
        Assert.Equal(0,   color.G);
        Assert.Equal(0,   color.B);
        Assert.Equal(255, color.A);
    }

    // ⭐ CE-6642 (ui; found walking tutorial T32) — a left release picks the unit UNDER THE CLICK, though no hover (drag update) came first:
    //   the map sends no GizmoDragUpdateEvent for a plain hover, so the old gizmo read a never-set hover and every map pick did nothing.
    [Fact]
    public void CE6642_ALeftRelease_PicksTheUnitUnderTheClick_WithNoHoverBefore()
    {
        var unit = new Entity(7, 1);
        var filter = new Mock<IEntityFilter>();
        filter.Setup(f => f.IsMatch(unit)).Returns(true);
        Entity picked = Entity.Null;
        bool removed = false;
        var gizmo = new EntityPickerGizmo(
            hitTest:     pos => System.Numerics.Vector2.Distance(pos, new System.Numerics.Vector2(84f, 100f)) < 1f ? unit : Entity.Null,
            filter:      filter.Object,
            onPicked:    e => picked = e,
            onCancelled: () => { },
            onRemove:    () => removed = true);

        gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, isPressed: true,  new System.Numerics.Vector3(84f, 100f, 0f));
        gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, isPressed: false, new System.Numerics.Vector3(84f, 100f, 0f));

        Assert.Equal(unit, picked);
        Assert.True(removed);
    }

    // ⭐ CE-6642 — and the release position wins over a stale hover: hovered the unit, released on empty ground ⇒ nothing is picked.
    [Fact]
    public void CE6642_ARelease_OnEmptyGround_PicksNothing_ThoughTheLastHoverWasAUnit()
    {
        var unit = new Entity(7, 1);
        var filter = new Mock<IEntityFilter>();
        filter.Setup(f => f.IsMatch(unit)).Returns(true);
        Entity picked = Entity.Null;
        var gizmo = new EntityPickerGizmo(
            hitTest:     pos => System.Numerics.Vector2.Distance(pos, new System.Numerics.Vector2(84f, 100f)) < 1f ? unit : Entity.Null,
            filter:      filter.Object,
            onPicked:    e => picked = e,
            onCancelled: () => { },
            onRemove:    () => { });

        gizmo.OnDragUpdate(new System.Numerics.Vector3(84f, 100f, 0f));
        gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, isPressed: false, new System.Numerics.Vector3(140f, 20f, 0f));

        Assert.True(picked.IsNull);
    }
}
