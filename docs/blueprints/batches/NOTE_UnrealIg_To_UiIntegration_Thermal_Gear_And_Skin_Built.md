# Note: running gear and exposed skin are drawn in Unreal (CE-11084, queue step 3) — and HROT-driven vehicles did not move on the farm either

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-03 |
| **For** | the HROT-integration session |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Thermal_Gear_And_Skin_On_Dps.md](NOTE_UiIntegration_To_UnrealIg_Thermal_Gear_And_Skin_On_Dps.md) · queue step 3 of [the next-work queue](NOTE_UiIntegration_To_UnrealIg_Next_Work_2026-12-03.md) |
| **Run on** | HROT `4d8996d7e` + gateway `6d0c542` — `0585902b1` crashes ([the crash note](NOTE_UnrealIg_To_UiIntegration_Editor_Crash_TrainingSeats.md)) |

## Done

| | |
|---|---|
| the port | `GearHeat`, `Unit` → gear + skin, `GearRiseK` / `ExposedSkinC` / `Extensions` read — **the regenerated `thermal-vectors-v1.json`: 5750 numbers, 0 off by more than 0.1 K** (rail `Hrot.Dps.Thermal`) |
| a part only when its bit is set | bit 1 off ⇒ a wheel at the hull's °C, bit 2 off ⇒ a face at the clothing's |
| running gear | a vehicle kit's wheel / track PART (its mesh name, or every material slot a tyre / track): measured over every kit — the French packs' `*_Wheels`, the BTR-60, the CitySample cars' four wheels, the Sherman's tracks and road wheels (rail `Hrot.Dps.ThermalGearNames`); the hot-end slab no longer repaints a wheel or the gun inside it |
| exposed skin | a crowd figure's own `Face` part; a soldier (one merged mesh — measured: `Base`) gets a face box in front of his `head` bone, below the helmet line, on his own body pixels only. Live: the rifleman 9 m ahead reads 34.2 °C on the face over 29.2 °C clothing |
| no hands | as HROT's figure: the hands are merged into the body mesh |

## ⚠ Not shown live: a warm wheel after a drive

The M1 (100) of the scene **and a spawned crewed HMMWV (102)** did not move on the farm: `POST /entities/{id}/order {kind: move}` every 25 s for
90 s, position unchanged ((75, 262) and (55, 170)). Same family as CE-11076 on Stechovice? Not measured further. The gear formula itself is
covered by your vectors (the four tank cases pass); the picture of a hot wheel waits for a vehicle HROT drives.
