<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R80 (this row, CE-13260)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 2 (dispatched at `fbda9ba9ad`; retargeted from drone)
  - docs/presentation/tutorials/TUTORIAL_T105_Armour_Against_Armour.md — the land half: where the round goes THROUGH; here it goes IN and stays
-->
# T90 — Damage at sea  *(batch 3 row 2, CE-13260)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-90-damage-at-sea` on `coast`: ⭐ **PASS 5 / 5**, golden recorded (`2027-01-01`): the rocket opens her side, the rifle reaches the man through the hole, she still floats

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 90.1 | 🖥 | **coast** ▸ Friendly **Landing craft (LCM)** off the beach; an **InfantrySoldier** placed in her hold, *Hold stance* crouched | A wall of steel. A man behind it. |
| 90.2 | 🖥 | Hostile **AfghanFighterRpg** on the beach | He has a rocket. And a rifle. |
| 90.3 | 🖥 | **Brain ▸ Rules of engagement**: *Fire* **Fire at will**, *Reactions* **Stay on task** | He shoots when he is told. |
| 90.4 | 🖥 | **Wait** 0.3 min ▸ **Fire at point** on her side, *Mount* 0, *Rounds* 1 ▸ **Wait** 0.3 ▸ **Fire at point** the same place, *Mount* 1, *Rounds* 40 ▸ **Apply** | First the one. Then the other. |
| 90.5 | 🎬 | Preview: the rocket opens her side | A hole. Not a door. |
| 90.6 | 🎬 | the rifle reaches the man behind it | That is what a hole is for. |

**Weak spots — shown, not hidden:** *Mount* is a number, not the weapon's name (CE-18092). The magazine, the engine and the man taking cover on deck are the models' (`nv-cb90-magazine`, `nv-lcm-engine-hit`, `nv-deck-cover`: all green).

**Editor gaps found:** none new.

## 1 · ⭐ What it teaches — **a boat is not a health bar: the hit must reach SOMETHING**

| | |
|---|---|
| ⭐⭐⭐ **the hole is a PLACE, and the proof is the control row** | `nv-lcm-he-hole` (4): *(F1)* the rocket **breaches the plating** → *(F2)* **rifle fire THROUGH the hole hits the man inside** → ⛔ *(R1)* **the breach is a hole, never a passage through the side** · ⛔ *(R2)* **he is unhurt BEFORE the rocket** ⇒ ⭐⭐ R2 is the whole lesson in one row: **the rifle could not touch him until the rocket made the way in.** ⭐ R1 stops the opposite error — the hole is local, not a wall deleted |
| ⭐⭐ **a magazine has a THRESHOLD, not a hit point** | `nv-cb90-magazine` (4): the magazine is struck and **the boat LIVES with it under 160** — *"no single round blows it"* — then **past 160**, destroyed ⇒ ⭐ the drama is cumulative, and the number is in the check |
| ⭐ **the engine is another such place** | `nv-lcm-engine-hit` |
| ⭐⭐ **and a man at sea takes cover like a man ashore** | `nv-deck-cover` (4+): he gets to the weather deck's side **away from the shooter, by the deckhouse**, *(F2b)* **is still there at the end**, and the ship sails on ⇒ ⭐ F2b is a REALISM row by R-3130 — ⛔ not "he reached cover once" but *he stayed* |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Magazine.*|.*Plating.*|.*Waterline.*|.*Hull.*Damage.*","label":"Class"}` → **1**: **`Magazine`**
(`FDP/Toolkits/Fdp.Toolkits/Combat/Magazine.cs`) ⇒ ⭐ the magazine IS a named type, which is why `nv-cb90-magazine` can name a threshold of 160.
⛔ **No `Plating`, no `Waterline`, no hull-damage class.**
⚠ **A first, wider query was a false lead and is recorded so nobody repeats it:** `.*Breach.*` returned **28** — ⛔ *every one* door- or minefield-breaching
(`BreachBehavior`, `BreachDoorBehavior`, `BreachEntryTests`), **none naval.** ⇒ ⭐ *"breach"* in this codebase means **infantry entry**, not a hole in a hull;
the naval breach is modelled elsewhere or as data. ⛔ Not established which — the walk should say.
⚠ `label:"Class"` cannot see structs or fields, and `check_index_coverage` is unavailable through the CLI, so ⛔ neither absence above is proof.

### ✅ Models — **4 of 4, 25 rows**

