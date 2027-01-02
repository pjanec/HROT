using System.Text.Json.Serialization;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Toolkit.Replication;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — the authored contract of the library
    /// <c>CityPatrol</c>: how big the car's district is, and how fast he cruises it.
    /// </summary>
    [ParamsDto]
    public struct CityPatrolParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CityPatrol;

        /// <summary>His district: this far round the place he came on duty (m); 0 ⇒ 400 (SD-13, the whole of `living-town`).</summary>
        [JsonPropertyName("PatrolRadiusMetres")]
        public float PatrolRadiusMetres;

        /// <summary>Cruising speed (m/s); 0 ⇒ the type's own.</summary>
        [JsonPropertyName("Speed")]
        public float Speed;

        /// <summary>⭐ <c>CE-13482</c> — he stands PARKED where he is and watches the road (a speed trap): he still stops whom he sees and still answers calls; false ⇒ he drives his beat.</summary>
        [JsonPropertyName("Parked")]
        public bool Parked;
    }
}
