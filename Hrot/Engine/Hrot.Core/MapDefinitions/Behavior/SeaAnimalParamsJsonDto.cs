using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13481</c> (docs/designs/animals/DESIGN_Sea_Animals.md §4) — the authored contract of <c>SeaAnimalHsm</c>: what an animal in the water does and how readily. Started by its TKB type's default it carries none of it; every
    /// zero field keeps the brain's default.</summary>
    [ParamsDto]
    public struct SeaAnimalParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.SeaAnimalHsm;

        /// <summary>How far from home (where it was placed) its way takes it (m). Default 120.</summary>
        [JsonPropertyName("RangeM")]
        public float RangeM;

        /// <summary>Its speed while it travels (m/s). Default: a dolphin 4, a shark 1.8.</summary>
        [JsonPropertyName("TravelSpeed")]
        public float TravelSpeed;

        /// <summary>How far off it notices a boat or a swimmer (m). Default 70.</summary>
        [JsonPropertyName("NoticeM")]
        public float NoticeM;

        /// <summary>A shark: the chance (0…1) that it goes for a swimmer it notices, drawn once a minute. Default 0.5; below 0 = never.</summary>
        [JsonPropertyName("AttackChance")]
        public float AttackChance;

        /// <summary>A dolphin: 1 = it swims quietly instead of leaping its way along.</summary>
        [JsonPropertyName("Quiet")]
        public byte Quiet;
    }
}
