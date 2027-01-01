using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13329</c> (MD-2; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §3.2, §21.6) — TRIAGE AS AN ANSWER: the
    /// casualties round the scene, ⭐ <b>the INCAPACITATED first and the wounded after, each group nearest the medic first</b> — which is the
    /// order a medic works in, and the order the scenario's realism row asserts.
    ///
    /// <para>⛔ <b>Three kinds are left out, each for a reason a person would give:</b> the DEAD (nothing to do for them — a medic passes a
    /// body by), the ALREADY STABILISED (someone has treated him; the next man has not), and anyone within <see cref="FireMarginMetres"/> of a
    /// fire (⛔ a medic does not kneel in a burning room — the row *"no medic walks within 15 m of a fire"*).</para>
    ///
    /// <para>⚠ A casualty has no collider the spatial hash holds, so the query is built inside <see cref="Generate"/> — the
    /// <see cref="CollectionPointGenerator"/> precedent. Asked once per casualty treated, never per frame.</para>
    /// </summary>
    public sealed class CasualtiesGenerator : IEqsGenerator
    {
        /// <summary>⛔ No casualty this close to a fire is offered (m): the medic would have to kneel beside it.</summary>
        public float FireMarginMetres { get; set; } = 15f;

        /// <summary>The context slot the search is centred on. Default 1 — the SCENE; the ORDER is still nearest the medic.</summary>
        public byte AnchorSlot { get; set; } = 1;

        /// <summary>⭐ <c>CE-13362</c> — true ⇒ the already STABILISED are offered too (skipped for treatment, never for TRANSPORT): the CCS hand-over's question
        /// <i>"who waits here to be loaded?"</i> (<see cref="FindWaitingCasualties"/>). False (every treatment ask) ⇒ as before.</summary>
        public bool OfferStabilised { get; set; }

        [ThreadStatic] private static List<Vector3>? t_fires;   // ⭐ R-220 — per thread, reused, never a shared static

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            if (!repo.IsComponentTypeRegistered<Health>() || !repo.IsComponentTypeRegistered<InjuryThresholds>()) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var scene)) return -1;

            // the medic orders the answer; with no placed self the scene does
            var order = EqsContext.SelfPosition(repo, observer, sensor, out var me) ? new Vector2(me.X, me.Y) : new Vector2(scene.X, scene.Y);
            var self = EqsContext.Self(repo, observer, sensor);

            var fires = t_fires ??= new List<Vector3>();
            fires.Clear();
            FireZones.Collect(view, FireZones.NowOf(view), fires);

            double now = Fdp.Toolkit.Time.SimClock.NowOf(view);
            float limit = sensor.SearchRadius * sensor.SearchRadius;
            Span<long> keys = stackalloc long[candidates.Length];   // (tier, distance) packed, ascending
            int count = 0;

            foreach (var e in repo.Query().With<Health>().With<InjuryThresholds>().With<SimTransform>().Build())
            {
                if (e == self || Fdp.Toolkit.Animals.Animals.IsAnimal(repo, e)) continue;   // ⭐ CE-13379 — a shot animal is no casualty (📐 s6-buffalo: the officer's partner carried the buffalo to the ambulance point)
                ref readonly var health = ref repo.GetComponentRO<Health>(e);
                var state = Injury.StateOf(repo, e, in health);
                // ⛔ the dead are passed by; a man who is Ok is no casualty
                // ⭐⭐ CE-13354 (R-4462; 🔒 user: "i think they should be taken to hospital for simplicity") — THE DEAD ARE OFFERED TOO, and the
                //   TIER in Key puts them LAST, so a medic reaches a body only once no living casualty is left. ⛔ No phase and no second
                //   generator: the ordering alone is "after the living". ⚠ Was: Incapacitated or Wounded only (the dead "stay for police", C4).
                if (state != InjuryState.Incapacitated && state != InjuryState.Wounded && state != InjuryState.Dead) continue;
                // ⛔⛔ CE-14042 — another medic is already on his way to him: the next man has nobody. (The claim lives on the CLAIMER,
                //   so this reads the medics, not the casualties — the CoverClaim pattern.)
                if (ClaimedByAnother(repo, self, e, now)) continue;
                // ⭐⭐ CE-13435 — a man another is CARRYING is in hands already: no medic kneels to him on the way (📐 ir-incident-medics, --verify: the medic
                //   knelt as the policeman lifted the P1, rose 0.25 s later and followed him to the CCS). ⭐ A man SEATED in a vehicle is still offered (CE-13364)
                if (CarriedByAnother(repo, self, e)) continue;
                // ⛔ someone has already stabilised him — the next man has not
                if (!OfferStabilised && repo.IsComponentTypeRegistered<EffectState>() && repo.HasComponent<EffectState>(e)
                    && repo.GetComponentRO<EffectState>(e).Stabilised != 0) continue;

                var at = repo.GetComponentRO<SimTransform>(e).Position;
                if ((at.X - scene.X) * (at.X - scene.X) + (at.Y - scene.Y) * (at.Y - scene.Y) > limit) continue;
                // ⛔ not one a medic would have to kneel beside a fire to reach
                if (fires.Count > 0 && FireZones.Inside(fires, at.X, at.Y, FireMarginMetres)) continue;

                long key = Key(state, Vector2.Distance(new Vector2(at.X, at.Y), order));
                if (count == candidates.Length && key >= keys[count - 1]) continue;

                int i = count < candidates.Length ? count++ : count - 1;
                while (i > 0 && keys[i - 1] > key) { keys[i] = keys[i - 1]; candidates[i] = candidates[i - 1]; i--; }
                keys[i] = key;
                candidates[i] = new EqsResult { EntityId = (long)e.PackedValue, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z };
            }
            return count;
        }

        /// <summary>⛔ <c>CE-14042</c> — is another medic already coming for this man? A live claim on ANY other entity takes him out of
        /// the answer, so the second medic goes to the next casualty instead of doubling up.</summary>
        private static bool ClaimedByAnother(EntityRepository repo, Entity self, Entity casualty, double now)
        {
            if (!repo.IsComponentTypeRegistered<CasualtyClaim>()) return false;
            long want = (long)casualty.PackedValue;
            foreach (var medic in repo.Query().With<CasualtyClaim>().Build())
            {
                if (medic == self) continue;   // ⭐ my own claim never hides my own man from me
                ref readonly var claim = ref repo.GetComponentRO<CasualtyClaim>(medic);
                if (claim.Casualty == want && claim.Until > now) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13435</c> — is another PERSON carrying (or dragging) this man? ⭐ The carrier's seat is the embark tag's carrier being a person
        /// (<see cref="Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier"/>), the one rule every carry reader uses; a vehicle's seat is not a carry.</summary>
        public static bool CarriedByAnother(EntityRepository repo, Entity self, Entity casualty)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() || !repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(casualty)) return false;
            var carrier = repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(casualty).VehicleEntity;
            return !carrier.IsNull && carrier != self && repo.IsAlive(carrier) && Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(repo, carrier);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13435</c> — has another medic the BETTER claim on the man I hold? Two medics who ask in the SAME tick (an ambulance's crew getting out
        /// together) both read the tick-start world — neither sees the other's claim — and both take the nearest man, and each one's claim never hides him
        /// from himself. ⭐ The tie is broken the same way on every thread: the OLDER claim keeps him; claims made in the same tick, the lower entity index.
        /// The loser drops him and asks again; the winner's claim then hides him. 📐 ir-incident-medics: both of one ambulance's crew held the same P1.
        /// </summary>
        public static bool OutrankedOn(EntityRepository repo, Entity self, Entity casualty, double now)
        {
            if (!repo.IsComponentTypeRegistered<CasualtyClaim>() || !repo.HasComponent<CasualtyClaim>(self)) return false;
            ref readonly var mine = ref repo.GetComponentRO<CasualtyClaim>(self);
            long want = (long)casualty.PackedValue;
            if (mine.Casualty != want) return false;
            foreach (var medic in repo.Query().With<CasualtyClaim>().Build())
            {
                if (medic == self) continue;
                ref readonly var claim = ref repo.GetComponentRO<CasualtyClaim>(medic);
                if (claim.Casualty != want || claim.Until <= now) continue;
                if (claim.Since < mine.Since || claim.Since == mine.Since && medic.Index < self.Index) return true;
            }
            return false;
        }

        /// <summary>⭐ The triage order in one comparable number: the TIER dominates (incapacitated, then wounded, then ⭐ <c>CE-13354</c> the DEAD), distance breaks the tie.</summary>
        internal static long Key(InjuryState state, float metres)
        {
            // ⭐ CE-13354 — 0 incapacitated · 1 wounded · 2 DEAD: the body is carried only when nothing living is waiting.
            long tier = state == InjuryState.Incapacitated ? 0L : state == InjuryState.Dead ? 2L : 1L;
            long near = (long)MathF.Round(MathF.Max(0f, metres) * 100f);   // cm, so the order is exact and has no float ties
            return (tier << 40) | Math.Min(near, (1L << 40) - 1);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13329</c> (MD-2) — THE CASUALTIES AT A SCENE, triaged: the incapacitated first, then the wounded, each nearest the medic
    /// first; the dead, the already stabilised and anyone beside a fire left out. Entity results; the scene is context slot 1.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindCasualties
    {
        public const string AssetId = "6b2d41af-9c05-4a7e-8d31-70e2b4133290";
        public const uint BlueprintId = 0x21A8F2CBu;   // EqsTemplateRegistry.BlueprintIdOf(AssetId)

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new CasualtiesGenerator { AnchorSlot = 1 },
            MaxCandidates = 16,
        };
    }

    /// <summary>
    /// ⭐ <c>CE-18125</c> — THE POLICE'S FIRST AID: the treatment ask's men, beside a fire too; only those IN it (<see cref="FireEdgeMetres"/> of its edge) are left to the firefighters (C3, R-4466).
    /// 📐 <c>lc-showcase-square</c>: with the medics' 15 m of a burning market hall (one fire, 14 m across its half) two men 8 m from it were never offered and bled out.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindCasualtiesToFetch
    {
        public const string AssetId = "6b2d41af-9c05-4a7e-8d31-70e2b4181250";
        public const uint BlueprintId = 0xAE5D7412u;   // EqsTemplateRegistry.BlueprintIdOf(AssetId)

        /// <summary>A man this near the edge of a fire (m) is in it.</summary>
        public const float FireEdgeMetres = 2f;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new CasualtiesGenerator { AnchorSlot = 1, FireMarginMetres = FireEdgeMetres },
            MaxCandidates = 16,
        };
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13362</c> (📄 DESIGN_Urban_Incident_Response §21.6e; the CCS hand-over) — WHO WAITS AT THE CCS TO BE LOADED: the same generator and the same
    /// triage order (incapacitated, then wounded, the dead last; claimed and beside-a-fire left out), the STABILISED included, round context slot 1 (the CCS).
    /// 📐 Why: the treatment ask leaves the stabilised out, and a medic stretchered only the man HE had just treated ⇒ a P1 the police stabilised and carried to
    /// the CCS was never loaded. ⛔ No second generator, no second ranking.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindWaitingCasualties
    {
        public const string AssetId = "6b2d41af-9c05-4a7e-8d31-70e2b4133362";
        public const uint BlueprintId = 0x29A52DCCu;   // EqsTemplateRegistry.BlueprintIdOf(AssetId)

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new CasualtiesGenerator { AnchorSlot = 1, OfferStabilised = true },
            MaxCandidates = 8,
        };
    }
}
