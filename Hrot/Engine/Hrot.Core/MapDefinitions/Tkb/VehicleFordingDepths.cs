using System.Collections.Generic;
using Hrot.Map.Common;

namespace Hrot.Map.Definitions.Tkb
{
    /// <summary>
    /// ⭐ <c>CE-3841</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-4, §4 ③) — THE ONE TABLE of the shipped types' unprepared fording depths (m): public figures,
    /// one line per type, so a changed figure (the user's VW-4 answer, DECISIONS_Backend) is a one-line data edit. <see cref="NedTkbBuilder.WithPhysics"/> writes the figure
    /// into the type's <c>Gen.Locomotion</c>; a type not listed takes its class default (<c>Locomotions.FordingDepthOf</c>: wheeled 0.3, tracked 1.0).
    /// ⏳ Values to confirm (VW-4). The band a figure falls into is the planner's business (<c>WaterCrossing.BandOf</c>, rounded DOWN to a band top), never this table's.
    /// </summary>
    public static class VehicleFordingDepths
    {
        private static readonly Dictionary<long, float> Depths = new()
        {
            [TkbEntityTypes.Motorcycle] = 0.3f,
            [TkbEntityTypes.Ugv_Gun] = 0.3f,
            [TkbEntityTypes.Ugv_Kamikaze] = 0.3f,
            [TkbEntityTypes.Pickup_Toyota] = 0.7f,
            [TkbEntityTypes.Technical_Hmg] = 0.7f,
            [TkbEntityTypes.Technical_Atgm] = 0.7f,
            [TkbEntityTypes.Technical_Dshk] = 0.7f,
            [TkbEntityTypes.Technical_Minigun] = 0.7f,
            [TkbEntityTypes.Technical_Zu23] = 0.7f,
            [TkbEntityTypes.Truck_HMMWV] = 0.76f,
            [TkbEntityTypes.Truck_HMMWV_NoCrew] = 0.76f,
            [TkbEntityTypes.Truck_HMMWV_Observer] = 0.76f,
            [TkbEntityTypes.Truck_HMMWV_Rws] = 0.76f,
            [TkbEntityTypes.Truck_HMMWV_Cabin] = 0.76f,
            [TkbEntityTypes.Truck_HMMWV_CabinRws] = 0.76f,
            [TkbEntityTypes.Ew_DroneJammer] = 0.76f,        // a HMMWV
            [TkbEntityTypes.Truck_DroneLauncher] = 0.76f,   // a HMMWV
            [TkbEntityTypes.Afv_Jaguar] = 1.2f,
            [TkbEntityTypes.AirDefence_PatriotTruck] = 1.2f,
            [TkbEntityTypes.Tank_M1Abrams] = 1.2f,
            [TkbEntityTypes.Tank_Leopard2] = 1.2f,
            [TkbEntityTypes.Tank_T72] = 1.2f,
            [TkbEntityTypes.Tank_FlameM67] = 1.2f,
            [TkbEntityTypes.Tank_T62A] = 1.4f,
            [TkbEntityTypes.IFV_Bradley] = 1.07f,
            [TkbEntityTypes.Sph_M109] = 1.07f,
            [TkbEntityTypes.Engineer_Bulldozer] = 1.0f,
            [TkbEntityTypes.Engineer_AssaultBridgeLayer] = 1.2f,
            [TkbEntityTypes.Engineer_FloatingBridge] = 1.2f,
            [TkbEntityTypes.Engineer_MineClearer] = 1.2f,   // an M1 hull (M1150) — not in §4 ③; its chassis's figure
            // ⭐ CE-13187 — each its source type's figure
            [TkbEntityTypes.Spaag_Zsu234] = 1.0f, [TkbEntityTypes.Recon_Fennek] = 1.0f, [TkbEntityTypes.Car_DefenderPolice] = 0.5f, [TkbEntityTypes.Car_ArmedResponse] = 0.5f,   // ⭐ CE-19040 — public figures, rounded
            [TkbEntityTypes.Apc_Vab] = 1.2f,          // ⭐ CE-13418 — it floats; no swimming here, so a deep ford
            [TkbEntityTypes.IFV_Puma] = 1.07f,        // the Bradley's
            [TkbEntityTypes.Tank_T72B3] = 1.2f,       // the T-72's
            [TkbEntityTypes.Car_GazTigr] = 0.76f,     // the HMMWV's
            [TkbEntityTypes.Mrap_Matv] = 0.76f,
            [TkbEntityTypes.Mrap_Foxhound] = 0.76f,
            // ⭐ CE-3878 (unreal-ig's two model notes, the inventory in DESIGN_Unreal_Ig_Models_To_Types) — the driven wheeled types that took the 0.3 m class default
            [TkbEntityTypes.Truck_HemttTanker] = 1.22f,   // the HEMTT's published 48 in
            [TkbEntityTypes.Radar_TrmTruck] = 1.2f,       // the Renault TRM 10000's (⏳ VW-4)
            [TkbEntityTypes.Truck_Eq240] = 0.9f,          // a 2.5 t 6×6's, the M35 class (⏳ VW-4 — no published EQ240 figure found)
        };

        /// <summary>The type's authored fording depth (m); 0 when the table has none (⇒ the class default).</summary>
        public static float Of(long tkbType) => Depths.TryGetValue(tkbType, out float d) ? d : 0f;

        /// <summary>Every listed type (a rail reads it).</summary>
        public static IReadOnlyDictionary<long, float> All => Depths;
    }
}
