using System.Numerics;
using Fdp.Core;
using Hrot.Map.Common.Components;

namespace Hrot.Traffic;

/// <summary>
/// ⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — the traffic past a lane the police closed (<see cref="LaneClosure"/>), in two halves:
/// SUMO meets a GATE on the side that has no turn (<see cref="AddGates"/>) and is not told the bodies standing in the closed stretch (<see cref="Hides"/>), so the waved
/// side drives on; and such a car is DRAWN one lane to its left while it passes (<see cref="ShiftOf"/>). ⛔ Not SumoSharp's own overtaking (<c>lcOpposite</c>): it needs
/// <c>bidi</c> lanes, which no net of ours has.
/// </summary>
public static class LaneDetour
{
    /// <summary>At most this many closures are looked at in one frame.</summary>
    public const int Max = 8;
    /// <summary>A body this near the closed lane's line (m, sideways) stands IN that lane.</summary>
    public const float InLaneM = 1.9f;
    /// <summary>A car moves this far sideways per metre it drives, at most: it steers round, it never jumps.</summary>
    public const float SidewaysPerMetre = 0.5f;
    /// <summary>The gates' ids: synthetic and negative, below every static obstacle's and convoy gap's (<c>-(index · 64 + k)</c>).</summary>
    public const int GateId = -2_000_000_000;

    /// <summary>The live closures of <paramref name="world"/>; returns how many were written into <paramref name="into"/>. Allocates nothing.</summary>
    public static int Gather(EntityRepository world, Span<LaneClosure> into)
    {
        if (!world.IsComponentTypeRegistered<LaneClosure>()) return 0;
        int n = 0;
        foreach (var e in world.Query().With<LaneClosure>().Build())
        {
            if (n >= into.Length) break;
            ref readonly var c = ref world.GetComponentRO<LaneClosure>(e);
            if (c.Shift > 0f) into[n++] = c;
        }
        return n;
    }

    /// <summary>A body of ours standing in a closed stretch: SUMO is not told of it — the gate stands for it. A body beside the lane is told as ever.</summary>
    public static bool Hides(ReadOnlySpan<LaneClosure> closures, Vector2 at)
    {
        foreach (ref readonly var c in closures)
        {
            c.Place(at, out float along, out float left, out float length);
            if (along >= 0f && along <= length && MathF.Abs(left) <= InLaneM) return true;
        }
        return false;
    }

    /// <summary>One of our VEHICLES is in the oncoming lane beside a closed stretch (an ambulance backing in): nobody is let past it.</summary>
    public static bool Blocks(in LaneClosure c, Vector2 at)
    {
        c.Place(at, out float along, out float left, out float length);
        return along >= 0f && along <= length && left > InLaneM && left <= c.Shift + InLaneM;
    }

    /// <summary>The gates of the sides without a turn: a body at rest across the closed lane where it begins, and across the oncoming lane where that side would come in.</summary>
    public static void AddGates(ReadOnlySpan<LaneClosure> closures, ReadOnlySpan<bool> blocked, SumoNetPlacement placement, List<TrafficBody> into)
    {
        for (int i = 0; i < closures.Length; i++)
        {
            ref readonly var c = ref closures[i];
            var from = new Vector2((float)c.From.X, (float)c.From.Y);
            var to = new Vector2((float)c.To.X, (float)c.To.Y);
            var way = Vector2.Normalize(to - from);
            var side = new Vector2(-way.Y, way.X) * c.Shift;
            if (c.Go != LaneClosure.ClosedSide || blocked[i]) Gate(from, GateId - 2 * i, placement, into);
            if (c.Go != LaneClosure.OncomingSide || blocked[i]) Gate(to + side, GateId - 2 * i - 1, placement, into);
        }
    }

    private static void Gate(Vector2 at, int id, SumoNetPlacement placement, List<TrafficBody> into)
    {
        var (x, y) = placement.ToNet(at.X, at.Y);
        into.Add(new TrafficBody(id, TrafficBodyKind.Vehicle, x, y, 0, 0, 1f, 2f));
    }

    /// <summary>How far left of its lane a car at <paramref name="at"/> heading <paramref name="yaw"/> has to be: the shift inside a closed stretch of ITS lane, 0 elsewhere.</summary>
    public static float ShiftOf(ReadOnlySpan<LaneClosure> closures, Vector2 at, float yaw)
    {
        foreach (ref readonly var c in closures)
        {
            c.Place(at, out float along, out float left, out float length);
            if (along < 0f || along > length || MathF.Abs(left) > InLaneM) continue;
            var way = new Vector2((float)(c.To.X - c.From.X), (float)(c.To.Y - c.From.Y));
            if (way.X * MathF.Cos(yaw) + way.Y * MathF.Sin(yaw) <= 0f) continue;   // the oncoming side: never moved
            // back in his own lane at the end of the stretch: the return begins where the sideways rate needs it
            return along > length - c.Shift / SidewaysPerMetre ? 0f : c.Shift;
        }
        return 0f;
    }
}
