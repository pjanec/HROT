using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat.Translators
{
    /// <summary>
    /// ⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16 B3-2) — a prop type with a scoring face (<see cref="ScoringFaceDto"/>, or the <see cref="ArcheryTargetDto"/> shorthand) gets the
    /// <see cref="ScoringTarget"/> tag at creation, on every node that spawns it: the faces <c>AimedShotSystem</c> searches for a round's start line — so the system costs nothing where no face exists.
    /// </summary>
    public sealed class ScoringTargetTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors()
        {
            yield return typeof(ScoringFaceDto);
            yield return typeof(ArcheryTargetDto);
        }

        public IEnumerable<Type> GetProducedComponents() { yield return typeof(ScoringTarget); }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<ScoringFaceDto>() == null && template.GetDescriptor<ArcheryTargetDto>() == null) return;
            if (repo.IsComponentTypeRegistered<ScoringTarget>() && !repo.HasComponent<ScoringTarget>(entity)) repo.AddComponent(entity, new ScoringTarget());
        }
    }
}
