<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R87 (this row, CE-13267)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 5 (dispatched at `f685360120`)
  - docs/DESIGN_Scenario_Regression.md — §3 the `expect` grammar these rows are written in (the 2-D `near` cue, CE-3712)
  - docs/DESIGN_Simulated_User_Input.md — the walk's traps
-->
# T97 — Into the earth  *(batch 10 row 5, CE-13267)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-97-into-the-earth` on `city-battle`: ⭐ **PASS 4 / 4**, golden recorded (`2027-01-01`): in by the east door, down the stair at a walking pace, 3.8 m under the ground at the end

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 97.1 | 🖥 | **city-battle** ▸ the terrain strip ▸ **Earthworks ▸ Underground post**, press and drag EAST | Its door looks where you drag. |
| 97.2 | 🖥 | Friendly **Rifleman** east of it ▸ **Move**, *Pick Map* on the post, then type the depth in *z*: **−3.8**, *Speed* 2 ▸ **Apply** | The map is flat. The world is not. |
| 97.3 | 🎬 | Preview: he goes in by the door, down the stair, into the lower room | Six metres of earth over him. |

**Weak spots — shown, not hidden:** the pick gives the ground above; the depth is typed (CE-18103).

**Editor gaps found:** ⭐ [CE-18138](../../blueprints/Blueprint_Issues_Tracker.md): a post placed facing east opened to the west — fixed.

## 1 · ⭐ What it teaches — **the map has a THIRD dimension, and cover is made of it**

| | |
|---|---|
| ⭐⭐ **a man goes DOWN and the earth hides him** | `ug-underground-post` (4, `city-battle`): he reaches the lower storey's west room before 120 s · **he is below −2.5 m at the end** · ⭐ and the realism row: **inside the post he is never exposed to the Red observer on the hill** |
| ⭐⭐ **a doorway is a two-way hole** | `ug-dugout-doorway-fire` (4): *Blue Inside is exposed through the DOORWAY within 10 s* · **a Red round flies into the mouth before 30 s** ⇒ ⛔ underground is not a safe box — ⭐ it is cover with an opening, and the opening works both ways |
| ⭐ **you can get there without surfacing** | `front-side-dugout` (3): *from the trench, down the steps, through the door, within 60 s* · **he never leaves the trench and dugout for the ground above** |
| ⭐⭐ **and climbing out is where you are killed** | `lt-trench-climb-out` (2): he is up top within 20 s · **never UPRIGHT on the trench's edge (never standing between 0.8 and 1.8 m)** · never under the boards |

⇒ ⭐⭐⭐ **The through-line: depth is cover, and every entrance is a weakness.** ⭐ `ug-dugout-doorway-fire` is the model that makes it honest —
it exists to prove the hole, not the shelter.

## 2 · ⭐⭐ INVENTORY — and a lesson about the CHECKS, not the code

⭐ **Graph:** `search_graph {"name_pattern":".*Underground.*|.*Dugout.*|.*Trench.*","label":"Class"}` → **2**, and ⛔ **both are TESTS**
(`DugoutTestWorld`, `UndergroundPostTests`, in `FDP/Toolkits/Fdp.Toolkits.Tests/Terrain/`).
⇒ ⭐⭐⭐ **There is no `Dugout` or `Trench` class to author** — the underground is TERRAIN, and a man walks it with the same navigation he uses
above. ⭐ That is the tutorial's reassuring half: nothing new to learn, ⛔ which is exactly why the doorway row matters.
⚠ `label:"Class"` hides structs, fields and static rules; coverage could not be checked (`check_index_coverage` is not in the CLI).

### ⭐⭐⭐ The check-writing lesson these models carry *(CE-3712)*

⛔⛔ **The `near` cue is 2-D.** 📐 Three of the four models say so in their own row text — *"without this row a man standing on the roof would
pass"* — and each pairs its position row with a HEIGHT row:

| the 2-D row | the row that makes it true |
|---|---|
| reaches the lower storey's west room | **and he is below −2.5 m at the end** |
| is on the ground beside the trench | **and up there: above 1.5 m at the end** |

⇒ ⭐⭐ **Any scenario row about a place that exists at two heights needs a Z row beside it** — ⛔ otherwise the roof passes the cellar's test.
⭐ This belongs in the tutorial, because a reader writing their own underground scenario will hit it first.

