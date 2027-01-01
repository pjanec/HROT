using Hrot.Training.Station;
using System;
using System.Text.Json.Nodes;
using Fdp.Core;
using Hrot.Editor.DebugApi;
using Hrot.UI.Common.Map3D.Director;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ <c>CE-4042</c> (docs/DESIGN_Scenario_Regression.md §1) — the editor as the verifier's world: every member a delegate onto what the
    /// debug service ALREADY does for <c>GET /entities/{id}</c>, <c>/combat/shots</c>, <c>/combat/detonations</c> and
    /// <c>POST /entities/{id}/component</c>, so a check reads and edits exactly what an HTTP client would. ⚠ That service exists only when a
    /// debug port is set — <c>--verify</c> sets one; without it a verify run fails with that reason, never silently.
    /// </summary>
    internal sealed class EditorVerifyWorld : IVerifyWorld
    {
        private const string NoService = "the verifier reads the world through the debug service — set HROT_DEBUG_API_PORT (--verify sets one)";
        private readonly Func<EntityRepository?> _world;
        private readonly Func<int, string?> _behaviourName;
        private readonly Func<DebugApiService?> _service;
        private readonly Func<TrainingHostSlot?>? _trainingSlot;
        private readonly Func<Hrot.Training.Hosting.TrainingHost?>? _trainingHost;   // ⭐ CE-3525 — a host with no per-run slot (the CGF brain): its one training host
        private readonly Action? _resetSeats;
        private readonly Func<Hrot.Presentation.DebugApi.IClusterMasterControl?>? _master;
        private readonly Func<int, Hrot.UI.Common.Panels.IDebriefController?>? _debriefOf;   // ⭐ U-2 — the station adapter's debrief controller of station n (passed by the editor)
        public Hrot.UI.Common.Panels.IDebriefController? DebriefOf(int n) => _debriefOf?.Invoke(n);
        private readonly Func<bool>? _inReview;   // ⭐ U-4 — the editor's time facade's Mode == Review (the station's own source)

        public EditorVerifyWorld(Func<EntityRepository?> world, IShotWorld units, Func<int, string?> behaviourName, Func<DebugApiService?> service,
                                 Func<TrainingHostSlot?>? trainingSlot = null, Action? resetSeats = null, Func<Hrot.Presentation.DebugApi.IClusterMasterControl?>? master = null, Func<bool>? inReview = null, Func<int, Hrot.UI.Common.Panels.IDebriefController?>? debriefOf = null, Func<Hrot.Training.Hosting.TrainingHost?>? trainingHost = null, Func<CarKinem.Trajectory.TrajectoryPoolManager?>? trajectories = null, Func<System.Collections.Generic.IReadOnlyList<string>?>? closedEdges = null)
        {
            _closedEdges = closedEdges;
            _trajectories = trajectories;
            _trainingHost = trainingHost;
            _master = master; _inReview = inReview; _debriefOf = debriefOf;
            _trainingSlot = trainingSlot;
            _resetSeats = resetSeats;
            _world = world ?? throw new ArgumentNullException(nameof(world));
            Units = units ?? throw new ArgumentNullException(nameof(units));
            _behaviourName = behaviourName ?? throw new ArgumentNullException(nameof(behaviourName));
            _service = service ?? throw new ArgumentNullException(nameof(service));
        }

        public EntityRepository? World => _world();

        private readonly Func<CarKinem.Trajectory.TrajectoryPoolManager?>? _trajectories;

        /// <summary>⭐ CE-5130 — the editor's own trajectory pool: the whole path, where the recorded <c>PathTrace</c> keeps 32 points.</summary>
        public bool TryGetPath(int trajectoryId, System.Collections.Generic.List<System.Numerics.Vector2> into, out float length)
        {
            length = 0f;
            if (_trajectories?.Invoke() is not { } pool || !pool.TryGetTrajectory(trajectoryId, out var t) || !t.Waypoints.IsCreated) return false;
            for (int i = 0; i < t.Waypoints.Length; i++) into.Add(new System.Numerics.Vector2(t.Waypoints[i].Position.X, t.Waypoints[i].Position.Y));
            length = t.TotalLength;
            return true;
        }
        /// <summary>⭐ CE-4767 — the editor's own cluster master (its core, on its bus): the one issuer path of an <c>episode</c> do-row.</summary>
        public Hrot.Presentation.DebugApi.IClusterMasterControl? Master => _master?.Invoke();
        /// <summary>⭐ CE-4778 (TI-1; R-4305) — where TEST input enters, as a person's does: the presentation world A on a composed / threaded node, else the node's world; the shown world when there is no service.</summary>
        public EntityRepository? InputWorld => _service()?.InputWorld ?? _world();
        /// <summary>⭐ CE-4746 B-4 — S: the world the debug service's routes (<c>/world/hash</c>) read; the shown world when there is no service.</summary>
        public EntityRepository? SimWorld => _service()?.SimWorld ?? _world();
        public IShotWorld Units { get; }
        public string? BehaviourName(int hash) => _behaviourName(hash);

        private DebugApiService Service => _service() ?? throw new InvalidOperationException(NoService);

        public System.Collections.Generic.IReadOnlyList<(int Id, string Name)> Named() => VerifyWorldNames.Named(_world());

        public System.Collections.Generic.IReadOnlyList<int> OfType(long type) => VerifyWorldNames.OfType(_world(), type);

        public string? NameOfEntityIndex(int index) => VerifyWorldNames.NameOfEntityIndex(_world(), index);

        public int? KeyedUnit(string key) => VerifyWorldNames.Keyed(_world(), key);   // ⭐ CE-13290

        private readonly Func<System.Collections.Generic.IReadOnlyList<string>?>? _closedEdges;
        /// <summary>⭐ CE-13290 — the editor's own traffic runtime (it is its own traffic node).</summary>
        public System.Collections.Generic.IReadOnlyList<string>? ClosedEdges() => _closedEdges?.Invoke();
        public bool? TrafficEdge(string id) => _world() is { } w && Hrot.Traffic.TrafficNetCache.Of(w) is { } net ? net.Model.EdgesById.ContainsKey(id) : null;

        /// <summary>⭐ CE-1996 / TI-4 — through the debug service's <c>/ui</c> handlers (the routes an agent calls), on this frame's UI thread.</summary>
        public string? Ui(UiAction ui, int? unit) => Service.RunUiAction(ui, unit);

        public JsonObject? Components(int networkId) => Service.ReadShown(() => Service.DumpEntity(networkId))?["Components"] as JsonObject;   // ⭐ CE-3517 — A on a threaded node

        // ⭐ CE-3518 — shots / bursts / reports read A on a threaded node: their logs are forwarded S → A (ForwardedLogs, Threaded Presentation §13.2a)
        public JsonArray Figures() => Service.ReadShown(() => Service.GetShots(1, null, null))["figures"] as JsonArray ?? new JsonArray();   // ⭐ §24 EO-3 — the engagement rows ride the /combat/shots reply
        public JsonArray Flights() => Service.ReadShown(() => Service.GetShots(1, null, null))["flights"] as JsonArray ?? new JsonArray();   // ⭐ CE-2515 — the drones' sealed flight segments ride the /combat/shots reply

        /// <summary>⭐ CE-3525 (§11.6) — where the COMBAT log lives when it is not here: on a split cluster the rounds are resolved (and logged) on the muscle, so a live verify run reads <c>Shots</c> / <c>Blasts</c> from the muscle's HTTP (the cluster tier's own <c>ClusterVerifyWorld</c>); null = this node's own log.</summary>
        public IVerifyWorld? CombatSource { get; set; }

        public JsonArray Shots() => CombatSource is { } cs ? cs.Shots() : Service.ReadShown(() => Service.GetShots(int.MaxValue, null, null))["shots"] as JsonArray ?? new JsonArray();

        public JsonArray Blasts() => CombatSource is { } cs ? cs.Blasts() : Service.ReadShown(() => Service.GetDetonations(int.MaxValue))["detonations"] as JsonArray ?? new JsonArray();

        /// <summary>⭐ CE-4676 — the brain node's report log, as <c>GET /squad/reports</c> serves it.</summary>
        public bool CommanderHoldsClock() => Service.ReadShown(Service.AnyCommanderHoldsClock);

        public JsonArray Reports() => Service.ReadShown(() => Service.GetSquadReports(Fdp.Toolkit.Squad.Command.SquadReportLog.Capacity, null))["reports"] as JsonArray ?? new JsonArray();

        public string? SetComponent(int networkId, string component, JsonObject patch)
            => Service.EditEntityComponent(networkId, component, patch.DeepClone()).error;

        /// <summary>⭐ Living City S1 — through the debug service (the sim world's bus, as an operator's order).</summary>
        public string? Door(string building, string door, Fdp.Toolkit.Terrain.DoorVerb verb) => Service.SendDoorCommand(building, door, verb);

        public string? Beacon(int networkId, bool on) => Service.SwitchBeacon(networkId, on);

        /// <summary>⭐ CE-3494 F3 — the <c>POST /orders</c> service, one item.</summary>
        public string? Order(int networkId, JsonObject order)
        {
            var item = (JsonObject)order.DeepClone();
            item["networkId"] = networkId;
            var (result, error) = Service.PostOrders(new JsonObject { ["orders"] = new JsonArray(item) });
            if (error != null) return error;
            var r = (result?["results"] as JsonArray)?[0];
            return r?["accepted"]?.GetValue<bool>() == true ? null : (r?["detail"] ?? r?["refusal"])?.ToString() ?? "refused";
        }

        /// <summary>⭐ CE-2504 — the <c>POST /entities/{id}/malfunction</c> service (the instructor's request).</summary>
        public (Guid? RequestId, string? Error) Malfunction(int networkId, JsonObject body)
        {
            var (result, error) = Service.RequestMalfunction(networkId, body.DeepClone());
            if (error != null) return (null, error);
            return (Guid.TryParse(result?["requestId"]?.ToString(), out var id) ? id : null, null);
        }

        /// <summary>⭐ CE-2504 — the <c>GET /edits/{requestId}</c> service: the latest outcome this node knows.</summary>
        public (string Status, string Reason)? EditOutcome(Guid requestId)
        {
            var (result, _) = Service.GetEditOutcome(requestId.ToString());
            return result is null ? null : (result["status"]?.ToString() ?? "", result["reason"]?.ToString() ?? "");
        }

        /// <summary>⭐ CE-3494 F3 — the <c>POST /missions/{id}/resume</c> service (the command lands on the next step).</summary>
        public string? ResumePlan(int networkId) => Service.BeginResumeMission(networkId).error;

        /// <summary>⭐ CE-11061 — the <c>POST /entities/{id}/revive</c> service.</summary>
        public string? Revive(int networkId) => Service.ReviveEntity(networkId).error;
        public string? Report(int networkId, JsonObject body) => Service.PostEntityReport(networkId, body).error;

        /// <summary>⭐ CE-13428 — an <c>incident</c> row, through the method of <c>POST /incidents/insert</c> (the Game master's one-shot).</summary>
        public string? InsertIncident(JsonObject body) => Service.InsertIncident(body).error;

        /// <summary>⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — the node's station the checks drive (possess · view · control), on the brain world.</summary>
        public IVerifyStation? Station => StationAt(1);

        /// <summary>⭐ CE-4723 (TG-1/TG-5) — the editor's training host: the run's fresh one while a verify run lasts.</summary>
        /// <summary>⭐ CE-4732 (TG-4) — the man the deploy server stamped with check-in <paramref name="checkInId"/> (<c>TraineeOf.CheckIn</c>, TST-4); null = none (yet).</summary>
        public int? TraineeManById(string checkInId)
        {
            if (_world() is not { } w || string.IsNullOrEmpty(checkInId) || !w.IsComponentTypeRegistered<Hrot.Common.TraineeOf>()) return null;
            foreach (var e in w.Query().With<Hrot.Common.TraineeOf>().With<Fdp.Toolkit.Replication.Components.NetworkIdentity>().Build())
                if (w.GetComponentRO<Hrot.Common.TraineeOf>(e).CheckIn.ToString() == checkInId)
                    return w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value;
            return null;
        }

        /// <summary>⭐ CE-4750 (FS-G8) — the vehicle of cabin <paramref name="cabin"/> (<c>CabinOf.Cabin</c>); null = none.</summary>
        public int? CabinVehicle(string cabin)
        {
            if (_world() is not { } w || string.IsNullOrEmpty(cabin) || !w.IsComponentTypeRegistered<Hrot.Common.CabinOf>()) return null;
            foreach (var e in w.Query().With<Hrot.Common.CabinOf>().With<Fdp.Toolkit.Replication.Components.NetworkIdentity>().Build())
                if (w.GetComponentRO<Hrot.Common.CabinOf>(e).Cabin.ToString() == cabin)
                    return w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value;
            return null;
        }

        /// <summary>⭐ CE-4750 — the device in passenger slot <paramref name="station"/> of cabin <paramref name="cabin"/>'s vehicle; null = none.</summary>
        public int? CabinStationDevice(string cabin, int station)
        {
            if (_world() is not { } w || CabinVehicle(cabin) is not { } vehicleId || (uint)station >= (uint)Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity) return null;
            var vehicle = new Fdp.Toolkit.Replication.EntityRef(vehicleId).Resolve(w);
            if (vehicle.IsNull || !w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle)) return null;
            var device = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle).Passengers[station];
            return !device.IsNull && w.IsAlive(device) && w.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(device)
                ? w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(device).Value : null;
        }

        /// <summary>⭐ CE-4726c (§34 FC-2) — the editor's training seats, the ones <c>/training/login …</c> drive.</summary>
        public bool InReview => _inReview?.Invoke() == true;
        public TrainingSeats? TrainingSeats => _service()?.TrainingSeatsInUse;

        public Hrot.Training.Hosting.TrainingHost? Training => _trainingSlot?.Invoke()?.Current ?? _trainingHost?.Invoke();

        /// <summary>⭐ CE-4723 (TG-5) — every verify run starts on a FRESH training host (the editor's <c>TrainingHost</c> then points at it, and so do the debug routes).</summary>
        public void BeginTrainingRun() { _resetSeats?.Invoke(); _trainingSlot?.Invoke()?.BeginRun(); }

        public void EndTrainingRun() { _resetSeats?.Invoke(); _trainingSlot?.Invoke()?.EndRun(); }

        /// <summary>⭐ CE-4724 (ST2-3) — scripted station <paramref name="n"/>: 1 is the node's own; 2…8 are further seats of the SAME node, each over its own <c>EntityOrders</c> view.</summary>
        public IVerifyStation? StationAt(int n) => _service() is { } s ? s.ScriptedStationAt(n) : null;

        /// <summary>⭐ CE-4724 — station 1 (always made, as before) and every further station a scenario has used.</summary>
        public System.Collections.Generic.IEnumerable<IVerifyStation> Stations => _service() is { } s ? s.ScriptedStationsCreated() : System.Array.Empty<IVerifyStation>();

        /// <summary>⭐ S1e-2 — a unit's [UnitMemory] struct by name, read on the brain world (⛔ not <see cref="World"/> — the threaded editor's UI mirror).</summary>
        public JsonObject? Memory(int networkId, string type) => Service.ReadShown(() => Service.UnitMemoryOf(networkId, type));

        /// <summary>⭐ S1e-2 — the HUD run a view bound to the source draws in the published gizmo frame.</summary>
        public int HudRun(long source, System.Collections.Generic.List<string> texts) => Service.HudRun(source, texts);

        /// <summary>⭐ S1e-2 — the headless editor's gizmo gate held open (a timed reference, CE-11045) while the checks read a HUD.</summary>
        public void KeepHudFeed() => _service()?.KeepGizmoFeedDrawing();

        /// <summary>⭐ U-3 — the published gizmo frame's primitives of a layer (and a shape).</summary>
        public int GizmoCount(byte layer, int shape) => _service() is { } s ? s.GizmoCount(layer, shape) : -1;
    }
}
