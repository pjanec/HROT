using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Perception.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;

namespace Fdp.Toolkit.Perception.Sensors
{
    /// <summary>
    /// ⭐⭐ <b>The memory stage — inside the EQS solver</b> (docs/DESIGN_Sensors_And_Doctrine.md §5.4, <c>CE-3037</c>).
    /// <para>Each perception sensor (a sensor child with a <see cref="SensorTag"/>) keeps its OWN
    /// <see cref="SensorContactList"/>: its sightings, debounced by <see cref="ContactHysteresis"/> — the same rule the
    /// visual chain uses. Each sensor runs at most once per tick, so each list has exactly one writer.</para>
    /// <para>⭐ What reaches the Brain is the UNIT's view: a <see cref="SensorTrackStateEvent"/> is published only where the
    /// union of the unit's acquired contacts over all its sensors (vision included since S5, <c>CE-3038</c>)
    /// CHANGED this tick. One sensor losing a target another still holds sends nothing.</para>
    /// </summary>
    [Fdp.Core.WorldDerived("per-call scratch maps, cleared each flush; memory is in components")]
    public sealed class SensorMemoryStage
    {
        private readonly List<(Entity Sensor, Entity Unit, SensorContactList List, bool Existed)> _observed = new();
        private readonly Dictionary<Entity, int> _observedIndex = new();
        private readonly Dictionary<Entity, List<Entity>> _sensorsOfUnit = new();
        private readonly Stack<List<Entity>> _pool = new();
        private readonly List<Entity> _units = new();
        // ⭐ CE-3060 — per target, the OR of the KINDS of the unit's sensors that hold it (S7 design §6 G).
        private readonly Dictionary<long, byte> _before = new();
        private readonly Dictionary<long, byte> _after = new();
        private readonly List<long> _ordered = new();
        // ⭐ CE-3062 — this tick's anonymous sound contacts (an acoustic sensor's answers), published at Flush.
        private readonly List<SoundContactEvent> _heard = new();
        // ⭐ CE-3117 — the listeners' HeardTraces being built this flush (R-226: the map draws recorded state).
        private readonly Dictionary<Entity, HeardTraces> _traces = new();
        private bool _tracing;
        private double _now;

        /// <summary>Transitions published by the last <see cref="Flush"/> (test hook / diagnostics).</summary>
        public int LastFlushTransitions { get; private set; }

        /// <summary>⭐ CE-3062 — sound contacts published by the last <see cref="Flush"/>.</summary>
        public int LastFlushHeard { get; private set; }

        private bool _enabled;

        /// <summary>Starts a solver tick. ⭐ Inert on a node that does not register the perception components.</summary>
        public void Begin(EntityRepository repo)
        {
            _observed.Clear();
            _observedIndex.Clear();
            _heard.Clear();
            _enabled = repo.IsComponentTypeRegistered<SensorContactList>() && repo.IsComponentTypeRegistered<SensorTag>();
            _tracing = repo.IsComponentTypeRegistered<HeardTraces>();
            // ⭐ CE-2620 — the lost rule is TIME: a world with no clock (a unit test, a tool) has only its step counter (PerceptionClock's own
            //   fallback), read at the nominal step rate — ⛔ was 0 forever, which never lost anything once the rule moved to seconds
            _now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime
                 : Fdp.Toolkit.Perception.Systems.ContactHysteresis.NominalTimeOf(Fdp.Toolkit.Perception.PerceptionClock.Now(repo));
            // ⭐ CE-13025 fix — the live TKB and occupancy for the concealment factor: Observe runs on a SNAPSHOT view that has no singletons
            _tkb = TkbSource?.Invoke() ?? (repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null);
            _holes = repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            _airWatch = repo.IsComponentTypeRegistered<AirWatch>();
        }

        [Fdp.Core.WorldDerived("the live TKB, read at Begin")] private Fdp.Interfaces.ITkbDatabase? _tkb;

