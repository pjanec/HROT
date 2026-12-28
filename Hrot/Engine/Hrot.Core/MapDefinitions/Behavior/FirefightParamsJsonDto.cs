using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.6) — the contract of a fire engine's <c>Firefight</c>: drive to a point
    /// <see cref="StandOffMetres"/> short of <see cref="Target"/>, put the crew out, give each man <c>Extinguish</c> on the house, and play the roof monitor on its fire.</summary>
    [ParamsDto]
    public struct FirefightParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Firefight;

        /// <summary>The burning house (world m).</summary>
        [JsonPropertyName("Target")]
        public Fdp.Toolkit.Replication.PointLink Target;

        /// <summary>How far short of the house the engine stops (m); 0 ⇒ 25.</summary>
        [JsonPropertyName("StandOffMetres")]
        public float StandOffMetres;

        /// <summary>The fires this near the target are the crew's (m); 0 ⇒ 25.</summary>
        [JsonPropertyName("SearchMetres")]
        public float SearchMetres;

        /// <summary>How long the job lasts at most (s); 0 ⇒ 900.</summary>
        [JsonPropertyName("Seconds")]
        public float Seconds;
    }
}
