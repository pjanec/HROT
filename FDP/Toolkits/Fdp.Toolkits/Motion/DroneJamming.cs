using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-7014</c> (City Battle §11 R-2) — the jammer bubbles of one world, rebuilt every frame in the brains' SERIAL pre-pass
    /// (<c>BrainPhase.PrepareToolkitFrame</c>, as <c>PartIndex</c>) so a drone's brain in the parallel phase only READS it (R-4212: no lazy index
    /// mid-tick). A jammer is a live entity whose TKB type carries <see cref="JammerDto"/>. <see cref="Jammed"/>: is a drone inside the bubble
    /// of a jammer of ANOTHER force (its own side's jammer spares it). No allocation once warm (the arrays grow, the type cache fills once).
    /// </summary>
    public sealed class DroneJamming
    {
        private static readonly ConditionalWeakTable<EntityRepository, DroneJamming> s_of = new();

        private readonly Dictionary<long, float> _radiusOfType = new();   // the TKB type's JammerDto radius; 0 = not a jammer
        private EntityQuery? _typed;
        private Vector3[] _at = new Vector3[4];
        private float[] _radius = new float[4];
        private ForceId[] _force = new ForceId[4];

        /// <summary>Jammers live this frame.</summary>
        public int Count { get; private set; }

        public static DroneJamming Of(EntityRepository repo) => s_of.GetValue(repo, static _ => new DroneJamming());

        /// <summary>The serial pre-pass: every live jammer's position, radius and force, this frame.</summary>
        public static void PrepareFrame(EntityRepository repo) { var j = Of(repo); j.ReadShare(repo); j.Rebuild(repo); }

        private float _share = 1f;
        private EntityQuery? _shareQuery;

        /// <summary>⭐ CE-13022 — the scenario's fibre share (the World Environment's <see cref="FibreOpticShare"/>), once a frame in the serial pre-pass; none ⇒ 1.</summary>
        private void ReadShare(EntityRepository repo)
        {
            _share = 1f;
            if (!repo.IsComponentTypeRegistered<FibreOpticShare>()) return;
            _shareQuery ??= repo.Query().With<FibreOpticShare>().Build();
            foreach (var e in _shareQuery) { _share = Math.Clamp(repo.GetComponentRO<FibreOpticShare>(e).Share, 0f, 1f); break; }
        }

        private void Rebuild(EntityRepository repo)
        {
            Count = 0;
            if (!repo.IsComponentTypeRegistered<TkbIdentity>() || !repo.HasSingletonManaged<ITkbDatabase>()
                || repo.GetSingletonManaged<ITkbDatabase>() is not { } db) return;
            _typed ??= repo.Query().With<TkbIdentity>().With<SimTransform>().Build();
            bool health = repo.IsComponentTypeRegistered<Health>();
            bool info = repo.IsComponentTypeRegistered<EntityInfo>();
            foreach (var e in _typed)
            {
                long type = (long)repo.GetComponentRO<TkbIdentity>(e).TkbType;
                if (!_radiusOfType.TryGetValue(type, out float r))
                {
                    r = db.TryGetByType(type, out var t) && t?.GetDescriptor<JammerDto>() is { } j ? MathF.Max(j.RadiusM, 0f) : 0f;
                    _radiusOfType[type] = r;
                }
                if (r <= 0f) continue;
                if (health && repo.HasComponent<Health>(e) && repo.GetComponentRO<Health>(e).Current <= 0f) continue;   // a dead jammer jams nothing
                if (Count == _at.Length)
                {
                    Array.Resize(ref _at, Count * 2); Array.Resize(ref _radius, Count * 2); Array.Resize(ref _force, Count * 2);
                }
                _at[Count] = repo.GetComponentRO<SimTransform>(e).Position;
                _radius[Count] = r;
                _force[Count] = info && repo.HasComponent<EntityInfo>(e) ? repo.GetComponentRO<EntityInfo>(e).ForceId : ForceId.Neutral;
                Count++;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13022</c> (DESIGN_FPV_Drone §5f; replaces <c>CE-2436</c> A-6's global switch) — is <paramref name="drone"/> guided by an optical FIBRE, which no jammer
        /// downs? The scenario's <see cref="FibreOpticShare"/> (read in <see cref="PrepareFrame"/>, absent = 1): ≥ 1 every drone, ≤ 0 none, else the drones whose fixed
        /// hash of the <c>EntityGuid</c> (<see cref="Hash01"/>, no <c>Random</c>) is under the share — the same drones on every node and run. A drone with no
        /// <c>EntityGuid</c> is fibre. Reads only the drone's OWN components (R-4212).
        /// </summary>
        public static bool IsFibre(EntityRepository repo, Entity drone)
        {
            float share = Of(repo)._share;
            if (share >= 1f) return true;
            if (share <= 0f) return false;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() || !repo.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(drone)) return true;
            return Hash01(repo.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(drone).Value) < share;
        }

        /// <summary>A fixed 0..1 value of a GUID (FNV-1a over its 16 bytes): the same on every process — ⛔ never <c>string.GetHashCode</c> (randomized per process).</summary>
        public static float Hash01(Guid id)
        {
            Span<byte> b = stackalloc byte[16];
            id.TryWriteBytes(b);
            uint h = 2166136261u;
            for (int i = 0; i < 16; i++) { h ^= b[i]; h *= 16777619u; }
            h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12;   // avalanche: FNV's low bits are weak
            return (h >> 8) / 16777216f;
        }

        /// <summary>True when <paramref name="drone"/>, at <paramref name="at"/>, is inside the bubble of a jammer of another force AND is radio-guided
        /// (<see cref="IsFibre"/> false) — a fibre drone is never jammed (CE-13022).</summary>
        public static bool Jammed(EntityRepository repo, Entity drone, Vector3 at) => InBubble(repo, drone, at) && !IsFibre(repo, drone);

        /// <summary>
        /// ⭐ SD-S2c (devices §3.13c D-106) — the GEOMETRY of the rule alone: is <paramref name="drone"/>, at <paramref name="at"/>, inside the bubble of a jammer
        /// of another force? ⭐ A RADIO link (a drone flown from a ground station, <c>RemoteLinkDto</c>) is cut by it whatever the fibre-optic share says —
        /// the share (<see cref="FibreOpticShare"/>) is the scenario's setting for the AI's drones, and a ground-station radio link is always the radio kind.
        /// </summary>
        public static bool InBubble(EntityRepository repo, Entity drone, Vector3 at)
        {
            var j = Of(repo);
            if (j.Count == 0) return false;
            var own = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(drone) ? repo.GetComponentRO<EntityInfo>(drone).ForceId : ForceId.Neutral;
            for (int i = 0; i < j.Count; i++)
                if (j._force[i] != own && Vector3.DistanceSquared(j._at[i], at) <= j._radius[i] * j._radius[i]) return true;
            return false;
        }
    }
}
