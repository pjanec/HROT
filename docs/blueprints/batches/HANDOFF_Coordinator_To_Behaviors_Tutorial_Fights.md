<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the tutorial programme these items unblock (§3 T1b, §8 T4 / T4b, §5 the answer keys)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-51 / DA-52 (item ②)
  - docs/DESIGN_Peek_And_Fire.md — §10.10, the blind-fire hold (items ①, ③)
-->
# HANDOFF coordinator → behaviors — the tutorial fights (4 items)

**Dispatched at `e76580d185`** (coordinator). Scope is frozen at that sha; later documents are FYI only. A later document that
invalidates an item ⇒ stop that item and report it; never the batch (R-106).
**Merge first:** `coordinator` (it carries backend's CE-4975 / CE-2584 / CE-4987 and ui's CE-6557, plus the DIS-row merge fix CE-4990).

🔒 The programme: tutorial videos for a military trainer (R-4395 … R-4399). Each item has a regression scenario already
(`scenarios/tutorials/`), run with `scripts/scenario-regression.sh tutorials/<name>` (comma-separated for several).

| # | item | why it is yours | done when (scenario rows) |
|---|---|---|---|
| ① | **CE-4991** — T1's defender never fires once your CE-2588 and backend's CE-4975 are both in (bisected: each alone PASSES, 12.75 s / 17.9 s) | the duel's fire decision; CE-2588 is yours | `tut-1-house-duel` PASS: *"the defender fires from the house"* (and its other two rows) · `tut-1b-house-duel-plan` PASS (all four rows) |
| ② | **CE-4988** — a platoon ordered to Defend spreads its line squads across its sector itself (**R-4399, user-approved**); fold it into DA-51 as the new default (mark the old one superseded) | the platoon play | the T4b key `tut-4b-defend-area-platoon` — coordinator builds it through the UI once ② lands. Expect rows: a line squad fires before the enemy reaches the far crossroads (650, 650) · the enemy never gets within 12 m of it · a man down each side. Work scene: `data/shared/scenarios/tut-walk-t4b` (copy it). The measurements are in [the note](NOTE_Coordinator_To_Backend_Behaviors_Platoon_Defend_T4b.md) |
| ③ | **CE-4989** — since the blind-fire hold shrank to 4 m (CE-2584, right), attackers fire ~95 % of their rounds into buildings, a median 100 m short of a man they cannot see; T4's defence no longer puts anyone down. **Owner moved to you**: the fix is fire discipline (blind fire only at a man just lost, near, or under an order to suppress), not the muzzle hold. Backend's measurement stands | the weapon brain | `tut-4-defend-area` PASS (all five rows; *"the defence draws blood"* is the red one). Measurements: [the note](NOTE_Coordinator_To_Backend_Behaviors_Blind_Fire_Into_Buildings.md) |
| ④ | **CE-3577** (filed by backend) — a lone rifleman on an Attack order is replaced by `FightFromCover` at 0.75 s and never finishes his target | the infantry SOP's contact row | backend's `va-attack-order-live` copy with a rifleman (see the row) |

⭐ ① first: it is a regression on `coordinator` right now (T1 / T1b red). ② and ③ unblock filming T4 / T4b.
⚠ Run each fix under the parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) per CLAUDE.md.
⚠ Report per the gate contract (rule 8): one row per gate, and every red named with its base sha.
