using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ The leg a cruising vehicle drives and the ask that chose it (<c>CE-13316</c>; shared by <c>CE-13444</c>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CruiseLegState
    {
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        /// <summary>Where this leg ends (valid while <see cref="HasLeg"/> is 1).</summary>
        public Vector3 Leg;
        public byte HasLeg;
        /// <summary>Where the last leg ended, so the next one is somewhere else.</summary>
        public Vector3 Last;
        public byte HasLast;
        /// <summary>Not before this sim time is the next leg asked (a leg that could not be driven).</summary>
        public double AskAt;
        /// <summary>⭐ <c>CE-13487</c> — on its own on this leg, it stands since this sim time (0: it drives).</summary>
        public double StandsSince;
        /// <summary>⭐ <c>CE-13487</c> — 1: the way ahead is blocked, it backs off; 2: backed off, its next leg goes back the way it came.</summary>
        public byte Blocked;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> stage 2 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.5, T-3) — THE one cruising of a district, road point to road point, in traffic: a police car on the beat and a free taxi.
    /// ⭐ Each leg's target comes from ONE EQS ask (<see cref="FindPatrolRoadPoint"/>) round the centre. ⭐ Parallel (R-4212): only his own channel and his own ask.
    /// </summary>
    public static class CruiseLegs
    {
        /// <summary>How near the leg's end counts as arrived (m).</summary>
        public const float ArrivedM = 12f;
        /// <summary>⭐ Two legs this close are the same corner: another is preferred over driving 5 m.</summary>
        public const float SameSpotM = 40f;
        /// <summary>After a leg he could not drive he waits this long before the next (s).</summary>
        public const double RetrySeconds = 2;

        /// <summary>One tick: drive this leg; at its end ask for the next road point within <paramref name="radius"/> of <paramref name="centre"/>. Failure only when the vehicle cannot be given a move.</summary>
        public static NodeStatus Next(ref CruiseLegState s, Entity self, EntityRepository world, Vector3 at, Vector3 centre, float radius, float speed)
        {
            // ⭐ A leg is over when its MOVE is over, not only when he is near its end. 📐 Measured (tx-cruise): SUMO ends a leg whose goal is in a junction 14 m short of it, and a leg may fail as blocked:
            //   the car then stood there for good, waiting to be within ArrivedM.
            if (s.HasLeg != 0 && Flat(at, s.Leg) > ArrivedM)
            {
                var move = LocomotionMoveTo.Status(world, self);
                if (move == NodeStatus.Running && !StandsForGood(ref s, self, world)) return NodeStatus.Running;                // still driving this leg
                if (move == NodeStatus.Failure) s.AskAt = world.SimulationTime + RetrySeconds;
            }
            s.StandsSince = 0;
            if (s.HasLeg != 0) { s.Last = s.Leg; s.HasLast = 1; s.HasLeg = 0; }           // arrived: that was the last one

            if (world.SimulationTime < s.AskAt) return NodeStatus.Running;

            if (s.Blocked != 0 && world.HasComponent<SimTransform>(self))
            {
                var ahead = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(self).Rotation);
                if (s.Blocked == 1)   // ⭐ first a little room: 📐 nose to nose it could not turn, and stood there until its colleague left
                {
                    s.Blocked = 2;
                    s.Leg = at - ahead * (ArrivedM + BackUpM); s.HasLeg = 1;
                    return LocomotionMoveTo.Issue(world, self, s.Leg, BackUpSpeed, 2f, reverseAllowed: true, roadUse: RoadUse.Never, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
                }
                centre = at - ahead * (BackM + SameSpotM); radius = BackM; s.HasLast = 0;
            }

            // ⭐ ONE ask, never per frame. ⚠ "no road graph yet" is NOT an answer — ask again (SecureScene's lesson, §22.1e).
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref s.Sensor, ref s.LastAnswerTick, FindPatrolRoadPoint.BlueprintId,
                                                   0, radius, self, centre, out var answers) || answers.Count == 0)
                return NodeStatus.Running;

            var best = answers.GetSpanRO();
            var fallback = Vector3.Zero;
            bool hasFallback = false;
            for (int i = 0; i < answers.Count && i < 16; i++)
            {
                var point = new Vector3(best[i].PositionX, best[i].PositionY, best[i].PositionZ);
                if (Flat(point, centre) > radius) continue;                                  // ⛔ never out of his district
                if (!hasFallback) { fallback = point; hasFallback = true; }                  // the best one in his district, whatever else
                if (s.HasLast != 0 && Flat(point, s.Last) <= SameSpotM) continue;            // ⭐ prefer not the corner he has just left
                s.Leg = point; s.HasLeg = 1;
                break;
            }
            // ⭐⭐ "not where I have just been" is a PREFERENCE, not a rule. 📐 Measured (patrol-probe): on a short street every candidate is within
            //    SameSpotM of the last leg, nothing was chosen, and the car PARKED FOR GOOD after one leg. A patrol does not stop because the only
            //    road near is the one he was on — he drives it again, and his memory of the last leg is cleared so the next ask is free.
            if (s.HasLeg == 0 && hasFallback) { s.Leg = fallback; s.HasLeg = 1; s.HasLast = 0; }
            bool back = s.Blocked != 0; s.Blocked = 0;                                       // nothing behind him either: asked again as ever
            if (s.HasLeg == 0) return NodeStatus.Running;
            if (back) { s.Last = at; s.HasLast = 1; }
            return LocomotionMoveTo.Issue(world, self, s.Leg, speed > 0f ? speed : 0f, ArrivedM, roadUse: Road(world), source: MoveSource.Order)
                ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>A car on its own that stands this long on its leg is held for good (s): a colleague's car across the closed street, a wreck. In the traffic SUMO minds the queue.</summary>
        public const double StandsSeconds = 12;
        /// <summary>It backs off this far (m), this fast (m/s), before it turns.</summary>
        public const float BackUpM = 10f, BackUpSpeed = 3f;
        /// <summary>How far back the way it came its next leg may end, from 40 m to twice this and 40 (m).</summary>
        public const float BackM = 100f;

        /// <summary>⭐ <c>CE-13487</c> — 📐 ir-patrol: on its beat it came to the scene its colleague had closed, and stood nose to nose with that car for good. Now it turns back.</summary>
        private static bool StandsForGood(ref CruiseLegState s, Entity self, EntityRepository world)
        {
            bool onItsOwn = world.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(self)
                            && world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(self).Mode != Fdp.Toolkit.Navigation.NavigationMode.Traffic;
            if (!onItsOwn || !IncidentScene.Standing(world, self)) { s.StandsSince = 0; return false; }
            if (s.StandsSince <= 0) { s.StandsSince = world.SimulationTime; return false; }
            if (world.SimulationTime - s.StandsSince < StandsSeconds) return false;
            s.Blocked = 1;   // also when backing off was held too: once more
            return true;
        }

        /// <summary>⭐ In traffic where SUMO runs; else by the road, on its own. 📐 Asked <c>InTraffic</c> with no traffic (CE-9010) a car is handed to nobody: it stood still and was handed back every frame.</summary>
        public static RoadUse Road(EntityRepository world) => PlatformConvoyBehavior.TrafficRuns(world) ? RoadUse.InTraffic : RoadUse.StronglyPrefer;

        public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();
    }
}
