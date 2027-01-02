using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13465</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — the authored contract of <c>AnimalHuntFromAir</c>.</summary>
    [ParamsDto]
    public struct AnimalHuntFromAirParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AnimalHuntFromAir;

        /// <summary>Where the animal was last reported.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;
    }
}
