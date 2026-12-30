using System.Text.Json.Serialization;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Toolkit.Replication;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13318</c> (Living City S5 row 2, PD-3; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.4) — the authored contract of the
    /// library <c>StretcherToVehicle</c>: walk to <see cref="Casualty"/>, take him, carry him to <see cref="Vehicle"/>, seat him in it and board it.
    /// <para>⚠ It exists because <c>LoadCasualty</c> alone CANNOT be ordered to a bearer who is not already carrying — its own node says
    /// <i>"carrying nobody to begin with = Success at once"</i> — so the stretcher party had no single orderable behaviour.</para>
    /// </summary>
    [ParamsDto]
    public struct StretcherToVehicleParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.StretcherToVehicle;

        /// <summary>The man who is down.</summary>
        [JsonPropertyName("casualty")]
        public EntityLink Casualty;

        /// <summary>The vehicle (or aircraft) to seat him in and board.</summary>
        [JsonPropertyName("vehicle")]
        [MapPickableEntity("vehicles")]   // ⭐ CE-6700
        public EntityLink Vehicle;

        /// <summary>DRAG him instead of carrying. ⭐ Default (false) is CARRIED — a stretcher party lifts; dragging is for a man under fire.</summary>
        [JsonPropertyName("drag")]
        public bool Drag;

        /// <summary>Walking speed (m/s); 0 ⇒ the carry default.</summary>
        [JsonPropertyName("speed")]
        public float Speed;
    }
}
