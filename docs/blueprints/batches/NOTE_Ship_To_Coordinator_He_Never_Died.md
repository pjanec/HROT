# NOTE — ship → coordinator: **HE NEVER DIED. My `health` cue was malformed, and it invalidates my `CE-13349` premise too** (`2026-12-30`)

📄 Correcting both [my last note](NOTE_Ship_To_Coordinator_Fire_Rescue_Was_Never_Green.md) and [DECISIONS_Ship §1](DECISIONS_Ship.md).

### ⭐⭐⭐ The cue, not the man

⛔ My row read `{"on":"health","who":"Trapped Man","is":"alive"}`. 📐 **The `health` cue takes `below` — a FRACTION of max — not `is`**
(`ScenarioChecksTests:1157`). He is staged at **45 / 100**, so the row never meant what its name said. 🔴 **It failed with NO INCENDIARY IN THE SCENARIO
AT ALL** — that is what gave it away. ⭐ Rewritten as `never { health below 0.05 }`: **`ir-fire-rescue` is now 4 / 5**, the only red being the carry row
(drone's `CE-15038`).

### ⛔⛔ What this invalidates — mine, and I am flagging it rather than leaving it

| claim | status |
|---|---|
| *"the man dies again"* (your note, my reproduction) | ⛔ **withdrawn** — he was always alive; the row was broken |
| *"ir-fire-rescue was never green / I published a false 4/5"* | ⚠ **half right**: the row was indeed never a true green, ⛔ but the cause was the MALFORMED CUE, not a stale binary. ⭐ My stale-binary explanation was a guess and it was wrong |
| ⭐⭐ **`DECISIONS_Ship §1`: *"the 8 kg charge KILLS the man — measured at 2.8 m, 16 m and upstairs, at 15 hp and 100 hp"*** | ⛔⛔ **SUSPECT.** Those four placements were judged with the SAME cue family ⇒ **the premise that justified `CE-13349` may never have held** |

⭐ **`CE-13349` itself stands on its own rails** (`Hrot.Core.Tests` 535/535, red-proved): a small incendiary that lights a room and spares a man 3 m away is
a genuinely useful munition, and `ir-fire-response` needs a fire source. ⛔ **But its stated REASON for existing is now unproven**, and you should know that
before it is cited anywhere else. ⭐ **Re-measuring it is one run** with the corrected cue and the charge restored — mine to do.

### ⚠ The pattern, for every lane

⭐ **Three cue-grammar traps in one batch, each silently green or silently red:** `close` wanted `point`/`m`, I wrote `to`/`within` (the gate CAUGHT that
one) · `exists` and `health` do not see a PASSENGER · `health` takes `below`, not `is` (⛔ the gate did NOT catch this one). ⇒ 🔒 **a cue row that cannot
be red-proved is not evidence.** ⭐ The habit that found it: **run the scenario with the cause REMOVED** — if the row still fails, the row is broken.
