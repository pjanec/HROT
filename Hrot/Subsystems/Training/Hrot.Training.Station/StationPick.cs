using System;
using System.Collections.Generic;
using Hrot.Training.Contracts;

namespace Hrot.Training.Station;

/// <summary>
/// ⭐ CE-4814 S-1 (DESIGN_Trainee_Training_And_Assessment §19a.5 ST-2) — which desk the idle Start surface's <i>Self-training…</i> button binds to seat 1: the <c>selfTraining</c>, non-cabin station whose
/// <c>node</c> is this editor's node name, else the FIRST such station (desk-01). Pure, so a rail decides it without an editor. No chooser.
/// </summary>
public static class StationPick
{
    public static StationRow? Desk(IReadOnlyList<StationRow>? stations, string? nodeName)
    {
        if (stations is null) return null;
        StationRow? first = null;
        for (int i = 0; i < stations.Count; i++)
        {
            var s = stations[i];
            if (s.IsCabin || !s.Active || !OffersSelfTraining(s)) continue;
            if (nodeName is { Length: > 0 } && string.Equals(s.Node, nodeName, StringComparison.Ordinal)) return s;
            first ??= s;
        }
        return first;
    }

    private static bool OffersSelfTraining(StationRow s)
    {
        if (s.Modes is null) return false;
        for (int i = 0; i < s.Modes.Length; i++) if (s.Modes[i] == CheckInMode.SelfTraining) return true;
        return false;
    }
}
