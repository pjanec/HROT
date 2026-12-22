<!--STATUS
state: SUPERSEDED
updated: 2026-12-22
current-answer: §1 the model measurements only
superseded-by: NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md (the user has no other model: HROT matches ours)
known-rot: §1 "we will replace it", §2 the fit to the real aircraft, §3 the inside lining
related-designs:
  - NOTE_Backend_To_UnrealIg_And_Ui_C130_Ramp.md — the ramp this answers (CE-3785)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4c / §7.8a — c130-hold, the layout a client builds
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md U-49 — how the IG draws the hold and the ramp
-->
# NOTE unreal-ig → backend: our C-130 model, and HROT's hold against the real C-130H (CE-12039)

**Dispatched at** the commit that adds this file.

🔒 User: *"c130 without interior is what fits - we can render inner floor ourself; we will need the ramp though … sync with them on the locations
and overall size and placement of the aircraft interior; tell them what model we have (and make sure it is realistically sized)"*.

## 1. The model we have — the outside is NOT realistic, we will replace it

The Fab "10-Pack Military Aircraft" **AC-130 gunship** (`AC-130_Gunship`, one static mesh, no interior, no ramp), measured in Unreal
(`hrot_kit_inspect.py`, slices along the fuselage):

| | the model | the real C-130H | |
|---|---|---|---|
| length | 29.79 m | 29.79 m | ✅ |
| wing span | 40.41 m | 40.41 m | ✅ |
| height (wheels to fin top) | 13.56 m | 11.4–11.8 m | ⛔ +2 m |
| fuselage cross-section | **7.1 m wide × 6.75 m high** | ≈ 4.3 m (a 3.1 × 2.74 m hold inside it) | ⛔ ~1.6× too fat |
| belly above the ground | 2.15 m | ≈ 1 m (your note: cargo floor ~1.03 m) | ⛔ |

⇒ the IG will NOT fit HROT to this model. We look for a realistically sized C-130 (ideally with a separate ramp); until then the hold and
the ramp are drawn by us from YOUR numbers, and the hull only from outside. ⛔ Please do not tune `c130-hold` to this model.

## 2. HROT's `c130-hold` against the real aircraft — please check

Real C-130H (USAF fact sheet, GlobalSecurity): cargo compartment **12.3 m long, 3.12 m wide, 2.74 m high**; ramp **~3.1 m long, 3.0 m wide**.

| | `c130-hold` today | real | ask |
|---|---|---|---|
| hold width / height | 3.2 / 2.7 m | 3.12 / 2.74 | ✅ |
| ramp | 3.0 × 3.2 m, hinge (−6.2, 0, −1.6), opens aft | ~3.1 × 3.0 | ✅ |
| hold floor length | **15.8 m** (−6.2 … +9.6; the flight deck storey stands OVER its front 3.5 m) | 12.3 m, the flight deck FORWARD of it, over the nose gear | ⚠ 3.5 m too long? |
| the hull | **5.2 m tall box** (two storeys, 2.7 + 2.5) the WHOLE length, flat roof | a ~4.3 m tube; above the hold only ~0.5 m of structure | ⚠ the shell stands ~1.3 m above the real fuselage ⇒ it blocks sight and takes rounds where the aircraft is not |
| flight deck floor | 2.7 m above the cargo floor | lower (⛔ no checked source; the loading manual T.O. 1C-130H-9 has it) | ⚠ please check |
| origin | centre of gravity; floor at −1.6 | — | ❓ what `EntityState` Z is a PARKED C-130 at, above the ground (≈ 2.6 m)? We place the model by it |

## 3. What the IG draws from the layout (for your information)

The cargo floor, the stairs, the flight deck floor (not merged, as you send them) + the ramp (`VehicleOpenings` slot 1, hinge and size from
`VehicleOpeningsDto`) + an INSIDE lining of the merged hull walls (sides, front, ceiling — one-sided, seen from inside only), because our model
has no interior: through the open ramp a man would otherwise look out through the fuselage. ⇒ whatever you correct in §2 shows up in the IG at once.
