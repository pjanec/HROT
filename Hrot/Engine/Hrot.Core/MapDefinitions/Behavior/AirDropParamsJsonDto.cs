using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13163</c> (docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.13) — <c>AirDrop</c>: a transport aircraft flies a drop run over a point and releases what the manifest names, in its order.</summary>
    [ParamsDto]
    public struct AirDropParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AirDrop;

        /// <summary>The middle of the drop zone.</summary>
        [JsonPropertyName("DropZone")]
        public PointLink DropZone;

        /// <summary>The compass bearing of the run-in (90 = flying east); left out = into the wind (in still air, straight from where it is).</summary>
        [JsonPropertyName("RunInDeg")]
        public float? RunInDeg;

        /// <summary>Height above the drop zone (m; 0 = 400) · speed on the run (m/s; 0 = 1.35 × its stall).</summary>
        [JsonPropertyName("Height")]
        public float Height;
        [JsonPropertyName("Speed")]
        public float Speed;

        /// <summary>Between two loads (s; 0 = 1) · between the last vehicle and the first man (s; 0 = 8): he must not meet its opening canopies.</summary>
        [JsonPropertyName("GapSeconds")]
        public float GapSeconds;
        [JsonPropertyName("MenAfterSeconds")]
        public float MenAfterSeconds;

        /// <summary>What it drops, in order (at most 8): rigged vehicles in its hold, men, or units — a unit is its men who are aboard.</summary>
        [JsonPropertyName("Manifest")]
        public EntityLink[]? Manifest;
    }
}
