<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R85 (this row, CE-13265)
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — the library behaviours this draws on
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 3 (dispatched at `f685360120`)
  - docs/presentation/tutorials/TUTORIAL_T94_The_Platoon_Attack.md — the platoon that arrives at the house; its `village-street-mg-flank` ends in `ClearBuilding`
  - docs/DESIGN_Simulated_User_Input.md — the walk's traps
-->
# T95 — Houses held and cleared  *(batch 10 row 3, CE-13265)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-95-houses-held-and-cleared` on `bt-range`: ⭐ **PASS 8 / 8**, golden recorded (`2027-01-01`): held in 2 s, upstairs at 10 s, an attacker in at 93 s, no round on a friend

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 95.1 | 🖥 | **bt-range** ▸ Hostile **Infantry Squad**, *with its men*, north of the house ▸ **Defend**, *Position* on the house ▸ **Apply** | Nine men. One house. |
| 95.2 | 🖥 | two Friendly **Infantry Squads** south-west of it ▸ each: **Clear building**, *Building* the same house ▸ **Apply** | Eighteen want it. |
| 95.3 | 🎬 | Preview: the defenders run in and up; then they fire from the windows | A held house answers. |
| 95.4 | 🎬 | the attackers fall, close in, and go through the door | Getting in is half of it. |
| 95.5 | 🎬 | shots inside | The other half is worse. |

**Weak spots — shown, not hidden:** who wins is not judged: one run is no outcome. One squad alone did not get in: a held house takes two. A lone man is not offered *Defend* or *Clear building*: both are a squad's.

**Editor gaps found:** none. Two models of this row are red and reported: `bd-sixth-sense-clear`, `rf-wall-hugger`.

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

## 3 · Takes — ⭐ **walked `2026-12-27`, UI only** *(the attacker half — the half the models prove)*

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 95.1 | ✅ | **New scenario** on **`bt-range`** — `ia-house-hunt`'s own ground | small, per *develop on minimal data* |
| 95.2 | ✅ | **Place the attacker and the defender** (`Rifleman`, TKB **200**) | ⚠ the models' men are TKB **2002 `InfantrySoldier`**, which is **not a picker label** — the walk uses `Rifleman`, as the picker offers |
| 95.3 | ✅ | **Order the attacker: Orders ▸ `+ Add task` ▸ `Breach door`** | fields: **`Key` · `Speed`**; saved as **`BreachDoor`** |
| 95.4 | ⏸ | the defender's side — the alerted man who fires first | ⛔ **held**: `bd-sixth-sense-clear` and `rf-wall-hugger` are red (§2) |

⭐ **Saved as `tut-95-houses-held-and-cleared`** — 3 entities.

### ⭐⭐⭐ What the walk showed that the models could not — **who may be told to clear a house**

📐 **A lone rifleman is offered 52 tasks, and `Clear building` is NOT one of them.** ⭐ He gets **`Breach door`** and **`Door locksmith`**;
⭐⭐ `Clear building` appears in the **PLATOON's** list (T94 §3, 32 tasks). ⇒ 🔒 **clearing a house is a SQUAD job, and the task lists say so by
construction** — ⛔ a reader cannot order one man to clear a building and then wonder why he behaves oddly: the option is not there.
⭐ That is the cleanest statement of this tutorial's §1 that the walk could have produced, and no model shows it.

### ⭐⭐ Two map-menu findings, both the editor behaving WELL

| ⭐ | |
|---|---|
| ⭐⭐ **the map menu is CONTEXT-SENSITIVE** | right-clicking the defender's spot hit a **door** and offered **`Open · Unlock · Break · Center View · Select · Properties…`** instead of *Add Entity*. ⇒ ⭐ doors are things you can open, unlock or break — ⛔ and you cannot place an entity on one |
| ⭐⭐ **the editor REFUSES to click through a panel** | with that menu still open, a click returned **`409 … the world point (110, 98) is at pixel 1071, 556, covered by the panel '##Popup_…'`** ⇒ ⭐ a protective refusal with the exact pixel and panel named — ⛔ not a defect, and it is why the next two attempts failed until `Escape` |

⚠ **A hypothesis of mine that was WRONG, recorded so it is not repeated:** when the task picker came back empty for `"Clear building"` I took it for
the known two-word/hyphen search quirk. ⛔ It was not — the task is simply **not offered to a man**. ⭐ The unfiltered list settled it in one call.

## 4 · Notes

⭐ Models to be checked green at the start (PLAN §1), then the walk on the smallest of them. ⭐ Drive with `scripts/ui_walk.py`.
⚠ **The defender's side is the part to get right in the prose**: three models turn on what the man in the house does, and two of them end badly
for the attacker — ⛔ a tutorial written only from the attacker's point of view would teach the opposite of what the models assert.
