using System;
using System.Numerics;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-2 (CE-4784; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g-B2, D-194) — THE point-mass exterior ballistics of a human-aimed round: gravity
    /// plus drag from the standard <b>G7</b> reference curve and the round's ballistic coefficient. ONE integrator serves the flight
    /// (<c>BallisticsSystem</c>, every tick) and the ZERO (<see cref="ZeroAngle"/>, the man's brain, per press), so the zero is exact by construction.
    /// <para>⭐ Pure and static, no state: safe in every parallel phase, 0 B. <c>float</c> throughout, no fused multiply-add (the same bits on every CPU the
    /// JIT does not fuse on). RK4 in fixed substeps of at most <see cref="MaxSubstep"/> over any dt, so the dynamic sim step changes the flight by &lt; 1 cm.</para>
    /// </summary>
    public static class PointMass
    {
        /// <summary>ICAO standard sea-level air density (kg/m³) and speed of sound (m/s).</summary>
        public const float AirDensity = 1.225f, SpeedOfSound = 340.3f;
        /// <summary>One lb/in² in kg/m² — a G7 ballistic coefficient as published (lb/in²) to SI.</summary>
        public const float LbPerSqInToKgPerSqM = 703.0696f;
        /// <summary>The largest RK4 substep (s): 1/240 s — a 60 Hz tick is 4 of them.</summary>
        public const float MaxSubstep = 1f / 240f;
        /// <summary>Gravity (m/s², down −Z) — THE one the arc rounds use (<see cref="CombatConstants.Gravity"/>), never a second value.</summary>
        public const float Gravity = CombatConstants.Gravity;

        // ── the G7 reference drag curve: Cd vs Mach (the standard table, linearly interpolated) ─────────────────────────────────────────────
        private static readonly float[] Mach =
        {
            0.00f, 0.05f, 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.35f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.65f, 0.70f, 0.725f, 0.75f, 0.775f, 0.80f, 0.825f,
            0.85f, 0.875f, 0.90f, 0.925f, 0.95f, 0.975f, 1.00f, 1.025f, 1.05f, 1.075f, 1.10f, 1.125f, 1.15f, 1.20f, 1.25f, 1.30f, 1.35f, 1.40f, 1.50f, 1.55f,
            1.60f, 1.65f, 1.70f, 1.75f, 1.80f, 1.85f, 1.90f, 1.95f, 2.00f, 2.05f, 2.10f, 2.15f, 2.20f, 2.25f, 2.30f, 2.35f, 2.40f, 2.45f, 2.50f, 2.55f,
            2.60f, 2.65f, 2.70f, 2.75f, 2.80f, 2.85f, 2.90f, 2.95f, 3.00f, 3.10f, 3.20f, 3.30f, 3.40f, 3.50f, 3.60f, 3.70f, 3.80f, 3.90f, 4.00f, 4.20f,
            4.40f, 4.60f, 4.80f, 5.00f,
        };
        private static readonly float[] Cd =
        {
            0.1198f, 0.1197f, 0.1196f, 0.1194f, 0.1193f, 0.1194f, 0.1194f, 0.1194f, 0.1193f, 0.1193f, 0.1194f, 0.1193f, 0.1194f, 0.1197f, 0.1202f, 0.1207f, 0.1215f, 0.1226f, 0.1242f, 0.1266f,
            0.1306f, 0.1368f, 0.1464f, 0.1660f, 0.2054f, 0.2993f, 0.3803f, 0.4015f, 0.4043f, 0.4034f, 0.4014f, 0.3987f, 0.3955f, 0.3884f, 0.3810f, 0.3732f, 0.3657f, 0.3580f, 0.3440f, 0.3376f,
            0.3315f, 0.3260f, 0.3209f, 0.3160f, 0.3117f, 0.3078f, 0.3042f, 0.3010f, 0.2980f, 0.2951f, 0.2922f, 0.2892f, 0.2864f, 0.2835f, 0.2807f, 0.2779f, 0.2752f, 0.2725f, 0.2697f, 0.2670f,
            0.2643f, 0.2615f, 0.2588f, 0.2561f, 0.2533f, 0.2506f, 0.2479f, 0.2451f, 0.2424f, 0.2368f, 0.2313f, 0.2258f, 0.2205f, 0.2154f, 0.2106f, 0.2060f, 0.2017f, 0.1975f, 0.1935f, 0.1861f,
            0.1793f, 0.1730f, 0.1672f, 0.1618f,
        };

        /// <summary>The G7 drag coefficient at <paramref name="mach"/> (clamped to the table's ends).</summary>
        public static float G7Cd(float mach)
        {
            if (!(mach > Mach[0])) return Cd[0];
            int last = Mach.Length - 1;
            if (mach >= Mach[last]) return Cd[last];
            int lo = 0, hi = last;
            while (hi - lo > 1) { int mid = (lo + hi) >> 1; if (Mach[mid] <= mach) lo = mid; else hi = mid; }
            float t = (mach - Mach[lo]) / (Mach[hi] - Mach[lo]);
            return Cd[lo] + t * (Cd[hi] - Cd[lo]);
        }

        /// <summary>The G7 coefficient of <paramref name="ammo"/> fired from <paramref name="mount"/>: the round's profile for this weapon, else its generic one (the
        /// <c>FireSolution.ChargesOf</c> rule); 0 = none ⇒ no point-mass flight.</summary>
        public static float G7BcOf(Fdp.Interfaces.ITkbDatabase? db, Fdp.Toolkit.Tkb.Domain.WeaponMountDto mount, long ammo)
        {
            if (db == null || ammo == 0 || !db.TryGetByType(ammo, out var t) || t == null) return 0f;
            float generic = 0f;
            foreach (var (type, _, data) in t.GetAllDescriptors())
            {
                if (type != typeof(Fdp.Toolkit.Tkb.Domain.AmmoWeaponBallisticsDto) || data is not Fdp.Toolkit.Tkb.Domain.AmmoWeaponBallisticsDto b || b.G7Bc <= 0f) continue;
                if (b.WeaponGuid != 0 && unchecked((ulong)b.WeaponGuid) == mount.WeaponGuid) return b.G7Bc;
                if (b.WeaponGuid == 0 && generic == 0f) generic = b.G7Bc;
            }
            return generic;
        }

        /// <summary>The round's drag factor k (1/m): its deceleration is <c>k · Cd_G7(M) · |v|²</c>. <c>k = ρ·π / (8 · BC_SI)</c>. 0 for no coefficient.</summary>
        public static float DragK(float g7BcLbPerSqIn) => g7BcLbPerSqIn > 0f ? AirDensity * MathF.PI / (8f * g7BcLbPerSqIn * LbPerSqInToKgPerSqM) : 0f;

        /// <summary>The acceleration of a round at <paramref name="v"/> (gravity + G7 drag) in CALM air.</summary>
        public static Vector3 Acceleration(Vector3 v, float k)
        {
            var a = new Vector3(0f, 0f, -Gravity);
            if (k <= 0f) return a;
            float speed = v.Length();
            if (speed <= 0f) return a;
            float drag = k * G7Cd(speed / SpeedOfSound) * speed;
            return a - v * drag;
        }

        /// <summary>⭐ CE-4810 G4-1 (marksmanship §27) — the acceleration in a WIND <paramref name="wind"/> (m/s, X east / Y north, the air's own velocity; vertical 0): drag acts on the
        /// AIR-RELATIVE velocity <c>v − w</c> — <c>g − k·Cd(|v−w|/c)·|v−w|·(v−w)</c>. Wind 0 ⇒ exactly <see cref="Acceleration(Vector3, float)"/> (the same floats).</summary>
        public static Vector3 Acceleration(Vector3 v, float k, Vector2 wind)
        {
            if (wind == Vector2.Zero) return Acceleration(v, k);
            var a = new Vector3(0f, 0f, -Gravity);
            if (k <= 0f) return a;
            var rel = new Vector3(v.X - wind.X, v.Y - wind.Y, v.Z);
            float speed = rel.Length();
            if (speed <= 0f) return a;
            float drag = k * G7Cd(speed / SpeedOfSound) * speed;
            return a - rel * drag;
        }

        /// <summary>⭐ The flight over <paramref name="dt"/>: RK4 in equal substeps of at most <see cref="MaxSubstep"/>. Returns the displacement; <paramref name="v"/>
        /// becomes the end velocity. 0 B.</summary>
        public static Vector3 Step(ref Vector3 v, float dt, float k) => Step(ref v, dt, k, Vector2.Zero);

        /// <summary>⭐ CE-4810 G4-1 — the same flight in a steady <paramref name="wind"/> (see <see cref="Acceleration(Vector3, float, Vector2)"/>); wind 0 ⇒ the calm flight bit for bit.</summary>
        public static Vector3 Step(ref Vector3 v, float dt, float k, Vector2 wind)
        {
            if (!(dt > 0f)) return Vector3.Zero;
            int n = (int)MathF.Ceiling(dt / MaxSubstep);
            if (n < 1) n = 1;
            float h = dt / n;
            var d = Vector3.Zero;
            for (int i = 0; i < n; i++)
            {
                var v1 = v;                       var a1 = Acceleration(v1, k, wind);
                var v2 = v + a1 * (h * 0.5f);     var a2 = Acceleration(v2, k, wind);
                var v3 = v + a2 * (h * 0.5f);     var a3 = Acceleration(v3, k, wind);
                var v4 = v + a3 * h;              var a4 = Acceleration(v4, k, wind);
                d += (v1 + v2 * 2f + v3 * 2f + v4) * (h / 6f);
                v += (a1 + a2 * 2f + a3 * 2f + a4) * (h / 6f);
            }
            return d;
        }

        /// <summary>
        /// A shot in the vertical plane from (0, 0) at <paramref name="v0"/>, <paramref name="angle"/> above the horizontal, the line of sight tilted by
        /// <paramref name="incline"/>: flown until it is <paramref name="range"/> along the LINE OF SIGHT. <paramref name="offLine"/> = the round's distance above
        /// (+) or below (−) the sight line there (the sight line starts <paramref name="sightHeight"/> above the bore); <paramref name="time"/> its time of flight.
        /// False when it never gets there (it fell, or 10 s passed).
        /// </summary>
        public static bool Fly(float v0, float k, float angle, float range, float sightHeight, float incline, out float offLine, out float time)
        {
            var los = new Vector2(MathF.Cos(incline), MathF.Sin(incline));
            var normal = new Vector2(-los.Y, los.X);
            var v = new Vector3(v0 * MathF.Cos(angle), 0f, v0 * MathF.Sin(angle));
            var p = Vector3.Zero;
            const float h = MaxSubstep;
            time = 0f; offLine = 0f;
            for (int i = 0; i < 2400; i++)
            {
                var prev = p;
                var d = Step(ref v, h, k);
                p += d;
                time += h;
                float along = p.X * los.X + p.Z * los.Y;
                if (along >= range)
                {
                    float alongPrev = prev.X * los.X + prev.Z * los.Y;
                    float t = (range - alongPrev) / (along - alongPrev);
                    var at = prev + (p - prev) * t;
                    time -= h * (1f - t);
                    offLine = at.X * normal.X + at.Z * normal.Y - sightHeight;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-13341</c> (R-4458) — THE GUNNER'S SUPERELEVATION: the launch angle above the line of sight at which the round crosses that line at
        /// <paramref name="range"/> (m along it), the line tilted by <paramref name="incline"/> — <see cref="ZeroAngle"/> generalised, on the same
        /// integrator. A secant solve (a few flights, it runs per cannon round); bounded to −1° … +6°. 0 when the round never gets there. 0 B.
        /// </summary>
        public static float AimAngle(float v0, float k, float range, float incline)
        {
            if (!(v0 > 0f) || !(range > 0f)) return 0f;
            const float lo = -0.01745f, hi = 0.10472f;
            if (!Fly(v0, k, incline, range, 0f, incline, out float off, out _)) return 0f;
            float a = 0f, next = Math.Clamp(-off / range, lo, hi);
            for (int i = 0; i < 6; i++)
            {
                if (!Fly(v0, k, incline + next, range, 0f, incline, out float offNext, out _)) return 0f;
                float slope = next != a ? (offNext - off) / (next - a) : 0f;
                a = next; off = offNext;
                if (MathF.Abs(off) <= 0.02f || MathF.Abs(slope) < 1f) break;
                next = Math.Clamp(a - off / slope, lo, hi);
            }
            return a;
        }

        /// <summary>
        /// ⭐ The ZERO (B2-4): the launch angle above the line of sight at which the round crosses the sight line at <paramref name="zeroRange"/> — bisection on
        /// <see cref="Fly"/>, the same integrator the flight uses. Horizontal (the zero is a property of the rifle, set on a level range). 0 when it cannot reach.
        /// </summary>
        public static float ZeroAngle(float v0, float k, float zeroRange, float sightHeight = 0f)
        {
            if (!(v0 > 0f) || !(zeroRange > 0f)) return 0f;
            float lo = -0.01f, hi = 0.05f;   // −0.6° … +2.9°: every service rifle's zero inside
            if (!Fly(v0, k, hi, zeroRange, sightHeight, 0f, out float offHi, out _) || offHi < 0f) return 0f;
            for (int i = 0; i < 40; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (Fly(v0, k, mid, zeroRange, sightHeight, 0f, out float off, out _) && off >= 0f) hi = mid; else lo = mid;
            }
            return 0.5f * (lo + hi);
        }
    }
}