        /// <summary>⭐ CE-13025 fix — where the LIVE TKB is read from: the solver runs on the module's snapshot, which carries no singletons (📐 the camouflage read
        /// "none" live, front-still-vs-recon). Set by the host that builds the module (<c>EqsModule.ForTerrainHost</c>, as <c>BeyondThreatRangeTest.InjectTkb</c>).</summary>
        [field: Fdp.Core.WorldDerived("a reader of the live world's TKB")] public Func<Fdp.Interfaces.ITkbDatabase?>? TkbSource { get; set; }
        private bool _holes;
        private bool _airWatch;

        /// <summary>True when <paramref name="sensor"/> is a perception sensor whose answers are sightings.</summary>
        public static bool IsPerceptionSensor(ISimulationView view, Entity sensor)
            => view.HasComponent<SensorTag>(sensor) && view.HasComponent<PartMetadata>(sensor);

        /// <summary>
        /// Records one evaluation of <paramref name="sensor"/>: every entity-shaped result is a sighting at
        /// <paramref name="tick"/>; then the hysteresis rule runs on the sensor's list.
        /// </summary>
        public unsafe void Observe(ISimulationView view, Entity sensor, uint tick, ReadOnlySpan<EqsResult> results)
        {
            if (!_enabled || !IsPerceptionSensor(view, sensor)) return;
            // ⭐ CE-3062 — an ACOUSTIC sensor's answers are anonymous estimates, not sightings: each becomes a SoundContactEvent
            //   for the unit (docs/DESIGN_Thermal_And_Acoustic_Sensing.md §5.1). The Brain's memory merges them (CE-3063).
            if (view.GetComponentRO<SensorTag>(sensor).Kind == SensorModality.Acoustic)
            {
                HearAll(view, sensor, results);
                return;
            }
            bool existed = view.HasComponent<SensorContactList>(sensor);
            var list = existed ? view.GetComponentRO<SensorContactList>(sensor) : default;
            // ⭐ CE-3260 (BR-7, §5.7) — each sighting carries the dwell it needs: range, how much of him shows, the observer's proficiency
            var unit = view.GetComponentRO<PartMetadata>(sensor).ParentEntity;
            bool placed = view.IsAlive(unit) && view.HasComponent<SimTransform>(unit);
            var from = placed ? view.GetComponentRO<SimTransform>(unit).Position : default;
            float factor = placed ? Acquisition.ObserverFactor(view, unit) : 1f;
            var modality = view.GetComponentRO<SensorTag>(sensor).Kind;   // ⭐ CE-13025 — camouflage fools a daylight eye, not a thermal camera
            // ⭐ CE-13030 (D-16) — a man watching the sky acquires an aircraft sooner; read once per call
            bool watching = _airWatch && placed && view.HasComponent<AirWatch>(unit) && view.GetComponentRO<AirWatch>(unit).On != 0;
            foreach (ref readonly var r in results)
            {
                if (r.EntityId <= 0) continue;
                var target = new Entity((ulong)r.EntityId);
                float range = placed && view.IsAlive(target) && view.HasComponent<SimTransform>(target)
                    ? System.Numerics.Vector3.Distance(from, view.GetComponentRO<SimTransform>(target).Position) : 0f;
                float dwell = Acquisition.DwellOf(in r, range, factor);
                // ⭐ CE-13025 (DW-8) — × his concealment (still, camouflage, a hole, leaves; 0 when he just fired): ONE factor on the ONE delay
                if (Acquisition.Carries(in r)) dwell *= Concealment.FactorOf(view, target, modality, _now, _tkb, _holes);
                if (watching && view.IsAlive(target) && Fdp.Toolkit.Motion.Locomotions.IsAircraft(view, target)) dwell *= Acquisition.AirWatchDwellFactor;
                SensorContactList.UpdateSighting(ref list, r.EntityId, tick, (float)_now, dwell);
            }
            Span<(long, SensorTrackStatus)> ignored = stackalloc (long, SensorTrackStatus)[PerceptionConstants.MaxTrackedTargets];
            ContactHysteresis.Apply(ref list, tick, ignored, out _, _now);
            Record(view, sensor, list, existed);
        }

