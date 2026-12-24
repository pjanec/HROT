using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-19004</c> — how a display flight stands: a V behind the leader · side by side · one behind the other · all to the leader's right rear · a diamond · each by itself.</summary>
    public enum DisplayFormation : byte { Vic = 0, Abreast = 1, Trail = 2, EchelonRight = 3, Diamond = 4, Alone = 5 }

    /// <summary>⭐ <c>CE-19004</c> (docs/designs/air-show/DESIGN_Air_Show.md §2) — <c>AirDisplay</c>, one item of an air show: a FLIGHT of aircraft flies a route's figures in formation, or each its own route, all starting at the same second.</summary>
    [ParamsDto]
    public struct AirDisplayParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AirDisplay;

        /// <summary>One route: all fly it in formation. Several: aircraft 1 flies the first, 2 the second… (at most 8), each still in its place beside that line unless the formation is <c>Alone</c>.</summary>
        [JsonPropertyName("Routes")]
        public EntityLink[]? Routes;

        [JsonPropertyName("Formation")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public DisplayFormation Formation;

        /// <summary>Between two neighbours, sideways and back (m); 0 = 16.</summary>
        [JsonPropertyName("Spacing")]
        public float Spacing;

        /// <summary>At least this long from the order to the first waypoint (s); 0 = as soon as all can be there.</summary>
        [JsonPropertyName("LeadSeconds")]
        public float LeadSeconds;
    }

    /// <summary>⭐ <c>CE-19004</c> — <c>FlyDisplay</c>, what a flight's leader orders each aircraft: this route, this place beside it, its first waypoint at this second.</summary>
    [ParamsDto]
    public struct FlyDisplayParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.FlyDisplay;

        [JsonPropertyName("Route")]
        public EntityLink Route;

        /// <summary>Its place: behind the leader along the line, to the left and above (m).</summary>
        [JsonPropertyName("Back")]
        public float Back;
        [JsonPropertyName("Left")]
        public float Left;
        [JsonPropertyName("Up")]
        public float Up;

        /// <summary>Sim time (s) the leader is at the first waypoint; 0 = at once.</summary>
        [JsonPropertyName("StartAt")]
        public double StartAt;

        /// <summary>Metres higher while it joins, another for each aircraft.</summary>
        [JsonPropertyName("JoinUp")]
        public float JoinUp;
    }
}
