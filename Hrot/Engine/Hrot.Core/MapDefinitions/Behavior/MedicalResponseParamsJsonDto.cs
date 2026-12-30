using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13329</c> (MD-2; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6) — the authored contract of
    /// <c>MedicalResponse</c>: a paramedic works an incident, treating its casualties worst-first. A zero keeps its default.
    /// </summary>
    [ParamsDto]   // CE-3185 (R-2000): a params DTO, listed by the one registry with its origin
    public struct MedicalResponseParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.MedicalResponse;

        /// <summary>How far round the scene he looks for casualties (m); 0 = 120.</summary>
        [JsonPropertyName("search")]
        public float Search;

        /// <summary>How long he kneels over each man before stabilising him (s); 0 = the treatment step's own default.</summary>
        [JsonPropertyName("treatSeconds")]
        public float TreatSeconds;

        /// <summary>⭐ <c>S0</c> item 5 — WHERE the incident is: local metres (<c>[x, y, z]</c>) or an entity (<c>"@Key"</c>).
        /// Unset ⇒ where he stands when the behaviour starts.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;

        /// <summary>⭐ <c>CE-13355</c> (§21.8, §2 <i>"stretcher to the ambulance"</i>) — HIS OWN vehicle (an entity, <c>"@Key"</c>): set ⇒ the first man he
        /// treats while it carries no casualty yet he stretchers to it himself (<c>StretcherToVehicle</c>'s three nodes) and boards it — the dispatch HQ
        /// sets it for an ambulance's crew. Unset ⇒ he only treats, as before.</summary>
        [JsonPropertyName("vehicle")]
        public Fdp.Toolkit.Replication.EntityLink Vehicle;

        /// <summary>⭐ <c>CE-13362</c> — the incident's casualty clearing station: with a <see cref="Vehicle"/>, the men WAITING there (the police carried them, the
        /// walking wounded went there) are loaded first — the stabilised too, after a short re-check. Unset ⇒ as before.</summary>
        [JsonPropertyName("ccs")]
        public Fdp.Toolkit.Replication.PointLink Ccs;
    }
}
