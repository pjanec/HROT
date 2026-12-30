<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R103, CE-13289)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 11, R103)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab this teaches (§5.6 the then picker, §5.8 E1/E6/E7, §5.14 as built)
  - ../../UX/DESIGN_Condition_Editor.md — OWNS the editor *Advanced condition* opens
  - ../../DESIGN_Rules_View_UI.md — OWNS the Rules window the phase and rule come from
  - ../../DESIGN_Unit_Intent.md — OWNS "an operator order holds the plan"
-->
# Tutorial T113 — The mission plan

Walked through the editor UI only (`POST /ui/input`), terrain **test-town**. No scenario file edited but the header description.
✅ Models at the start (PLAN §1): `ua-universal-soldier` · `test-move` · `usv-plans-wait` · `plan-held-by-order` · `tut-1b-house-duel-plan` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 113.1 | 🖥 | New scenario ▸ test-town · **Infantry Squad** ▸ Orders ▸ *+ Add task* **Move** (pick A) · **Hold**, *then after* 1 min · **Move** (pick B) | A plan is a list of tasks. Each one says what ends it. | ✅ |
| 113.2 | 🖥 | a **Rifleman** ▸ **Wait**, *when a unit finishes a task* Infantry Squad 1, task 2 · **Move** | A man who waits for the squad. | ✅ |
| 113.3 | 🖥 | a second Rifleman ▸ **Hold** *when under fire* · **Move** *when strength below* 50 % | React to the enemy, then to losses. | ✅ |
| 113.4 | 🖥 | on the waiting man's Move: *when under fire* + **give up after** 0.5 min | Give up if it never happens. | ✅ |
| 113.5 | 🖥 | **Hold** ▸ *an advanced condition* ▸ Add condition ▸ **this unit** · ammunition is below 50 % | Anything the presets cannot say. | ✅ (fixed) |
| 113.6 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Rules*: **Begin a phase when** it is after 2:30 · **Brief Blue when** after 3:00 (text) · squad tasks *when Phase 1 begins*, *when Brief Blue fires* | Wait for the exercise itself. | ✅ |
| 113.7 | 🖥 | an **Infantry Platoon** ▸ Orders: **Move** — the plan is the group's | A group has one plan. | ✅ |
| 113.8 | 🎬 | Live: change the squad's later task and Apply; **Jump**; **Stop the plan** | Edit while it runs; the current task goes on. | ✅ (walk) |
| 113.9 | 🎬 | Live: right-click the Rifleman ▸ **Add to the plan ▸ Move** ▸ pick | An order added at the end. | ✅ (walk) |
| 113.10 | 🎬 | Live: right-click ▸ **Move**: the plan is *Held by an operator's order*; **Resume plan** | Your order holds the plan until you resume it. | ✅ (walk + key b) |

## 2. What the walk found — all fixed in ui

| P | what | fix |
|---|---|---|
| P2 | task rows read as technical text (*Compound[None](1): Input above*, *The task has run for 1 min*) | the picker's words |
| P2 | *Advanced condition* showed a plan's unit fact as *Custom*, not *this unit* (E5) | `this unit` |
| P1 | a *then* with no rule / unit picked could be applied and would hold the task forever | a problem on the row, Apply refused |
| P1 | **Jump** never offered in Live (only in Preview) | a Live run is a running sim |
| P1 | *Add to the plan* (E7) not built | the unit menu item |
| P3 | the phase picker read *Phase 1 Phase 1* | once |

⚠ Take 10 note: a Move to a point inside a building ends at once (*the order has ended; the unit runs its SOP*) — pick open ground.

## 3. The answer keys

`scenarios/tutorials/tut-113-the-mission-plan` — every *then* gate timed (13 rows, no golden).
`scenarios/tutorials/tut-113b-the-mission-plan-held` — takes 10: an operator order holds the plan past its gate; Resume releases it (5 rows).
