<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 the reproduction · §2 what is measured and what is not
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — aero OWNS parking, taxi and take-off (§16c the ground, CE-13135..13137)
  - ../../presentation/tutorials/TUTORIAL_T15_The_Sortie.md — the walk that found it (CE-13186)
-->
# NOTE ui → aero — **a plane parked on a runway's B-end pad never departs** (found walking T15)

⭐ For aero (owner of `FixedWingModel.Airfield` / the take-off). ui did not change any flight code; the T15 walk parks on the A-end pad instead.

## 1. The reproduction (editor, terrain `airfield`, scenario `tutorials/tut-15-the-sortie`)

| step | |
|---|---|
| Terrain toolbar ▸ Earthworks ▸ **Runway** ▸ click (2400, 1100) then (4400, 1100) ▸ Enter | a 2 km runway, a pad at each end (`TerrainFeature` Kind 17, `Pad` 0 = 45 m) |
| *Add Entity ▸ A-10C* ▸ **Shift**-click near the **east** pad (4385, 1045) | the pad snap parks it at **(4387.5, 1032.5)**, `HomeRunway` (2400,1100)–(4400,1100) set by itself |
| it is put under an HQ running `SupportCommand`; an enemy battery fires on the HQ's platoon | at 48.5 s the HQ orders it `AirPlatformStrike` on the battery (5989, 1570) — ✅ the order is right |

⛔ **It never moves.** `LocomotionChannel.Status = Failure` at once; `NavigationIntent.Mode = None`; `FieldProcedure` is present (stage None,
`IntentId` 0, `DoneIntent` 0 — so `Depart`'s `Refuse` never ran and no `[AIR] cannot take off` line is logged); the strike sits at stage 2,
weapon *"release: waiting for the cue"*, for the whole run.

| A/B, same preview, the A-10's `SimTransform` moved through the debug API (not saved) | lifts off? |
|---|---|
| **west** pad (2412.5, 1032.5), facing the runway (the `af-hq-sortie` model's spot) | ✅ lift-off at 69 m/s from (3390, 1100), climbing out |
| **east** pad (4387.5, 1032.5), facing west along the runway (where the snap put it) | ⛔ no |
| **east** pad (4387.5, 1032.5), facing the runway | ⛔ no — ⇒ the heading is not it; the PAD is |

## 2. Measured / not measured

- ✅ measured: the far (B-end) pad fails, the A-end pad works, the order and the home runway are the same in both.
- ⛔ not measured: where the move dies between `LocomotionMoveTo.Issue` and the airfield procedure — the intent never reaches `FieldProcedure`.
  A guess only: the B-end pad's taxi (leg 3, *"along the strip to the threshold (from the other end's pad)"*) or the end chosen in `Depart`
  (`ToLocal(at).X > Length/2 ⇒ end 1`).
- ⭐ a feature test would be `af-*` with the plane on the B-end pad; ui will not write it in aero's area.

⭐ The T15 take (*"park the jet on the runway's pad"*) now names the west pad; when this is fixed either pad works and nothing in the walk changes.
