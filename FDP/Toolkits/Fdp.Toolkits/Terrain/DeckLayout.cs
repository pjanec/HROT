using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3747</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md H-1, slice B1) — the TYPE names its deck layout: a building template
    /// (<c>assets/buildings/&lt;id&gt;.building.json</c>) carried as a <see cref="FramedBuilding"/> — a landing craft's well, a ferry's deck. ⛔ Never authored per scenario.
    /// </summary>
    [Fdp.Toolkit.Tkb.Attributes.TkbDescriptor("Gen.DeckLayout")]
    public record DeckLayoutDto
    {
        /// <summary>The building template id (≤ 31 characters).</summary>
        public string Template { get; init; } = "";
    }

    /// <summary>
    /// ⭐ <c>CE-3747</c> (H-1, S1) — a type with a <see cref="DeckLayoutDto"/> gets its <see cref="FramedBuilding"/> at spawn on EVERY node (a ghost too: the
    /// translators run wherever the entity is built — no wire). An authored one is kept.
    /// </summary>
    public sealed class DeckLayoutTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(DeckLayoutDto); }

        public IEnumerable<Type> GetProducedComponents() { yield return typeof(FramedBuilding); }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<DeckLayoutDto>() is not { Template.Length: > 0 } deck || !repo.IsComponentTypeRegistered<FramedBuilding>()
                || repo.HasComponent<FramedBuilding>(entity)) return;
            repo.AddComponent(entity, new FramedBuilding { Template = new FixedString32(deck.Template) });
        }
    }
}
