using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — the authored contract of <c>CloseLane</c>, run by a police GROUP: the stretch of lane it closes.</summary>
    [ParamsDto]
    public struct CloseLaneParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CloseLane;

        /// <summary>Where the closed stretch begins and ends, on the closed lane's centre line, in its driving direction (world m).</summary>
        [JsonPropertyName("from")]
        public Vector3 From;
        [JsonPropertyName("to")]
        public Vector3 To;

        /// <summary>How far to the left of its lane a waved car drives (m): the oncoming lane; 0 = 3.5.</summary>
        [JsonPropertyName("shift")]
        public float Shift;

        /// <summary>How long one side passes before the other gets its turn (s); 0 = 20.</summary>
        [JsonPropertyName("turnSeconds")]
        public float TurnSeconds;

        /// <summary>How long nobody is let in between two turns, so the stretch empties (s); 0 = 8.</summary>
        [JsonPropertyName("clearSeconds")]
        public float ClearSeconds;
    }

    /// <summary>⭐ <c>CE-13364</c> — the authored contract of <c>DirectTraffic</c>, run by one officer.</summary>
    [ParamsDto]
    public struct DirectTrafficParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.DirectTraffic;

        /// <summary>Where he stands, and what he looks at (world m).</summary>
        [JsonPropertyName("post")]
        public Vector3 Post;
        [JsonPropertyName("look")]
        public Vector3 Look;

        /// <summary>The group that closed the lane: whose turn it is is read from it.</summary>
        [JsonPropertyName("group")]
        public EntityLink Group;

        /// <summary>1 = he works the closed lane's side, 2 = the oncoming side.</summary>
        [JsonPropertyName("side")]
        public byte Side;
    }
}
