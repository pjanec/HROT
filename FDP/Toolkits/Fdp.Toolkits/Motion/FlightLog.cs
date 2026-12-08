using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Core.Jobs;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.ScenarioRules;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ CE-2515 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.6) — one POINT of a drone's flight (20 B): the time since the log's <see cref="FlightLog.Origin"/> (the first take-off), where it was (ground XY, m),
    /// its height above the ground (m), the battery (0…100 %), the link (0…100 %, <see cref="FlightLogs.LinkLostByte"/> = lost), the pilot phase (<c>PilotPhase</c> as a byte) and the EVENT bits that fell on this frame
    /// (<see cref="FlightLogs.EvTakeOff"/> …).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FlightPoint
    {
        public float T, X, Y, Alt;
        public byte Battery, Link, Phase, Events;
    }

    /// <summary>⭐ CE-2515 — a segment's <see cref="FlightLog.Capacity"/> points (unmanaged).</summary>
    [InlineArray(FlightLog.Capacity)]
    [System.Text.Json.Serialization.JsonConverter(typeof(FlightPointArrayJsonConverter))]
    public struct FlightPointArray { private FlightPoint _element; }

    /// <summary>
    /// ⭐⭐ CE-2515 (§9.6) — the drone's CURRENT flight segment: up to <see cref="Capacity"/> points at one fixed resolution (an event, else every <see cref="FlightLogs.PointEverySeconds"/> s or
    /// <see cref="FlightLogs.PointEveryMetres"/> m). Written ONLY by its own drone's pilot tick (<see cref="FlightLogs.Step"/>); when it is full, at a touchdown, or when the exercise leaves Running it is SEALED into a
    /// <see cref="FlightSegment"/> record entity (a serial follow-up) and cleared on the next tick — so the trajectory is unlimited and no value is ever compacted. No topic: the sealed record is what travels.
    /// Unmanaged (~1.3 KB), recorded, never saved into a scenario.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FlightLog)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FlightLog
    {
        /// <summary>Points in a segment.</summary>
        public const int Capacity = 64;
        /// <summary>Sim time (s) of the first take-off: every point's <see cref="FlightPoint.T"/> counts from it.</summary>
        public double Origin;
        /// <summary>The index of the CURRENT segment (the sealed ones are 0 … Segment − 1, contiguous).</summary>
        public ushort Segment;
        public byte Count;
        /// <summary>1 = this segment has been sealed (the follow-up creates its record this frame); the next tick clears it and moves on.</summary>
        public byte Sealed;
        /// <summary>The time and place of the newest point (the cadence's anchors; they survive a seal).</summary>
        public float LastT, LastX, LastY;
        /// <summary>⭐ AS BUILT — what the drone's state was at the last point (<see cref="FlightLogs.FlagAir"/> …): an event is a CHANGE of one of these. Not in the design's class box.</summary>
        public byte Flags;
        public byte Reserved1, Reserved2, Reserved3;
        public FlightPointArray Points;
    }

    /// <summary>
    /// ⭐⭐ CE-2515 (§9.6) — a SEALED segment of a drone's flight: a record ENTITY created WITH its final value by <see cref="FlightLogs"/>'s serial follow-up and NEVER changed afterwards (one chunk write, ever). Published ONCE
    /// (<c>dtFlightSegment</c> 263, keyed node + sequence, the <see cref="Combat.AimedShot"/> pattern); a copy built from the wire carries the sender's <see cref="OriginNode"/> and is never sent on. A reader joins the drone's
    /// segments by <see cref="DroneNetId"/>, ordered by <see cref="Index"/>. Unmanaged (~1.3 KB), recorded, never saved into a scenario.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FlightSegment)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FlightSegment
    {
        /// <summary>The network id of the drone it belongs to.</summary>
        public int DroneNetId;
        public ushort Index;
        public byte Count;
        public byte Reserved;
        /// <summary>0 = made on this node; otherwise the sender's node id and <see cref="RecordSeq"/> its key there — a COPY from the wire.</summary>
        public int OriginNode, RecordSeq;
        /// <summary>The log's <see cref="FlightLog.Origin"/> (sim time of the first take-off): absolute time of a point = Origin + T.</summary>
        public double Origin;
        public FlightPointArray Points;

        /// <summary>The <paramref name="i"/>-th point (0 = oldest).</summary>
        public readonly FlightPoint At(int i) => Unsafe.Add(ref Unsafe.As<FlightPointArray, FlightPoint>(ref Unsafe.AsRef(in Points)), i);
    }

    /// <summary>⭐ CE-2515 — <see cref="FlightPointArray"/> as a JSON array of its <c>Count</c>-independent 64 points (a bare <c>[InlineArray]</c> serialises as <c>{}</c>).</summary>
    public sealed class FlightPointArrayJsonConverter : System.Text.Json.Serialization.JsonConverter<FlightPointArray>
    {
        public override FlightPointArray Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        {
            var a = default(FlightPointArray);
            var rows = System.Text.Json.JsonSerializer.Deserialize<FlightPoint[]>(ref reader, options) ?? Array.Empty<FlightPoint>();
            for (int i = 0; i < rows.Length && i < FlightLog.Capacity; i++) a[i] = rows[i];
            return a;
        }

        public override void Write(System.Text.Json.Utf8JsonWriter writer, FlightPointArray value, System.Text.Json.JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            for (int i = 0; i < FlightLog.Capacity; i++) System.Text.Json.JsonSerializer.Serialize(writer, value[i], options);
            writer.WriteEndArray();
        }
    }

    /// <summary>
    /// ⭐⭐ CE-2515 (§9.6) — the ONE writer of <see cref="FlightLog"/>: a STEP of the drone's own pilot tick (beside the malfunction and reaction steps — no serial system, no cross-entity read or write).
    /// A point at every EVENT (exact to its frame), else every <see cref="PointEverySeconds"/> s or <see cref="PointEveryMetres"/> m — one fixed resolution, no compaction. The 64th point, a TOUCHDOWN and the exercise
    /// leaving Running SEAL the segment: <see cref="FlightLog.Sealed"/> = 1 and a serial follow-up (<see cref="SealAfterPhase"/>, <c>BatchContext.Later</c> inside the parallel phase, at once otherwise) creates the
    /// <see cref="FlightSegment"/> record WITH its final value; the next tick clears the log and counts on. A steady tick writes nothing (read-only checks), a point tick one value; 0 B.
    /// </summary>
    public static class FlightLogs
    {
        /// <summary>A point at least this often (s) while flying.</summary>
        public const float PointEverySeconds = 2f;
        /// <summary>…or after this far (m, ground distance) from the last point.</summary>
        public const float PointEveryMetres = 20f;

        /// <summary>The event bits of <see cref="FlightPoint.Events"/>.</summary>
        public const byte EvTakeOff = 1, EvTouchdown = 2, EvLinkLost = 4, EvLinkBack = 8, EvMalfunctionStart = 16, EvMalfunctionEnd = 32, EvGpsLost = 64, EvGpsBack = 128;

        /// <summary>The state bits of <see cref="FlightLog.Flags"/>.</summary>
        public const byte FlagAir = 1, FlagLinkLost = 2, FlagGpsLost = 4, FlagMalfunction = 8, FlagStarted = 128;

        /// <summary>The <see cref="FlightPoint.Link"/> value of a lost link (a live one is 0 … 100 %).</summary>
        public const byte LinkLostByte = 255;

        /// <summary>
        /// ⭐⭐ CE-4851 — THE ONE reader of a drone's flight history (ruling 9: the debrief page and the editor's report read it here, nowhere else): every point of the drone <paramref name="droneNetId"/>, as
        /// (absolute sim time = <see cref="FlightLog.Origin"/> + <see cref="FlightPoint.T"/>, point), appended to <paramref name="into"/> — the SEALED <see cref="FlightSegment"/>s ordered by <see cref="FlightSegment.Index"/>
        /// (a wire copy, <see cref="FlightSegment.OriginNode"/> ≠ 0, counts like a local one; a duplicate index is read ONCE, the local one first), then the live <see cref="FlightLog"/> TAIL of <paramref name="drone"/>
        /// (the unsealed segment — skipped when its index is already a record, i.e. the seal's follow-up has played but the tick has not cleared it). A GAP in the indices is not filled and not an error. Once per debrief: allocation is fine.
        /// </summary>
        /// <param name="drone">The drone entity for the tail; <see cref="Entity.Null"/> = the sealed records only.</param>
        public static void History(EntityRepository w, int droneNetId, Entity drone, System.Collections.Generic.List<(double t, FlightPoint p)> into)
        {
            var segs = new System.Collections.Generic.List<FlightSegment>();
            if (w.IsComponentTypeRegistered<FlightSegment>())
                foreach (var e in w.Query().With<FlightSegment>().Build())
                {
                    ref readonly var sg = ref w.GetComponentRO<FlightSegment>(e);
                    if (sg.DroneNetId == droneNetId) segs.Add(sg);
                }
            segs.Sort((a, b) => a.Index != b.Index ? a.Index.CompareTo(b.Index) : (a.OriginNode == 0 ? 0 : 1).CompareTo(b.OriginNode == 0 ? 0 : 1));   // by index, the local record before its wire copy
            int last = -1;
            for (int i = 0; i < segs.Count; i++)
            {
                var sg = segs[i];
                if (sg.Index == last) continue;   // a duplicate index: once
                last = sg.Index;
                for (int k = 0; k < sg.Count && k < FlightLog.Capacity; k++) { var pt = sg.At(k); into.Add((sg.Origin + pt.T, pt)); }
            }
            if (drone.IsNull || !w.IsAlive(drone) || !w.IsComponentTypeRegistered<FlightLog>() || !w.HasComponent<FlightLog>(drone)) return;
            ref readonly var log = ref w.GetComponentRO<FlightLog>(drone);
            if (log.Count == 0 || log.Sealed != 0) return;   // nothing unsealed (a sealed one is a record by now)
            for (int i = 0; i < segs.Count; i++) if (segs[i].Index == log.Segment) return;   // already sealed under this index
            for (int k = 0; k < log.Count; k++) { var pt = log.Points[k]; into.Add((log.Origin + pt.T, pt)); }
        }

        /// <summary>The event bits for the change from state <paramref name="was"/> to <paramref name="now"/>.</summary>
        public static byte EventsFor(byte was, byte now)
        {
            int ev = 0;
            if ((was & FlagAir) == 0 && (now & FlagAir) != 0) ev |= EvTakeOff;
            if ((was & FlagAir) != 0 && (now & FlagAir) == 0) ev |= EvTouchdown;
            if ((was & FlagLinkLost) == 0 && (now & FlagLinkLost) != 0) ev |= EvLinkLost;
            if ((was & FlagLinkLost) != 0 && (now & FlagLinkLost) == 0) ev |= EvLinkBack;
            if ((was & FlagMalfunction) == 0 && (now & FlagMalfunction) != 0) ev |= EvMalfunctionStart;
            if ((was & FlagMalfunction) != 0 && (now & FlagMalfunction) == 0) ev |= EvMalfunctionEnd;
            if ((was & FlagGpsLost) == 0 && (now & FlagGpsLost) != 0) ev |= EvGpsLost;
            if ((was & FlagGpsLost) != 0 && (now & FlagGpsLost) == 0) ev |= EvGpsBack;
            return (byte)ev;
        }

        /// <summary>
        /// One step for <paramref name="self"/> (its own tick). <paramref name="airborne"/>: not touched down (<c>FlightState.Airborne</c>); <paramref name="link"/>: the link as this tick finalised it (<c>Lost</c>, <c>GpsSats</c>, <c>Quality</c>);
        /// <paramref name="phase"/>: the pilot's phase as a byte. A drone logs from its first take-off; nothing is written for a grounded one.
        /// </summary>
        public static void Step(EntityRepository w, Entity self, Vector3 at, double now, bool airborne, in DroneLink link, byte phase)
        {
            if (!w.IsComponentTypeRegistered<FlightLog>()) return;
            byte flags = (byte)((airborne ? FlagAir : 0) | (link.Lost != 0 ? FlagLinkLost : 0) | (link.GpsSats == 0 ? FlagGpsLost : 0) | (MalfunctionLive(w, self) ? FlagMalfunction : 0));
            if (!w.HasComponent<FlightLog>(self))
            {
                if (!airborne) return;
                var first = default(FlightLog);   // ⭐ added WITH its first point (the parallel rule: no add-then-write)
                Append(w, self, ref first, at, now, flags, EventsFor(0, flags), in link, phase, begin: true);
                w.AddComponent(self, first);
                return;
            }
            ref readonly var ro = ref w.GetComponentRO<FlightLog>(self);
            bool started = (ro.Flags & FlagStarted) != 0;
            bool clear = ro.Sealed != 0;
            bool wasAir = (ro.Flags & FlagAir) != 0;
            bool logging = airborne || (started && wasAir);   // flying, or the touchdown frame
            byte events = logging ? EventsFor(started ? ro.Flags : (byte)0, flags) : (byte)0;
            bool due = logging && (!started || events != 0 || now - ((double)ro.Origin + ro.LastT) >= PointEverySeconds
                                   || Moved(in ro, at) >= PointEveryMetres * PointEveryMetres);
            bool over = false;
            if (!clear && !due && ro.Count > 0 && ro.Sealed == 0) over = ExerciseResult.PhaseOf(w, self) != ExercisePhase.Running;   // a segment with points, the exercise no longer running
            if (!clear && !due && !over) return;                   // a steady tick: nothing is written
            ref var log = ref w.GetComponentRW<FlightLog>(self);
            if (clear) { log.Count = 0; log.Segment++; log.Sealed = 0; }   // the follow-up has played: the segment is a record now
            if (due) Append(w, self, ref log, at, now, flags, events, in link, phase, begin: !started);
            else if (over && log.Count > 0 && log.Sealed == 0) Seal(w, self, ref log);
        }

        private static float Moved(in FlightLog log, Vector3 at)
        {
            float dx = at.X - log.LastX, dy = at.Y - log.LastY;
            return dx * dx + dy * dy;
        }

        private static void Append(EntityRepository w, Entity self, ref FlightLog log, Vector3 at, double now, byte flags, byte events, in DroneLink link, byte phase, bool begin)
        {
            if (begin) { log.Origin = now; log.Flags |= FlagStarted; }
            float t = (float)(now - log.Origin);
            float ground = Fdp.Toolkit.World.WorldQuery.Of(w)?.GroundHeightAt(at.X, at.Y) ?? 0f;
            float battery = w.IsComponentTypeRegistered<DroneBattery>() && w.HasComponent<DroneBattery>(self) ? w.GetComponentRO<DroneBattery>(self).Remaining01 : 1f;
            Unsafe.Add(ref Unsafe.As<FlightPointArray, FlightPoint>(ref log.Points), log.Count) = new FlightPoint
            {
                T = t, X = at.X, Y = at.Y, Alt = at.Z - ground,
                Battery = (byte)Math.Clamp((int)MathF.Round(battery * 100f), 0, 100),
                Link = link.Lost != 0 ? LinkLostByte : (byte)Math.Clamp((int)MathF.Round(link.Quality * 100f), 0, 100),
                Phase = phase, Events = events,
            };
            log.Count++;
            log.LastT = t; log.LastX = at.X; log.LastY = at.Y;
            log.Flags = (byte)((log.Flags & FlagStarted) | flags);
            if (log.Count >= FlightLog.Capacity || (events & EvTouchdown) != 0) Seal(w, self, ref log);
        }

        private static void Seal(EntityRepository w, Entity self, ref FlightLog log)
        {
            log.Sealed = 1;
            if (ParallelReadCheck.Defers(w)) ParallelReadCheck.CurrentBatch!.Later(SealAfterPhase.Instance, self, 0, 0L);
            else SealAfterPhase.Instance.Apply(w, self, 0, 0L);
        }

        private static bool MalfunctionLive(EntityRepository w, Entity self)
        {
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() || !w.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(self)) return false;
            ref readonly var m = ref w.GetComponentRO<Fdp.Toolkit.Malfunctions.Malfunctions>(self);
            if (m.Count == 0) return false;
            for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++) if (m.Rows[i].IsLive) return true;
            return false;
        }

        /// <summary>The segments of <paramref name="drone"/> (by network id) held by <paramref name="w"/>: how many, and the highest index + 1 (a contiguous run has both equal).</summary>
        public static (int Count, int NextIndex) SegmentsOf(EntityRepository w, int droneNetId)
        {
            int n = 0, next = 0;
            if (!w.IsComponentTypeRegistered<FlightSegment>()) return (0, 0);
            foreach (var e in w.Query().With<FlightSegment>().Build())
            {
                ref readonly var s = ref w.GetComponentRO<FlightSegment>(e);
                if (s.DroneNetId != droneNetId) continue;
                n++;
                if (s.Index + 1 > next) next = s.Index + 1;
            }
            return (n, next);
        }

        /// <summary>The serial step: reads the drone's sealed log (the phase is over) and creates the record WITH its final value — never changed after.</summary>
        private sealed class SealAfterPhase : IPhaseFollowUp
        {
            public static readonly SealAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity drone, int code, long arg)
            {
                if (!repo.IsAlive(drone) || !repo.IsComponentTypeRegistered<FlightSegment>() || !repo.HasComponent<FlightLog>(drone)) return;
                ref readonly var log = ref repo.GetComponentRO<FlightLog>(drone);
                if (log.Sealed == 0 || log.Count == 0) return;
                var seg = new FlightSegment
                {
                    DroneNetId = repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(drone)
                        ? repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(drone).Value : 0,
                    Index = log.Segment, Count = log.Count, Origin = log.Origin, Points = log.Points,
                };
                var record = repo.CreateEntity();
                repo.AddComponent(record, seg);   // WITH its final value
            }
        }
    }
}
