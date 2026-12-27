using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3903</c> (docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-8…W-10) — FIRE SPREADS: a burning spot lights the burnable ground (a surface's thermal class)
    /// 8 m away in 8 directions once <c>age × intensity × wind ≥ 20 s</c>, never bare ground, never a place already burnt; a doused (cooler) spot spreads later; the wind
    /// speeds it downwind; a ground record never reuses a burnt slot.
    /// </summary>
    public sealed class FireSpreadTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly FireSpreadSystem _spread = new();

        public FireSpreadTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<FireState>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterEvent<GroundFireEvent>();
            _w.RegisterEvent<BuildingFireEvent>();
            // a grass field (Open) from x 0..100, y 0..100; bare ground (no surface) beyond it
            var poly = new[] { new Vector2(0, 0), new Vector2(100, 0), new Vector2(100, 100), new Vector2(0, 100) };
            _w.SetSingletonManaged(new TerrainWorld
            {
                Name = "t", BoundsMin = new Vector2(-200), BoundsMax = new Vector2(300),
                Surfaces = new[] { new TerrainSurface { Type = TerrainSurfaceType.Open, Polygon = poly, Min = new Vector2(0), Max = new Vector2(100) } },
            });
        }

        public void Dispose() => _w.Dispose();

        private void At(double t) => _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });

        private Entity Fire(Vector3 at, float intensity = 1f, double since = 100.0)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            var f = new FireState();
            f.TryAdd(new FireSpot(0, 0, 0, 5f, (SimInstant)since, 600f, intensity), since);
            _w.AddComponent(e, f);
            return e;
        }

        private GroundFireEvent[] Step(double t)
        {
            At(t);
            _w.Bus.SwapBuffers();
            _spread.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            return _w.ReadEvents<GroundFireEvent>().ToArray();
        }

        private void Tick(double t)
        {
            At(t);
            _w.Bus.SwapBuffers();
            _spread.Execute(_w, 0.1f);
        }

        /// <summary>
        /// ⭐⭐ W-8 — the ground burns by its SURFACE: grass (Open) 120 s, bare ground (no surface polygon) not at all — ⛔ not <c>SurfaceTypeAt</c>'s Open-by-default.
        /// 🔴 Red-proof: no polygon read as "open" ⇒ the bare ground burns.
        /// </summary>
        [Fact]
        public void CE3903_TheGroundBurns_ByItsSurface_AndBareGroundNever()
        {
            var t = _w.GetSingletonManaged<TerrainWorld>()!;
            Assert.Equal(TerrainBurn.VegetationSeconds, GroundBurn.SecondsAt(t, 50, 50));
            Assert.Equal(0f, GroundBurn.SecondsAt(t, 150, 50));
        }

        /// <summary>
        /// ⭐⭐ W-9 — a spot in the middle of the grass lights NOTHING before 20 s (age × intensity), then all 8 neighbours 8 m away; a spot at the field's edge never lights
        /// the bare ground beside it. 🔴 Red-proof: the delay test dropped ⇒ the first step lights 8.
        /// </summary>
        [Fact]
        public void CE3903_ABurningSpot_LightsTheGrassAroundIt_AfterTheDelay_NeverTheBareGround()
        {
            Fire(new Vector3(50, 50, 0));
            Assert.Empty(Step(110.0));                                   // 10 s × 1 < 20
            var lit = Step(121.0);                                        // 21 s × 1 ≥ 20
            Assert.Equal(8, lit.Length);
            Assert.All(lit, e => Assert.Equal(FireSpreadSystem.ReachM, Vector2.Distance(new Vector2(e.X, e.Y), new Vector2(50, 50)), 2));
            Assert.All(lit, e => Assert.Equal(TerrainBurn.VegetationSeconds, e.Seconds));

            var edge = new FireSpreadTests();                             // a spot on the field's east edge (x 98): east lies over bare ground
            edge.Fire(new Vector3(98, 50, 0));
            var edgeLit = edge.Step(121.0);
            Assert.All(edgeLit, e => Assert.True(e.X <= 100f, $"never on the bare ground ({e.X:0})"));
            Assert.True(edgeLit.Length is > 0 and < 8);
            edge.Dispose();
        }

        /// <summary>
        /// ⭐⭐ W-9 — a COOLER spot (doused to 0.5) spreads TWICE as late: at 30 s it has lit nothing (15 < 20), at 41 s it has; and a place already holding a spot —
        /// burning or burnt — is never lit again. 🔴 Red-proof: the intensity left out of the delay ⇒ the doused spot lights at 21 s.
        /// </summary>
        [Fact]
        public void CE3903_ADousedSpot_SpreadsLater_AndNothingIsLitTwice()
        {
            Fire(new Vector3(50, 50, 0), intensity: 0.5f);
            Assert.Empty(Step(121.0));
            Assert.Empty(Step(130.0));
            Assert.Equal(8, Step(141.0).Length);

            var burnt = new FireSpreadTests();                            // the eight places around already hold BURNT spots (Seconds 0)
            burnt.Fire(new Vector3(50, 50, 0));
            for (int k = 0; k < 8; k++)
            {
                var d = new Vector2(MathF.Cos(k * MathF.PI / 4f), MathF.Sin(k * MathF.PI / 4f)) * FireSpreadSystem.ReachM;
                var e = burnt._w.CreateEntity();
                burnt._w.AddComponent(e, new SimTransform { Position = new Vector3(50 + d.X, 50 + d.Y, 0), Rotation = Quaternion.Identity });
                var f = new FireState();
                f.TryAdd(new FireSpot(0, 0, 0, 5f, (SimInstant)50.0, 0f, 1f), 50.0);   // burnt: Seconds 0, its place kept (W-10)
                burnt._w.AddComponent(e, f);
            }
            Assert.Empty(burnt.Step(121.0));
            burnt.Dispose();
        }

        /// <summary>
        /// ⭐ W-9 — the wind: downwind a spot spreads sooner (factor 1 + 0.15 × 10 = 2.5), upwind later (clamped 0.25). 🔴 Red-proof: the factor's sign flipped ⇒ upwind first.
        /// </summary>
        [Fact]
        public void CE3903_TheWind_SpeedsTheFireDownwind_AndHoldsItUpwind()
        {
            var east = new Vector2(1, 0);
            var windToEast = new Vector2(10f, 0f);
            Assert.Equal(2.5f, FireSpreadSystem.WindFactor(east, windToEast), 3);
            Assert.Equal(0.25f, FireSpreadSystem.WindFactor(-east, windToEast), 3);
            Assert.Equal(1f, FireSpreadSystem.WindFactor(new Vector2(0, 1), windToEast), 3);
        }

        /// <summary>
        /// ⭐⭐ W-10 — a ground record APPENDS: a spot that has gone out keeps its slot (its place), so a new spot takes the next one, and a full record refuses (the writer
        /// opens a second entity). 🔴 Red-proof: the record reusing a gone-out slot ⇒ the burnt spot is overwritten.
        /// </summary>
        [Fact]
        public void CE3903_AGroundRecord_NeverReusesABurntSlot()
        {
            ICellRecord<FireSpot> record = new FireState();
            var burnt = new FireSpot(10, 10, 0, 5f, (SimInstant)10.0, 0f, 1f);   // gone out (Seconds 0)
            Assert.True(record.TryAdd(in burnt, out _));
            Assert.True(record.TryAdd(new FireSpot(20, 10, 0, 5f, (SimInstant)100.0, 120f, 1f), out _));
            Assert.Equal(2, record.ItemCount);
            for (int i = 2; i < FireState.Capacity; i++) Assert.True(record.TryAdd(new FireSpot(30 + i, 10, 0, 5f, (SimInstant)100.0, 120f, 1f), out _));
            Assert.False(record.TryAdd(new FireSpot(90, 10, 0, 5f, (SimInstant)100.0, 120f, 1f), out bool full));
            Assert.True(full);
        }

        /// <summary>⭐ R-2084 — a steady step with fire and nothing left to light allocates nothing.</summary>
        [Fact]
        public void CE3903_ASteadyStep_AllocatesNothing()
        {
            Fire(new Vector3(150, 150, 0));                               // on bare ground: nothing to light
            for (int i = 0; i < 3; i++) Tick(121.0 + i);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) Tick(130.0 + i);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
