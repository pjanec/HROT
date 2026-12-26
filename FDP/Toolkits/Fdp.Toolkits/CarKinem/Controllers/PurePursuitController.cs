using System;
using System.Numerics;
using CarKinem.Core;

namespace CarKinem.Controllers
{
    /// <summary>
    /// Pure Pursuit steering controller.
    /// Geometric path-following using lookahead point.
    /// </summary>
    public static class PurePursuitController
    {
        /// <summary>
        /// Calculate steering angle for Pure Pursuit.
        /// </summary>
        /// <param name="currentPos">Current vehicle position</param>
        /// <param name="currentForward">Current heading (normalized)</param>
        /// <param name="desiredVelocity">Desired velocity vector</param>
        /// <param name="currentSpeed">Current speed (m/s)</param>
        /// <param name="wheelBase">Distance between axles (meters)</param>
        /// <param name="lookaheadMin">Minimum lookahead distance (meters)</param>
        /// <param name="lookaheadMax">Maximum lookahead distance (meters)</param>
        /// <param name="maxSteerAngle">Maximum steering angle (radians)</param>
        /// <returns>Steering angle (radians)</returns>
        public static float CalculateSteering(
            Vector2 currentPos,
            Vector2 currentForward,
            Vector2 desiredVelocity,
            float currentSpeed,
            float wheelBase,
            float lookaheadMin,
            float lookaheadMax,
            float maxSteerAngle,
            bool isReversing)
        {
            Vector2 referenceForward = isReversing ? -currentForward : currentForward;

            // 1. Calculate dynamic lookahead distance
            float lookaheadTime = 0.5f; // Default: 0.5s
            float lookaheadDist = MathF.Max(
                lookaheadMin,
                MathF.Min(lookaheadMax, MathF.Abs(currentSpeed) * lookaheadTime)
            );
            
            // 2. Calculate lookahead point
            Vector2 lookaheadPoint;
            if (desiredVelocity.LengthSquared() < 0.01f)
            {
                // Stopped: maintain heading
                lookaheadPoint = currentPos + referenceForward * lookaheadDist;
            }
            else
            {
                // Moving: follow desired velocity direction
                Vector2 desiredDir = Vector2.Normalize(desiredVelocity);
                lookaheadPoint = currentPos + desiredDir * lookaheadDist;
            }
            
            // 3. Calculate signed angle to lookahead point
            Vector2 toLookahead = lookaheadPoint - currentPos;
            float alpha = VectorMath.SignedAngle(referenceForward, toLookahead);
            
            // 4. Compute curvature (bicycle model)
            // Curvature k = 2 * sin(alpha) / Ld
            // ⭐⭐ CE-3877 (ui's NOTE_Ui_To_Backend_Truck_Move_Blocked_In_Verify) — a lookahead point BEHIND the hull (|alpha| > 90°) is turned toward at the
            //   tightest curvature (sin taken as ±1), never by sin(alpha): that tends to 0 as the point comes round to dead astern, so a hull ordered to a point
            //   exactly behind it steered 0 and drove straight AWAY until the stall watchdog failed it. 📌 tut-15-the-sortie: a box truck facing north, ordered
            //   150 m due south, drove 60 m north and was FailedBlocked at 222 s; it turned only where a rounding error happened to put the point off the centre line.
            //   Exactly astern (det ±0) the side is the sign Atan2 gives — deterministic for the same input on every host.
            float sinAlpha = MathF.Abs(alpha) > MathF.PI * 0.5f ? (alpha >= 0f ? 1f : -1f) : MathF.Sin(alpha);
            float kappa = (2.0f * sinAlpha) / lookaheadDist;
            
            // 5. Convert curvature to steering angle
            // tan(delta) = k * L
            float steerAngle = MathF.Atan(kappa * wheelBase);

            if (isReversing)
            {
                steerAngle = -steerAngle;
            }
            
            // 6. Clamp to vehicle limits
            return Math.Clamp(steerAngle, -maxSteerAngle, maxSteerAngle);
        }
    }
}
