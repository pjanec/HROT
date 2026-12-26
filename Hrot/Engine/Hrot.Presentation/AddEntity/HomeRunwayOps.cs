using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Terrain;
using Hrot.Common;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-13144</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §17) — the editor's ONE writer of a plane's <see cref="HomeRunway"/> (behaviors' CE-13141 component; saved, brain-local):
/// the Details pick and the pad-spot snap both write it here, with AF-18's canonical key (<see cref="RunwayClaimKey"/>).
/// </summary>
public static class HomeRunwayOps
{
    /// <summary>The pick's first row: no home runway is set.</summary>
    public const string None = "none (the one it starts at)";

    /// <summary>The component naming <paramref name="runway"/>: its two thresholds in the canonical order.</summary>
    public static HomeRunway Of(TerrainRunway runway)
    {
        RunwayClaimKey.Of(runway.A, runway.B, out var a, out var b);
        return new HomeRunway { RunwayA = a, RunwayB = b };
    }

    /// <summary>Does <paramref name="e"/>'s type take off and land on a runway, in a world that can hold a home runway?</summary>
    public static bool Applies(EntityRepository w, Entity e)
        => w.IsAlive(e) && w.IsComponentTypeRegistered<HomeRunway>()
           && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(w, e, out var t)
           && (RunwayChecks.UsesRunway(t, out _)
               || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.LocomotionDto>() is { Class: Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });   // ⭐ CE-6630 — a helicopter too: Return to base fits it and needs a home (found walking T19)

    /// <summary>⭐ CE-6630 (found walking tutorial T19) — the runways a home can name: the terrain's AND the framed ones (a carrier's flight deck, CE-14008), posed where
    /// their ships are now — the same list the air step and EQS read (<c>FramePoses.RunwaysWith</c>). The terrain's own list when there is no deck.</summary>
    public static IReadOnlyList<TerrainRunway> Runways(EntityRepository w, TerrainWorld terrain)
        => Fdp.Toolkit.Terrain.FramePoses.Of(w, terrain.FrameAssets).RunwaysWith(terrain.Runways);

    public static HomeRunway Read(EntityRepository w, Entity e) => w.HasComponent<HomeRunway>(e) ? w.GetComponentRO<HomeRunway>(e) : default;

    /// <summary>Writes the home runway as ONE undo step; <c>default</c> = none. False when nothing changed.</summary>
    public static bool Set(EntityRepository w, Entity e, HomeRunway value)
    {
        if (!Applies(w, e)) return false;
        var before = Read(w, e);
        if (before.RunwayA == value.RunwayA && before.RunwayB == value.RunwayB) return false;
        EditSteps.Run(w, e, "Set home runway", (sim, x) =>   // ⭐ CE-6599 — on the owning world (lost on the threaded editor before)
        {
            if (!sim.IsComponentTypeRegistered<HomeRunway>()) return;
            if (sim.HasComponent<HomeRunway>(x)) sim.GetComponentRW<HomeRunway>(x) = value;
            else sim.AddComponent(x, value);
        });
        return true;
    }

    /// <summary>The runway <paramref name="home"/> names among the terrain's, or null.</summary>
    public static TerrainRunway? Find(TerrainWorld? terrain, in HomeRunway home, EntityRepository? w = null)
    {
        if (terrain is null || !home.IsSet) return null;
        var runways = w is null ? terrain.Runways : Runways(w, terrain);   // ⭐ CE-6630 — a deck's runway too
        for (int i = 0; i < runways.Count; i++)
            if (runways[i].Matches(new Vector2(home.RunwayA.X, home.RunwayA.Y), new Vector2(home.RunwayB.X, home.RunwayB.Y))) return runways[i];
        return null;
    }

    /// <summary>A runway as the pick names it: "name · 09/27 (700 m)", the name the placed feature's (the terrain file's own runway keeps its label). Allocates — call it on a change.</summary>
    public static string Name(EntityRepository w, TerrainRunway r)
    {
        string name = r.Label;
        // ⭐ CE-6592 (walking T15) — a DRAWN runway's label is its feature's GUID, and its entity stands at the middle of the line (RunwayOf matches a threshold): match the guid first
        if (System.Guid.TryParse(r.Label, out var drawn) && w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && w.IsComponentTypeRegistered<EntityInfo>())
            foreach (var f in w.Query().With<Fdp.Toolkit.Scenario.EntityGuid>().With<EntityInfo>().Build())
                if (w.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(f).Value == drawn)
                    return Name(w.GetComponentRO<EntityInfo>(f).Name.ToString(), r);
        if (w.IsComponentTypeRegistered<TerrainFeature>() && w.IsComponentTypeRegistered<EntityInfo>())
            foreach (var f in w.Query().With<TerrainFeature>().With<EntityInfo>().Build())
                if (w.GetComponentRO<TerrainFeature>(f).Kind == TerrainFeature.Runway && ReferenceEquals(RunwayChecks.RunwayOf(w, f), r))
                { name = w.GetComponentRO<EntityInfo>(f).Name.ToString(); break; }
        return Name(name, r);
    }

    private static string Name(string name, TerrainRunway r)
        => $"{name} · {RunwayChecks.Designator(r, 0)}/{RunwayChecks.Designator(r, 1)} ({r.Length.ToString("0", CultureInfo.InvariantCulture)} m)";
}