### ✅ Models — **4 of 4** *(`20261227-132038`)*

| | |
|---|---|
| ✅ `ug-underground-post` | the west room at **8.5 s** · **below −2.5 m at the end** · the observer genuinely on the hill (the validity row) · **never exposed inside the post** |
| ✅ `front-side-dugout` | the dugout's room from the trench in **12 s** · **never leaves for the ground above** |
| ✅ `ug-dugout-doorway-fire` | **sight through the doorway at 0.25 s** · **a round into the mouth at 1.35 s** |
| ✅ `lt-trench-climb-out` | up at **6.5 s** · **above 1.5 m at the end** · **never upright on the edge** (0.8–1.8 m) · never under the boards |

⭐⭐⭐ **`ug-dugout-doorway-fire` is the fastest-settling model in the batch — 0.25 s to sight, 1.35 s to a hit.** ⇒ ⭐ the doorway is not a
marginal risk the tutorial has to argue for; **it is immediate**, and the numbers say so better than prose could.

⭐ **And `ug-underground-post` carries a VALIDITY row** *(F3: the observer stays on the hilltop)* — ⇒ ⛔ without it, R1's *"never exposed"* would
also pass if the observer had simply wandered off. ⭐ Another instance of T96's lesson: **the row that makes the other row mean something.**

## 3 · Takes — ⭐ **walked `2026-12-27`** — and the walk found the gap (CE-18103)

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 97.1 | ✅ | **New scenario** on **`city-battle`** — the models' own ground | |
| 97.2 | ✅ | **Place the walker** (`Rifleman`, TKB **200**) | at the post's mouth |
| 97.3 | ✅ | **Orders ▸ `+ Add task` ▸ `Move`** | fields: **`Location` · `Speed` · `Arrival radius` · `Road use`** |
| 97.4 | ⚠ | **Pick the mouth on the map** | the pick returns the **SURFACE**: `Location: [628, 60, **2**]` — ⭐ and the 3-D view does not help *(same answer; the camera will not go below ground, eye z 1.13)* |
| 97.5 | ✅ | **…then TYPE the depth** in the Location row's **`z` box** | ⭐⭐⭐ **this is the step that was missing from my first reading**: the Coordinates form draws **x, y AND z** (`ReferenceLeafDrawers.cs:523-535`), so `−3.8` is typed, and the model authors exactly that |

⇒ ⭐⭐ **A person CAN order a man into the post — by picking the spot and then typing the depth.** ⛔ What they cannot do is get there by clicking
alone. ⚠ **I first wrote this up as *"cannot be authored"* and that was WRONG** — the z box has been there all along ⇒ **CE-18103 downgraded to a UX
row** *(the pick clobbers a typed depth; nothing says what z means here)*, and the tutorial teaches the two-step instead of reporting a dead end.

### ⭐⭐ This is the AUTHORING twin of the check-writing lesson in §2

⭐ §2 records `CE-3712`: **the `near` CHECK cue is 2-D**, so every underground row needs a height row beside it.
⭐⭐⭐ **The same flatness bites the AUTHOR**: the map PICK is 2-D too. ⇒ 🔒 **one tutorial, one idea, two faces** — *the map is flat and the world
is not*, whether you are writing a check or giving an order.

### ⚠ What I could NOT establish about the 3-D view

⭐ Switching to 3-D and picking the same spot left **`button: Apply (disabled)`** ⇒ **no staged change at all**.
⛔ **I cannot say whether the 3-D pick returned the same surface point or simply did not land** — only that it produced nothing to apply.
⭐ Plausible and **unverified**: in 3-D the ray hits the visible ground and the room is beneath it. ⇒ ⚠ CE-18103 says so, and names what would
flip its lean *(a 3-D pick with the camera INSIDE the post)*.
📌 *(The `(disabled)` suffix that made this readable is **CE-18035**, built earlier in this programme — the refusal text published beside the button.)*

## 4 · Notes

⭐ All four on **`city-battle`**, 2–4 entities — small. ⭐ Models checked green at the start (PLAN §1), then the walk with `scripts/ui_walk.py`.
⚠ **The camera is the known trap here**: posing for an underground point is a 3-D pose and the 2-D view inherits it
(`DESIGN_Simulated_User_Input.md`) — ⭐ assert the map menu has items rather than computing from `rect2D`.
