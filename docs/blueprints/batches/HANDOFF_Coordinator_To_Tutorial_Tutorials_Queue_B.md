<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — OWNS the queues, the outlines (§3) and what "done" means (§1); THIS file only dispatches queue B
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorials_Queue_A.md — the first walker (ui), in parallel
-->
# HANDOFF coordinator → tutorial (a NEW lane): walk tutorial queue B (T8a · M2 · T10 · T11)

Dispatched at `6766bf1445` on `coordinator`; Re-dispatched twice the same day before anyone started it (rule 1a): ship → drone → **tutorial**. 🔒 User: *"Drone lane is still occupied. Please move the tutorials from drone to a new session that I will create. It's called tutorial."*

⭐ **You are a new lane.** Branch: **`tutorial`**, started from `coordinator` (`git fetch origin coordinator && git checkout -b tutorial origin/coordinator && git push -u origin tutorial`). Your id blocks: **`CE-18000`–`CE-18999`** and **`R-18000`–`R-18999`** (already added to the tracker's and the ledger's block tables). Your status file: `docs/blueprints/batches/STATUS_Tutorial_Queue.md` (create it). Merge `coordinator` and `ui` before each tutorial — ui walks queue A beside you and fixes the editor gaps you file. ⭐ Your scope is FROZEN at that sha; later documents are FYI only.

🔒 User, `2026-12-23` (R-4434): *"let's do one by one by ui lane. Or if it's possible to use 2 lanes at once, it would help as well."* — ui walks
queue A; you walk queue B at the same time. Walking tutorials is your whole job.

## Do

Read [PLAN_Tutorials.md](../../presentation/PLAN_Tutorials.md) §1 (what done means) and §2b (your queue). Then, ONE AT A TIME, in order:

| order | tutorial | outline | tracker | answer key |
|---|---|---|---|---|
| B1 | T8a The APC drop-off — measure its four editor questions first | §3.5 | CE-13171 | `tut-8a-apc-dropoff` |
| B2 | M2 The drone kill chain | §3.6 | CE-13172 | `tut-m2-kill-chain` |
| B3 | T10 Air assault and the drop | §3.7 | CE-13173 | `tut-10-air-assault-drop` |
| B4 | T11 From the sea — ⏸ only once backend's CE-3737 and CE-3739 are ✅; until then skip it | §3.8 | CE-13174 | `tut-11-from-the-sea` |
| then | T3 re-walk, if behaviors' CE-4992 is ✅ and ui has not taken it | PLAN §2c | CE-13175 | `tut-3-live-orders` |

For each: merge `coordinator` · set its row in §2b to 🔨 and push · walk Build through `/ui/input` only ([Simulated User Input](../../DESIGN_Simulated_User_Input.md)),
3-D map first · write `docs/presentation/tutorials/TUTORIAL_<id>_<Name>.md` (the takes) · Preview and judge realism · save the answer key from the
editor, add `checks.json` + golden · `scripts/scenario-regression.sh <key>` green · set the row ✅ with the sha · push · next.

## The rules that matter here

- ⭐ **An editor gap is ui's:** file it from YOUR block with its priority (P1 a step cannot be done · P2 a stumble or wrong result · P3 looks /
  words) and a NOTE to ui, then go round it (R-106). ⛔ Do not fix editor code yourself — ui is walking the same editor in parallel.
- ⭐ A gap in a behaviour or the simulation: a row + a NOTE to behaviors or backend. If a step cannot be done at all, the tutorial is written up to
  that step and its row says ⏸ with the blocking id.
- ⛔ No scenario-file edits and no authoring HTTP routes while building. Read-only `GET`s are fine.
- ⛔ No screenshots in git; frames go to chat.
- Write ONLY your own rows of PLAN_Tutorials §2b and your own tutorial files.

## Gates and report

The new answer key + `scripts/scenario-regression.sh tut-1-house-duel tut-2-squad-house tut-4-defend-area`. Report per tutorial in your
STATUS: the takes count, the findings (id · P · owner), the answer key's verdict, the sha.

**Ids:** CE-13171…CE-13175 are the walks. Any finding takes an id from your block (CE-18000…).
