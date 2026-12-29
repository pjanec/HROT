using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-2624</c> (R-2037, R-3151; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.3) — WHICH DOOR SHUTS A STATION'S BAY: the Garage door of the
    /// station's building (<see cref="StationSites.TryBuildingOf"/>, context slot 0 = the station) nearest its bay (<see cref="DroneHqs.BayPointOf"/>), answered as an ENTITY
    /// result — the door entity itself (<c>EqsResultIngressTranslator</c> maps it to the asker's entity on another node), its position the door's centre. One candidate.
    /// <para>Solved where the terrain is (the SimHost), so the brain never walks a terrain of its own to find it. Nothing to answer (no terrain, no building linked, no Garage
    /// door, or the door's entity not here) ⇒ 0 candidates; the station not on this node yet ⇒ −1 (the solver publishes nothing and the asker keeps waiting).</para>
    /// </summary>
    public sealed class BayDoorGenerator : IEqsGenerator
    {
        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            var station = sensor.ContextSlot0;
            if (station.IsNull || !repo.IsAlive(station) || !repo.HasComponent<SimTransform>(station)) return -1;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return 0;
            if (!StationSites.TryBuildingOf(repo, station, out int building)) return 0;
            var bay = DroneHqs.BayPointOf(repo, station);
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < terrain.Doors.Count; i++)
            {
                var def = terrain.Doors[i];
                if (def.Panel < 0 || def.Panel >= terrain.Panels.Count || terrain.Panels[def.Panel].Building != building || terrain.DoorKindOf(i) != TerrainDoorKind.Garage) continue;
                float d = Vector2.DistanceSquared(def.Center, new Vector2(bay.X, bay.Y));
                if (d < best) { best = d; nearest = i; }
            }
            if (nearest < 0) return 0;
            var door = TerrainObjects.Find(repo, terrain.Doors[nearest].Key);   // once per ask (the asker's sensor is destroyed on its answer), never per frame
            if (door.IsNull) return 0;
            var c = terrain.Doors[nearest].Center;
            candidates[0] = new EqsResult { EntityId = (long)door.PackedValue, PositionX = c.X, PositionY = c.Y, PositionZ = terrain.Doors[nearest].SillZ };
            return 1;
        }
    }

    /// <summary>⭐ <c>CE-2624</c> — THE STATION'S BAY DOOR: one entity result, the Garage door to shut after a vehicle is taken back (context slot 0 = the station).</summary>
    [EqsTemplate(AssetId)]
    public static class FindBayDoor
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e2624d1";
        public const uint BlueprintId = 0xD74B32A2u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new BayDoorGenerator(),
            MaxCandidates = 1,
        };
    }
}
