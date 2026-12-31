using System;
using System.Numerics;
using CarKinem.Core;

namespace CarKinem.Controllers
{
    /// <summary>
    /// ⭐⭐ <c>CE-3286</c> (R-3025; 📄 docs/designs/motion-models/DESIGN_Motion_Domains.md §5f) — a ground vehicle the wall guard holds BACKS OUT:
    /// against the held motion, on full lock with the nose swinging toward its path, until <see cref="HullClearance.WayOnClear"/> says the
    /// follower can drive on — the reverse leg of a three-point turn. Its state is the watchdog's own <see cref="FrustrationTicks"/> (the
    /// recovery is the watchdog's remedy for a held hull); <c>CarKinematicsSystem</c> drives it, <c>NavigationExecutionSystem</c> does not count
    /// a recovering hull as stuck. Bounded: <see cref="MaxRecoveries"/> tries a move, then the held hull is the watchdog's again.
    /// </summary>
    public static class HullRecovery
    {
        /// <summary>How long the guard holds a hull before it backs out (s).</summary>
        public const float HoldSeconds = 0.5f;

        /// <summary>The recovery's speed (m/s), capped by the hull's <see cref="VehicleParams.MaxSpeedRev"/> when it backs and has one.</summary>
        public const float SpeedMps = 2f;

        /// <summary>The longest one try drives, in hull lengths.</summary>
        public const float MaxHullLengths = 2f;

        /// <summary>Tries a move — then the watchdog's replan / <c>FailedBlocked</c> as before.</summary>
        public const byte MaxRecoveries = 3;

        /// <summary>How far a try drives between two exit tests (m).</summary>
        public const float CheckEveryM = 0.25f;

        /// <summary>Below this (m/s) a hull is standing — a standing start on a new move is checked before it drives.</summary>
        public const float StandingSpeed = 0.1f;

        /// <summary>Is this a move the hull is driving (a path or a point, not arrived, not held at a door)?</summary>
        public static bool Driving(in NavState nav)
            => (nav.Mode == KinematicsMode.CustomTrajectory || nav.Mode == KinematicsMode.Direct || nav.Mode == KinematicsMode.None)
               && nav.TargetSpeed > 0f && nav.HasArrived == 0 && nav.IsBlocked == 0;

        /// <summary>A key for the move (its path and destination), never 0 — so a standing start is checked once per move.</summary>
        public static int MoveKey(in NavState nav)
            => Fdp.Core.StableHash.Combine(nav.TrajectoryId, (int)MathF.Round(nav.FinalDestination.X * 10f), (int)MathF.Round(nav.FinalDestination.Y * 10f)) | 1;   // ⭐ CE-3303 — it lands in FrustrationTicks: not HashCode (seeded per process)

        /// <summary>
        /// Start a try: drive <paramref name="dir"/> (−1 back, +1 forward — against the held motion) with the wheels locked so the nose swings
        /// toward <paramref name="toAim"/>; the next try steers the other way; after a try held at once, straight.
        /// </summary>
        public static void Begin(ref FrustrationTicks ft, sbyte dir, Vector2 fwd, Vector2 toAim)
        {
            float cross = fwd.X * toAim.Y - fwd.Y * toAim.X;
            int nose = cross >= 0f ? 1 : -1;                  // +1: the nose should swing left (counter-clockwise)
            if ((ft.Recoveries & 1) == 1) nose = -nose;
            ft.RecoverDir = dir;
            ft.RecoverSteer = (sbyte)(dir < 0 ? -nose : nose);   // backing, the yaw rate has the speed's sign: steer the other way
            if (ft.StraightNext != 0) { ft.RecoverSteer = 0; ft.StraightNext = 0; }
            ft.RecoverMetres = 0f;
            ft.RecoverCheckedMetres = 0f;
            ft.WallHeldSeconds = 0f;
            ft.WideM = 0f;
        }

        /// <summary>⭐ <c>CE-18116</c> — how far a hull may swing wide of its path past the spot that held it (m), nearest first; each is tried to both sides.</summary>
        public const float WideStepM = 0.5f, WideMaxM = 4f;

        /// <summary>⭐ <c>CE-13369</c> — the same round a PARKED vehicle (m): it need not stand on the path, so the free side can lie farther off it (📌 ir-dispatch: the path in the middle of the street,
        /// the police car 2.8 m beside it, 5.5 m to the free side).</summary>
        public const float WideMaxParkedM = 7f;

        /// <summary>⭐ <c>CE-18116</c> — how far past the held spot the way on must be clear, in hull lengths: the tail has to be round the corner too. The shift holds for two of them.</summary>
        public const float PastHullLengths = 3f, WideHullLengths = 2f;

        /// <summary>⭐ <c>CE-18116</c> — a try on full lock held before this (m) was held at once.</summary>
        public const float TryMinM = 0.5f;

        /// <summary>⭐ <c>CE-18116</c> — the room (m) the rehearsed way on keeps on every side of the hull.</summary>
        public const float WayOnMarginM = 0.1f;

        /// <summary>The path shift (m, + left) in force at the hull's progress; 0 = none.</summary>
        public static float WideAt(in FrustrationTicks ft, in NavState nav, float s)
            => ft.WideM != 0f && ft.WideTrajectoryId == nav.TrajectoryId && s < ft.WideUntilS ? ft.WideM : 0f;

