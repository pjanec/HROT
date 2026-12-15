using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>
    /// ⭐⭐ <c>CE-3210</c> (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-6) — the damage each PART of a body has taken:
    /// a level 0–255 per part id of its plan (a person's ten). ONE component for a man's wounds and (S2) a vehicle's compartments. Written by
    /// the node that owns <c>Health</c> (the Brain, <c>HealthApplicationSystem</c>), replicated beside it (Brain group, <c>dtPartDamage</c>);
    /// every node DERIVES the consequences (<see cref="Wounds"/>) — never stored. Added on the first part hit.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.PartDamage)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public unsafe struct PartDamage
    {
        public const int MaxParts = 16;

        /// <summary>The body plan the levels index (<see cref="BodyPlan"/>).</summary>
        public BodyPlan Plan;

        /// <summary>The damage level per part id (0 none … 255 destroyed).</summary>
        public fixed byte Levels[MaxParts];

        public readonly byte LevelOf(byte part) => part < MaxParts ? Levels[part] : (byte)0;

        /// <summary>Sets <paramref name="part"/>'s level outright (an authored damage, Initial state S5); a part id out of range is ignored.</summary>
        public void Set(byte part, byte level)
        {
            if (part >= MaxParts) return;
            Levels[part] = level;
        }

        /// <summary>Adds <paramref name="amount"/> to <paramref name="part"/>'s level, saturating at 255.</summary>
        public void Add(byte part, int amount)
        {
            if (part >= MaxParts || amount <= 0) return;
            Levels[part] = (byte)System.Math.Min(255, Levels[part] + amount);
        }

        /// <summary>The level a hit of <paramref name="damage"/> adds to its part, against the body's <paramref name="maxHealth"/>: the
        /// share of the whole body's health × 255 (a quarter of a man's health in one limb ⇒ 64, the starter wound threshold).</summary>
        public static int LevelFor(float damage, float maxHealth)
            => damage <= 0f ? 0 : maxHealth <= 0f ? 255 : (int)MathF.Ceiling(System.Math.Clamp(damage / maxHealth, 0f, 1f) * 255f);
    }

    /// <summary>⭐ <c>CE-3210</c> (HL-8) — what left a mark.</summary>
    public enum HitMarkKind : byte
    {
        Bullet = 1, Fragment = 2, Burn = 3, Penetration = 4,
        /// <summary>⭐ <c>CE-4649</c> (bows BW-5) — an ARROW stuck in the part (the viewer draws a shaft out of it, in the part's frame, so it stays when he falls).</summary>
        Arrow = 5,
        /// <summary>⭐ <c>CE-4649</c> — a crossbow BOLT stuck in the part.</summary>
        Bolt = 6,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3210</c> (HL-8; 🔒 user: "Bullet holes or shrapnel fragment hit points could be published and replicated in a fixed size
    /// array component that is created only if the entity was hit; owned by muscle") — where rounds struck a body: a RING of
    /// <see cref="Capacity"/> marks, each a part, a point INSIDE that part (−0.5 … 0.5, quantised), the face, the kind and a running
    /// sequence. Written by the MUSCLE (the node that resolves the hit), replicated to every node (<c>dtHitMarks</c>); a viewer draws blood
    /// or a hole on the part, where it moves with the arm or turns with the turret, and keeps what it has seen by <see cref="NextSeq"/>.
    /// Added on the first hit; never saved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.HitMarks)]
    [DataPolicy(DataPolicy.NoScenario)]
    public unsafe struct HitMarks
    {
        public const int Capacity = 24;

        /// <summary>The sequence the NEXT mark gets (the count ever written; the ring holds the last <see cref="Capacity"/>).</summary>
        public ushort NextSeq;

        public fixed byte Parts[Capacity];
        public fixed short X[Capacity];
        public fixed short Y[Capacity];
        public fixed short Z[Capacity];
        public fixed byte Faces[Capacity];
        public fixed byte Kinds[Capacity];

        /// <summary>⭐ CE-11113 — APPENDED: per mark the kit part (box) it entered, PLUS ONE (0 = unknown: a person, or an older sender); the point is relative to THAT box.</summary>
        public fixed byte Boxes[Capacity];

        /// <summary>⭐ <c>CE-11119</c> — APPENDED: per mark the round's TRAVEL direction in the struck BOX's own axes (the frame the stored point is in), a unit vector as three sbytes (× 127) at 3 × slot; all 0 = unknown (a fragment, a person, an older sender). A client turns it into the mark's frame with the part's static rotation (<c>HitMarkPlace</c>).</summary>
        public fixed sbyte Dirs[Capacity * 3];

        /// <summary>How many slots hold a mark.</summary>
        public readonly int Count => System.Math.Min((int)NextSeq, Capacity);

        /// <summary>Writes a mark over the oldest: <paramref name="local"/> is the point in the part's unit box (−0.5 … 0.5).</summary>
        public void Add(byte part, Vector3 local, byte face, HitMarkKind kind, byte box = 0, Vector3 dir = default)
        {
            int i = NextSeq % Capacity;
            Parts[i] = part;
            X[i] = Quantise(local.X); Y[i] = Quantise(local.Y); Z[i] = Quantise(local.Z);
            Faces[i] = face;
            Kinds[i] = (byte)kind;
            Boxes[i] = box;
            var (dx, dy, dz) = QuantiseDir(dir);
            Dirs[3 * i] = dx; Dirs[3 * i + 1] = dy; Dirs[3 * i + 2] = dz;
            NextSeq = (ushort)(NextSeq + 1);
        }

        /// <summary>The mark with sequence <paramref name="seq"/> if it is still in the ring.</summary>
        public readonly bool TryGet(int seq, out byte part, out Vector3 local, out byte face, out HitMarkKind kind)
        {
            part = 0; local = default; face = 0; kind = 0;
            if (seq < 0 || seq >= NextSeq || seq < NextSeq - Capacity) return false;
            int i = seq % Capacity;
            part = Parts[i]; local = new Vector3(Unquantise(X[i]), Unquantise(Y[i]), Unquantise(Z[i])); face = Faces[i]; kind = (HitMarkKind)Kinds[i];
            return true;
        }

        /// <summary>⭐ CE-11113 — the box ordinal (kit part index + 1; 0 unknown) of the mark with sequence <paramref name="seq"/>, or 0 when it is not in the ring.</summary>
        public readonly byte BoxOf(int seq) => seq < 0 || seq >= NextSeq || seq < NextSeq - Capacity ? (byte)0 : Boxes[seq % Capacity];

        /// <summary>⭐ CE-11119 — the travel direction (box axes, unit) of the mark with sequence <paramref name="seq"/>; <see cref="Vector3.Zero"/> when unknown or not in the ring.</summary>
        public readonly Vector3 DirOf(int seq)
        {
            if (seq < 0 || seq >= NextSeq || seq < NextSeq - Capacity) return default;
            int i = seq % Capacity;
            var v = new Vector3(Dirs[3 * i], Dirs[3 * i + 1], Dirs[3 * i + 2]);
            return v == Vector3.Zero ? v : Vector3.Normalize(v);
        }

        /// <summary>⭐ CE-11119 — sets the stored direction of slot <paramref name="seq"/> % capacity exactly (the ingress: the wire's three values, no re-normalising).</summary>
        public void SetDirRaw(int seq, short x, short y, short z)
        {
            int i = seq % Capacity;
            Dirs[3 * i] = (sbyte)System.Math.Clamp((int)x, -127, 127); Dirs[3 * i + 1] = (sbyte)System.Math.Clamp((int)y, -127, 127); Dirs[3 * i + 2] = (sbyte)System.Math.Clamp((int)z, -127, 127);
        }

        /// <summary>⭐ CE-11119 — the stored three sbytes of the mark with sequence <paramref name="seq"/> (the wire form; zeros when unknown / not in the ring).</summary>
        public readonly (sbyte X, sbyte Y, sbyte Z) DirRaw(int seq)
        {
            if (seq < 0 || seq >= NextSeq || seq < NextSeq - Capacity) return default;
            int i = seq % Capacity;
            return (Dirs[3 * i], Dirs[3 * i + 1], Dirs[3 * i + 2]);
        }

        /// <summary>A direction as three sbytes (× 127 of the unit vector); (0, 0, 0) for a zero / non-finite input.</summary>
        public static (sbyte X, sbyte Y, sbyte Z) QuantiseDir(Vector3 d)
        {
            float l = d.Length();
            if (!(l > 1e-6f) || !float.IsFinite(l)) return default;
            d /= l;
            return ((sbyte)System.Math.Clamp((int)MathF.Round(d.X * 127f), -127, 127), (sbyte)System.Math.Clamp((int)MathF.Round(d.Y * 127f), -127, 127), (sbyte)System.Math.Clamp((int)MathF.Round(d.Z * 127f), -127, 127));
        }

        public static short Quantise(float v) => (short)System.Math.Clamp((int)MathF.Round(v * 65534f), short.MinValue, short.MaxValue);
        public static float Unquantise(short q) => q / 65534f;
    }

    /// <summary>⭐ <c>CE-3210</c> (HL-8) — the one writer of <see cref="HitMarks"/>: adds the component on a body's first mark.</summary>
    public static class HitMarksWriter
    {
        public static void Mark(EntityRepository repo, Entity body, byte part, Vector3 local, byte face, HitMarkKind kind, byte box = 0, Vector3 dir = default)
        {
            if (part == PersonPart.None || !repo.IsAlive(body) || !repo.IsComponentTypeRegistered<HitMarks>()) return;
            if (!repo.HasComponent<HitMarks>(body))
            {
                // N-11 (CE-4473) — added with its final value: inside the brains' parallel phase an add is deferred
                var fresh = new HitMarks();
                fresh.Add(part, local, face, kind, box, dir);
                repo.AddComponent(body, fresh);
                return;
            }
            repo.GetComponentRW<HitMarks>(body).Add(part, local, face, kind, box, dir);
        }
    }
}