        private void HearAll(ISimulationView view, Entity sensor, ReadOnlySpan<EqsResult> results)
        {
            var unit = view.GetComponentRO<PartMetadata>(sensor).ParentEntity;
            if (results.IsEmpty || !view.IsAlive(unit)) return;
            var ring = Fdp.Toolkit.Perception.Signatures.SoundEmissionRing.In(view);   // ⭐ CE-3283 — the token's TKB type, this node's ring
            foreach (ref readonly var r in results)
            {
                if (r.EntityId > 0) continue;   // ⭐ CE-2474 — a heard answer's id is 0 or its sound's token (negative), never an entity
                _heard.Add(new SoundContactEvent
                {
                    Observer = unit, X = r.PositionX, Y = r.PositionY, Z = r.PositionZ,
                    Radius   = r.Score,   // the radius the generator drew the error in (AcousticSensorGenerator)
                    Kind     = (byte)((r.Flags & AcousticPerception.KindMask) >> AcousticPerception.KindShift),
                    SourceClass = (byte)((r.Flags & AcousticPerception.ClassMask) >> AcousticPerception.ClassShift),
                    Family      = (byte)((r.Flags >> AcousticPerception.FamilyShift) & 0x7),   // ⭐ CE-3283 — the top 3 bits (the mask keeps the sign out)
                    Signature   = ring?.TypeOf(r.SignatureToken) ?? 0L,
                    Via         = (r.Flags & AcousticPerception.ViaMask) != 0 ? (byte)1 : (byte)0,   // ⭐ CE-4666 (D-8)
                    Sound       = AcousticPerception.SoundOf(r.EntityId),   // ⭐ CE-2474 (§8.6d) — the bang's token, never its source
                });
            }
        }

        /// <summary>⭐ <c>CE-3117</c> — appends this flush's heard estimates to each listener's <see cref="HeardTraces"/>.</summary>
        private void TraceHeard(ISimulationView view, IEntityCommandBuffer cmd)
        {
            _traces.Clear();
            foreach (var h in _heard)
            {
                if (!_traces.TryGetValue(h.Observer, out var t))
                    t = view.HasComponent<HeardTraces>(h.Observer) ? view.GetComponentRO<HeardTraces>(h.Observer) : default;
                t.Add(new HeardTrace
                {
                    Time = (SimInstant)_now, At = new System.Numerics.Vector3(h.X, h.Y, h.Z), Radius = h.Radius, Kind = h.Kind,
                    SourceClass = h.SourceClass,
                });
                _traces[h.Observer] = t;
            }
            foreach (var (unit, t) in _traces)
            {
                if (view.HasComponent<HeardTraces>(unit)) cmd.SetComponent(unit, in t);
                else cmd.AddComponent(unit, in t);
            }
        }

        /// <summary>A sensor that stopped (suspended): it holds nothing any more.</summary>
        public void Clear(ISimulationView view, Entity sensor)
        {
            if (!_enabled || !IsPerceptionSensor(view, sensor) || !view.HasComponent<SensorContactList>(sensor)) return;
            if (view.GetComponentRO<SensorContactList>(sensor).Count == 0) return;
            Record(view, sensor, default, existed: true);
        }

        private void Record(ISimulationView view, Entity sensor, SensorContactList list, bool existed)
        {
            var unit = view.GetComponentRO<PartMetadata>(sensor).ParentEntity;
            if (_observedIndex.TryGetValue(sensor, out int at)) { _observed[at] = (sensor, unit, list, existed); return; }
            _observedIndex[sensor] = _observed.Count;
            _observed.Add((sensor, unit, list, existed));
        }

