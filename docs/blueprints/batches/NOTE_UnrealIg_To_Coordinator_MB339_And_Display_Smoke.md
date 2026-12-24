<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS renderer-facing vehicle state (lights §6b is the shape asked for here)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — the IG that draws it (U-50 kits)
-->
# NOTE unreal-ig → coordinator (please route: aero for the type, the owner of vehicle appearance for the smoke, the gateway session for the wire)

**The MB-339 PAN (Frecce Tricolori) and coloured display smoke.** The user, `2026-12-24`: *"can we please import this one? i would like also
a possibility of some colored smoke after the acrobatic aircraft - the start/stop and color to be controlled from the gateway. if import
successfull, please send HROT the requirements so we can implement those"*.

## 1. The model — imported ✅

| | |
|---|---|
| kit | `/Game/Hrot/Vehicles/DA_Air_MB339` (HrotUnreal), one body mesh, textured, canopy as tinted glass; origin under the middle, ground at z 0, nose +X |
| source | "Freece tricolor plane" https://sketchfab.com/3d-models/freece-tricolor-plane-40416a4f50324e9bae5e3f9b1af2c1cf by dirtywalmartbah45, CC-BY 4.0 (credited in HrotUnreal `THIRD_PARTY.md`) |
| size as drawn | length 10.97 m · span 10.2 m (with the tip tanks) · height 3.6 m — the real MB-339: 10.97 · 10.86 · 3.99 |
| the display-smoke nozzle | aft, under the tail cone: hull frame **x −5.3 m, y 0, z 1.3 m** (the tail cone) (the IG's own kit knows it; HROT needs it only if its 3-D map draws the smoke too) |

## 2. Wanted from HROT

| # | what | shaped like | owner (lean) |
|---|---|---|---|
| **S-1** | ⭐ **an entity type** "MB-339 PAN" (jet trainer, fixed wing) with a TKB id and a DIS code — the IG maps it to `DA_Air_MB339` by TKB id, as 415–418 were mapped (`HrotDpsWorld.cpp`) | the Cessna 172 (418): a fixed-wing type that flies the existing aircraft model | aero |
| **S-2** | ⭐ **the display-smoke state on an aircraft**: on / off, a colour, since when | a recorded, unmanaged component beside `VehicleLights` 291 — e.g. `DisplaySmoke` { `On` · `ColourRgba` (uint32) · `Since` (sim time of the last change) }; owner-written, saved, replayed | vehicle appearance (backend) |
| **S-3** | ⭐ **switching it**: a request event carried to the owner (like `LightsRequestEvent` → interaction kind 16), so a station, a scenario trigger and the gateway all use ONE path; ⭐ a trigger verb `SetDisplaySmoke` { on, colour } so a scenario can script a display | `VehicleRequests.SwitchLights` + the SR-74 trigger verbs | vehicle appearance + scenario rules |
| **S-4** | ⭐ **the gateway, out**: `VehicleLook` gains `DisplaySmokeOn` (bool) · `DisplaySmokeRgba` (uint32) · `DisplaySmokeSince` (double, sim time) — sent on change, to a late joiner too | `LightMask` / `RotorChangedAt` on the same topic | gateway |
| **S-5** | ⭐ **the gateway, in** (the user: *"controlled from the gateway"*): a client command `SetDisplaySmoke` { EntityId · On · ColourRgba } that lands as S-3's request | the client commands already in (remote drive, seat switch, the RWS console) | gateway |
| **S-6** | a feature scenario: three MB-339s pass in formation, smoke on at T1 (green · white · red), off at T2; `checks.json` rows on `DisplaySmoke.On` / colour at T1 + 1 s and T2 + 1 s | `va-crew-switches` | aero (or whoever builds S-2) |

**Not asked:** smoke on any other type — but S-2 should not be MB-339-specific (any aircraft, or a ground vehicle, may carry it); no fuel / tank
quantity; one nozzle per aircraft (the Frecce fly one colour per aircraft). If HROT prefers two nozzles or a colour per nozzle, the IG takes
either — say which.

## 3. What the IG does with it (ours, once S-4 is on the wire)

A world-space trail from the kit's nozzle in the received colour, drifting with the wind and fading over ~45 s; it starts / stops at
`DisplaySmokeSince`. ⚠ **A seek in a replay starts a fresh trail at the seek point**: the trail behind the aircraft is its PAST path, which
one sample cannot give — acceptable for a demonstrator, say if it is not.

*Unreal-ig, `2026-12-24`.*
