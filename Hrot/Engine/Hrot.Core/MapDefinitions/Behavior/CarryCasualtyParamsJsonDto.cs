using System.Text.Json.Serialization;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Toolkit.Replication;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-2152</c> C-b (📄 docs/DESIGN_Entity_Interactions.md §7.4.10) — the authored contract of the library <c>CarryCasualty</c>: walk to
    /// <see cref="Casualty"/>, take him (dragged unless <see cref="Carry"/>), bring him to (<see cref="X"/>, <see cref="Y"/>) and put him down.
    /// Flat JSON (orders design §1 P2); the casualty is an <see cref="EntityRef"/> (its network id), so the editor offers an entity pick.
    /// </summary>
    [ParamsDto]   // CE-3185 (R-2000): a params DTO, listed by the one registry with its origin
    [PointFields]   // ⭐ CE-18090: the form offers Pick point on map
    public struct CarryCasualtyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CarryCasualty;

        /// <summary>The man who is down.</summary>
        [JsonPropertyName("casualty")]
        public EntityLink Casualty;

        /// <summary>Where to bring him (world X, m).</summary>
        [JsonPropertyName("x")]
        public float X;

        /// <summary>Where to bring him (world Y, m).</summary>
        [JsonPropertyName("y")]
        public float Y;

        /// <summary>Carry him on the shoulder instead of dragging (faster, higher).</summary>
        [JsonPropertyName("carry")]
        public bool Carry;

        /// <summary>Walking speed (m/s), to him and back; 0 ⇒ 3 m/s. The way back is further slowed by the load (C8).</summary>
        [JsonPropertyName("speed")]
        public float Speed;

        /// <summary>⭐⭐ <c>CE-13328</c> (MD-3; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1b) — TREAT HIM FIRST: the
        /// carrier kneels beside him with <c>GestureKind.Treating</c> for this long and STABILISES him before the lift.
        /// <para>⛔ 0 = no treatment, and that is the DEFAULT on purpose: a soldier dragging a man out of fire must not kneel for ten seconds
        /// in the open. The squad MEDIC's order sets it (MD-3); every other carry is unchanged.</para></summary>
        [JsonPropertyName("treatSeconds")]
        public float TreatSeconds;

        /// <summary>⭐ <c>CE-2173</c> slice 3c (Air Operations §9j) — keep carrying him at the point (no put-down): the man stays on the
        /// carrier for what comes next (<c>SquadEmbark</c> loads a carried man). False ⇒ put him down there (the default).</summary>
        [JsonPropertyName("keep")]
        public bool Keep;
    }
}
