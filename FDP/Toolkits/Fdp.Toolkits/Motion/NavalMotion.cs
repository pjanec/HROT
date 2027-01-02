using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (NV-5, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §4, §9b) — THE one way a floating hull is placed: the water surface
    /// (<see cref="WaterSurface.HeightAt"/>) sampled at the bow, the stern, port and starboard ⇒ the water line's height, the pitch and the roll — the way
    /// the ground clamps a vehicle. Pure and allocation-free; a sample over dry land (NaN) takes the centre's water, so a hull half on a beach stays level.
    /// </summary>
    public static class HullFloat
    {
        /// <summary>The pose of a hull <paramref name="length"/> × <paramref name="beam"/> with its water line centre at (x, y), heading
        /// <paramref name="yaw"/> (rad), at sim time <paramref name="t"/>; false when the centre is not over water (the caller keeps its z).</summary>
        public static bool Place(TerrainWorld world, in SeaState sea, float x, float y, float yaw, float length, float beam, double t,
                                 out float z, out float pitch, out float roll)
        {
            z = 0f; pitch = 0f; roll = 0f;
            float centre = WaterSurface.HeightAt(world, sea, x, y, t);
            if (float.IsNaN(centre)) return false;
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float hl = MathF.Max(0.5f, length) * 0.5f, hb = MathF.Max(0.5f, beam) * 0.5f;
            float bow = Sample(world, sea, x + c * hl, y + s * hl, t, centre);
            float stern = Sample(world, sea, x - c * hl, y - s * hl, t, centre);
            float port = Sample(world, sea, x - s * hb, y + c * hb, t, centre);        // left of the heading
            float starboard = Sample(world, sea, x + s * hb, y - c * hb, t, centre);
            z = (bow + stern + port + starboard) * 0.25f;
            pitch = MathF.Atan2(bow - stern, 2f * hl);                                  // nose up +
            roll = MathF.Atan2(port - starboard, 2f * hb);                              // left side up +
            return true;
        }

        private static float Sample(TerrainWorld world, in SeaState sea, float x, float y, double t, float centre)
        {
            float h = WaterSurface.HeightAt(world, sea, x, y, t);
            return float.IsNaN(h) ? centre : h;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (NV-5, NV-8; MD-C's <see cref="LocomotionClass.Surface"/> row) — a boat: it turns toward the ordered point at its rudder's
    /// rate (less as it slows — no turning on the spot), gathers way and brakes at its acceleration, arrives within the intent's radius (else
    /// <see cref="DefaultArrivalRadiusM"/>), and every tick its hull is placed on the water (<see cref="HullFloat"/>). ⛔ It never enters water shallower than
    /// its draught or dry land: the bow meeting the bed stops it AGROUND (<see cref="NavigationPhase.Aground"/>, <see cref="NavigationResult.FailedBlocked"/>).
    /// Its parameters are the type's <c>Gen.Hull</c> and body (length, beam), read from the TKB.
    /// </summary>
    public sealed class NavalMotionModel : IMotionModel
    {
        /// <summary>An order that states no arrival radius arrives this close (m) — about a hull's length.</summary>
        public const float DefaultArrivalRadiusM = 12f;
        /// <summary>The rudder bites fully from this speed (m/s); below it the turn rate falls with speed.</summary>
        public const float FullRudderMps = 2f;

        /// <summary>A hull far off its course (a turn after backing off) is held to this speed (m/s): a hard turn is a slow one.</summary>
        public const float HardTurnSpeedMps = FullRudderMps * 1.5f;

        /// <summary>⭐ <c>CE-5116</c> — the circle (m) a hull turns on at <see cref="HardTurnSpeedMps"/>: R = v / ω at its class turn rate. THE one figure the hard
        /// turn and the route check's sweep share.</summary>
        public static float HardTurnRadiusM(float turnRateDeg) => HardTurnSpeedMps / (MathF.Max(1f, turnRateDeg) * MathF.PI / 180f);
        /// <summary>⭐ CE-5092 — a hull at least this long (m) is a SHIP whose pursuit reaches its turning circle (the carrot); shorter hulls keep the short carrot.</summary>
        public const float LongHullM = 100f;
        /// <summary>The hull's length and beam when the type states no body.</summary>
        public const float DefaultLengthM = 8f, DefaultBeamM = 3f;

        /// <summary>⭐ CE-5087 (OS-R5, a design value) — a ship's speed on the leg into its berth, and backing out of it (m/s).</summary>
        public const float BerthSpeedMps = 1.5f;
        /// <summary>The slowest a berthing hull creeps in (m/s), and how short of the point it stops (m).</summary>
        private const float BerthCreepMps = 0.1f, BerthStopM = 0.1f;
        /// <summary>⭐ CE-5087 — how exactly a hull must stand to be moored: within this of the Moor point, and of the leg's heading.</summary>
        public const float BerthToleranceM = 0.5f, BerthHeadingDeg = 2f;

        /// <summary>⭐ CE-13107 (§9g NB-7) — a beach order's last leg is run at this speed (m/s) until the bow meets the bed; a beached hull backs off at it.</summary>
        public const float BeachSpeedMps = 1.5f;
        /// <summary>⭐ CE-13107 — a point ashore at most this far (m) from the boat's layer is a BEACH order (the run-in leaves the layer for it); farther, unreachable.</summary>
        public const float BeachReachM = 150f;   // a run-in from the layer's edge up a gentle beach (1 : 40: the small craft's layer ends ~65 m out)

        private static readonly HullParamsDto Defaults = new();

        public LocomotionClass Class { get; }

        /// <summary>⭐ <c>CE-19010</c> (US-1, F-1) — a boat, or a submarine: the same model, whose <see cref="Move"/> then also holds the ordered depth.</summary>
        public NavalMotionModel(LocomotionClass cls = LocomotionClass.Surface) => Class = cls;

        public void Autonomous(ref MotionFrame f, in NavigationIntent intent, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            // ⭐⭐ CE-13129 / CE-13130 (§9g) — the order's PATH (planned once per order on this node by NavalMotionSystem): followed corner to corner
            if (intent.Mode is not (NavigationMode.None or NavigationMode.Manual) && PathOf(f, intent.IntentId) is { } path)
            {
                Follow(ref f, in intent, path, in p, length, beam, dt);
                return;
            }
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            bool ordered = intent.Mode is not (NavigationMode.None or NavigationMode.Manual);
            float want = 0f;
            if (ordered)
            {
                var to = intent.FinalDestination - f.Transform.Position;
                var flat = new Vector2(to.X, to.Y);
                float dist = flat.Length();
                float arrive = intent.ArrivalRadius > 0f ? intent.ArrivalRadius : DefaultArrivalRadiusM;
                if (dist <= arrive)
                {
                    speed = Ease(speed, 0f, p.AccelMps2, dt);
                    Move(ref f, yaw, speed, p, length, beam, dt);
                    Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Completed);
                    return;
                }
                yaw = Turn(yaw, MathF.Atan2(flat.Y, flat.X), p.TurnRateDeg, speed, dt);
                float top = intent.TargetSpeed > 0f ? MathF.Min(intent.TargetSpeed, p.MaxSpeedMps) : p.MaxSpeedMps;
                want = MathF.Min(top, MathF.Sqrt(2f * MathF.Max(0.1f, p.AccelMps2) * MathF.Max(0f, dist - arrive * 0.5f)));
            }
            speed = Ease(speed, want, p.AccelMps2, dt);
            bool aground = !Move(ref f, yaw, speed, p, length, beam, dt);
            if (ordered) Report(ref f, in intent, aground ? NavigationResult.FailedBlocked : NavigationResult.InProgress,
                                aground ? NavigationPhase.Aground : NavigationPhase.Following);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13124</c> (Small Boat Raids SR-12; the user approved `2026-12-23`: extend the road convoy's follow to boats) — a boat FOLLOWING in a column:
        /// the road convoy's follow (<c>ConvoyFollowSystem</c>) puts its point on the lead's trail and its speed (the predecessor's plus the gap term) in its
        /// <c>FormationTarget</c>; the boat steers at that point at its rudder's rate and eases to that speed at its acceleration — the same turn, speed and hull
        /// placement as its own moves. ⛔ No second follow: the trail, the place on it, the gap and the lead's wait are the road convoy's, one implementation.
        /// </summary>
        public void Column(ref MotionFrame f, Vector2 target, float targetSpeed, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            var to = target - new Vector2(f.Transform.Position.X, f.Transform.Position.Y);
            if (to.LengthSquared() > 0.25f) yaw = Turn(yaw, MathF.Atan2(to.Y, to.X), p.TurnRateDeg, speed, dt);
            speed = Ease(speed, Math.Clamp(targetSpeed, 0f, p.MaxSpeedMps), p.AccelMps2, dt);
            Move(ref f, yaw, speed, p, length, beam, dt);
        }

        /// <summary>The operator's axes: <c>Forward</c> = the throttle (−1 astern … 1 ahead), <c>Yaw</c> = the rudder.</summary>
        public void Manual(ref MotionFrame f, in ManualDrive d, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            float rudder = Math.Clamp(d.Yaw, -1f, 1f);
            float rate = p.TurnRateDeg * MathF.PI / 180f * MathF.Min(1f, MathF.Abs(speed) / FullRudderMps);
            yaw += rudder * rate * dt;
            speed = Ease(speed, Math.Clamp(d.Forward, -0.3f, 1f) * p.MaxSpeedMps, p.AccelMps2, dt);
            Move(ref f, yaw, speed, p, length, beam, dt);
        }

        /// <summary>The order's compiled path on this body (<see cref="AirPath"/>, the Muscle's per-order path), or null (no plan: no terrain or navmesh — straight on).</summary>
        private static AirPath? PathOf(in MotionFrame f, uint intentId)
        {
            var w = f.World;
            if (!w.TryGetTable(typeof(AirPath), out _) || !w.HasManagedComponent<AirPath>(f.Self)) return null;
            var path = ((ISimulationView)w).GetManagedComponentRO<AirPath>(f.Self);
            return path.IntentId == intentId ? path : null;
        }

        /// <summary>
        /// ⭐⭐ CE-13130 (§9g NB-5) — follows the path: pure pursuit on a carrot <c>max(0.75 × length, 1 s × speed)</c> ahead of its place on the path; speed at
        /// most <c>ω / |κ|</c> over the bends ahead (slower in a tight bend, never under the rudder's bite), braking to the end. ⭐ CE-13107 (NB-7) — a path
        /// whose end lies ashore (a stop before its end marks where the beach leg begins) runs that leg at <see cref="BeachSpeedMps"/>; the bow meeting the bed
        /// there is BEACHED (Arrived + Unloading, held), anywhere else AGROUND. A hull beached by an earlier order backs off astern until it floats
        /// (<see cref="AirStage.Refloating"/>). An EMPTY path is an order no water reaches: FailedUnreachable, and it holds. Allocation-free.
        /// </summary>
        private static void Follow(ref MotionFrame f, in NavigationIntent intent, AirPath path, in HullParamsDto p, float length, float beam, float dt)
        {
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            ref var fol = ref AirFollowers.Of(ref f);
            if (path.Points.Length < 2)
            {
                Move(ref f, yaw, Ease(speed, 0f, p.AccelMps2, dt), p, length, beam, dt);
                Report(ref f, in intent, NavigationResult.FailedUnreachable, NavigationPhase.Idle);
                return;
            }
            if (fol.Stage == AirStage.Beached)
            {
                Move(ref f, yaw, 0f, p, length, beam, dt);
                Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Unloading);
                return;
            }
            if (fol.Stage == AirStage.Refloating)
            {
                // astern, the heading kept (Move checks the STERN going astern), until it has backed 1.5 hull lengths with its bow afloat — room to turn
                float astern = Ease(speed, -BeachSpeedMps, p.AccelMps2, dt);
                bool clearAstern = Move(ref f, yaw, astern, p, length, beam, dt);
                fol.HoldLeft += MathF.Abs(astern) * dt;   // a boat's follower: the metres backed so far
                var at0 = f.Transform.Position;
                float c0 = MathF.Cos(yaw), s0 = MathF.Sin(yaw);
                bool bowFloats = f.Water == null || Floats(f.Water, at0.X + c0 * length * 0.5f, at0.Y + s0 * length * 0.5f, p.DraughtM + 0.3f);
                if (bowFloats && fol.HoldLeft >= 1.5f * length) { fol.Stage = AirStage.Flying; fol.HoldLeft = 0f; }
                Report(ref f, in intent, clearAstern ? NavigationResult.InProgress : NavigationResult.FailedBlocked, clearAstern ? NavigationPhase.Following : NavigationPhase.Aground);
                return;
            }
            // ⭐ CE-3738 — a hull that starts an order with its bow already on the bed (put on a beach, not run onto it by an order) backs off first
            if (fol.Progress <= 0f && MathF.Abs(speed) < 0.05f && f.Water != null
                && !Floats(f.Water, BowX(f, yaw, length), BowY(f, yaw, length), p.DraughtM))
            {
                fol.Stage = AirStage.Refloating;
                fol.HoldLeft = 0f;
                Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Following);
                return;
            }
            fol.Stage = AirStage.Flying;

            // ① its place on the path: the nearest point ahead of the last one (never back), searched a little past where it could have got to
            var at = f.Transform.Position;
            var here = new Vector2(at.X, at.Y);
            float reach = fol.Progress + MathF.Abs(speed) * dt + length + 20f;
            float best = float.MaxValue, bestS = fol.Progress;
            var pts = path.Points; var sArr = path.S;
            int i0 = Lower(sArr, MathF.Max(0f, fol.Progress - 1f));
            for (int i = Math.Max(1, i0); i < pts.Length && sArr[i - 1] <= reach; i++)
            {
                var a = new Vector2(pts[i - 1].X, pts[i - 1].Y); var b = new Vector2(pts[i].X, pts[i].Y);
                var ab = b - a; float len2 = ab.LengthSquared();
                float t = len2 > 1e-6f ? Math.Clamp(Vector2.Dot(here - a, ab) / len2, 0f, 1f) : 0f;
                float d = Vector2.DistanceSquared(here, a + ab * t);
                if (d < best) { best = d; bestS = sArr[i - 1] + t * (sArr[i] - sArr[i - 1]); }
            }
            fol.Progress = MathF.Max(fol.Progress, bestS);
            float remaining = path.Length - fol.Progress;

            // ② the beach leg: from the stop before the end (the last water point) on
            float beachFrom = float.MaxValue;
            for (int k = 0; k < path.Stops.Length; k++) if (!path.Stops[k].Last && path.Stops[k].Kind == RouteWaypointKind.Ground) beachFrom = path.Stops[k].S;
            bool beach = beachFrom < float.MaxValue;
            bool onBeachLeg = beach && fol.Progress >= beachFrom - length;

            // ⭐ CE-5087 — the next BERTH: from the approach point on (the leg into it) the hull runs its axis slowly and moors
            int berth = -1;
            for (int k = fol.NextStop; k < path.Stops.Length; k++) if (path.Stops[k].Kind == RouteWaypointKind.Moor) { berth = k; break; }
            if (berth >= 0 && fol.Progress >= path.Stops[berth].S - path.Stops[berth].LegM - 1f)
            {
                Berth(ref f, in intent, path, berth, ref fol, in p, length, beam, yaw, speed, dt);
                return;
            }
            float arrive = intent.ArrivalRadius > 0f ? intent.ArrivalRadius : DefaultArrivalRadiusM;
            var end = pts[pts.Length - 1];
            if (!beach && berth < 0 && (remaining <= arrive || Vector2.Distance(here, new Vector2(end.X, end.Y)) <= arrive))
            {
                Move(ref f, yaw, Ease(speed, 0f, p.AccelMps2, dt), p, length, beam, dt);
                fol.Stage = AirStage.Done;
                Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Completed);
                return;
            }

            // ③ steer at the carrot; the speed the bends ahead allow
            // the carrot: one second ahead, at least 4 m, never longer than three-quarters of the hull — short in a bend, so it does not cut inside the arc
            // ⭐ CE-5092 (found with the carrier, sp-deep-hull-round-the-island) — and at least the hull's TURNING RADIUS at its speed (v / ω), still within the
            //   three-quarters: a pursuit whose carrot is nearer than the circle the hull can turn OVERSHOOTS and weaves (📐 the 342 m carrier at 1.2°/s: ±150 m
            //   either side of a straight leg, its bow grounding on the island's flank). A small boat's cap (¾ of 8 m) is unchanged by it.
            //   ⚠ for SHIPS only (≥ LongHullM): a landing craft's 36 m circle took its carrot to its 16.5 m cap and it cut inside the river's bends
            //   (nav-ship-too-deep red) — the small craft's short carrot is what keeps it in a narrow channel
            float omegaLook = MathF.Max(1f, p.TurnRateDeg) * MathF.PI / 180f;
            float circle = length >= LongHullM ? MathF.Abs(speed) / omegaLook : 0f;
            float look = MathF.Max(4f, MathF.Min(0.75f * length, MathF.Max(MathF.Abs(speed) * 1f, circle)));
            var carrot = AirRoute.Sample(path, fol.Progress + look).Point;
            float course = MathF.Atan2(carrot.Y - at.Y, carrot.X - at.X);
            // ⭐⭐ CE-5088 (OS-R8) — a HULL across an open-sea ship's way: the one open-water detour (OpenWaterSteer, the swimmers'), its side kept by the way
            //   already on. The bow check in Move stays the last guard.
            if (p.DraughtM > NavalClasses.ShipDraughtM && f.Vessels is { Count: > 0 } vessels && f.Water != null)
            {
                float ahead = DetourLookHulls * length;
                var far = AirRoute.Sample(path, MathF.Min(path.Length, fol.Progress + ahead)).Point;
                var next = new Vector2(far.X, far.Y);
                var mover = new Mover { Position = here, Speed = MathF.Max(1f, MathF.Abs(speed)), HalfLength = 0.5f * length, HalfWidth = 0.5f * beam,
                                        Pad = beam, TurnRadius = 0.5f * length, LookAhead = ahead, Self = f.Self, Underway = true };
                var detour = OpenWaterDetour.SideOfMotion(next - here, new Vector2(f.Velocity.Linear.X, f.Velocity.Linear.Y));
                var head = OpenWaterSteer.Heading(in mover, next, vessels, ref detour, new HullWater(f.Water, p.DraughtM + NavalClasses.UnderKeelM));
                if (detour.Active) course = MathF.Atan2(head.Y - here.Y, head.X - here.X);
            }
            float off = MathF.Abs(MathF.IEEERemainder(course - yaw, 2f * MathF.PI));
            yaw = Turn(yaw, course, p.TurnRateDeg, speed, dt);
            float top = intent.TargetSpeed > 0f ? MathF.Min(intent.TargetSpeed, p.MaxSpeedMps) : p.MaxSpeedMps;
            float accel = MathF.Max(0.1f, p.AccelMps2);
            float brakeDist = speed * speed / (2f * accel) + length;
            float kappa = AirRoute.MaxCurvature(path, fol.Progress, fol.Progress + brakeDist);
            float omega = MathF.Max(1f, p.TurnRateDeg) * MathF.PI / 180f;
            float bend = kappa > 1e-4f ? MathF.Max(FullRudderMps, omega / kappa) : top;   // down to the rudder's bite: the tightest circle it turns
            float want = onBeachLeg ? BeachSpeedMps
                : MathF.Min(MathF.Min(top, bend), MathF.Sqrt(2f * accel * MathF.Max(0f, remaining - arrive * 0.5f)));
            if (beach && !onBeachLeg) want = MathF.Min(want, MathF.Sqrt(BeachSpeedMps * BeachSpeedMps + 2f * accel * MathF.Max(0f, beachFrom - length - fol.Progress)));
            if (off > MathF.PI / 3f) want = MathF.Min(want, HardTurnSpeedMps);   // far off its course (a turn after backing off): a hard turn is a slow one
            if (berth >= 0)   // ⭐ CE-5087 — braked to the berthing speed by the approach point
                want = MathF.Min(want, MathF.Sqrt(BerthSpeedMps * BerthSpeedMps + 2f * accel * MathF.Max(0f, path.Stops[berth].S - path.Stops[berth].LegM - fol.Progress)));
            speed = Ease(speed, want, p.AccelMps2, dt);
            bool clear = Move(ref f, yaw, speed, p, length, beam, dt);
            if (clear) { Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Following); return; }
            if (onBeachLeg)
            {
                fol.Stage = AirStage.Beached;   // ⭐ CE-13107 — the contact made on purpose (NV-9)
                Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Unloading);
                return;
            }
            Report(ref f, in intent, NavigationResult.FailedBlocked, NavigationPhase.Aground);
        }

        /// <summary>⭐ CE-5088 — how far ahead a ship looks for a hull across its way, in its own lengths (a design value: the carrier 2 km).</summary>
        private const float DetourLookHulls = 6f;

        /// <summary>⭐ CE-5088 — open water for a ship: it floats there (a corner of its detour is never put off it).</summary>
        private readonly struct HullWater : IOpenWater
        {
            private readonly TerrainWorld _world;
            private readonly float _draught;
            public HullWater(TerrainWorld world, float draught) { _world = world; _draught = draught; }
            public bool IsOpen(Vector2 p) => Floats(_world, p.X, p.Y, _draught);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5087</c> (OS-R5) — the leg into a Moor waypoint, on its axis: steered back onto the axis, at <see cref="BerthSpeedMps"/>, braked to stop on the
        /// point; there the hull is MOORED (<see cref="Moored"/>) when it stands within <see cref="BerthToleranceM"/> and <see cref="BerthHeadingDeg"/> of the berth —
        /// else the move fails (blocked) where it stands.
        /// </summary>
        private static void Berth(ref MotionFrame f, in NavigationIntent intent, AirPath path, int k, ref AirFollower fol, in HullParamsDto p,
                                  float length, float beam, float yaw, float speed, float dt)
        {
            var stop = path.Stops[k];
            BerthPose(path, k, out var berth, out var dir);
            var at = f.Transform.Position;
            var off = new Vector2(at.X - berth.X, at.Y - berth.Y);
            float rem = -Vector2.Dot(off, dir);                       // metres still to the berth along its axis
            float cross = dir.X * off.Y - dir.Y * off.X;              // + left of the axis
            float accel = MathF.Max(0.1f, p.AccelMps2);
            // ⭐⭐ CE-5132 (OS-R5a) — a ship whose ramp is at the stern: turned about at the approach point, then the same leg ASTERN (the hull's heading is the axis reversed, its speed negative)
            bool astern = SternRamp.Has(f.World, f.Self);
            float way = astern ? -1f : 1f;
            float axis = MathF.Atan2(dir.Y, dir.X) + (astern ? MathF.PI : 0f);   // the hull's heading at the berth
            if (astern && speed > -0.01f && rem > BerthStopM && MathF.Abs(MathF.IEEERemainder(yaw - axis, 2f * MathF.PI)) > SwungRad)
            {
                Swing(ref f, in intent, in p, length, beam, yaw, axis, speed, dt);
                return;
            }
            speed *= way;   // along the axis, toward the berth
            yaw = Turn(yaw, axis - MathF.Atan(cross / MathF.Max(30f, 0.5f * length)), p.TurnRateDeg, MathF.Max(speed, BerthSpeedMps), dt);
            float want = rem > BerthStopM ? MathF.Max(BerthCreepMps, MathF.Min(BerthSpeedMps, MathF.Sqrt(2f * 0.5f * accel * rem))) : 0f;
            speed = rem > BerthStopM ? Ease(speed, want, accel, dt) : 0f;
            bool clear = Move(ref f, yaw, way * speed, p, length, beam, dt);
            fol.Progress = MathF.Max(fol.Progress, stop.S - MathF.Max(0f, rem));
            if (!clear) { Report(ref f, in intent, NavigationResult.FailedBlocked, NavigationPhase.Aground); return; }
            if (rem > BerthStopM) { Report(ref f, in intent, NavigationResult.InProgress, NavigationPhase.Following); return; }
            f.Velocity.Linear = Vector3.Zero;
            float yawOff = MathF.Abs(MathF.IEEERemainder(yaw - axis, 2f * MathF.PI)) * 180f / MathF.PI;
            if (new Vector2(f.Transform.Position.X - berth.X, f.Transform.Position.Y - berth.Y).Length() > BerthToleranceM || yawOff > BerthHeadingDeg)
            {
                Report(ref f, in intent, NavigationResult.FailedBlocked, NavigationPhase.Following);
                return;
            }
            var moored = new Moored
            {
                State = MooredState.Moored, BerthX = berth.X, BerthY = berth.Y, Yaw = axis, LegM = stop.LegM, Hold = stop.Hold, Astern = (byte)(astern ? 1 : 0),
                HoldLeft = stop.Hold == RouteHold.Seconds ? stop.HoldSeconds : 0f, IntentId = intent.IntentId, Stop = (byte)Math.Min(k, 255), Last = (byte)(stop.Last ? 1 : 0),
            };
            if (!f.World.IsComponentTypeRegistered<Moored>()) f.World.RegisterComponent<Moored>();
            f.World.AddComponent(f.Self, moored);
            fol.Stage = AirStage.Holding;
            Report(ref f, in intent, stop.Last ? NavigationResult.Arrived : NavigationResult.InProgress, NavigationPhase.Completed);
        }

        /// <summary>⭐ CE-5132 — how fast a big ship turns on the spot in harbour, on her thrusters (deg/s, a design value: about in four minutes); turned to within this (rad) she starts astern.</summary>
        public const float SwingDegPerS = 0.75f;
        private const float SwungRad = 0.5f * MathF.PI / 180f;

        /// <summary>⭐⭐ <c>CE-5132</c> (OS-R5a) — stopped, then turned on the spot to <paramref name="toward"/>, the shorter way; blocked where the bow or the stern would sweep over water too shallow for her.</summary>
        private static void Swing(ref MotionFrame f, in NavigationIntent intent, in HullParamsDto p, float length, float beam, float yaw, float toward, float speed, float dt)
        {
            speed = Ease(speed, 0f, p.AccelMps2, dt);
            float next = yaw;
            bool clear = true;
            if (speed < 0.05f)
            {
                speed = 0f;
                float rate = MathF.Min(SwingDegPerS, MathF.Max(0.1f, p.TurnRateDeg)) * MathF.PI / 180f * dt;
                next = yaw + Math.Clamp(MathF.IEEERemainder(toward - yaw, 2f * MathF.PI), -rate, rate);
                if (f.Water != null)
                {
                    var at = f.Transform.Position;
                    float h = 0.5f * length, c = MathF.Cos(next) * h, s = MathF.Sin(next) * h;
                    clear = Floats(f.Water, at.X + c, at.Y + s, p.DraughtM) && Floats(f.Water, at.X - c, at.Y - s, p.DraughtM);
                    if (!clear) next = yaw;
                }
            }
            clear &= Move(ref f, next, speed, p, length, beam, dt);
            Report(ref f, in intent, clear ? NavigationResult.InProgress : NavigationResult.FailedBlocked, clear ? NavigationPhase.Following : NavigationPhase.Aground);
        }

        /// <summary>A Moor stop's point and its axis (the way the leg into it runs).</summary>
        private static void BerthPose(AirPath path, int k, out Vector2 berth, out Vector2 dir)
        {
            var stop = path.Stops[k];
            var end = AirRoute.Sample(path, stop.S).Point;
            var back = AirRoute.Sample(path, MathF.Max(0f, stop.S - MathF.Max(5f, 0.5f * stop.LegM))).Point;
            berth = new Vector2(end.X, end.Y);
            var d = berth - new Vector2(back.X, back.Y);
            dir = d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
        }

        /// <summary>⭐ CE-5087 (OS-R7) — out along the berth's axis, the heading kept, until the leg's length is made (to the approach point): astern, or ahead when moored stern-to (CE-5132). True when there.</summary>
        internal bool BackOut(ref MotionFrame f, in Moored m, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            float way = m.Astern != 0 ? -1f : 1f;
            float speed = way * Speed(f, m.Yaw);
            var at = f.Transform.Position;
            var dir = way * new Vector2(MathF.Cos(m.Yaw), MathF.Sin(m.Yaw));   // toward the quay
            float backed = Vector2.Dot(new Vector2(m.BerthX - at.X, m.BerthY - at.Y), dir);
            if (backed >= m.LegM - 0.5f) return true;
            speed = Ease(speed, -MathF.Min(BerthSpeedMps, MathF.Sqrt(2f * MathF.Max(0.1f, p.AccelMps2) * (m.LegM - backed))), p.AccelMps2, dt);
            Move(ref f, m.Yaw, way * speed, p, length, beam, dt);
            return false;
        }

        /// <summary>The first index whose arc length is at least <paramref name="s"/> (a binary search; allocation-free).</summary>
        private static int Lower(System.Collections.Immutable.ImmutableArray<float> s, float v)
        {
            int lo = 0, hi = s.Length;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (s[mid] < v) lo = mid + 1; else hi = mid; }
            return lo;
        }

        /// <summary>One step along the heading at <paramref name="speed"/>, the hull put on the water; false (and held, stopped) when the bow would meet
        /// water shallower than the draught or dry land.</summary>
        private static bool Move(ref MotionFrame f, float yaw, float speed, in HullParamsDto p, float length, float beam, float dt)
        {
            var at = f.Transform.Position;
            float flooding = Flood(ref f, in p, dt, out float settled);   // ⭐ CE-13096 (NV-10)
            // waterlogged: its TOP speed falls, stopped when full. ⭐⭐ CE-16004 — a cap, never a factor on the speed: that is fed back every tick, so 1 % of water cost 85 % of the speed (📌 gb-duel: a
            //   boat at half health lay all but still from its first second)
            if (flooding > 0f) { float most = p.MaxSpeedMps * (1f - flooding); speed = Math.Clamp(speed, -most, most); }
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float nx = at.X + c * speed * dt, ny = at.Y + s * speed * dt;
            bool clear = true;
            if (f.Water != null && MathF.Abs(speed) > 1e-4f)
            {
                float lead = MathF.Sign(speed) * length * 0.5f;     // the bow ahead, the stern astern
                // ⭐ CE-3738 — a hull already on the bed may still move toward deeper water, never toward shallower
                if (Stopped(f.Water, at.X + c * lead, at.Y + s * lead, nx + c * lead, ny + s * lead, p.DraughtM) || Stopped(f.Water, at.X, at.Y, nx, ny, p.DraughtM))
                {
                    clear = false;
                    nx = at.X; ny = at.Y; speed = 0f;
                }
            }
            float z = at.Z, pitch = 0f, roll = 0f;
            if (f.Water != null && HullFloat.Place(f.Water, f.Sea, nx, ny, yaw, length, beam, f.Time, out float wz, out float wp, out float wr))
            {
                z = wz; pitch = wp; roll = wr;
                if (flooding > 0f)
                {
                    // ⭐ CE-13096 — lower as it floods; full, it goes to the BED (keel on it) at its sink rate, listing; never a fall in one frame
                    float target = flooding < 1f ? flooding * p.FreeboardM : MathF.Max(0f, wz - (f.Water.GroundHeightAt(nx, ny) + p.DraughtM));
                    float rate = flooding < 1f ? MathF.Max(p.FreeboardM / MathF.Max(1f, p.FloodSeconds), 0.02f) : p.SinkRateMps;
                    settled += Math.Clamp(target - settled, -rate * dt, rate * dt);
                    ref var h = ref f.World.GetComponentRW<HullFlooding>(f.Self);
                    h.Settled = settled;
                    z = wz - settled;
                    roll += flooding * p.ListDegrees * (MathF.PI / 180f);
                }
                if (Dives.ParamsOf(f.World, f.Self) is { } dive) Dive(ref f, dive, in p, nx, ny, c, s, speed, length, flooding, wz, dt, ref z, ref pitch, ref roll);
            }
            float vz = dt > 0f ? (z - at.Z) / dt : 0f;
            f.Velocity.Linear = new Vector3(c * speed, s * speed, vz);
            f.Transform.Position = new WorldPoint(nx, ny, z);
            f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, new Angle(pitch), new Angle(roll)));
            return clear;
        }

        /// <summary>⭐ CE-19010 — the waves are felt less with depth: 1/e every this many metres · how fast the vertical speed changes (m/s²) · how far ahead it looks at the bed, in its own lengths.</summary>
        public const float WaveFadeM = 10f, DiveAccelMps2 = 0.15f, BedLookLengths = 3f;

        /// <summary>
        /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md US-3, §10 F-1) — a submarine's depth this tick: toward its ordered depth (<see cref="DiveOrder"/>, none ⇒ the surface), at its way
        /// × sin(the dive angle) plus what its tanks do, eased in and out; never nearer the bed (here or ahead) than its keel clearance, so it rises over a shoal by itself. A wreck goes down as any hull does.
        /// Its place and its trim come from it: the bow points the way it goes, the waves fade.
        /// </summary>
        private static void Dive(ref MotionFrame f, Fdp.Toolkit.Tkb.Domain.DiveParamsDto dive, in HullParamsDto p, float x, float y, float c, float s, float speed, float length, float flooding, float wz, float dt,
                                 ref float z, ref float pitch, ref float roll)
        {
            var w = f.World;
            float level = TerrainWater.Of(f.Water!).LevelAt(f.Water!, new Vector2(x, y));
            if (!w.IsComponentTypeRegistered<HullFlooding>()) { z -= dive.AxisBelowWaterM; return; }
            if (!w.HasComponent<HullFlooding>(f.Self))   // the first tick: born where it was placed, a height under the water line = a depth
                w.AddComponent(f.Self, new HullFlooding { DepthM = MathF.Max(0f, level - dive.AxisBelowWaterM - (float)f.Transform.Position.Z) });
            ref var h = ref w.GetComponentRW<HullFlooding>(f.Self);
            var order = w.IsComponentTypeRegistered<DiveOrder>() && w.HasComponent<DiveOrder>(f.Self) ? w.GetComponentRO<DiveOrder>(f.Self) : default;

            float keel = MathF.Max(0f, p.DraughtM);
            float room = MathF.Min(Depth(f.Water!, x, y), Depth(f.Water!, x + c * 0.5f * length, y + s * 0.5f * length));
            for (int k = 1; k <= 3; k++) room = MathF.Min(room, Depth(f.Water!, x + c * length * (BedLookLengths * k / 3f), y + s * length * (BedLookLengths * k / 3f)) is var d && d >= keel ? d : room);   // the shore itself is the route's business
            float most = MathF.Max(0f, MathF.Min(dive.MaxDepthM, room - keel - dive.KeelClearanceM));
            float want = flooding >= 1f ? MathF.Max(0f, Depth(f.Water!, x, y) - keel) : Math.Clamp(order.DepthM, 0f, most);

            float angle = (order.Quick != 0 && want > h.DepthM ? dive.QuickAngleDeg : dive.DiveAngleDeg) * (MathF.PI / 180f);
            float top = flooding >= 1f ? p.SinkRateMps : MathF.Abs(speed) * MathF.Sin(angle) + dive.BallastMps;
            float off = want - h.DepthM;
            float rate = MathF.Sign(off) * MathF.Min(top, MathF.Sqrt(2f * DiveAccelMps2 * MathF.Abs(off)));
            h.SinkingMps += Math.Clamp(rate - h.SinkingMps, -DiveAccelMps2 * 2f * dt, DiveAccelMps2 * 2f * dt);
            float next = h.DepthM + h.SinkingMps * dt;
            if ((off >= 0f && next > want) || (off <= 0f && next < want) || MathF.Abs(off) < 0.01f) { next = MathF.Abs(off) < 0.5f ? want : next; if (next == want) h.SinkingMps = 0f; }
            h.DepthM = MathF.Max(0f, next);

            float feel = MathF.Exp(-h.DepthM / WaveFadeM);
            float settled = wz - z;   // a flooding hull rides lower while it still floats
            z = level + (wz - level) * feel - dive.AxisBelowWaterM - h.DepthM - (flooding < 1f ? settled : 0f);
            roll *= feel;
            pitch = pitch * feel - (MathF.Abs(speed) > 0.5f ? MathF.Asin(Math.Clamp(h.SinkingMps / MathF.Abs(speed), -0.45f, 0.45f)) * MathF.Sign(speed) : 0f);
        }

        /// <summary>Whether a hull drawing <paramref name="draught"/> floats at (x, y): water at least that deep.</summary>
        /// <summary>
        /// ⭐⭐ CE-13096 (Water_And_Boats §9f, NV-10) — the hull's water this tick: it floods at <c>(1 − Health/Max) / FloodSeconds</c> per second (a wreck in
        /// <c>FloodSeconds</c>, a scratched hull slowly; nothing pumps it out), its <see cref="HullFlooding"/> added the first time it takes water. Returns the
        /// flooding (0 dry) and how far it had settled.
        /// </summary>
        private static float Flood(ref MotionFrame f, in HullParamsDto p, float dt, out float settled)
        {
            settled = 0f;
            var w = f.World;
            if (!w.IsComponentTypeRegistered<HullFlooding>()) return 0f;
            bool has = w.HasComponent<HullFlooding>(f.Self);
            float flooding = has ? w.GetComponentRO<HullFlooding>(f.Self).Flooding : 0f;
            if (has) settled = w.GetComponentRO<HullFlooding>(f.Self).Settled;
            if (w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(f.Self))
            {
                ref readonly var hp = ref w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(f.Self);
                float lost = hp.Max > 0f ? Math.Clamp(1f - hp.Current / hp.Max, 0f, 1f) : 0f;
                if (lost > 0f) flooding = MathF.Min(1f, flooding + lost / MathF.Max(1f, p.FloodSeconds) * dt);
            }
            if (flooding <= 0f) return 0f;
            if (!has) w.AddComponent(f.Self, new HullFlooding { Flooding = flooding });
            else w.GetComponentRW<HullFlooding>(f.Self).Flooding = flooding;
            return flooding;
        }

        private static bool Stopped(TerrainWorld world, float x, float y, float toX, float toY, float draught)
            => !Floats(world, toX, toY, draught) && !(Depth(world, toX, toY) > Depth(world, x, y));

        private static float Depth(TerrainWorld world, float x, float y)
        {
            var w = TerrainWater.Of(world);
            var pt = new Vector2(x, y);
            return w.Contains(pt) ? w.DepthAt(world, pt) : float.NegativeInfinity;
        }

        private static float BowX(in MotionFrame f, float yaw, float length) => (float)f.Transform.Position.X + MathF.Cos(yaw) * length * 0.5f;
        private static float BowY(in MotionFrame f, float yaw, float length) => (float)f.Transform.Position.Y + MathF.Sin(yaw) * length * 0.5f;

        public static bool Floats(TerrainWorld world, float x, float y, float draught)
        {
            var w = TerrainWater.Of(world);
            var pt = new Vector2(x, y);
            return w.Contains(pt) && w.DepthAt(world, pt) >= draught;
        }

        private static float Speed(in MotionFrame f, float yaw)
        {
            var v = f.Velocity.Linear;
            return v.X * MathF.Cos(yaw) + v.Y * MathF.Sin(yaw);   // the way along the heading (astern < 0)
        }

        private static float Ease(float now, float want, float accel, float dt)
        {
            float step = MathF.Max(0.05f, accel) * dt;
            return now + Math.Clamp(want - now, -step, step);
        }

        private static float Turn(float yaw, float toward, float rateDeg, float speed, float dt)
        {
            float rate = rateDeg * MathF.PI / 180f * MathF.Min(1f, MathF.Abs(speed) / FullRudderMps);
            float d = MathF.IEEERemainder(toward - yaw, 2f * MathF.PI);
            return yaw + Math.Clamp(d, -rate * dt, rate * dt);
        }

        internal static void Read(in MotionFrame f, out HullParamsDto p, out float length, out float beam)
        {
            p = Defaults; length = DefaultLengthM; beam = DefaultBeamM;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(f.World, f.Self, out var t)) return;
            p = t.GetDescriptor<HullParamsDto>() ?? Defaults;
            if (t.GetDescriptor<BodyGeometryDto>() is { Length: > 0f, Width: > 0f } g) { length = g.Length; beam = g.Width; }
        }

        internal static void Report(ref MotionFrame f, in NavigationIntent intent, NavigationResult result, NavigationPhase phase)
        {
            if (!f.World.IsComponentTypeRegistered<NavigationStatus>() || !f.World.HasComponent<NavigationStatus>(f.Self)) return;
            ref var s = ref f.World.GetComponentRW<NavigationStatus>(f.Self);
            s.IntentId = intent.IntentId;
            s.Result = result;
            s.Phase = phase;
            s.ProgressS = 0f;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13094</c> part 2 (MD-B) — moves every SURFACE body this node owns the position of, through its class's model
    /// (<see cref="MotionModelTable"/>) — the Naval domain's twin of <see cref="AirMotionSystem"/>: <c>Mode = Manual</c> with a <see cref="ManualDrive"/> through
    /// <see cref="IMotionModel.Manual"/>, anything else through <see cref="IMotionModel.Autonomous"/> (an idle boat still rides the waves). The water
    /// (terrain, sea state from the global weather, sim time) is read once per tick.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class NavalMotionSystem : IEcsModuleSystem
    {
        /// <summary>⭐ <c>CE-5087</c> — the routes a <c>FollowRoute</c> names (the host's, as <see cref="AirMotionSystem.RouteSource"/>); null = boats take point moves only.</summary>
        public IRouteSource? RouteSource { get; init; }

        /// <summary>⭐ <c>CE-5088</c> (OS-R8) — the tick's vessel boxes (<c>GroundKinematicsModule.Vessels</c>, the one owner); null = no detour.</summary>
        public VesselBoxes? Vessels { get; init; }

        // ⭐ CE-13129 — the planner's scratch (one per system: the naval phase is serial); allocations happen per ORDER, never per frame
        [Fdp.Core.WorldDerived("navmesh path scratch; refilled per order")]
        private readonly NavWaypoint[] _buf = new NavWaypoint[256];
        [Fdp.Core.WorldDerived("planner scratch points")]
        private readonly List<Vector3> _points = new();
        [Fdp.Core.WorldDerived("planner scratch waypoints")]
        private readonly List<NavRouteWaypoint> _waypoints = new();
        // ⭐ CE-5092 — the open-water route's scratch and its points (the naval phase is serial: one each)
        [Fdp.Core.WorldDerived("water-route search scratch; refilled per order")]
        private readonly WaterRouteScratch _waterScratch = new();
        [Fdp.Core.WorldDerived("water-route points; refilled per order")]
        private readonly List<Vector2> _waterPoints = new();

        private void EnsurePlan(EntityRepository repo, Entity e, in NavigationIntent intent, TerrainWorld world, INavmeshProvider? navmesh)
        {
            // ⭐ CE-5087 — a FollowRoute is sailed as drawn (OS-R4: an authored route is followed, not planned)
            if (intent.Mode == NavigationMode.FollowRoute && intent.RouteEntityId != 0 && RouteSource != null)
                NavalPlanner.EnsureRoute(repo, e, in intent, RouteSource, _waypoints, world);
            else NavalPlanner.Ensure(repo, e, in intent, world, navmesh, _buf, _points, _waypoints, _waterScratch, _waterPoints);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5087</c> (OS-R5…R7) — a hull at its berth (<see cref="Moored"/>): held exactly, its speed zero; the hold ends as a flyer's does (timed here; an
        /// Unload / Pickup released by its brain; a new order releases it too); then the ramps are waited shut and it backs out to the approach point. True while
        /// this frame is the berth's (the ordinary motion is skipped).
        /// </summary>
        private bool AtBerth(ref MotionFrame frame, in NavigationIntent intent, NavalMotionModel model, float dt)
        {
            var repo = frame.World; var e = frame.Self;
            var m = repo.GetComponentRO<Moored>(e);
            bool newOrder = intent.Mode != NavigationMode.None && intent.IntentId != m.IntentId;
            if (m.State == MooredState.Moored)
            {
                frame.Velocity.Linear = Vector3.Zero;
                if (!intent.ReleaseHold) m.ReleaseArmed = 1;
                bool released = newOrder || (m.Last == 0 && m.Hold switch
                {
                    RouteHold.Seconds => (m.HoldLeft -= dt) <= 0f,
                    RouteHold.None => true,
                    _ => intent.ReleaseHold && m.ReleaseArmed != 0,
                });
                if (released) m.State = MooredState.Releasing;
                repo.GetComponentRW<Moored>(e) = m;
                NavalMotionModel.Report(ref frame, in intent, m.Last != 0 && !released ? NavigationResult.Arrived : NavigationResult.InProgress,
                       released ? NavigationPhase.Following : m.Hold switch { RouteHold.Unload => NavigationPhase.Unloading, RouteHold.Pickup => NavigationPhase.Loading, _ => NavigationPhase.Completed });
                return true;
            }
            if (m.State == MooredState.Releasing)
            {
                frame.Velocity.Linear = Vector3.Zero;
                if (!Moored.RampsDown(repo, e)) repo.GetComponentRW<Moored>(e).State = MooredState.BackingOut;   // OS-R7: the ramps close first
                return true;
            }
            if (!model.BackOut(ref frame, in m, dt)) return true;
            repo.RemoveComponent<Moored>(e);
            // the route goes on from the approach point: the follower takes the path's place nearest the hull, past the berth
            if (intent.IntentId == m.IntentId && PathAfterBerth(repo, e, in m, frame.Transform.Position.AsVector3, out float s) && repo.HasComponent<AirFollower>(e))
            {
                ref var fol = ref repo.GetComponentRW<AirFollower>(e);
                fol.Progress = s; fol.NextStop = m.Stop + 1; fol.Stage = AirStage.Flying;
            }
            return true;
        }

        private static bool PathAfterBerth(EntityRepository repo, Entity e, in Moored m, Vector3 at, out float s)
        {
            s = 0f;
            if (!repo.HasManagedComponent<AirPath>(e)) return false;
            var path = ((ISimulationView)repo).GetManagedComponentRO<AirPath>(e);
            if (m.Stop >= path.Stops.Length) return false;
            float from = path.Stops[m.Stop].S, to = from + 2f * m.LegM, best = float.MaxValue;
            s = from;
            for (int i = 0; i < path.Points.Length; i++)
            {
                if (path.S[i] < from || path.S[i] > to) continue;
                float dx = path.Points[i].X - at.X, dy = path.Points[i].Y - at.Y, d = dx * dx + dy * dy;
                if (d < best - 0.01f) { best = d; s = path.S[i]; }
            }
            return true;
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<Locomotion>()) return;
            bool intents = repo.IsComponentTypeRegistered<NavigationIntent>();
            bool drives = repo.IsComponentTypeRegistered<ManualDrive>();
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            var sea = SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(repo, out _));
            double t = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);
            var navmesh = repo.HasSingletonManaged<INavmeshProvider>() ? repo.GetSingletonManaged<INavmeshProvider>() : null;
            bool convoy = repo.IsComponentTypeRegistered<global::CarKinem.Formation.FormationFollower>() && repo.IsComponentTypeRegistered<global::CarKinem.Formation.FormationTarget>()
                          && repo.IsComponentTypeRegistered<global::CarKinem.Formation.FormationController>() && repo.IsComponentTypeRegistered<global::CarKinem.Convoy.ConvoyTrail>();
            var query = repo.Query().With<Locomotion>().With<SimTransform>().WithOwned<SimTransform>().With<SimVelocity>().Build();
            foreach (var e in query)
            {
                var cls = repo.GetComponentRO<Locomotion>(e).Class;
                var domain = Locomotions.DomainOf(cls);
                if (domain is not (MotionDomain.Naval or MotionDomain.SeaLife)) continue;
                var model = MotionModelTable.Model(cls);
                if (model == null) continue;
                var intent = intents && repo.HasComponent<NavigationIntent>(e) ? repo.GetComponentRO<NavigationIntent>(e) : default;
                if (domain == MotionDomain.SeaLife)   // ⭐ CE-13481 — no route, no berth, no column: it swims at its point
                {
                    var swims = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e))
                        { Terrain = terrain, Water = world, Sea = sea, Time = t, Vessels = Vessels };
                    model.Autonomous(ref swims, in intent, deltaTime);
                    continue;
                }
                if (repo.IsComponentTypeRegistered<Moored>() && repo.HasComponent<Moored>(e) && model is NavalMotionModel berthed && intent.Mode != NavigationMode.Manual)
                {
                    var held = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e))
                        { Terrain = terrain, Water = world, Sea = sea, Time = t };
                    AtBerth(ref held, in intent, berthed, deltaTime);
                    continue;
                }
                // ⭐⭐ CE-19038 (DESIGN_Gangway G-5) — she does not move while her gangway is out: ordered to sail, she waits until it is up (the arbiter raises it once nobody is on it)
                if (Gangways.IsOut(repo, e))
                {
                    var lies = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e))
                        { Terrain = terrain, Water = world, Sea = sea, Time = t };
                    lies.Velocity.Linear = Vector3.Zero;
                    if (intent.Mode is not (NavigationMode.None or NavigationMode.Manual) && Gangways.Sails(repo, e))
                        NavalMotionModel.Report(ref lies, in intent, NavigationResult.InProgress, NavigationPhase.Following);
                    continue;
                }
                if (world != null && intent.Mode is not (NavigationMode.None or NavigationMode.Manual))
                    EnsurePlan(repo, e, in intent, world, navmesh);   // ⭐ CE-13129; ⭐ CE-5092 — with no navmesh too: the open-water route needs none
                var frame = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e))
                    { Terrain = terrain, Water = world, Sea = sea, Time = t, Vessels = Vessels };
                if (convoy)
                {
                    // ⭐ CE-13124 — a FOLLOWER of a column with no move of its own: the road convoy's follow drives it (its FormationTarget)
                    if (intent.Mode == NavigationMode.None && model is NavalMotionModel naval && global::CarKinem.Systems.ConvoyFollowSystem.InColumn(repo, e, out _)
                        && repo.HasComponent<global::CarKinem.Formation.FormationTarget>(e))
                    {
                        ref readonly var ft = ref repo.GetComponentRO<global::CarKinem.Formation.FormationTarget>(e);
                        if (ft.IsValid != 0) { naval.Column(ref frame, ft.TargetPosition, ft.TargetSpeed, deltaTime); continue; }
                    }
                    // ⭐ CE-13124 — the LEAD of a column slows while its column is stretched: the road convoy's cap (ConvoyLeadSystem), as a car lead's
                    if (intent.Mode is not (NavigationMode.None or NavigationMode.Manual) && repo.HasComponent<global::CarKinem.Convoy.ConvoyTrail>(e))
                    {
                        float cap = repo.GetComponentRO<global::CarKinem.Convoy.ConvoyTrail>(e).SpeedCapFactor;
                        if (cap < 1f)
                        {
                            NavalMotionModel.Read(frame, out var hp, out _, out _);
                            float top = intent.TargetSpeed > 0f ? MathF.Min(intent.TargetSpeed, hp.MaxSpeedMps) : hp.MaxSpeedMps;
                            intent.TargetSpeed = MathF.Max(0.01f, cap * top);   // 0 would read "no limit"
                        }
                    }
                }
                if (intent.Mode == NavigationMode.Manual && drives && repo.HasComponent<ManualDrive>(e))
                    model.Manual(ref frame, in repo.GetComponentRO<ManualDrive>(e), deltaTime);
                else
                    model.Autonomous(ref frame, in intent, deltaTime);
            }
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13129</c> (SR-5; 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9g NB-1 / NB-2 / NB-7) — a boat's move is PLANNED on its draught class's
    /// layer (<see cref="NavalClasses.LayerFor"/>) with the navmesh's own path query (legs chained past its corridor cap), once per order, on the node that moves
    /// it — and kept as the Muscle's per-order path (<see cref="AirPath"/>, rounded for the hull's turn by <see cref="AirRoute.Compile"/>, the corners shifted
    /// out where the water has room) with its follower (<see cref="AirFollower"/>). A point ashore within <see cref="NavalMotionModel.BeachReachM"/> of the
    /// layer is a BEACH order: the path to the nearest water, then a straight leg to the point (the stop before the end marks it). No water reaches the point ⇒
    /// an EMPTY path (the model reports FailedUnreachable). A RE-SENT move to the same point keeps the path and the follower's place. Allocates per ORDER only.
    /// </summary>
    internal static class NavalPlanner
    {
        /// <summary>A long route comes back from the navmesh in legs (its corridor is capped): at most this many are chained.</summary>
        public const int MaxLegs = 8;

        /// <summary>
        /// ⭐ <c>CE-5087</c> (OS-R4) — a boat's <c>FollowRoute</c>: the route entity's waypoints sailed as drawn (rounded to the hull's tight circle, a Moor kept
        /// exact), recompiled only when the order or the route changes. ⛔ Not planned: an authored leg through shallows is the author's (it goes aground, loudly).
        /// </summary>
        public static void EnsureRoute(EntityRepository repo, Entity e, in NavigationIntent intent, IRouteSource routes, List<NavRouteWaypoint> wps, TerrainWorld world)
        {
            if (!routes.TryGetRoute(repo, intent.RouteEntityId, wps, out bool loop, out int version)) return;
            bool table = repo.TryGetTable(typeof(AirPath), out _);
            if (table && repo.HasManagedComponent<AirPath>(e))
            {
                var have = ((ISimulationView)repo).GetManagedComponentRO<AirPath>(e);
                if (have.IntentId == intent.IntentId && have.RouteEntityId == intent.RouteEntityId && have.RouteVersion == version) return;
            }
            var at = repo.GetComponentRO<SimTransform>(e).Position.AsVector3;
            var frame = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e));
            NavalMotionModel.Read(frame, out var p, out float length, out float beam);
            // ⭐ CE-5115 (OS-R4) — sailed as drawn, but never silently aground: said once per order and route version
            if (NavalRouteCheck.TryFindShallow(world, at, wps, loop, p.DraughtM, beam, p.TurnRateDeg, out var shallow, SternRamp.Has(repo, e) ? length : 0f))
                Fdp.Core.Logging.FdpLog<NavalMotionModel>.Warn(FormattableString.Invariant($"[Naval] entity {e.Index}: {NavalRouteCheck.Text(shallow, p.DraughtM)}"));
            float omega = MathF.Max(1f, p.TurnRateDeg) * MathF.PI / 180f;
            float radius = Math.Clamp(1.2f * NavalMotionModel.FullRudderMps / omega, 4f, 40f);
            var path = AirRoute.Compile(at, wps, loop, radius, hoverAgl: 0f, ground: null);
            if (!table) repo.RegisterManagedComponent<AirPath>();
            repo.SetManagedComponent(e, path with { IntentId = intent.IntentId, RouteEntityId = intent.RouteEntityId, RouteVersion = version });
            if (!repo.IsComponentTypeRegistered<AirFollower>()) repo.RegisterComponent<AirFollower>();
            repo.SetComponent(e, AirFollower.Start);
        }

        public static void Ensure(EntityRepository repo, Entity e, in NavigationIntent intent, TerrainWorld world, INavmeshProvider? navmesh,
                                  NavWaypoint[] buf, List<Vector3> scratch, List<NavRouteWaypoint> wps, WaterRouteScratch waterScratch, List<Vector2> waterPoints)
        {
            bool table = repo.TryGetTable(typeof(AirPath), out _);
            var goal = (Vector3)intent.FinalDestination;
            AirPath? have = table && repo.HasManagedComponent<AirPath>(e) ? ((ISimulationView)repo).GetManagedComponentRO<AirPath>(e) : null;
            if (have != null && have.IntentId == intent.IntentId) return;
            bool registered = repo.IsComponentTypeRegistered<AirFollower>();
            var was = registered && repo.HasComponent<AirFollower>(e) ? repo.GetComponentRO<AirFollower>(e) : default;
            // a re-sent move to the same point (a brain re-issuing its order): the path and the follower's place are kept
            if (have != null && have.Points.Length >= 2 && Vector2.Distance(new Vector2(have.Goal.X, have.Goal.Y), new Vector2(goal.X, goal.Y)) < 1f
                && was.Stage is AirStage.Flying or AirStage.Start)
            {
                repo.SetManagedComponent(e, have with { IntentId = intent.IntentId });
                return;
            }
            var self = repo.GetComponentRO<SimTransform>(e);
            var at = self.Position.AsVector3;
            var frame = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e)) { Water = world };
            NavalMotionModel.Read(frame, out var p, out float length, out float beam);
            uint layer = (uint)NavalClasses.LayerFor(p.DraughtM);
            // ⭐ CE-5092 (sparse terrain B1 ②, §11.1, D7 R-5077) — a hull deeper than the ships' class plans on the OPEN-WATER route only; every other hull plans on
            //   its layer as before and falls back to the open-water route only when the layer gives nothing (no layer near an end, or no way joins them)
            bool deep = p.DraughtM > NavalClasses.ShipDraughtM;
            // ⚠ no navmesh at all and not deep: NO plan, as before CE-5092 (the hull steers straight at its point — a terrain without a bake, the rails' small seas)
            if (navmesh == null && !deep) return;
            AirPath? joined = null; bool atSea = false;
            if (!deep && navmesh != null)
                joined = PlanSparse(world, navmesh, buf, scratch, wps, waterScratch, waterPoints, at, goal, layer, length, p.TurnRateDeg, p.DraughtM, 0.5f * beam, p.MaxSpeedMps, 0.5f * length, out atSea);
            var path = joined
                       ?? (deep || atSea || navmesh == null ? null : Plan(world, navmesh, buf, scratch, wps, at, goal, layer, length, p.TurnRateDeg))
                       ?? PlanOnOpenWater(world, waterScratch, waterPoints, wps, at, goal, p.DraughtM, 0.5f * beam, p.TurnRateDeg, p.MaxSpeedMps, 0.5f * length, snappedEndOk: deep)   // the berth: half the beam (§11.1) — ⛔ half the LENGTH was tried: 4 eroded cells closed coast's 2 km sea to the carrier (nv-carrier-deck)
                       ?? Refused(world, e, at, goal, p.DraughtM, length, deep);
            if (!table) repo.RegisterManagedComponent<AirPath>();
            repo.SetManagedComponent(e, path with { IntentId = intent.IntentId, Goal = goal });
            if (!registered) repo.RegisterComponent<AirFollower>();
            // a hull beached by the last order backs off first (CE-13107)
            repo.SetComponent(e, was.Stage == AirStage.Beached ? AirFollower.Start with { Stage = AirStage.Refloating } : AirFollower.Start);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5102</c> (sparse terrain B7 ②, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §17, §19.8) — a move on a SPARSE terrain, where the boats'
        /// layer lies on the insets only. <paramref name="atSea"/>: both ends are clear of every inset ⊕ ring — the open-water route alone, the navmesh is not
        /// asked. One end inside an inset and the other clear of them: ONE path, the layer to (or from) a WATER PORTAL in the ring and the open-water route past it
        /// — the portal with the least layer cost (one search over all) plus water distance (one Dijkstra). Null: not a joined case (or no portal joins them) —
        /// the planner goes on as on any terrain.
        /// </summary>
        private static AirPath? PlanSparse(TerrainWorld world, INavmeshProvider navmesh, NavWaypoint[] buf, List<Vector3> pts, List<NavRouteWaypoint> wps,
                                           WaterRouteScratch water, List<Vector2> points, Vector3 at, Vector3 goal, uint layer, float length, float turnRateDeg,
                                           float draughtM, float clearanceM, float cruiseMps, float halfLengthM, out bool atSea)
        {
            atSea = false;
            if (world.Outer == null) return null;
            float ring = TerrainWaterGrid.BoatsRingM(world);
            bool aNear = NavalPortals.InInset(world, at.X, at.Y, ring), bNear = NavalPortals.InInset(world, goal.X, goal.Y, ring);
            if (!aNear && !bNear) { atSea = true; return null; }
            bool aIn = NavalPortals.InInset(world, at.X, at.Y, 0f), bIn = NavalPortals.InInset(world, goal.X, goal.Y, 0f);
            bool outward = aIn && !bNear, inward = bIn && !aNear;
            if (!outward && !inward) return null;

            var waters = TerrainWater.Of(world);
            Vector3 OnWater(Vector3 v) { float lv = waters.LevelAt(world, new Vector2(v.X, v.Y)); return new Vector3(v.X, v.Y, float.IsNaN(lv) ? v.Z : lv); }
            var inEnd = OnWater(outward ? at : goal);
            var sea = outward ? new Vector2(goal.X, goal.Y) : new Vector2(at.X, at.Y);
            if (!Nearest(navmesh, inEnd, NavalMotionModel.BeachReachM, layer, out var onLayer)) return null;
            var set = NavalPortals.Of(world, navmesh, layer, draughtM, clearanceM);
            int best = ChoosePortal(world, navmesh, set, onLayer, sea, layer, water);
            if (best < 0) return null;
            var portal = set.OnLayer[best];

            if (outward)
            {
                if (Plan(world, navmesh, buf, pts, wps, at, portal, layer, length, turnRateDeg) is not { } first) return null;
                if (!WaterWaypoints(world, water, points, wps, set.Open, portal, goal, draughtM, clearanceM, turnRateDeg, cruiseMps, halfLengthM, snappedEndOk: false)) return null;
                Prefix(wps, first);
            }
            else
            {
                if (Plan(world, navmesh, buf, pts, wps, portal, goal, layer, length, turnRateDeg) is not { } last) return null;
                if (!WaterWaypoints(world, water, points, wps, set.Open, at, portal, draughtM, clearanceM, turnRateDeg, cruiseMps, 0f, snappedEndOk: false)) return null;
                Append(wps, last);
            }
            return AirRoute.Compile(at, wps, loop: false, turnRadius: 0f, hoverAgl: 0f, ground: null, navmesh: null, layerMask: 0u);
        }

        /// <summary>The portal of <paramref name="set"/> with the least layer cost from <paramref name="onLayer"/> plus open-water distance to
        /// <paramref name="sea"/>, or −1. One navmesh search and one grid search over all of them; 0 B when warm.</summary>
        internal static int ChoosePortal(TerrainWorld world, INavmeshProvider navmesh, NavalPortals.Set set, Vector3 onLayer, Vector2 sea, uint layer, WaterRouteScratch water)
        {
            int n = set.OnLayer.Length;
            if (n == 0) return -1;
            var layerCost = water.LayerCosts(n); var seaCost = water.SeaCosts(n);
            navmesh.PathCosts(onLayer, set.OnLayer, layerCost, float.MaxValue, layer, null);
            WaterRoute.Distances(TerrainWaterGrid.Of(world), set.Open, sea, set.Cells, seaCost, water);
            int best = -1; float least = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (layerCost[i] == float.MaxValue || seaCost[i] == float.MaxValue) continue;
                float sum = layerCost[i] + seaCost[i];
                if (sum < least) { least = sum; best = i; }
            }
            return best;
        }

        // a compiled leg's points as waypoints (its corners are already rounded), its stops kept (a beach order's stop before the beach)
        private static void Append(List<NavRouteWaypoint> into, AirPath leg)
        {
            int stop = 0;
            for (int i = 1; i < leg.Points.Length; i++)
            {
                bool marked = false;
                while (stop < leg.Stops.Length && leg.Stops[stop].S <= leg.S[i] + 0.01f) { marked |= !leg.Stops[stop].Last; stop++; }
                into.Add(new NavRouteWaypoint(leg.Points[i], 0f, marked ? RouteWaypointKind.Ground : RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0));
            }
        }

        private static void Prefix(List<NavRouteWaypoint> wps, AirPath leg)
        {
            var rest = wps.ToArray();
            wps.Clear();
            Append(wps, leg);
            wps.AddRange(rest);
        }

        /// <summary>
        /// ⭐ CE-5107 (aero's CE-14031) — no route to the goal: an EMPTY path (the hull holds where it is, as before), and a WARNING a scenario run's log carries —
        /// the goal, the open-water grid's extent and the hull. ⛔ Before, the refusal was silent: 📐 a 310 m carrier ordered 100 m outside coast's 2 km grid never
        /// moved and nothing said why (aero bisected three of its own changes first). Once per order (the path keeps the intent, so the next tick does not plan again).
        /// </summary>
        private static AirPath Refused(TerrainWorld world, Entity e, Vector3 at, Vector3 goal, float draughtM, float lengthM, bool deep)
        {
            var g = TerrainWaterGrid.Of(world);
            float x1 = g.OriginX + g.Cols * g.CellM, y1 = g.OriginY + g.Rows * g.CellM;
            bool inside = goal.X >= g.OriginX && goal.X <= x1 && goal.Y >= g.OriginY && goal.Y <= y1;
            string why = inside ? "no open water deep enough joins them, or the goal is not within a cell of it" : "the goal is OUTSIDE the grid";
            Fdp.Core.Logging.FdpLog<NavalMotionModel>.Warn(FormattableString.Invariant(
                $"[NAVAL] no route for {e} (hull {lengthM:0} m, draught {draughtM:0.0} m{(deep ? ", open water only" : "")}) from ({at.X:0}, {at.Y:0}) to ({goal.X:0}, {goal.Y:0}): {why} — the open-water grid is ({g.OriginX:0}, {g.OriginY:0})..({x1:0}, {y1:0}) at {g.CellM:0} m cells; the hull holds"));
            return new AirPath();
        }

        /// <summary>
        /// The nearest point of <paramref name="layer"/> to <paramref name="p"/> within <paramref name="reach"/> (m): the search WIDENS in steps (3, 6, 12 … m) and
        /// takes the first hit. ⛔ One wide search is unreliable: 📐 a 150 m box over the coast's tiled sea returned a point in the river ~190 m away (the
        /// nearest-polygon query weighs a bounded list of the polygons in the box), so a landing craft ordered up a beach went up the river.
        /// </summary>
        internal static bool Nearest(INavmeshProvider navmesh, Vector3 p, float reach, uint layer, out Vector3 at)
        {
            for (float r = 3f; ; r = MathF.Min(reach, r * 2f))
            {
                if (navmesh.ProjectNear(p, r, out at, layer) && Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(p.X, p.Y)) <= r * 1.5f) return true;
                if (r >= reach) return false;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-5092</c> (sparse terrain B1 ②) — the path from <paramref name="at"/> to <paramref name="goal"/> on the world's OPEN-WATER grid
        /// (<see cref="TerrainWaterGrid"/>, <see cref="WaterRoute"/>) for a hull of <paramref name="draughtM"/> and <paramref name="clearanceM"/> (half its
        /// beam), or null when no open water joins them. Its points sit on the water's level; the corners are rounded for the hull's turn like the layer's path,
        /// ⚠ without the navmesh's room shift (open water has no navmesh — the grid's erosion by the clearance is the margin; B6 retires the difference).
        /// </summary>
        internal static AirPath? PlanOnOpenWater(TerrainWorld world, WaterRouteScratch scratch, List<Vector2> points, List<NavRouteWaypoint> wps,
                                                 Vector3 at, Vector3 goal, float draughtM, float clearanceM, float turnRateDeg, float cruiseMps, float halfLengthM = 0f, bool snappedEndOk = false)
            // ⭐ every corner is already an arc: Compile must not re-round the arcs' own sample points (a 40 m fillet at each 10° step put κ = 1/40 spikes along
            //   every wide arc ⇒ the follower braked for them) — radius 0 leaves them as drawn; its three-point curvature is exact on an arc
            => WaterWaypoints(world, scratch, points, wps, TerrainWaterGrid.Of(world).OpenMask(draughtM, clearanceM), at, goal, draughtM, clearanceM, turnRateDeg, cruiseMps, halfLengthM, snappedEndOk)
               ? AirRoute.Compile(at, wps, loop: false, turnRadius: 0f, hoverAgl: 0f, ground: null, navmesh: null, layerMask: 0u)
               : null;

        /// <summary>The open-water route over <paramref name="open"/> as waypoints (its corners already rounded) — <see cref="PlanOnOpenWater"/>, and one leg of a
        /// joined path (⭐ CE-5102).</summary>
        private static bool WaterWaypoints(TerrainWorld world, WaterRouteScratch scratch, List<Vector2> points, List<NavRouteWaypoint> wps, bool[] open,
                                           Vector3 at, Vector3 goal, float draughtM, float clearanceM, float turnRateDeg, float cruiseMps, float halfLengthM, bool snappedEndOk)
        {
            var grid = TerrainWaterGrid.Of(world);
            if (!WaterRoute.Plan(grid, open, new Vector2(at.X, at.Y), new Vector2(goal.X, goal.Y), scratch, points)) return false;
            var water = TerrainWater.Of(world);
            float z = water.LevelAt(world, new Vector2(at.X, at.Y));
            if (float.IsNaN(z)) z = at.Z;
            // the route's end: the goal itself when the snapped end is within its cell — ⭐ else NO route (found with sr-gun-run): a goal snapped up to three cells
            //   away is a DIFFERENT point; the hull would "arrive" outside the cove it was sent into and its behaviour would read success. Unreachable stays loud.
            //   ⭐ a DEEP hull (the open-water route is its only planner) is not refused for the grid's coarseness (found with nv-carrier-deck): when the goal itself
            //   floats the hull (its true depth), the route ends with a straight last leg from the snapped cell to it
            var goal2 = new Vector2(goal.X, goal.Y);
            var deepMask = grid.OpenMask(draughtM, 0f);
            bool Straight(Vector2 a, Vector2 b) => StraightOn(grid, deepMask, a, b);
            if (Vector2.Distance(points[^1], goal2) >= TerrainWaterGrid.CellM)
            {
                if (!snappedEndOk || !NavalMotionModel.Floats(world, goal.X, goal.Y, draughtM)) return false;
                if (points.Count >= 2 && Straight(points[^2], goal2)) points[^1] = goal2; else points.Add(goal2);
            }
            else points[^1] = goal2;
            // ⭐ the route STARTS at the hull, not at its snapped cell's centre (found with nv-carrier-deck: the centre lay 25 m BEHIND the carrier, so its first
            //   leg was a U-turn a 342 m hull takes on a ~700 m circle) — the hull's own point replaces the centre when the line on from it floats the hull
            var start2 = new Vector2(at.X, at.Y);
            if (points.Count >= 2 && Straight(start2, points[1])) points[0] = start2; else points.Insert(0, start2);
            // ⭐ the BOW's room at the end (found with the carrier): a long hull stopping at its point puts its bow half a length further along its last leg — the
            //   end comes back along that leg until the bow there lies on water deep enough for the draught (it stops short of the shallows, as a ship does)
            if (points.Count >= 2 && halfLengthM > 0f)
            {
                var deep = grid.OpenMask(draughtM, 0f);
                Vector2 from2 = points[^2], end = points[^1];
                float legLen = Vector2.Distance(from2, end);
                if (legLen > 1e-3f)
                {
                    Vector2 dir = (end - from2) / legLen;
                    for (float back = 0f; back < legLen; back += 10f)
                    {
                        var e = end - dir * back; var bow = e + dir * halfLengthM;
                        if (grid.CellOf(bow.X, bow.Y, out int bc, out int br) && deep[br * grid.Cols + bc]) { points[^1] = e; break; }
                    }
                }
            }
            // ⭐ the ROOM PREDICATE (§11.1, found with the carrier): each corner is filleted with the WIDEST arc the hull would take at its speed (v / ω), halved
            //   until the whole fillet lies on water open to this hull (the grid's mask) — down to the hull's tight circle. A 40 m corner made a 342 m carrier
            //   crawl at 2 m/s for a hull length before every turn (its turn rate allows ω·r).
            float omega = MathF.Max(1f, turnRateDeg) * MathF.PI / 180f;
            float tight = Math.Clamp(1.2f * NavalMotionModel.FullRudderMps / omega, 4f, 40f);
            float wide = MathF.Max(tight, cruiseMps / omega);
            wps.Clear();
            for (int k = 1; k < points.Count; k++)
            {
                if (k == points.Count - 1) { Add(points[k]); break; }
                Vector2 a = points[k - 1], p = points[k], b = points[k + 1];
                Vector2 u = Vector2.Normalize(a - p), v = Vector2.Normalize(b - p);
                float cos = Math.Clamp(Vector2.Dot(u, v), -1f, 1f);
                float theta = MathF.Acos(cos);                         // the angle between the two legs at the corner (π = straight on)
                if (theta > MathF.PI - 0.02f) { Add(p); continue; }    // straight on: no fillet
                float half = 0.5f * theta;
                float maxT = 0.5f * MathF.Min(Vector2.Distance(a, p), Vector2.Distance(b, p));   // each tangent point within half its leg
                float r = MathF.Min(wide, maxT * MathF.Tan(half));
                bool placed = false;
                for (; r >= tight * 0.99f; r *= 0.5f)
                {
                    if (FilletOpen(grid, open, p, u, v, half, r)) { Fillet(p, u, v, half, r); placed = true; break; }
                }
                if (!placed)
                {
                    // no room for a wide arc: the hull's TIGHT circle (as the layer's path takes it), where the legs allow it, else the bare corner
                    float rt = MathF.Min(tight, maxT * MathF.Tan(half));
                    if (rt > 1f) Fillet(p, u, v, half, rt); else Add(p);
                }
            }
            return true;

            void Add(Vector2 q)
            {
                float lv = water.LevelAt(world, q);
                wps.Add(new NavRouteWaypoint(new Vector3(q.X, q.Y, float.IsNaN(lv) ? z : lv), 0f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0));
            }
            void Fillet(Vector2 c, Vector2 u, Vector2 v, float half, float r)
            {
                // the arc from the tangent point on the incoming leg to the one on the outgoing leg, in about 10° steps
                float tlen = r / MathF.Tan(half);
                Vector2 t1 = c + u * tlen, t2 = c + v * tlen;
                Vector2 bis = Vector2.Normalize(u + v);
                Vector2 centre = c + bis * (r / MathF.Sin(half));
                float a1 = MathF.Atan2(t1.Y - centre.Y, t1.X - centre.X), a2 = MathF.Atan2(t2.Y - centre.Y, t2.X - centre.X);
                float sweep = MathF.IEEERemainder(a2 - a1, 2f * MathF.PI);
                int n = Math.Max(2, (int)MathF.Ceiling(MathF.Abs(sweep) / (10f * MathF.PI / 180f)));
                for (int i = 0; i <= n; i++) { float ang = a1 + sweep * i / n; Add(centre + r * new Vector2(MathF.Cos(ang), MathF.Sin(ang))); }
            }
        }

        /// <summary>⭐ CE-5092 — the segment lies on cells deep enough for the hull (sampled every 10 m; no clearance — a short join at the ends).</summary>
        private static bool StraightOn(WaterGrid grid, bool[] mask, Vector2 a, Vector2 b)
        {
            int n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / 10f));
            for (int i = 0; i <= n; i++)
            {
                var q = Vector2.Lerp(a, b, i / (float)n);
                if (!grid.CellOf(q.X, q.Y, out int c, out int r) || !mask[r * grid.Cols + c]) return false;
            }
            return true;
        }

        /// <summary>⭐ CE-5092 — the fillet of radius <paramref name="r"/> at corner <paramref name="c"/> (legs along <paramref name="u"/>, <paramref name="v"/>) lies wholly
        /// on cells open to the hull (sampled every 10 m along the arc).</summary>
        private static bool FilletOpen(WaterGrid grid, bool[] open, Vector2 c, Vector2 u, Vector2 v, float half, float r)
        {
            float tlen = r / MathF.Tan(half);
            Vector2 t1 = c + u * tlen, t2 = c + v * tlen;
            Vector2 centre = c + Vector2.Normalize(u + v) * (r / MathF.Sin(half));
            float a1 = MathF.Atan2(t1.Y - centre.Y, t1.X - centre.X), a2 = MathF.Atan2(t2.Y - centre.Y, t2.X - centre.X);
            float sweep = MathF.IEEERemainder(a2 - a1, 2f * MathF.PI);
            int n = Math.Max(2, (int)MathF.Ceiling(MathF.Abs(sweep) * r / 10f));
            for (int i = 0; i <= n; i++)
            {
                float ang = a1 + sweep * i / n;
                var q = centre + r * new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                if (!grid.CellOf(q.X, q.Y, out int cc, out int rr) || !open[rr * grid.Cols + cc]) return false;
            }
            return true;
        }

        /// <summary>The path from <paramref name="at"/> to <paramref name="goal"/> on <paramref name="layer"/>, or null when no water reaches it.</summary>
        internal static AirPath? Plan(TerrainWorld world, INavmeshProvider navmesh, NavWaypoint[] buf, List<Vector3> pts, List<NavRouteWaypoint> wps,
                                      Vector3 at, Vector3 goal, uint layer, float length, float turnRateDeg)
        {
            var water = TerrainWater.Of(world);
            Vector3 OnWater(Vector3 v, float fallbackZ)
            {
                float lv = water.LevelAt(world, new Vector2(v.X, v.Y));
                return new Vector3(v.X, v.Y, float.IsNaN(lv) ? fallbackZ : lv);
            }
            var from = OnWater(at, at.Z);
            var to = OnWater(goal, from.Z);
            // the start: on the layer, or (a beached hull, a hull in the shallows) the nearest water of its class
            if (!Nearest(navmesh, from, NavalMotionModel.BeachReachM, layer, out var start)) return null;
            // the end: on the layer — or ashore / in the shallows near it (a BEACH order) — or nowhere (unreachable)
            if (!Nearest(navmesh, to, NavalMotionModel.BeachReachM, layer, out var end)) return null;
            bool beach = Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(to.X, to.Y)) > 3f;
            pts.Clear();
            pts.Add(at);
            var cur = start;
            for (int leg = 0; leg < MaxLegs; leg++)
            {
                // ⭐ the navmesh's own query, which returns a PARTIAL corridor when the route is longer than its cap — ⛔ not RoutePlanner: it asks PathCost
                //   first, and a corridor past the cap costs MaxValue ⇒ "unreachable" for any mover but a vehicle (📐 Štěchovice: the river → the reservoir was
                //   refused outright); its roads, doors and vehicle fallbacks do not apply to water
                int n = navmesh.PlanPath(cur, end, buf, layer);
                if (n < 2) return null;
                for (int k = 0; k < n; k++)
                    if (Vector2.Distance(new Vector2(buf[k].Position.X, buf[k].Position.Y), new Vector2(pts[^1].X, pts[^1].Y)) > 0.5f) pts.Add(buf[k].Position);
                var last = buf[n - 1].Position;
                if (Vector2.Distance(new Vector2(last.X, last.Y), new Vector2(end.X, end.Y)) < 2f) break;
                if (Vector2.Distance(new Vector2(last.X, last.Y), new Vector2(cur.X, cur.Y)) < 5f) return null;   // no way on: a partial path that ends short
                if (leg == MaxLegs - 1) return null;
                cur = last;
            }
            if (Vector2.Distance(new Vector2(pts[^1].X, pts[^1].Y), new Vector2(end.X, end.Y)) >= 2f) return null;
            if (beach) pts.Add(to);
            wps.Clear();
            for (int k = 1; k < pts.Count; k++)
            {
                bool beachStart = beach && k == pts.Count - 2;   // the last water point: the beach leg begins here (a stop that is not the end)
                wps.Add(new NavRouteWaypoint(pts[k], 0f, beachStart ? RouteWaypointKind.Ground : RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0));
            }
            // the corners rounded to the hull's TIGHTEST circle (the rudder bites fully from FullRudderMps: R = v / ω there), with a fifth to spare — ⛔ not
            //   1.5 hull lengths: 📐 the Swift's 23 m fillet cut 9.5 m inside a river's 90° turn into a channel and its centre went aground in the corner
            float omega = MathF.Max(1f, turnRateDeg) * MathF.PI / 180f;
            float radius = Math.Clamp(1.2f * NavalMotionModel.FullRudderMps / omega, 4f, 40f);
            return AirRoute.Compile(at, wps, loop: false, turnRadius: radius, hoverAgl: 0f, ground: null, navmesh: navmesh, layerMask: layer);
        }
    }

    /// <summary>⭐ <c>CE-13094</c> part 2 (MD-B) — the NAVAL domain's module, beside <c>GroundKinematicsModule</c> and <see cref="AirMotionModule"/>
    /// (<c>SimHostCoreLogicPack</c>: the SimHost and the editor's Muscle).</summary>
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class NavalMotionModule
    {
        public NavalMotionModule(IRouteSource? routes, VesselBoxes? vessels) => PostSimulationSystems = new IEcsModuleSystem[] { new NavalMotionSystem { RouteSource = routes, Vessels = vessels } };

        /// <summary>Systems that run in the PostSimulation phase, in order.</summary>
        public IReadOnlyList<IEcsModuleSystem> PostSimulationSystems { get; }
    }

    /// <summary>
    /// ⭐ <c>CE-13094</c> part 2 — projects <c>Gen.Hull</c>: the navigation contract a behaviour's <c>MoveTo</c> writes and reads
    /// (<see cref="NavigationIntent"/>, <see cref="NavigationStatus"/>), which only ground physics (<c>VehicleKinematicsTkbTranslator</c>) and flight
    /// (<see cref="FlightTkbTranslator"/>) gave until now. The hull's parameters stay in the TKB (read by the model) — no component.
    /// </summary>
    public sealed class HullTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(HullParamsDto); }

        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(NavigationIntent);
            yield return typeof(NavigationStatus);
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<HullParamsDto>() == null) return;
            if (repo.IsComponentTypeRegistered<NavigationIntent>() && !repo.HasComponent<NavigationIntent>(entity)) repo.AddComponent(entity, default(NavigationIntent));
            if (repo.IsComponentTypeRegistered<NavigationStatus>() && !repo.HasComponent<NavigationStatus>(entity)) repo.AddComponent(entity, default(NavigationStatus));
        }
    }
}
