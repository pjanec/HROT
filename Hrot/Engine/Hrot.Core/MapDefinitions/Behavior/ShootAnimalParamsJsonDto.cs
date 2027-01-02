using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13465</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — the authored contract of <c>ShootAnimal</c>.</summary>
    [ParamsDto]
    public struct ShootAnimalParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ShootAnimal;

        /// <summary>The animal (an entity).</summary>
        [JsonPropertyName("animal")]
        public Fdp.Toolkit.Replication.EntityLink Animal;
    }
}
