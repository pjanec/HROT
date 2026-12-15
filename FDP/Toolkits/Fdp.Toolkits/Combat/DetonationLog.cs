using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>One entity a burst reached: how exposed it was, and what each effect did. Written by <c>AreaEffectSystem</c>.</summary>
    public sealed record DetonationEffect(Entity Entity, string Stance, int BodyPoints, float Distance,
        float FragmentExposure, float FragmentFalloff, float FragmentArmourChance, float FragmentDamage,
        float BlastFalloff, float BlastBarrier, float BlastShadow, float BlastDamage, float TotalDamage, string? ShieldedBy)
    {
        /// <summary>⭐ <c>CE-3117</c> — where the entity stood when the burst reached it (the map labels its exposure there).</summary>
        public Vector3 At { get; init; }

        /// <summary>⭐ R-2019 D-M2 — the share of the blast this target takes (1 = a person or a soft skin, 0 = blast-proof).</summary>
        public float BlastSusceptibility { get; init; } = 1f;

        /// <summary>⭐ CE-3203 (§3k.1) — the fragments expected to strike it (the law's count), and what it was to the burst.</summary>
        public float FragmentHits { get; init; }
        public AreaEffect.FragmentTarget Target { get; init; }
    }

    /// <summary>⭐ <c>CE-3117</c> — one fragment ray the area effect traced: the body point, how much got through (0..1), and the
    /// first obstacle on the way (a terrain piece or a collider), or null for a clear line.</summary>
    public readonly record struct DetonationRayRecord(Vector3 To, float Transmission, Vector3? StopAt);

    /// <summary>
    /// ⭐ Buildings Stage 6 (<c>CE-1032</c>, W-10) — one detonation's record, as the area effect decided it: the burst, the munition
    /// and where its warhead numbers came from, every entity in reach and the doors it breached. ⛔ Nothing is recomputed afterwards
    /// (the shot log's rule).
    /// </summary>
    public sealed class DetonationRecord
    {
        public long Seq { get; init; }
        public uint Tick { get; init; }
        public Entity Shooter { get; init; }
        public Entity Struck { get; init; }
        public Vector3 Burst { get; init; }
        public long Ammo { get; init; }
        public string Warhead { get; init; } = "";
        public string WarheadSource { get; init; } = "";
        public float FragmentRadius { get; init; }
        public float BlastInjuryRadius { get; init; }
        public List<DetonationEffect> Effects { get; } = new();
        public List<string> DoorsBreached { get; } = new();
        /// <summary>⭐ <c>CE-4391</c> S-1 — the wall breaches this burst decided (<c>"terrain/building panel N Kind from..to m x z a..b"</c>).</summary>
        public List<string> BuildingBreaches { get; } = new();
        /// <summary>⭐ <c>CE-4591</c> (P-4) — the crater this burst made (<c>"crater r R m, depth D m at x, y"</c>), or null.</summary>
        public string? Crater { get; set; }
        /// <summary>⭐ <c>CE-4603</c> (B-6) — how many lone trunks this burst felled.</summary>
        public int TreesFelled { get; set; }
        /// <summary>⭐ CE-11116 — how many solid buildings (garages, sheds) this burst collapsed.</summary>
        public int SolidsCollapsed { get; set; }
        /// <summary>⭐ <c>CE-3117</c> — every fragment ray, in target order (what the map draws).</summary>
        public List<DetonationRayRecord> Rays { get; } = new();

        /// <summary>⭐ CE-3518 — a VALUE copy (every list too; the effects are immutable records): what the forward hands the presentation world.</summary>
        internal DetonationRecord CloneValue()
        {
            var c = new DetonationRecord
            {
                Seq = Seq, Tick = Tick, Shooter = Shooter, Struck = Struck, Burst = Burst, Ammo = Ammo, Warhead = Warhead, WarheadSource = WarheadSource,
                FragmentRadius = FragmentRadius, BlastInjuryRadius = BlastInjuryRadius, Crater = Crater, TreesFelled = TreesFelled, SolidsCollapsed = SolidsCollapsed,
            };
            c.Effects.AddRange(Effects); c.DoorsBreached.AddRange(DoorsBreached); c.BuildingBreaches.AddRange(BuildingBreaches); c.Rays.AddRange(Rays);
            return c;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-1032</c> (W-10) — the per-world ring of the last <see cref="Capacity"/> detonations with an area effect, beside the world
    /// like <see cref="ShotLog"/>. Single-threaded: written by <c>AreaEffectSystem</c>, read by the debug API on the main thread.
    /// </summary>
    public sealed class DetonationLog
    {
        public const int Capacity = 64;
        private static readonly ConditionalWeakTable<EntityRepository, DetonationLog> s_logs = new();
        private readonly DetonationRecord?[] _ring = new DetonationRecord?[Capacity];
        private long _next;

        public static DetonationLog For(EntityRepository world) => s_logs.GetValue(world, _ => new DetonationLog());
        public static DetonationLog? Peek(EntityRepository world) => s_logs.TryGetValue(world, out var log) ? log : null;

        public long Count => _next;

        /// <summary>⭐ CE-3518 — the forward's revision: add-only, so the count (a record is complete when added — <c>AreaEffectSystem</c> adds it last).</summary>
        public long Revision => _next;

        /// <summary>⭐ CE-3518 (§13.2a) — the records numbered at or after <paramref name="rev"/> as VALUE copies in Seq order; null when none (no allocation).</summary>
        public LogDelta<DetonationRecord>? DeltaSince(long rev)
        {
            if (_next <= rev) return null;
            long first = Math.Max(rev, Math.Max(0, _next - Capacity));
            var copies = new DetonationRecord[_next - first];
            for (long s = first; s < _next; s++) copies[s - first] = _ring[s % Capacity]!.CloneValue();
            return new LogDelta<DetonationRecord>(_next, copies);
        }

        /// <summary>⭐ CE-3518 — the presentation world's side: the delta's copies into THIS log's own ring, by Seq.</summary>
        public void Merge(LogDelta<DetonationRecord> delta)
        {
            foreach (var r in delta.Records)
            {
                if (r.Seq < _next - Capacity) continue;
                _ring[r.Seq % Capacity] = r;
                if (r.Seq >= _next) _next = r.Seq + 1;
            }
        }

        /// <summary>Takes a sequence number for a new record.</summary>
        public long NextSeq() => _next;

        public void Add(DetonationRecord r) { _ring[_next % Capacity] = r; _next++; }

        /// <summary>⭐ <c>CE-3117</c> — the record numbered <paramref name="seq"/>, if it is still in the ring (no allocation).</summary>
        public DetonationRecord? At(long seq) =>
            seq >= 0 && seq < _next && seq >= _next - Capacity && _ring[seq % Capacity] is { } r && r.Seq == seq ? r : null;

        /// <summary>The newest <paramref name="max"/> records, newest first.</summary>
        public IEnumerable<DetonationRecord> Recent(int max = Capacity)
        {
            for (long i = _next - 1, n = 0; i >= 0 && i >= _next - Capacity && n < max; i--, n++)
                if (_ring[i % Capacity] is { } r) yield return r;
        }
    }
}
