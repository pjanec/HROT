using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13385</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — the contract of <c>TrafficStopTalk</c>: the officer's half of a
    /// traffic stop, sent by his patrol car once the stopped car stands at the kerb and his car behind it.
    /// </summary>
    [ParamsDto]
    public struct TrafficStopTalkParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TrafficStopTalk;

        /// <summary>The car he stopped (an entity).</summary>
        [JsonPropertyName("car")]
        public Fdp.Toolkit.Replication.EntityLink Car;

        /// <summary>His own patrol car, which he goes back to (and seats an arrested driver in).</summary>
        [JsonPropertyName("patrol")]
        public Fdp.Toolkit.Replication.EntityLink Patrol;

        /// <summary>What the patrol saw: 1 speeding (a ticket), 2 swerving (a drunk driver: arrested).</summary>
        [JsonPropertyName("offence")]
        public int Offence;

        /// <summary>The direction of the stopped car's road (unit, world): he walks up along it, from behind. Zero ⇒ the car's own heading.</summary>
        [JsonPropertyName("wayX")] public float WayX;
        [JsonPropertyName("wayY")] public float WayY;
    }
}
