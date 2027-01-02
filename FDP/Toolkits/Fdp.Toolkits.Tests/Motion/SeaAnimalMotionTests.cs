using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>⭐⭐ <c>CE-13481</c> (docs/designs/animals/DESIGN_Sea_Animals.md SA-2, SA-3) — an animal in the water: <see cref="SeaAnimalMotionModel"/> through the one <see cref="NavalMotionSystem"/>, and the leap (<see cref="PodLeap"/>).</summary>
    public sealed class SeaAnimalMotionTests : IDisposable
    {
        private const float Dt = 1f / 60f;

        /// <summary>A SEA 6 m deep (level 6 over ground 0), x and y 0…400; dry land beyond.</summary>
        private const string Sea = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":6,"label":"sea 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[0,400],[0,0]]]}}]}
            """;
        private const float Level = 6f;

        private readonly EntityRepository _w = new();
        private readonly VesselBoxes _hulls = new();
        private readonly NavalMotionSystem _sys;
        private double _t;

        public SeaAnimalMotionTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<Locomotion>(); _w.RegisterComponent<NavigationIntent>(); _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<AnimalState>(); _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(); _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(Sea));
            _sys = new NavalMotionSystem { Vessels = _hulls };
        }

        public void Dispose() => _w.Dispose();

        private Entity Animal(Vector3 at, AnimalMode mode = AnimalMode.Calm, int id = 41)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity()); _w.AddComponent(e, new Locomotion { Class = LocomotionClass.SeaAnimal });
            _w.AddComponent(e, new NavigationIntent()); _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new AnimalState { Mode = mode }); _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(id));
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private void Order(Entity e, Vector3 to, float speed) => _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = to, TargetSpeed = speed, ArrivalRadius = 2f, IntentId = 7 });

        private void Tick() { _t += Dt; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t, DeltaTime = Dt, TimeScale = 1f }); _sys.Execute(_w, Dt); }

        private Vector3 At(Entity e) => _w.GetComponentRO<SimTransform>(e).Position;
        private static float Pitch(Quaternion q) => MathF.Asin(Math.Clamp(Vector3.Transform(Vector3.UnitX, q).Z, -1f, 1f)) * 57.2958f;

        [Fact]
        public void CE13481_ItSwimsToItsPoint_AtItsDepth_AndReportsArrival()
        {
            var e = Animal(new Vector3(100, 100, Level - 0.5f));
            Order(e, new Vector3(160, 130, Level - 3f), 3f);
            float fastest = 0f;
            for (int i = 0; i < 60 * 60 && _w.GetComponentRO<NavigationStatus>(e).Result != NavigationResult.Arrived; i++) { Tick(); fastest = MathF.Max(fastest, _w.GetComponentRO<SimVelocity>(e).Linear.Length()); }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponentRO<NavigationStatus>(e).Result);
            Assert.InRange(At(e).Z, Level - 3.2f, Level - 2.8f);
            Assert.InRange(fastest, 2.9f, 4.3f);
        }

        /// <summary>🔴 Red-proof: the shallows not asked ⇒ it swims onto the beach.</summary>
        [Fact]
        public void CE13481_ItNeverLeavesTheWater_WhereverItIsSent()
        {
            var e = Animal(new Vector3(380, 200, Level - 1f));
            Order(e, new Vector3(460, 200, Level - 1f), 6f);
            for (int i = 0; i < 20 * 60; i++) { Tick(); Assert.True(At(e).X < 400f, $"on land at {At(e)}"); }
        }

        /// <summary>🔴 Red-proof: the hulls not asked ⇒ it swims through the ship.</summary>
        [Fact]
        public void CE13481_ItSwimsRoundAHull()
        {
            var ship = new VesselBox { Centre = new Vector2(150, 100), Axis = Vector2.UnitY, HalfLength = 15f, HalfWidth = 4f };
            var e = Animal(new Vector3(110, 103, Level - 1f));
            Order(e, new Vector3(200, 100, Level - 1f), 4f);
            bool there = false;
            for (int i = 0; i < 60 * 60 && !there; i++)
            {
                _hulls.Clear(); _hulls.Add(in ship);
                Tick();
                var p = At(e);
                Assert.False(MathF.Abs(p.X - 150f) < 4f && MathF.Abs(p.Y - 100f) < 15f, $"inside the hull at {p}");
                there = _w.GetComponentRO<NavigationStatus>(e).Result == NavigationResult.Arrived;
            }
            Assert.True(there, $"never there: {At(e)}");
        }

        /// <summary>⭐ SA-3 — a dolphin travelling: it leaps at least once in 60 s, 1–2 m high and 3–5 m long, under the surface between leaps, its nose along its arc within 20°; another one leaps at other moments; the same again on a second
        /// run. 🔴 Red-proof: the leap's own mode not asked ⇒ the calm one leaps too.</summary>
        [Fact]
        public void CE13481_APorpoisingDolphin_Leaps_TheSameEveryTime()
        {
            List<(double T, float X, float Z)> Run(AnimalMode mode, int id, out float worstNose)
            {
                worstNose = 0f; _t = 0;
                var e = Animal(new Vector3(20, 200, Level - PodLeap.FromDepthM), mode, id);
                Order(e, new Vector3(395, 200, Level - PodLeap.FromDepthM), 4f);
                var log = new List<(double, float, float)>();
                for (int i = 0; i < 75 * 60; i++)
                {
                    Tick();
                    var p = At(e); log.Add((_t, p.X, p.Z - Level));
                    var v = _w.GetComponentRO<SimVelocity>(e).Linear;
                    if (i > 120) worstNose = MathF.Max(worstNose, MathF.Abs(Pitch(_w.GetComponentRO<SimTransform>(e).Rotation) - MathF.Atan2(v.Z, MathF.Sqrt(v.X * v.X + v.Y * v.Y)) * 57.2958f));
                }
                _w.DestroyEntity(e);
                return log;
            }
            var one = Run(AnimalMode.Porpoise, 41, out float nose);
            var leaps = new List<(double From, float Top, float Long)>();
            for (int i = 1; i < one.Count; i++)
                if (one[i].Z > 0f && one[i - 1].Z <= 0f)
                {
                    int k = i; float top = 0f;
                    while (k < one.Count && one[k].Z > 0f) { top = MathF.Max(top, one[k].Z); k++; }
                    leaps.Add((one[i].T, top, one[Math.Min(k, one.Count - 1)].X - one[i].X)); i = k;
                }
            Assert.InRange(leaps.Count, 5, 9);
            foreach (var l in leaps) { Assert.InRange(l.Top, 1f, 2f); Assert.InRange(l.Long, 3f, 5f); }
            Assert.True(nose < 20f, $"its nose was {nose:0}° off its arc");
            Assert.Equal(one, Run(AnimalMode.Porpoise, 41, out _));
            Assert.NotEqual(one, Run(AnimalMode.Porpoise, 42, out _));
            Assert.DoesNotContain(Run(AnimalMode.Calm, 41, out _), p => p.Z > 0f);
        }

        [Fact]
        public void CE13481_ADeadOne_FloatsUp_BellyUp()
        {
            var e = Animal(new Vector3(100, 100, Level - 4f), AnimalMode.Porpoise);
            Order(e, new Vector3(300, 100, Level - 4f), 4f);
            for (int i = 0; i < 60; i++) Tick();
            _w.SetComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            for (int i = 0; i < 20 * 60; i++) Tick();
            Assert.InRange(At(e).Z, Level - 0.3f, Level + 0.1f);
            Assert.True(Vector3.Transform(Vector3.UnitZ, _w.GetComponentRO<SimTransform>(e).Rotation).Z < -0.9f, "belly up");
            Assert.True(_w.GetComponentRO<SimVelocity>(e).Linear.Length() < 0.2f);
        }

        [Fact]
        public void CE13481_ASteadyFrame_AllocatesNoMoreThanTheSystemsOwnQuery()
        {
            for (int i = 0; i < 8; i++) Order(Animal(new Vector3(100, 40 + 30 * i, Level - 0.7f), AnimalMode.Porpoise, 50 + i), new Vector3(380, 40 + 30 * i, Level - 0.7f), 4f);
            for (int i = 0; i < 120; i++) Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) Tick();
            long per = (GC.GetAllocatedBytesForCurrentThread() - before) / 60;
            Assert.True(per < 400, $"{per} B a frame (the system's own query, as before)");
        }
    }
}
