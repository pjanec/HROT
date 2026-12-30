<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the queue, §2 what is delivered
-->
# STATUS — drone lane

## 1. The queue *(the hourly self-wake-up reads this file)*
| # | | |
|---|---|---|
| ⭐ **NOW** | [Orders and the macro call](HANDOFF_Coordinator_To_Drone_Living_City_Orders_And_Macro_Call.md) — dispatched `724db045fc` | **row 1 `CE-15038`**: ONE investigation behind TWO stuck scenarios — a station-launched car never takes an ordered `CityPatrol`, and ship's firefighter never takes an ordered `CarryCasualty`. Find the rule that decides whether an order is TAKEN; fix it in behaviors' command code (cross-lane, said in the commit) or make the launch / FireResponse set up what it needs. ⛔ no second order path. **row 2 `CE-13334`**: the macros' `call: auto \| none` — ⭐ **option A approved** (DECISIONS §9) |
| ⏳ waiting on another lane | `CE-13318`'s hospital end = **ship's CE-13348** (unload + admission). ⛔ drone builds no unload of its own |
| ✅ smoke | **75 / 76, 0 VOID** (`20261229-231357`). The one red, `ua-rpg-window` *"fires a second rocket"*, is **another lane's and already reported by them** (`91f9a528a1`, behaviors/hill-attack: *"the IFV fires back at 11.38 s"*) — an OUTCOME row under R-3130, not drone's |
| 📋 older, still LIVE | [Tutorials Batch 1](HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md) · [Batch 2](HANDOFF_Coordinator_To_Drone_Tutorials_Batch_2.md) — ⚠ both already walked earlier in the programme; left LIVE for coordinator to close |

### 1a. Row 1 (`CE-15038`) — where the investigation stands *(drone, `2026-12-29`)*
⭐ **The gate is found; the value is not yet measured.** An order is admitted by `BehaviorIngressSystem.Admit` → `AdmitsWithReactions`, and the deciding rule is
`BehaviorOriginRank`: **Sop 1 · Superior 2 · Operator/Unmarked 3 · Possession 4**. ⇒ a `Superior` order (what a Trigger and a commander send) is REFUSED by anything
already running at rank ≥ 3. 📌 The same gate's refusals are already visible in the logs (*"refused Sop assignment … it runs behaviour X at Superior"*).
⭐ **The hypothesis to measure next:** a station-launched car (and ship's firefighter) is running something at `Unmarked`/`Operator` (3), so the later `Superior`
order loses. ⛔ Not yet confirmed — the first line of `Admit` also refuses any non-`Self` order to a DEVICE, which is a second candidate.
⭐ **The probe is written and waiting** (`/tmp/claude-0/s/526494763803/scratchpad/order-probe/`): launch a car at 5 s, order it `CityPatrol` at 40 s, and read
`BehaviorState.Origin` before and after. ⚠ Kept OUT of the repo on purpose — by design only one of its rows can pass, so committing it would red the full set.
⭐ **Ran `2026-12-30`: REPRODUCED TWICE** (launched-then-ordered, and dispatched-then-ordered) — the car takes neither. ⛔ **Which of the two candidate rules
(origin RANK vs the DEVICE line) is still NOT measured**, because the `task` / `field` cues cannot read that car's `BehaviorState` at all — even `is: "Idle"`
does not match. ⏭ **Next: instrument `BehaviorIngressSystem.Admit` to log its refusal reason** (the method that cracked CE-15037), then fix it in its owner and
NOTE ship.

## 2. Delivered this session *(all pushed, all scenario-proved, all red-proved)*
| row | proof |
|---|---|
| `CE-13317` the watch orbit | `ir-helicopters` **8/8** · the orbit rides the ONE search circle (⛔ `AirFollower`'s is fixed-wing only — measured) |
| `CE-13318` the air ambulance | `ir-air-ambulance` **8/8** incl. the stretcher load through `LoadCasualty` |
| `CE-13333` the witness call | `pl-witness` **8/8**, and **6 rows fail** with the witness off |
| `CE-13316` the police patrol | `ir-patrol` **5/5**, **3 rows fail** without the behaviour |
| flight reds `D-1` / `D-2` | both green; D-1 was the SCENARIO's premise, not GCAS |

## 3. Filed, not hidden
`CE-15035` **refuted** (my own scenario killed the casualty) · `CE-15036` the inverted-recovery rail · `CE-15037` **fixed** (an HSM guard is read-only; `Fear.LastClass` forgets) · `CE-15038` **open, now row 1** · component ids 476–495 exhausted → [NOTE to backend](NOTE_Drone_To_Backend_Component_Ids_Exhausted.md)
