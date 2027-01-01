using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13445</c> ③ — the authored contract of <c>ParkHidden</c>: drive to <see cref="Spot"/>, then leave the world there if it is a hidden place
    /// (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.2).</summary>
    [ParamsDto]
    public struct ParkHiddenParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ParkHidden;

        /// <summary>The spot (terrain-local, with its height: a deck's).</summary>
        [JsonPropertyName("spot")]
        public Vector3 Spot;

        /// <summary>m/s; 0 ⇒ the mover's own.</summary>
        [JsonPropertyName("speed")]
        public float Speed;
    }
}
