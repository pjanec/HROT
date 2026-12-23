using System.Text.Json.Serialization;
using Fdp.Toolkit.Replication;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-7024</c> (City Battle §6, §11 C-1c) — the authored contract of a company's <c>CompanyDefend</c>: hold a line through
    /// <see cref="Position"/> facing <see cref="Threat"/> — one block (<c>PlatoonDefend</c>) per line platoon spread over
    /// <see cref="Frontage"/>, the last platoon (of three or more) the reserve behind; when half the blocks fail the company falls back
    /// <see cref="Depth"/> metres to the next line. A zero field keeps its default.
    /// </summary>
    [ParamsDto]
    public struct CompanyDefendParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CompanyDefend;

        /// <summary>The line's middle (sim metres).</summary>
        [JsonPropertyName("Position")]
        public PointLink Position;

        /// <summary>Where the enemy comes from (sim metres); zero = north of <see cref="Position"/>.</summary>
        [JsonPropertyName("Threat")]
        public PointLink Threat;

        /// <summary>Accepted — unused at this echelon (agg-behaviors R-8300: the Defend order's neutral DTO).</summary>
        [JsonPropertyName("SearchRadius")]
        public float SearchRadius;

        /// <summary>Accepted — unused at this echelon (agg-behaviors R-8300: the Defend order's neutral DTO).</summary>
        [JsonPropertyName("Left")]
        public Fdp.Core.Bearing Left;

        /// <summary>Accepted — unused at this echelon (agg-behaviors R-8300: the Defend order's neutral DTO).</summary>
        [JsonPropertyName("Right")]
        public Fdp.Core.Bearing Right;

        /// <summary>Accepted — unused at this echelon (the Defend order's neutral DTO since <c>CE-2585</c>: the sector's range band, read by <c>SquadDefend</c> /
        /// <c>PlatoonDefend</c>). ⛔ Before, the company REFUSED a Defend carrying a range (R-8300's rail red since `d6edd7d65c`).</summary>
        [JsonPropertyName("MaxRange")]
        public float MaxRange;

        /// <summary>Accepted — unused at this echelon (agg-behaviors R-8300: the Defend order's neutral DTO).</summary>
        [JsonPropertyName("FallBackTo")]
        public PointLink FallBackTo;

        /// <summary>The line's width (m); 0 = 300.</summary>
        [JsonPropertyName("Frontage")]
        public float Frontage;

        /// <summary>How far behind the line the company falls back, and the reserve stands at half of it (m); 0 = 250.</summary>
        [JsonPropertyName("Depth")]
        public float Depth;

        /// <summary>The platoons' asked speed (m/s); 0 = their own.</summary>
        [JsonPropertyName("Speed")]
        public float Speed;

        /// <summary>⭐ <c>CE-7007</c> (active defence) — handed down to every platoon and squad: shoot and move between posts (s); 0 = 25, a
        /// negative value = off.</summary>
        [JsonPropertyName("ShootAndMoveSeconds")]
        public float ShootAndMoveSeconds;

        /// <summary>Accepted — unused at this echelon (<c>CE-8327</c>: the Defend order's neutral DTO; only <c>SquadDefend</c> reads it).</summary>
        [JsonPropertyName("InPlace")]
        public bool InPlace;
    }
}
