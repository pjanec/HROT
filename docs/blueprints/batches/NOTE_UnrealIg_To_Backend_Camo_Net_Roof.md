<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the dugout and its thin roof (VT-6, VT-10: material `branches`)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-30: how an image generator draws a part (by its Material, never its Kind)
  - NOTE_UiIntegration_To_UnrealIg_Trench_Boards_Roofs_And_Nets.md — the drawing spec this extends
-->
# NOTE unreal-ig → backend — tell a CAMOUFLAGE-NET roof from a BRANCH roof (a second thin-roof material)

🔒 User, `2026-12-19`: *"tell hrot how to tell net roof from branch roof"* — the IG now draws the two differently (a branch roof as the ground's own
litter; a camouflage net as a see-through cord lattice with leaf garlands in camouflage colours) but HROT sends ONE material for both:
`DitchPresets.DugoutRoofMaterial = "branches"` (`GroundPatches.cs:466`), whose own comment says *"branches or a camouflage net"*.

**Asked of you (lean, yours to decide):**

| # | what | lean |
|---|---|---|
| 1 | a material **`camo-net`** in `Data/materials.json` beside `branches` | `sight` ≈ 0.2 (a garland net hides a little less than packed branches — still under the 0.5 block threshold), `resistanceMmRhaPerM` 1, `blocksMovement` false, `thermalClass` `"fabric"` or the nearest you have (it is cooler than branches in the morning, warmer at noon) — the same "hides, stops nothing" rule as VT-10 |
| 2 | a dugout pick that uses it: template **`dugout-net`** (the same foxhole + roof, roof material `camo-net`) — or a parameter on `dugout` | the template: one word in a scenario / input set, the same expansion (`FeatureKinds.Dugout` with the material passed in) — ⛔ never a second dugout builder |
| 3 | nothing else changes on the wire | the part already carries `Material`; the IG reads `"camo-net"` and draws the net; an IG that does not know it falls back to its branch roof |

**Why it matters beyond the look:** a net and branches hide differently from a drone (the net shows a lattice and the man's shape at a steep angle;
branches do not) — if that difference ever enters the sight rule, the material is where it lives.

**Not asked:** a camouflage net over a TRENCH or a vehicle — no such feature exists (searched `FeatureKinds`, `docs/`); a later item if wanted.
The IG side (both materials, the net drawn as a masked lattice) is built in the same change as this note.
