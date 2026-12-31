using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐⭐ <c>CE-13381</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §12) — the authored contract of <c>StreetRobbery</c>.</summary>
    [ParamsDto]
    public struct StreetRobberyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.StreetRobbery;

        /// <summary>Whom he robs.</summary>
        [JsonPropertyName("victim")]
        public Fdp.Toolkit.Replication.EntityLink Victim;

        /// <summary>Where he runs to and hides with the bag: local metres (<c>[x, y, z]</c>) or an entity.</summary>
        [JsonPropertyName("escape")]
        public Fdp.Toolkit.Replication.PointLink Escape;
    }
}
