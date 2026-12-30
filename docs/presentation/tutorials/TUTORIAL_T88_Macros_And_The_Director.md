<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R78 (this row, CE-13258)
  - TUTORIAL_T21_Triggers_And_Objectives.md — the Rules window from the start: objectives, phases, messages
  - ../../DESIGN_Scenario_Macros.md — OWNS macros, their arguments and keys
-->
# T88 — Macros and the director *(batch 9 row 5, CE-13258)*

## 1 · The models

`test-macro-insert` · `test-macro-insert-order` · `test-director-early` pass (`2026-12-27`). `hsm-channel-e2e` is red (since at least `2026-12-02`), noted to behaviors. ⇒ No scene of a state machine with blueprint guards.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 88.1 | 🖥 | a blank scenario on `bt-range` · *Add Entity ▸ Hostile…* ▸ **counter-attack** ▸ *Place on map* anywhere | This is a director: a rule somebody already wrote. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 88.2 | 🖥 | the ORBAT's third button (the puzzle piece) ▸ *Saved* ▸ **Scenario Macro 1** ▸ *Macro ▸ Arguments ▸ delay* **4** | It has one setting: how long to wait. | ✅ ⚠ named *Scenario Macro 1*, unseen on the map until selected (CE-18096) |
| 88.3 | 🖥 | a *Neutral* **InfantrySoldier** at (150, 100) ▸ *Unit ▸ Details for experts ▸ Key* **CounterAttackFrom** · a *Friendly* man at (60, 60), a *Hostile* one at (70, 140) | And it looks for one name: the place the enemy comes from. | ✅ ⭐ after CE-18095: no form could set a key |
| 88.4 | 🎬 | Preview | Four seconds. There they are. | rows of the first key |
| 88.5 | 🖥 | a second scenario · an **Infantry Squad** at (150, 170) · *View ▸ Windows ▸ Scenario ▸ **Rules*** ▸ **+ Add** ▸ **Bring in … when …** | Now write one yourself. | ✅ TKB 302 |
| 88.6 | 🖥 | *Rule ▸ When ▸ From preset ▸ 5 minutes after the start* ▸ **5 s** | When? | ✅ |
| 88.7 | 🖥 | *Do ▸ Bring in* ▸ *Macro* **forces/red-qrf**, *At ▸ Pick Map* (150, 60) | Who, and where? | ✅ |
| 88.8 | 🖥 | **+ Add step** ▸ **Order** ▸ *Order* **Attack** ▸ *Target ▸ By key (@name)* **RedQRF** ▸ *Position* 150, 160 ▸ **Apply** | They are not here yet. So we order them by name. | ✅ ⭐ after CE-18097 (*By key* did nothing), CE-18098 (*Apply* stayed grey) and CE-18099 (a rule could not order a platoon) ⚠ the step list is a hundred code names: type *Order* (CE-18100) |
| 88.9 | 🎬 | Preview | *When it is after 0:05, bring in the platoon, order it to attack.* | rows of the second key |

## 3 · The answer keys

`scenarios/tutorials/tut-88-macros-and-the-director` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): nothing before 4 s, the team at the marked place at 4.3 s.
`scenarios/tutorials/tut-88b-reinforcements` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): the platoon there and attacking at 5.3 s, a base of fire set and the first shot at 5.5 s.
