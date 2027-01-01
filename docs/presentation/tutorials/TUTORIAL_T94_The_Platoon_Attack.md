<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R84 (this row, CE-13264)
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — groups, commanders, orders and manoeuvres (read before the INVENTORY)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 2 (dispatched at `f685360120`)
  - docs/presentation/tutorials/TUTORIAL_T93_Orders_And_Commanders.md — the order the platoon's squads receive
  - docs/DESIGN_Simulated_User_Input.md — the walk's traps
-->
# T94 — The platoon attack  *(batch 10 row 2, CE-13264)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-94-the-platoon-attack` on `test-town`: ⭐ **PASS 6 / 6**, golden recorded (`2027-01-01`): the second squad never moves before the first is set; then it goes past it to the objective

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 94.1 | 🖥 | **test-town** ▸ Friendly **Infantry Platoon**, *with its men* | Three squads. One click. |
| 94.2 | 🖥 | the platoon ▸ **Orders ▸ Bound**, *Support point* (195, 120), *Position* (195, 170) ▸ **Apply** | Two places. Nothing more. |
| 94.3 | 🎬 | Preview: one squad goes to the support point; the other stands | One moves. One watches. |
| 94.4 | 🎬 | the first is set; now the second goes past it | Only then. |

**Weak spots — shown, not hidden:** the fight itself is the models' (`cc-platoon-bound`, `of-platoon-flank-contact`, `village-street-mg-flank`: all green); `platoon-attack` does not finish loading its big terrain in a headless run (CE-18101).

**Editor gaps found:** none.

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

## 3 · Takes — ⭐ **walked `2026-12-27`, UI only**

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 94.1 | ✅ | **New scenario** on **`test-town`** | `cc-platoon-bound`'s own ground — small, per *develop on minimal data* |
| 94.2 | ✅ | **Place ONE thing: *Add Entity ▸ Friendly… ▸* `Infantry Platoon`** | ⭐⭐⭐ **one click spawns the WHOLE platoon** — 120 entities live, named down the chain of command: `Infantry Platoon 1` → `… Squad 1` → `… Squad 1 Leader`. Saved as **32** (the aggregate rows + their men): `305` ×1, `302` ×3, `201` ×3, `200` ×12, `207`/`216` ×6 |
| 94.3 | ✅ | **Select the platoon ▸ Details ▸ Orders ▸ `+ Add task`** | ⭐ **32 tasks are offered to a platoon**, `Bound` first — also `Bounding overwatch`, `Platoon support by fire`, `Suppress and maneuver`, `Break contact`, `Urban movement`, the Stochastic-unit set |
| 94.4 | ✅ | **`Bound` — its fields are `Position`, `Support point`, `Speed`** | ⭐⭐ **the whole lesson is TWO POINTS**: where the supporting squad sets, and where the moving squad goes |
| 94.5 | ✅ | **Pick both from the map** | saved as **`Order.Bound`** with `SupportPoint [195,120,0]` and `Position [195,170,0]` |
| 94.6 | ⏳ | run it and watch Bravo set before Alpha moves | `cc-platoon-bound`'s sequencing rows |

⭐ **Saved as `tut-94-the-platoon-attack`** — `scenarios/tutorials/tut-94-the-platoon-attack/`.

### ⭐⭐⭐ What the walk showed that the models could not

⭐⭐ **The author does NOT compose the bound — they name two places.** The model asserts an elaborate sequence (Bravo ordered first, Alpha held,
Alpha released at 51.5 s, `PlatoonHold` on contact, resume in the leg); ⭐ the UI for it is **`Position` + `Support point`**. ⇒ 🔒 **that gap is the
tutorial**: a reader who has seen the two fields and then the sequence understands that the platoon's behaviour is *bought*, not *written*.

⭐ **And the hierarchy arrives for free** — one placement, a whole chain of command. ⛔ Nothing in the models hints that the cast is a single click.

## 4 · Notes

⭐ **Build on `cc-platoon-bound`'s ground** (`test-town`, 14 entities) — *develop on minimal data*: the sequencing lesson needs a platoon of two
squads and a support point, not Stechovice's fifty men. ⭐ Drive with `scripts/ui_walk.py`; the Orders tab's task fields are published
(T93 §3), so the bound's support point and objective are pickable from the map.
