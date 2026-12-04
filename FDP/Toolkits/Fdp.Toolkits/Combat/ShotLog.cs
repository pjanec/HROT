using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>How a round ended (or that it is still flying).</summary>
    public enum ShotOutcome : byte { InFlight, Hit, StoppedByTerrain, Expired, Detonated, Defeated }   // ⭐ CE-1032 — a warhead burst off-target · ⭐ CE-10002 (AC-6) — a missile slowed below its minimum: beaten, it expires

    /// <summary>One terrain piece a round crossed: what, where, its resistance and the round's chance through it.</summary>
    public readonly record struct ShotCrossing(string Kind, string? Label, string Material, float ResistanceMmRha, float RoundPenetrationMm,
        float Chance, bool Passed, Vector3 At);

    /// <summary>
    /// ⭐ Tuning T-4 — one round's record, written by the systems that DECIDE it (📄 docs/DESIGN_Terrain_Combat_Tuning.md §4):
    /// <c>FireProcessingSystem</c> (the inputs it fired with), <c>BallisticsSystem</c> (each terrain crossing, a stop, expiry) and
    /// <c>HitResolutionSystem</c> (the unit struck and what arrived). ⛔ Nothing here is recomputed afterwards — the API reads what
    /// happened, so it cannot disagree with it.
    /// </summary>
    public sealed class ShotRecord
    {
        public long Seq { get; init; }
        public uint Tick { get; init; }
        public Entity Shooter { get; init; }
        public Entity Target { get; init; }
        public Entity Bullet { get; init; }
        public int WeaponIndex { get; init; }
        public Vector3 Muzzle { get; init; }
        public Vector3 Aim { get; init; }
        public uint Ordinal { get; init; }
        /// <summary>⭐ B-2 (CE-4798) — the munition type of the round fired (the tracer when it was one): what the scoring face reads the bullet's radius from.</summary>
        public long Ammo { get; init; }
        /// <summary>⭐ <c>CE-11033</c> (§5l) — the AI's planned burst this round belongs to (0 = none), its rounds and this round's place (1-based).</summary>
        public uint BurstId { get; init; }
        public byte BurstRounds { get; init; }
        public byte BurstIndex { get; init; }
        /// <summary>⭐ CE-3533 (marksmanship §26 D-2) — the fire request this round answers (0 = unasked): with <see cref="BurstIndex"/> the SHOT, which the brain's record names too.</summary>
        public uint RequestId { get; init; }
        /// <summary>AQ85 σ (rad) and the deflection θ the round was turned by.</summary>
        public float Sigma { get; init; }
        public float Deflection { get; init; }
        public float Penetration { get; init; }
        public string PenetrationSource { get; init; } = "";
        public float Damage { get; init; }
        /// <summary>⭐ <c>CE-2180</c> — the synced sim time the brain raised the shot (0 = unknown), the time this node fired it, and how
        /// far a bomb was flown forward to make up the trip between them.</summary>
        public SimInstant RaisedAt { get; init; }
        public SimInstant FiredAt { get; init; }
        public SimDuration CaughtUpSeconds { get; init; }
        /// <summary>The cue steps owed (<c>BombBallistics.LateSteps</c>, 1/60 s each), the steps flown (fewer only when the ground came first), and this frame's dt.</summary>
        public int OwedFrames { get; init; }
        public int CaughtUpFrames { get; init; }
        public float FrameDt { get; init; }

        public ShotOutcome Outcome { get; internal set; }
        public uint EndTick { get; internal set; }
        public Vector3? EndPoint { get; internal set; }
        public Entity HitEntity { get; internal set; }
        public float ArrivingDamage { get; internal set; }
        public float ArrivingPenetration { get; internal set; }
        /// <summary>⭐ <c>CE-3209</c> — the body part the round met (a person's <c>PersonPart</c> name), null when it met no part.</summary>
        public string? HitPart { get; internal set; }
        /// <summary>⭐ <c>CE-3209</c> — the face it entered (front / side / rear / top), null without a part.</summary>
        public string? HitFace { get; internal set; }
        public List<ShotCrossing> Crossings { get; } = new();

        /// <summary>⭐ CE-3518 — the log's <see cref="ShotLog.Revision"/> when this record last changed (added, or ended): what a forward asks "since".</summary>
        internal long Rev { get; set; }
        /// <summary>⭐ CE-3518 — the log that holds it: <c>End</c> / <c>EndCarried</c> bump that log's revision.</summary>
        internal ShotLog? Owner { get; set; }

        /// <summary>⭐ CE-3518 — a VALUE copy (the crossings list too): what the forward hands the presentation world, never the sim's object.</summary>
        internal ShotRecord CloneValue()
        {
            var c = new ShotRecord
            {
                Seq = Seq, Tick = Tick, Shooter = Shooter, Target = Target, Bullet = Bullet, WeaponIndex = WeaponIndex, Muzzle = Muzzle, Aim = Aim,
                Ordinal = Ordinal, Ammo = Ammo, BurstId = BurstId, BurstRounds = BurstRounds, BurstIndex = BurstIndex, RequestId = RequestId, Sigma = Sigma, Deflection = Deflection,
                Penetration = Penetration, PenetrationSource = PenetrationSource, Damage = Damage, RaisedAt = RaisedAt, FiredAt = FiredAt,
                CaughtUpSeconds = CaughtUpSeconds, OwedFrames = OwedFrames, CaughtUpFrames = CaughtUpFrames, FrameDt = FrameDt,
                Outcome = Outcome, EndTick = EndTick, EndPoint = EndPoint, HitEntity = HitEntity, ArrivingDamage = ArrivingDamage,
                ArrivingPenetration = ArrivingPenetration, HitPart = HitPart, HitFace = HitFace, Rev = Rev,
            };
            c.Crossings.AddRange(Crossings);
            return c;
        }
    }

    /// <summary>
    /// ⭐ Tuning T-4 — the per-world ring of the last <see cref="Capacity"/> shots (a typed ring, not the shared 500-event log). Held
    /// beside the world (<see cref="For"/>), so no system needs a singleton registered and a world without shots costs nothing.
    /// Single-threaded: written by the combat systems on the main thread, read by the debug API on the same thread.
    /// </summary>
    public sealed class ShotLog
    {
        public const int Capacity = 256;
        private static readonly ConditionalWeakTable<EntityRepository, ShotLog> s_logs = new();

        private readonly ShotRecord?[] _ring = new ShotRecord?[Capacity];
        private readonly Dictionary<(int Index, int Gen), ShotRecord> _byBullet = new();
        private long _next;
        private long _rev;

        /// <summary>The shot log of <paramref name="world"/>, created on first use.</summary>
        public static ShotLog For(EntityRepository world) => s_logs.GetValue(world, _ => new ShotLog());

        /// <summary>The log only if <paramref name="world"/> already has one (readers never create it).</summary>
        public static ShotLog? Peek(EntityRepository world) => s_logs.TryGetValue(world, out var log) ? log : null;

        public long Count => _next;

        /// <summary>⭐ CE-3518 — bumped by every change a reader could see: <see cref="Add"/>, <c>End</c>, <c>EndCarried</c>. A quiet step leaves it alone (the forward reads this one long).</summary>
        public long Revision => _rev;

        /// <summary>Records a new round; evicts the oldest past <see cref="Capacity"/>.</summary>
        public ShotRecord Add(ShotRecord r)
        {
            var record = new ShotRecord
            {
                Seq = _next, Tick = r.Tick, Shooter = r.Shooter, Target = r.Target, Bullet = r.Bullet, WeaponIndex = r.WeaponIndex,
                Muzzle = r.Muzzle, Aim = r.Aim, Ordinal = r.Ordinal, Ammo = r.Ammo, BurstId = r.BurstId, BurstRounds = r.BurstRounds, BurstIndex = r.BurstIndex, RequestId = r.RequestId,   // ⭐ CE-11033 · CE-3533
                 Sigma = r.Sigma, Deflection = r.Deflection,
                Penetration = r.Penetration, PenetrationSource = r.PenetrationSource, Damage = r.Damage,
                RaisedAt = r.RaisedAt, FiredAt = r.FiredAt, CaughtUpSeconds = r.CaughtUpSeconds, OwedFrames = r.OwedFrames, CaughtUpFrames = r.CaughtUpFrames, FrameDt = r.FrameDt,
            };
            record.Owner = this;
            record.Rev = ++_rev;
            int slot = (int)(_next % Capacity);
            if (_ring[slot] is { } evicted) _byBullet.Remove(Key(evicted.Bullet));
            _ring[slot] = record;
            _byBullet[Key(record.Bullet)] = record;
            _next++;
            return record;
        }

        /// <summary>
        /// ⭐ CE-3518 (DESIGN_Threaded_Simulation_Presentation §13.2a) — the records that changed after <paramref name="rev"/> (added or ended), as VALUE
        /// copies in Seq order, with the revision they bring the reader up to; null when nothing changed (no allocation). The sim thread's read for the
        /// forward into the presentation world.
        /// </summary>
        public LogDelta<ShotRecord>? DeltaSince(long rev)
        {
            if (_rev == rev) return null;
            long first = Math.Max(0, _next - Capacity);
            int n = 0;
            for (long s = first; s < _next; s++) if (_ring[(int)(s % Capacity)] is { } r && r.Rev > rev) n++;
            var copies = new ShotRecord[n];
            int i = 0;
            for (long s = first; s < _next; s++) if (_ring[(int)(s % Capacity)] is { } r && r.Rev > rev) copies[i++] = r.CloneValue();
            return new LogDelta<ShotRecord>(_rev, copies);
        }

        /// <summary>
        /// ⭐ CE-3518 — the presentation world's side: upsert <paramref name="delta"/>'s records by Seq into THIS log's own ring (a record ended later
        /// replaces its earlier copy), keeping the by-bullet index and the count consistent. The records are the delta's copies — never the sim's objects.
        /// </summary>
        public void Merge(LogDelta<ShotRecord> delta)
        {
            foreach (var r in delta.Records)
            {
                if (r.Seq < _next - Capacity) continue;                       // already evicted by newer ones
                int slot = (int)(r.Seq % Capacity);
                var old = _ring[slot];
                if (old != null && old.Seq > r.Seq) continue;                 // the slot holds a newer round
                if (old != null) _byBullet.Remove(Key(old.Bullet));
                r.Owner = this;
                _ring[slot] = r;
                _byBullet[Key(r.Bullet)] = r;
                if (r.Seq >= _next) _next = r.Seq + 1;
            }
            if (delta.UpTo > _rev) _rev = delta.UpTo;
        }

        /// <summary>The live record of <paramref name="bullet"/>, or null (evicted, or fired before the log existed).</summary>
        public ShotRecord? Of(Entity bullet) => _byBullet.TryGetValue(Key(bullet), out var r) && r.Outcome == ShotOutcome.InFlight ? r : null;

        /// <summary>⭐ <c>CE-3117</c> — the record numbered <paramref name="seq"/>, if it is still in the ring (no allocation).</summary>
        public ShotRecord? At(long seq) =>
            seq >= 0 && seq < _next && seq >= _next - Capacity && _ring[(int)(seq % Capacity)] is { } r && r.Seq == seq ? r : null;

        /// <summary>The last <paramref name="last"/> records, newest first.</summary>
        public IReadOnlyList<ShotRecord> Recent(int last)
        {
            var list = new List<ShotRecord>();
            for (long s = _next - 1; s >= 0 && s >= _next - Capacity && list.Count < last; s--)
                if (_ring[(int)(s % Capacity)] is { } r) list.Add(r);
            return list;
        }

        internal static void End(ShotRecord r, ShotOutcome outcome, uint tick, Vector3? at)
        {
            r.Outcome = outcome; r.EndTick = tick; r.EndPoint = at;
            if (r.Owner is { } log) r.Rev = ++log._rev;   // ⭐ CE-3518 — the forward sends an ended round again
        }

        /// <summary>
        /// Ends <paramref name="r"/> at <paramref name="at"/>, listing every terrain crossing from the muzzle to there — carried the same
        /// way the hit is (from the muzzle, so it is exact whatever the raycast latency).
        /// </summary>
        internal static void EndCarried(ShotRecord r, ShotOutcome outcome, uint tick, Vector3 at, Fdp.Toolkit.World.IWorldQuery? terrain,
            in Components.BallisticProjectile proj)
        {
            if (terrain != null && (proj.TerrainFlags & 1) != 0)
            {
                float d = proj.Damage, p = proj.Penetration;
                r.Crossings.Clear();
                // a stopped round is frozen exactly AT the wall's face — carry a few centimetres on, so the crossing that stopped it is listed
                var to = outcome == ShotOutcome.StoppedByTerrain && Vector3.DistanceSquared(at, proj.Muzzle) > 1e-6f
                    ? at + Vector3.Normalize(at - proj.Muzzle) * 0.05f : at;
                TerrainPenetration.Carry(terrain, proj.Muzzle, to, ref d, ref p, out _, r.Crossings);
            }
            End(r, outcome, tick, at);
        }

        private static (int, int) Key(Entity e) => (e.Index, e.Generation);
    }
}
