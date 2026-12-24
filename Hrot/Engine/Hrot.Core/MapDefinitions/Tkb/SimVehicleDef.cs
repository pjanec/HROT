namespace Hrot.Map.Definitions.Tkb
{
    public enum TerrainMobility
    {
        Tracked,   // Tanks, heavy IFVs
        Wheeled,   // Trucks, light vehicles
        Infantry,  // Dismounted soldiers
        Air,       // Helicopters, fixed-wing
        Naval,     // Ships, boats
        Amphibious // ⭐ CE-3856 (DESIGN_Vehicles_In_Water A-1) — drives on the ground and swims (the AAV7); its running gear is the Locomotion's Tracks fact
    }
    
    /// <summary>
    /// SimHost physics properties (mass, dimensions, mobility).
    /// </summary>
    public class SimVehicleDef
    {
        /// <summary>
        /// Vehicle mass in kilograms.
        /// </summary>
        public float Mass { get; set; } // kg
        
        /// <summary>
        /// Vehicle length in meters.
        /// </summary>
        public float Length { get; set; } // meters
        
        /// <summary>
        /// Vehicle width in meters.
        /// </summary>
        public float Width { get; set; } // meters
        
        /// <summary>
        /// Vehicle height in meters.
        /// </summary>
        public float Height { get; set; } // meters
        
        /// <summary>
        /// Maximum speed in meters per second.
        /// </summary>
        public float MaxSpeed { get; set; } // m/s

        /// <summary>
        /// Maximum reverse speed in meters per second.
        /// </summary>
        public float MaxSpeedRev { get; set; } // m/s
        
        /// <summary>
        /// ⭐ CE-1208 — a person's WALK in meters per second (the operator's walking gait; <see cref="MaxSpeed"/> is his run). 0 = the
        /// engine's default walk (<c>HumanGait.WalkSpeed</c>).
        /// </summary>
        public float WalkSpeed { get; set; } // m/s

        /// <summary>
        /// Acceleration in meters per second squared.
        /// </summary>
        public float Acceleration { get; set; } // m/s²
        
        /// <summary>
        /// Turn rate in degrees per second.
        /// </summary>
        public float TurnRate { get; set; } // deg/s
        
        /// <summary>
        /// Terrain mobility type.
        /// </summary>
        public TerrainMobility Mobility { get; set; }

        /// <summary>⭐ <c>CE-3856</c> (DESIGN_Vehicles_In_Water VW-11a) — it runs on TRACKS whatever its class (an amphibian on tracks: the AAV7); a Tracked type is tracked anyway.</summary>
        public bool Tracks { get; set; }

        /// <summary>⭐ <c>CE-3856</c> (VW-10) — its speed afloat (m/s); 0 = the class default (<c>Locomotions.DefaultWaterSpeedMps</c>).</summary>
        public float WaterSpeedMps { get; set; }

        /// <summary>⭐ <c>CE-2336</c> (R-2065) — how far it keeps from others it walks round (m); 0 = the class preset's.</summary>
        public float AvoidanceRadius { get; set; }

        /// <summary>⭐ M9 (DESIGN_Vehicle_Exposure_Cycle §6) — the kinematics preset when <see cref="Mobility"/>'s mapping is not the one
        /// (a pickup is wheeled but drives like a car, not a truck); null = by mobility.</summary>
        public CarKinem.Core.VehicleClass? Preset { get; set; }

        /// <summary>⭐ CE-4621 MC-2 — this type's off-road top-speed factors (open · scrub · forest; a road 1.0); 0 = not authored ⇒ 1.0
        /// (<c>VehicleParametersDto.OffRoadOpen / Scrub / Forest</c>).</summary>
        public float OffRoadOpen { get; set; }
        public float OffRoadScrub { get; set; }
        public float OffRoadForest { get; set; }

        /// <summary>⭐ CE-13005 (MF-1 B-2, VG-2) — this type's climb grade (degrees); 0 = not authored ⇒ tracked 30, wheeled 20
        /// (<c>VehicleParametersDto.MaxClimbDegrees</c>).</summary>
        public float MaxClimbDegrees { get; set; }
        
        /// <summary>
        /// Fuel capacity in liters (0 = unlimited).
        /// </summary>
        public float FuelCapacity { get; set; } = 0;
        
        /// <summary>
        /// Fuel consumption rate in liters per hour at max speed.
        /// </summary>
        public float FuelConsumption { get; set; } = 0;
    }
}
