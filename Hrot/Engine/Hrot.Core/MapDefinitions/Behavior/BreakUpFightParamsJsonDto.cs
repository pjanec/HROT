using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13378</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §12) — the authored contract of <c>BreakUpFight</c>.</summary>
    [ParamsDto]
    public struct BreakUpFightParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BreakUpFight;

        /// <summary>His police car (an entity): he goes back to it, with the man he arrests.</summary>
        [JsonPropertyName("vehicle")]
        public Fdp.Toolkit.Replication.EntityLink Vehicle;

        /// <summary>Where the fight was reported.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;
    }
}
