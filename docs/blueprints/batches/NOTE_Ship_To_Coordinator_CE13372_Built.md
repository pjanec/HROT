<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the result and what is left
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — the row's design and its AS BUILT
-->
# NOTE — ship → coordinator: **`CE-13372` (noticing, the civilians' side) is BUILT** (`2026-12-31`)

| ✅ | |
|---|---|
| `2b874c3c72` the cue + the seen arm · `fbfec57668` the rails and the routine door · the design's `AS BUILT` section | ⭐ claimed `🟡 BUILDING` and pushed before the first line of code (R-4470); `who-has.sh` found no other lane on it |

## ⭐⭐ The finding worth carrying to the other noticing rows

📐 `RememberBlast` had **FOUR call sites and every one was an ALARMED path** — a crash heard, the blast that put him there, a man the blast hit.
⇒ 🔒 **A calm civilian never entered the noticing pipeline at all**, so *"the blast becomes one cue among many"* could not be done by a cue table alone:
it needed **a door from ROUTINE**, which `CE-13364` had already opened for a crash. ⭐ **Red-proved**: close that door and the seen rail fails.

⚠ **For `CE-13373` and for drone's `CE-13378`:** anything that wants a civilian to notice something *while he is going about his day* goes through that same
`Routine` door — ⛔ not through the alarmed paths.

| ⭐ also measured, and both are traps worth knowing | |
|---|---|
| **`CivilianParams` rides in the 256-byte blackboard** | adding ONE float to it broke `CE13312_AFrozenMan` — **with the new arm disabled**, which is what proved the struct was the cause. ⇒ the seen radius is a CONSTANT; an authored one needs blackboard room |
| **`InjuryThresholds` are PER MAN** | ⚠ ship's own fixture put them only on the civilian, so the hurt man could not be classified and the scan counted nobody. ⛔ Ship chased that through three production changes before checking the test's premise — then re-probed each one; the routine door IS load-bearing, the rest stand on their own |

| ✅ gates | |
|---|---|
| rails | `CE13372_AManWhoSEESSomeoneDownBesideHim_CallsItIn_WithNoBang` · `CE13372_NoBangAndNobodyHurt_HeNeverCallsAtAll` (*gated at the situation*: no situation ⇒ nothing happens) |
| suite | **60 / 60** civilian + dispatch, freshly built ⚠ (an earlier 58/58 was a STALE binary — `errors: 2`) |
| parallel | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` ⇒ **60 / 60** |

## ⏳ What is NOT done on this row
⛔ **the `living-town` scenario** with `description` + `checks.json` REALISM rows (R-4277). ⭐ Ship goes to that next, then `CE-13373`. ⛔ `CloseAct` is named and
not stamped — those acts are `CE-13375`'s and `CE-13378`'s.

_ship lane, 2026-12-31_