        /// <summary>
        /// Writes every observed list and publishes the UNIT-level transitions (union before vs after), in a deterministic
        /// order (units by first observation, targets ascending).
        /// </summary>
        public unsafe void Flush(ISimulationView view, IEntityCommandBuffer cmd)
        {
            LastFlushTransitions = 0;
            foreach (var h in _heard) cmd.PublishEvent(h);
            LastFlushHeard = _heard.Count;
            if (_tracing && _heard.Count > 0) TraceHeard(view, cmd);
            _heard.Clear();
            if (_observed.Count == 0) return;

            // Every perception sensor child, grouped by unit — once per flush.
            foreach (var l in _sensorsOfUnit.Values) { l.Clear(); _pool.Push(l); }
            _sensorsOfUnit.Clear();
            foreach (var e in view.Query().With<PartMetadata>().With<SensorContactList>().With<EqsSensor>().Build())
            {
                var unit = view.GetComponentRO<PartMetadata>(e).ParentEntity;
                if (!_sensorsOfUnit.TryGetValue(unit, out var l))
                    _sensorsOfUnit[unit] = l = _pool.Count > 0 ? _pool.Pop() : new List<Entity>();
                l.Add(e);
            }

            _units.Clear();
            foreach (var o in _observed)
                if (!_units.Contains(o.Unit)) _units.Add(o.Unit);

            foreach (var unit in _units)
            {
                if (!view.IsAlive(unit)) continue;
                _before.Clear();
                _after.Clear();

                if (_sensorsOfUnit.TryGetValue(unit, out var siblings))
                    foreach (var s in siblings)
                    {
                        ref readonly var old = ref view.GetComponentRO<SensorContactList>(s);
                        byte kind = KindOf(view, s);
                        AddAcquired(in old, kind, _before);
                        if (!_observedIndex.ContainsKey(s)) AddAcquired(in old, kind, _after);
                    }
                foreach (var o in _observed)
                    if (o.Unit == unit) { var l = o.List; AddAcquired(in l, KindOf(view, o.Sensor), _after); }

                Publish(view, cmd, unit, _after, _before, SensorTrackStatus.Acquired);
                Publish(view, cmd, unit, _before, _after, SensorTrackStatus.Lost);
            }

            foreach (var o in _observed)
            {
                if (!view.IsAlive(o.Sensor)) continue;
                if (o.Existed) cmd.SetComponent(o.Sensor, o.List);
                else cmd.AddComponent(o.Sensor, o.List);
            }
        }

        // Targets in `from` and not in `except`, ascending, published as `state`. ⭐ CE-3060 — an Acquired is also published for
        //   a target held before and after whose KINDS changed (heard, then also seen), so the Brain's track learns the new set.
        private void Publish(ISimulationView view, IEntityCommandBuffer cmd, Entity unit,
                             Dictionary<long, byte> from, Dictionary<long, byte> except, SensorTrackStatus state)
        {
            _ordered.Clear();
            foreach (var kv in from)
                if (!except.TryGetValue(kv.Key, out byte was)
                    || (state == SensorTrackStatus.Acquired && was != kv.Value)) _ordered.Add(kv.Key);
            _ordered.Sort();
            foreach (long id in _ordered)
            {
                var target = new Entity((ulong)id);
                float x = 0f, y = 0f;
                if (state == SensorTrackStatus.Acquired && view.IsAlive(target) && view.HasComponent<SimTransform>(target))
                {
                    var p = view.GetComponentRO<SimTransform>(target).Position;
                    x = p.X; y = p.Y;
                }
                cmd.PublishEvent(new SensorTrackStateEvent
                {
                    Observer = unit, Target = target, State = state, PositionX = x, PositionY = y,
                    Modality = (SensorModality)from[id],
                });
                LastFlushTransitions++;
            }
        }

        private static unsafe void AddAcquired(in SensorContactList list, byte kind, Dictionary<long, byte> into)
        {
            for (int i = 0; i < list.Count; i++)
                if (list.State[i] == (byte)SensorContactState.Acquired)
                    into[list.EntityIds[i]] = (byte)((into.TryGetValue(list.EntityIds[i], out byte k) ? k : 0) | kind);
        }

        // A sensor's kind; a perception sensor always has a SensorTag (IsPerceptionSensor), Visual as a guard.
        private static byte KindOf(ISimulationView view, Entity sensor)
            => view.HasComponent<SensorTag>(sensor) ? (byte)view.GetComponentRO<SensorTag>(sensor).Kind : (byte)SensorModality.Visual;
    }
}
