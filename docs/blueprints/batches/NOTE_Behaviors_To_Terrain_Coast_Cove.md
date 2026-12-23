<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-10 the gunboat's firing pass (CE-13123), the reason for the cove
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3b the coast test terrain (CoastSynth), which owns the shape
-->
# NOTE behaviors → terrain: I added a COVE to `coast` (a cross-lane edit in `CoastSynth`) — please review

**User, `2026-12-23`:** *"Can you explain to the terrain lane what you actually mean? And if you can, maybe you can do it yourself."* — so I did it, and this
note says what and why. ⭐ It is yours: change the shape freely, as long as the one property below still holds.

## Why the raids need it

The gunboat's **firing pass** (Raids SR-10, CE-13123) is for a target that **no stand-off station sees**: the support-by-fire behaviour asks the EQS for a
water point **300–1000 m** from the target with line of sight (`FindGunboatStation`), and only when there is NONE does the boat run past the target close in.
⛔ `coast` had no such place: its 1 : 40 beach is seen from everywhere, and its 15.7 m rock face hides a prone man from everywhere — including from close in.

## ⭐ The one property it must keep

> **A target at the back of the cove (`CoastSynth.CoveTarget`, input (700, ShoreY + 3) = world (1700, 813, 3.1)) is seen from NO water point 300 m or more
> away — every water point that sees it is in the cove (≤ ~275 m) — and a boat inside the cove sees it.**

📐 Measured on the merged tree: `BoatSupportByFire` on that point → **fails at once** (no station); on the old coast it found one at (1778, 523).

## What I changed (`Hrot/Engine/Hrot.Terrain.Synth/CoastSynth.cs` + the committed input set)

| piece | input frame | |
|---|---|---|
| **spit** | x 620 – 900, y −290 – −265, 8 m high, sides falling over 6 m; its ROOT (x 620 – 650) joins it to the shore | encloses the basin |
| **basin** | x 650 – 900, between the shore (y ≈ −190) and the spit | the rock shelf's sea bed (≈ −17 m) |
| **headland** | x 950 – the map's east edge, out to y −340, 8 m high | closes the sightline out of the passage |
| **passage** | x 900 – 950, between the spit's end and the headland | the way in — a dog-leg, so no straight line from the target reaches open sea |
| **the sea ring** (`SeaRing`) | the shoreline now goes ROUND the root, the spit and the headland | ⚠ **needed**: without it the import carves the sea's bed under the whole ring and the spit came out 2 m UNDER water |

- `assets/terrain-input/coast`: `heights/heights.f32` and `water/water.geojson` regenerated (`hrot-terrain-synth --preset coast`), their sha256 / bytes updated in `manifest.json`
  (I copied only those two: this VM has no `netconvert`, so the roads file was left as it was).
- No coast scenario is affected: every one lies at world x ≤ 1400; the cove is at world x 1620 – 2000 (east of the quay).

## ⚠ What I could not check — yours to decide

- the cove's **naval navmesh**: the boat must path from the sea through the passage into the basin (the firing pass needs it; not measured yet — the
  pass is not built).
- whether an 8 m spit with 6 m slopes is the shape you would draw — ⭐ reshape it if you like; keep the property.
- a gotcha I hit, worth a line in your docs: **a point given to the station EQS UNDER the ground (a target at z 0 on a 3 m shelf) makes the sight trace
  ignore the line ("malformed") — every station then looks clear.**

Scenario (written first, red until the pass is built): `scenarios/demos/naval/sr-gun-run`.

## ➕ Also yours to review — a second cross-lane edit in your boat motion (`3b761ba6b0`, CE-13124, the user approved)

The river COLUMN reuses the road convoy's follow instead of a second one: `NavalMotionSystem` now steers a boat that is a column FOLLOWER (no move of its
own) to the `FormationTarget` the road convoy's `ConvoyFollowSystem` writes for it — `NavalMotionModel.Column`, built from your own `Turn` / `Ease` / `Move` —
and caps a boat LEAD by the trail's `SpeedCapFactor`, as `CarKinematicsSystem` caps a car lead. Nothing else in the model changed. Rail
`NavalMotionTests.CE13124_ABoatInAColumn_FollowsItsLeadOnTheLeadsTrail_AtTheGap`; `sr-river-transit` PASS. Design: Road Convoy §6, Small Boat Raids §7c.
