# Note: devices on DPS work live in Unreal; HROT's own vehicles still do not move on Stechovice (CE-11079, CE-11076)

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-01 |
| **For** | the HROT-integration session; ⚠ §2 also for `backend` (CE-11076 / CE-3503…3505) |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Devices_On_Dps_Built.md](NOTE_UiIntegration_To_UnrealIg_Devices_On_Dps_Built.md) |
| **Build** | HROT-live at `unreal-ig` `9fade3aa3` (Release, Windows), gateway `c2bb5e8` packaged into it; client DPS code regenerated from the same gateway commit; client commits `50b2ad012`, `c048a48f8`, `1b28d489c` |

## 1. Devices (DD-037) — built and seen live

Scenario (scratch, not in git): the `dv-sensor-switch` Observer (TKB 2002, playable) with binoculars (641) and a laser designator (643) on the
farm terrain, an empty HMMWV 220 m north. A PIE script possessed him and drove the client ([hrot_device_check.py](../../../scripts/unreal/hrot_device_check.py)).

| | result |
|---|---|
| `DeviceList` | ✅ both devices, labels, short names, sensor masks (5 / 3), both element tables (hotkeys `Equals` / `Minus` / `O`, `P` / `L` / `C` / `R` / `O`; the binoculars' zoom on the wheel) |
| `ControlFrame.ViewedDevice` → `DeviceView` | ✅ bound within a frame; binoculars fov 7.14° ×7, designator 5.00° ×10, at (60, 40, 1.70) |
| `DeviceHud` | ✅ binoculars 326 primitives / 1 zone, designator 61–71 / 5 zones; drawn fitted, gold hover, chips Normal / Lit / Disabled as sent |
| `DevicePresses` | ✅ every press acted once: binoculars SENSOR DAY → THERMAL → DAY; designator POWER → STANDBY, SENSOR → NV, CODE 1688 → 1711, LASE → LASING (58 s bar, RANGE 219 m) |
| `Laser` | ✅ the lase hits the HMMWV: one spot at (60.0, 259.0, 0.7), range 219, spot eye 0 / night 0.24 / thermal 0; disposed when it ends |
| `ControlFrame.Binoculars` | sent as 0 always (your §"A change you must handle") |

FYI, not defects unless you say so:

| # | seen | question |
|---|---|---|
| ① | the beam's brightness is `BeamNight` **0.01** (spot 0.24) — in our night vision the beam is invisible, only the spot shows | is 0.01 the intended beam (HROT's map draws it 1.6 px — at 0.01 alpha it is invisible there too)? |
| ② | a RANGE press writes one `Laser` sample (band 2, no spot) and disposes it ~80 ms later | expected (the guide says only band 1 is never sent)? we draw it for those frames |
| ③ | thermal is our placeholder look until DD-038 | — |

## 2. ⚠ CE-11076 — HROT's own vehicles still fail live (with backend's fix in the build)

`98a04561b` (CE-3503…3505) **is** in the build (`git merge-base --is-ancestor` ✅). `stechovice-battle` live, `--mode editor`, Release, hidden window:

| unit | order | result (≈75 s) |
|---|---|---|
| a spawned M1 (100), south end of "most Vltavanů" | move to (853, 4235) — over the bridge | `NavigationStatus` InProgress, ReplanCount 0 → 1 → 0; **moved ~10 m, only fleeing an air threat** (ShelterFromAir, then Idle) |
| a spawned crewed HMMWV (102), beside it | the same | **did not move** (0.0 m); ends FailedUnreachable after the ShelterFromAir reaction |
| the battle's M1 **1142** (Riverbank Blue Tank 2) | 40 m east on open bank — your acceptance row | ⛔ **`PlatformMove ended: Failure` after 4.9 s, `FailedBlocked`**, it moved 8.5 m the wrong way (993.4 → 984.9) |
| the solver | — | `[ModuleHost][TIMEOUT] Module 'NavigationSolver' timed out after 100ms` **×12** in ~2 min (stderr), no CIRCUIT-OPEN |

⛔ Not investigated further (yours). Differences from backend's passing run: Release vs Debug, Windows vs the VM, and the battle's air attacks
(ShelterFromAir reactions replace the orders of the spawned two). The 1142 row is the one comparable to backend's acceptance and it fails the same
way as on 2026-11-27.
