using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Motion;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13317</c> — a watching aircraft's orbit and its working state (§23.3).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WatchOrbitParams
    {
        /// <summary>The scene it watches (ground level); its orbit is centred here, offset by <see cref="StandoffM"/>.</summary>
        public Vector3 Scene;
        /// <summary>The orbit's radius (m); 0 ⇒ <see cref="WatchOrbitBehavior.DefaultRadiusM"/>.</summary>
        public float RadiusM;
        /// <summary>Its height over the scene (m); 0 ⇒ <see cref="WatchOrbitBehavior.DefaultHeightAgl"/>.</summary>
        public float HeightAgl;
        /// <summary>⭐ PD-1 — how far this machine's orbit CENTRE is pushed off the scene (m), so a second watcher does not share the first's circle.</summary>
        public float StandoffM;
        public SimInstant NextSteer;
        public byte Started;

        /// <summary>⭐ §23.3 — fly to the scene · orbit it · go home the way it came.</summary>
        public const byte StageToScene = 0, StageOrbit = 1, StageHome = 2;
        public byte Stage;
        /// <summary>Where it began — its pad, or the map edge it entered by (IR-27). It goes home to exactly this.</summary>
        public Vector3 Home;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13317</c> (Living City S5 row 1, PD-1 / IR-21 / IR-27; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.3) — the police or news
    /// helicopter that CIRCLES an incident and watches it: out to the scene, then round it at <see cref="WatchOrbitParams.RadiusM"/> and
    /// <see cref="WatchOrbitParams.HeightAgl"/>, and home again when it is released.
    /// <para>⭐⭐ <b>NO NEW ORBIT CODE</b> (ruling 9): it re-issues ONE <see cref="LocomotionMoveTo"/> per steer at a point from
    /// <see cref="AirAttackNodes.SearchCircle"/> — <i>the ONE search circle</i>, the same one <c>DroneReconBehavior</c>, <c>DroneFpvHuntBehavior</c> and
    /// <c>DroneBomberRaidBehavior</c> fly. ⛔ It does NOT use <c>AirFollower.OrbitCenter</c>: that is a <c>FixedWingModel</c> construct (its post-route hold
    /// circle) and a helicopter runs <c>RotorcraftModel</c>, which never reads or writes it — §23.2 and DECISIONS_Drone §8 carry the measurement.</para>
    /// <para>⭐ <b>Two watchers do not share a circle</b> (PD-1): <see cref="WatchOrbitParams.StandoffM"/> pushes the orbit CENTRE off the scene, so the news
    /// machine keeps clear of the police machine's circle and flies higher. ⛔ It never issues a ground point, so it never lands — the pad landing is row 2's.</para>
    /// <para>⭐ Parallel (R-4212): it writes only its own locomotion channel and reads only its own params and transform.</para>
    /// </summary>
    public static class WatchOrbitBehavior
    {
        /// <summary>The orbit's default radius (m) · its default height over the scene (m) · how often it re-aims at the circle (s) · it is "at the scene" within this (m).</summary>
        public const float DefaultRadiusM = 400f, DefaultHeightAgl = 150f, ArriveSceneM = 60f;
        public const double SteerPeriod = 0.5;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public WatchOrbitParams Watch;
        }

        [BehaviorResolver(BehaviorNames.WatchOrbit)]
        public static void Resolve(in WatchOrbitOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            var at = (Vector3)order.Scene;
            block.Watch = new WatchOrbitParams
            {
                Scene = new Vector3(at.X, at.Y, Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? at.Z),
                RadiusM = order.RadiusM > 0f ? order.RadiusM : DefaultRadiusM,
                HeightAgl = order.HeightAgl > 0f ? order.HeightAgl : DefaultHeightAgl,
                StandoffM = order.StandoffM,
            };
            if (order.GoHome != 0)   // ⭐ CE-13432 S3 — released: home to where its incident says (the run's own "where it began" is where it is now)
            {
                block.Watch.Home = (Vector3)order.Home;
                block.Watch.Started = 1;
                block.Watch.Stage = WatchOrbitParams.StageHome;
            }
        }

        [Behavior(BehaviorNames.WatchOrbit, Classes = new[] { "Helicopter", "Uav" }, Params = typeof(WatchOrbitOrder), Categories = BehaviorCategory.MilitaryApc,
                  Description = "Circles an incident and watches it (a police or news helicopter).")]
        [BTreeDefinition(BehaviorNames.WatchOrbit, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Watch, Watch);

        /// <summary>⭐ §23.3 — the orbit's CENTRE: the scene, pushed <see cref="WatchOrbitParams.StandoffM"/> away along a direction fixed by the machine itself,
        /// so two watchers of one scene never share a circle and the offset does not wander between ticks.</summary>
        public static Vector3 CentreOf(in WatchOrbitParams p, Entity self)
        {
            if (p.StandoffM <= 0f) return p.Scene;
            float a = (self.Index * 2.399963f) % (MathF.PI * 2f);   // the golden angle: a stable, well-spread bearing per machine
            return new Vector3(p.Scene.X + MathF.Cos(a) * p.StandoffM, p.Scene.Y + MathF.Sin(a) * p.StandoffM, p.Scene.Z);
        }

        /// <summary>One tick: out to the scene, then round it; released ⇒ home the way it came (Success once it is there).</summary>
        [SharedAiAction]
        public static NodeStatus Watch(ref WatchOrbitParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0) { p.Started = 1; p.NextSteer = default; p.Home = at; }

            var flight = world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self) : default;
            float speed = flight.MaxSpeedMps > 0f ? flight.MaxSpeedMps : 40f;
            float radius = p.RadiusM > 0f ? p.RadiusM : DefaultRadiusM;
            float height = p.HeightAgl > 0f ? p.HeightAgl : DefaultHeightAgl;
            var centre = CentreOf(in p, self);

            Light(in p, self, world, at);   // ⭐ CE-13411
            if (p.Stage == WatchOrbitParams.StageHome)
            {
                if (new Vector2(at.X - p.Home.X, at.Y - p.Home.Y).Length() <= ArriveSceneM) return NodeStatus.Success;
                if (now < p.NextSteer) return NodeStatus.Running;
                p.NextSteer = (SimInstant)(now + SteerPeriod);
                return LocomotionMoveTo.Issue(world, self, p.Home, speed, ArriveSceneM, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }

            if (p.Stage == WatchOrbitParams.StageToScene
                && new Vector2(at.X - centre.X, at.Y - centre.Y).Length() > radius + ArriveSceneM)
            {
                if (now < p.NextSteer) return NodeStatus.Running;
                p.NextSteer = (SimInstant)(now + SteerPeriod);
                var to = new Vector3(centre.X, centre.Y, p.Scene.Z + height);
                return LocomotionMoveTo.Issue(world, self, to, speed, radius, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }

            p.Stage = WatchOrbitParams.StageOrbit;
            if (now < p.NextSteer) return NodeStatus.Running;
            p.NextSteer = (SimInstant)(now + SteerPeriod);
            // ⭐ the ONE search circle — no orbit maths here (§23.2)
            var next = AirAttackNodes.SearchCircle(at, centre, radius);
            return LocomotionMoveTo.Issue(world, self, new Vector3(next.X, next.Y, p.Scene.Z + height), speed,
                                          AirAttackNodes.CircleArrivalM(radius), source: MoveSource.Order)
                ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>The beam reaches this far (m).</summary>
        public const float SearchlightReachM = 700f;

        /// <summary>⭐ <c>CE-13411</c> — over the scene, by night, the crew keeps its searchlight on it; on the way out and home the beam is off.</summary>
        private static void Light(in WatchOrbitParams p, Entity self, EntityRepository world, Vector3 at)
        {
            // the police light the scene; the news film what there is
            if (SupportCommandBehavior.ServiceOf(world, self)?.Service != Fdp.Toolkit.Tkb.Domain.EmergencyService.Police) return;
            if (p.Stage != WatchOrbitParams.StageHome && Vector3.Distance(at, p.Scene) <= SearchlightReachM) Searchlights.PointAt(world, self, p.Scene);
            else Searchlights.Off(world, self);
        }

        /// <summary>He is given something else to do: the beam goes out.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.WatchOrbitBehavior.Watch")]
        public static void Deactivate_Watch(ref WatchOrbitParams p, Entity self, EntityRepository world) => Searchlights.Off(world, self);
    }

    /// <summary>⭐ <c>CE-13317</c> — what a Trigger / mission plan (and later the S3 dispatch HQ, CE-13315, through the SAME entry) passes a watching aircraft.</summary>
    public struct WatchOrbitOrder
    {
        public const string BehaviorId = BehaviorNames.WatchOrbit;

        [System.Text.Json.Serialization.JsonPropertyName("Scene")] public Fdp.Toolkit.Replication.PointLink Scene;
        /// <summary>The orbit's radius (m); 0 = 400.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("RadiusM")] public float RadiusM;
        /// <summary>Its height over the scene (m); 0 = 150.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("HeightAgl")] public float HeightAgl;
        /// <summary>⭐ PD-1 — how far its orbit centre is pushed off the scene (m); 0 = centred. The news machine takes ≥ 300 so it keeps out of the police circle.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("StandoffM")] public float StandoffM;
        /// <summary>⭐ <c>CE-13432</c> S3 — 1: it is released; it flies to <see cref="Home"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("GoHome")] public byte GoHome;
        [System.Text.Json.Serialization.JsonPropertyName("Home")] public Fdp.Toolkit.Replication.PointLink Home;
    }
}
