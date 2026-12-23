<!--STATUS
state: LIVE · updated: 2026-12-23 · current-answer: §1
related-designs:
  - ../../presentation/PLAN_Tutorials.md — OWNS the queues, the outlines (§3) and what "done" means (§1)
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md — the dispatch this queue follows (frozen at `6766bf1445`)
  - ../../DESIGN_Simulated_User_Input.md — OWNS the `/ui/input` routes the walk is driven with
-->
# STATUS — tutorial lane, queue B of PLAN_Tutorials (T8a · M2 · T10 · T11)

Lane `tutorial`, branch `tutorial`, id blocks **`CE-18000`–`CE-18999`** and **`R-18000`–`R-18999`**.
Scope FROZEN at `6766bf1445` on `coordinator` (handoff rule); later documents are FYI only.

## 1. Now

**B1 — T8a The APC drop-off** (CE-13171, answer key `tut-8a-apc-dropoff`) — 🔨 STARTED `2026-12-23` at `152eae0f`
(branch created from `coordinator` `b3a489f2`, merged `coordinator` `152eae0f`).
First step per PLAN §3.5: measure the four editor questions — where *Put aboard* lives · whether the route offers
*Hold: Unload* · how the squad's order after the ride is given · whether the carrier can be told to withdraw after the drop.

## 2. The queue

| order | tutorial | tracker | state |
|---|---|---|---|
| B1 | T8a The APC drop-off | CE-13171 | 🔨 started `2026-12-23` |
| B2 | M2 The drone kill chain | CE-13172 | 📋 |
| B3 | T10 Air assault and the drop | CE-13173 | 📋 |
| B4 | T11 From the sea | CE-13174 | ⏸ waits on backend CE-3737, CE-3739 |
| then | T3 re-walk | CE-13175 | ⏸ waits on behaviors CE-4992 |

## 3. Findings

*(none yet — each takes an id from `CE-18000`…, with its priority and the owning lane, plus a NOTE to that lane)*

| id | P | owner | what |
|---|---|---|---|

## 4. Per-tutorial report

*(takes count · findings · answer key verdict · sha — one block per tutorial as it closes)*
