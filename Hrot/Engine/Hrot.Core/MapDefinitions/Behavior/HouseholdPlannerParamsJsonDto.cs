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
        /// <summary>⭐ CE-13446 (pl-rush-hour ⑤) — with <c>"end": "lot"</c>: the open lot (its index); the planner holds a bay there for the trip BEFORE the car is made.</summary>
        [JsonPropertyName("lot")] public int Lot;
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
        [JsonPropertyName("trip4")] public HouseholdTripDto Trip4;
        [JsonPropertyName("trip5")] public HouseholdTripDto Trip5;
        [JsonPropertyName("trip6")] public HouseholdTripDto Trip6;
        [JsonPropertyName("trip7")] public HouseholdTripDto Trip7;

        /// <summary>⭐ CE-13446 (pl-rush-hour) — PACED: trips per hour at the hourly weight 1 (the scenario's ONE profile, <c>TrafficDemand.Hourly</c> — B-1). &gt; 0 ⇒ the rows are HOUSEHOLDS
        /// (their <c>at</c> ignored): when a trip is due, one household at home is drawn and its car goes; 0 ⇒ each row goes at its own minute.</summary>
        [JsonPropertyName("rate")] public float Rate;
        /// <summary>⭐ the most household cars ours at once (made, not yet SUMO's, or back and on their last leg) — PL-6's cap; 0 = no cap.</summary>
        [JsonPropertyName("cap")] public int Cap;
        /// <summary>⭐ the seed of the draws (the same seed, the same trips).</summary>
        [JsonPropertyName("seed")] public uint Seed;
    }
}