| | |
|---|---|
| ✅ `nv-cb90-magazine` **10/10** | the threshold holds in both directions — lives under 160, destroyed past it |
| ✅ `nv-lcm-he-hole` **4/4** | ⭐⭐ **the causal chain is proved end to end**: unhurt before the rocket → breach → shot through the hole → and the hole stays a hole |
| ✅ `nv-deck-cover` **8/8** | he reaches the far side by the deckhouse **and is still there at the end** |
| ✅ `nv-lcm-engine-hit` **3/3** | |

⇒ ⭐ **Nothing to report to another lane** — the row's four models are the batch's cleanest.

## 3 · Takes

### ✅ 90.1 — the craft, and **it brings its crew**  *(walked `2026-12-29`)*

| step | what the editor did |
|---|---|
| model coordinates read FIRST *(the T92 lesson)* | `nv-lcm-he-hole` places at **(300, 690)**, **(301, 688.6)**, **(301, 760)** ⇒ the walk places there, ⛔ not at invented coordinates |
| the picker | ⛔ *"LCM"* is **not** a name — it lists **`Landing craft (LCM)`**; the error named it |
| **Landing craft (LCM)** → `TKB 126` | ⭐⭐ **and a `Rifleman` (TKB 200) appeared with it** — ⭐ one pick makes the craft **and its crew**, the same shape T107 found for a squad |

### ⏳ 90.2 — **the rocketeer needs KIT, and that is a known seam**

⭐ The breach take needs the model's *Red Rocketeer*. ⛔ **There is no "Rocketeer" type.** 📐 Measured in the Friendly picker:

| search | what is offered |
|---|---|
| `rocket` | **`M72 LAW` · `NLAW`** · `RAH-66 Comanche` |
| `anti-tank` | ⛔ only **`Anti-tank ditch`** (a terrain feature) |

⭐ And **`M72 LAW` places as an ENTITY of its own** (`TKB 605`) — ⇒ ⭐⭐ **a weapon is a thing on the ground; a rocketeer is a MAN PLUS THAT KIT.**

⇒ ⏳ **What remains for this row:** give a rifleman the LAW, then fire at the craft and read `buildingBreaches` for a `frame/` hole.

⛔⛔⛔ **CORRECTED TWICE — I called this "blocked" twice and it is NOT BLOCKED. Both claims were made without measuring.**

| what I claimed | what is true |
|---|---|
| ⛔ *"blocked on `CE-18092`"* | that row is about an **order's `Mount` number** — a different surface entirely. ⭐ Named from memory |
| ⛔ *"blocked on `CE-18109`"* (the `Weapon` combo) | ⚠ closer, and the combo gap was real and is now FIXED — ⛔ **but it is not what this take needs** |
| ⭐⭐⭐ **the measurement that settles it** | the model's own `TkbIdentity` says **`TkbType: 2020`** = **`AfghanFighterRpg`** ⇒ ⭐ **the rocketeer is a TYPE, not an equipped rifleman** — one pick from the picker, nothing to build |

⭐ **Why I missed it for an hour:** I searched the **Friendly** picker for *"Rocketeer"*, *"rocket"*, *"anti-tank"* — ⛔ the model's shooter is **Red**,
and its type is named after a fighter, not a weapon. ⇒ 🔒 **read the model's `TkbIdentity` BEFORE guessing search words.** ⭐ The scenario names the
exact type; the picker is then one search.

⭐ **Also found, and not yet established:** a man's own map menu carries **`Equip`** *(beside `Embark…`, `Properties…`, `AI trace`)* — ⛔ it opened no
instrumented picker or panel when pressed, so whether kit can be given that way is **unmeasured**, ⚠ and I am NOT filing it as a gap on one press.

✅ **DONE — placed.** `Add Entity ▸ Hostile… ▸ search "RPG"` lists **`AfghanFighterRpg`** *(beside `TOW (tripod, sight unit)`)*, and it places as
**`TKB 2020`**, the model's own type. ⇒ ⭐⭐⭐ **the "blocker" I filed twice was ONE SEARCH TERM.**

⏳ **What is left is only the shot:** fire at the craft and read `buildingBreaches` for a `frame/` hole. ⛔ Nothing in the editor stands in the way,
and the four models already prove the lesson (4/4, 25 rows).




⚠ **All four models are on `coast`** — the 2 × 2 km terrain that loads in 24–62 s. ⭐ **Not a free choice to change:** the lesson needs open water and a
quay, and the models are authored there. ⛔ But it does mean this row's takes are the slowest of the batch — budget for it rather than be surprised.
