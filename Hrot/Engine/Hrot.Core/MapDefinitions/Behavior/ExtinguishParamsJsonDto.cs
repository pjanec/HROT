using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6) — the contract of a firefighter's <c>Extinguish</c>: put the fires
    /// within <see cref="SearchMetres"/> of <see cref="Target"/> out, room by room, from a stand where his hose's water lands inside each room (the <c>FindHoseStand</c> ask).</summary>
    [ParamsDto]
    public struct ExtinguishParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Extinguish;

        /// <summary>The burning house (world m).</summary>
        [JsonPropertyName("Target")]
        public Fdp.Toolkit.Replication.PointLink Target;

        /// <summary>The fires this near the target are his (m); 0 ⇒ 25.</summary>
        [JsonPropertyName("SearchMetres")]
        public float SearchMetres;

        /// <summary>How long he works at most (s); 0 ⇒ 900.</summary>
        [JsonPropertyName("Seconds")]
        public float Seconds;

        /// <summary>The mount that throws water (his hand line); default 0.</summary>
        [JsonPropertyName("Mount")]
        public byte Mount;
    }
}
