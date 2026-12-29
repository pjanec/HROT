using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13317</c> (Living City S5 row 1, PD-1 / IR-21; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.3) — the police and news
    /// helicopters' WATCH ORBIT. The rails prove the behaviour's GEOMETRY through the move it issues (<see cref="NavigationIntent.FinalDestination"/>), not the
    /// flight model (backend's <c>RotorcraftModelTests</c> owns that).
    /// <para>⭐ The load-bearing one is <see cref="ItRidesTheOneSearchCircle_NeverAirFollowersFixedWingOrbit"/>: §23.2 measured that
    /// <c>AirFollower.OrbitCenter</c> is written by <c>FixedWingModel</c> ALONE, so a helicopter cannot orbit by it.</para>
    /// </summary>
    public class WatchOrbitBehaviorTests
    {
        private const long HeliType = 9428;
        private readonly EntityRepository _w = new();
        private static readonly Vector3 Scene = new(1000f, 1000f, 20f);

        public WatchOrbitBehaviorTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
        }

        private Entity SpawnHeli(Vector3 at, float topSpeed = 60f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)HeliType });
            _w.AddComponent(e, new Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            _w.AddComponent(e, new LocomotionChannel());
            _w.AddComponent(e, new FlightParams { MaxSpeedMps = topSpeed });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            return e;
        }

        /// <summary>What the behaviour last told the muscle to fly to — <c>LocomotionMoveTo.Issue</c> writes <see cref="MoveToParams"/> into the
        /// locomotion channel's param buffer (the shape the EQS rails read).</summary>
        private unsafe Vector3 Issued(Entity e)
        {
            var channel = _w.GetComponentRO<LocomotionChannel>(e);
            return ((MoveToParams*)channel.Params)->Destination;
        }

        private static WatchOrbitParams Order(float radius = 400f, float height = 150f, float standoff = 0f)
            => new() { Scene = Scene, RadiusM = radius, HeightAgl = height, StandoffM = standoff };

        /// <summary>⭐ The watcher arrives: from far off it flies AT the scene, not at a circle point behind it.</summary>
        [Fact]
        public void FarOff_ItFliesToTheScene()
        {
            var heli = SpawnHeli(new Vector3(6000f, 1000f, 150f));
            var p = Order();
            Assert.Equal(NodeStatus.Running, WatchOrbitBehavior.Watch(ref p, heli, _w));
            Assert.Equal(WatchOrbitParams.StageToScene, p.Stage);
            var to = Issued(heli);
            Assert.Equal(Scene.X, to.X, 1f);
            Assert.Equal(Scene.Y, to.Y, 1f);
            Assert.Equal(Scene.Z + 150f, to.Z, 1f);
        }

        /// <summary>⭐⭐ The load-bearing rail (§23.2) — over the scene it ORBITS: every point it is sent to lies ON the circle of its radius, and it is
        /// never the centre. ⛔ It uses the ONE search circle, so no <c>AirFollower</c> fixed-wing orbit is involved.</summary>
        [Fact]
        public void ItRidesTheOneSearchCircle_NeverAirFollowersFixedWingOrbit()
        {
            var heli = SpawnHeli(new Vector3(Scene.X + 400f, Scene.Y, Scene.Z + 150f));
            var p = Order();
            p.Stage = WatchOrbitParams.StageOrbit;
            int steered = 0;
            for (int i = 0; i < 8; i++)
            {
                p.NextSteer = default;                                   // the steer period is sim time; the rail steers every call
                Assert.Equal(NodeStatus.Running, WatchOrbitBehavior.Watch(ref p, heli, _w));
                var to = Issued(heli);
                float r = new Vector2(to.X - Scene.X, to.Y - Scene.Y).Length();
                Assert.InRange(r, 390f, 410f);                            // ON the circle
                Assert.Equal(Scene.Z + 150f, to.Z, 1f);                   // at its watching height
                Assert.True(r > 50f, "it was sent at the centre, not round it");
                _w.GetComponentRW<SimTransform>(heli).Position = to;      // it flies where it was told
                steered++;
            }
            Assert.Equal(8, steered);
            // ⛔ the fixed-wing orbit is untouched: this machine has no AirFollower at all, and it still orbits
            Assert.False(_w.HasComponent<AirFollower>(heli));
        }

        /// <summary>⭐ PD-1 — a standoff pushes the orbit's CENTRE off the scene by exactly that much, so the news machine does not share the police
        /// machine's circle; and two machines get DIFFERENT bearings.</summary>
        [Fact]
        public void AStandoffMovesTheCentre_AndTwoWatchersDoNotShareACircle()
        {
            var police = SpawnHeli(new Vector3(Scene.X, Scene.Y, Scene.Z + 150f));
            var news = SpawnHeli(new Vector3(Scene.X, Scene.Y, Scene.Z + 250f));
            var pp = Order(standoff: 0f);
            var np = Order(standoff: 300f);
            var pc = WatchOrbitBehavior.CentreOf(in pp, police);
            var nc = WatchOrbitBehavior.CentreOf(in np, news);
            Assert.Equal(Scene.X, pc.X, 1f);                                           // no standoff ⇒ the scene itself
            Assert.Equal(300f, new Vector2(nc.X - Scene.X, nc.Y - Scene.Y).Length(), 1f);
            // a second machine with the same standoff takes a different bearing, so their circles do not coincide
            var third = SpawnHeli(new Vector3(Scene.X, Scene.Y, Scene.Z + 350f));
            var tc = WatchOrbitBehavior.CentreOf(in np, third);
            Assert.True(new Vector2(tc.X - nc.X, tc.Y - nc.Y).Length() > 1f, "two watchers were given the same orbit centre");
        }

        /// <summary>⭐ A watcher's centre does not WANDER: the same machine asked twice gets the same centre (the bearing is fixed by the machine).</summary>
        [Fact]
        public void TheCentreIsStableForOneMachine()
        {
            var heli = SpawnHeli(new Vector3(Scene.X, Scene.Y, Scene.Z + 150f));
            var p = Order(standoff: 300f);
            var a = WatchOrbitBehavior.CentreOf(in p, heli);
            var b = WatchOrbitBehavior.CentreOf(in p, heli);
            Assert.Equal(a.X, b.X, 0.001f);
            Assert.Equal(a.Y, b.Y, 0.001f);
        }

        /// <summary>⭐ Released ⇒ it goes home to where it started (its pad or the edge it came in by, IR-27), and reports Success once there.</summary>
        [Fact]
        public void Released_ItGoesHomeAndSucceedsThere()
        {
            var home = new Vector3(200f, 200f, 30f);
            var heli = SpawnHeli(home);
            var p = Order();
            WatchOrbitBehavior.Watch(ref p, heli, _w);                 // the first tick records home
            Assert.Equal(home.X, p.Home.X, 1f);

            _w.GetComponentRW<SimTransform>(heli).Position = new Vector3(Scene.X, Scene.Y, Scene.Z + 150f);
            p.Stage = WatchOrbitParams.StageHome;
            p.NextSteer = default;
            Assert.Equal(NodeStatus.Running, WatchOrbitBehavior.Watch(ref p, heli, _w));
            var to = Issued(heli);
            Assert.Equal(home.X, to.X, 1f);
            Assert.Equal(home.Y, to.Y, 1f);

            _w.GetComponentRW<SimTransform>(heli).Position = home;
            p.NextSteer = default;
            Assert.Equal(NodeStatus.Success, WatchOrbitBehavior.Watch(ref p, heli, _w));
        }

        /// <summary>⛔ It NEVER lands: no point it is ever sent to is on the ground, in any stage — the pad landing is row 2's (CE-13318).</summary>
        [Fact]
        public void ItNeverIssuesAGroundPoint_SoItNeverLands()
        {
            var heli = SpawnHeli(new Vector3(5000f, 1000f, 150f));
            var p = Order();
            for (int i = 0; i < 30; i++)
            {
                p.NextSteer = default;
                var st = WatchOrbitBehavior.Watch(ref p, heli, _w);
                if (st == NodeStatus.Success) break;
                var to = Issued(heli);
                Assert.True(to.Z >= Scene.Z + 100f, $"it was sent to {to.Z:0.0} m — that is a landing, not a watch");
                _w.GetComponentRW<SimTransform>(heli).Position = to;
            }
        }
    }
}
