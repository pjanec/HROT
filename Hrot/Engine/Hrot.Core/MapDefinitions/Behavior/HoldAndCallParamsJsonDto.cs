using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D10) — the authored contract of <c>HoldAndCall</c>.</summary>
    [ParamsDto]
    public struct HoldAndCallParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HoldAndCall;

        /// <summary>The man to hold (an entity).</summary>
        [JsonPropertyName("suspect")]
        public Fdp.Toolkit.Replication.EntityLink Suspect;
    }
}
