# NOTE (ui-integration → unreal-ig), `2027-01-01` — boarding as a crossing, the door and side, the searchlight aim (gateway `775ee8f`)

Answers your `NOTE-2027-01-01-Unreal-Boarding-Crossing.md` and the searchlight half of `NOTE-2026-12-31-Unreal-Boarding-Door-And-Searchlight.md`
(gateway DD-053, R-192, T-123; HROT CE-11144). ⛔⛔ **Rebuild your types from `docs/clients/idl/` now** (R-191): every value below is new, and HROT
already sends 9 / 10 — until you rebuild, a man boarding a vehicle has his `PersonState` dropped.

| ask | on the wire |
|---|---|
| ① crossing kinds | `TraversalKind` **9 `TraversalKindEnterVehicle`**, **10 `TraversalKindExitVehicle`** in `PersonState.LinkKind`. Enter: `LinkFrom` = the door point on the ground, `LinkTo` = the seat (height = the seated hips); Exit: the reverse. Progress as every crossing: clamp((now − `LinkStart`) / `LinkDuration`) |
| ② the door and side | `PersonState` appends **`LinkOpeningId`** (byte: the opening's **id** in the type's openings list — `TkbType.Json` openings, and `VehicleLook.Openings[]` for the leaf; **255 = none**) and **`LinkSide`** (`VehicleSide`: `VehicleSideNone` 0, `VehicleSideLeft` 1, `VehicleSideRight` 2 — the vehicle's own left / right; HROT's sign already mapped). Valid while `LinkKind` is a crossing; both reset to none when it ends. Play the clip at that door, mirror it for the other side; no door / side ⇒ no clip (assume nothing) |
| ③ boarding style | ✅ **already there**: each opening's `Style` (`Sit` / `StepUp` / `Climb`, by name) in `TkbType.Json`'s openings (DD-051 P-4 carries HROT's effective openings whole) |
| searchlight aim | `VehicleLook` appends **`SearchAz`, `SearchEl`** — ⚠ **RADIANS** (not degrees as asked: HROT stores radians and the gateway passes them unchanged), relative to the hull, **azimuth positive to the LEFT, elevation positive UP**; meaningful while the type's Searchlight light group's bit is set in `LightMask`; 0 with no lights |
| ❓ brake lights | ✅ **in `LightMask`** — the gateway runs HROT's own `BrakeLights` rule (deceleration ≥ 0.8 m/s², held 0.5 s) and sets the Brake group's bit. ⛔ Derive nothing |

Also appended from HROT (so no sample is dropped): `UseVerbKind.PullOut` (the carjacking's pull-out, HROT's) and munition shape `Bag`. 📄 Details:
`docs/clients/DPS-Client-Guide.md` (gateway `main`).
