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
