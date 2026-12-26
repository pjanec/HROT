using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ M7 / CE-2168 (DESIGN_FPV_Drone §2, Motion Domains MD-H) — the first air motion model: a POINT MASS that hovers, climbs and
    /// yaws. <b>Autonomous</b>: toward the intent's 3-D point, turning ≤ <c>TurnRateDeg</c>, climbing ≤ <c>ClimbMps</c>, at
    /// min(<c>TargetSpeed</c>, <c>MaxSpeedMps</c>); within the arrival radius (2 m unless the intent states one) it stops and reports
    /// <c>Arrived</c> on <see cref="NavigationStatus"/>, so <c>LocomotionMoveTo.Status</c> works unchanged. No intent ⇒ it hovers.
    /// <b>Manual</b>: <see cref="ManualDrive"/> Forward / Lateral in the body frame × top speed, Yaw = the absolute heading it turns to,
    /// Vertical × climb rate; no axis ⇒ it holds its hover; it tilts as a route draws it (nose down forward, rolled into a strafe or a
    /// turn — slice 6, E5). A DEAD rotorcraft (<c>Health</c> ≤ 0) falls under gravity whatever it is told. It owns its Z (MD-G): it is
    /// never clamped to the ground. No aerodynamics.
    /// <para>⭐⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, §6, as-built §5b) — <b>a route</b>
    /// (<c>FollowRoute</c>): it flies its <see cref="AirPath"/> exactly, its speed eased by an acceleration limit, slowed for the curves
    /// and for the next stop; the nose pitches against the acceleration and it rolls into the turn. A body with landing gear
    /// (<c>Body.Geometry</c> ground contacts) takes off from the ground, lands on a Ground waypoint onto its gear
    /// (<see cref="BodyGeometry.RestingPose"/>, <c>Airborne = 0</c>), and holds where the route says: Seconds timed here, Unload / Pickup
    /// until its Brain sets <see cref="NavigationIntent.ReleaseHold"/>. A body without gear that is down stays down (a spent drone).</para>
    /// </summary>
    public sealed class RotorcraftModel : IMotionModel
    {
        public const float DefaultArrivalRadiusM = 2f;
        public const float Gravity = 9.81f;

        /// <summary>Acceleration and braking, m/s², where the type states none (<c>Gen.Flight AccelMps2</c>, R-3007) — a helicopter eases
        /// into and out of its speed; an FPV drone states its own (15).</summary>
        public const float AccelMps2 = 3f;

        /// <summary>The type's acceleration (R-3007), else <see cref="AccelMps2"/>.</summary>
        public static float Accel(in FlightParams p) => p.AccelMps2 > 0f ? p.AccelMps2 : AccelMps2;
        /// <summary>The bank a route's curves are flown at most — it sets the speed for a curve: v² κ ≤ g tan(bank).</summary>
        public const float MaxBankDeg = 30f;
        public const float MaxPitchDeg = 20f;
        /// <summary>How fast the nose and the roll follow their targets.</summary>
        public const float TiltRateDeg = 40f;
        /// <summary>The final descent onto the gear, m/s (or the climb rate when slower).</summary>
        public const float LandingMps = 2.5f;

        /// <summary>⭐ <c>CE-3778</c> — a point move's destination this close above the ground (m) is a LANDING, not a hover point.</summary>
        public const float LandOnPointM = 0.5f;

        public LocomotionClass Class => LocomotionClass.Rotorcraft;

        public void Autonomous(ref MotionFrame f, in NavigationIntent intent, float dt)
        {
            var p = Params(f);
            if (StaysDown(ref f, dt)) return;
            if (Falling(ref f, dt)) return;
            if (intent.Mode == NavigationMode.None || intent.Mode == NavigationMode.Manual) { Hover(ref f, p, dt); return; }

            if (intent.Mode == NavigationMode.FollowRoute)
            {
                var path = PathOf(f);
                if (path != null && path.IntentId == intent.IntentId) FollowRoute(ref f, in intent, in p, path, dt);
                else { Hover(ref f, p, dt); Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.AwaitingPath, 0f); }
                return;
            }

            // ⭐ CE-13076 (DW-16) — indoors: the planned way through the building's open ways (IndoorFlight), slowly, to a hover at its end
            if (intent.Mode == NavigationMode.FlyIndoors) { Indoor(ref f, in intent, in p, dt); return; }

            // ⭐ CE-3778 — landed by THIS order (a point on the ground, below): it stays down; a new order takes it up again
            if (Status(f).IntentId == intent.IntentId && Status(f).Phase == NavigationPhase.Landed && OnGear(ref f))
            {
                f.Velocity.Linear = Vector3.Zero;
                return;
            }
            // a point move from the ground: straight up to the hover height first
            if (OnGear(ref f)) { SetAirborne(ref f, 1); Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.TakingOff, 0f); }
            if (Status(f).IntentId == intent.IntentId && Status(f).Phase == NavigationPhase.TakingOff)
            {
                float top = f.Surface(f.Transform.Position.X, f.Transform.Position.Y, f.Transform.Position.Z) + p.HoverHeightM;   // ⭐ CE-14004 — off a DECK, it climbs from the deck
                if (f.Transform.Position.Z < top - 0.05f)
                {
                    float vzUp = MathF.Min(p.ClimbMps, (top - f.Transform.Position.Z) / MathF.Max(dt, 1e-4f));
                    Fly(ref f, YawOf(f.Transform.Rotation), new Vector3(0f, 0f, vzUp), dt);
                    return;
                }
            }

            var to = intent.FinalDestination - f.Transform.Position;
            float arrive = intent.ArrivalRadius > 0f ? intent.ArrivalRadius : DefaultArrivalRadiusM;
            // ⭐ CE-2211 (Air Operations §9i, FPV §2 "the dive … at AttackSpeed") — a flyer that IS its warhead (DetonatesOnImpact, R-3007)
            //   sent to a point with arrival radius 0 STRIKES it: it never arrives (its impact ends the flight), it does not brake for the
            //   point and it dives at up to its full speed. 📐 Live ua-drone-shelter: braking for a fleeing M1 it matched the tank's speed
            //   a few metres short and the 8 m/s descent cap could not follow a dive — it trailed the tank for a minute
            bool strike = p.DetonatesOnImpact != 0 && intent.ArrivalRadius <= 0f;
            // ⭐ CE-3778 (behaviors' NOTE Indoor_Flight_Stair_And_Landing ②) — a point ON THE GROUND is a LANDING: over it (within the arrival radius) it comes
            //   down at the landing rate and sets down as a route's Ground stop does (TouchDown, Landed). ⛔ It "arrived" ~2 m up and hovered there for good
            //   (📐 front-drone-house-radio: z 1.93, Arrived, Airborne 1) — every behaviour's "down where it is" (a lost link, a flat battery) now lands
            if (!strike)
            {
                var dest = intent.FinalDestination;
                float groundAtDest = f.Surface(dest.X, dest.Y, dest.Z);   // ⭐ CE-14004 — a point on a carrier's deck is a LANDING, not a hover 20 m up
                var flatTo = new Vector2(to.X, to.Y);
                if (dest.Z <= groundAtDest + LandOnPointM && flatTo.Length() <= arrive)
                {
                    var geo = Geometry(f);
                    float yawNow = YawOf(f.Transform.Rotation);
                    var pose = geo != null ? RestOn(ref f, geo, yawNow)
                                           : new RestingPose(f.Surface(f.Transform.Position.X, f.Transform.Position.Y, f.Transform.Position.Z), (Fdp.Core.Angle)(0f), (Fdp.Core.Angle)(0f));   // ⭐ CE-14004
                    float down = MathF.Min(LandingMps, p.ClimbMps);
                    Fly(ref f, yawNow, new Vector3(0f, 0f, -MathF.Min(down, MathF.Max(0f, f.Transform.Position.Z - pose.Z) / MathF.Max(dt, 1e-4f))), dt);
                    if (f.Transform.Position.Z <= pose.Z + 1e-3f)
                    {
                        TouchDown(ref f, yawNow, pose);
                        Report(ref f, intent, NavigationResult.Arrived, NavigationPhase.Landed, 1f);
                    }
                    else Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Landing, 0f);
                    return;
                }
            }
            if (!strike && to.Length() <= arrive)
            {
                f.Velocity.Linear = Vector3.Zero;
                SetVertical(ref f, 0f);
                Report(ref f, intent, NavigationResult.Arrived, NavigationPhase.Completed, 0f);
                return;
            }

            float yaw = YawOf(f.Transform.Rotation);
            var flat = new Vector2(to.X, to.Y);
            if (flat.LengthSquared() > 1e-6f) yaw = TurnToward(yaw, MathF.Atan2(flat.Y, flat.X), p.TurnRateDeg, dt);
            float speed = MathF.Min(intent.TargetSpeed > 0f ? intent.TargetSpeed : p.MaxSpeedMps, p.MaxSpeedMps);
            // a point mass flies along its nose; it does not overshoot a point closer than one frame's travel. ⭐ R-3007 — it eases
            //   into its speed and brakes for the point at the type's acceleration (√(2·a·d)), climbing and descending likewise
            float a = Accel(in p), step = a * dt, inv = 1f / MathF.Max(dt, 1e-4f);
            var now = f.Velocity.Linear;
            // ⭐ CE-2213 — the strike flies the STRAIGHT LINE to the point at its speed: horizontal and vertical are that speed split by the
            //   line's direction, so over a target the horizontal eases to nothing and the drone comes down on it. ⛔ CE-2211 first wanted
            //   FULL horizontal speed: a drone diving on an evading tank (rail S6e_…EvadingTank, live ua-drone-shelter) overshot it by
            //   10 m at 30 m/s, looped back on its 120°/s nose and met the ground 16 m off
            float dist = MathF.Max(to.Length(), 1e-3f);
            float alongWant = strike ? MathF.Min(speed * flat.Length() / dist, flat.Length() * inv)
                                     : MathF.Min(MathF.Min(speed, MathF.Sqrt(2f * a * flat.Length())), flat.Length() * inv);
            float hNow = new Vector2(now.X, now.Y).Length();
            float along = MathF.Min(hNow + Math.Clamp(alongWant - hNow, -step, step), flat.Length() * inv);
            float vzWant = strike ? Math.Clamp(speed * to.Z / dist, -speed, p.ClimbMps) : Math.Clamp(to.Z * inv, -p.ClimbMps, p.ClimbMps);
            if (!strike) vzWant = MathF.Sign(vzWant) * MathF.Min(MathF.Abs(vzWant), MathF.Sqrt(2f * a * MathF.Abs(to.Z)));
            float vz = now.Z + Math.Clamp(vzWant - now.Z, -step, step);
            if (MathF.Abs(vz) > MathF.Abs(to.Z) * inv) vz = to.Z * inv;
            // ⭐ CE-3740 — what stands on the line is cleared: climb over it early, slow down when the climb cannot make it in time
            if (ClearAhead(in f, new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), flat.Length(), MathF.Max(along, hNow), p.ClimbMps, out float climbTo, out float slowTo))
            {
                vz = MathF.Max(vz, MathF.Min(p.ClimbMps, (climbTo - f.Transform.Position.Z) * inv));
                along = MathF.Min(along, MathF.Max(hNow - step, slowTo));
            }
            Fly(ref f, yaw, new Vector3(MathF.Cos(yaw) * along, MathF.Sin(yaw) * along, vz), dt);
            Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Following, 0f);
        }

        /// <summary>⭐ CE-3740 — how far above the top of what stands on its line a point move flies over it at most (m); a lower flyer keeps its own height above the ground.</summary>
        public const float ObstacleClearanceM = 10f;
        /// <summary>⭐ CE-3740 — how far ahead it looks: this many seconds at its speed, at least <see cref="ObstacleLookMinM"/>, at most <see cref="ObstacleLookMaxM"/>.</summary>
        public const float ObstacleLookSeconds = 6f, ObstacleLookMinM = 30f, ObstacleLookMaxM = 250f;
        /// <summary>⭐ CE-3740 — the spacing of the look-ahead samples (m): narrower than a building.</summary>
        public const float ObstacleSampleM = 4f;
        /// <summary>⭐ CE-3740 — the last stretch before the point is not looked at (m): a strike comes down onto a roof, a move may end on one.</summary>
        public const float ObstacleFinalM = 20f;
        /// <summary>⭐ CE-3740 — the least clearance it keeps over what stands on its line (m), however low it flies.</summary>
        public const float ObstacleMinClearanceM = 1f;
        /// <summary>⭐ CE-3740 — the height asked of <see cref="Fdp.Toolkit.World.IWorldQuery.SurfaceZ"/> for the TOP of what stands at a point (a roof, a tower, the ground).</summary>
        private const float TopHint = 100000f;

        /// <summary>
        /// ⭐⭐ <c>CE-3740</c> (📄 docs/designs/air-attack/DESIGN_Air_Operations.md §5c) — a rotorcraft flying a POINT move looks along its line
        /// (<paramref name="dir"/>, up to <paramref name="flatToPoint"/> less <see cref="ObstacleFinalM"/>) for the top of what stands there — a roof,
        /// a tower, a hill — and, when a top plus <see cref="ObstacleClearanceM"/> is above it, answers the height to climb to
        /// (<paramref name="climbTo"/>) and the horizontal speed at which the climb still makes it at <paramref name="climbMps"/>
        /// (<paramref name="slowTo"/>). 📐 Measured: an FPV cruising at 60 m above the ground flew into a 73.5 m office tower on its way to
        /// a mortar (demo-city, <c>front-seen-then-struck</c>). The brain never reads the geometry (R-2037): the clearance is the motion's,
        /// as the fixed-wing GCAS is (AC-4). False when the line is clear (or there is no terrain). Allocation-free.
        /// </summary>
        public static bool ClearAhead(in MotionFrame f, Vector2 dir, float flatToPoint, float speed, float climbMps, out float climbTo, out float slowTo)
        {
            climbTo = 0f; slowTo = float.MaxValue;
            var terrain = f.Terrain;
            if (terrain == null) return false;
            float look = MathF.Min(Math.Clamp(speed * ObstacleLookSeconds, ObstacleLookMinM, ObstacleLookMaxM), flatToPoint - ObstacleFinalM);
            if (look <= 0f) return false;
            var at = f.Transform.Position;
            if (terrain.SurfaceZ(at.X, at.Y, TopHint) > at.Z + 0.5f) return false;   // under a roof (indoors, a hangar): its moves are not over the town
            // it keeps over what stands on its line the height it has over the ground here, at most the clearance: a drone 2 m up over flat
            //   ground stays 2 m up (and follows a rise 2 m over it); one cruising at 60 m passes a 40 m roof untouched and a 73.5 m tower 10 m over it
            float clearance = Math.Clamp(at.Z - terrain.GroundHeightAt(at.X, at.Y), ObstacleMinClearanceM, ObstacleClearanceM);
            bool any = false;
            for (float d = 0f; d <= look; d += ObstacleSampleM)
            {
                float need = terrain.SurfaceZ(at.X + dir.X * d, at.Y + dir.Y * d, TopHint) + clearance;
                if (need <= at.Z + 0.05f) continue;
                any = true;
                if (need > climbTo) climbTo = need;
                // reach `need` before `d`: d / v ≥ (need − z) / climb
                slowTo = MathF.Min(slowTo, climbMps * d / (need - at.Z));
            }
            return any;
        }

        public void Manual(ref MotionFrame f, in ManualDrive d, float dt)
        {
            var p = Params(f);
            if (StaysDown(ref f, dt)) return;
            if (Falling(ref f, dt)) return;
            if (OnGear(ref f))
            {
                if (d.Vertical <= 0f) { f.Velocity.Linear = Vector3.Zero; return; }   // on the ground until the collective comes up
                SetAirborne(ref f, 1);
            }
            // ⭐ CE-2508 (drone §9.2 DR-0) — the air it flies in: the wind where it is (WeatherField, the one wind; calm when the scenario states
            //   none ⇒ every pre-CE-2508 flight is unchanged) and the airframe's condition (the CE-2509 seam, today the healthy airframe)
            var air = AirframeOf(in f);
            var pos0 = f.Transform.Position;
            var wind = Fdp.Toolkit.Weather.WeatherField.WindAt(f.World, pos0, f.Ground(pos0.X, pos0.Y)) + air.GustMps;
            float before = YawOf(f.Transform.Rotation);
            // ⭐ CE-2509 — short of thrust, its yaw authority falls with it; the drift turns it on top (the brain stops holding a heading — it follows the drift)
            float yaw = TurnToward(before, d.Yaw, p.TurnRateDeg * air.ThrustFactor, dt) + air.YawDriftDegS * MathF.PI / 180f * dt;
            float top = MathF.Max(p.MaxSpeedMps * air.ThrustFactor, 1f);
            float climb = p.ClimbMps * air.ThrustFactor;
            var v = f.Velocity.Linear;
            float step = Accel(in p) * air.ThrustFactor * dt;
            float sink = (1f - air.ThrustFactor) * SinkShare * p.ClimbMps;   // ⭐ CE-2509 — 0 for a healthy airframe
            float vz = v.Z + Math.Clamp(Math.Clamp(d.Vertical, -1f, 1f) * climb - sink - v.Z, -step, step);
            var (pitchNow, rollNow) = TiltOf(f.Transform.Rotation);
            float maxPitch = MaxPitchDeg * MathF.PI / 180f, maxRoll = MaxBankDeg * MathF.PI / 180f, tiltStep = TiltRateDeg * MathF.PI / 180f * dt;
            float pitchTarget, rollTarget;
            Vector2 ground;
            if ((d.Flags & ManualDrive.FlagAtti) != 0)
            {
                // ⭐ ATTI — the sticks ask a TILT (full stick = the top tilt); the tilt is the thrust's horizontal share, the air's drag pulls the
                //   AIRSPEED back (the drag that makes the top tilt fly the top speed), and nothing holds its position: the wind carries it
                pitchTarget = -Math.Clamp(d.Forward, -1f, 1f) * maxPitch;
                rollTarget = -Math.Clamp(d.Lateral, -1f, 1f) * maxRoll;
                float pitch = pitchNow + Math.Clamp(pitchTarget - pitchNow, -tiltStep, tiltStep);
                float roll = rollNow + Math.Clamp(rollTarget - rollNow, -tiltStep, tiltStep);
                float fwdA = Gravity * MathF.Tan(-pitch) * air.ThrustFactor, latA = Gravity * MathF.Tan(-roll) * air.ThrustFactor;
                var thrust = new Vector2(MathF.Cos(yaw) * fwdA - MathF.Sin(yaw) * latA, MathF.Sin(yaw) * fwdA + MathF.Cos(yaw) * latA);
                float drag = Gravity * MathF.Tan(maxPitch) / MathF.Max(p.MaxSpeedMps, 1f);
                var airspeed = new Vector2(v.X, v.Y) - wind;
                airspeed += (thrust - drag * airspeed) * dt;
                ground = airspeed + wind;
                v = new Vector3(ground.X, ground.Y, vz);
                Fly(ref f, yaw, v, dt);
                f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, (Fdp.Core.Angle)(pitch), (Fdp.Core.Angle)(roll)));
            }
            else
            {
                float fwdWant = Math.Clamp(d.Forward, -1f, 1f) * p.MaxSpeedMps, latWant = Math.Clamp(d.Lateral, -1f, 1f) * p.MaxSpeedMps;
                var want = new Vector2(MathF.Cos(yaw) * fwdWant - MathF.Sin(yaw) * latWant, MathF.Sin(yaw) * fwdWant + MathF.Cos(yaw) * latWant);
                // ⭐ R-3007 — the axes ask for a velocity OVER THE GROUND; the body reaches it at the type's acceleration (a UH-60 3 m/s², an FPV
                //   drone 15). Keys released ⇒ it brakes to a hover and holds it there (the hover hold). ⭐ CE-2508 POS — the hold cancels the
                //   wind as long as the airspeed it needs is within its top speed; a wind stronger than that carries it at the difference
                var dh = new Vector2(want.X - v.X, want.Y - v.Y);
                if (dh.Length() > step) dh *= step / dh.Length();
                ground = new Vector2(v.X + dh.X, v.Y + dh.Y);
                //   (the limit is never below the asked ground speed itself, so in calm air nothing changes: a diagonal stick still flies √2 × top)
                var airspeed = ground - wind;
                float limit = MathF.Max(top, ground.Length());
                if (airspeed.Length() > limit) ground = wind + airspeed * (limit / airspeed.Length());
                v = new Vector3(ground.X, ground.Y, vz);
                // the body-frame AIRSPEEDS the tilt is drawn from (in a wind it leans into it while it holds)
                var tilted = ground - wind;
                float fwd = MathF.Cos(yaw) * tilted.X + MathF.Sin(yaw) * tilted.Y, lat = -MathF.Sin(yaw) * tilted.X + MathF.Cos(yaw) * tilted.Y;
                // ⭐ Air Ops slice 6 (E5, §6 B3) — the same tilt a route draws: the nose down as it flies forward, the roll into a strafe
                //   and into the turn; level again in the hover the released keys leave it in
                float yawRate = MathF.IEEERemainder(yaw - before, 2f * MathF.PI) / MathF.Max(dt, 1e-4f);
                float topTilt = MathF.Max(p.MaxSpeedMps, 1f);
                pitchTarget = -MaxPitchDeg * MathF.PI / 180f * fwd / topTilt;
                rollTarget = -MaxBankDeg * MathF.PI / 180f * lat / topTilt - MathF.Atan(fwd * yawRate / Gravity);
                float pitch = pitchNow + Math.Clamp(Math.Clamp(pitchTarget, -maxPitch, maxPitch) - pitchNow, -tiltStep, tiltStep);
                float roll = rollNow + Math.Clamp(Math.Clamp(rollTarget, -maxRoll, maxRoll) - rollNow, -tiltStep, tiltStep);
                Fly(ref f, yaw, v, dt);
                f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, (Fdp.Core.Angle)(pitch), (Fdp.Core.Angle)(roll)));
                // ⭐ CE-2509 — the share of a gust the hold cannot cancel moves it (its position only: the velocity the hold works from stays its own)
                if (air.GustMps != Vector2.Zero)
                    f.Transform.Position += new Vector3(air.GustMps.X * PosGustSlip * dt, air.GustMps.Y * PosGustSlip * dt, 0f);
            }
            // a body with gear that comes down onto the ground sets down on it (no crash for a gentle landing)
            if (v.Z < 0f && Geometry(f) is { } geo)
            {
                var pose = RestOn(ref f, geo, yaw);
                if (f.Transform.Position.Z <= pose.Z) TouchDown(ref f, yaw, pose);
            }
        }

        /// <summary>⭐ CE-2508 — what an airframe's condition does to its flight: its thrust (× top speed, climb and acceleration), a yaw it drifts
        /// by (°/s) and a gust on top of the wind (m/s, X east, Y north).</summary>
        public readonly struct AirframeEffect
        {
            public readonly float ThrustFactor, YawDriftDegS;
            public readonly Vector2 GustMps;
            public AirframeEffect(float thrustFactor, float yawDriftDegS, Vector2 gustMps) { ThrustFactor = thrustFactor; YawDriftDegS = yawDriftDegS; GustMps = gustMps; }
            /// <summary>A healthy airframe: full thrust, no drift, no gust.</summary>
            public static AirframeEffect Healthy => new(1f, 0f, Vector2.Zero);
        }

        /// <summary>⭐⭐ THE SEAM for <see cref="AirframeCondition"/> (CE-2509, drone §13.10 MF-3: unmanaged, the brain group, its own topic <c>dtAirframeCondition</c> 261):
        /// the ONE place the model takes it. Absent ⇒ a healthy airframe (every body that never had a fault flies exactly as before).</summary>
        private static AirframeEffect AirframeOf(in MotionFrame f)
        {
            if (!f.World.IsComponentTypeRegistered<AirframeCondition>() || !f.World.HasComponent<AirframeCondition>(f.Self)) return AirframeEffect.Healthy;
            ref readonly var c = ref f.World.GetComponentRO<AirframeCondition>(f.Self);
            return new AirframeEffect(Math.Clamp(c.ThrustFactor, 0f, 1f), c.YawDriftDegS, c.GustMps);
        }

        /// <summary>⭐ CE-2509 — the sink of a body short of thrust: (1 − thrust) × this × its climb rate (m/s) — half its climb rate at half its thrust's loss.
        /// Below 1 the collective's whole range shifts down by it: centred it sinks, full up it climbs only what is left.</summary>
        public const float SinkShare = 0.5f;

        /// <summary>⭐ CE-2509 — the share of a GUST the POS hold cannot cancel (m/s carried per m/s of gust). ⚠ The hold is a velocity hold with no position memory,
        /// so it would cancel any gust below its top speed outright; a real position loop has a finite bandwidth and is pushed off its point — this is that lag,
        /// simplified to a steady share while the gust blows. ⛔ The hold does not fly back: the trainee does (the wind-gust reaction, §10.3).</summary>
        public const float PosGustSlip = 0.35f;

        // ── the route ─────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-13076</c> (Drone_War §13.9, DW-16) — fly the INDOOR way the motion node planned (<see cref="IndoorFlight.Plan"/>, an <see cref="AirPath"/>
        /// of absolute points for this order): point by point (<see cref="AirFollower.Progress"/> = the index of the point flown to), each counted reached
        /// within <see cref="IndoorFlight.ReachM"/>, straight at it — a multirotor slides sideways, it need not face its way — at
        /// <see cref="IndoorFlight.SpeedMps"/> (the order's speed if slower), braking for the last, where it HOVERS (Arrived). No way ⇒ it hovers where it is,
        /// <c>FailedUnreachable</c>. ⛔ It never leaves the planned line to round a wall: a wall on it is met (<c>DroneImpactSystem</c>).
        /// </summary>
        private static void Indoor(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, float dt)
        {
            var path = PathOf(f);
            if (path == null || path.IntentId != intent.IntentId)
            {
                Hover(ref f, p, dt);
                Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.AwaitingPath, 0f);
                return;
            }
            if (path.Points.IsDefaultOrEmpty)
            {
                Hover(ref f, p, dt);
                Report(ref f, intent, NavigationResult.FailedUnreachable, NavigationPhase.Idle, 0f);
                return;
            }
            if (OnGear(ref f)) SetAirborne(ref f, 1);
            ref var fol = ref AirFollowers.Of(ref f);
            int last = path.Points.Length - 1;
            int i = Math.Clamp((int)fol.Progress, 0, last);
            var pos = f.Transform.Position;
            var to = path.Points[i] - pos;
            while (i < last && to.Length() <= IndoorFlight.ReachM) { i++; to = path.Points[i] - pos; }
            fol.Progress = i;
            float d = to.Length();
            if (i == last && d <= IndoorFlight.ReachM)
            {
                f.Velocity.Linear = Vector3.Zero;
                SetVertical(ref f, 0f);
                Report(ref f, intent, NavigationResult.Arrived, NavigationPhase.Completed, i);
                return;
            }
            float cap = MathF.Min(IndoorFlight.SpeedMps, p.MaxSpeedMps > 0f ? p.MaxSpeedMps : IndoorFlight.SpeedMps);
            float speed = intent.TargetSpeed > 0f ? MathF.Min(intent.TargetSpeed, cap) : cap;
            float a = Accel(in p), inv = 1f / MathF.Max(dt, 1e-4f);
            // it BRAKES for each point by the turn the next leg makes there (a dive levelling out at a door, a corner) — to a stop at the last; ⛔ at full speed
            //   onto every point a 2.5 m/s dive overshot the level leg by ~1 m into the ground (the flight rail's first red, `2026-12-21`)
            float vEnd = 0f;
            if (i < last && d > 1e-4f)
            {
                var next = path.Points[i + 1] - path.Points[i];
                float nl = next.Length();
                if (nl > 1e-4f) vEnd = speed * MathF.Max(0f, Vector3.Dot(to / d, next / nl));
            }
            // braked to the turn's speed by the time it counts the point reached (ReachM short of it) — else the leftover speed carries it ~0.3 m past
            float want = MathF.Min(speed, MathF.Sqrt(vEnd * vEnd + 2f * a * MathF.Max(0f, d - (i < last ? IndoorFlight.ReachM : 0f))));
            if (i == last) want = MathF.Min(want, d * inv);
            var vWant = d > 1e-4f ? to * (want / d) : Vector3.Zero;
            var now = f.Velocity.Linear;
            var dv = vWant - now;
            float step = a * dt;
            if (dv.Length() > step) dv *= step / dv.Length();
            float yaw = YawOf(f.Transform.Rotation);
            var flat = new Vector2(to.X, to.Y);
            if (flat.LengthSquared() > 1e-4f) yaw = TurnToward(yaw, MathF.Atan2(flat.Y, flat.X), p.TurnRateDeg, dt);
            Fly(ref f, yaw, now + dv, dt);
            Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Following, i);
        }

        private static void FollowRoute(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, AirPath path, float dt)
        {
            ref var fol = ref AirFollowers.Of(ref f);   // ⭐ CE-4046 ② — the follower beside the immutable path
            if (!intent.ReleaseHold) fol.ReleaseArmed = true;
            float yaw = YawOf(f.Transform.Rotation);

            if (fol.Stage == AirStage.Start)
            {
                bool onGround = OnGear(ref f);
                if (path.Stops.Length > 0 && path.Stops[0].S <= 0.5f && AirRoute.IsFlownThrough(path.Stops[0]) && !onGround)
                {
                    fol.Dropping = true;   // ⭐ B-3 — the route starts on its DZ leg
                    fol.ReleaseArmed = !intent.ReleaseHold;
                    fol.NextStop = 1;
                    fol.Stage = AirStage.Flying;
                }
                else if (path.Stops.Length > 0 && path.Stops[0].S <= 0.5f)
                    fol.Stage = onGround || path.Stops[0].Kind != RouteWaypointKind.Ground ? BeginHold(ref fol, path.Stops[0]) : AirStage.Landing;
                else fol.Stage = onGround ? AirStage.TakingOff : AirStage.Flying;
            }

            switch (fol.Stage)
            {
                case AirStage.TakingOff:
                {
                    SetAirborne(ref f, 1);
                    float top = AirRoute.Sample(path, fol.Progress).Point.Z;
                    float vz = MathF.Min(p.ClimbMps, MathF.Max(0f, top - f.Transform.Position.Z) / MathF.Max(dt, 1e-4f));
                    Level(ref fol, dt);
                    Fly(ref f, yaw, new Vector3(0f, 0f, vz), dt, fol);
                    if (f.Transform.Position.Z >= top - 0.05f) fol.Stage = AirStage.Flying;
                    Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.TakingOff, fol.Progress);
                    return;
                }
                case AirStage.Landing:
                {
                    var geo = Geometry(f);
                    var pose = geo != null ? RestOn(ref f, geo, yaw) : new RestingPose(f.Surface(f.Transform.Position.X, f.Transform.Position.Y, f.Transform.Position.Z), (Fdp.Core.Angle)(0f), (Fdp.Core.Angle)(0f));   // ⭐ CE-14004
                    Level(ref fol, dt);
                    float down = MathF.Min(LandingMps, p.ClimbMps);
                    Fly(ref f, yaw, new Vector3(0f, 0f, -MathF.Min(down, MathF.Max(0f, f.Transform.Position.Z - pose.Z) / MathF.Max(dt, 1e-4f))), dt, fol);
                    if (f.Transform.Position.Z <= pose.Z + 1e-3f)
                    {
                        TouchDown(ref f, yaw, pose);
                        fol.Pitch = fol.Roll = (Fdp.Core.Angle)(0f);
                        fol.Stage = BeginHold(ref fol, path.Stops[fol.NextStop]);
                    }
                    Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Landing, fol.Progress);
                    return;
                }
                case AirStage.Holding:
                {
                    var stop = path.Stops[fol.NextStop];
                    f.Velocity.Linear = Vector3.Zero;
                    SetVertical(ref f, 0f);
                    bool released = stop.Hold switch
                    {
                        RouteHold.Seconds => (fol.HoldLeft -= dt) <= 0f,
                        RouteHold.Unload or RouteHold.Pickup or RouteHold.Rope => intent.ReleaseHold && fol.ReleaseArmed,
                        _ => true,
                    };
                    bool onGround = OnGear(ref f);
                    if (released)
                    {
                        if (stop.Hold is RouteHold.Unload or RouteHold.Pickup or RouteHold.Rope) fol.ReleaseArmed = false;
                        if (stop.Last) fol.Stage = AirStage.Done;
                        else { fol.NextStop++; fol.Stage = onGround ? AirStage.TakingOff : AirStage.Flying; }
                    }
                    if (fol.Stage == AirStage.Done) { Report(ref f, intent, NavigationResult.Arrived, onGround ? NavigationPhase.Landed : NavigationPhase.Completed, fol.Progress); return; }
                    var phase = stop.Hold switch
                    {
                        RouteHold.Unload => NavigationPhase.Unloading,
                        RouteHold.Pickup => NavigationPhase.Loading,
                        RouteHold.Rope => NavigationPhase.Roping,
                        RouteHold.Drop when fol.Dropping => NavigationPhase.Dropping,   // a Drop at the route's end: the hover goes on dropping
                        _ => onGround ? NavigationPhase.Landed : NavigationPhase.Following,
                    };
                    Report(ref f, intent, NavigationResult.InProgress, released ? NavigationPhase.Following : phase, fol.Progress);
                    return;
                }
                case AirStage.Done:
                    f.Velocity.Linear = Vector3.Zero;
                    SetVertical(ref f, 0f);
                    ReleaseDrop(in intent, ref fol);
                    Report(ref f, intent, NavigationResult.Arrived,
                           fol.Dropping ? NavigationPhase.Dropping : OnGear(ref f) ? NavigationPhase.Landed : NavigationPhase.Completed, fol.Progress);
                    return;
            }
            ReleaseDrop(in intent, ref fol);

            // ── Flying: along the path, the speed eased; slowed for the curve ahead and for the next stop ──
            bool hasStop = fol.NextStop < path.Stops.Length;
            var next = hasStop ? path.Stops[fol.NextStop] : default;
            var here = AirRoute.Sample(path, fol.Progress);
            float vt = here.Speed > 0f ? here.Speed : (intent.TargetSpeed > 0f ? intent.TargetSpeed : p.MaxSpeedMps);
            vt = MathF.Min(vt, p.MaxSpeedMps);
            float lateral = Gravity * MathF.Tan(MaxBankDeg * MathF.PI / 180f);
            float accelMax = Accel(in p);
            float look = fol.SpeedNow * fol.SpeedNow / (2f * accelMax) + 5f;
            float kAhead = AirRoute.MaxCurvature(path, fol.Progress, fol.Progress + look);
            if (kAhead > 1e-5f) vt = MathF.Min(vt, MathF.Sqrt(lateral / kAhead));
            if (hasStop && !AirRoute.IsFlownThrough(in next)) vt = MathF.Min(vt, MathF.Sqrt(2f * accelMax * MathF.Max(0f, next.S - fol.Progress)));
            float dv = Math.Clamp(vt - fol.SpeedNow, -2f * accelMax * dt, accelMax * dt);
            float accel = dv / MathF.Max(dt, 1e-4f);
            fol.SpeedNow = MathF.Max(0f, fol.SpeedNow + dv);
            fol.Progress += fol.SpeedNow * dt;

            bool arrived = false;
            if (hasStop && fol.Progress >= next.S - 0.05f) { fol.Progress = next.S; arrived = true; }
            else if (!hasStop && fol.Progress >= path.Length)
            {
                if (path.Loop && path.Length > 0f) { fol.Progress -= path.Length; fol.NextStop = 0; }
                else fol.Progress = path.Length;
            }

            var at = AirRoute.Sample(path, fol.Progress);
            var pos = f.Transform.Position;
            float dz = Math.Clamp(at.Point.Z - pos.Z, -p.ClimbMps * dt, p.ClimbMps * dt);
            var newPos = new Vector3(at.Point.X, at.Point.Y, pos.Z + dz);
            yaw = MathF.Atan2(at.Heading.Y, at.Heading.X);

            // the attitude: the nose down while it accelerates, the roll into the turn (left turn ⇒ left side down)
            float pitchTarget = -MathF.Atan(accel / Gravity);
            float rollTarget = -MathF.Atan(fol.SpeedNow * fol.SpeedNow * at.Curvature / Gravity);
            Tilt(ref fol, pitchTarget, rollTarget, dt);

            f.Velocity.Linear = (newPos - pos) / MathF.Max(dt, 1e-4f);
            f.Transform.Position = newPos;
            f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, fol.Pitch, fol.Roll));
            SetVertical(ref f, f.Velocity.Linear.Z);

            if (arrived && AirRoute.IsFlownThrough(in next))
            {
                // ⭐ airborne insertion B-3 (D-7) — the DZ leg begins: flown on, at its speed, reporting Dropping until the Brain releases it
                fol.Dropping = true;
                fol.ReleaseArmed = !intent.ReleaseHold;
                fol.NextStop++;
            }
            else if (arrived)
            {
                fol.SpeedNow = 0f;
                fol.Dropping = next.Hold == RouteHold.Drop;   // a real stop ends the DZ leg; a route ending on its DZ hovers there, still dropping
                fol.Stage = next.Kind == RouteWaypointKind.Ground ? AirStage.Landing : BeginHold(ref fol, next);
            }
            Report(ref f, intent, NavigationResult.InProgress, fol.Dropping ? NavigationPhase.Dropping : NavigationPhase.Following, fol.Progress);
        }

        /// <summary>⭐ Airborne insertion B-3 — the Brain released the DZ leg (nobody aboard): the route goes on as a plain flight.</summary>
        private static void ReleaseDrop(in NavigationIntent intent, ref AirFollower fol)
        {
            if (!fol.Dropping || !intent.ReleaseHold || !fol.ReleaseArmed) return;
            fol.Dropping = false;
            fol.ReleaseArmed = false;
        }

        private static AirStage BeginHold(ref AirFollower fol, in AirStop stop)
        {
            fol.HoldLeft = stop.Hold == RouteHold.Seconds ? stop.HoldSeconds : 0f;
            return AirStage.Holding;
        }

        private static void Tilt(ref AirFollower fol, float pitchTarget, float rollTarget, float dt)
        {
            float maxPitch = MaxPitchDeg * MathF.PI / 180f, maxRoll = MaxBankDeg * MathF.PI / 180f, rate = TiltRateDeg * MathF.PI / 180f * dt;
            fol.Pitch = (Fdp.Core.Angle)(fol.Pitch + Math.Clamp(Math.Clamp(pitchTarget, -maxPitch, maxPitch) - fol.Pitch, -rate, rate));
            fol.Roll = (Fdp.Core.Angle)(fol.Roll + Math.Clamp(Math.Clamp(rollTarget, -maxRoll, maxRoll) - fol.Roll, -rate, rate));
        }

        private static void Level(ref AirFollower fol, float dt) => Tilt(ref fol, 0f, 0f, dt);

        private static void TouchDown(ref MotionFrame f, float yaw, RestingPose pose)
        {
            var pos = f.Transform.Position;
            f.Transform.Position = new Vector3(pos.X, pos.Y, pose.Z);
            f.Transform.Rotation = BodyGeometry.Rotation(yaw, pose);
            f.Velocity.Linear = Vector3.Zero;
            SetAirborne(ref f, 0);
            SetVertical(ref f, 0f);
        }

        private static RestingPose RestOn(ref MotionFrame f, BodyGeometryDto geometry, float yaw)
        {
            var terrain = f.Terrain;
            float hint = f.Transform.Position.Z;   // ⭐ CE-14004 — every contact point of one airframe rests on the SAME deck it is over
            return BodyGeometry.RestingPose(geometry, new Vector2(f.Transform.Position.X, f.Transform.Position.Y), yaw,
                (x, y) => terrain?.SurfaceZ(x, y, hint) ?? 0f);
        }

        // ── shared ────────────────────────────────────────────────────────────────────────────────────────────────────────────

        private static void Hover(ref MotionFrame f, in FlightParams p, float dt)
        {
            f.Velocity.Linear = Vector3.Zero;
            SetVertical(ref f, 0f);
        }

        private static void Fly(ref MotionFrame f, float yaw, Vector3 v, float dt, AirFollower? tilt = null)
        {
            f.Velocity.Linear = v;
            f.Transform.Position += v * dt;
            f.Transform.Rotation = tilt == null ? Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw)
                                                : BodyGeometry.Rotation(yaw, new RestingPose(0f, tilt.Value.Pitch, tilt.Value.Roll));
            SetVertical(ref f, v.Z);
        }

        /// <summary>A dead rotorcraft falls (its horizontal speed decays); true when it took over the frame.</summary>
        private static bool Falling(ref MotionFrame f, float dt)
        {
            if (Alive(f)) return false;
            var v = f.Velocity.Linear;
            float decay = MathF.Max(0f, 1f - 0.5f * dt);
            v = new Vector3(v.X * decay, v.Y * decay, v.Z - Gravity * dt);
            f.Velocity.Linear = v;
            f.Transform.Position += v * dt;
            SetVertical(ref f, v.Z);
            return true;
        }

        /// <summary>A flyer that is down (<c>Airborne = 0</c>) and cannot take off again — dead, or without gear (a drone that has met
        /// something, <c>DroneImpactSystem</c>) — stays where it is ⭐ ONCE IT RESTS ON A SURFACE: ⭐ CE-3579 (unreal-ig's note, `2026-12-17`) — one that went down in
        /// the air (an FPV that burst on a man, 1.3 m up) FALLS onto the surface under it (the ground, a deck, a roof — <c>SurfaceZ</c> near its height) and then
        /// stays. ⛔ SUPERSEDED: held where it met, so a wreck hung 1.3 m above the ground for the rest of the run.</summary>
        private static bool StaysDown(ref MotionFrame f, float dt)
        {
            if (!IsDown(f) || (Alive(f) && Geometry(f) != null)) return false;
            var p = f.Transform.Position;
            float surface = f.Terrain?.SurfaceZ(p.X, p.Y, p.Z) ?? f.Ground(p.X, p.Y);
            if (p.Z > surface + RestToleranceM && dt > 0f)
            {
                float vz = MathF.Min(0f, f.Velocity.Linear.Z) - Gravity * dt;
                float z = MathF.Max(surface, p.Z + vz * dt);
                f.Transform.Position = new Vector3(p.X, p.Y, z);
                f.Velocity.Linear = z <= surface ? Vector3.Zero : new Vector3(0f, 0f, vz);
                SetVertical(ref f, z <= surface ? 0f : vz);
                return true;
            }
            if (p.Z > surface) f.Transform.Position = new Vector3(p.X, p.Y, surface);   // within the tolerance: it rests ON the surface
            f.Velocity.Linear = Vector3.Zero;
            return true;
        }

        /// <summary>⭐ CE-3579 — within this of the surface under it (m) a down flyer rests on it.</summary>
        public const float RestToleranceM = 0.05f;

        /// <summary>A live body with gear standing on the ground.</summary>
        /// <summary>⭐⭐ CE-2524 (CE-4866) — on its gear: put down by its model (<c>Airborne</c> 0) OR standing on the ground still — <see cref="FlightGround.OnTheGround"/>,
        /// the ONE answer (a drone PLACED beside its operator reads <c>Airborne</c> 1, the translator's default). 📐 City battle: every FPV a <c>DroneOperator</c>
        /// launched got a plain point move from the ground (no <c>TakingOff</c>), the impact system met the ground and its warhead burst on the spot (8 / 8).</summary>
        /// <summary>On its wheels. ⭐ <c>CE-14037</c> — or standing ABOARD a ship (<see cref="Fdp.Toolkit.Terrain.Aboard"/>): she makes way, so it is not still in the world. 📐 A helicopter PLACED on a deck making
        /// 3.6 m/s lifted off with no take-off phase, and the deck under it read as a crash: destroyed at once.</summary>
        private static bool OnGear(ref MotionFrame f) => (IsDown(f) || FlightGround.OnTheGround(f.World, f.Self) || StandsAboard(f)) && Alive(f) && Geometry(f) != null;

        private static bool StandsAboard(in MotionFrame f)
            => f.World.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && f.World.HasComponent<Fdp.Toolkit.Terrain.Aboard>(f.Self);

        private static bool IsDown(in MotionFrame f)
            => f.World.IsComponentTypeRegistered<FlightState>() && f.World.HasComponent<FlightState>(f.Self)
               && f.World.GetComponentRO<FlightState>(f.Self).Airborne == 0;

        internal static bool Alive(in MotionFrame f)
        {
            var w = f.World;
            return !w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(f.Self)
                   || w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(f.Self).Current > 0f;
        }

        /// <summary>The body's geometry when it has landing gear (ground contacts), else null.</summary>
        private static BodyGeometryDto? Geometry(in MotionFrame f)
            => CombatTkb.TryGetTemplate(f.World, f.Self, out var t) && t.GetDescriptor<BodyGeometryDto>() is { GroundContacts.Count: > 0 } g ? g : null;

        internal static AirPath? PathOf(in MotionFrame f)
            => f.World.TryGetTable(typeof(AirPath), out _) && f.World.HasManagedComponent<AirPath>(f.Self)
               ? ((ISimulationView)f.World).GetManagedComponentRO<AirPath>(f.Self) : null;

        private static NavigationStatus Status(in MotionFrame f)
            => f.World.IsComponentTypeRegistered<NavigationStatus>() && f.World.HasComponent<NavigationStatus>(f.Self)
               ? f.World.GetComponentRO<NavigationStatus>(f.Self) : default;

        private static FlightParams Params(in MotionFrame f)
            => f.World.IsComponentTypeRegistered<FlightParams>() && f.World.HasComponent<FlightParams>(f.Self)
                ? f.World.GetComponentRO<FlightParams>(f.Self)
                : FlightParams.From(new FlightParamsDto());

        private static void SetAirborne(ref MotionFrame f, byte airborne)
        {
            if (!f.World.IsComponentTypeRegistered<FlightState>() || !f.World.HasComponent<FlightState>(f.Self)) return;
            f.World.GetComponentRW<FlightState>(f.Self).Airborne = airborne;
        }

        private static void SetVertical(ref MotionFrame f, float vz)
        {
            if (!f.World.IsComponentTypeRegistered<FlightState>() || !f.World.HasComponent<FlightState>(f.Self)) return;
            ref var s = ref f.World.GetComponentRW<FlightState>(f.Self);
            s.VerticalSpeed = vz;
        }

        internal static void Report(ref MotionFrame f, in NavigationIntent intent, NavigationResult result, NavigationPhase phase, float progress)
        {
            if (!f.World.IsComponentTypeRegistered<NavigationStatus>() || !f.World.HasComponent<NavigationStatus>(f.Self)) return;
            ref var s = ref f.World.GetComponentRW<NavigationStatus>(f.Self);
            s.IntentId = intent.IntentId;
            s.Result = result;
            s.Phase = phase;
            s.ProgressS = progress;
        }

        /// <summary>The heading (radians, X-forward, Z-up) of a rotation.</summary>
        public static float YawOf(Quaternion q)
        {
            var fwd = Vector3.Transform(Vector3.UnitX, q);
            return MathF.Atan2(fwd.Y, fwd.X);
        }

        /// <summary>The nose pitch (up +) and the roll (left side up +) of a rotation built by <see cref="BodyGeometry.Rotation"/>.</summary>
        public static (float Pitch, float Roll) TiltOf(Quaternion q)
        {
            float sinPitch = Math.Clamp(Vector3.Transform(Vector3.UnitX, q).Z, -1f, 1f);
            float cosPitch = MathF.Max(0.1f, MathF.Sqrt(1f - sinPitch * sinPitch));
            return (MathF.Asin(sinPitch), MathF.Asin(Math.Clamp(Vector3.Transform(Vector3.UnitY, q).Z / cosPitch, -1f, 1f)));
        }

        /// <summary><paramref name="from"/> turned toward <paramref name="to"/> by at most <paramref name="rateDeg"/>·dt.</summary>
        public static float TurnToward(float from, float to, float rateDeg, float dt)
        {
            float diff = MathF.IEEERemainder(to - from, 2f * MathF.PI);
            float max = rateDeg * MathF.PI / 180f * dt;
            return from + Math.Clamp(diff, -max, max);
        }
    }
}
