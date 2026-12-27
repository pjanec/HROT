<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY and the model verdicts · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R84 (this row, CE-13264)
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — groups, commanders, orders and manoeuvres (read before the INVENTORY)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 2 (dispatched at `f685360120`)
  - docs/presentation/tutorials/TUTORIAL_T93_Orders_And_Commanders.md — the order the platoon's squads receive
  - docs/DESIGN_Simulated_User_Input.md — the walk's traps
-->
# T94 — The platoon attack  *(batch 10 row 2, CE-13264)*

## 1 · ⭐ What it teaches — **a bound is a SEQUENCE, and the platoon owns it**

| | |
|---|---|
| ⭐⭐⭐ **one squad moves only once the other is SET** | `cc-platoon-bound`: *Bravo is ordered to the support point first* → **Alpha does not move before Bravo reaches it** → *Alpha is ordered on once Bravo is set* (51.5 s) ⇒ ⭐ the lesson is the ORDER OF EVENTS, not that both squads moved |
| ⭐⭐ **contact SUSPENDS the bound and the platoon resumes its own leg** | *reacts with `PlatoonHold` (109 s)* → Alpha holds · Bravo holds → **the task resumes in its leg (`PlatoonBound` again, 117.25 s)** → Alpha reaches (195,170) at 143.25 s |
| ⭐⭐ **two jobs, one platoon**: a squad SUPPORTS by fire while another MANOEUVRES | `platoon-attack`: `SupportByFire` + `BoundingOverwatch` as separate asserted roles |
| ⭐ **and the fight is judged by how the men LOOK doing it** | the realism rows: no squad bunches · nobody stands wholly in the open · a dead man runs no behaviour · **no Blue round hits a Blue man** |

## 2 · ⭐⭐ INVENTORY and the model verdicts

⭐ **Graph:** `search_graph {"name_pattern":".*PlatoonBound.*|.*PlatoonHold.*","label":"Class"}` → **7**: `PlatoonBoundBehavior` (+ its blackboard
and `PlatoonBoundParamsJsonDto`), `PlatoonHoldBehavior` (+ blackboard, DTO). A wider query (`.*SupportByFire.*|.*BoundingOverwatch.*`) → **29**,
including `BoundingOverwatchManeuver` (`FDP/Toolkits/…/Squad/Maneuvers/`) — ⇒ ⭐ **the manoeuvre is a SQUAD toolkit piece the platoon behaviour drives**,
not something the tutorial authors.
⚠ `label:"Class"` hides structs, fields and static rules — the count is the class set only.

| model | verdict `20261227-115648` |
|---|---|
| ✅ **`cc-platoon-bound`** (14 entities, **`test-town`**) | **10 / 10** — the sequencing rows above. ⭐ **This is the tutorial's spine**: small terrain, every lesson asserted |
| ⛔ **`village-street-mg-flank`** | the fight works — base of fire on the gun (89.8 s), the assault reaches its FLANK (153 s), **the gun silenced** (199.75 s), clearing starts (184.25 s) — ⛔ but one **REALISM** row is red: *Blue Squad 1 never stands wholly in the open longer than a rush after 60 s* — **broken at 189.25 s by Blue Squad 1 Rifleman 3**. ⚠ **R-3130 makes a realism red strict** ⇒ noted to behaviors |
| ⛔ **`of-platoon-flank-contact`** | 6 of 7 — ⛔ *L2 Blue returns fire within 5 s of Red's first round* **held at 12.87 s**. ⭐ An L2 TIMING row, which R-3130 says never blocks; ⚠ but 12.9 s to return fire is worth the owning lane's eye |
| ⛔ **`platoon-attack`** (50 entities, **Stechovice**) | **UNJUDGEABLE, and warming the terrain was not enough** — 📐 the static-obstacle bake takes **30401 ms** against a **30 s** stall guard (`LoadStall.cs:13`): VOID by **0.4 s**. ⭐ Filed as **CE-18101** with the fix's precedent (`CE-11038` taught the navmesh stage to report progress; `StaticObstacleBake.cs` reports none). ⚠ A second, unexplained symptom: warm, the load COMPLETED and the run then sat silent 8+ min at SimTime 0 |

⭐⭐ **My tree is level with `behaviors` and `coordinator` (0 behind)** ⇒ ⛔ neither red is a stale tree — the check that explained away an earlier report of mine.

### ⭐⭐ What `platoon-attack` taught that is bigger than T94

⭐ [Aero's note](../../blueprints/batches/NOTE_Aero_To_Tutorial_Heavy_Drop_Is_Unjudgeable_Until_The_Terrain_Is_Warm.md) said *"unjudgeable until the
terrain is warm"*. 📐 **I warmed it — and it is still unjudgeable.** ⇒ ⭐⭐ **warming is necessary but NOT sufficient**, which is the half nobody had
measured. ⛔ The tutorial therefore rests on `cc-platoon-bound`, and `platoon-attack` stays the "on real terrain" showcase until CE-18101 lands.

## 3 · Takes — ⏳ to be walked

⭐ **Build on `cc-platoon-bound`'s ground** (`test-town`, 14 entities) — *develop on minimal data*: the sequencing lesson needs a platoon of two
squads and a support point, not Stechovice's fifty men. ⭐ Drive with `scripts/ui_walk.py`; the Orders tab's task fields are published
(T93 §3), so the bound's support point and objective are pickable from the map.
