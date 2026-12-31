using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13379</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17) — the authored contract of <c>AnimalControl</c>.</summary>
    [ParamsDto]
    public struct AnimalControlParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AnimalControl;

        /// <summary>His police car (an entity): he goes back to it when it is over.</summary>
        [JsonPropertyName("vehicle")]
        public Fdp.Toolkit.Replication.EntityLink Vehicle;

        /// <summary>Where the animal was reported.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;
    }
}
