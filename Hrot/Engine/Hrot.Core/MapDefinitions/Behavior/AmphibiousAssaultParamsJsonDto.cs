using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13112</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.11) — the authored contract of <c>AmphibiousAssault</c>: the beach point of the lane the boats
    /// run in on (<see cref="Lane"/>, world m), and how long (s) the landing may take before it fails (<see cref="GiveUpSeconds"/>, 0 ⇒ 600).
    /// </summary>
    [ParamsDto]
    public struct AmphibiousAssaultParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AmphibiousAssault;

        [JsonPropertyName("Lane")]
        public WorldPoint Lane;   // ⭐ CE-15011 — a map POINT: the form offers Pick Map (was three bare numbers)

        [JsonPropertyName("GiveUpSeconds")]
        public float GiveUpSeconds;
    }

    /// <summary>⭐ <c>CE-13111</c> (W&amp;B §10.11) — the contract of a wave's <c>BoatWave</c> (given by the ship, never authored): the lane's beach point and the ship's launch point.</summary>
    [ParamsDto]
    public struct BoatWaveParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BoatWave;

        [JsonPropertyName("Lane")]
        public Vector3 Lane;

        [JsonPropertyName("Home")]
        public Vector3 Home;
    }

    /// <summary>⭐ <c>CE-13157</c> (Airborne §10.10) — the contract of <c>CanopyTeamFlight</c>: the canopy route the team flies (its last waypoint is the landing point).</summary>
    [ParamsDto]
    public struct CanopyTeamFlightParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CanopyTeamFlight;

        [JsonPropertyName("routeEntityId")]
        public Fdp.Toolkit.Replication.EntityLink RouteEntityId;
    }
}
