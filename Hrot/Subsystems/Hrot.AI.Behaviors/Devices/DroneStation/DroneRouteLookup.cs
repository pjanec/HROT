using System;
using System.Text.Json;
using Fdp.Core;
using Hrot.Map.Common.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Behavior.Components;
using Hrot.AI.Behaviors.Brains.Objectives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.DroneStation
{
    /// <summary>
    /// ⭐ CE-2513 (DT-3, docs/designs/training/DESIGN_Drone_Operator_Training.md §8 D1, §9.2c DC-1 / DC-2 / DC-14) — which ROUTE the ground station's OSD shows for its drone: the drone's KIT
    /// SIBLING, the entity with a <see cref="RoutePlan"/> whose <see cref="MacroOrigin"/>'s instance is the drone's own (the kit macro inserts the drone, the pad, the route, the measures
    /// as siblings, so two kits at one site each pick their own); the corridor is the sibling <c>RouteAdherence</c> measure's AUTHORED <c>corridor</c> (the same params the judge resolves),
    /// <see cref="RouteAdherenceBehavior.DefaultCorridor"/> when it names none. A drone that belongs to no kit (a scenario-authored, mode-A course) has no route here ⇒ no chip, no marker.
    /// <para>⭐ One instance per projector, ONE lookup per drone (cached: the route entity and the corridor are found once — the scan allocates then, never in a steady frame); a drone with no
    /// route is searched again only every <see cref="RetryFrames"/> frames, so an absent route costs nothing per frame. 0 B steady.</para>
    /// </summary>
    public sealed class DroneRouteLookup
    {
        /// <summary>Frames between two searches for a drone that has no route (a kit is inserted a moment after the drone is possessed).</summary>
        public const int RetryFrames = 30;

        private Entity _drone = Entity.Null, _route = Entity.Null;
        private float _corridor = RouteAdherenceBehavior.DefaultCorridor;
        private long _nextSearch;
        private int _instance;

        /// <summary>The route and corridor of <paramref name="drone"/> in <paramref name="w"/>; false when it has none.</summary>
        public bool TryGet(EntityRepository w, Entity drone, long frame, out RoutePlan plan, out float corridor)
        {
            plan = null!; corridor = RouteAdherenceBehavior.DefaultCorridor;
            if (drone.IsNull) return false;
            if (!drone.Equals(_drone)) { _drone = drone; _route = Entity.Null; _corridor = RouteAdherenceBehavior.DefaultCorridor; _nextSearch = 0; _instance = 0; }
            int instanceNow = w.IsComponentTypeRegistered<MacroOrigin>() && w.HasComponent<MacroOrigin>(drone) ? w.GetComponentRO<MacroOrigin>(drone).Instance.NetworkId : 0;
            if (instanceNow != _instance) { _instance = instanceNow; _route = Entity.Null; _nextSearch = 0; }   // a drone that changed kit (a respawn on the same entity slot) is asked again
            if (!_route.IsNull && (!w.IsAlive(_route) || !w.HasManagedComponent<RoutePlan>(_route))) { _route = Entity.Null; _nextSearch = 0; }
            if (_route.IsNull)
            {
                if (frame < _nextSearch) return false;
                _nextSearch = frame + RetryFrames;
                Search(w, drone);
                if (_route.IsNull) return false;
            }
            plan = ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<RoutePlan>(_route)!;
            corridor = _corridor;
            return plan != null && plan.Waypoints.Count > 0;
        }

        /// <summary>The kit sibling's route and corridor (the scan; allocates — it runs on a miss only).</summary>
        private void Search(EntityRepository w, Entity drone)
        {
            if (!w.IsComponentTypeRegistered<MacroOrigin>() || !w.HasComponent<MacroOrigin>(drone) || !w.TryGetTable(typeof(RoutePlan), out _)) return;
            int instance = w.GetComponentRO<MacroOrigin>(drone).Instance.NetworkId;
            if (instance == 0) return;
            var route = Entity.Null;
            foreach (var e in w.Query().With<MacroOrigin>().WithManaged<RoutePlan>().Build())
                if (w.GetComponentRO<MacroOrigin>(e).Instance.NetworkId == instance) { route = e; break; }
            if (route.IsNull) return;
            _route = route;
            _corridor = AuthoredCorridor(w, instance);
        }

        /// <summary>The <c>corridor</c> the kit's <c>RouteAdherence</c> measure authored (its pending intent in edit mode, else its start record), the default when none.</summary>
        private static float AuthoredCorridor(EntityRepository w, int instance)
        {
            bool intents = w.TryGetTable(typeof(UnitIntent), out _), records = w.TryGetTable(typeof(BehaviorStartRecord), out _);
            foreach (var e in w.Query().With<MacroOrigin>().Build())
            {
                if (w.GetComponentRO<MacroOrigin>(e).Instance.NetworkId != instance) continue;
                string? name = null, json = null;
                if (intents && w.HasManagedComponent<UnitIntent>(e)
                    && ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<UnitIntent>(e)?.Behavior is { Clear: false } pending) { name = pending.Name; json = pending.Params; }
                else if (records && w.HasManagedComponent<BehaviorStartRecord>(e)
                    && ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<BehaviorStartRecord>(e) is { } rec) { name = rec.BehaviorName; json = rec.JsonParams; }
                if (name != BehaviorNames.RouteAdherence || string.IsNullOrWhiteSpace(json)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("corridor", out var c)
                        && c.ValueKind == JsonValueKind.Number && c.TryGetSingle(out float v) && v > 0f) return v;
                }
                catch (JsonException) { /* an unreadable authored param: the default, as the judge's Resolve */ }
            }
            return RouteAdherenceBehavior.DefaultCorridor;
        }
    }
}
