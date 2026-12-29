using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Hrot.Map.Common.Components;

namespace Hrot.Traffic;

/// <summary>
/// ⭐⭐ <c>CE-13320</c> (PD-5; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.2) — NO TRAFFIC INSIDE A POLICE CORDON:
/// every SUMO edge that enters a live cordon's outer ring is closed, so SUMO reroutes round the incident instead of driving into it.
///
/// <para>⭐ <b>One writer.</b> This is an <see cref="IRoadClosureSource"/> handed to <see cref="BridgeClosureSystem"/>, which owns the published
/// closed set and pushes the union of every source. ⛔ It never calls <c>TrafficRuntime.SetClosedEdges</c> itself (that REPLACES the set) —
/// CE-13298, `Ground_Patches §10`.</para>
///
/// <para>⭐ <b>It reads the cordon as DATA</b> — <see cref="CordonState"/>, which the police commander's <c>SecureScene</c> writes on its own
/// entity. ⛔ It never talks to the behaviour, so the closure and the cordon cannot drift apart; and the cordon's geometry (<c>Scene</c>,
/// <c>Outer</c>) is set the moment the behaviour starts, so the roads close while the men are still walking to their posts — which is what a
/// real cordon does.</para>
///
/// <para>⚠ An edge is closed WHOLE (SUMO's unit is the edge): an edge is closed when any point of any of its lanes lies inside the ring.</para>
/// </summary>
public sealed class CordonClosureSource : IRoadClosureSource
{
    private int _version;
    private ulong _signature;

    /// <inheritdoc/>
    public int Version => _version;

    /// <summary>⭐ Recomputes <see cref="Version"/> from the live cordons; call it once a frame before the writer reads it.</summary>
    public void Refresh(EntityRepository repo)
    {
        ulong next = Signature(repo);
        if (next == _signature) return;
        _signature = next;
        _version++;
    }

    /// <summary>A hash of every live cordon's centre and radius — unchanged ⇒ the writer need not recompute.</summary>
    private static ulong Signature(EntityRepository repo)
    {
        ulong h = 1469598103934665603UL;
        if (!repo.IsComponentTypeRegistered<CordonState>()) return h;
        foreach (var e in repo.Query().With<CordonState>().Build())
        {
            ref readonly var c = ref repo.GetComponentRO<CordonState>(e);
            if (c.Outer <= 0f) continue;
            h = Mix(h, BitConverter.SingleToUInt32Bits(c.Scene.X));
            h = Mix(h, BitConverter.SingleToUInt32Bits(c.Scene.Y));
            h = Mix(h, BitConverter.SingleToUInt32Bits(c.Outer));
        }
        return h;
    }

    private static ulong Mix(ulong h, uint v)
    {
        h ^= v;
        return h * 1099511628211UL;
    }

    /// <inheritdoc/>
    public void AddClosedEdges(EntityRepository repo, TrafficNetCache? net, List<string> into)
    {
        if (net == null || !repo.IsComponentTypeRegistered<CordonState>()) return;

        // the live cordons, as (centre, radius²) — at most a handful; a stackalloc, so the per-frame path allocates nothing
        Span<Vector3> rings = stackalloc Vector3[MaxCordons];
        int count = 0;
        foreach (var e in repo.Query().With<CordonState>().Build())
        {
            if (count >= MaxCordons) break;
            ref readonly var c = ref repo.GetComponentRO<CordonState>(e);
            if (c.Outer <= 0f) continue;
            rings[count++] = new Vector3(c.Scene.X, c.Scene.Y, c.Outer * c.Outer);
        }
        if (count == 0) return;

        var toLocal = net.Placement.ToLocal;
        foreach (var edge in net.Model.Edges)
        {
            if (edge.Lanes.Count == 0 || edge.Id.StartsWith(':')) continue;   // ⛔ ':' is a junction's internal link, never closed on its own
            if (Enters(edge, toLocal, rings[..count])) into.Add(edge.Id);
        }
    }

    /// <summary>At most this many cordons are judged in one frame — more than any incident needs, and it bounds the per-frame work.</summary>
    public const int MaxCordons = 8;

    /// <summary>Does any point of any lane of <paramref name="edge"/> lie inside one of the rings?</summary>
    private static bool Enters(Sim.Ingest.Edge edge, Func<double, double, (double X, double Y)> toLocal, ReadOnlySpan<Vector3> rings)
    {
        foreach (var lane in edge.Lanes)
            for (int i = 0; i < lane.Shape.Count; i++)
            {
                var (x, y) = toLocal(lane.Shape[i].X, lane.Shape[i].Y);
                for (int r = 0; r < rings.Length; r++)
                {
                    float dx = (float)x - rings[r].X, dy = (float)y - rings[r].Y;
                    if (dx * dx + dy * dy <= rings[r].Z) return true;
                }
            }
        return false;
    }
}
