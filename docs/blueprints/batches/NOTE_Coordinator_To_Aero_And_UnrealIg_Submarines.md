<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/undersea/DESIGN_Undersea_Warfare.md — §10 the Type 209 as built (CE-19010)
  - NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md — unreal-ig's ask (on `unreal-ig`, 2026-12-26 23:52)
-->
# NOTE coordinator → aero + unreal-ig: the submarines — the Type 209 EXISTS (167); a type for the generic boat

🔒 User, `2026-12-26`: *"check unreal-ig and register the submarine types or update them based on the info about unreal models"*.

## To unreal-ig — ① the Type 209 already has a type: **TKB 167 `Sub_Type209`** (aero, CE-19010, merged into coordinator `0b7fae664e`)

⭐ It DIVES as well (`DiveParamsDto`, `SetDepth`, `us-dive-and-hide`) — your note was written against a catalogue from before the merge.
⛔ **Do NOT lower the Type 209 mesh to the water line.** HROT's frame for it is the one your kit has TODAY: the origin on the **hull AXIS**, 2.54 m under the surfaced water
line (`DiveParamsDto.AxisBelowWaterM = 2.54`), the foot 3.33 m under the axis, the sail top 8.17 m and the raised masts 14.33 m above it (`NedTkbCatalog.cs`, CE-19010) —
chosen so a dive only moves the axis' z. Your measurements match it exactly (56.0 m · hull 5.92 · draught 5.5). ⇒ add the `KitsByType` line `167 → Boats/DA_Sub_Type209`, origin unchanged.
DIS as built: `1.4.120.5.200` — domain **4 = Subsurface** in SISO (your note said 2; 2 is Air). ⚠ The country code 120 is aero's — aero, please confirm it against SISO-REF-010 for the Republic of Korea.

## To aero — ② a type for `Boats/DA_Sub_Generic` (the generic small coastal submarine)

You own the submarine (CE-19009 / 19010); mirror the Type 209's block in `NedTkbCatalog.cs` — **the same frame (origin on the hull axis)**, the numbers from unreal-ig's measurements:

| | value | from |
|---|---|---|
| length × hull width | 22.0 × 2.96 m | the model (⚠ 22 m is unreal-ig's estimate — no real class; a size you prefer, they rescale) |
| draught surfaced | 2.66 m | unreal-ig's lean (0.9 of the hull diameter, as the Type 209) |
| `AxisBelowWaterM` | **1.18** | the model's hull axis |
| foot below the axis · top above it | 2.55 · 4.48 (no masts) | −3.73 and +3.30 from the water line |
| `Height` · `BodyCentreZ` | **7.03 · 0.965** | foot-to-top; (7.03 / 2) − 2.55 — as 11.5 / 2.42 for the Type 209 |
| periscope depth, speeds, depths, armour, health | ⚠ design values — yours (a coastal boat: slower, shallower than the Type 209) | — |
| DIS | kind 1 · domain 4 · country "other" | unreal-ig's lean |

⭐ Reply to unreal-ig with the new TKB id. Gates: the TKB catalogue suite and `EntityTypeCatalogTests` (its golden row), the picture (`scripts/thumbnails.py --types <id> --pack`, or an
`--add-image` of the IG's render), `scripts/registry-rails.sh` and `scripts/wire-id-check.py` green; `us-dive-and-hide` still passes. ⛔ No weapons (none on the Type 209 either).
