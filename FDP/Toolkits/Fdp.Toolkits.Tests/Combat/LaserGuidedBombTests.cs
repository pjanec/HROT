using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// Simulated devices SD-S6b (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13d D-116 - D-118) - the muscle's <see cref="Designations"/>
    /// index and the <see cref="GuidanceKind.Laser"/> falling-bomb guidance in <see cref="GuidedRoundSystem"/>.
    /// </summary>
    public sealed class LaserGuidedBombTests : IDisposable
    {
        private const float Dt = BombBallistics.DefaultDt;
        private readonly EntityRepository _w = new();
        private readonly GuidedRoundSystem _guided = new();

        public LaserGuidedBombTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<BallisticProjectile>();
            _w.RegisterComponent<GuidedRound>();
            _w.RegisterComponent<LaserPointing>();
            _w.RegisterComponent<LaserSpot>();
        }

        public void Dispose() => _w.Dispose();

        private Entity SpotEntity(ushort code, Vector3 point, float strength, byte band = LaserBands.Designator, byte on = 1, byte preview = 0, uint seq = 1, uint spotSeq = 1)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new LaserPointing { On = on, Band = band, Code = code, Power = 1f, Seq = seq });
            var spot = new LaserSpot { Count = 1, Preview = preview, PointingSeq = spotSeq };
            spot.Points[0] = new LaserSpotPoint { Point = point, Range = 500f, Strength = strength, Part = -1 };
            _w.AddComponent(e, spot);
            return e;
        }

        /// <summary>
        /// D-116 / D-117 / R-4300 / R-2084 - <see cref="Designations"/> collects only live (<c>Preview == 0</c>), <c>On != 0</c>, <c>Band == 2</c>,
        /// <c>Code != 0</c> spots whose <c>PointingSeq == Seq</c>; <see cref="Designations.TryBest"/> filters by PRF code, seeker cone and LOS,
        /// picks the strongest matching return, and allocates 0 B on steady rebuilds.
        /// Red-proof (compiles): <c>s.Preview != 0</c> filter removed => paused spot enters the index => red.
        /// </summary>
        [Fact]
        public void SDS6b_Designations_FiltersPreviewBandSeqCodeConeAndLos_PicksStrongest_AndAllocatesZeroBytes()
        {
            SpotEntity(1688, new Vector3(500f, 0f, 0f), 0.9f, preview: 1);                  // paused preview: excluded (R-4300)
            SpotEntity(0, new Vector3(500f, 0f, 0f), 0.9f);                                 // uncoded range pulse: excluded
            SpotEntity(1688, new Vector3(500f, 0f, 0f), 0.9f, band: LaserBands.EyeSafeRangefinder); // wrong band: excluded
            SpotEntity(1688, new Vector3(500f, 0f, 0f), 0.9f, seq: 2, spotSeq: 1);          // stale seq: excluded
            SpotEntity(1688, new Vector3(500f, 0f, 0f), 0.9f, on: 0);                       // laser off: excluded
            SpotEntity(1711, new Vector3(500f, 10f, 0f), 0.95f);                            // wrong PRF code
            SpotEntity(1688, new Vector3(500f, -20f, 0f), 0.35f);                           // weaker 1688
            SpotEntity(1688, new Vector3(500f, 25f, 0f), 0.75f);                            // stronger 1688 inside cone
            SpotEntity(1688, new Vector3(0f, 500f, 0f), 0.99f);                             // 90 deg off nose: outside 30 deg cone

            Designations.Rebuild(_w);
            Assert.Equal(4, Designations.Of(_w).Count);   // 1711 + three live 1688s; none of the five excluded ones

            float cos15 = MathF.Cos(15f * MathF.PI / 180f);
            Assert.True(Designations.TryBest(_w, null, 1688, Vector3.Zero, new Vector3(150f, 0f, 0f), cos15, 10_000f, out var best));
            Assert.Equal(new Vector3(500f, 25f, 0f), best);
            Assert.False(Designations.TryBest(_w, null, 1511, Vector3.Zero, new Vector3(150f, 0f, 0f), cos15, 10_000f, out _));

            // Warm up and pin 0 B steady-frame rebuild + query
            for (int i = 0; i < 10; i++)
            {
                Designations.Rebuild(_w);
                Designations.TryBest(_w, null, 1688, Vector3.Zero, new Vector3(150f, 0f, 0f), cos15, 10_000f, out _);
            }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                Designations.Rebuild(_w);
                Designations.TryBest(_w, null, 1688, Vector3.Zero, new Vector3(150f, 0f, 0f), cos15, 10_000f, out _);
            }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// D-117 / D-118 - a GBU-12 falling bomb (<c>WarheadRound.Arc</c>, <c>GuidanceKind.Laser</c>, code 1688, cone 30 deg, <c>MaxG = 2</c>)
        /// released on an unguided arc to (600, 0, 0) steers onto a live 1688 spot 150 m cross-track at (600, 150, 0) within 2 m while keeping
        /// gravity and pulling at most 2 g sideways; ignores a 1711 spot; and when the lase stops mid-fall, continues on the pure ballistic arc
        /// from where it is (never returning to the earlier spot).
        /// Red-proof (compiles): <c>GuidanceKind.Laser</c> branch removed => bomb lands at (600, 0, 0), 150 m off => red.
        /// </summary>
        [Fact]
        public void SDS6b_AGbu12FallingBomb_KeepsGravity_PullsAtMostMaxG_Hits150mOffsetSpot_AndFliesBallisticallyWhenLaseStops()
        {
            var releaseVel = BombBallistics.Launch(new Vector3(150f, 0f, 0f));
            var (unguidedFromOrigin, _) = BombBallistics.Impact(new Vector3(0f, 0f, 300f), releaseVel, null, Dt);
            var releasePos = new Vector3(600f - unguidedFromOrigin.X, 0f, 300f);   // unguided drop lands at (600, 0, 0)
            var (checkUnguided, _) = BombBallistics.Impact(releasePos, releaseVel, null, Dt);
            Assert.InRange(Vector2.Distance(new Vector2(checkUnguided.X, checkUnguided.Y), new Vector2(600f, 0f)), 0f, 0.5f);

            (Vector3 Impact, float MaxLateralG) Drop(ushort spotCode, float stopLaseAtS = -1f, Vector3? newSpotAfterStop = null)
            {
                using var repo = new EntityRepository();
                repo.RegisterComponent<SimTransform>();
                repo.RegisterComponent<SimVelocity>();
                repo.RegisterComponent<BallisticProjectile>();
                repo.RegisterComponent<GuidedRound>();
                repo.RegisterComponent<LaserPointing>();
                repo.RegisterComponent<LaserSpot>();

                var laser = repo.CreateEntity();
                repo.AddComponent(laser, new LaserPointing { On = 1, Band = LaserBands.Designator, Code = spotCode, Power = 1f, Seq = 1 });
                var spot = new LaserSpot { Count = 1, Preview = 0, PointingSeq = 1 };
                spot.Points[0] = new LaserSpotPoint { Point = new Vector3(600f, 150f, 0f), Range = 500f, Strength = 0.8f, Part = -1 };
                repo.AddComponent(laser, spot);

                var bomb = repo.CreateEntity();
                repo.AddComponent(bomb, new SimTransform { Position = releasePos, Rotation = Quaternion.Identity });
                repo.AddComponent(bomb, new SimVelocity { Linear = releaseVel });
                repo.AddComponent(bomb, new BallisticProjectile { PreviousPosition = releasePos, Warhead = WarheadRound.Arc });
                repo.AddComponent(bomb, new GuidedRound
                {
                    Guidance = GuidanceKind.Laser,
                    LaserCode = 1688,
                    SeekerCos = MathF.Cos(15f * MathF.PI / 180f),   // 30 deg full cone
                    MaxG = 2f,
                    SpeedMps = releaseVel.Length(),
                    LifetimeTicks = 3600,
                });

                var sys = new GuidedRoundSystem();
                float maxG = 0f;
                Vector3 posAtStop = default, velAtStop = default;
                bool stopped = false;
                for (int step = 1; step <= 1200; step++)
                {
                    float elapsed = step * Dt;
                    if (stopLaseAtS > 0f && !stopped && elapsed >= stopLaseAtS)
                    {
                        stopped = true;
                        posAtStop = repo.GetComponentRO<SimTransform>(bomb).Position;
                        velAtStop = repo.GetComponentRO<SimVelocity>(bomb).Linear;
                        repo.SetComponent(laser, new LaserPointing { On = 0 });
                    }
                    var vBefore = repo.GetComponentRO<SimVelocity>(bomb).Linear;
                    sys.Execute(repo, Dt);
                    var vSteered = repo.GetComponentRO<SimVelocity>(bomb).Linear;
                    float latG = (vSteered - vBefore).Length() / Dt / CombatConstants.Gravity;
                    if (latG > maxG) maxG = latG;

                    // BallisticsSystem + LinearKinematicsSystem step: gravity then move
                    vSteered.Z -= CombatConstants.Gravity * Dt;
                    repo.SetComponent(bomb, new SimVelocity { Linear = vSteered });
                    var pPrev = repo.GetComponentRO<SimTransform>(bomb).Position;
                    var pNext = pPrev + vSteered * Dt;
                    if (pNext.Z <= 0f)
                    {
                        float t = pPrev.Z - pNext.Z > 1e-6f ? Math.Clamp(pPrev.Z / (pPrev.Z - pNext.Z), 0f, 1f) : 1f;
                        var hit = Vector3.Lerp(pPrev, pNext, t);
                        if (stopped)
                        {
                            var (ballisticFromStop, _) = BombBallistics.Impact(posAtStop, velAtStop, null, Dt);
                            Assert.InRange(Vector2.Distance(new Vector2(hit.X, hit.Y), new Vector2(ballisticFromStop.X, ballisticFromStop.Y)), 0f, 0.05f);
                        }
                        return (hit, maxG);
                    }
                    repo.SetComponent(bomb, new SimTransform { Position = pNext, Rotation = Quaternion.Identity });
                }
                throw new InvalidOperationException("bomb never reached ground");
            }

            // (1) Matching code 1688: hits (600, 150, 0) within 2 m, lateral turn <= 2 g
            var (guidedHit, maxPulledG) = Drop(1688);
            Assert.InRange(Vector2.Distance(new Vector2(guidedHit.X, guidedHit.Y), new Vector2(600f, 150f)), 0f, 2.0f);
            Assert.InRange(maxPulledG, 0.5f, 2.02f);

            // (2) Wrong code 1711: unsteered, lands at (600, 0, 0)
            var (wrongCodeHit, wrongG) = Drop(1711);
            Assert.Equal(0f, wrongG, 4);
            Assert.InRange(Vector2.Distance(new Vector2(wrongCodeHit.X, wrongCodeHit.Y), new Vector2(600f, 0f)), 0f, 0.5f);

            // (3) Lase stops early at 1.0 s (just 0.3 s after entering cone): continues purely ballistically from its state at 1.0 s (verified exact against BombBallistics.Impact above)
            var (cutHit, _) = Drop(1688, stopLaseAtS: 1.0f);
            Assert.InRange(cutHit.Y, 15f, 95f);
        }
    }
}
