using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (PD-4; docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1, §22.1b) — the authored contract of
    /// <c>SecureScene</c>: the police commander rings the incident, posts a man on every road that crosses the outer ring facing OUT, fills
    /// any gap wider than <see cref="MaxGap"/>, and holds it. A zero keeps its default.
    /// </summary>
    [ParamsDto]   // CE-3185 (R-2000): a params DTO, listed by the one registry with its origin
    public struct SecureSceneParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.SecureScene;

        /// <summary>The inner ring — the hazard the cordon keeps people out of (m); 0 = 50.</summary>
        [JsonPropertyName("Inner")]
        public float Inner;

        /// <summary>The outer ring is this far beyond the inner one (IR-18) (m); 0 = 50.</summary>
        [JsonPropertyName("OuterMargin")]
        public float OuterMargin;

        /// <summary>The widest stretch of the outer ring left without a post before one is added (m); 0 = 60.</summary>
        [JsonPropertyName("MaxGap")]
        public float MaxGap;

        /// <summary>Half the arc each post faces, outward from the scene (deg); 0 = 60.</summary>
        [JsonPropertyName("ArcHalfWidth")]
        public float ArcHalfWidth;

        /// <summary>How far a posted man engages from (m), passed to <c>HoldTheLine</c>; 0 = its own default.</summary>
        [JsonPropertyName("Reach")]
        public float Reach;

        /// <summary>How far he lets himself be drawn off his post (m), passed to <c>HoldTheLine</c>; 0 = its own default.</summary>
        [JsonPropertyName("Hold")]
        public float Hold;

        /// <summary>His walk to his post (m/s); 0 = 2.5.</summary>
        [JsonPropertyName("Speed")]
        public float Speed;

        /// <summary>How near his post he must be before he is told to hold it (m); 0 = 4.</summary>
        [JsonPropertyName("PostRadius")]
        public float PostRadius;

        /// <summary>⭐ <c>S0</c> item 5 — WHERE the incident is: ONE authored place, local metres (<c>[x, y, z]</c>) or an entity
        /// (<c>"@Key"</c> / a GUID). Unset ⇒ the commander's own position when the behaviour starts.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;

        /// <summary>⭐ <c>CE-13360</c> (R-4466) — the INCIDENT police's step: while a casualty lies incapacitated inside the cordon, one man is kept off the posts to
        /// treat him and carry him to <see cref="Ccs"/>. ⛔ Only the dispatch HQ's order for its incident sets it — an authored cordon, a riot line or a patrol
        /// never starts treating on its own.</summary>
        [JsonPropertyName("firstAid")]
        public bool FirstAid;

        /// <summary>⭐ <c>CE-13360</c> — where the first aider carries a casualty: the incident's casualty clearing station.</summary>
        [JsonPropertyName("ccs")]
        public Fdp.Toolkit.Replication.PointLink Ccs;
    }
}
