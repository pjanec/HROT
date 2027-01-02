using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-13294</c> / <c>CE-13296</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.1) — the emergency services. ONE enum for a station's
    /// service (<see cref="StationDto"/>) and a vehicle's (<see cref="EmergencyServiceDto"/>): a hospital's station is <see cref="Ambulance"/>.
    /// </summary>
    public enum EmergencyService : byte { Police = 0, Fire = 1, Ambulance = 2, News = 3,
        /** ⭐ CE-13391 (Everyday Calls §15) — the police's ARMED RESPONSE vehicle: kept at a police station, sent only when a call says shots are fired; ⛔ never an ordinary patrol car (it is no Police asset to the HQ) */ ArmedResponse = 4,
        /** ⭐ CE-13444 (DESIGN_Taxi_Service.md T-3) — a TAXI station shares the station, its stock and its launch. ⛔ No incident asset, and a taxi itself is no emergency vehicle: Car_Taxi carries no
            <see cref="EmergencyServiceDto"/> (no beacon, no siren, no priority). */ Taxi = 5,
        /** ⭐ CE-13465 (Everyday Calls §17.3c H1) — the police's MARKSMAN helicopter: kept at a police station, sent for a large dangerous animal; it never watches an incident. */ Marksman = 6 }

    /// <summary>
    /// ⭐ <c>CE-13294</c> (§19.1, D-2) — a type that is a STATION: a small static post standing at its building's vehicle bay. What it holds is its
    /// <c>Gen.DroneStock</c>, where its vehicles appear is its <c>Gen.DroneHq</c> launch offsets (<see cref="BayForwardM"/> / <see cref="BayLeftM"/> = those offsets).
    /// The building it belongs to is the one whose placement <c>label</c> is the station entity's scenario <c>@Key</c> (D-3, <c>StationSites</c>).
    /// </summary>
    [TkbDescriptor("Gen.Station")]
    public record StationDto
    {
        public EmergencyService Service { get; init; }
        /// <summary>The bay point, the station's frame: metres ahead of it.</summary>
        public float BayForwardM { get; init; }
        /// <summary>The bay point: metres to its LEFT (negative: right).</summary>
        public float BayLeftM { get; init; }
        /// <summary>The roof helicopter pad, or null: no pad.</summary>
        public StationPadDto? Pad { get; init; }
    }

    /// <summary>A station's roof pad: a local point (x forward, y left) and its height over the station's ground (m).</summary>
    public record StationPadDto
    {
        public float ForwardM { get; init; }
        public float LeftM { get; init; }
        public float HeightM { get; init; }
    }

    /// <summary>⭐ <c>CE-13294</c> (§19.1, §10 IR-19) — a hospital's beds by casualty priority (P1 immediate, P2 urgent, P3 delayed).</summary>
    [TkbDescriptor("Gen.Hospital")]
    public record HospitalDto
    {
        public int BedsP1 { get; init; }
        public int BedsP2 { get; init; }
        public int BedsP3 { get; init; }
    }

    /// <summary>⭐ <c>CE-13321</c> (PLAN_Living_City SP-4) — a police type's SOP standoffs against a SECONDARY device (m), by how it may be carried.
    /// <c>SceneHazard.RadiusM</c> takes the larger of this and the charge's own reach.</summary>
    [TkbDescriptor("Gen.SecondaryStandOff")]
    public record SecondaryStandOffDto
    {
        public float PersonBorneM { get; init; } = 100f;
        public float VehicleBorneM { get; init; } = 200f;
        public float UnknownM { get; init; } = 400f;
    }

    /// <summary>⭐ <c>CE-13296</c> (§19.1, D-15) — a vehicle or aircraft of an emergency service (or the news): what the dispatch (S3) and the beacon (CE-13297) read.</summary>
    [TkbDescriptor("Gen.EmergencyService")]
    public record EmergencyServiceDto
    {
        public EmergencyService Service { get; init; }
    }
}
