using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13445</c> Q1 — the authored contract of <c>TripBySumo</c>: drive to <see cref="End"/>; on the road the car is a plain SUMO car, made ours again at the end's entrance
    /// (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q1–Q3).</summary>
    [ParamsDto]
    public struct TripBySumoParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TripBySumo;

        /// <summary>Where the trip ends (terrain-local): a garage bay, a deck, a street point.</summary>
        [JsonPropertyName("end")]
        public Vector3 End;

        /// <summary>Speed off the road (m/s); 0 ⇒ the mover's own.</summary>
        [JsonPropertyName("speed")]
        public float Speed;

        /// <summary>The network id of the brain entity that takes the car back (its planner); 0 = none.</summary>
        [JsonPropertyName("taker")]
        public int Taker;
    }
}
