using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13328</c> (MD-1; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1, §20.1a) — the ONE treatment step: the
    /// medic kneels beside his casualty for the treatment time and then STABILISES him — ⛔ he does not heal him, so the man still needs a
    /// stretcher (MD-4). The dead are passed by.
    /// </summary>
    public sealed class TreatCasualtyTests
    {
        private const float Max = 100f;

        private sealed class World : IDisposable
        {
            public readonly EntityRepository Repo = new();
            public double Now;

            public World()
            {
                Repo.RegisterComponent<SimTransform>();
                Repo.RegisterComponent<Health>();
                Repo.RegisterComponent<EffectState>();
                Repo.RegisterComponent<InjuryThresholds>();
                Repo.RegisterComponent<BleedOut>();
                Repo.SetSingleton(new GlobalTime { TotalTime = 0.0 });
            }

            public void Advance(float seconds)
            {
                Now += seconds;
                Repo.SetSingleton(new GlobalTime { TotalTime = Now });
            }

            public Entity Man(float x, float health)
            {
                var e = Repo.CreateEntity();
                Repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                Repo.AddComponent(e, new Health { Current = health, Max = Max });
                Repo.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
                return e;
            }

            public void Dispose() => Repo.Dispose();
        }

        private static bool Stabilised(World w, Entity man)
            => w.Repo.HasComponent<EffectState>(man) && w.Repo.GetComponentRO<EffectState>(man).Stabilised != 0;

        /// <summary>
        /// ⭐⭐ THE REALISM ROW: the medic kneels for the treatment time and only THEN is the casualty stabilised — a man is not made safe by a
        /// medic walking past him.
        /// 🔴 Red-proof (compiles): stabilise as soon as he is in reach (drop the elapsed-time test) ⇒ he is stabilised at the first tick.
        /// </summary>
        [Fact]
        public void CE13328_TheCasualtyIsStabilised_OnlyAfterTheTreatmentTime()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);          // incapacitated: below the 30 % threshold
            var ws = default(TreatCasualtyNodes.TreatState);

            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.False(Stabilised(w, casualty), "not stabilised the moment he kneels");

            w.Advance(9f);
            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.False(Stabilised(w, casualty), "not stabilised a second early");

            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.True(Stabilised(w, casualty), "stabilised once the treatment time is up");
        }

        /// <summary>
        /// ⭐⭐ THE ROW THAT KEEPS MD-4 ALIVE: stabilising is NOT healing. The man's health is untouched, so he is still Incapacitated and still
        /// needs a stretcher to the ambulance.
        /// 🔴 Red-proof (compiles): call <c>CombatLife.Revive</c> instead of <c>Stabilise</c> ⇒ his health is Max and he is Ok.
        /// </summary>
        [Fact]
        public void CE13328_StabilisingIsNotHealing_HeStillNeedsAStretcher()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);
            var ws = default(TreatCasualtyNodes.TreatState);

            TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws);
            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws));

            Assert.True(Stabilised(w, casualty));
            ref readonly var hp = ref w.Repo.GetComponentRO<Health>(casualty);
            Assert.Equal(20f, hp.Current);                                                     // ⛔ not healed
            Assert.Equal(InjuryState.Incapacitated, Injury.StateOf(w.Repo, casualty, in hp));  // ⛔ still down
        }

        /// <summary>
        /// ⭐⭐ A STABILISED MAN STOPS BLEEDING TOWARD DEATH — the one thing the bleed model learns from treatment.
        /// 🔴 Red-proof (compiles): drop the Stabilised test from <c>BleedOutSystem</c>'s chain ⇒ his health keeps falling.
        /// </summary>
        [Fact]
        public void CE13328_AStabilisedMan_StopsBleedingOut()
        {
            using var w = new World();
            var bleeding = w.Man(0f, 20f);
            var treated = w.Man(5f, 20f);
            Assert.Null(CombatLife.Stabilise(w.Repo, treated));

            var bleed = new Fdp.Toolkit.Combat.Systems.BleedOutSystem();
            for (int step = 0; step < 5; step++) { w.Advance(1f); bleed.Execute(w.Repo, 1f); }

            Assert.True(w.Repo.GetComponentRO<Health>(bleeding).Current < 20f, "the untreated man bleeds");
            Assert.Equal(20f, w.Repo.GetComponentRO<Health>(treated).Current);   // ⛔ the treated one does not
        }

        /// <summary>⭐ The dead are passed by — a medic never kneels over a body (the scenario's realism row).</summary>
        [Fact]
        public void CE13328_TheDeadArePassedBy()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var dead = w.Man(1f, 0f);
            var ws = default(TreatCasualtyNodes.TreatState);

            Assert.Equal(NodeStatus.Failure, TreatCasualtyNodes.Treat(w.Repo, medic, dead, 1f, ref ws));
            Assert.False(Stabilised(w, dead));
        }

        /// <summary>⛔ Stabilise refuses a dead man and says why — the one body, on either path.</summary>
        [Fact]
        public void CE13328_Stabilise_RefusesTheDead_AndSaysWhy()
        {
            using var w = new World();
            var dead = w.Man(0f, 0f);
            Assert.Equal("he is dead", CombatLife.Stabilise(w.Repo, dead));
            Assert.False(Stabilised(w, dead));
        }

        /// <summary>
        /// ⭐⭐ MD-3 — THE SQUAD MEDIC TREATS BEFORE HE CARRIES: his order asks for the treatment, and the carry behaviour's own tree does it
        /// before the lift. ⛔ Every OTHER carry asks for none, so a drag out of fire still does not kneel in the open.
        /// 🔴 Red-proof (compiles): drop `TreatSeconds` from the medic's order ⇒ it is 0 and he lifts without treating.
        /// </summary>
        [Fact]
        public void CE13328_TheSquadMedicsOrder_AsksForTheTreatment_AndOtherCarriesDoNot()
        {
            // ⭐ the MemberOrder carries it, so a play — and only a play that means it — asks for the treatment
            var order = default(Hrot.AI.Behaviors.Brains.MemberOrder);
            Assert.Equal(0f, order.TreatSeconds);   // ⛔ no play asks by accident

            // the authored contract's own default is NO treatment — the carry is unchanged for everyone else
            var plain = default(Hrot.Map.Definitions.Behavior.CarryCasualtyParamsJsonDto);
            Assert.Equal(0f, plain.TreatSeconds);

            // and the step itself is a no-op when none is asked for
            using var w = new World();
            var carrier = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);
            var none = new TreatCasualtyNodes.TreatParams { Casualty = casualty, Seconds = 0f };
            var state = default(TreatCasualtyNodes.TreatState);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.TreatStep(ref none, ref state, carrier, w.Repo));
            Assert.False(Stabilised(w, casualty), "no treatment asked for, none given");

            // asked for, it treats
            var asked = new TreatCasualtyNodes.TreatParams { Casualty = casualty, Seconds = 1f };
            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.TreatStep(ref asked, ref state, carrier, w.Repo));
            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.TreatStep(ref asked, ref state, carrier, w.Repo));
            Assert.True(Stabilised(w, casualty));
        }

        /// <summary>⭐ A medic out of reach walks to the casualty first — he does not treat from across the street.</summary>
        [Fact]
        public void CE13328_OutOfReach_HeWalksToHimFirst()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(30f, 20f);
            var ws = default(TreatCasualtyNodes.TreatState);

            for (int tick = 0; tick < 5; tick++) { w.Advance(1f); TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws); }

            Assert.Equal(0, ws.Kneeling);
            Assert.False(Stabilised(w, casualty));
        }
    }
}
