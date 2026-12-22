using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐ AQ85 (R-216) — the deterministic aim deflection: σ from the mount and the shooter's state, d(k) over the shot count, and the
    /// hit chance the AI shares with the shot. 📄 docs/blueprints/Architect_Question_85_Hit_Chance.md §3.
    /// </summary>
    public sealed class HitModelTests
    {
        private static readonly WeaponMountDto Rifle = new() { DispersionMils = 6f };

        private static (EntityRepository repo, Entity e) Unit()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<UnderFire>();
            repo.RegisterComponent<ShotOrdinal>();
            repo.RegisterComponent<StanceIntent>();
            return (repo, repo.CreateEntity());
        }

        [Fact]
        public void NoDispersion_MeansExactAim_ZeroSigma_CertainHit()
        {
            var (repo, e) = Unit();
            Assert.Equal(0f, HitModel.Sigma(repo, e, new WeaponMountDto(), 0));
            Assert.Equal(0f, HitModel.Sigma(repo, e, null, 0));
            Assert.Equal(1f, HitModel.HitChance(0f, 500f, 0.3f));
            Assert.Equal(0f, HitModel.Deflection(0f, 7));
        }

        [Fact]
        public void Sigma_DoublesMovingAndUnderFire_ProneSevenTenths_CrouchedEightyFiveHundredths()   // ⭐ CE-2566 — was ½ / ¾
        {
            var (repo, e) = Unit();
            Assert.Equal(0.006f, HitModel.Sigma(repo, e, Rifle, 0), 6);
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(1, 0, 0) });
            Assert.Equal(0.012f, HitModel.Sigma(repo, e, Rifle, 0), 6);
            repo.AddComponent(e, new UnderFire { LastTime = (SimInstant)10 });
            Assert.Equal(0.024f, HitModel.Sigma(repo, e, Rifle, 12), 6);   // 2 s after: suppressed
            Assert.Equal(0.012f, HitModel.Sigma(repo, e, Rifle, 16), 6);   // 6 s after: not any more
            repo.AddComponent(e, new StanceIntent { TargetStance = StanceId.Prone });
            Assert.Equal(0.0084f, HitModel.Sigma(repo, e, Rifle, 16), 6);   // the LOGICAL stance: × 0.7 (CE-2566)
            repo.SetComponent(e, new StanceIntent { TargetStance = StanceId.Crouched });
            Assert.Equal(0.0102f, HitModel.Sigma(repo, e, Rifle, 16), 6);   // × 0.85
        }

        /// <summary>⭐ CE-2597 — an aircraft's rocket pod (a Rocket mount made to fire on the move) keeps its rated spread when its carrier moves;
        /// a rifle, and a rocket mount NOT marked to fire on the move, still double. ✅ Red-proof (mutant): the exemption removed ⇒ 0.02 ⇒ red.</summary>
        [Fact]
        public void CE2597_ARocketPodMadeToFireOnTheMove_KeepsItsSpreadWhenItsCarrierMoves()
        {
            var (repo, e) = Unit();
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(80, 0, 0) });
            var pod = new WeaponMountDto { DispersionMils = 10f, Category = WeaponCategory.Rocket, FireOnMove = true };
            Assert.Equal(0.010f, HitModel.Sigma(repo, e, pod, 0), 6);
            Assert.Equal(0.020f, HitModel.Sigma(repo, e, new WeaponMountDto { DispersionMils = 10f, Category = WeaponCategory.Rocket, FireOnMove = false }, 0), 6);
            Assert.Equal(0.012f, HitModel.Sigma(repo, e, Rifle, 0), 6);
        }

        [Fact]
        public void HitChance_IsTheDesignedCalibration_HalfAt100m_AboutAllAt37m()
        {
            Assert.Equal(0.5f, HitModel.HitChance(0.006f, 100f, 0.3f), 2);
            Assert.Equal(1f, HitModel.HitChance(0.006f, 37f, 0.3f), 1);
            Assert.Equal(0.42f, HitModel.HitChance(0.006f, 120f, 0.3f), 2);
            Assert.Equal(0.25f, HitModel.HitChance(0.012f, 100f, 0.3f), 2);   // moving
        }

        [Fact]
        public void TheSequence_CoversTheSpreadEvenly_AndTheShareInsideTheTargetMatchesHitChance()
        {
            // 1000 shots at 100 m, σ = 6 mils: the share whose deflection keeps them inside a 0.3 m circle ≈ HitChance.
            float sigma = 0.006f, half = MathF.Atan(0.3f / 100f);
            int inside = Enumerable.Range(1, 1000).Count(k => MathF.Abs(HitModel.Deflection(sigma, (uint)k)) <= half);
            Assert.InRange(inside / 1000f, 0.48f, 0.52f);
            Assert.All(Enumerable.Range(1, 1000), k => Assert.InRange(HitModel.Sequence((uint)k), -1f, 1f));
        }

        [Fact]
        public void OrdinalsCountFromOne_PerShooter_AndRotateKeepsTheVerticalComponent()
        {
            var (repo, a) = Unit();
            var b = repo.CreateEntity();
            Assert.Equal(new uint[] { 1, 2, 3 }, new[] { HitModel.NextOrdinal(repo, a), HitModel.NextOrdinal(repo, a), HitModel.NextOrdinal(repo, a) });
            Assert.Equal(1u, HitModel.NextOrdinal(repo, b));
            var d = HitModel.Rotate(new Vector3(1, 0, 0.1f), MathF.PI / 2);
            Assert.Equal(0f, d.X, 5); Assert.Equal(1f, d.Y, 5); Assert.Equal(0.1f, d.Z, 5);
        }

        [Fact]
        public void StampUnderFire_AddsThenRefreshes()
        {
            var (repo, e) = Unit();
            HitModel.StampUnderFire(repo, e, 3);
            HitModel.StampUnderFire(repo, e, 7);
            Assert.Equal(7, repo.GetComponent<UnderFire>(e).LastTime.Seconds);
        }

        /// <summary>
        /// ⭐ <c>CE-3259</c> (BR-6, DA-2) — the shooter's PROFICIENCY in the spread: Untrained × 2.5, Elite × 0.65, linear between; a man with
        /// no component, and an authored Regular, are BIT-IDENTICAL to before (× 1.0); the authored value wins over the type default.
        /// ✅ Red-proof: the factor left out of <c>Sigma</c> ⇒ an Untrained shot is 0.006 ⇒ red.
        /// </summary>
        [Fact]
        public void CE3259_TheShootersProficiency_ScalesTheSpread_RegularAndNoneAreUnchanged()
        {
            var (repo, e) = Unit();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>();
            float plain = HitModel.Sigma(repo, e, Rifle, 0);
            Assert.Equal(0.006f, plain, 6);

            void Authored(float v) => repo.AddComponent(e, new Fdp.Toolkit.Behavior.Components.CombatProficiency
            {
                Authored = v, TypeDefault = Fdp.Toolkit.Behavior.Components.ProficiencyOf.Elite,
                Set = Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet | Fdp.Toolkit.Behavior.Components.CombatProficiency.TypeDefaultSet,
            });
            Authored(Fdp.Toolkit.Behavior.Components.ProficiencyOf.Regular);
            Assert.Equal(plain, HitModel.Sigma(repo, e, Rifle, 0));   // bit-identical
            Authored(Fdp.Toolkit.Behavior.Components.ProficiencyOf.Untrained);
            Assert.Equal(0.006f * 2.5f, HitModel.Sigma(repo, e, Rifle, 0), 6);
            Authored(Fdp.Toolkit.Behavior.Components.ProficiencyOf.Elite);
            Assert.Equal(0.006f * 0.65f, HitModel.Sigma(repo, e, Rifle, 0), 6);
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-2566</c> (R-2171) — THE CALIBRATION, over 200 rounds of the real pattern (<see cref="HitModel.Sequence"/> sideways,
        /// <see cref="HitModel.RangeSequence"/> up/down — both ± σ): a calm prone Regular rifleman (6 mils × 0.7) hits a standing man (0.6 m × 1.8 m,
        /// aimed at his middle) at 100 m with ~70 % of his rounds; a man showing head and shoulders at a window (0.6 m × 0.5 m) at 150 m with
        /// ~20 %; and under fire (× 2) ~5 %. 🔒 User, 2026-12-14: <i>"They fire with extreme precision … like if they were snipers."</i> 🔴 Red-proofs:
        /// the vertical half dropped (every round at the aimed height) ⇒ the window target is hit ~50 % · the prone factor back at 0.5 ⇒ ~70 %.
        /// </summary>
        [Fact]
        public void CE2566_ARiflemanInAFight_IsNoSniper_TheWindowTargetIsHitRarely()
        {
            static float HitRate(float sigma, float range, float halfWidth, float halfHeight, bool vertical = true)
            {
                int hits = 0;
                for (uint k = 1; k <= 200; k++)
                {
                    float side = MathF.Tan(sigma * HitModel.Sequence(k)) * range;
                    float up = vertical ? MathF.Tan(sigma * HitModel.RangeSequence(k)) * range : 0f;
                    if (MathF.Abs(side) <= halfWidth && MathF.Abs(up) <= halfHeight) hits++;
                }
                return hits / 200f;
            }
            float prone = 0.006f * HitModel.ProneFactor;
            Assert.InRange(HitRate(prone, 100f, 0.3f, 0.9f), 0.6f, 0.8f);            // a standing man at 100 m: most rounds
            Assert.InRange(HitRate(prone, 150f, 0.3f, 0.25f), 0.1f, 0.3f);           // head and shoulders at a window, 150 m: one in five
            Assert.InRange(HitRate(prone * HitModel.UnderFireFactor, 150f, 0.3f, 0.25f), 0.0f, 0.1f);   // …and under fire: hardly any
            Assert.True(HitRate(prone, 150f, 0.3f, 0.25f) < 0.5f * HitRate(prone, 150f, 0.3f, 0.25f, vertical: false),
                "the vertical half of the pattern halves the hits on a small target at least");
        }
}
}
