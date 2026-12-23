<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — OWNS the queues, the outlines (§3) and what "done" means (§1); THIS file only dispatches queue A
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md — the second walker (the new tutorial lane), in parallel
-->
# HANDOFF coordinator → ui: walk tutorial queue A (M1 · T9 · T12)

Dispatched at `6766bf1445` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only.

🔒 User, `2026-12-23` (R-4434): *"let's do one by one by ui lane. Or if it's possible to use 2 lanes at once, it would help as well."* — you walk
queue A; the new **tutorial** lane walks queue B at the same time ([its handoff](HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md); moved ship → drone → tutorial `2026-12-23`). It files the editor gaps it finds to you.

## Do

Read [PLAN_Tutorials.md](../../presentation/PLAN_Tutorials.md) §1 (what done means) and §2a (your queue). Then, ONE AT A TIME, in order:

| order | tutorial | outline | tracker | answer key |
|---|---|---|---|---|
| A1 | M1 Dig in | §3.2 (+ [Modern Front §3](../../presentation/TUTORIAL_Modern_Front.md)) | CE-13168 | `tut-m1-ground` |
| A2 | T9 Underground | §3.3 | CE-13169 | `tut-9-underground` |
| A3 | T12 Mines and weather | §3.4 | CE-13170 | `tut-12-mines-and-weather` |

For each: merge `coordinator` · set its row in §2a to 🔨 and push · walk Build through `/ui/input` only ([Simulated User Input](../../DESIGN_Simulated_User_Input.md)),
3-D map first · write `docs/presentation/tutorials/TUTORIAL_<id>_<Name>.md` (the takes) · Preview and judge realism · save the answer key from the
editor, add `checks.json` + golden · `scripts/scenario-regression.sh <key>` green · set the row ✅ with the sha · push · next.

## The rules that matter here

- ⭐ **You own the editor:** a P1 gap in a tool you own (Earthworks, Ladder, Minefield, Weather Region, the forms) — fix it in place (R-4393: fill
  the gap, do not reorganise), with its own rail, then carry on. A gap in a behaviour or the simulation is a tracker row from YOUR block plus a NOTE to its lane.
- ⛔ No scenario-file edits and no authoring HTTP routes while building — they hide the very gaps the walk is for. Read-only `GET`s are fine.
- ⭐ A blocked step never ends the walk: file it, go round it, finish what can be finished (R-106).
- ⛔ No screenshots in git; frames go to chat.
- Write ONLY your own rows of PLAN_Tutorials §2a and your own tutorial files — queue B is editing §2b in parallel.

## Gates and report

The new answer key + `scripts/scenario-regression.sh tut-1-house-duel tut-2-squad-house tut-4-defend-area` (the editor tutorials still pass).
Editor code you changed: the gate report contract (CLAUDE.md rule 8). Report per tutorial in your STATUS: the takes count, the findings (id · P ·
owner), the answer key's verdict, the sha.

**Ids:** CE-13168…CE-13170 are the walks. Any finding takes an id from ui's block.
