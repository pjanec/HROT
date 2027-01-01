using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13445</c> Q4 — the authored contract of <c>ReserveBay</c>: ask the muscle for a bay in an open lot (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4).</summary>
    [ParamsDto]
    public struct ReserveBayParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ReserveBay;

        /// <summary>The open lot, by its index in the terrain's open lots (<c>OpenLots.Of</c>, the same on every node).</summary>
        [JsonPropertyName("lot")]
        public int Lot;
    }
}
