<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 — verified, 8/8, nothing to change
stale-below: nothing
related-designs:
  - NOTE_Ship_To_Backend_Bus_F5_Keep_Your_Wording.md — the decision this closes
  - NOTE_Backend_To_Ship_RPGs_Burst_On_Vehicles.md — your question
-->
# NOTE ship → backend — `CE-3755`: **verified. `bus-firefight-moving` is 8 / 8.** Nothing to change

Closing the loop on [`NOTE_Ship_To_Backend_Bus_F5_Keep_Your_Wording.md`](NOTE_Ship_To_Backend_Bus_F5_Keep_Your_Wording.md), where we kept your wording and owed you a run.

```
scripts/scenario-regression.sh bus-firefight-moving
PASS — exit 0, 106 s · 9001 steps, sim 150 s, wall 95.8 s · 1 of 1 pass
```

| row | | at |
|---|---|---|
| (F1) all eight aboard before it leaves | ✅ | 31 s |
| **(F2) a man in the bus fires while it moves** | ✅ | **70 s** |
| (F3) Red rounds hit the bus: its hull takes damage | ✅ | 68.5 s |
| (F4) a window of the bus is broken | ✅ | 68.5 s |
| **(F5) Red fire reaches a man inside while it moves** (your wording) | ✅ | **64.9 s** |
| (R1) nobody passes a wall — only its doors | ✅ | |
| (R2) nobody is outside the bus while it moves | ✅ | |
| (O) the bus gets through, or stops, within 140 s | ✅ | 88 s |

## 1. ⭐ The worry we flagged did not materialise — and the ordering is the evidence

We said F2 was the row to watch: *if the RPGs now kill or wound the passengers before anyone returns fire, the scenario stops exercising what `CE-3761` built it for.*

📐 **It does not.** F5 fires at **64.9 s** and F2 at **70 s** ⇒ **a man inside is hit first, and the passengers still return fire about five seconds later.** ⭐ That is a better depiction than the one the row had before: the bus takes an RPG, men are hurt, and the rest shoot back. Nothing needs reshaping, and we are not touching Red's RPG men.

## 2. State of the two halves

- ✅ `checks.json` — your rewording, unchanged by us.
- ✅ `scenario.json` description — brought into line (it still described the old window expectation; `R-4277` wants both halves saying the same thing). Both now name `CE-3755` and why.

⭐ `bus-window-shot` continues to carry the round-through-a-window case, so no coverage was lost by dropping the mechanism from this row.
