using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Fdp.Toolkit.Squad.Command;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13316</c> (IR-26 / SD-13) — a patrol car's district and its working state (§24).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CityPatrolParams
    {
        /// <summary>His district: this far round his station (m); 0 ⇒ <see cref="CityPatrolBehavior.DefaultPatrolRadiusM"/>.</summary>
        public float PatrolRadiusMetres;
        /// <summary>How fast he cruises (m/s); 0 ⇒ the type's own.</summary>
        public float Speed;
        /// <summary>Where his district is centred — his station, fixed when the behaviour starts.</summary>
        public Vector3 Station;
        public byte Started;
    }

    /// <summary>⭐ <c>CE-13316</c> — the leg he is driving and the ask that chose it. ⚠ ONE struct with the params (as <c>DroneReconParams</c> does): a
    /// shared-AI action is handed exactly one blackboard slice, and ⛔ static scratch would be shared by every car in the parallel phase (R-4212).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CityPatrolState
    {
        public CityPatrolParams Params;
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        /// <summary>Where this leg ends (valid while <see cref="HasLeg"/> is 1).</summary>
        public Vector3 Leg;
        public byte HasLeg;
        /// <summary>Where the last leg ended, so the next one is somewhere else.</summary>
        public Vector3 Last;
        public byte HasLast;

        /// <summary>⭐⭐ <c>CE-13373</c> — the scene he has already phoned in, so a man on his beat is ONE call, not one per tick.</summary>
        public Vector3 Reported;
        /// <summary>⭐ <c>CE-13373</c> — whether <see cref="Reported"/> holds anything yet.</summary>
        public byte HasReported;

        /// <summary>⭐⭐ <c>CE-13385</c> (S6 E17) — the traffic stop he is making (or the car he is watching), part of his patrol: <see cref="TrafficStops"/>.</summary>
        public TrafficStopState Stop;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — THE POLICE CAR THAT IS ALREADY OUT: it drives
    /// its district, road point to road point, in traffic, until the dispatch sends it somewhere.
    /// <para>⭐ Each leg's target comes from ONE EQS ask (<see cref="FindPatrolRoadPoint"/> over the existing <c>RoadPointsGenerator</c>) centred on his station,
    /// scored away from where he is — ⛔ never the kerb he is standing on, and ⛔ never a second road generator.</para>
    /// <para>⭐⭐ ANSWERING A CALL IS NOT A SECOND BEHAVIOUR (§24.2): the dispatch gives the same car a new order, and because that drive is
    /// <see cref="RoadUse.InTrafficPriority"/> the beacon and siren come on by themselves (<c>LightRuleSystem</c>, CE-13297).</para>
    /// <para>⭐ Parallel (R-4212): he writes only his own locomotion channel and his own ask; the road graph is read-only in the phase.</para>
    /// </summary>
    public static class CityPatrolBehavior
    {
        /// <summary>His district (m, SD-13: the whole of `living-town`) · how near the leg's end counts as arrived (m).</summary>
        public const float DefaultPatrolRadiusM = 400f, ArrivedM = 12f;
        /// <summary>⭐ Two legs this close are the same corner: the ask is taken again rather than driving 5 m.</summary>
        public const float SameSpotM = 40f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public CityPatrolState Patrol;
        }

        [BehaviorResolver(BehaviorNames.CityPatrol)]
        public static void Resolve(in CityPatrolParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Patrol = new CityPatrolState
            {
                Params = new CityPatrolParams
                {
                    PatrolRadiusMetres = authored.PatrolRadiusMetres > 0f ? authored.PatrolRadiusMetres : DefaultPatrolRadiusM,
                    Speed = authored.Speed,
                },
            };
        }

        [Behavior(BehaviorNames.CityPatrol, Classes = new[] { "LandPlatform" }, Params = typeof(CityPatrolParamsJsonDto),
                  Categories = BehaviorCategory.Civilian, Description = "Patrols a district by road (a police car on the beat).")]
        [BTreeDefinition(BehaviorNames.CityPatrol, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Patrol, Patrol);

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13373</c> (S6, [Everyday Calls §CE-13373](../../../docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md)) —
        /// **A PATROLLING POLICEMAN NOTICES WHAT HE DRIVES PAST, BY THE SAME PIECE AS EVERYONE ELSE.**
        /// <para>⭐ Three pieces already existed and this method only gives the patrol brain an EDGE to each — ⛔ it copies none of them:
        /// the noticing is <c>CivilianBehavior.SeesSomethingWorthCalling</c> (CE-13372), the report is <c>EmergencyDispatch.Call</c> through the ONE
        /// report path, and the JOINING is the HQ's own merge inside <c>IncidentPictureOps</c> (<c>MergeMetres</c>, 300 m) — so his call lands on the
        /// civilians' incident instead of opening a second one, with no merge written here.</para>
        /// <para>⭐ Returns whether a call actually LEFT — see the no-HQ note in the body.</para>
        /// <para>⚠ He reports a scene ONCE (<see cref="CityPatrolState.Reported"/>): a man lying on his beat must not be a call every tick. A scene
        /// further than <see cref="NewSceneM"/> from the last one he phoned in is a NEW scene and is reported.</para>
        /// <para>⭐ Parallel (R-4212): he reads a radius scan and writes only HIS OWN patrol state; the report goes through the same path the
        /// civilian's does.</para>
        /// </summary>
        public static bool NoticeOnHisBeat(ref CityPatrolState ws, Entity self, EntityRepository world, Vector3 at)
        {
            if (ws.HasReported != 0 && Flat(at, ws.Reported) <= NewSceneM) return false;   // ⛔ one call per scene, not one per tick
            // ⭐ CE-13378 — two men fighting on the pavement: he says a fight, and where; the HQ sends the nearest car, which is his own
            var fighter = BreakUpFightBehavior.Fighter(world, self, at, FightSeenM);
            if (!fighter.IsNull)
            {
                var fight = world.GetComponentRO<SimTransform>(fighter).Position.AsVector3;
                if (!EmergencyDispatch.Call(world, self, RequestKind.Disturbance, fight)) return false;
                ws.Reported = fight;
                ws.HasReported = 1;
                return true;
            }
            if (!CivilianBehavior.SeesSomethingWorthCalling(world, self)) return false;    // ⭐ THE SAME noticing, not a second one

            // ⛔⛔ The scene is marked reported ONLY once the call actually went to an HQ. 📐 `EmergencyDispatch.Call` returns FALSE when this man has
            //   no HQ yet (`HqFor` is null) — marking it first would leave a policeman who drove past before his HQ existed silently never reporting
            //   it at all. ⇒ he keeps noticing until a call lands.
            byte hurt = EmergencyDispatch.WoundedHeNoticed(world, self, at, CivilianBehavior.WitnessSeenWithinM);
            // ⭐ CE-16046 — first WHAT it is (a man down: a small incident, its ambulance), then that he himself stays with him (the nearest free police car is his)
            if (hurt > 0 && !EmergencyDispatch.Call(world, self, RequestKind.ManDown, at, hurt)) return false;
            if (!EmergencyDispatch.Call(world, self, RequestKind.Police, at)) return false;   // ⭐ THE SAME piece the civilian calls
            ws.Reported = at;
            ws.HasReported = 1;
            return true;
        }

        /// <summary>⭐ <c>CE-13373</c> — how far from the scene he last phoned in counts as a NEW scene (m).</summary>
        public const float NewSceneM = 60f;

        /// <summary>⭐ <c>CE-13378</c> — how far off a policeman driving by makes out a fight (m).</summary>
        public const float FightSeenM = 40f;

        /// <summary>One tick: drive this leg; at its end ask for the next road point in the district.</summary>
        [SharedAiAction]
        public static NodeStatus Patrol(ref CityPatrolState ws, Entity self, EntityRepository world)
        {
            ref var p = ref ws.Params;
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var at = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0) { p.Started = 1; p.Station = at; }      // his district is centred where he came on duty

            NoticeOnHisBeat(ref ws, self, world, at);                   // ⭐⭐ CE-13373 — he has eyes while he drives

            // ⭐⭐ CE-13385 (S6 E17) — a car breaking a rule in front of him: he stops it. While the stop runs it owns his car; when it ends his leg is
            //   asked again (the stop drove him off it)
            var stop = TrafficStops.Run(ref ws.Stop, self, world, at);
            if (stop == TrafficStops.Step.Busy) return NodeStatus.Running;
            if (stop == TrafficStops.Step.Ended) ws.HasLeg = 0;

            float radius = p.PatrolRadiusMetres > 0f ? p.PatrolRadiusMetres : DefaultPatrolRadiusM;
            if (ws.HasLeg != 0 && Flat(at, ws.Leg) > ArrivedM) return NodeStatus.Running;   // still driving this leg

            if (ws.HasLeg != 0) { ws.Last = ws.Leg; ws.HasLast = 1; ws.HasLeg = 0; }        // arrived: that was the last one

            // ⭐ ONE ask, never per frame. ⚠ "no road graph yet" is NOT an answer — ask again (SecureScene's lesson, §22.1e).
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref ws.Sensor, ref ws.LastAnswerTick, FindPatrolRoadPoint.BlueprintId,
                                                   0, radius, self, p.Station, out var answers) || answers.Count == 0)
                return NodeStatus.Running;

            var best = answers.GetSpanRO();
            var fallback = Vector3.Zero;
            bool hasFallback = false;
            for (int i = 0; i < answers.Count && i < 16; i++)
            {
                var point = new Vector3(best[i].PositionX, best[i].PositionY, best[i].PositionZ);
                if (Flat(point, p.Station) > radius) continue;                               // ⛔ never out of his district
                if (!hasFallback) { fallback = point; hasFallback = true; }                  // the best one in his district, whatever else
                if (ws.HasLast != 0 && Flat(point, ws.Last) <= SameSpotM) continue;          // ⭐ prefer not the corner he has just left
                ws.Leg = point; ws.HasLeg = 1;
                break;
            }
            // ⭐⭐ "not where I have just been" is a PREFERENCE, not a rule. 📐 Measured (patrol-probe): on a short street every candidate is within
            //    SameSpotM of the last leg, nothing was chosen, and the car PARKED FOR GOOD after one leg. A patrol does not stop because the only
            //    road near is the one he was on — he drives it again, and his memory of the last leg is cleared so the next ask is free.
            if (ws.HasLeg == 0 && hasFallback) { ws.Leg = fallback; ws.HasLeg = 1; ws.HasLast = 0; }
            if (ws.HasLeg == 0) return NodeStatus.Running;

            float speed = p.Speed > 0f ? p.Speed : 0f;
            return LocomotionMoveTo.Issue(world, self, ws.Leg, speed, ArrivedM, roadUse: RoadUse.InTraffic, source: MoveSource.Order)
                ? NodeStatus.Running : NodeStatus.Failure;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();
    }
}
