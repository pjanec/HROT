using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13446</c> B-2 — one household's trip, authored on the planner: at <see cref="At"/> (minute of the day) a household car is made at <see cref="From"/> facing
    /// <see cref="Heading"/> (inside its garage, or in a hidden place) and goes to <see cref="To"/> (into a garage, or parked where nobody sees it).</summary>
    public struct HouseholdTripDto
    {
        /// <summary>The minute of the day it sets off (07:40 = 460); negative = no trip in this row.</summary>
        [JsonPropertyName("at")] public int At;
        [JsonPropertyName("from")] public Vector3 From;
        /// <summary>Degrees, the map's heading (0 = north, clockwise).</summary>
        [JsonPropertyName("heading")] public float Heading;
        [JsonPropertyName("to")] public Vector3 To;
        /// <summary>What it does there: "garage" (in, the door shut, put away) or "hidden" (parked where nobody sees it, then gone).</summary>
        [JsonPropertyName("end")] public string? End;
    }

    /// <summary>⭐ <c>CE-13446</c> — the authored contract of <c>HouseholdPlanner</c>: up to four households' trips (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.5).</summary>
    [ParamsDto]
    public struct HouseholdPlannerParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HouseholdPlanner;

        [JsonPropertyName("trip0")] public HouseholdTripDto Trip0;
        [JsonPropertyName("trip1")] public HouseholdTripDto Trip1;
        [JsonPropertyName("trip2")] public HouseholdTripDto Trip2;
        [JsonPropertyName("trip3")] public HouseholdTripDto Trip3;
    }
}
