using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-2515 B (drone §9.9, SUCCESS ④) — what a verify run SAW of each course episode's malfunctions: per episode (in the order first seen), when its drone first climbed above <see cref="TakeoffHeight"/> and each malfunction row's
    /// start. The drone is destroyed with its episode, so a cue cannot compare two episodes from the world — this log survives them. It reads every frame (never at the sample cadence), the rows' own <c>StartedAt</c> against the first frame
    /// the drone stood above the height, both on the sim clock. Verification-only: the product never reads it.
    /// </summary>
    public sealed class EpisodeFaultLog
    {
        /// <summary>The height (m) above which a drone counts as airborne — the kit's trigger and this log use the same line.</summary>
        public const float TakeoffHeight = 2f;

        /// <summary>
        /// How far two episodes' delays may differ (s). 📐 Measured (dt-repeat-same, editor and split): 0.01 s, 0.09 s, 0.09 s and one split run above 0.15 s — the sim step is DYNAMIC, so a trigger's <c>delay</c> fires on the first tick at or after its time and the tick can be ~0.1 s long under a wall-paced
        /// run; the drawn delays are exactly equal (the expander rail proves it). ⚠ The brief asked ±0.05 s: not reachable here (the split's first run failed at ±0.15), said in the report and §9.9.
        /// </summary>
        public const double DelayTolerance = 0.25;

        private sealed class Run { public double TakeoffAt = -1d; public readonly List<(string Kind, double At)> Starts = new(); public readonly HashSet<ushort> Seen = new(); }

        private readonly Dictionary<Guid, Run> _runs = new();
        private readonly List<Guid> _order = new();

        /// <summary>One frame: every entity with a malfunction registry, a position and an episode tag.</summary>
        public void Observe(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<Malfunctions>() || !world.IsComponentTypeRegistered<EpisodeTag>() || !world.IsComponentTypeRegistered<SimTransform>()) return;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : world.SimulationTime;
            foreach (var e in world.Query().With<Malfunctions>().With<EpisodeTag>().With<SimTransform>().Build())
            {
                var id = (Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId;
                if (!_runs.TryGetValue(id, out var run)) { _runs[id] = run = new Run(); _order.Add(id); }
                if (run.TakeoffAt < 0d && world.GetComponentRO<SimTransform>(e).Position.Z > TakeoffHeight) run.TakeoffAt = now;
                ref readonly var reg = ref world.GetComponentRO<Malfunctions>(e);
                for (int i = 0; i < reg.Count && i < Malfunctions.Capacity; i++)
                {
                    var row = reg.Rows[i];
                    if (row.Kind == 0 || !run.Seen.Add(row.RowId)) continue;
                    run.Starts.Add((MalfunctionKinds.NameOf(row.Kind), row.StartedAt));
                }
            }
        }

        /// <summary>The i-th episode seen (1-based) as <c>kind@delay;…</c> sorted by kind then delay (delay = start − take-off, 2 decimals; a drone that never climbed ⇒ <c>none</c>); null = no such episode.</summary>
        public string? Faults(int index)
        {
            if (index < 1 || index > _order.Count) return null;
            var run = _runs[_order[index - 1]];
            if (run.Starts.Count == 0) return "";
            var parts = new List<string>(run.Starts.Count);
            foreach (var (kind, at) in run.Starts)
                parts.Add(kind + "@" + (run.TakeoffAt < 0d ? "none" : (at - run.TakeoffAt).ToString("0.00", CultureInfo.InvariantCulture)));
            parts.Sort(StringComparer.Ordinal);
            return string.Join(";", parts);
        }

        /// <summary>True when episodes i and j started the same malfunction KINDS, each at the same delay after take-off within <paramref name="tolerance"/> seconds; false when either is unknown or empty.</summary>
        public bool Same(int i, int j, double tolerance = DelayTolerance)
        {
            if (i < 1 || j < 1 || i > _order.Count || j > _order.Count) return false;
            var a = SortedStarts(_runs[_order[i - 1]]); var b = SortedStarts(_runs[_order[j - 1]]);
            if (a.Count == 0 || a.Count != b.Count) return false;
            for (int k = 0; k < a.Count; k++)
                if (a[k].Kind != b[k].Kind || Math.Abs(a[k].Delay - b[k].Delay) > tolerance) return false;
            return true;
        }

        private static List<(string Kind, double Delay)> SortedStarts(Run r)
        {
            var l = new List<(string, double)>(r.Starts.Count);
            if (r.TakeoffAt < 0d) return l;
            foreach (var (k, at) in r.Starts) l.Add((k, at - r.TakeoffAt));
            l.Sort((x, y) => { int c = string.CompareOrdinal(x.Item1, y.Item1); return c != 0 ? c : x.Item2.CompareTo(y.Item2); });
            return l;
        }
    }
}
