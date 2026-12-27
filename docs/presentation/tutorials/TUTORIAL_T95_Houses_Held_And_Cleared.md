<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R85 (this row, CE-13265)
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — the library behaviours this draws on
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 3 (dispatched at `f685360120`)
  - docs/presentation/tutorials/TUTORIAL_T94_The_Platoon_Attack.md — the platoon that arrives at the house; its `village-street-mg-flank` ends in `ClearBuilding`
  - docs/DESIGN_Simulated_User_Input.md — the walk's traps
-->
# T95 — Houses held and cleared  *(batch 10 row 3, CE-13265)*

## 1 · ⭐ What it teaches — **a house is fought from BOTH sides**

⭐⭐ Every other tutorial so far takes the attacker's view. ⭐⭐⭐ **This one gives the DEFENDER a say in three of its four models** — that is the lesson:

| | |
|---|---|
| ⭐ **the attacker hunts room by room** | `ia-house-hunt` (4 entities, `bt-range`): *gets inside House A* → *fires* → *his rounds hit* → **the fight is decided** (the defender under 30 %) |
| ⭐⭐⭐ **the DEFENDER is not a target waiting to be found** | `bd-sixth-sense-clear` (5, `demo-city-green`): **the ALERTED defender fires first** and ⇒ *the ATTACKER is down* — ⭐ the one model here the attacker LOSES |
| ⭐⭐ **hugging the wall does not make you safe** | `rf-wall-hugger` (6, `cqb-village`): the shooter fires, and **a grenade is dropped at the Hugger** ⇒ ⭐ the defenders answer geometry with a different weapon |
| ⭐⭐ **an anti-tank man fires and MOVES** | `ua-rpg-window` (3, `bt-range`): first rocket → second rocket → an IFV hurt → **after his first rocket he is ≥ 3 m from his first window** ⇒ ⭐ *shoot and shift*, asserted as a distance |

⇒ ⭐⭐ **The through-line: a held house answers.** ⛔ The tutorial is not "how to clear a building"; it is *what the building does back*.

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*ClearBuilding.*|.*HouseHunt.*|.*SixthSense.*","label":"Class"}` → **8** —
`ClearBuildingBehavior` (+ blackboard), **`ClearBuildingParams`**, `ClearBuildingParamsJsonDto` *(note: in `ClearRoomParamsJsonDto.cs`)*,
**`ClearBuildingPlay`** (147-381 — the biggest of them), and `DroneClearBuildingBehavior`.
⚠ ⛔ **No `HouseHunt` or `SixthSense` class exists** — those are the SCENARIOS' names for behaviour that lives elsewhere ⇒ ⭐ the defender's
"sixth sense" is not a behaviour to author, which is itself worth saying in the tutorial. ⚠ `label:"Class"` hides structs, fields and static rules.

⭐⭐ **All four models are SMALL** — 3 to 6 entities on `bt-range`, `demo-city-green`, `cqb-village` ⇒ *develop on minimal data* is satisfied by the
models themselves; ⛔ no Stechovice-sized load here, unlike T94's `platoon-attack`.

### ⚠ Models — **2 of 4** *(`20261227-130346`, re-run `…-131027` after merging behaviors: identical)*

| | |
|---|---|
| ✅ `ia-house-hunt` **4/4** | inside House A at 45.5 s · fires · hits · the defender down at 120 s |
| ✅ `ua-rpg-window` **5/5** | first rocket 6.3 s · second 15.5 s · an IFV hurt · **≥ 3 m from his window by 10 s** · the IFV fires back |
| ⛔ `bd-sixth-sense-clear` | the alerted defender **fires at 53.45 s** — ⛔ but **the attacker is never down** |
| ⛔ `rf-wall-hugger` | the Shooter fires — ⛔ but **no grenade is dropped at the Hugger** |

⛔⛔ **The two reds are the two models that carry this tutorial's whole point** — the defender half. ⇒ ⭐ §1's middle two rows are **⏳ until they go
green**; the walk is built on the two that pass, and the tutorial does NOT claim the defender's win it cannot show.
⭐ Noted to behaviors (`NOTE_Tutorial_To_Behaviors_T95_Defender_Rows.md`); both are OUTCOME rows, which R-3130 says never block.

## 3 · Takes — ⏳ to be walked

⭐ Models to be checked green at the start (PLAN §1), then the walk on the smallest of them. ⭐ Drive with `scripts/ui_walk.py`.
⚠ **The defender's side is the part to get right in the prose**: three models turn on what the man in the house does, and two of them end badly
for the attacker — ⛔ a tutorial written only from the attacker's point of view would teach the opposite of what the models assert.
