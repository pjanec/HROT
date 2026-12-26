using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Motion;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10) — the authored contract of <c>SetDepth</c>: the submarine's standing depth rule from now on. Done at once; the
    /// submarine goes there while it does its next task.</summary>
    [ParamsDto]
    public struct SetDepthParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.SetDepth;

        /// <summary>Auto (its crew decides: dive from an enemy, look, surface), Surface, Periscope or Deep.</summary>
        [JsonPropertyName("Depth")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public DiveStanding Depth;
    }
}
