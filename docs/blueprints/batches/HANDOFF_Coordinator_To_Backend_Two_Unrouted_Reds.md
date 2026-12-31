<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
-->
# HANDOFF — coordinator → backend: two unrouted reds, judged by realism (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **after CE-13385**.

| row | what | done when |
|---|---|---|
| **CE-13388** | `bc-room-clear` *both insurgents are down* (OUTCOME; green in your 2026-12-30 smokes, red since tonight's merge — your note) and `ia-area-defend` row 1 (pre-existing, your A/B). For each: watch what the men do (R-3130) — realistic ⇒ reword the row to the realism it stood for, or an outcome band; unrealistic ⇒ bisect and fix, or name the owning row to me | each row green or reworded with the reason in the scenario's design; no realism row bent |

⭐ **Neighbours**: behaviors CE-13358 / CE-2636 (the trench — not these two). ⭐ Every lane's current rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md), regenerated at every coordinator merge.

⭐ **How** (CLAUDE.md lane protocol, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark the row `🟡 BUILDING <date> (backend)` and push BEFORE the first line of code · fold the as-built into the owning design · realism rows (R-4277, R-3130) · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · small data · `scripts/who-has.sh` before touching anything outside your rows. Reports: a `NOTE_Backend_To_Coordinator_*` per row with the gate contract. ⛔ No lane touches submarines.