        /// <summary>⭐ <c>CE-13369</c> — is the hull on its way round a parked vehicle (from the way found to the point past it)?</summary>
        public static bool Passing(in FrustrationTicks ft, in NavState nav)
            => ft.PastParkedM > 0f && ft.RecoverDir == 0 && ft.WideTrajectoryId == nav.TrajectoryId && nav.ProgressS < ft.WideUntilS;

        /// <summary>⭐ <c>CE-13369</c> — how long a vehicle stands behind a parked one before it goes round (s), and how often it looks again (s).</summary>
        public const float GoRoundAfterSeconds = 3f, LookAgainSeconds = 1f;

        /// <summary>⭐ <c>CE-18116</c> — a hull that backed is that much further back ON ITS PATH too. ⛔ Was: its progress stayed at the held spot, so after 8 m of backing it still aimed past
        /// the corner and cut it again. The watchdog's best progress goes back with it: regaining the ground is no stall.</summary>
        public static NavState Rewound(in NavState nav, in FrustrationTicks ft)
        {
            var n = nav;
            if (ft.RecoverDir < 0 && nav.Mode == KinematicsMode.CustomTrajectory) n.ProgressS = MathF.Max(0f, nav.ProgressS - ft.RecoverMetres);
            if (ft.RecoverDir > 0 && nav.Mode == KinematicsMode.CustomTrajectory) n.ProgressS = nav.ProgressS + ft.RecoverMetres;   // ⭐ CE-13369 — pulled out straight past the one beside it
            return n;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18116</c> — the way on for a hull that was HELD here: its path if that is clear well past the spot, else its path swung wide by the least shift that is.
        /// False: back further. ⛔ Was the path only, judged over one hull length: where the PATH runs too close round a corner the hull drove into it again for good.
        /// </summary>
        public static bool FindWayOn(Fdp.Toolkit.World.IWorldQuery world, CarKinem.Trajectory.TrajectoryPoolManager? pool, in NavState nav, in VehicleParams p, ref FrustrationTicks ft,
                                     Vector2 pos, Vector2 fwd, float z, ReadOnlySpan<ParkedHull> parked = default, bool tight = false)
        {
            // ⭐ CE-13369 — past the parked one, tail and all, and no farther: what stands beyond it is met when it is met. 📌 ir-dispatch's junction full of abandoned cars: asked for the way
            //   beyond as well, the ambulance never passed the first
            //   Half a hull more unless there is no more room to back (tight): the way back into the lane too.
            float past = ft.RecoverMetres + (ft.PastParkedM > 0f ? ft.PastParkedM + (tight ? 0f : 0.5f * p.Length) : PastHullLengths * p.Length);
            var hull = p; hull.Width += 2f * WayOnMarginM; hull.Length += 2f * WayOnMarginM;   // a rehearsal is not the drive to the centimetre
            ft.WideM = 0f;
            if (HullClearance.Touches(world, pos, fwd, z, hull.Length, hull.Width)) return false;   // still at the wall: back further
            if (ParkedHull.AnyOverlaps(parked, pos, fwd, hull.Length, hull.Width)) return false;
            if (HullClearance.WayOnClear(world, pool, in nav, in hull, pos, fwd, z, past, parked: parked))
            {
                if (ft.PastParkedM > 0f) { ft.WideUntilS = nav.ProgressS + ft.RecoverMetres + ft.PastParkedM + 0.5f * p.Length; ft.WideTrajectoryId = nav.TrajectoryId; }
                return true;
            }
            if (nav.Mode != KinematicsMode.CustomTrajectory) return false;
            float until = nav.ProgressS + ft.RecoverMetres + (ft.PastParkedM > 0f ? ft.PastParkedM + 0.5f * p.Length : WideHullLengths * p.Length);   // half a hull more: turning back in at once its tail would sweep the parked one
            for (float w = WideStepM; w <= (ft.PastParkedM > 0f ? WideMaxParkedM : WideMaxM) + 1e-3f; w += WideStepM)
                for (int side = 0; side < 2; side++)
                {
                    float shift = side == 0 ? w : -w;
                    if (!HullClearance.WayOnClear(world, pool, in nav, in hull, pos, fwd, z, past, shift, until, parked)) continue;
                    ft.WideM = shift; ft.WideUntilS = until; ft.WideTrajectoryId = nav.TrajectoryId;
                    return true;
                }
            return false;
        }

        /// <summary>End a try (the way is clear, it is blocked, or it drove its limit).</summary>
        public static void End(ref FrustrationTicks ft, bool clear)
        {
            // ⭐ CE-18116 — beside a wall, full lock swings the hull's end into it at once, to either side: such a try is no try, the next one goes STRAIGHT (and always counts, so it stays bounded).
            //   ⛔ Was: all three tries spent within 0.2 s
            bool atOnce = !clear && ft.RecoverSteer != 0 && ft.RecoverMetres < TryMinM;
            ft.RecoverDir = 0;
            ft.RecoverSteer = 0;
            ft.WallHeldSeconds = 0f;
            if (atOnce) ft.StraightNext = 1;
            else if (ft.Recoveries < byte.MaxValue) ft.Recoveries++;
        }

        /// <summary>The speed of a try (m/s, signed).</summary>
        public static float Speed(in VehicleParams p, sbyte dir)
            => dir < 0 ? -(p.MaxSpeedRev > 0f ? MathF.Min(SpeedMps, p.MaxSpeedRev) : SpeedMps)
                       : (p.MaxSpeedFwd > 0f ? MathF.Min(SpeedMps, p.MaxSpeedFwd) : SpeedMps);
    }
}
