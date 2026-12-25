<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · R17 (this row, CE-13195)
  - docs/designs/air-show/DESIGN_Air_Show.md — ⭐ the owning design (CE-19004): `AirDisplay`, `FlyDisplay`, the formations
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md — batch 3, self-dispatched
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe, the picker-name traps, the TKB-type rule
-->
# T27 — The air show  *(batch 3 row 2, CE-13195)*

## 1 · ⭐ What it teaches — **a display is ROUTES + A FORMATION + SMOKE**

| | |
|---|---|
| ⭐⭐⭐ **the manoeuvre is the ROUTE's SHAPE; the formation is a PARAMETER** | a loop is a route that climbs and comes over the top — ⛔ there is no "do a loop" order. ⭐ `Formation: Vic` makes three aircraft fly it as a V |
| ⭐⭐ **one task per display item**, each naming its route and its shape | `as-trio`'s flight runs three: *Loop in a V* · *Barrel roll in trail* · *Half Cuban abreast* |
| ⭐ **several routes in ONE item = each aircraft flies its own** | `Routes[]`: aircraft 1 the first, 2 the second… *"each still in its place in the formation"* |
| ⭐ **smoke is part of the display, and it has a colour per aircraft** | `as-solo`: white for the loop, **red** for the aileron roll, **green** for the half Cuban, and **smoke OFF for the knife edge** |

## 2 · ⭐⭐ INVENTORY

⚠⚠ **`search_graph … label:"Class"` returned ZERO for `AirDisplay`** — ⛔ because the params are a **`struct`**. 📌 `scripts/find.sh AirDisplay` found it
(graph 1 file, grep 5) ⇒ ⭐ **the reminder that the label filter hides structs**, and why that script runs both halves.

| what exists | where |
|---|---|
| **`AirDisplayParamsJsonDto`** (struct) — `Routes[]` (≤ 8) · **`Formation`** · `Spacing` (0 = 16 m) · `LeadSeconds` | `Hrot.Core/MapDefinitions/Behavior/AirDisplayParamsJsonDtos.cs:12-30` |
| **`DisplayFormation`** — `Vic · Abreast · Trail · EchelonRight · Diamond · Alone` | same file, `:8` |
| **`FlyDisplayParamsJsonDto`** — what the leader orders each aircraft: its route, its place, its first turn | `:35` |
| the owning design | `docs/designs/air-show/DESIGN_Air_Show.md` §2 (CE-19004) |

| model (all on **`airfield`**) | what it holds |
|---|---|
| **`as-solo`** (2) | `Solo` (TKB **419**) with `FollowRoute {Speed 165}` + `Solo programme` (8802). Rows: the **loop** *upside down 1 000 m above its entry, over the crowd, in white smoke* · the **aileron roll in red** · the **half Cuban eight in green, high** · **smoke off for the knife edge** |
| **`as-trio`** (7) | `Pan flight` (**307**) with **three `AirDisplay` tasks** — `{Routes:[…], Formation: Vic, Spacing 16}` · `{Trail, 25}` · `{Abreast, 18}` — three `419` jets and the three routes |
| **`as-full-show`** | four aircraft; the rows name each one over the top of the loop |

⭐⭐ **Every row is a REALISM cue** (R-3130): upside down at the top, in its own colour, in its place in the formation. ⇒ the answer key copies that shape.

### ✅ All three models pass — **62 rows, zero failures** *(`20261225-053628`)*

| | |
|---|---|
| `as-solo` | ✅ **15/15** | 
| `as-trio` | ✅ **18/18** |
| `as-full-show` | ✅ **29/29** — incl. **R no two aircraft closer than 9 m** · **R each jet never lower than 100 m over the field** · the burst, each aircraft leaving at its own angle (144° / 288° / 72°) |

⭐⭐ **The realism rows here are the richest in the repo** — separation, minimum height over the crowd, and each aircraft's own departure angle.
⇒ the answer key copies that shape, not "it flew the route".

## 3 · Takes — ⭐ **walked `2026-12-25`, UI only** *(the solo's aircraft and its programme route)*

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 27.1 | ✅ | **New scenario** on **`airfield`**, then **pose the camera** | `airfield` needs it: pose try 1 `no`, try 2 `yes` (T10b §3a) |
| 27.2 | ✅ | **Place the display jet** — *Add Entity ▸ Friendly… ▸* **`MB-339 PAN`** | ⭐⭐ **resolved from the model, not guessed**: the model pins TKB **419** and `GET /tkb/types/419` named it ⇒ **placed first time, and the saved type is 419** |
| 27.3 | ✅ | **Draw the programme** — a route the aircraft will fly | `(1800,700) → (1900,700) → (2400,900) → (2900,700)` |
| 27.4 | ✅ | **give each waypoint its HEIGHT** — a loop is a route that climbs and comes over the top | ⭐⭐ **the saved route is `(1800,700,0) → (1900,700,**150**) → (2400,900,**900**) → (2900,700,**150**)`** — in low, over the top high, out low. ⭐ `Ctrl+A` before typing (T10's trap) worked on all three |
| 27.5 | ⏳ | **the trio**: an `AirDisplay` task per item, each naming its route and **`Formation`** (`Vic` / `Trail` / `Abreast`) and `Spacing` | the formation is a parameter, the manoeuvre is the route |
| 27.6 | ⏳ | **smoke, a colour per aircraft, off for the knife edge** | `as-solo`'s rows name each colour |

⭐ **Saved as `tut-27-the-air-show`** (3 entities) — `scenarios/tutorials/tut-27-the-air-show/`.

### ⭐⭐ Take 27.4 is the tutorial's whole point, made visible

📐 **The route's own numbers say "loop"**: `0 → 150 → 900 → 150`. ⇒ ⭐⭐⭐ **nothing was ordered and no manoeuvre was named** — the shape of the
climb IS the manoeuvre, exactly as §1 claims. ⭐ A reader who changes only the middle number gets a different display; that is the lesson in one edit.

### ⭐⭐ The TKB-type rule earned its keep here

📐 Every earlier walk guessed a name and the guard caught five wrong ones. ⭐ **This walk asked the catalogue instead** — the model pins `TkbType: 419`,
`GET /tkb/types/419` answered **`MB-339 PAN`**, and the placement was right first time with the saved type verified against the model.
⇒ ⭐⭐ **read the type, ask the catalogue, verify what landed** — three steps, no guessing.

## 4 · Notes

⭐ Start as every walk now does: **pose the camera and assert `rect2D`** (airfield needs it — see T10b §3a), **verify `chosenName`**, and
**resolve the type from the model with `GET /tkb/types/{tkbType}`** (419 here) rather than guessing a name.
