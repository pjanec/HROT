using System.Collections.Generic;
using Fdp.Core;
using Hrot.Map.Common;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐⭐ <c>R-1067</c> / <c>R-1068</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §9; user <c>2026-12-16</c>: <i>"DIS table approved, build"</i>) — THE DIS
    /// of every built-in TKB type, in ONE table: the catalogues read it (<see cref="Of"/>), so a type's DIS is written once. Every row is distinct (rail
    /// <c>EveryBuiltInTkbType_HasItsOwnDis</c>); SISO-REF-010 v37 wherever SISO has the thing, an HROT-local value (≥ 200, named in <see cref="DisCodes"/>)
    /// only where it has not. A type with no row has no DIS (effects, sounds, voices, devices, graphics, objective, trigger) — or owns it by rule: a UNIT's DIS is <c>UnitDis</c>'s (K2).
    /// </summary>
    public static class BuiltInDisTypes
    {
        private static DISEntityType D(byte kind, byte domain, ushort country, byte category, byte sub, byte specific, byte extra)
            => new() { Kind = kind, Domain = domain, Country = country, Category = category, Subcategory = sub, Specific = specific, Extra = extra };

        /// <summary>The DIS of built-in TKB type <paramref name="tkbType"/>. ⛔ Throws for a type with no row — a catalogue asking for one is a defect.</summary>
        public static DISEntityType Of(long tkbType)
            => Table.TryGetValue(tkbType, out var d) ? d : throw new KeyNotFoundException($"BuiltInDisTypes: no DIS row for TKB type {tkbType} (R-1067: every built-in physical type has one).");

        /// <summary>Whether built-in TKB type <paramref name="tkbType"/> has a DIS.</summary>
        public static bool Has(long tkbType) => Table.ContainsKey(tkbType);

        /// <summary>Every row (for rails).</summary>
        public static IReadOnlyDictionary<long, DISEntityType> All => Table;

        private static readonly Dictionary<long, DISEntityType> Table = new()
        {
            [TkbEntityTypes.Tank_M1Abrams] = D(1, 1, 225, 1, 1, 3, 0),   // M1 Abrams — SISO M1A2
            [TkbEntityTypes.IFV_Bradley] = D(1, 1, 225, 2, 1, 1, 0),   // M2 Bradley IFV — SISO M2A2 Bradley IFV
            [TkbEntityTypes.Amphibian_AAV7A1] = D(1, 1, 225, 2, 4, 1, 0),   // ⭐ CE-3856 — AAV7A1 (SISO armored fighting vehicle 2.4: the amphibious assault vehicle) — the tracked AFV body family
            [TkbEntityTypes.Truck_HMMWV] = D(1, 1, 225, 6, 1, 18, 0),   // HMMWV (M2, crewed) — SISO M1025 Armament Carrier w/ M2
            [TkbEntityTypes.Ugv_Gun] = D(1, 1, 0, 50, 200, 0, 0),        // Gun robot — HROT land Unmanned · 200 = gun robot (R-4421, CE-13067)
            [TkbEntityTypes.Ugv_Kamikaze] = D(1, 1, 0, 50, 201, 0, 0),   // Kamikaze robot — HROT land Unmanned · 201 = kamikaze robot (R-4421, CE-13067)
            [TkbEntityTypes.Truck_DroneLauncher] = D(1, 1, 225, 6, 1, 18, 201),   // HMMWV (drone launcher) — HROT M1025 + extra 201 = drone launcher (CE-13090)
            [TkbEntityTypes.Tank_T72] = D(1, 1, 222, 1, 2, 1, 0),   // T-72 — SISO T-72
            [TkbEntityTypes.Technical_Hmg] = D(1, 1, 0, 6, 4, 0, 1),   // Technical (HMG) — HROT Small wheeled · sub 4 Toyota 4x4 class + extra 1 = technical HMG (SISO 1.1.110.6.4 is the Japanese Mega Cruiser — country 0 keeps it generic)
            [TkbEntityTypes.Technical_Atgm] = D(1, 1, 0, 6, 4, 0, 2),   // Technical (ATGM) — HROT … technical ATGM
            [TkbEntityTypes.Pickup_Toyota] = D(1, 1, 0, 6, 4, 0, 0),   // Pickup (Toyota) — HROT Small wheeled · sub 4 · pickup
            [TkbEntityTypes.Sph_M109] = D(1, 1, 225, 4, 3, 7, 0),   // M109 155 mm self-propelled howitzer — SISO M109A6
            [TkbEntityTypes.Technical_Dshk] = D(1, 1, 0, 6, 4, 0, 3),   // Technical (DShK) — HROT … technical DShK
            [TkbEntityTypes.Technical_Minigun] = D(1, 1, 0, 6, 4, 0, 4),   // Technical (minigun) — HROT … technical minigun
            [TkbEntityTypes.Technical_Zu23] = D(1, 1, 0, 6, 4, 0, 5),   // Technical (ZU-23-2) — HROT … technical ZU-23-2
            [TkbEntityTypes.Truck_HMMWV_NoCrew] = D(1, 1, 225, 6, 1, 18, 200),   // HMMWV (M2, no crew) — HROT M1025 w/ M2 + extra 200 = no crew
            [TkbEntityTypes.Engineer_Bulldozer] = D(1, 1, 225, 3, 22, 0, 0),   // Bulldozer (D9-class) — SISO Armored Bulldozer, D9R (was 1.1.225.9.1 — HROT class row moves)
            [TkbEntityTypes.Ew_DroneJammer] = D(1, 1, 225, 6, 1, 34, 200),   // HMMWV (drone jammer) — HROT M1165 Up-Armored HMMWV + extra 200 = drone jammer (no SISO C-UAS HMMWV; was 1.1.225.6.9, Unreal's jammer prefix moves with it)
            [TkbEntityTypes.AirDefence_RadarSam] = D(1, 1, 222, 28, 200, 0, 0),   // Radar SAM vehicle — HROT Air defence equipment · 200 = radar SAM vehicle (generic: 4 missiles, 8 km — no named SISO system)
            [TkbEntityTypes.Motorcycle] = D(1, 1, 0, 80, 0, 0, 0),   // Motorcycle — SISO Motorcycle
            [TkbEntityTypes.Engineer_MineClearer] = D(1, 1, 225, 3, 31, 0, 0),   // Mine Clearer (engineer tank) — SISO M1150 Assault Breacher Vehicle (was 1.1.225.9.2)
            [TkbEntityTypes.Tank_FlameM67] = D(1, 1, 225, 1, 1, 3, 200),   // M67 flame tank — HROT M1A2 hull + extra 200 = M67-style flame tank (no SISO entry; was 1.1.225.1.20)
            [TkbEntityTypes.Engineer_AssaultBridgeLayer] = D(1, 1, 225, 3, 4, 1, 0),   // Assault Bridge Layer — SISO M1 AVLB bridge layer (was 1.1.225.9.3)
            [TkbEntityTypes.Engineer_FloatingBridge] = D(1, 1, 225, 7, 200, 0, 0),   // Floating Bridge Engineer — HROT Large wheeled · subcategory 200 = floating-bridge engineer (SISO has the M17 ribbon BRIDGE, a cultural feature, not its truck)
            [TkbEntityTypes.Truck_HMMWV_Observer] = D(1, 1, 225, 6, 1, 7, 200),   // HMMWV (observer, rangefinder) — HROT M1025 Armament Carrier + extra 200 = observer (rangefinder)
            [TkbEntityTypes.Truck_HMMWV_Rws] = D(1, 1, 225, 6, 1, 32, 0),   // HMMWV (RWS) — SISO M1151 Enhanced Armament Carrier (RWS)
            [TkbEntityTypes.Truck_HMMWV_Cabin] = D(1, 1, 225, 6, 1, 7, 0),   // HMMWV (cabin) — SISO M1025 Armament Carrier (cabin)
            [TkbEntityTypes.Truck_HMMWV_CabinRws] = D(1, 1, 225, 6, 1, 32, 200),   // HMMWV (cabin, RWS) — HROT M1151 + extra 200 = cabin with RWS
            [TkbEntityTypes.Infantry_Rifleman] = D(3, 1, 225, 11, 5, 42, 0),   // Rifleman — SISO Army · assault rifle · Colt M4
            [TkbEntityTypes.Infantry_Officer] = D(3, 1, 225, 11, 150, 30, 0),   // Officer — SISO Army · equipment non-specific · binoculars (TKB: rifle + binoculars — measured)
            [TkbEntityTypes.Infantry_StingerGunner] = D(3, 1, 225, 11, 85, 2, 0),   // Rifleman (Stinger) — SISO Army · MANPADS · FIM-92 Stinger
            [TkbEntityTypes.Infantry_IglaGunner] = D(3, 1, 222, 11, 85, 22, 0),   // Rifleman (Igla) — SISO Army · MANPADS · 9K38 Igla
            [TkbEntityTypes.Infantry_Paratrooper] = D(3, 1, 225, 11, 5, 42, 200),   // Paratrooper — HROT Army · assault rifle · M4 + extra 200 = airborne (SISO extra = personal data 0-190; 200+ free)
            [TkbEntityTypes.Infantry_SfOperator] = D(3, 1, 225, 30, 5, 43, 0),   // SF operator — SISO Special Forces · assault rifle · M4 SOPMOD
            [TkbEntityTypes.Infantry_Pilot] = D(3, 1, 225, 13, 80, 31, 0),   // Pilot — SISO Air Force · handgun · M9
            [TkbEntityTypes.Infantry_AutomaticRifleman] = D(3, 1, 225, 11, 35, 20, 0),   // Automatic rifleman (M249) — SISO Army · machine gun · M249
            [TkbEntityTypes.Infantry_MachineGunnerPkm] = D(3, 1, 222, 11, 35, 140, 0),   // Machine gunner (PKM) — SISO Army · machine gun · PK GPMG
            [TkbEntityTypes.Infantry_Sniper] = D(3, 1, 225, 11, 15, 37, 0),   // Sniper (M24) — SISO Army · sniper · M24
            [TkbEntityTypes.Infantry_Marksman] = D(3, 1, 225, 11, 15, 46, 0),   // Marksman (M110) — SISO Army · sniper · M110 SASS
            [TkbEntityTypes.Infantry_MarksmanSvd] = D(3, 1, 222, 11, 15, 40, 0),   // Marksman (SVD) — SISO Army · sniper · SVD
            [TkbEntityTypes.Infantry_AntiDrone] = D(3, 1, 225, 11, 25, 41, 0),   // Rifleman (anti-drone shotgun) — SISO Army · shotgun · Mossberg 590 12 ga (anti-drone)
            [TkbEntityTypes.Infantry_AntiDroneRed] = D(3, 1, 222, 11, 25, 41, 0),   // Rifleman (anti-drone shotgun, red) — SISO Army · shotgun · Mossberg 590 12 ga (anti-drone, red)
            [TkbEntityTypes.Infantry_Hunter] = D(3, 1, 225, 130, 25, 38, 0),   // Hunter (12-gauge) — SISO Civilian · shotgun · Mossberg 500 12 ga (hunter)
            [TkbEntityTypes.Infantry_ThermalObserver] = D(3, 1, 225, 11, 151, 0, 0),
            [TkbEntityTypes.Infantry_Observer] = D(3, 1, 225, 11, 150, 0, 0),   // Observer (binoculars) — SISO Army · sensors (binoculars) ⚠ CE-3884: subcategory 150 unverified against SISO (no row in-repo); thermal sight is 151   // Observer (thermal sight) — SISO Army · sensors (thermal sight)
            [TkbEntityTypes.Infantry_Grenadier] = D(3, 1, 225, 11, 1, 20, 0),   // Rifleman (grenadier) — SISO Army · weapon non-specific · hand grenade (CE-4987: the rifleman's body + M67 grenades; the 2004 row's pattern, US Army) — added by coordinator at the ui (CE-6557) × backend (CE-4987) merge
            // ⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — unreal-ig's new models. The category is SISO's; a subcategory ≥ 200 is HROT-local
            //   (no SISO row looked up in-repo). ⚠ country code unverified: CountryTable.Ukraine; China 45 is the note's figure (first use in this table).
            [TkbEntityTypes.Usv_MaguraV5] = D(1, 3, CountryTable.Ukraine, 50, 200, 0, 0),   // Magura V5 — HROT surface Unmanned · 200
            [TkbEntityTypes.Usv_MaguraV3] = D(1, 3, CountryTable.Ukraine, 50, 201, 0, 0),   // Magura V3 — HROT surface Unmanned · 201
            [TkbEntityTypes.Usv_SeaBaby] = D(1, 3, CountryTable.Ukraine, 50, 202, 0, 0),    // Sea Baby — HROT surface Unmanned · 202
            [TkbEntityTypes.Usv_MaguraV5Carrier] = D(1, 3, CountryTable.Ukraine, 50, 203, 0, 0),   // Magura V5 drone carrier — HROT surface Unmanned · 203 (CE-19027)
            [TkbEntityTypes.Usv_MaguraV7] = D(1, 3, CountryTable.Ukraine, 50, 204, 0, 0),   // Magura V7 — HROT surface Unmanned · 204 (CE-19027)
            // ⭐ CE-19040 — unreal-ig's LSV and vehicles (⚠ HROT-picked subcategories, 200 and up, where no SISO row was looked up)
            [TkbEntityTypes.Ship_DamenLsv] = D(1, 3, 153, 16, 200, 0, 0),        // Damen LSV — Netherlands Auxiliary · HROT 200 (class SmallShip)
            [TkbEntityTypes.Sub_Type209] = D(1, 4, 120, 5, 200, 0, 0),          // Type 209 (Jang Bogo) — Korea, conventional attack submarine · HROT 200 (CE-19010)
            [TkbEntityTypes.Spaag_Zsu234] = D(1, 1, 222, 2, 202, 0, 0),          // ZSU-23-4 Shilka — Russia AFV · HROT 202. ⚠ AFV on purpose: category 28 is a wheeled missile truck to the 3-D family, the hit shape and the firing smoke
            [TkbEntityTypes.Recon_Fennek] = D(1, 1, 78, 2, 201, 0, 0),           // Fennek — Germany AFV · HROT 201
            [TkbEntityTypes.Car_ArmedResponse] = D(1, 1, 0, 81, 210, 1, 0),      // ⭐ CE-13391 the same with an armed response team — Car · HROT 210 · 1
            [TkbEntityTypes.Car_DefenderPolice] = D(1, 1, 0, 81, 210, 0, 0),     // Land Rover Defender, police — Car · HROT 210
            [TkbEntityTypes.Jet_FA18C] = D(1, 2, 225, 1, 9, 3, 0),               // F/A-18C Hornet — US Fighter
            [TkbEntityTypes.Ship_FrigateFfg7] = D(1, 3, 225, 6, 200, 0, 0),                 // FFG-7 — US Guided Missile Frigate · HROT 200
            [TkbEntityTypes.Ship_FrigateType054A] = D(1, 3, CountryTable.China, 6, 200, 0, 0),   // Type 054A — China Guided Missile Frigate · HROT 200
            [TkbEntityTypes.IFV_Puma] = D(1, 1, 78, 2, 200, 0, 0),                          // SPz Puma — Germany AFV · HROT 200
            [TkbEntityTypes.Apc_Vab] = D(1, 1, 71, 2, 200, 0, 0),                           // ⭐ CE-13418 VAB — France AFV · HROT 200
            [TkbEntityTypes.Tank_T72B3] = D(1, 1, 222, 1, 200, 0, 0),                       // T-72B3 — Russia tank · HROT 200 (its own, apart from the T-72's 1.2.1)
            [TkbEntityTypes.Truck_Eq240] = D(1, 1, CountryTable.China, 7, 201, 0, 0),       // Dongfeng EQ240 — China large wheeled · HROT 201
            [TkbEntityTypes.Truck_HemttTanker] = D(1, 1, 225, 7, 202, 0, 0),                // M978 HEMTT — US large wheeled · HROT 202
            [TkbEntityTypes.Truck_FireEngine] = D(1, 1, 0, 7, 210, 0, 0),                   // ⭐ CE-3902 Fire engine — large wheeled · HROT 210 = a fire engine (no SISO civilian fire-truck row pinned)
            [TkbEntityTypes.Truck_Ambulance] = D(1, 1, 0, 81, 211, 0, 0),                  // ⭐ CE-13296 ambulance — Car · HROT 211
            [TkbEntityTypes.Car_NewsVan] = D(1, 1, 0, 81, 212, 0, 0),                      // ⭐ CE-13296 news van — Car · HROT 212
            [TkbEntityTypes.Car_PoliceCruiser] = D(1, 1, 0, 81, 213, 0, 0),                // ⭐ CE-3924 police cruiser — Car · HROT 213
            [TkbEntityTypes.Car_Taxi] = D(1, 1, 0, 81, 214, 0, 0),                         // ⭐ CE-13444 taxi — Car · HROT 214
            [TkbEntityTypes.Heli_AirAmbulance] = D(1, 2, 0, 21, 210, 0, 0),                // ⭐ CE-13296 air ambulance — utility helicopter · HROT 210
            [TkbEntityTypes.Heli_Police] = D(1, 2, 0, 21, 211, 0, 0),                      // ⭐ CE-13296 police helicopter · HROT 211
            [TkbEntityTypes.Heli_News] = D(1, 2, 0, 21, 212, 0, 0),                        // ⭐ CE-13296 news helicopter · HROT 212
            [TkbEntityTypes.Heli_BellH13] = D(1, 2, 0, 21, 213, 0, 0),                     // ⭐ CE-13465 Bell H-13 with a marksman · HROT 213
            [TkbEntityTypes.Car_GazTigr] = D(1, 1, 222, 6, 200, 0, 0),                      // GAZ Tigr — Russia small wheeled · HROT 200
            [TkbEntityTypes.Mrap_Matv] = D(1, 1, 225, 6, 200, 0, 0),                        // M-ATV — US small wheeled · HROT 200
            [TkbEntityTypes.Mrap_Foxhound] = D(1, 1, 224, 6, 200, 0, 0),                    // Foxhound — UK small wheeled · HROT 200
            [TkbEntityTypes.AirDefence_S400] = D(1, 1, 222, 28, 201, 0, 0),                 // S-400 launcher — Russia air defence · HROT 201
            [TkbEntityTypes.Drone_OrionE] = D(1, 2, 222, 50, 200, 0, 0),                    // Orion-E — Russia UAV · HROT 200
            [TkbEntityTypes.Drone_Chaklun] = D(1, 2, CountryTable.Ukraine, 50, 203, 0, 0),  // Chaklun — Ukraine UAV · HROT 203
            [TkbEntityTypes.Drone_P1Sun] = D(1, 2, CountryTable.Ukraine, 50, 204, 0, 0),    // P1-SUN interceptor — Ukraine UAV · HROT 204
            [TkbEntityTypes.Jet_Su75] = D(1, 2, 222, 1, 200, 0, 0),                         // Su-75 — Russia fighter · HROT 200
            [TkbEntityTypes.Heli_UH1Y] = D(1, 2, 225, 21, 200, 0, 0),                       // UH-1Y — US utility helicopter · HROT 200
            [TkbEntityTypes.Tiltrotor_V22] = D(1, 2, 225, 23, 200, 0, 0),                   // V-22 (helicopter mode) — US cargo helicopter · HROT 200
            // ⭐ CE-3816 — unreal-ig's ten new models, SISO-REF-010 v37 rows wherever SISO has the thing
            [TkbEntityTypes.Tank_Leopard2] = D(1, 1, 78, 1, 2, 0, 0),   // Leopard 2 — SISO Germany · Leopard 2 MBT
            [TkbEntityTypes.Tank_T62A] = D(1, 1, 222, 1, 4, 1, 0),   // T-62A — SISO T-62 (no T-62A row)
            [TkbEntityTypes.Afv_Jaguar] = D(1, 1, 71, 2, 17, 0, 0),   // EBRC Jaguar — SISO France · EBRC Jaguar
            [TkbEntityTypes.AirDefence_PatriotTrailer] = D(1, 1, 225, 28, 2, 2, 2),   // Patriot launcher on trailer — SISO MIM-104 · Battery · LS (Launcher Station)
            [TkbEntityTypes.AirDefence_PatriotTruck] = D(1, 1, 78, 28, 4, 2, 2),   // Patriot launcher on a MAN truck — SISO Germany · Patriot · Battery · LS GE
            [TkbEntityTypes.Radar_TrmTruck] = D(1, 1, 71, 28, 200, 0, 0),   // Renault TRM radar truck — HROT France · Air defence equipment · 200 = radar truck (SISO has no TRM radar)
            [TkbEntityTypes.Post_CoastalLookout] = D(1, 1, 71, 28, 201, 0, 0),   // coastal EO lookout mast — HROT France · Air defence equipment · 201 = optical post (SISO has no row)
            [TkbEntityTypes.Heli_CH47] = D(1, 2, 225, 23, 1, 1, 0),   // CH-47 Chinook — SISO Boeing 114/414 · CH-47
            [TkbEntityTypes.Heli_MH6] = D(1, 2, 225, 25, 4, 1, 0),   // MH-6 Little Bird — SISO Special operations · MD 500/530 · MH-6
            [TkbEntityTypes.Heli_RAH66] = D(1, 2, 225, 20, 4, 0, 0),   // RAH-66 Comanche — SISO Attack helicopter · RAH-66
            [TkbEntityTypes.Plane_Cessna172] = D(1, 2, 225, 85, 11, 1, 0),   // Cessna 172 — SISO Civilian fixed wing small · single piston · Cessna 172 Skyhawk
            [TkbEntityTypes.Jet_MB339] = D(1, 2, 106, 40, 200, 0, 0),   // MB-339 PAN — HROT Italy · Trainer · 200 = MB-339 (SISO's own row not looked up: the v37 file is not in the repo)
            [TkbEntityTypes.Heli_UH60] = D(1, 2, 225, 21, 2, 1, 0),   // UH-60A Black Hawk — SISO UH-60A Blackhawk
            [TkbEntityTypes.Jet_F16] = D(1, 2, 225, 1, 3, 3, 0),   // F-16C Fighting Falcon — SISO F-16C
            [TkbEntityTypes.Cargo_C130] = D(1, 2, 225, 4, 1, 23, 0),   // C-130H Hercules — SISO C-130H
            [TkbEntityTypes.Drone_Fpv] = D(1, 2, 0, 50, 200, 0, 0),   // FPV drone — HROT Unmanned · subcategory 200 = FPV drone (SISO 0.50 has only 1 Generic UAV)
            [TkbEntityTypes.Heli_UH60_DoorsOff] = D(1, 2, 225, 21, 2, 1, 200),   // UH-60A Black Hawk (doors off) — HROT UH-60A + extra 200 = doors off
            [TkbEntityTypes.Heli_UH60_DroneCarrier] = D(1, 2, 225, 21, 2, 1, 201),   // UH-60A Black Hawk (drone carrier) — HROT UH-60A + extra 201 = drone carrier (CE-13090)
            [TkbEntityTypes.Jet_AttackA10] = D(1, 2, 225, 2, 4, 3, 0),   // A-10C Thunderbolt II — SISO A-10C
            [TkbEntityTypes.Heli_AH64] = D(1, 2, 225, 20, 1, 0, 0),   // AH-64 Apache (attack helicopter) — SISO McDonnell-Douglas AH-64 Apache (the TKB names no variant)
            [TkbEntityTypes.Drone_Recon] = D(1, 2, 0, 50, 201, 0, 0),   // Recon drone — HROT Unmanned · 201 = recon drone
            [TkbEntityTypes.Drone_Bomber] = D(1, 2, 0, 50, 202, 0, 0),   // Bomber drone — HROT Unmanned · 202 = bomber drone
            [TkbEntityTypes.Jet_MiG29] = D(1, 2, 222, 1, 2, 0, 0),   // MiG-29 Fulcrum — SISO MiG-29 Fulcrum
            [TkbEntityTypes.Jet_AttackA10Napalm] = D(1, 2, 225, 2, 4, 3, 200),   // A-10C (napalm) — HROT A-10C + extra 200 = napalm load
            [TkbEntityTypes.Dragon] = D(1, 2, 0, 20, 199, 0, 0),   // Dragon — HROT Attack helicopter class · subcategory 199 = dragon (fantasy; was 20.99)
            [TkbEntityTypes.Heli_AH64Flame] = D(1, 2, 225, 20, 1, 0, 200),   // AH-64 (flame) — HROT AH-64 + extra 200 = flame chin
            [TkbEntityTypes.Jet_AttackA10Gbu12] = D(1, 2, 225, 2, 4, 3, 201),   // A-10C (GBU-12) — HROT A-10C + extra 201 = GBU-12 load
            [TkbEntityTypes.WeaponSystem_M2Hmg] = D(1, 1, 0, 42, 1, 1, 0),   // M2 HMG — HROT Fixed gun · 1 HMG · 1 M2
            [TkbEntityTypes.WeaponSystem_DshkHmg] = D(1, 1, 0, 42, 1, 2, 0),   // DShK HMG — HROT Fixed gun · 1 HMG · 2 DShK
            [TkbEntityTypes.WeaponSystem_M134Minigun] = D(1, 1, 0, 42, 2, 0, 0),   // M134 minigun — HROT Fixed gun · 2 minigun (M134)
            [TkbEntityTypes.WeaponSystem_Javelin] = D(1, 1, 0, 43, 1, 1, 0),   // Javelin — HROT Fixed launcher · 1 ATGM · 1 Javelin
            [TkbEntityTypes.WeaponSystem_Nlaw] = D(1, 1, 0, 43, 2, 1, 0),   // NLAW — HROT Fixed launcher · 2 AT rocket · 1 NLAW
            [TkbEntityTypes.WeaponSystem_Law] = D(1, 1, 0, 43, 2, 2, 0),   // M72 LAW — HROT … M72 LAW
            [TkbEntityTypes.WeaponSystem_KornetTripod] = D(1, 1, 0, 43, 1, 2, 0),   // Kornet (tripod) — HROT … Kornet (tripod)
            [TkbEntityTypes.WeaponSystem_TowTripod] = D(1, 1, 0, 43, 1, 3, 0),   // TOW (tripod) — HROT … TOW (tripod)
            [TkbEntityTypes.WeaponSystem_SentryGun] = D(1, 1, 0, 42, 4, 0, 0),   // Sentry gun — HROT Fixed gun · 4 sentry gun
            [TkbEntityTypes.WeaponSystem_Mortar60] = D(1, 1, 225, 10, 2, 0, 0),   // 60 mm mortar — SISO M224 60-mm light company mortar
            [TkbEntityTypes.WeaponSystem_Mortar81] = D(1, 1, 225, 10, 8, 0, 0),   // 81 mm mortar — SISO M252 81-mm
            [TkbEntityTypes.WeaponSystem_Mortar120] = D(1, 1, 225, 10, 9, 0, 0),   // 120 mm mortar — SISO M120 120-mm
            [TkbEntityTypes.WeaponSystem_Howitzer105] = D(1, 1, 225, 5, 4, 0, 0),   // 105 mm towed howitzer — SISO M119 105-mm light howitzer
            [TkbEntityTypes.WeaponSystem_Stinger] = D(1, 1, 0, 43, 3, 1, 0),   // Stinger (MANPADS) — HROT Fixed launcher · 3 MANPADS · 1 Stinger
            [TkbEntityTypes.WeaponSystem_Igla] = D(1, 1, 0, 43, 3, 2, 0),   // Igla (MANPADS) — HROT … Igla
            [TkbEntityTypes.WeaponSystem_Zu23] = D(1, 1, 0, 42, 5, 0, 0),   // ZU-23-2 — HROT Fixed gun · 5 AA gun (ZU-23-2)
            [TkbEntityTypes.WeaponSystem_PickUpRifle] = D(1, 1, 0, 42, 6, 0, 0),   // Rifle (pick-up) — HROT Fixed gun · 6 pick-up rifle
            [TkbEntityTypes.WeaponSystem_PickUpPistol] = D(1, 1, 0, 42, 7, 0, 0),   // Pistol (pick-up) — HROT Fixed gun · 7 pick-up pistol
            [TkbEntityTypes.WeaponSystem_ExplosiveCharge] = D(1, 1, 0, 43, 4, 0, 0),   // Explosive charge — HROT Fixed launcher · 4 explosive charge
            // ⭐ CE-13349 — the incendiary device, placed as the charge is (R-1067: every built-in physical type carries a DIS row)
            [TkbEntityTypes.WeaponSystem_IncendiaryDevice] = D(1, 1, 0, 43, 4, 0, 7),   // Incendiary device — the charge's row with its own EXTRA (7): R-1067, no two built-in types may share a DIS
            [TkbEntityTypes.WeaponSystem_SeaDroneCharge] = D(1, 1, 0, 43, 4, 1, 0),   // Sea drone charge — HROT … explosive charge · specific 1 (CE-19037)
            [TkbEntityTypes.WeaponSystem_Flak88] = D(1, 1, 78, 42, 200, 0, 0),   // 88 mm Flak 18/36 — Germany Fixed gun · HROT 200 (CE-19040)
            [TkbEntityTypes.WeaponSystem_HowitzerM10] = D(1, 1, 222, 5, 200, 0, 0),   // 152 mm M-10 — Russia towed artillery · HROT 200 (CE-19040)
            [TkbEntityTypes.WeaponSystem_TowTripodSight] = D(1, 1, 0, 43, 1, 3, 1),   // TOW (tripod, sight unit) — HROT … TOW (sight unit)
            [TkbEntityTypes.WeaponSystem_PintleMg] = D(1, 1, 0, 42, 8, 0, 0),   // ⭐ CE-13118 pintle 7.62 mm MG — HROT Fixed gun · 8 crewed GPMG
            [TkbEntityTypes.WeaponSystem_UgvMg] = D(1, 1, 0, 42, 3, 1, 0),   // Gun robot's 7.62 mm MG — HROT Fixed gun · 3 RWS 7.62 MG · specific 1 (CE-13067)
            [TkbEntityTypes.WeaponSystem_RwsMg] = D(1, 1, 0, 42, 3, 0, 0),   // RWS 7.62 mm MG — HROT Fixed gun · 3 RWS 7.62 MG
            [TkbEntityTypes.WeaponSystem_Malyutka] = D(1, 1, 0, 43, 1, 4, 0),   // Malyutka (suitcase) — HROT … Malyutka
            [TkbEntityTypes.WeaponSystem_LockLauncher] = D(1, 1, 0, 43, 1, 5, 0),   // Spike-LR (tripod, lock unit) — HROT … Spike-LR (lock unit)
            [TkbEntityTypes.WeaponSystem_NoLinkLauncher] = D(1, 1, 0, 43, 1, 1, 1),   // Javelin (tripod, lock unit) — HROT … Javelin (tripod, lock unit)
            [TkbEntityTypes.WeaponSystem_LockLauncherAuto] = D(1, 1, 0, 43, 1, 5, 1),   // Spike-LR (tripod, auto-view) — HROT … Spike-LR (auto-view)
            [TkbEntityTypes.WeaponSystem_M4A1] = D(1, 1, 0, 42, 6, 1, 0),   // M4A1 — HROT Fixed gun · 6 pick-up rifle · 1 M4A1
            [TkbEntityTypes.WeaponSystem_Glock17] = D(1, 1, 0, 42, 7, 1, 0),   // Glock 17 — HROT Fixed gun · 7 pick-up pistol · 1 Glock 17
            [TkbEntityTypes.Animal_Cattle] = D(3, 1, 0, 200, 60, 0, 0),   // Cattle — SISO Mammal · cow
            [TkbEntityTypes.Animal_Sheep] = D(3, 1, 0, 200, 40, 0, 0),   // Sheep — SISO Mammal · sheep
            [TkbEntityTypes.Animal_HorseHerd] = D(3, 1, 0, 200, 80, 0, 0),   // HorseHerd — SISO Mammal · horse (herd)
            [TkbEntityTypes.Animal_HorseRiding] = D(3, 1, 0, 200, 90, 0, 0),   // HorseRiding — SISO Mammal · horse with rider
            [TkbEntityTypes.Animal_HorseWar] = D(3, 1, 0, 200, 90, 0, 200),   // HorseWar — HROT Mammal · horse with rider + extra 200 = war horse (SISO variants 1-6)
            [TkbEntityTypes.Animal_Dog] = D(3, 1, 0, 200, 10, 0, 0),   // Dog — SISO Mammal · medium dog
            [TkbEntityTypes.Animal_Cat] = D(3, 1, 0, 200, 220, 0, 0),   // Cat — HROT Mammal · subcategory 220 = cat (SISO 1-200 used)
            [TkbEntityTypes.Animal_BirdFlock] = D(3, 2, 0, 200, 0, 0, 4),   // BirdFlock — SISO Bird · other · irregular flock
            [TkbEntityTypes.Animal_Bird] = D(3, 2, 0, 200, 0, 0, 0),   // Bird — SISO Bird · other
            [TkbEntityTypes.Animal_Hen] = D(3, 2, 0, 200, 22, 0, 0),   // Hen — SISO Bird · chicken (hen)
            [TkbEntityTypes.Animal_Pig] = D(3, 1, 0, 200, 50, 0, 0),   // Pig — SISO Mammal · pig
            [TkbEntityTypes.Animal_Goat] = D(3, 1, 0, 200, 41, 0, 0),   // Goat — SISO Mammal · goat
            [TkbEntityTypes.Animal_Duck] = D(3, 2, 0, 200, 13, 0, 0),   // Duck — SISO Bird · duck
            [TkbEntityTypes.Animal_DuckFlock] = D(3, 2, 0, 200, 13, 0, 4),   // DuckFlock — SISO Bird · duck · irregular flock
            [TkbEntityTypes.Animal_Rabbit] = D(3, 1, 0, 200, 221, 0, 0),   // Rabbit — HROT Mammal · subcategory 221 = rabbit
            [TkbEntityTypes.Animal_HuntingDog] = D(3, 1, 0, 200, 20, 0, 0),   // HuntingDog — SISO Mammal · large dog (hunting)
            [TkbEntityTypes.Animal_StrayDog] = D(3, 1, 0, 200, 10, 0, 200),   // StrayDog — SISO Mammal · medium dog + HROT extra 200 = stray
            [TkbEntityTypes.Animal_Buffalo] = D(3, 1, 0, 200, 60, 0, 200),   // Buffalo — SISO Mammal · cow + HROT extra 200 = buffalo
            [TkbEntityTypes.Animal_Dolphin] = D(3, 4, 0, 200, 230, 0, 0),   // Dolphin — life form in the water · HROT Mammal · subcategory 230 = bottlenose dolphin (CE-13481)
            [TkbEntityTypes.Animal_Shark] = D(3, 4, 0, 200, 231, 0, 0),   // Shark — life form in the water · HROT subcategory 231 = shark (CE-13481)
            [TkbEntityTypes.Urban_CivilianCar] = D(1, 1, 0, 81, 10, 0, 0),   // CivilianCar — SISO Car (sub 10 — as the traffic NOTE)
            [TkbEntityTypes.Urban_HouseholdCar] = D(1, 1, 0, 81, 10, 0, 0),   // ⭐ CE-13446 B-5 — a household car: the civilian car's DIS
            [TkbEntityTypes.Urban_TrafficHatchback] = D(1, 1, 0, 81, 52, 0, 0),   // Hatchback — SISO Car · hatchback
            [TkbEntityTypes.Urban_TrafficVan] = D(1, 1, 0, 83, 74, 0, 0),   // DeliveryVan — SISO Van, delivery
            [TkbEntityTypes.Urban_TrafficBus] = D(1, 1, 0, 82, 1, 0, 0),   // CityBus — SISO Bus · commuter
            [TkbEntityTypes.Urban_TrafficTruck] = D(1, 1, 0, 83, 101, 0, 0),   // BoxTruck — SISO Delivery truck, box
            [TkbEntityTypes.Urban_TrafficSedan] = D(1, 1, 0, 81, 43, 0, 0),   // Sedan — SISO Car · sedan
            [TkbEntityTypes.Urban_TrafficEstate] = D(1, 1, 0, 81, 63, 0, 0),   // Estate — SISO Car · estate
            [TkbEntityTypes.Urban_TrafficSuv] = D(1, 1, 0, 81, 113, 0, 0),   // Suv — SISO Car · SUV
            [TkbEntityTypes.Civilian_Firefighter] = D(3, 1, 0, 130, 200, 0, 70),   // ⭐ CE-3902 Firefighter — SISO Civilian · HROT 200 = a firefighter (adult male)
            [TkbEntityTypes.Civilian_Paramedic] = D(3, 1, 0, 130, 201, 0, 70),   // ⭐ CE-3924 Paramedic — SISO Civilian · HROT 201 = a paramedic (adult male)
            [TkbEntityTypes.Civilian_Robber] = D(3, 1, 0, 130, 13, 0, 70),   // CE-13396 CivilianRobber — SISO Civilian · handgun (adult male)
            [TkbEntityTypes.Civilian_AdultMale] = D(3, 1, 0, 130, 0, 0, 70),   // CivilianAdultMale — SISO Civilian · adult male
            [TkbEntityTypes.Civilian_AdultFemale] = D(3, 1, 0, 130, 0, 0, 170),   // CivilianAdultFemale — SISO Civilian · adult female
            [TkbEntityTypes.Civilian_Child] = D(3, 1, 0, 130, 0, 0, 30),   // CivilianMinor — SISO Civilian · child (male) — 'minor'
            [TkbEntityTypes.Civilian_Elderly] = D(3, 1, 0, 130, 0, 0, 90),   // CivilianElderly — SISO Civilian · elderly male
            [TkbEntityTypes.Civilian_MiddleEastMan] = D(3, 1, 102, 130, 0, 0, 70),   // CivilianMiddleEastMan — SISO Iraq · civilian · adult male
            [TkbEntityTypes.Civilian_MiddleEastWoman] = D(3, 1, 102, 130, 0, 0, 170),   // CivilianMiddleEastWoman — SISO Iraq · civilian · adult female
            [TkbEntityTypes.Civilian_MiddleEastBoy] = D(3, 1, 102, 130, 0, 0, 30),   // CivilianMiddleEastBoy — SISO Iraq · civilian · boy
            [TkbEntityTypes.Civilian_MiddleEastGirl] = D(3, 1, 102, 130, 0, 0, 130),   // CivilianMiddleEastGirl — SISO Iraq · civilian · girl
            [TkbEntityTypes.Civilian_MiddleEastElderlyMan] = D(3, 1, 102, 130, 0, 0, 90),   // CivilianMiddleEastElderlyMan — SISO Iraq · civilian · elderly man
            [TkbEntityTypes.Civilian_MiddleEastElderlyWoman] = D(3, 1, 102, 130, 0, 0, 190),   // CivilianMiddleEastElderlyWoman — SISO Iraq · civilian · elderly woman
            [TkbEntityTypes.Civilian_AfghanMan] = D(3, 1, 1, 130, 0, 0, 70),   // CivilianAfghanMan — SISO Afghanistan · civilian · adult male
            [TkbEntityTypes.Civilian_AfghanWoman] = D(3, 1, 1, 130, 0, 0, 170),   // CivilianAfghanWoman — SISO Afghanistan · civilian · adult female
            [TkbEntityTypes.Civilian_AfghanBoy] = D(3, 1, 1, 130, 0, 0, 30),   // CivilianAfghanBoy — SISO Afghanistan · civilian · boy
            [TkbEntityTypes.Civilian_AfghanGirl] = D(3, 1, 1, 130, 0, 0, 130),   // CivilianAfghanGirl — SISO Afghanistan · civilian · girl
            [TkbEntityTypes.Civilian_AfghanElderlyMan] = D(3, 1, 1, 130, 0, 0, 90),   // CivilianAfghanElderlyMan — SISO Afghanistan · civilian · elderly man
            [TkbEntityTypes.Civilian_AfghanElderlyWoman] = D(3, 1, 1, 130, 0, 0, 190),   // CivilianAfghanElderlyWoman — SISO Afghanistan · civilian · elderly woman
            [TkbEntityTypes.Security_Shield] = D(3, 1, 0, 50, 150, 0, 0),   // SecurityShield — SISO Law enforcement · equipment non-specific (shield)
            [TkbEntityTypes.Security_Baton] = D(3, 1, 0, 50, 1, 0, 0),   // SecurityBaton — SISO Law enforcement · weapon non-specific (baton)
            [TkbEntityTypes.Security_Launcher] = D(3, 1, 0, 50, 30, 0, 0),   // SecurityLauncher — SISO Law enforcement · grenade launcher (40 mm baton / gas)
            [TkbEntityTypes.Security_Patrol] = D(3, 1, 0, 50, 13, 0, 0),   // SecurityPatrol — SISO Law enforcement · handgun (the patrol policeman, a police car's crew — CE-13351)
            [TkbEntityTypes.Security_ArmedResponse] = D(3, 1, 0, 50, 5, 0, 0),   // SecurityArmedResponse — SISO Law enforcement · assault rifle (CE-13391)
            [TkbEntityTypes.Urban_MilitaryApc] = D(1, 1, 0, 2, 0, 0, 0),   // MilitaryAPC — SISO Armored fighting vehicle (generic APC)
            [TkbEntityTypes.Urban_InfantrySoldier] = D(3, 1, 0, 10, 5, 0, 0),   // InfantrySoldier — SISO Conventional forces · assault rifle
            [TkbEntityTypes.Urban_Insurgent] = D(3, 1, 0, 102, 45, 110, 0),   // Insurgent — SISO Insurgent · AT rocket · RPG-7
            [TkbEntityTypes.Urban_Grenadier] = D(3, 1, 0, 10, 1, 20, 0),   // Grenadier — SISO Conventional forces · weapon non-specific · hand grenade (TKB: rifle + M67 grenades + pistol — measured)
            [TkbEntityTypes.Urban_MortarTeam] = D(3, 1, 0, 10, 75, 0, 0),   // MortarTeam — SISO Conventional forces · mortar
            [TkbEntityTypes.Urban_JavelinTeam] = D(3, 1, 0, 10, 50, 60, 0),   // JavelinTeam — SISO Conventional forces · AT missile · FGM-148 Javelin
            [TkbEntityTypes.Urban_NlawGunner] = D(3, 1, 0, 10, 50, 83, 0),   // NlawGunner — SISO Conventional forces · AT missile · RB-57 NLAW
            [TkbEntityTypes.Urban_UnarmedFighter] = D(3, 1, 0, 100, 0, 0, 0),   // UnarmedFighter — SISO Irregular forces · no weapon
            [TkbEntityTypes.Urban_AssaultRifleman] = D(3, 1, 0, 10, 5, 0, 200),   // AssaultRifleman — HROT Conventional forces · assault rifle + extra 200 = assault (TKB: + stun and M67 grenades, no pistol — measured)
            [TkbEntityTypes.Urban_MiddleEastFighter] = D(3, 1, 0, 102, 5, 112, 0),   // MiddleEastFighter — SISO Insurgent · assault rifle · AK-47
            [TkbEntityTypes.Urban_MiddleEastMachineGunner] = D(3, 1, 0, 102, 35, 140, 0),   // MiddleEastMachineGunner — SISO Insurgent · machine gun · PK
            [TkbEntityTypes.Urban_Archer] = D(3, 1, 0, 100, 1, 200, 0),   // Archer — HROT Irregular · weapon non-specific · specific 200 = bow (SISO 0-160 used)
            [TkbEntityTypes.Urban_Crossbowman] = D(3, 1, 0, 100, 1, 201, 0),   // Crossbowman — HROT Irregular · weapon non-specific · specific 201 = crossbow
            [TkbEntityTypes.Urban_GangMember] = D(3, 1, 0, 100, 5, 112, 0),   // GangMember — SISO Irregular forces · assault rifle · AK-47 (CE-13391)
            [TkbEntityTypes.Urban_GangMemberPistol] = D(3, 1, 0, 100, 13, 0, 0),   // GangMemberPistol — SISO Irregular forces · handgun (CE-13391)
            [TkbEntityTypes.Urban_ArcheryTarget] = D(5, 1, 0, 5, 25, 200, 0),   // ArcheryTarget — HROT Target · specific 200 = archery target
            [TkbEntityTypes.Fun_NativeWarrior] = D(3, 1, 0, 100, 1, 202, 0),   // Native American warrior — HROT Irregular · weapon non-specific · specific 202 = warrior (TKB: bow + tomahawk — measured)
            [TkbEntityTypes.Urban_TraineeBody] = D(3, 1, 0, 10, 0, 0, 0),   // TraineeBody — SISO Conventional forces · no weapon (trainee body)
            [TkbEntityTypes.Urban_AfghanFighter] = D(3, 1, 1, 101, 5, 112, 0),   // AfghanFighter — SISO Afghanistan · terrorist combatant · AK-47
            [TkbEntityTypes.Urban_AfghanFighterRpg] = D(3, 1, 1, 101, 45, 110, 0),   // AfghanFighterRpg — SISO Afghanistan · terrorist combatant · RPG-7
            [TkbEntityTypes.Urban_AfghanMachineGunner] = D(3, 1, 1, 101, 35, 140, 0),   // AfghanMachineGunner — SISO Afghanistan · terrorist combatant · PK
            [TkbEntityTypes.Urban_FlamethrowerSoldier] = D(3, 1, 0, 10, 65, 0, 0),   // FlamethrowerSoldier — SISO Conventional forces · flame thrower
            [TkbEntityTypes.Urban_RoundTenRing] = D(5, 1, 0, 5, 25, 201, 0),   // RoundTenRing — HROT Target · 201 = round ten-ring
            [TkbEntityTypes.Urban_FullSilhouette] = D(5, 1, 0, 5, 25, 202, 0),   // FullSilhouette — HROT Target · 202 = full silhouette
            [TkbEntityTypes.Urban_HalfSilhouette] = D(5, 1, 0, 5, 25, 203, 0),   // HalfSilhouette — HROT Target · 203 = half silhouette
            [TkbEntityTypes.Urban_HeadTarget] = D(5, 1, 0, 5, 25, 204, 0),   // HeadTarget — HROT Target · 204 = head target
            [TkbEntityTypes.Urban_NoShootSilhouette] = D(5, 1, 0, 5, 25, 205, 0),   // NoShootSilhouette — HROT Target · 205 = no-shoot silhouette
            [TkbEntityTypes.Urban_InfantryMachineGunner] = D(3, 1, 0, 10, 35, 0, 0),   // InfantryMachineGunner — SISO Conventional forces · machine gun
            [TkbEntityTypes.Urban_InfantrySoldierHumanEyes] = D(3, 1, 0, 10, 5, 0, 201),   // ⭐ CE-3890 InfantrySoldierHumanEyes — the rifleman, 200° eyes · HROT extra 201
            [TkbEntityTypes.Munition_M67Grenade] = D(2, 9, 225, 2, 85, 1, 0),   // M67 grenade — SISO Fragmentation M67
            [TkbEntityTypes.Munition_81mmMortarHe] = D(2, 9, 225, 2, 8, 11, 0),   // 81mm mortar HE — SISO M374 81 mm HE
            [TkbEntityTypes.Munition_556Ball] = D(2, 8, 225, 2, 1, 5, 0),   // 5.56x45 ball — SISO M855 (5.56 ball; was 1.4)
            [TkbEntityTypes.Munition_556Tracer] = D(2, 8, 225, 2, 1, 2, 0),   // 5.56x45 tracer — SISO M193 tracer (5.56)
            [TkbEntityTypes.Munition_25mmApdsT] = D(2, 2, 225, 2, 3, 2, 0),   // 25mm APDS-T — SISO M791 APDS-T
            [TkbEntityTypes.Munition_120mmApfsds] = D(2, 2, 225, 2, 13, 9, 0),   // 120mm APFSDS — SISO M829A3 APFSDS-T
            [TkbEntityTypes.Munition_125mmApfsds] = D(2, 2, 222, 2, 11, 1, 0),   // 125mm APFSDS — SISO 125 mm BM-9 APFSDS-T
            [TkbEntityTypes.Munition_TowMissile] = D(2, 2, 225, 1, 1, 3, 0),   // TOW missile — SISO BGM-71D TOW 2
            [TkbEntityTypes.Munition_Rpg7Rocket] = D(2, 2, 222, 2, 4, 7, 0),   // RPG-7 rocket — SISO PG-7VM HEAT (RPG-7; was 2.8 = 85 mm)
            [TkbEntityTypes.Munition_Pg7vlRocket] = D(2, 2, 222, 2, 27, 1, 0),   // PG-7VL rocket — SISO PG-7VL HEAT
            [TkbEntityTypes.Munition_Pg7vrRocket] = D(2, 2, 222, 2, 23, 5, 0),   // PG-7VR rocket — SISO PG-7VR HEAT tandem
            [TkbEntityTypes.Munition_LawRocket] = D(2, 2, 225, 2, 5, 0, 0),   // M72 LAW rocket — SISO 66 mm M72 LAW
            [TkbEntityTypes.Munition_NlawMissile] = D(2, 2, 205, 1, 2, 0, 0),   // NLAW missile — SISO NLAW/MBT-LAW
            [TkbEntityTypes.Munition_JavelinMissile] = D(2, 2, 225, 1, 8, 0, 0),   // Javelin missile — SISO Javelin
            [TkbEntityTypes.Munition_KornetMissile] = D(2, 2, 222, 1, 15, 0, 0),   // Kornet missile — SISO AT-14 Kornet
            [TkbEntityTypes.Munition_FpvWarhead] = D(2, 2, 0, 1, 200, 0, 0),   // FPV warhead — HROT Anti-armor guided · 200 = FPV warhead
            [TkbEntityTypes.Munition_TankHeatMp] = D(2, 2, 225, 2, 13, 6, 0),   // 120mm HEAT-MP round — SISO M830A1 HEAT-MP-T
            [TkbEntityTypes.Munition_TankHeFrag] = D(2, 9, 0, 2, 203, 0, 0),   // tank HE-FRAG round — HROT Battlefield support · 203 = tank HE-FRAG (SISO lists no 120 mm tank HE-FRAG round)
            [TkbEntityTypes.Munition_HmgAp] = D(2, 8, 225, 2, 5, 3, 0),   // 12.7mm AP round — SISO .50 API M8 (12.7 AP)
            [TkbEntityTypes.Munition_762Ball] = D(2, 8, 225, 2, 2, 5, 0),   // 7.62x51 ball — SISO 7.62x51 ball M80
            [TkbEntityTypes.Munition_762Tracer] = D(2, 8, 225, 2, 2, 4, 0),   // 7.62x51 tracer — SISO 7.62x51 4 ball + 1 tracer
            [TkbEntityTypes.Munition_Mk82Bomb] = D(2, 9, 225, 2, 73, 0, 0),   // Mk-82 bomb — SISO Mk-82
            [TkbEntityTypes.Munition_Gau8Hei] = D(2, 2, 225, 2, 4, 2, 0),   // GAU-8 30mm HEI — SISO PGU-14/B API, PGU-13/B HEI 4:1 (the HEI-heavy GAU-8 belt)
            [TkbEntityTypes.Munition_Gau8Api] = D(2, 2, 225, 2, 4, 7, 0),   // GAU-8 30mm API — SISO PGU-14/B API, PGU-13/B HEI 1:1 (the API-heavy GAU-8 belt; SISO lists belts, not rounds)
            [TkbEntityTypes.Munition_Hydra70Rocket] = D(2, 9, 225, 2, 21, 0, 0),   // Hydra-70 HE rocket — SISO Hydra 70
            [TkbEntityTypes.Munition_60mmMortarHe] = D(2, 9, 225, 2, 5, 5, 0),   // 60mm mortar HE — SISO M720 60 mm HE
            [TkbEntityTypes.Munition_120mmMortarHe] = D(2, 9, 225, 2, 11, 1, 0),   // 120mm mortar HE — SISO M933 120 mm HE
            [TkbEntityTypes.Munition_105mmHowitzerHe] = D(2, 9, 225, 2, 10, 0, 0),   // 105mm howitzer HE — SISO 105 mm
            [TkbEntityTypes.Munition_155mmHowitzerHe] = D(2, 9, 225, 2, 14, 0, 0),   // 155mm howitzer HE — SISO 155 mm
            [TkbEntityTypes.Munition_StingerMissile] = D(2, 1, 225, 1, 15, 0, 0),   // Stinger missile — SISO Stinger
            [TkbEntityTypes.Munition_IglaMissile] = D(2, 1, 222, 1, 30, 0, 0),   // Igla missile — SISO SA-18 Grouse (9M39)
            [TkbEntityTypes.Munition_23mmHei] = D(2, 1, 222, 2, 3, 5, 0),   // ZU-23 23mm HE-I — SISO 23 mm ZSU AAA HEI OFZ
            [TkbEntityTypes.Munition_23mmApi] = D(2, 1, 222, 2, 3, 0, 0),   // ZU-23 23mm API — SISO 23 mm
            [TkbEntityTypes.Munition_Flare] = D(8, 2, 225, 2, 0, 0, 0),   // IR decoy flare — SISO Flare
            [TkbEntityTypes.Munition_Chaff] = D(8, 2, 225, 1, 0, 0, 0),   // chaff bundle — SISO Chaff
            [TkbEntityTypes.Munition_BatonRound] = D(2, 8, 0, 2, 200, 0, 0),   // 40mm baton round — HROT Anti-personnel ballistic · 200 = 40 mm baton round
            [TkbEntityTypes.Munition_StunGrenade] = D(2, 9, 225, 2, 85, 7, 0),   // stun grenade — SISO Stun M84
            [TkbEntityTypes.Munition_Stone] = D(2, 8, 0, 2, 201, 0, 0),   // thrown stone — HROT … 201 = thrown stone
            [TkbEntityTypes.Munition_TearGasGrenade] = D(2, 9, 225, 2, 85, 10, 0),   // tear gas grenade — SISO CS M7A3 (tear gas grenade)
            [TkbEntityTypes.Munition_TearGasCanister] = D(2, 9, 225, 2, 4, 14, 0),   // 40mm tear gas canister — SISO M651 tactical CS (40 mm)
            [TkbEntityTypes.Munition_SmokeGrenade] = D(2, 9, 225, 2, 85, 11, 0),   // smoke grenade — SISO Smoke AN-M8HC
            [TkbEntityTypes.Munition_Pistol9mm] = D(2, 8, 225, 2, 3, 0, 0),   // 9x19 ball — SISO 9.0 mm (was 2.0 = ballistic generic)
            [TkbEntityTypes.Munition_ExplosiveCharge] = D(2, 9, 225, 3, 3, 1, 0),   // 8 kg demolition charge — SISO COMP C-4 M112 (8 kg demolition charge)
            // ⭐ CE-13349 — the incendiary's load: the charge's munition row, its calibre fields left as the charge's (R-3011: never invented)
            [TkbEntityTypes.Munition_IncendiaryDevice] = D(2, 9, 225, 3, 3, 1, 7),   // small incendiary charge — the demolition charge's row with its own EXTRA (7), R-1067
            [TkbEntityTypes.Munition_SeaDroneCharge] = D(2, 9, 0, 3, 200, 0, 0),   // 250 kg sea drone charge — HROT battlefield support, fixed · 200 (CE-19037; SISO has none)
            [TkbEntityTypes.Munition_88mmHe] = D(2, 9, 78, 2, 200, 0, 0),   // 88mm HE — HROT (CE-19040)
            [TkbEntityTypes.Munition_88mmAp] = D(2, 2, 78, 2, 200, 0, 0),   // 88mm AP — HROT (CE-19040)
            [TkbEntityTypes.Munition_152mmHowitzerHe] = D(2, 9, 222, 2, 200, 0, 0),   // 152mm howitzer HE — HROT (CE-19040)
            [TkbEntityTypes.Munition_40mmHedp] = D(2, 9, 225, 2, 4, 200, 0),   // 40mm HEDP — 40 mm · HROT specific 200 (CE-19040)
            [TkbEntityTypes.Munition_ThrowingHatchet] = D(2, 8, 0, 2, 202, 0, 0),   // throwing hatchet — HROT … 202 = throwing hatchet
            [TkbEntityTypes.Munition_ThrowingSpear] = D(2, 8, 0, 2, 203, 0, 0),   // throwing spear — HROT … 203 = throwing spear
            [TkbEntityTypes.Munition_Handbag] = D(2, 8, 0, 2, 207, 0, 0),   // a lying handbag — HROT … 207 = handbag (CE-13395; SISO has none)
            [TkbEntityTypes.Munition_ThrowingStar] = D(2, 8, 0, 2, 204, 0, 0),   // throwing star — HROT … 204 = throwing star
            [TkbEntityTypes.Munition_60mmMortarSmoke] = D(2, 9, 225, 2, 5, 8, 0),   // 60mm mortar smoke — SISO M722 60 mm smoke
            [TkbEntityTypes.Munition_81mmMortarSmoke] = D(2, 9, 225, 2, 8, 10, 0),   // 81mm mortar smoke — SISO M370 81 mm smoke
            [TkbEntityTypes.Munition_120mmMortarSmoke] = D(2, 9, 225, 2, 11, 5, 0),   // 120mm mortar smoke — SISO M929 120 mm WP
            [TkbEntityTypes.Munition_RadarSamMissile] = D(2, 1, 222, 1, 200, 0, 0),   // radar SAM missile — HROT Anti-air guided · 200 = the generic radar SAM's missile
            [TkbEntityTypes.Munition_MineAntiPersonnel] = D(2, 8, 225, 3, 1, 2, 0),   // anti-personnel mine — SISO M16A1 anti-personnel mine
            [TkbEntityTypes.Munition_MineAntiTank] = D(2, 2, 225, 3, 5, 0, 0),   // anti-tank mine — SISO M21 heavy anti-tank mine
            [TkbEntityTypes.Munition_LineCharge] = D(2, 9, 225, 3, 3, 12, 0),   // line charge — SISO Demo flex linear (MICLIC) M58
            [TkbEntityTypes.Munition_Aim9x] = D(2, 1, 225, 1, 1, 0, 0),   // AIM-9X class missile — SISO AIM-9 Sidewinder
            [TkbEntityTypes.Munition_Aim120] = D(2, 1, 225, 1, 2, 0, 0),   // AIM-120 class missile — SISO AIM-120 AMRAAM
            [TkbEntityTypes.Munition_R73] = D(2, 1, 222, 1, 11, 1, 0),   // R-73 class missile — SISO R-73 (was 1.2 = AA-2 Atoll)
            [TkbEntityTypes.Munition_R77] = D(2, 1, 222, 1, 12, 1, 0),   // R-77 class missile — SISO R-77 (was 1.3 = AA-3 Anab)
            [TkbEntityTypes.Munition_M61Hei] = D(2, 2, 225, 2, 2, 0, 0),   // M61 20mm HEI — SISO 20 mm (M61; was 2.3 = 25 mm)
            [TkbEntityTypes.Munition_Gsh30Hei] = D(2, 2, 222, 2, 2, 0, 0),   // GSh-30-1 30mm HEI — SISO 30 mm (was 2.4 = 73 mm)
            [TkbEntityTypes.Munition_Arrow] = D(2, 8, 0, 2, 205, 0, 0),   // arrow — HROT … 205 = arrow
            [TkbEntityTypes.Munition_CrossbowBolt] = D(2, 8, 0, 2, 206, 0, 0),   // crossbow bolt — HROT … 206 = crossbow bolt
            [TkbEntityTypes.Munition_VehicleSmokeGrenade] = D(2, 9, 225, 2, 40, 0, 0),   // vehicle smoke grenade — SISO M76 vehicle smoke grenade
            [TkbEntityTypes.Munition_FlameFuel] = D(2, 9, 0, 2, 200, 0, 0),   // flamethrower fuel — HROT Battlefield support ballistic · 200 = flamethrower fuel
            [TkbEntityTypes.Munition_TankFlameFuel] = D(2, 9, 0, 2, 201, 0, 0),   // flame tank fuel — HROT … 201 = flame tank fuel
            [TkbEntityTypes.Munition_Mk77Firebomb] = D(2, 9, 225, 2, 78, 1, 0),   // Mk-77 firebomb — SISO MK-77
            [TkbEntityTypes.Munition_HoseWater] = D(2, 9, 0, 2, 210, 0, 0),   // ⭐ CE-3901 fire hose water — HROT Battlefield support ballistic · 210 = a hand line's water (no SISO water munition)
            [TkbEntityTypes.Munition_MonitorWater] = D(2, 9, 0, 2, 211, 0, 0),   // ⭐ CE-3901 roof monitor water — HROT … 211 = a monitor's water
            [TkbEntityTypes.Munition_DragonFire] = D(2, 9, 0, 2, 202, 0, 0),   // dragon fire — HROT … 202 = dragon fire
            [TkbEntityTypes.Munition_MalyutkaMissile] = D(2, 2, 222, 1, 5, 0, 0),   // 9M14 Malyutka — SISO AT-3 Sagger (9M14 Malyutka)
            [TkbEntityTypes.Munition_Gbu12Bomb] = D(2, 9, 225, 1, 14, 1, 0),   // GBU-12 Paveway II — SISO GBU-12 Mk 82 500-lb (was 1.1 = AGM-86)
            [TkbEntityTypes.Munition_SpikeMissile] = D(2, 2, 105, 1, 3, 2, 0),   // Spike-LR missile — SISO Spike-LR (Israel; was 225.1.9 = Stinger ATAS)
            [TkbEntityTypes.Obstacle_Car] = D(1, 1, 0, 81, 0, 0, 0),   // Car — SISO Car
            [TkbEntityTypes.Obstacle_SandbagWall] = D(5, 1, 0, 5, 47, 0, 0),   // Sandbag wall — SISO Sandbags
            [TkbEntityTypes.Obstacle_ConcreteBlock] = D(5, 1, 0, 5, 15, 0, 0),   // Concrete block — SISO Barrier (concrete block)
            [TkbEntityTypes.Obstacle_Crate] = D(5, 1, 0, 5, 21, 0, 0),   // Crate — SISO Cardboard boxes (the crate)
            [TkbEntityTypes.ScenarioMacro] = D(5, 0, 0, 90, 0, 0, 0),   // Scenario Macro — HROT Scenario macro (not a DIS entity on the wire; unchanged)
            [TkbEntityTypes.Obstacle_Wreck] = D(5, 1, 0, 5, 200, 0, 0),   // Wreck — HROT Obstacle · 200 = vehicle wreck (SISO 31 is AIRCRAFT wreckage)
            [TkbEntityTypes.Obstacle_Barrel] = D(5, 1, 0, 5, 54, 0, 0),   // Barrel — SISO Barrels, metal
            [TkbEntityTypes.Obstacle_JerseyBarrier] = D(5, 1, 0, 5, 15, 0, 1),   // Jersey barrier — HROT Barrier + extra 1 = Jersey barrier
            [TkbEntityTypes.Obstacle_GuardBooth] = D(5, 1, 0, 30, 0, 0, 0),   // Guard booth — SISO Temporary building structure (guard booth)
            [TkbEntityTypes.Obstacle_BarrelWater] = D(5, 1, 0, 5, 54, 0, 1),   // Barrel, water-filled — HROT Barrels + extra 1 = water-filled
            [TkbEntityTypes.Obstacle_BarrelSand] = D(5, 1, 0, 5, 54, 0, 2),   // Barrel, sand-filled — HROT Barrels + extra 2 = sand-filled
            [TkbEntityTypes.Obstacle_AssaultBridge] = D(5, 1, 0, 1, 11, 0, 0),   // Assault bridge — SISO Bridge · AVLB
            [TkbEntityTypes.Obstacle_FloatingBridge] = D(5, 1, 0, 1, 12, 0, 0),   // Floating bridge — SISO Bridge · ribbon bridge
            [TkbEntityTypes.Obstacle_Ladder] = D(5, 1, 0, 5, 201, 0, 0),
            [TkbEntityTypes.LiftCar] = D(5, 1, 0, 5, 202, 0, 0),    // Lift car — HROT Obstacle · 202 = a lift car (CE-3613; SISO has none)
            [TkbEntityTypes.TrainCar] = D(5, 1, 0, 5, 203, 0, 0),   // Train car — HROT Obstacle · 203 = a tunnel train car (CE-3617; SISO has none)   // Ladder — HROT Obstacle · 201 = a placed ladder (CE-3723; SISO has none)
            // ⭐ CE-13094 — the boats: Platform · Surface (1.3); categories from the SISO surface table (open-dis7 PlatformSurfaceCategory, read 2026-12-21): 7 Light/Patrol Craft,
            //   11 Landing Craft, 84 Private Motorboat (subcategory 1 = small, up to 7.9 m); countries 225 US, 205 Sweden, 0 none (a civilian boat)
            [TkbEntityTypes.Boat_Swift] = D(1, 3, 225, 7, 0, 0, 0),          // Swift boat — SISO US Light/Patrol Craft (PCF Mk I)
            [TkbEntityTypes.Boat_Cb90] = D(1, 3, 205, 7, 0, 0, 0),           // CB90 — SISO Sweden Light/Patrol Craft (Stridsbåt 90)
            [TkbEntityTypes.Boat_LandingCraft] = D(1, 3, 225, 11, 0, 0, 0),  // Landing craft — SISO US Landing Craft (LCM class)
            [TkbEntityTypes.Boat_Speed] = D(1, 3, 0, 84, 1, 0, 0),           // Speedboat — SISO Private Motorboat · Small (up to 7.9 m)
            [TkbEntityTypes.Boat_JetSki] = D(1, 3, 0, 84, 200, 0, 0),        // ⭐ CE-3899 Jet ski (3.40 m) — HROT Private Motorboat · 200 = personal watercraft (the speedboat's category; SISO has no PWC subcategory in the repo)
            [TkbEntityTypes.Boat_JetSki2] = D(1, 3, 0, 84, 201, 0, 0),       // ⭐ CE-3899 Jet ski (3.30 m) — HROT Private Motorboat · 201 = the second kit (R-1067: its own DIS)
            [TkbEntityTypes.Boat_AssaultRhib] = D(1, 3, 225, 18, 0, 0, 0),   // ⭐ CE-13118 Assault RHIB — SISO US Utility (⚠ the category is backend's pick: not a patrol craft's kit or zones)
            // ⭐ CE-13178 — the small boats: SISO v37 rows where SISO has the boat (category 65 Inflatable Boat; 101 Life-Saving Equipment is SISO's country-less one)
            [TkbEntityTypes.Boat_RescueInflatable] = D(1, 3, 0, 101, 3, 0, 0),   // Rescue inflatable — SISO Life-Saving Equipment · Generic MOB (man overboard) Boat
            [TkbEntityTypes.Boat_Crrc] = D(1, 3, 225, 65, 2, 0, 0),             // CRRC — SISO US Inflatable Boat · Zodiac F470
            [TkbEntityTypes.Boat_FastRib] = D(1, 3, 225, 65, 200, 0, 0),        // Fast RIB (4.7 m) — HROT US Inflatable Boat · 200 = small fast RIB (SISO has only the 9 m / 11 m NSW RIBs)
            // ⭐ CE-5121 — the ferries and the cutter. SISO-REF-010 v37 (read 2026-12-25): surface category 80 = Passenger Vessel, subcategory 2 Cruise Ferry / 4 Ferry;
            //   country 120 = Republic of Korea, 70 = Finland (⚠ unreal-ig's note suggested 178 and 67: 178 is Qatar). The cutter: US Light/Patrol Craft, subcategory 200 = HROT's.
            [TkbEntityTypes.Ship_CarFerryLct] = D(1, 3, CountryTable.SouthKorea, 80, 4, 0, 0),   // LCT car ferry — SISO Passenger Vessel · Ferry (⚠ the country is HROT's pick: the model is a Korean type)
            [TkbEntityTypes.Ship_CruiseFerry] = D(1, 3, CountryTable.Finland, 80, 2, 0, 0),     // Cinderella (Viking Line) — SISO Passenger Vessel · Cruise Ferry
            [TkbEntityTypes.Ship_Cutter] = D(1, 3, 225, 7, 200, 0, 0),       // Cutter with a twin gun turret — HROT US Light/Patrol Craft · 200 (⚠ no class is modelled; SISO's subcategories are named classes)
            [TkbEntityTypes.Ship_Carrier] = D(1, 3, 225, 1, 2, 1, 0),        // ⭐ CE-3818 CVN-65 — SISO US Carrier · Enterprise class · CVN 65 Enterprise
            [TkbEntityTypes.Ship_Small] = D(1, 3, 225, 16, 0, 0, 0),         // ⭐ CE-13116 Small ship — SISO US Auxiliary (⚠ backend's pick: a ~60 m support vessel)
            [TkbEntityTypes.Ship_SuezTanker] = D(1, 3, 0, 82, 200, 0, 0),    // ⭐ CE-3908 Suezmax crude tanker (322 m) — HROT Tanker · 200 (⚠ SISO category 82 Tanker; the subcategory is HROT's: none is named in the repo)
            [TkbEntityTypes.Ship_Tanker] = D(1, 3, 0, 82, 201, 0, 0),        // ⭐ CE-3908 VLCC-like crude tanker (303 m) — HROT Tanker · 201 (R-1067: its own DIS)
            [TkbEntityTypes.Ship_Coaster] = D(1, 3, 0, 81, 200, 0, 0),       // ⭐ CE-3908 Container feeder (64 m) — HROT Dry Cargo Ship · 200 (⚠ SISO category 81; the subcategory is HROT's)
            [TkbEntityTypes.Boat_Patrol18] = D(1, 3, 0, 7, 201, 0, 0),       // ⭐ CE-3908 Patrol boat (18 m, bow 12.7 mm) — HROT Light/Patrol Craft · 201 (no class modelled; the cutter is 225.7.200)
            [TkbEntityTypes.Boat_PatrolM21] = D(1, 3, 0, 7, 202, 0, 0),      // ⭐ CE-3908 M21 patrol boat (22 m, bow + aft 12.7 mm) — HROT Light/Patrol Craft · 202
            [TkbEntityTypes.Facility_DroneTeamPost] = D(5, 1, 0, 30, 201, 0, 0),   // Drone team post — HROT Temporary building structure · 201 = a drone team post, a bunker with antennas (CE-13027; SISO has none)
            [TkbEntityTypes.Station_Hospital] = D(5, 1, 0, 30, 210, 0, 0),                 // ⭐ CE-13294 hospital station — HROT Temporary building structure · 210
            [TkbEntityTypes.Station_Fire] = D(5, 1, 0, 30, 211, 0, 0),                     // ⭐ CE-13294 fire station · 211
            [TkbEntityTypes.Station_Police] = D(5, 1, 0, 30, 212, 0, 0),                   // ⭐ CE-13294 police station · 212
            [TkbEntityTypes.Station_News] = D(5, 1, 0, 30, 213, 0, 0),                     // ⭐ CE-13294 news station · 213
            [TkbEntityTypes.Station_Taxi] = D(5, 1, 0, 30, 214, 0, 0),                     // ⭐ CE-13444 taxi station · 214
            [TkbEntityTypes.Minefield] = D(5, 1, 0, 5, 11, 0, 0),   // Minefield — SISO Minefield, prepared (was HROT 5.0.*.91)
            [TkbEntityTypes.TrafficCar] = D(1, 1, 0, 81, 0, 0, 200),   // SUMO car — HROT Car + extra 200 = SUMO traffic car
        };
    }
}
