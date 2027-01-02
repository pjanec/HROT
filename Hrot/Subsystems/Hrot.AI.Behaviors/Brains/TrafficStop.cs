using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Squad.Command;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13385</c> — what the patrol saw a car do.</summary>
    public enum TrafficOffence : byte { NoOffence = 0, Speeding = 1, Swerving = 2 }

    /// <summary>
    /// ⭐ <c>CE-13385</c> (S6 E17; 📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §16) — the traffic stop a patrol car is making, and the car it
    /// is watching for swerving. ⭐ It lives in the patrol's own state (<see cref="CityPatrolState.Stop"/>): a stop is part of his patrol, and the car he last
    /// stopped is remembered across it (⛔ a released speeder is not stopped again a second later).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TrafficStopState
    {
        /// <summary>The stop's phase (<see cref="TrafficStops.Phase"/>).</summary>
        public byte Phase;
        public byte Offence, Signalled, Ordered;
        /// <summary>The car being stopped.</summary>
        public Entity Car;
        /// <summary>His officer, sent to the window, and how many were aboard his car when he got out (back to that many = done).</summary>
        public Entity Officer;
        public byte AboardAtStop;
        public SimInstant PhaseSince, IssuedAt;
        /// <summary>The direction of the stopped car's ROAD (its way), set at the signal: "behind it" is along this, ⛔ not along the car's own heading (📐 a car
        /// pulled in at an angle sent the patrol to park IN FRONT of it).</summary>
        public Vector2 Course;
        /// <summary>Where he goes: <see cref="TrafficStops.BehindM"/> behind the point the car was asked to stop at.</summary>
        public Vector3 Behind;
        /// <summary>Since when the car has stood (it must stand <see cref="TrafficStops.StandSeconds"/> before he pulls in: 📐 a car slowing in a turn read as "stopped").</summary>
        public SimInstant StandingSince;
        /// <summary>The car he is watching for swerving: its last steer sign, how often it flipped, and since when.</summary>
        public Entity Watch;
        public sbyte LastSign;
        public byte Flips;
        public SimInstant WatchSince, Sampled;
        /// <summary>The car he stopped last, which he does not stop again until <see cref="DoneUntil"/>.</summary>
        public Entity Done;
        public SimInstant DoneUntil;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13385</c> (S6 E17; 📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §16) — THE TRAFFIC STOP, the patrol car's half.
    /// <para>⭐ He NOTICES a car breaking a rule in front of him by what it does, measured: faster than the town's limit (<see cref="SpeedingMps"/>), or
    /// SWERVING (its steering flips side <see cref="SwerveFlips"/> times within <see cref="SwerveSeconds"/> — a drunk driver weaves).</para>
    /// <para>⭐ Then: lights on (his own beacon) and after it; the car is asked to PULL OVER (<c>StopAtSignal</c> with a kerb offset — the checkpoint's stop, ⛔
    /// not a second one), he stops behind it, and sends his officer to the window (<c>TrafficStopTalk</c>). Back aboard ⇒ lights off, the patrol goes on.</para>
    /// <para>⭐ Parallel (R-4212): he writes only his own car (locomotion, lights, his own patrol state); the stopped car and his officer are told by event
    /// (a reaction, an order); the cars he watches are read from the last tick (<c>VehicleState</c> is declared in <see cref="AiBrainReads"/>).</para>
    /// </summary>
    public static class TrafficStops
    {
        public enum Step : byte { Idle = 0, Busy = 1, Ended = 2 }
        public enum Phase : byte { Watching = 0, Follow = 1, PullIn = 2, Talk = 3 }

        /// <summary>The fallback speed limit (m/s, 50 km/h) where the road graph says none — ⭐ the road's own <c>speedLimit</c> rules (<see cref="LimitAt"/>).</summary>
        public const float TownLimitMps = 13.9f;
        /// <summary>A car this much over its ROAD's limit is speeding (m/s): + 10 km/h — a patrol does not stop a car for 52 km/h in a 50.</summary>
        public const float OverLimitMps = 2.8f;
        /// <summary>Speeding where no road limit is known (m/s): the town's limit + <see cref="OverLimitMps"/>.</summary>
        public const float SpeedingMps = TownLimitMps + OverLimitMps;
        /// <summary>How near (m) a car must be for him to notice what it does.</summary>
        public const float NoticeM = 50f;
        /// <summary>Swerving: the steering past this (rad, ~4°) on alternate sides, this many flips, within this long (s).</summary>
        public const float SwerveRad = 0.07f, SwerveSeconds = 8f;
        public const int SwerveFlips = 3;
        /// <summary>Within this (m) with his lights on, the car is asked to pull over, this far ahead (m), this far right of its course (m, at the kerb).</summary>
        public const float SignalM = 60f, PullOverAheadM = 50f, KerbM = 0.9f;
        /// <summary>How hard a car brakes to pull over (m/s²) · half a car's width (m) · a car this far (m) from a road line is not on a road.</summary>
        public const float BrakeMps2 = 2.5f, CarHalfWidthM = 1.0f, RoadM = 10f;
        /// <summary>A car pulls over at least this far (m) short of the next junction.</summary>
        public const float JunctionClearM = 15f;
        /// <summary>He stops this far (m) behind it · a car this slow (m/s) is standing · he gives up a chase after this long (s) · a stop after this long (s).</summary>
        public const float BehindM = 9f, StandingMps = 0.3f, ChaseSeconds = 120f, StopSeconds = 600f;
        /// <summary>The car he stopped is not stopped again for this long (s).</summary>
        public const double DoneSeconds = 3600.0;
        /// <summary>📐 a 2 m arrival made the pulling-in car loop round its point (the checkpoint measured the same at 3 m, K-6).</summary>
        private const float PullInArrivalM = 4f, PullInSpeed = 3f;
        /// <summary>How long (s) he waits for his officer to get out before giving the stop up.</summary>
        public const float OutWaitSeconds = 60f;
        /// <summary>How long (s) the car must stand before he pulls in behind it.</summary>
        public const float StandSeconds = 2f;
        /// <summary>How fast he drives to his stand behind it (m/s): lights on, faster than the town (≈ 55 km/h).</summary>
        public const float ChaseSpeed = 15f;
        /// <summary>Behind a car still moving he holds back once within <see cref="BehindM"/> + this (m), and goes on only once beyond <see cref="BehindM"/> + <see cref="GoGapM"/>.</summary>
        public const float HoldGapM = 8f, GoGapM = 14f;

        [System.ThreadStatic] private static EntityQuery? t_cars;
        [System.ThreadStatic] private static EntityRepository? t_carsFor;

        /// <summary>One tick of his traffic stop. <see cref="Step.Busy"/> while it owns his car; <see cref="Step.Ended"/> the tick it ends.</summary>
        public static Step Run(ref TrafficStopState s, Entity self, EntityRepository world, Vector3 at)
        {
            double now = world.SimulationTime;
            if (s.Phase == (byte)Phase.Watching)
            {
                var offence = Notice(ref s, self, world, at, now, out var seen);
                if (offence == TrafficOffence.NoOffence) return Step.Idle;
                s.Car = seen; s.Offence = (byte)offence; s.Signalled = 0; s.Ordered = 0; s.Officer = Entity.Null;
                s.Phase = (byte)Phase.Follow; s.PhaseSince = (SimInstant)now; s.IssuedAt = default;
                LocomotionMoveTo.Stop(world, self);   // ⭐ off his leg: 📐 left driving it, a patrol ahead of the car drove into it
            }

            var target = s.Car;
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)) return End(ref s, self, world, now);
            EmergencyRunBehavior.SetBeacon(world, self, true);
            var t = world.GetComponentRO<SimTransform>(target);
            var car = (Vector3)t.Position;
            var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var fwd = new Vector2(f3.X, f3.Y);
            fwd = fwd.LengthSquared() < 1e-4f ? Vector2.UnitX : Vector2.Normalize(fwd);
            var way = s.Signalled != 0 && s.Course.LengthSquared() > 0.5f ? s.Course : fwd;
            var behind = new Vector3(car.X - way.X * BehindM, car.Y - way.Y * BehindM, car.Z);
            float far = new Vector2(at.X - car.X, at.Y - car.Y).Length();

            switch ((Phase)s.Phase)
            {
                case Phase.Follow:
                    if (now - (double)s.PhaseSince >= ChaseSeconds) return End(ref s, self, world, now);
                    if (s.Signalled == 0 && far <= SignalM)
                    {
                        s.Course = Signal(world, target, car, fwd, SpeedOf(world, target), out var stopAt);
                        s.Behind = new Vector3(stopAt.X - s.Course.X * BehindM, stopAt.Y - s.Course.Y * BehindM, at.Z);
                        s.Signalled = 1;
                    }
                    if (SpeedOf(world, target) > StandingMps) s.StandingSince = default;
                    else if (s.StandingSince == default) s.StandingSince = (SimInstant)now;
                    if (s.Signalled != 0 && s.StandingSince != default && now - (double)s.StandingSince >= StandSeconds && far <= SignalM)
                    {
                        s.Phase = (byte)Phase.PullIn; s.PhaseSince = (SimInstant)now; s.IssuedAt = default;
                        return Step.Busy;
                    }
                    // ⭐⭐ he goes ONCE to a FIXED point, 9 m behind where the car was asked to stop. 📐 s6-traffic-stop measured both wrong ways: re-aimed
                    //   at the moving car every second, a turning patrol circled in 5 m loops and never closed; and a patrol AHEAD of the car, facing it,
                    //   drove head-on into it. ⇒ while it is still ahead of him (it has not passed), he waits at the kerb
                    if (s.Signalled == 0) return Step.Busy;
                    // ⭐ and he never crowds or passes a car that is still moving (📐 measured: driving at 15 m/s for his fixed stand, he overtook the slowing
                    //   car and it swerved off the road round him). The gap is along the road: negative while he is still ahead of it
                    float gap = Vector2.Dot(new Vector2(car.X - at.X, car.Y - at.Y), way);
                    bool moving = SpeedOf(world, target) > StandingMps;
                    if (moving && gap < BehindM + HoldGapM)
                    {
                        if (s.IssuedAt != default) { LocomotionMoveTo.Stop(world, self); s.IssuedAt = default; }
                        return Step.Busy;
                    }
                    if (s.IssuedAt == default && moving && gap < BehindM + GoGapM) return Step.Busy;   // hysteresis: not stop-go at one line
                    if (s.IssuedAt == default || LocomotionMoveTo.Status(world, self) != NodeStatus.Running && new Vector2(at.X - s.Behind.X, at.Y - s.Behind.Y).Length() > BehindM)
                    {
                        LocomotionMoveTo.Issue(world, self, s.Behind, ChaseSpeed, BehindM * 0.4f, MoveGait.Keep, onSurface: true, source: MoveSource.Order, roadUse: RoadUse.Never);
                        s.IssuedAt = (SimInstant)now;
                    }
                    return Step.Busy;

                case Phase.PullIn:
                    if (now - (double)s.PhaseSince >= ChaseSeconds) return End(ref s, self, world, now);
                    if ((double)s.IssuedAt <= 0)
                    {
                        // ⭐ the last metres straight in behind it, at the kerb as it is (⛔ not the traffic's lane: he parks, he does not queue)
                        LocomotionMoveTo.Issue(world, self, behind, PullInSpeed, PullInArrivalM, MoveGait.Keep, onSurface: true, source: MoveSource.Order, roadUse: RoadUse.Never);
                        s.IssuedAt = (SimInstant)now;
                        return Step.Busy;
                    }
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running && new Vector2(at.X - behind.X, at.Y - behind.Y).Length() > PullInArrivalM) return Step.Busy;
                    LocomotionMoveTo.Stop(world, self);
                    s.Officer = OfficerOf(world, self);
                    if (s.Officer.IsNull) return End(ref s, self, world, now);
                    s.AboardAtStop = StopAtSignalBehavior.Aboard(world, self);
                    SendOfficer(world, self, s.Officer, target, (TrafficOffence)s.Offence, way);
                    s.Phase = (byte)Phase.Talk; s.PhaseSince = (SimInstant)now;
                    return Step.Busy;

                case Phase.Talk:
                {
                    // ⭐ done when he has got OUT and is back aboard with as many as when he left — or one more (the arrested driver in the back).
                    //   📐 Measured: "back aboard" read before he had even got out ended the stop at once, and the patrol drove off from its own arrest
                    int aboard = StopAtSignalBehavior.Aboard(world, self);
                    bool back = world.IsAlive(s.Officer) && world.HasComponent<IsEmbarkedTag>(s.Officer) && world.GetComponentRO<IsEmbarkedTag>(s.Officer).VehicleEntity == self;
                    if (!back) s.Ordered = 2;                                                                // he is out
                    if (s.Ordered != 2 && now - (double)s.PhaseSince >= OutWaitSeconds) return End(ref s, self, world, now);   // he never got out
                    if ((s.Ordered == 2 && back && aboard >= s.AboardAtStop) || now - (double)s.PhaseSince >= StopSeconds) return End(ref s, self, world, now);
                    return Step.Busy;
                }
            }
            return End(ref s, self, world, now);
        }

        /// <summary>
        /// What he sees a car near him do: the nearest car breaking a rule within <see cref="NoticeM"/> — speeding at once; swerving after watching it.
        /// ⭐ A car of his own side (a police car), one with nobody aboard, and the car he stopped last are not his business.
        /// </summary>
        public static TrafficOffence Notice(ref TrafficStopState s, Entity self, EntityRepository world, Vector3 at, double now, out Entity found)
        {
            found = Entity.Null;
            if (!world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>() || !world.IsComponentTypeRegistered<PassengerBuffer>()) return TrafficOffence.NoOffence;
            if (!ReferenceEquals(t_carsFor, world) || t_cars == null)
            {
                t_cars = world.Query().With<global::CarKinem.Core.VehicleState>().With<PassengerBuffer>().With<SimTransform>().Build();
                t_carsFor = world;
            }
            var mySide = SideOf(world, self);
            float best = NoticeM * NoticeM;
            Entity nearest = Entity.Null;
            var offence = TrafficOffence.NoOffence;
            foreach (var e in t_cars)
            {
                if (e == self || !world.IsAlive(e)) continue;
                if (e == s.Done && now < (double)s.DoneUntil) continue;
                if (mySide != ForceId.Neutral && SideOf(world, e) == mySide) continue;
                if (StopAtSignalBehavior.Aboard(world, e) == 0) continue;
                if (BeaconOn(world, e)) continue;                                                       // ⛔ another emergency vehicle on a run
                var p = (Vector3)world.GetComponentRO<SimTransform>(e).Position;
                float d = new Vector2(p.X - at.X, p.Y - at.Y).LengthSquared();
                if (d > best) continue;
                best = d;
                nearest = e;
            }
            if (nearest.IsNull) { s.Watch = Entity.Null; s.Flips = 0; return TrafficOffence.NoOffence; }
            ref readonly var state = ref world.GetComponentRO<global::CarKinem.Core.VehicleState>(nearest);
            if (state.Speed > LimitAt(world, (Vector3)world.GetComponentRO<SimTransform>(nearest).Position) + OverLimitMps) offence = TrafficOffence.Speeding;
            else if (Swerves(ref s, nearest, state.SteerAngle.Radians, now)) offence = TrafficOffence.Swerving;
            if (offence != TrafficOffence.NoOffence) { found = nearest; s.Watch = Entity.Null; s.Flips = 0; }
            return offence;
        }

        /// <summary>⭐ Swerving, measured on the car he is watching: its steering past <see cref="SwerveRad"/> on alternate sides <see cref="SwerveFlips"/> times
        /// within <see cref="SwerveSeconds"/>. ⛔ A turn at a junction is ONE side, held: it never counts.</summary>
        public static bool Swerves(ref TrafficStopState s, Entity car, float steer, double now)
        {
            if (s.Watch != car || now - (double)s.WatchSince > SwerveSeconds) { s.Watch = car; s.WatchSince = (SimInstant)now; s.Flips = 0; s.LastSign = 0; }
            sbyte sign = steer > SwerveRad ? (sbyte)1 : steer < -SwerveRad ? (sbyte)-1 : (sbyte)0;
            if (sign == 0) return false;
            if (s.LastSign != 0 && sign != s.LastSign) s.Flips++;
            s.LastSign = sign;
            return s.Flips >= SwerveFlips;
        }

        /// <summary>The car is asked to pull over — a REACTION (an event, never a write): <c>StopAtSignal</c> at the kerb ahead (<c>PullOverPoint</c>).</summary>
        private static Vector2 Signal(EntityRepository world, Entity car, Vector3 at, Vector2 fwd, float speed, out Vector2 stopAt)
        {
            float ahead = AheadFor(speed);
            var stop = PullOverPoint(world, at, fwd, ahead, out var onRoad, out var course);
            if (!onRoad)   // no road graph: on its own course, to its right
                stop = new Vector2(at.X + fwd.X * ahead + fwd.Y * KerbM, at.Y + fwd.Y * ahead - fwd.X * KerbM);
            world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = car, IntentId = BehaviorNames.StopAtSignal, Origin = BehaviorOrigin.Reaction,
                JsonParams = string.Create(CultureInfo.InvariantCulture, $"{{\"X\":{stop.X:R},\"Y\":{stop.Y:R},\"Kerb\":{KerbM:R}}}"),
            });
            stopAt = stop;
            return onRoad ? course : fwd;
        }

        /// <summary>
        /// ⭐ <c>CE-13402</c> — the speed limit (m/s) of the road at <paramref name="at"/>: the road graph's segment <c>SpeedLimit</c> (📐 demo-city-green: 60 km/h on its
        /// avenues, 50 / 40 / 20 elsewhere — one town limit stopped lawful avenue traffic), else <see cref="TownLimitMps"/>.
        /// </summary>
        public static float LimitAt(EntityRepository world, Vector3 at)
        {
            var holder = Fdp.Toolkit.Spatial.Eqs.RoadWalk.HolderOf(world);
            if (holder == null) return TownLimitMps;
            using var lease = holder.Borrow();
            var blob = lease.Value;
            if (!blob.Segments.IsCreated || blob.Segments.Length == 0 || !blob.GridHead.IsCreated) return TownLimitMps;
            var (seg, _, dist) = global::CarKinem.Road.RoadGraphNavigator.FindClosestRoadPoint(new Vector2(at.X, at.Y), blob);
            if (seg < 0 || dist > RoadM) return TownLimitMps;
            float limit = blob.Segments[seg].SpeedLimit;
            return limit > 0.5f ? limit : TownLimitMps;
        }

        /// <summary>⭐ How far ahead (m) the car is asked to stop: room to brake from <paramref name="speed"/> at <see cref="BrakeMps2"/>, then the creep and its arrival.
        /// 📐 s6-traffic-stop's first run: a speeder at 16 m/s asked to stop 50 m ahead overshot its creep point and LOOPED back off the road.</summary>
        public static float AheadFor(float speed)
            => System.MathF.Max(PullOverAheadM, speed * speed / (2f * BrakeMps2) + StopAtSignalBehavior.CreepMetres + StopAtSignalBehavior.ArrivalMetres + 5f);

        /// <summary>
        /// ⭐⭐ Where a car at <paramref name="at"/> going <paramref name="heading"/> pulls over, <paramref name="ahead"/> m on: ON ITS ROAD (the road graph's line through it,
        /// oriented by its heading), at the RIGHT-hand kerb — the carriageway's half-width less the car's half-width (<see cref="CarHalfWidthM"/>). 📐 Measured:
        /// projected on the car's own heading, a WEAVING car (20° off at that instant) was sent 14 m off the road. False ⇒ no road graph here.
        /// </summary>
        public static Vector2 PullOverPoint(EntityRepository world, Vector3 at, Vector2 heading, float ahead, out bool onRoad)
            => PullOverPoint(world, at, heading, ahead, out onRoad, out _);

        /// <summary>The pull-over point (above), and the road's direction there (<paramref name="course"/>).</summary>
        public static Vector2 PullOverPoint(EntityRepository world, Vector3 at, Vector2 heading, float ahead, out bool onRoad, out Vector2 course)
        {
            onRoad = false;
            course = heading;
            var holder = Fdp.Toolkit.Spatial.Eqs.RoadWalk.HolderOf(world);
            if (holder == null) return default;
            using var lease = holder.Borrow();
            var blob = lease.Value;
            if (!blob.Segments.IsCreated || blob.Segments.Length == 0 || !blob.GridHead.IsCreated) return default;
            var here = new Vector2(at.X, at.Y);
            var (seg, centre, dist) = global::CarKinem.Road.RoadGraphNavigator.FindClosestRoadPoint(here, blob);
            if (seg < 0 || dist > RoadM) return default;
            var tangent = RoadTangent(blob, seg, centre, heading);
            // ⭐ never in or just past a junction: a road node within JunctionClearM of the stop (along its road) pulls the stop back short of it. 📐 Measured:
            //   50 m ahead ran into a junction and the stop landed on the CROSSING street. ⚠ Junctions it drives THROUGH on the way are not stops.
            float least = StopAtSignalBehavior.CreepMetres + StopAtSignalBehavior.ArrivalMetres;
            for (int n = 0; n < blob.Nodes.Length; n++)
            {
                var node = blob.Nodes[n].Position - centre;
                float along = Vector2.Dot(node, tangent);
                float across = System.MathF.Abs(node.X * tangent.Y - node.Y * tangent.X);
                if (across > JunctionClearM || along < least || System.MathF.Abs(along - ahead) > JunctionClearM) continue;
                ahead = System.MathF.Max(least, along - JunctionClearM);
            }
            var (seg2, there, _) = global::CarKinem.Road.RoadGraphNavigator.FindClosestRoadPoint(centre + tangent * ahead, blob);
            if (seg2 < 0) return default;
            var t2 = RoadTangent(blob, seg2, there, tangent);
            ref readonly var road = ref blob.Segments[seg2];
            // ⭐ is the line the road's CENTRE or a driving lane? 📐 living-town's file says "lanes" (LinesAreCentres false) for lines that run down the middle of a
            //   two-lane road. A line with TWO or more lanes is a centre line; one lane — the line is the lane. ⛔ The car's own offset from the line is no guide:
            //   📐 a weaving car caught ON the line read it as a lane and was stopped in its lane
            bool centreLine = blob.LinesAreCentres || road.LaneCount >= 2;
            float half = centreLine ? road.LaneWidth * System.Math.Max(1, road.LaneCount) * 0.5f : road.LaneWidth * 0.5f;
            float side = System.MathF.Max(0f, half - CarHalfWidthM - 0.1f);
            onRoad = true;
            course = t2;
            return there + new Vector2(t2.Y, -t2.X) * side;
        }

        /// <summary>The road's direction at <paramref name="onRoad"/> on segment <paramref name="seg"/>, the way <paramref name="heading"/> goes: the segment's own
        /// curve tangent at its nearest of <see cref="TangentSamples"/> points. 📐 Measured on living-town: two projections 6 m apart (the navigator's projection is
        /// SAMPLE-based, ~coarse) came back as the SAME point — the tangent fell back to the weaving car's heading and the stop went off the road.</summary>
        private static Vector2 RoadTangent(in global::CarKinem.Road.RoadNetworkBlob blob, int seg, Vector2 onRoad, Vector2 heading)
        {
            ref readonly var r = ref blob.Segments[seg];
            float bestT = 0f, best = float.MaxValue;
            for (int i = 0; i <= TangentSamples; i++)
            {
                float t = i / (float)TangentSamples;
                float d = Vector2.DistanceSquared(global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite(t, r.P0, r.T0, r.P1, r.T1), onRoad);
                if (d < best) { best = d; bestT = t; }
            }
            var tan = global::CarKinem.Road.RoadGraphNavigator.EvaluateHermiteTangent(bestT, r.P0, r.T0, r.P1, r.T1);
            if (tan.LengthSquared() < 1e-6f) return heading;
            tan = Vector2.Normalize(tan);
            return Vector2.Dot(tan, heading) < 0f ? -tan : tan;
        }

        private const int TangentSamples = 64;

        /// <summary>His officer goes to the window — an ORDER (an event): <c>TrafficStopTalk</c> with the stopped car, this car and what he saw.</summary>
        private static void SendOfficer(EntityRepository world, Entity patrol, Entity officer, Entity car, TrafficOffence offence, Vector2 way)
        {
            world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = officer, IntentId = BehaviorNames.TrafficStopTalk, Origin = BehaviorOrigin.Superior,
                JsonParams = string.Create(CultureInfo.InvariantCulture,
                    $"{{\"car\":{CommandPictureOps.NetIdOf(world, car)},\"patrol\":{CommandPictureOps.NetIdOf(world, patrol)},\"offence\":{(int)offence},\"wayX\":{way.X:R},\"wayY\":{way.Y:R}}}"),
            });
        }

        /// <summary>The man who walks up: a rider who is not the driver, else the driver (alone in his car, he parks and goes himself).</summary>
        public static Entity OfficerOf(EntityRepository world, Entity patrol)
        {
            Entity driver = Entity.Null;
            for (int seat = 0; VehicleRiders.Next(world, patrol, ref seat, out var man);)
            {
                if (CustodyRules.InCustody(world, man)) continue;
                if (IncidentScene.IsDriver(world, patrol, man)) { driver = man; continue; }
                return man;
            }
            return driver;
        }

        private static Step End(ref TrafficStopState s, Entity self, EntityRepository world, double now)
        {
            EmergencyRunBehavior.SetBeacon(world, self, false);
            if (s.Phase != (byte)Phase.Watching && s.Phase != (byte)Phase.Follow || s.Signalled != 0) LocomotionMoveTo.Stop(world, self);
            s.Done = s.Car; s.DoneUntil = (SimInstant)(now + DoneSeconds);
            s.Phase = (byte)Phase.Watching; s.Car = Entity.Null; s.Officer = Entity.Null; s.Signalled = 0; s.Ordered = 0;
            return Step.Ended;
        }

        private static bool BeaconOn(EntityRepository world, Entity car)
            => world.IsComponentTypeRegistered<VehicleLights>() && world.HasComponent<VehicleLights>(car)
               && (world.GetComponentRO<VehicleLights>(car).Emergency & VehicleLights.BeaconBit) != 0;

        public static float SpeedOf(EntityRepository world, Entity car)
            => world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>() && world.HasComponent<global::CarKinem.Core.VehicleState>(car)
                ? world.GetComponentRO<global::CarKinem.Core.VehicleState>(car).Speed : 0f;

        private static ForceId SideOf(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) ? world.GetComponentRO<EntityInfo>(e).ForceId : ForceId.Neutral;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13385</c> (S6 E17; 📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §16) — <c>TrafficStopTalk</c>: THE OFFICER'S HALF.
    /// Out of his car → to the stopped car's REAR corner on the road side → along it to the driver's window (⭐ an officer walks up from BEHIND, never in front of a
    /// car whose driver could drive at him) → talks.
    /// <list type="bullet">
    ///   <item>⭐ speeding: a ticket (a warning said), back to his car, aboard; the car is let go (its stop waves it on).</item>
    ///   <item>⭐ swerving — a drunk driver: "out, hands up" (the checkpoint's <c>ComplyAtCheckpoint</c>, ⛔ not a second one), and once he is out the ARREST
    ///     (ui's <c>Arrest</c>, ⛔ not a second one): cuffed, searched, seated in the back of the patrol car.</item>
    /// </list>
    /// <para>⭐ He writes only himself; the driver is told by event.</para>
    /// </summary>
    public static class TrafficStopTalkBehavior
    {
        /// <summary>The rear corner (m behind the car's centre, m to its road side) · the window (m ahead, m aside) · walk speed (m/s) · arrival (m).</summary>
        public const float RearBackM = 3.4f, SideM = 1.5f, WindowAheadM = 0.3f, WalkSpeed = 1.4f, ArriveM = 0.6f, BoardM = 1f;
        /// <summary>How long he talks (s): a ticket written · a driver who smells of drink. · how long he waits for a driver told out (s).</summary>
        public const float TicketSeconds = 25f, DrinkSeconds = 12f, OutSeconds = 30f;

        public enum Phase : byte { Out = 0, Rear = 1, Window = 2, Talk = 3, DriverOut = 4, Back = 5 }

        [StructLayout(LayoutKind.Sequential)]
        public struct TalkParams
        {
            public Entity Car, Patrol;
            public byte Offence;
            /// <summary>The direction of the car's road (its way): "behind" and "beside" are along it. Zero ⇒ the car's own heading.</summary>
            public Vector2 Way;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TalkState
        {
            public byte Phase, Walking, Said;
            public Vector3 WalkTo;
            public SimInstant Since;
            public Entity Driver;
            public DisembarkNodeParams Out;
            public EmbarkNodeParams Board;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TalkBlackboard
        {
            public TalkParams Params;
            public TalkState State;
        }

        [BehaviorResolver(BehaviorNames.TrafficStopTalk)]
        public static void Resolve(in TrafficStopTalkParamsJsonDto authored, ref TalkBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new TalkParams
            {
                Car = authored.Car.Ref.Resolve(world),
                Patrol = authored.Patrol.Ref.Resolve(world),
                Offence = (byte)authored.Offence,
                Way = new Vector2(authored.WayX, authored.WayY),
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.TrafficStopTalk, Classes = new[] { "SecurityForce", "Infantry" }, Params = typeof(TrafficStopTalkParamsJsonDto),
            Categories = BehaviorCategory.Civilian | BehaviorCategory.AllMilitary,
            Description = "A traffic stop, the officer's half: walks up to the stopped car from behind, talks to the driver; a ticket, or a drunk driver arrested.")]
        [BTreeDefinition(BehaviorNames.TrafficStopTalk, Curated = true, Group = "Library/Orders", ParamsType = typeof(TalkBlackboard))]
        public static BTreeBuilder<TalkBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<TalkBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref TalkParams p, ref TalkState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            bool patrolOk = !p.Patrol.IsNull && world.IsAlive(p.Patrol) && world.HasComponent<PassengerBuffer>(p.Patrol);
            if (!patrolOk) return NodeStatus.Failure;
            double now = world.SimulationTime;
            var at = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            var phase = (Phase)s.Phase;

            if (phase == Phase.Out)
            {
                if (IsEmbarked(world, self))
                {
                    if (EmbarkNodes.Disembark(ref s.Out, self, world) != NodeStatus.Success) return NodeStatus.Running;
                    s.Out = default;
                }
                s.Phase = (byte)Phase.Rear;
                return NodeStatus.Running;
            }
            if (phase == Phase.Back)
            {
                if (!s.Driver.IsNull && Fdp.Toolkit.Civilians.Partners.Of(world, self) == s.Driver) Fdp.Toolkit.Civilians.Partners.Clear(world, self);   // the talk is over
                // ⭐ aboard his own car: done (📐 measured: aboard, his car driving off, he kept "walking" to its moving door for ever)
                if (IsEmbarked(world, self) && world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity == p.Patrol) { Halt(ref s, self, world); return NodeStatus.Success; }
                // ⭐ to his car's door first, then in (ui's Arrest does the same; 📐 embarking from 8 m away failed and left him standing)
                var door = BoardingDoors.PointFor(world, self, p.Patrol);
                if (Walk(ref s, self, world, at, door, BoardM)) return NodeStatus.Running;
                Halt(ref s, self, world);
                s.Board.Vehicle = p.Patrol;
                return EmbarkNodes.Embark(ref s.Board, self, world);
            }

            var car = p.Car;
            if (car.IsNull || !world.IsAlive(car) || !world.HasComponent<SimTransform>(car)) { s.Phase = (byte)Phase.Back; return NodeStatus.Running; }
            Points(world, car, p.Way, out var rear, out var window);

            switch (phase)
            {
                case Phase.Rear:
                    if (Walk(ref s, self, world, at, rear)) return NodeStatus.Running;
                    s.Phase = (byte)Phase.Window;
                    return NodeStatus.Running;

                case Phase.Window:
                    if (Walk(ref s, self, world, at, window)) return NodeStatus.Running;
                    Halt(ref s, self, world);
                    s.Driver = DriverOf(world, car);
                    if (s.Driver.IsNull) { s.Phase = (byte)Phase.Back; return NodeStatus.Running; }
                    Callouts.Tell(world, self, UtteranceKind.Talk, s.Driver);
                    Fdp.Toolkit.Civilians.Partners.Set(world, self, s.Driver);   // ⭐ CE-13416 — in a talk: he keeps his place at the window. 📐 Without it he counted as idle and shifted his feet into the car
                    s.Phase = (byte)Phase.Talk; s.Since = (SimInstant)now;
                    return NodeStatus.Running;

                case Phase.Talk:
                {
                    bool drunk = p.Offence == (byte)TrafficOffence.Swerving;
                    if (now - (double)s.Since < (drunk ? DrinkSeconds : TicketSeconds)) return NodeStatus.Running;
                    if (!drunk)
                    {
                        Callouts.Tell(world, self, UtteranceKind.Warning, s.Driver);   // ⭐ the ticket, and a warning
                        s.Phase = (byte)Phase.Back;
                        return NodeStatus.Running;
                    }
                    Callouts.Tell(world, self, UtteranceKind.CmdComeOut, s.Driver);
                    world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
                    {
                        Entity = s.Driver, IntentId = BehaviorNames.ComplyAtCheckpoint, JsonParams = "{}", Origin = BehaviorOrigin.Reaction,
                    });
                    s.Phase = (byte)Phase.DriverOut; s.Since = (SimInstant)now;
                    return NodeStatus.Running;
                }

                case Phase.DriverOut:
                    if (!world.IsAlive(s.Driver)) { s.Phase = (byte)Phase.Back; return NodeStatus.Running; }
                    // ⭐⭐ CE-13416 — he makes room: back from the door, behind it, before the man steps out where he stood; and takes hold of him once he is OUT, on his feet beside the car
                    if (IsEmbarked(world, s.Driver) || BoardingDoors.On(world, s.Driver, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle))
                        Walk(ref s, self, world, at, StepBack(world, car, p.Way));
                    if (IsEmbarked(world, s.Driver))
                    {
                        if (now - (double)s.Since >= OutSeconds) { s.Phase = (byte)Phase.Back; }   // he would not get out: no arrest by force here
                        return NodeStatus.Running;
                    }
                    if (BoardingDoors.On(world, s.Driver, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle)) return NodeStatus.Running;   // still in the doorway
                    // ⭐ he is out: the arrest, ui's — with this patrol car, this man
                    world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
                    {
                        Entity = self, IntentId = BehaviorNames.Arrest, Origin = BehaviorOrigin.Superior,
                        JsonParams = string.Create(CultureInfo.InvariantCulture,
                            $"{{\"vehicle\":{CommandPictureOps.NetIdOf(world, p.Patrol)},\"suspect\":{CommandPictureOps.NetIdOf(world, s.Driver)}}}"),
                    });
                    return NodeStatus.Running;
            }
            return NodeStatus.Running;
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.TrafficStopTalkBehavior.Tick")]
        public static void Deactivate_Tick(ref TalkParams p, ref TalkState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            if (!s.Driver.IsNull && Fdp.Toolkit.Civilians.Partners.Of(world, self) == s.Driver) Fdp.Toolkit.Civilians.Partners.Clear(world, self);
            s = default;
        }

        /// <summary>⭐ The two points he walks: the car's REAR corner on its road side (the left, away from the kerb), then its driver's window — along the car's ROAD
        /// (<paramref name="way"/>; 📐 by the stopped car's own heading, skewed as it pulled in, he ended up in FRONT of it). Zero ⇒ its heading.</summary>
        public static void Points(EntityRepository world, Entity car, Vector2 way, out Vector3 rear, out Vector3 window)
        {
            var t = world.GetComponentRO<SimTransform>(car);
            var c = (Vector3)t.Position;
            var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
            var fwd = way.LengthSquared() > 0.5f ? Vector2.Normalize(way) : new Vector2(f3.X, f3.Y);
            fwd = fwd.LengthSquared() < 1e-4f ? Vector2.UnitX : Vector2.Normalize(fwd);
            var left = new Vector2(-fwd.Y, fwd.X);
            rear = new Vector3(c.X - fwd.X * RearBackM + left.X * SideM, c.Y - fwd.Y * RearBackM + left.Y * SideM, c.Z);
            window = new Vector3(c.X + fwd.X * WindowAheadM + left.X * SideM, c.Y + fwd.Y * WindowAheadM + left.Y * SideM, c.Z);
        }

        /// <summary>⭐ <c>CE-13416</c> — where he waits for a driver told to come out: behind the front door and a step further from the car, never in the doorway, never ahead of it.</summary>
        public static Vector3 StepBack(EntityRepository world, Entity car, Vector2 way)
        {
            Points(world, car, way, out var rear, out var window);
            var along = window - rear;
            along = along.LengthSquared() > 1e-4f ? Vector3.Normalize(along) : Vector3.UnitX;
            return window - along * StepBackM + new Vector3(-along.Y, along.X, 0f) * StepAsideM;
        }

        /// <summary>How far back along the car, and how far further out from it (m).</summary>
        public const float StepBackM = 1.6f, StepAsideM = 0.7f;

        /// <summary>The man at the wheel: the driver's seat if the car has one, else the first person aboard (the civilian car's driver is abstract).</summary>
        public static Entity DriverOf(EntityRepository world, Entity car)
        {
            Entity first = Entity.Null;
            for (int seat = 0; VehicleRiders.Next(world, car, ref seat, out var man);)
            {
                if (IncidentScene.IsDriver(world, car, man)) return man;
                if (first.IsNull) first = man;
            }
            return first;
        }

        private static bool Walk(ref TalkState s, Entity self, EntityRepository world, Vector3 at, Vector3 to, float arrive = ArriveM)
        {
            if (new Vector2(at.X - to.X, at.Y - to.Y).Length() <= arrive) return false;
            if (s.Walking != 0 && Vector3.Distance(s.WalkTo, to) <= 0.5f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return true;
            if (LocomotionMoveTo.Issue(world, self, to, WalkSpeed, ArriveM * 0.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Order)) { s.Walking = 1; s.WalkTo = to; }
            return true;
        }

        private static void Halt(ref TalkState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }

        private static bool IsEmbarked(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(e);
    }
}
