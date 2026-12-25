using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Terrain;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ <c>CE-6624</c> (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.13 TE-4…TE-6; mockup panel 3; found walking tutorial T17) — the Unit form's
/// TRACK section for a car on a track (a lift car, a train car): what it is (read-only, from its <see cref="Track"/> and its coupling) and, for a train car, the
/// <i>Coupled behind</i> list — <see cref="CoupleBehind"/> writes the ONE attribute (<see cref="AttributeIds.TrackCoupleTo"/>, applied on the owner by
/// <see cref="FormAttributes.WriteTrackCouple"/>, which measures the gap there), <see cref="Uncouple"/> removes the coupling (<see cref="EditOp.RemoveComponent"/>).
/// ⛔ Hot path (CLAUDE.md): the rows are read every frame — their texts are cached by value (a new string only when a value first appears), never built per frame.
/// </summary>
public static class TrackCars
{
    /// <summary>A car on a track.</summary>
    public static bool Is(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<Track>() && w.HasComponent<Track>(e);

    /// <summary>A car on a PATH track (a train car).</summary>
    public static bool IsPath(EntityRepository w, Entity e) => FormAttributes.IsPathCar(w, e);

    /// <summary>A train car coupled behind another.</summary>
    public static bool IsCoupled(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<TrackCoupling>() && w.HasComponent<TrackCoupling>(e);

    // the texts, cached by value (first sight allocates, then 0 B)
    private static readonly Dictionary<(TrackKind, float), FixedString64> KindTexts = new();
    private static readonly Dictionary<(float, float), FixedString64> SpeedTexts = new();
    private static readonly Dictionary<int, FixedString64> RouteTexts = new();
    private static readonly Dictionary<int, string> BehindWords = new();
    private static readonly FixedString64 UnknownCar = new("(a car not on this node)");
    private static readonly FixedString64 FollowsText = new("follows the car in front (its own route is not used)");

    /// <summary>"Lift — called, stops at each landing" / "Train — runs its route, 12 s at each station".</summary>
    public static FixedString64 KindText(EntityRepository w, Entity e)
    {
        ref readonly var t = ref w.GetComponentRO<Track>(e);
        var key = (t.Kind, t.Dwell);
        if (KindTexts.TryGetValue(key, out var text)) return text;
        string s = t.Kind == TrackKind.Vertical
            ? "Lift — called; stops found at its landings"
            : t.Dwell > 0f ? "Train — runs its route, " + t.Dwell.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " s at each station"
                           : "Train — runs its route when called";
        return KindTexts[key] = new FixedString64(s);
    }

    /// <summary>"8 m/s · doors 2 s".</summary>
    public static FixedString64 SpeedText(EntityRepository w, Entity e)
    {
        ref readonly var t = ref w.GetComponentRO<Track>(e);
        var key = (t.Speed, t.DoorSeconds);
        if (SpeedTexts.TryGetValue(key, out var text)) return text;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return SpeedTexts[key] = new FixedString64(t.Speed.ToString("0.#", inv) + " m/s · doors " + t.DoorSeconds.ToString("0.#", inv) + " s");
    }

    /// <summary>A coupled car: it follows the car in front. A lead car: its route's stations — edited with Edit Shape.</summary>
    public static FixedString64 RouteText(EntityRepository w, Entity e)
    {
        if (IsCoupled(w, e)) return FollowsText;
        int n = w.HasManagedComponent<Hrot.Map.Common.Components.EditablePolyline>(e)
            ? ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<Hrot.Map.Common.Components.EditablePolyline>(e).Points?.Count ?? 0 : 0;
        if (RouteTexts.TryGetValue(n, out var text)) return text;
        string s = n == 0 ? "no route — it will not move (Edit Shape cannot add one: place a new car)"
                 : n == 1 ? "1 station — it will not move; Edit Shape ▸ add a point"
                 : n + " stations — Edit Shape on the toolbar drags them";
        return RouteTexts[n] = new FixedString64(s);
    }

    /// <summary>One row when coupled: the gap ("8.6 m behind"), the car in front's name; the row's item is THIS car (Uncouple removes its coupling).</summary>
    public static void FillCoupled(EntityRepository w, Entity e, List<FormListItem> into)
    {
        if (!IsCoupled(w, e)) return;
        ref readonly var c = ref w.GetComponentRO<TrackCoupling>(e);
        int tenths = (int)MathF.Round(c.Behind * 10f);
        if (!BehindWords.TryGetValue(tenths, out var word))
            BehindWords[tenths] = word = (tenths / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m behind";
        var front = TrackCoupling.LeaderOf(w, c);
        var name = w.IsAlive(front) && w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(front) ? w.GetComponentRO<EntityInfo>(front).Name : UnknownCar;
        into.Add(new FormListItem(word, name, e));
    }

    /// <summary><i>Couple behind…</i>: the form's refusals said at once (the owner applies the same rule — <see cref="FormAttributes.WriteTrackCouple"/>), then the ONE write.</summary>
    public static string? CoupleBehind(EntityRepository w, Entity car, Entity front)
    {
        if (car == front) return "a car cannot couple behind itself";
        if (!IsPath(w, car)) return "only a train car couples";
        if (!IsPath(w, front)) return "it couples only behind another train car";
        if (IsCoupled(w, car)) return "already coupled — uncouple it first";
        if (FormAttributes.CouplingReaches(w, front, car)) return "that would close a loop of cars";
        int id = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(w, front);
        if (id <= 0) return "the car in front has no network id yet";
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(car, new EntityAttributeChange { AttributeId = AttributeIds.TrackCoupleTo, Value = AttributeValue.FromLong(id) }, "Couple behind"));
        return null;
    }

    /// <summary><i>Uncouple</i>: the car leads again (its own route).</summary>
    public static void Uncouple(EntityRepository w, Entity car)
        => Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.RemoveComponent(car, typeof(TrackCoupling), "Uncouple"));
}
