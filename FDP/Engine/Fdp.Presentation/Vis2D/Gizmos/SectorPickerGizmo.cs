using System;
using System.Numerics;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;

namespace Fdp.Toolkit.Vis2D.Gizmos;

/// <summary>⭐ CE-4979 — a sector picked on the map: its left and right edges (compass degrees from the apex, clockwise) and its outer range (metres; 0 = none given).</summary>
public readonly record struct PickedSector(float Left, float Right, float MaxRange);

/// <summary>
/// ⭐ CE-4979 (walk 6 S-1; mockup docs/UX/defend-sector-visual.svg) — a SECTOR in one gesture, around a fixed apex (the order's Position): click 1 = the left edge,
/// click 2 = the right edge, each the compass bearing from the apex to the click; with <c>withRange</c> a third click = the outer range (its distance from the apex),
/// Enter = no range. The sector is drawn live from the first click on through <see cref="SectorArc"/> — the same arc the Sectors layer draws for the units.
/// Right-click / Escape cancels. The sibling of <see cref="SegmentPickerGizmo"/> (same crosshair, raw-input contract, remove-then-complete). Allocates nothing per frame.
/// </summary>
public sealed class SectorPickerGizmo : IEntityStatefulGizmo
{
    private const float CrosshairHalfSize = 3.5f, CrosshairThickness = 1.5f, CrosshairGapRadius = 1.25f;
    /// <summary>The live edge's length before a range is given (m).</summary>
    public const float LiveEdgeMetres = 60f;

    private static readonly Rgba32 Cursor = new(102, 191, 255, 255);
    /// <summary>The sector's amber (the mockup's; the Sectors layer colours each unit's own).</summary>
    public static readonly Rgba32 Amber = new(242, 192, 51, 255);

    private readonly Vector2 _apex;
    private readonly bool _withRange;
    private readonly Action<PickedSector> _onPicked;
    private readonly Action _onRemove;
    private readonly Action? _onCancelled;
    private Vector3 _cursorWorld;
    private float? _left, _right;

    /// <param name="apex">The sector's apex (the order's Position), map metres.</param>
    /// <param name="withRange">A third click gives the outer range.</param>
    /// <param name="onPicked">Fired with the sector on the last click (or Enter at the range step), after <paramref name="onRemove"/>.</param>
    /// <param name="onRemove">Unregisters the gizmo.</param>
    /// <param name="onCancelled">Fired on right-click / Escape, after <paramref name="onRemove"/>.</param>
    public SectorPickerGizmo(Vector2 apex, bool withRange, Action<PickedSector> onPicked, Action onRemove, Action? onCancelled = null)
    {
        _apex = apex;
        _withRange = withRange;
        _onPicked = onPicked ?? throw new ArgumentNullException(nameof(onPicked));
        _onRemove = onRemove ?? throw new ArgumentNullException(nameof(onRemove));
        _onCancelled = onCancelled;
    }

    /// <summary>The left edge, once clicked (rails).</summary>
    public float? Left => _left;
    /// <summary>The right edge, once clicked (rails).</summary>
    public float? Right => _right;
    /// <summary>Which click comes next: 1 the left edge, 2 the right edge, 3 the range (rails, the banner).</summary>
    public int Step => _left is null ? 1 : _right is null ? 2 : 3;

    public bool RequiresExclusiveFocus => true;
    /// <summary>TRUE, as <see cref="FdpLocationPickerGizmo.WantsRawInput"/> explains: the whole behaviour is in the raw handlers.</summary>
    public bool WantsRawInput => true;
    public bool IsFocused { get; private set; }
    public void SetFocus(bool isFocused) => IsFocused = isFocused;

    public void UpdateAndDraw(ISimulationView view, float deltaTime, IDebugDrawBuilder draw)
    {
        var pos = _cursorWorld;
        draw.DrawLine(new Vector3(pos.X - CrosshairHalfSize, pos.Y, 0f), new Vector3(pos.X - CrosshairGapRadius, pos.Y, 0f), Cursor, CrosshairThickness);
        draw.DrawLine(new Vector3(pos.X + CrosshairGapRadius, pos.Y, 0f), new Vector3(pos.X + CrosshairHalfSize, pos.Y, 0f), Cursor, CrosshairThickness);
        draw.DrawLine(new Vector3(pos.X, pos.Y - CrosshairHalfSize, 0f), new Vector3(pos.X, pos.Y - CrosshairGapRadius, 0f), Cursor, CrosshairThickness);
        draw.DrawLine(new Vector3(pos.X, pos.Y + CrosshairGapRadius, 0f), new Vector3(pos.X, pos.Y + CrosshairHalfSize, 0f), Cursor, CrosshairThickness);
        draw.DrawSphere(new Vector3(_apex.X, _apex.Y, 0f), CrosshairGapRadius, Amber);

        var cursor = new Vector2(pos.X, pos.Y);
        float toCursor = SectorArc.BearingTo(_apex, cursor);
        float reach = MathF.Max(Vector2.Distance(_apex, cursor), 1f);
        if (_left is not { } left)   // step 1: the edge under the cursor
        {
            var o = new Vector3(_apex.X, _apex.Y, 0f);
            draw.DrawLine(o, o + SectorArc.Dir(toCursor) * reach, Amber, 1.5f);
            return;
        }
        if (_right is not { } right)   // step 2: the sector from the left edge to the cursor
        {
            SectorArc.Draw(draw, _apex, left, toCursor, 0f, MathF.Max(reach, LiveEdgeMetres * 0.25f), Amber, 2f);
            return;
        }
        SectorArc.Draw(draw, _apex, left, right, 0f, reach, Amber, 2f);   // step 3: the outer range follows the cursor's distance
    }

    public void OnDragUpdate(Vector3 worldPos) => _cursorWorld = worldPos;

    public void OnMouseEvent(MapMouseButton button, bool isPressed, Vector3 worldPos)
    {
        if (button == MapMouseButton.Left && !isPressed)
        {
            var p = new Vector2(worldPos.X, worldPos.Y);
            float bearing = SectorArc.BearingTo(_apex, p);
            if (_left is null) { _left = bearing; return; }
            if (_right is null)
            {
                _right = bearing;
                if (!_withRange) Complete(0f);
                return;
            }
            Complete(Vector2.Distance(_apex, p));
        }
        else if (button == MapMouseButton.Right && isPressed)
            Cancel();
    }

    public void OnKeyEvent(MapKeyboardKey key, bool isPressed)
    {
        if (!isPressed) return;
        if (key == MapKeyboardKey.Escape) Cancel();
        else if (key == MapKeyboardKey.Enter && _left is not null && _right is not null) Complete(0f);   // the range step: no outer range
    }

    private void Complete(float range)
    {
        var picked = new PickedSector(_left!.Value, _right!.Value, range);
        _onRemove();   // remove FIRST, then complete — FdpLocationPickerGizmo's reason (the tool underneath is restored before anyone sees the result)
        _onPicked(picked);
    }

    private void Cancel()
    {
        _onRemove();
        _onCancelled?.Invoke();
    }

    public void OnInteractionStarted(GizmoPickToken token, Vector3 worldPos) { }
    public void OnCommit(Vector3 worldPos) { }
    public void OnCancel() { }
    public void OnMenuAction(int actionId) { }
    public void Dispose() { }
}
