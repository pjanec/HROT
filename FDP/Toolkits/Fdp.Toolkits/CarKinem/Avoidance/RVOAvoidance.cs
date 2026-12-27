using System;
using System.Numerics;
using CarKinem.Core;

namespace CarKinem.Avoidance
{
    /// <summary>
    /// RVO-Lite collision avoidance using velocity-space forces.
    /// </summary>
    public static class RVOAvoidance
    {
        /// <summary>
        /// Apply collision avoidance to preferred velocity.
        /// </summary>
        /// <param name="preferredVel">Desired velocity without avoidance</param>
        /// <param name="selfPos">Vehicle position</param>
        /// <param name="selfVel">Vehicle velocity</param>
        /// <param name="neighbors">Array of neighbor positions and velocities</param>
        /// <param name="avoidanceRadius">Danger zone radius (meters)</param>
        /// <param name="maxSpeed">Maximum allowed speed (m/s)</param>
        /// <returns>Adjusted velocity with avoidance</returns>
        /// <summary>⭐ <c>CE-18078</c> — within this lateral offset (m) of dead on, a walker held up head-on steps to his right.</summary>
        public const float HeadOnDeadBandM = 0.05f;
        /// <summary>⭐ <c>CE-18078</c> — a walker already stepping sideways faster than this (m/s) keeps his side.</summary>
        public const float SideStepKeepMps = 0.2f;

        public static Vector2 ApplyAvoidance(
            Vector2 preferredVel,
            Vector2 selfPos,
            Vector2 selfVel,
            ReadOnlySpan<(Vector2 pos, Vector2 vel)> neighbors,
            float avoidanceRadius,
            float maxSpeed,
            bool byIntent = false)
        {
            Vector2 avoidanceForce = Vector2.Zero;
            float dangerRadius = avoidanceRadius * 2.5f;
            float aheadDist = float.MaxValue; Vector2 aheadRel = Vector2.Zero;   // ⭐ CE-18078 — the nearest body ahead of the way he wants to go
            
            foreach (var (neighborPos, neighborVel) in neighbors)
            {
                Vector2 relPos = neighborPos - selfPos;
                float dist = relPos.Length();
                
                // Skip if too far or same position
                if (dist > dangerRadius || dist < 0.01f)
                    continue;
                
                if (byIntent && dist < aheadDist && Vector2.Dot(relPos, preferredVel) > 0f) { aheadDist = dist; aheadRel = relPos; }

                // Combined radius (assuming neighbor has similar radius)
                // This defines the "hard" shell
                float combinedRadius = avoidanceRadius * 2.0f;
                
                // Static Separation (Anti-Penetration)
                // If we are overlapping, push apart IMMEDIATELY regardless of velocity
                if (dist < combinedRadius)
                {
                     Vector2 dir = dist > 0.001f ? Vector2.Normalize(relPos) : new Vector2(1,0);
                     float penetration = combinedRadius - dist;
                     
                     // Strong spring force to separate
                     // Multiplier needs to be high enough to overcome P-controller drive
                     // Reduced from 20.0f to 10.0f as requested by user revert
                     avoidanceForce += -dir * (penetration * 10.0f); 
                }

                // Calculate relative velocity
                Vector2 relVel = selfVel - neighborVel;
                
                // Time-to-collision heuristic
                float relSpeed = relVel.Length();
                float ttc = dist / MathF.Max(relSpeed, 0.1f);
                
                // Determine if this neighbor is relevant for avoidance
                // "Relevant" means:
                // 1. We are moving towards them (Dot > 0) AND TTC is low
                // 2. OR We are very close (inside hard shell) - already handled above?
                // The hard shell above handles static overlap. Here we handle dynamic collision.
                
                if (Vector2.Dot(relVel, relPos) > 0f && ttc < 4.0f)
                {
                    // Repulsion inversely proportional to distance
                    Vector2 dir = Vector2.Normalize(relPos);
                    
                    // Force strength
                    // If we are stuck (velocity near zero), we need enough force to start moving away.
                    // The "preferred velocity" might be pushing us INTO the neighbor.
                    // Avoidance force must cancel that out + extra.
                    
                    Vector2 repulsion = -dir * (10.0f / (dist + 0.1f));
                    
                    // Velocity-relative lateral bias (BATCH-05 Task 3):
                    // Scale the lateral component proportionally to the relative speed,
                    // normalised by maxSpeed so the bias is contextual rather than fixed.
                    // A fixed 4.0f caused jitter at high velocities because the perturbation
                    // was disproportionate to the dynamic range of the encounter; proportional
                    // scaling ensures the lateral nudge grows/shrinks with the actual approach
                    // speed, smoothing divergence routes across the full velocity range.
                    // Calibrated at relSpeed = maxSpeed → same magnitude as the old fixed 4.0f.
                    float lateralScale = relSpeed / MathF.Max(relSpeed, maxSpeed);
                    Vector2 lateral = new Vector2(dir.Y, -dir.X) * (4.0f / (dist + 0.1f)) * lateralScale;
                    
                    avoidanceForce += repulsion + lateral;
                }
            }
            
            // Blend preferred velocity with avoidance
            Vector2 finalVel = preferredVel + avoidanceForce;

            // ⭐⭐ CE-18078 — a WALKER held up HEAD-ON steps aside. The case the note below foresaw: dead on a body, the lateral bias (scaled by his own, falling,
            //   speed) vanishes, the repulsion cancels his drive, and he stands. 📐 fl-napalm-strike on the 1 m terrain: his path ran exactly through a parked car's
            //   centre and he stood at it for 90 s (0.3 m off his line he slid past). ⇒ when almost nothing of the result is left along the way he wants to go and a body
            //   is ahead, he steps sideways at his wanted speed, away from the body's side (a fixed side when dead on: deterministic); his path takes him on once clear.
            float wantSpeed = preferredVel.Length();
            if (byIntent && aheadDist < float.MaxValue && wantSpeed > 0.1f)
            {
                var wantDir = preferredVel / wantSpeed;
                if (Vector2.Dot(finalVel, wantDir) < 0.25f * wantSpeed)
                {
                    // the side: ① the way he is ALREADY stepping (a choice re-made from his position flips each time he crosses the line and he wobbles in place —
                    //   📐 the rail's trace: ±0.2 m for 10 s); ② else away from the body; ③ dead on (within HeadOnDeadBandM) his right — deterministic
                    var right = new Vector2(wantDir.Y, -wantDir.X);
                    float stepping = Vector2.Dot(selfVel, right);
                    float sideOf = wantDir.X * aheadRel.Y - wantDir.Y * aheadRel.X;   // > 0: the body lies to his left
                    bool goRight = MathF.Abs(stepping) > SideStepKeepMps ? stepping > 0f
                                 : MathF.Abs(sideOf) > HeadOnDeadBandM ? sideOf > 0f
                                 : true;
                    finalVel = (goRight ? right : -right) * wantSpeed;
                }
            }
            
            // Fix: If avoidance force is huge (due to overlap), it might create huge velocity.
            // But we clamp it below.
            
            // CRITICAL FIX: 
            // If the vehicle is "Stuck" because avoidance cancels preferred velocity perfectly, 
            // it won't move. But avoidance force usually has a lateral component to slide off.
            // However, if we are perfectly head-on, lateral might not be enough if preferred is strong.
            
            // Also check if we are just blocked.
            
            // Clamp to max speed
            if (finalVel.LengthSquared() > maxSpeed * maxSpeed)
            {
                finalVel = Vector2.Normalize(finalVel) * maxSpeed;
            }
            
            return finalVel;
        }
    }
}
