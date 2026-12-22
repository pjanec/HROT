using System.Text.Json.Serialization;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13149</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §7, §11e I) — the authored contract of <c>BoatDuel</c>: fight one enemy boat from a boat.</summary>
    [ParamsDto]
    public struct BoatDuelParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BoatDuel;

        /// <summary>The enemy boat.</summary>
        [JsonPropertyName("target")]
        public EntityLink Target;

        /// <summary>The range band it holds (m); 0 ⇒ 600 and 900 — where two boats with heavy machine guns hurt each other (§7).</summary>
        [JsonPropertyName("nearM")]
        public float NearM;
        [JsonPropertyName("farM")]
        public float FarM;
    }
}
