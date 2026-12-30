<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the queue table
-->
# STATUS — ship lane queue (`2026-12-30`)

| row | state |
|---|---|
| ✅ **CE-13359** — a man running to his weapon drops prone with nobody firing | **DONE** `a9eaa3ff10`. Three defects: the order carried no gait · `CE-6595` bounded a SUPERSEDED move as if it had ARRIVED · the gangway walk took no gait. Deck Gunner: `Standing`, reflex ABSENT, all the way; quay gunners: gun at t 43 s instead of 75. Realism row `(R4)` PASSES; rails 129/129; parallel 89/89 |
| 📐 **CE-13365** — a disembarked man stays tagged aboard (coordinator steer) | **CAUSE NAMED, not built**: `CarrySystem.cs:251-255` drops `Aboard` but never unseats him, so `EmbarkedStateSystem` never calls `Leave`. ⛔ The fix needs a decision — who owns his position while a crossing plays (DECISIONS_Ship) |
| ✅ **CE-13366** — a `crossing` cue for the checks grammar | **DONE** `8b21bb7d3e`. Latched (a crossing lives ~3 s); red-proved on `pc-side-climb` (`is: OverSide` 1/1 PASS · `is: Ladder` 0/1 FAIL). Design §updated |
| ✅ **CE-16039 / CE-16038** | CLOSED by the user: the water route is swim-to-the-side + the existing seat crossing (already built); the deck walk is parked as polish for big ships |
| ✅ **SMOKE** (R-4443) | `artifacts/smoke-1853`: **77 distinct PASS, 0 FAIL**, 8 `NORESULT` of which **7 passed on resume**; one genuinely stuck (`tut-63b-low-and-hunted`) — noted to coordinator |
| ⚠ **not mine** | `usv-harbour-attack` fails `(F7) the missile boat turns away` — measured RED at the base before any of this work |

## ⏸ **IDLE — waiting for a handoff** *(`2026-12-30`, after `ea5107208c`)*

⭐ Every buildable row of the batch and of the coordinator's steer is DONE and pushed; the one row left needs a decision, not work.

| ⭐ open, and what it waits on | |
|---|---|
| **CE-13365** — a disembarked man keeps `IsEmbarkedTag` | 🔒 **a decision: who owns a man's POSITION while a `LinkTraversal` plays** — the crossing, or `Leave`? ⭐ My lean: the crossing, with `Leave` declining to move a man mid-traversal, and a rail that red-proves against today's behaviour. Cause and measurement in `DECISIONS_Ship.md` |
| **`tut-63b-low-and-hunted`** | stuck `NORESULT` in SMOKE — ⛔ shared staging, cause open, noted to coordinator (not ship's to fix on a guess) |
| **CE-16028/29/30** | open for the user, unchanged |

⭐ Verified at idle: tutorial's `CE-18115` fix to `FirefightBehavior` IS in this tree (via coordinator), so the lane carries no stale copy of its own file.

## ⭐ New handoff: **the showcase's last hundred metres** *(`2026-12-30`, dispatched `5e7a503496`)*

| row | state |
|---|---|
| **CE-13365** | ⭐ APPROVED and BUILT (`ea3d60ef91`), rail red-proved — ⚠ PARTIAL: the remaining path is a **navmesh shore link**, cause named above, not built |
| ⛔ **CE-18116** — the car that catches on a shop corner | 🔒 **NOT SHIP'S** — user, `2026-12-30`: *"do not take the car-blocked-on-the-corner, tutorial lane is taking it"*. ⛔ Do not build it on a later wake-up |
| **CE-18117** — a vehicle does not brake for one standing ahead | ⏳ NEXT. ⭐ drone's note: once this brakes for every standing vehicle, take `WreckAhead` out of the run and keep `WreckOn` + `OnItsStand` |
| **CE-18118** — an ambulance at the RVP jumps 425 m | ⏳ after that; tutorial's reading (UNMEASURED) is SUMO re-inserting its car at the hospital end |
