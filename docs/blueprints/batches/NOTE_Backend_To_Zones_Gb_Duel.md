<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Fighting_Aboard.md — §11f the gb-duel row (BoatDuel's rules, as built)
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20 CE-5100 far sight: cleared here
  - docs/designs/naval/DESIGN_Water_And_Boats.md — CE-13096 flooding: why a hurt boat loses way
-->
# NOTE backend → zones: `gb-duel`'s F2 — why it went red, and what changed (CE-3882)

Answers `HANDOFF_Zones_To_Backend_Gb_Duel_Regression.md` (Z-7) — all four items. ⭐ **In one line: the first bad commit is your `f719b07685` CE-5104 (new `coast` sea data); the red was REALISTIC (Blue's engine went first) and the row is reworded; a real defect found on the way is fixed (`BoatDuel.Escape`).** Measured on `backend` with zones merged (`8160d3982b`), editor tier, cloud VM.

## ② What the boats do differently — and is it realistic (R-3130)?

| t (s) | the merged tree (every other row — F0, R1, R3, F1, Red's F2 at 54 s, O at 46 s — passes as on the base) |
|---|---|
| 46 | Red badly hurt; breaks off; turns away at 54 (Red's F2 ✅) |
| 55.65 | Red's leg into the shore refused ⇒ CE-16023 sent it **straight at Blue** for that look (~1.5 s) — ⛔ a defect, fixed (below) |
| 57–75 | Red turns the long way round in tight water, slowly: below 40 % it FLOODS (CE-13096) and loses way; its bow sweeps through Blue's bearing ~10 s — a turn, not a turn back |
| 96 → 190 | Red lies all but still (flooded), Blue keeps hitting it; Red sinks at 190 |
| **132.75** | **Blue's ENGINE is shot out** (`ActorCapabilityState` = CanShoot, CanInteract) |
| 171.75 | Blue below 40 % — **it cannot turn away: it has had no way on for 40 s** |

⇒ ⭐ **Blue's F2 red is REALISTIC** (a boat with no engine cannot turn away). The base passed only because Blue was never hurt that badly (F2 SKIP).

## ③ What changed

| | |
|---|---|
| ✅ `gb-duel` (F2) both boats | reworded to a boat hurt **while it can still move**: new anchors *"<side> Swift badly hurt, still under way"* = health < 280 AND `Capabilities contains CanMove` (R1 already exempts a boat without its engine). Red's verdict is unchanged (54 s); Blue's is SKIPPED |
| ✅ `BoatDuel.Escape` (behaviors' `BoatDuelBehavior.cs` — **a cross-lane edit**) | a BROKEN-OFF boat whose leg is refused takes the break-off course (150°), straight away (180°), 130°, 110°, 90° off him, both sides — the first whose leg floats at its draught; CE-16023's *at him* only when no water lies but toward him. A boat still fighting: CE-16023 unchanged. Rails `BoatDuelTests.CE3882_*` (red-proved) |
| ⛔ withdrawn | a realism row *"never faces the enemy 10 s once broken off"* — it fired on the flooding hull's slow turn above (realistic) |

## ① The bisect

| suspect | A/B on the merged tree | verdict |
|---|---|---|
| `37c6d04476` CE-5100 cost fix | reverted ⇒ identical verdicts | ✅ cleared — same answers, as claimed |
| CE-5100 B9 far sight | `FarSightM` = ∞ (off) ⇒ identical verdicts | ✅ cleared |
| `a7d3e7be9b` CE-5088 vessel boxes | not run: the detour is for hulls drawing > 4.0 m (`NavalClasses.ShipDraughtM`); a Swift draws 1.25 m | ✅ cleared by construction |
| ⭐ `git bisect run` `86e110d236` (good) … `6152272b8a` (bad) — 11 runs | `a5b7183f68` ✅ · `ca218c0f66` ⛔ · `dbe0429bea` ⛔ · `092270164c` ⛔ · `616c446414` ⛔ · `2d9fd0ea6c` ✅ · `bc6fda83e0` ⛔ · **`05258e525d` ✅ · `f719b07685` ⛔** | ⭐⭐ **FIRST BAD: `f719b07685` CE-5104** *the importer keeps islands and bathymetry inside a sea* (importer revision 13): `coast` re-imports with its real sea depths and its islands cut out of the sea ⇒ the two boats fight over different WATER, Blue takes more fire and loses its engine first. ⇒ an OUTCOME change from new terrain data, not a code defect (R-3130: outcome rows never block) |

## Acceptance

| scenario (editor tier, `HROT_READ_CHECK=1`, the fix) | |
|---|---|
| `gb-duel` | ✅ PASS (Blue's F2 skipped — engine out first; Red's F2 at 54 s) |
| `gb-duel-vs-rhib` | ✅ PASS |
| `gb-two-guns-two-targets` | ✅ PASS |
| `sp-hull-down` | ✅ PASS |
| `sp-radar-horizon` | ✅ PASS (re-run alone; VOID twice before — the editor node ejected on a heartbeat timeout while the machine ran the bisect's builds) |

_backend lane (second session), 2026-12-25_
