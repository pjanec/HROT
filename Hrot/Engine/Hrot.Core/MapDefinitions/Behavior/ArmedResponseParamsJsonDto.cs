using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐⭐ <c>CE-13391</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — the authored contract of <c>ArmedResponse</c>.</summary>
    [ParamsDto]
    public struct ArmedResponseParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ArmedResponse;

        /// <summary>Where the shooting is: local metres (<c>[x, y, z]</c>) or an entity.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;

        /// <summary>The team has the scene once it has seen nobody to fight for this long (s); 0 = 25.</summary>
        [JsonPropertyName("quietSeconds")]
        public float QuietSeconds;
    }
}
