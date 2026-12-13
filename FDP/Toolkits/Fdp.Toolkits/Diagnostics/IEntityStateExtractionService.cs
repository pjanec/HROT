using System.Collections.Generic;

namespace Fdp.Toolkit.Diagnostics
{
    /// <summary>
    /// Component data extracted from a single entity, keyed by component type name.
    /// </summary>
    public sealed class EntityStateDumpDto
    {
        public int[] EntityId { get; init; } = System.Array.Empty<int>();
        public int NetworkId { get; init; }

        /// <summary>
        /// Component data, keyed by component type short name.
        /// Values are the raw component structs/classes from the repository.
        /// </summary>
        public Dictionary<string, object> Components { get; init; } = new();

        /// <summary>⭐ <c>CE-4966</c> (LC-40) — why this entity's full dump failed (a translator met a component it expects missing — measured: <i>"Entity(7, v1)
        /// missing MissionPlanQueue"</i> after CE-4963's undo), or null. The entity is still listed, with what the plain reflection path could read, so ONE broken
        /// entity never fails a whole list.</summary>
        public string? Error { get; init; }
    }

    /// <summary>
    /// Headless service that extracts entity state from the ECS world for diagnostic/dump purposes.
    /// Does not touch any ImGui or Presentation code.
    /// </summary>
    public interface IEntityStateExtractionService
    {
        /// <summary>
        /// Extracts component data for all network-identifiable entities, optionally filtered by
        /// a set of network IDs.
        /// </summary>
        /// <param name="networkIds">
        /// When non-null, only entities whose <c>NetworkIdentity.Value</c> is in this list are
        /// included.  When null, all entities with a NetworkIdentity are included.
        /// </param>
        IReadOnlyList<EntityStateDumpDto> ExtractEntities(IReadOnlyList<long>? networkIds = null);
    }
}
