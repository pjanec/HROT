using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13445</c> Q4 — the authored contract of <c>ParkInLot</c>: reserve a bay in open lot <see cref="Lot"/> (its index in the terrain's open lots), then drive to <see cref="To"/>
    /// (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4).</summary>
    [ParamsDto]
    public struct ParkInLotParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ParkInLot;

        [JsonPropertyName("lot")]
        public int Lot;

        /// <summary>Where to drive once the bay is granted (the lot).</summary>
        [JsonPropertyName("to")]
        public Vector3 To;

        [JsonPropertyName("speed")]
        public float Speed;
    }
}
