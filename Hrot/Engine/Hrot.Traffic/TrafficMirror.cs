using Sim.Core;
using Sim.Replication;
using Sim.Viewer.Motion;
using Fdp.Core;

namespace Hrot.Traffic;

/// <summary>
/// One SUMO car as this node sees it this frame: terrain-local metres, Z up, HROT yaw (0 = east, counter-clockwise); its OWNER (the node
/// that sent it, N5), its network id (its SUMO vehicle id, N2; 0 when the sender named it otherwise), its TKB type (T1; 0 = not mapped)
/// and its colour (0xRRGGBB, 0 = none, T2).
/// </summary>
public readonly record struct TrafficCarPose(int Owner, VehicleHandle Handle, string Id, int NetworkId, TkbTypeId TkbType, uint Color,
                                             float X, float Y, float Z, float YawRad, float Length, float Width);

/// <summary>
/// ⭐ AQ93 R-4020 — the RECEIVING side of ONE sender's SUMO wire: every car dead-reckoned at one instant of the cluster clock, exactly the
/// way every SumoSharp viewer does it — <see cref="DrClock.ResolveAt"/> (the deterministic, clock-driven entry point) then the shared
/// <see cref="KinematicReconstructor"/> — and placed into terrain-local metres through the net's placement. One instance per sender: the
/// reconstructor keeps per-car state keyed by handle, and two senders' engines number their cars independently (R-4055).
/// </summary>
/// <remarks>
/// <para>⭐ The recipe is <c>Sim.IgBridge.IgBridgeSession.EmitVehicles</c>'s (SumoSharp): resolve at an instant held a PLAYOUT DELAY behind
/// the newest sample so the bracket interpolates, feed the reconstructor the real elapsed time per car, skip a car whose resolve is
/// unavailable this frame. ⭐ The wire is stamped in cluster time (N3), so every node resolves the SAME instant.</para>
/// <para>⭐ Heights are SUMO's (R-4025, E2): a lane's own Z — ⭐ plus our ground on a FLAT net (R-4030, E2b). ⛔ Main thread only.</para>
/// </remarks>
public sealed class TrafficMirror
{
    private readonly DrClock _clock = new();
    private readonly KinematicReconstructor _recon = new();
    private readonly Dictionary<VehicleHandle, double> _lastResolved = new();
    private readonly List<VehicleHandle> _gone = new();
    // ⭐ CE-13364 — a car passing a closed lane: where its lane put it last, and how far left of that it is drawn now (Everyday Calls §9)
    private readonly Dictionary<VehicleHandle, (float X, float Y, float Left)> _detour = new();
    private readonly SumoNetPlacement _placement;
    private readonly int _owner;

    /// <param name="owner">The node that sends this wire (N5): the owner of every car on it.</param>
    public TrafficMirror(SumoNetPlacement placement, int owner)
    {
        _placement = placement ?? throw new ArgumentNullException(nameof(placement));
        _owner = owner;
    }

    public int Owner => _owner;

    /// <summary>Resolves every live car on <paramref name="source"/> at cluster time <paramref name="time"/> and APPENDS it to
    /// <paramref name="into"/>. <paramref name="drape"/> (R-4030): a FLAT net's ground, added to the car's z.</summary>
    public void Resolve(IReplicationSource source, ILaneShapeSource lanes, double time, List<TrafficCarPose> into,
                        Func<float, float, float>? drape = null, ReadOnlySpan<Hrot.Map.Common.Components.LaneClosure> closures = default)
    {
        foreach (var kv in source.History)
        {
            var handle = kv.Key;
            var history = kv.Value;
            if (history.Count == 0 || !source.Dims.TryGetValue(handle, out var dims)) continue;   // not announced, or despawned
            if (time < history[0].TimestampSeconds) continue;                                    // not yet resolvable

            var resolved = _clock.ResolveAt(history, time, lanes);
            float dt = _lastResolved.TryGetValue(handle, out var last)
                ? (float)Math.Clamp(time - last, 1e-3, 0.5)
                : 1f / 60f;
            _lastResolved[handle] = time;

            var r = _recon.Resolve(handle, resolved, lanes, (dims.Length, dims.Width), dt);
            if (!r.Ok) continue;

            var (x, y) = _placement.ToLocal(r.CenterX, r.CenterY);
            // SumoSharp's heading is a COMPASS bearing (0 = north, clockwise: dx = sin h, dy = cos h); HROT yaw is 0 = east, CCW.
            float yaw = (float)(Math.PI / 2.0 - r.HeadingDeg * Math.PI / 180.0);
            if (closures.Length > 0 || _detour.Count > 0) Detour(handle, closures, ref x, ref y, ref yaw);
            source.Names.TryGetValue(handle, out var id);
            id ??= handle.Index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            int netId = int.TryParse(id, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;
            source.Tags.TryGetValue(handle, out var tag);
            into.Add(new TrafficCarPose(_owner, handle, id, netId, (Fdp.Core.TkbTypeId)(tag.ExternalType), tag.Color != 0 ? tag.Color : TrafficPaint.Of(id, tag.ExternalType),   // ⭐ CE-1457 (TC4)
                (float)x, (float)y, (float)r.Z + (drape?.Invoke((float)x, (float)y) ?? 0f), yaw, dims.Length, dims.Width));
        }

        // Forget cars SUMO no longer announces, so a recycled slot starts its own smoothing.
        _gone.Clear();
        foreach (var h in _lastResolved.Keys)
            if (!source.Dims.ContainsKey(h)) _gone.Add(h);
        foreach (var h in _gone) { _lastResolved.Remove(h); _detour.Remove(h); }
    }

    /// <summary>⭐ <c>CE-13364</c> — moves a car that passes a closed lane sideways, by at most <see cref="LaneDetour.SidewaysPerMetre"/> of the way it drove since the last
    /// frame, and turns it to match. A car with no detour, and one back in its lane, is untouched and not remembered.</summary>
    private void Detour(VehicleHandle handle, ReadOnlySpan<Hrot.Map.Common.Components.LaneClosure> closures, ref double x, ref double y, ref float yaw)
    {
        float want = LaneDetour.ShiftOf(closures, new System.Numerics.Vector2((float)x, (float)y), yaw);
        bool have = _detour.TryGetValue(handle, out var was);
        if (!have) { if (want == 0f) return; was = ((float)x, (float)y, 0f); }
        float drove = MathF.Sqrt(((float)x - was.X) * ((float)x - was.X) + ((float)y - was.Y) * ((float)y - was.Y));
        float step = drove * LaneDetour.SidewaysPerMetre;
        float left = was.Left + Math.Clamp(want - was.Left, -step, step);
        if (left == 0f && want == 0f) { _detour.Remove(handle); return; }
        _detour[handle] = ((float)x, (float)y, left);
        x += -MathF.Sin(yaw) * left; y += MathF.Cos(yaw) * left;
        if (drove > 1e-3f) yaw += MathF.Atan2(left - was.Left, drove);
    }
}
