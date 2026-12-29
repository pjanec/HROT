<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R80 (this row, CE-13260)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 2 (dispatched at `fbda9ba9ad`; retargeted from drone)
  - docs/presentation/tutorials/TUTORIAL_T105_Armour_Against_Armour.md — the land half: where the round goes THROUGH; here it goes IN and stays
-->
# T90 — Damage at sea  *(batch 3 row 2, CE-13260)*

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

⛔⛔ **CORRECTED — I first wrote that this is blocked on `CE-18092`. It is NOT, and I had not measured it.** `CE-18092` is about an **order's `Mount`
being a bare number**; equipping a man is a different surface. 📐 **Measured:** a man's **Unit** form carries **`Weapon`** and **`In hand`** fields
(with `Posture · Aimed at · Strength · Rounds · Skill · Bravery …`) ⇒ ⭐ **the editor CAN give him the LAW** — the walk simply cannot drive the control:
clicking `Weapon` *(x 1777–1942, y 218)* changes nothing in the published model, and the form's six `List...` buttons sit far below *(y 602–1070)*, in
another section.

⇒ ⭐⭐⭐ **The real blocker is `CE-18109`** — a `FieldKind.Choice` combo whose popup publishes nothing. ⭐ And the fix is already proven twice
*(the Home runway pick, the tool strip's families)*: **publish the open menu's rows with their rectangles.**

⚠ **Said plainly because I wrote the wrong blocker into a design and a report:** the first claim named a plausible row from memory instead of opening
the form. ⭐ One `GET /panels` would have answered it, and did.



⚠ **All four models are on `coast`** — the 2 × 2 km terrain that loads in 24–62 s. ⭐ **Not a free choice to change:** the lesson needs open water and a
quay, and the models are authored there. ⛔ But it does mean this row's takes are the slowest of the batch — budget for it rather than be surprised.
