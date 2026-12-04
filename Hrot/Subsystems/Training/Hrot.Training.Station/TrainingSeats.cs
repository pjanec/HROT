using System;
using System.Collections.Generic;
using Fdp.Core;
using Hrot.Gameplay;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ CE-4726a (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §32 SE-2 / SE-4) — the editor's TRAINING SEATS: one <see cref="LocalSeat"/> per training station <c>n</c> (1…), the
    /// deploy client the editor never had — a trainee is spawned in the editor tier ONLY through one (stations §19 TST-7). Station <c>n</c> is <c>StationId.Of(node, n − 1)</c>: the SAME id
    /// the scripted station <c>n</c> drives (<c>DebugApiService.ScriptedStationAt</c>), so a seat's possess IS the station's possess (SE-3) and a scenario row's <c>do: body / control / view</c> operates
    /// the man the seat took — without possessing again. <see cref="Bind"/> maps a seat's station id to its <c>stations.json</c> id on the <see cref="TrainingGate"/> (the id comes from the caller: the training
    /// grammar's station name). Ticked from the editor's main <c>Update</c> by its owner; <see cref="Reset"/> disposes every seat (and its bindings) so a verify run starts with none (SE-4).
    /// </summary>
    // ⭐ CE-4820 — published as the node world's managed singleton (gateway DD-039 P-5, R-165): a SERVICE handle, never world state — a keyframe must
    //   not carry it and a restore must not replace the live instance (the NetworkEntityMap precedent, R-3043). Without an id every editor run threw at frame 1.
    //   (unreal-ig fixed the same crash independently, 2127f41ccb; merged here: ONE id — unreal-ig's 457 — with this attribute set.)
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay | DataPolicy.NodeLocal)]
    [ComponentId(GlobalComponentIds.TrainingSeats)]
    [SessionState("the editor's training seats: a service published on the node world for node extensions; a restore leaves it")]
    public sealed class TrainingSeats : IDisposable
    {
        private readonly Func<EntityRepository?> _world;
        private readonly Func<Fdp.Toolkit.Replication.Services.NetworkEntityMap?> _map;
        private readonly Func<Fdp.Modules.Geographic.IGeographicTransform?> _geo;
        private readonly Func<NodeId> _node;
        private readonly Func<TrainingGate?> _gate;
        private readonly Dictionary<int, LocalSeat> _seats = new();
        private readonly Dictionary<int, string> _bound = new();
        private readonly Func<TrainingFlowEnv?>? _flowEnv;
        private readonly Dictionary<int, TrainingFlow> _flows = new();

        public TrainingSeats(Func<EntityRepository?> world, Func<Fdp.Toolkit.Replication.Services.NetworkEntityMap?> map, Func<Fdp.Modules.Geographic.IGeographicTransform?> geo,
                             Func<NodeId> node, Func<TrainingGate?> gate, Func<TrainingFlowEnv?>? flowEnv = null)
        {
            _flowEnv = flowEnv;
            _world = world ?? throw new ArgumentNullException(nameof(world)); _map = map ?? throw new ArgumentNullException(nameof(map));
            _geo = geo ?? throw new ArgumentNullException(nameof(geo)); _node = node ?? throw new ArgumentNullException(nameof(node)); _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        }

        /// <summary>The station id of training station <paramref name="n"/> (1-based): the id scripted station <c>n</c> uses.</summary>
        public StationId StationOf(int n) => StationId.Of(_node(), n - 1);

        /// <summary>How many seats exist.</summary>
        public int Count => _seats.Count;

        /// <summary>Binds station <paramref name="n"/> to the <c>stations.json</c> id <paramref name="stationsJsonId"/> on the gate (the deploy server maps the seat's requests by it). Safe before the seat exists.</summary>
        public void Bind(int n, string stationsJsonId)
        {
            if (n < 1 || string.IsNullOrWhiteSpace(stationsJsonId)) throw new ArgumentException("a station n ≥ 1 and a stations.json id are required");
            _bound[n] = stationsJsonId;
            _gate()?.Bind(StationOf(n).Value, stationsJsonId);
        }

        /// <summary>The seat of station <paramref name="n"/>, made on first use.</summary>
        public LocalSeat SeatOf(int n)
        {
            if (n < 1) throw new ArgumentOutOfRangeException(nameof(n));
            if (_seats.TryGetValue(n, out var seat)) return seat;
            var world = _world() ?? throw new InvalidOperationException("no node world yet");
            var map = _map() ?? throw new InvalidOperationException("no entity map yet");
            seat = LocalSeat.Create(world, map, _geo(), StationOf(n));
            _seats[n] = seat;
            return seat;
        }

        /// <summary>⭐ CE-4726b (§33 FL-1) — the training FLOW of station <paramref name="n"/>, made on first use over its seat; the station must be <see cref="Bind"/>-ed (the flow talks to the service by its <c>stations.json</c> id).</summary>
        public TrainingFlow FlowOf(int n)
        {
            if (_flows.TryGetValue(n, out var flow)) return flow;
            if (!_bound.TryGetValue(n, out var id)) throw new InvalidOperationException($"station {n} has no stations.json id: Bind it first");
            var env = _flowEnv?.Invoke() ?? throw new InvalidOperationException("this host composed no training flow environment");
            flow = new TrainingFlow(id, SeatOf(n), env);
            _flows[n] = flow;
            return flow;
        }

        /// <summary>The flow of station <paramref name="n"/> if it exists.</summary>
        public TrainingFlow? ExistingFlow(int n) => _flows.TryGetValue(n, out var f) ? f : null;

        /// <summary>⭐ CE-4794 — after an accepted check-in at <paramref name="stationsJsonId"/>, every flow listening there settles its long poll (<see cref="TrainingFlow.SettleCheckInWait"/>).</summary>
        public void SettleCheckInWaits(string stationsJsonId, int timeoutMs = 2000)
        {
            foreach (var f in _flows.Values)
                if (string.Equals(f.Station, stationsJsonId, StringComparison.Ordinal)) f.SettleCheckInWait(timeoutMs);
        }

        /// <summary>The seat of station <paramref name="n"/> if it exists.</summary>
        public LocalSeat? Existing(int n) => _seats.TryGetValue(n, out var s) ? s : null;

        /// <summary>One frame of every seat (the editor's main thread; on a threaded editor, the sim thread that owns the node's world).</summary>
        public void Tick(float deltaTime = 0.016f)
        {
            foreach (var s in _seats.Values) s.Tick(deltaTime);
            foreach (var f in _flows.Values) f.Tick();   // after its seat: the flow reads what the seat just saw
        }

        /// <summary>⭐ CE-4814 ST-6 (§19a.5) — closes station <paramref name="n"/>: its flow and seat are disposed (the seat leaves its man) and its gate binding dropped; the next use makes fresh ones. A no-op when it does not exist. The one-seat half of <see cref="Reset"/>.</summary>
        public void Close(int n)
        {
            if (_flows.Remove(n, out var f)) f.Dispose();
            if (_seats.Remove(n, out var s)) s.Dispose();
            if (_bound.Remove(n)) _gate()?.Unbind(StationOf(n).Value);
        }

        /// <summary>Disposes every seat (each leaves its man) and forgets the gate bindings: the next use makes fresh ones (SE-4). Every station <see cref="Close"/>d.</summary>
        public void Reset()
        {
            var all = new List<int>(_flows.Count + _seats.Count + _bound.Count);
            foreach (var n in _flows.Keys) if (!all.Contains(n)) all.Add(n);
            foreach (var n in _seats.Keys) if (!all.Contains(n)) all.Add(n);
            foreach (var n in _bound.Keys) if (!all.Contains(n)) all.Add(n);
            foreach (var n in all) Close(n);
        }

        public void Dispose() => Reset();
    }
}
