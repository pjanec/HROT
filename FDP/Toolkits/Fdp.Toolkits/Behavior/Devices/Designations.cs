using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// Simulated devices SD-S6b (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13d D-116 / D-117) - one live laser designation on the muscle:
    /// a non-Preview Band-2 (<see cref="LaserBands.Designator"/>) spot whose <see cref="LaserPointing.Code"/> is non-zero and whose <see cref="LaserSpot.PointingSeq"/>
    /// answers the active <see cref="LaserPointing.Seq"/>.
    /// </summary>
    public struct DesignationEntry
    {
        public ushort Code;
        public Vector3 Point;
        public float Strength;
    }

    /// <summary>
    /// Simulated devices SD-S6b (sec 3.13d D-116 / D-117) - THE MUSCLE'S DESIGNATION INDEX: collects every live (non-Preview) coded laser designation
    /// from <see cref="LaserPointing"/> + <see cref="LaserSpot"/> so laser-guided munitions (<c>GuidanceKind.Laser</c>) query matching PRF codes without
    /// scanning devices per round and never act on a paused preview (R-4300). 0 B per steady frame (R-2084): flat array grown and never shrunk.
    /// </summary>
    [NotState("muscle-local frame index rebuilt from LaserPointing and LaserSpot")]
    public sealed class Designations
    {
        private static readonly ConditionalWeakTable<EntityRepository, Designations> s_of = new();

        private EntityQuery? _lasers;
        private EntityRepository? _queryFor;
        private DesignationEntry[] _entries = new DesignationEntry[16];
        private int _count;

        /// <summary>Live designations collected on the latest rebuild.</summary>
        public int Count => _count;

        /// <summary>Read-only span of live designations on the latest rebuild.</summary>
        public ReadOnlySpan<DesignationEntry> Entries => _entries.AsSpan(0, _count);

        public static Designations Of(EntityRepository repo) => s_of.GetValue(repo, static _ => new Designations());

        /// <summary>Rebuilds the live designation list for <paramref name="repo"/>. Paused (<see cref="LaserSpot.Preview"/> != 0) and uncoded spots are excluded.</summary>
        public static void Rebuild(EntityRepository repo) => Of(repo).Scan(repo);

        /// <summary>
        /// Finds the strongest live designation matching <paramref name="code"/> within <paramref name="maxRangeM"/>, inside <paramref name="seekerCos"/>
        /// about <paramref name="vel"/>, and with clear line of sight from <paramref name="pos"/>.
        /// </summary>
        public static bool TryBest(EntityRepository repo, IWorldQuery? world, ushort code, Vector3 pos, Vector3 vel, float seekerCos, float maxRangeM, out Vector3 point)
        {
            point = default;
            if (code == 0) return false;
            var span = Of(repo).Entries;
            if (span.IsEmpty) return false;
            float maxD2 = maxRangeM > 0f ? maxRangeM * maxRangeM : float.MaxValue;
            float vLen = vel.Length();
            float bestStrength = -1f;
            bool found = false;
            for (int i = 0; i < span.Length; i++)
            {
                ref readonly var e = ref span[i];
                if (e.Code != code) continue;
                var to = e.Point - pos;
                float d2 = to.LengthSquared();
                if (d2 > maxD2) continue;
                if (seekerCos > 0f && d2 > 1e-6f && vLen > 1e-3f)
                {
                    float d = MathF.Sqrt(d2);
                    if (Vector3.Dot(to, vel) / (d * vLen) < seekerCos) continue;
                }
                if (world != null && world.SightBlocked(pos, e.Point)) continue;
                if (e.Strength > bestStrength)
                {
                    bestStrength = e.Strength;
                    point = e.Point;
                    found = true;
                }
            }
            return found;
        }

        private void Scan(EntityRepository repo)
        {
            _count = 0;
            if (!repo.IsComponentTypeRegistered<LaserPointing>() || !repo.IsComponentTypeRegistered<LaserSpot>()) return;
            if (_lasers == null || !ReferenceEquals(repo, _queryFor))
            {
                _lasers = repo.Query().With<LaserPointing>().With<LaserSpot>().Build();
                _queryFor = repo;
            }
            foreach (var e in _lasers)
            {
                ref readonly var p = ref repo.GetComponentRO<LaserPointing>(e);
                if (p.On == 0 || p.Band != LaserBands.Designator || p.Code == 0) continue;
                ref readonly var s = ref repo.GetComponentRO<LaserSpot>(e);
                if (s.Preview != 0 || s.Count == 0 || s.PointingSeq != p.Seq) continue;
                if (_count == _entries.Length) Array.Resize(ref _entries, _entries.Length * 2);
                var pt = s.Points[0];
                _entries[_count++] = new DesignationEntry { Code = p.Code, Point = pt.Point, Strength = pt.Strength };
            }
        }
    }
}
