using System.Text.Json.Serialization;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Toolkit.Replication;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13374</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — the authored contract of <c>LadderRescue</c>: fetch <see cref="Casualty"/> from an upper storey over a
    /// ladder and bring him to (<see cref="X"/>, <see cref="Y"/>).
    /// </summary>
    [ParamsDto]
    [PointFields]
    public struct LadderRescueParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.LadderRescue;

        /// <summary>The man who is down upstairs.</summary>
        [JsonPropertyName("casualty")]
        public EntityLink Casualty;

        /// <summary>Where to bring him (world X, m).</summary>
        [JsonPropertyName("x")]
        public float X;

        /// <summary>Where to bring him (world Y, m).</summary>
        [JsonPropertyName("y")]
        public float Y;
    }
}
