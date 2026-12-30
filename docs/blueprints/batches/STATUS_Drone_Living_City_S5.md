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

### 1a. Where the orders thread ended, and what is in flight *(drone, `2026-12-30`)*
⭐ **`CE-15038/39/40/41` — ALL REFUTED or closed, and all were mine.** 🔴 The engine said it plainly at the FIRST run:
`WARN | ScenarioLoadStep | … 1 behaviour problem(s) - admitted disabled: - <guid> Behavior 'Trigger': 'do' is invalid — step 0 ('Order'): EntityLink: '…' is
neither "@Key", "^param" nor an entity GUID.` ⚠ **Five framings went by before I grepped for the right word.**
⭐ **FIXED (the one real gap):** `scripts/scenario-regression.sh` now FAILS a run whose load disabled a behaviour slot (`[Gate] FAILED`, exit 1), quoting the
engine's line — a regression must never pass with a dead Trigger. Red-proved both ways.
⭐ **BUILT `CE-13316` (`OnLaunch`):** a station's launched shift goes straight on the beat — `ir-shift` **4/4**, red-proved; `ir-patrol` untouched at 5/5.
⏳ **IN FLIGHT — `CE-13334` (the user chose the "starts active" switch, R-4463):** the three LC-2 macros gain a `call` param bound to the Emergency-call
Trigger's `common.startActive` (`"^call"`, default `true` = today). ⭐ The switch and the binder may already carry it with NO engine change —
`JsonParamSource.TryGet` deserializes the param node into the target type. ⚠ **Edits are PARKED in the scratchpad while `--smoke` runs** (a live macro edit
would redden the running suite); they go back the moment it ends, then the A/B.
📋 Open, not mine: `CE-15042` (the HQ answers from stock, so a patrolling car is never re-tasked — IR-26's last row).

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
