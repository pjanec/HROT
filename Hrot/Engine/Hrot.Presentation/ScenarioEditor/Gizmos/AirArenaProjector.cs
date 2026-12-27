using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Motion;
using Hrot.UI.Common.AddEntity;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ CE-4647 (AC-15 step 6) — the projector of the air lane's <see cref="AirArena"/>: the arena entity is no unit (<c>NotAUnit</c>), this draws it — the ONE drawing, <see cref="AirArenaGizmo.Draw"/> — (the handles are the armed Edit Shape tool's, <see cref="AirArenaHandleGizmo"/>). Reads the component and the ground
/// under its centre; allocates nothing.
/// </summary>
[GizmoProjector(typeof(SimTransform), typeof(AirArena), DrawsOffScreen = true)]
public sealed class AirArenaProjector : IStatelessGizmo
{
    [System.ThreadStatic] private static System.Numerics.Vector2[]? _ring;   // the pick ring's points, refilled per arena (no allocation a frame)

    public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository repo || !AirArenaOps.Is(repo, entity)) return;
        var shape = AirArenaOps.ShapeOf(repo.GetComponentRO<AirArena>(entity));
        float ground = Fdp.Toolkit.World.WorldQuery.Of(view)?.GroundHeightAt(shape.Centre.X, shape.Centre.Y) ?? 0f;
        AirArenaGizmo.Draw(draw, in shape, ground, selected: false);   // the handles belong to the armed Edit Shape tool (AirArenaHandleGizmo), as a polygon's vertices do
        // ⭐ CE-18080 — its ring is clickable, as a minefield's outline is: ⛔ without it nothing selected a placed arena (it is no unit: no symbol, no ORBAT row), so its form, its
        //   handles and Delete could never be reached
        var ring = _ring ??= new System.Numerics.Vector2[AirArenaGizmo.Segments];
        for (int i = 0; i < ring.Length; i++)
        {
            float t = i * System.MathF.Tau / ring.Length;
            ring[i] = new System.Numerics.Vector2(System.MathF.Cos(t), System.MathF.Sin(t)) * shape.Radius;
        }
        EntityPresentationGizmoShared.EmitPickSegments(draw, view, entity, ring, shape.Centre, isClosed: true);
    }
}
