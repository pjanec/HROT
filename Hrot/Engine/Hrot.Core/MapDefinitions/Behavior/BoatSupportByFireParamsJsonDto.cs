using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13120</c> / <c>CE-13121</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-7 / SR-8) — the contract of a gunboat's <c>BoatSupportByFire</c>:
    /// lie at a station on water that sees <see cref="Target"/> (300–1 000 m off it), its gunners firing on what they see; a new station every minute or when fired on.</summary>
    [ParamsDto]
    public struct BoatSupportByFireParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BoatSupportByFire;

        /// <summary>The point to support with fire (world m).</summary>
        [JsonPropertyName("Target")]
        public Vector3 Target;

        /// <summary>How long it supports (s); 0 ⇒ 120.</summary>
        [JsonPropertyName("Seconds")]
        public float Seconds;

        /// <summary>Its speed to a station (m/s); 0 ⇒ the boat's own top speed.</summary>
        [JsonPropertyName("Speed")]
        public float Speed;
    }
}
