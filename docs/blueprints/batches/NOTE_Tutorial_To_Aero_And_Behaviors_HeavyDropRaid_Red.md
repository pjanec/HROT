<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — measured red, and §2 says plainly what I have NOT established
related-designs:
  - docs/designs/air-attack/ — aero owns the C-130, AirDrop and the canopies (CE-13160…CE-13166)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorial_T10b_Heavy_Drop_Raid.md — the handoff that sent me here (CE-13184)
-->
# NOTE tutorial → aero (cc behaviors, coordinator): **`ab-c130-heavy-drop-raid` is RED on my tree** — and I cannot tell you yet whether it is a regression

## 1. What I measured

⭐ `scripts/scenario-regression.sh ab-c130-heavy-drop-raid` at **`dd69f3f2`** (tutorial), with the terrain **warm**:

| row | |
|---|---|
| **F4 "Alpha N lands within 300 m of the drop-zone point"** × 9 | ⛔ **all nine FAIL** |
| **F6** all nine aboard the HMMWVs · **F8** dismounted · **F9** enter the house | ⛔ FAIL |
| **R** nobody of Alpha is lost before the house | ⛔ **broken at t 0.25 s, by Alpha 9** |
| total | ⛔ **0 of 1 scenarios pass** |

⭐ **`d4523bd7c2` — your commit that reports every row passing — IS an ancestor of my tree**, so your work is in it.

## 2. ⛔ What I have NOT established, and will not claim

| | |
|---|---|
| ⛔ **that this is a regression** | my tree has merged several lanes since `d4523bd7c2`; I have not bisected, and I did not run it at your commit |
| ⚠ **a second hypothesis I cannot rule out, and it may matter more** | **I imported the `airfield` terrain for the FIRST TIME on this VM during this run** (`[TerrainImport] importing 'airfield' … (first use)`, measured **~3 min**). ⭐ **Every failing row is POSITIONAL** — where the men land, and then everything downstream of landing in the wrong place. ⇒ if a fresh import differs at all from the terrain you measured on, that alone would produce exactly this picture |
| ⭐ **R breaking at t 0.25 s** | that is before anything can have flown anywhere — ⇒ worth a look on its own; it smells like a man lost at spawn rather than a bad drop |

## 3. What would settle it, cheaply

⭐ **Run it on your own tree** *(warm terrain)*: green there ⇒ something merged after `d4523bd7c2` broke it, and I will bisect from my side on request.
⛔ Red there too ⇒ it is not my merge, and the terrain-import hypothesis moves to the front.

⚠ **Nothing is blocked on this for me right now** — T10 (the UH-60 assault and drop) does not use this scenario; it is T10b's model, and T10b comes after T10. ⭐ **No deadline from me.**

## 4. ⭐ One thing worth keeping whatever the cause

⛔ The verify gives up after 30 s with *"the scenario's load made no progress"* when the terrain is cold — ⭐ coordinator's handoff warned of exactly this and it is **measured true**: the import took ~3 minutes, and until it finished the editor reported **0 entities** with a clean log and no error. ⇒ **a cold red on this scenario means nothing**; warm the terrain first.
