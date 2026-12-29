<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R104 (this row, CE-13343)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_12.md — batch 12 row 1 (dispatched at `05c5a951e8`; rows 2–3 went to ui)
  - docs/presentation/tutorials/TUTORIAL_T92_Rams_And_Crushes.md — the vehicle as a WEIGHT against another vehicle; here it is against a BUILDING
-->
# T114 — Bulldozers and shells  *(batch 12 row 1, CE-13343)*

## 1 · ⭐ What it teaches — **a building falls to the right amount of force, and no more**

| | |
|---|---|
| ⭐⭐ **a blade walks through a ROW of sheds** | `sc-dozer-sheds`: **D1 · D2 · D3 · D4 · D5 all collapse**, and *the dozer ends past the row* ⇒ ⭐ the last row is what makes it a drive-through rather than five separate shoves |
| ⭐⭐⭐ **a shell flattens the small and NOT the big — and the row says WHY** | `sc-garage-shelled`: the gun fires → its round bursts → **Garage 1 collapses · Shed 1 collapses** → ⛔ **`Solid House 1 never collapses (100 m² is beyond 6.6 kg)`** |

⇒ ⭐⭐⭐ **That negative is the lesson, and it carries its own physics**: the charge is **6.6 kg**, the house is **100 m²**, and the check states the
threshold instead of asserting a result. ⛔ *"The house survived"* would pass for a dozen wrong reasons — ⭐ *"100 m² is beyond 6.6 kg"* names the one
that counts, exactly as T92's models name what killed the car.

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Collapse.*|.*Rubble.*|.*StructuralDamage.*","label":"Class"}` → **6**, and ⚠ **most are not this topic** —
`CollapseSelection` and `BlueprintCollapse` are **blueprint-editor** collapse *(a graph node folding, nothing to do with buildings)*.
⭐ **The two that are:** **`CollapseAnalysis`** and **`BuildingCollapseTests`** *(`FDP/Toolkits/Fdp.Toolkits.Tests/Terrain/`)* ⇒ ⭐⭐ **the collapse rule
is a TERRAIN toolkit concern with its own suite** — ⛔ not a combat-damage one, which is where I would have looked first.
⚠ **T-1 applies:** `BuildingCollapseTests` is the feature's own suite ⇒ ⭐ read it before asserting anything about thresholds.
⚠ `label:"Class"` cannot see the threshold itself; after T105 and T26 the prior is that **6.6 kg and 100 m² are DATA**, ⛔ not named types — and the
walk should say which.

### ✅ Models — **2 of 2, 11 rows**

| | |
|---|---|
| ✅ `sc-dozer-sheds` **6/6** | ⭐ D1…D5 collapse at **7.5 · 13 · 18.5 · 24 · 29.75 s** — ⭐⭐ evenly spaced, so the blade really is *walking the row*, not flattening it at once — and the dozer ends past it at 33.25 s |
| ✅ `sc-garage-shelled` **5/5** | the gun fires (1.47 s) → the round bursts (2 s) → **Garage 1 collapses at 2.25 s** · Shed 1 at 32.25 s · ⛔ **Solid House 1 never collapses** |

⇒ ⭐⭐⭐ **The arithmetic below is CONFIRMED by the run:** the same 6.6 kg round flattens an 18 m² garage a quarter-second after bursting and leaves
the 100 m² house standing for the whole scenario — ⭐ `7.0 kg` needed, `6.6` delivered.

### ⭐⭐⭐ The arithmetic behind the lesson — **measured, and it is exact**

⭐ **T-1 first** (`BuildingCollapseTests`, then `SolidCollapseTests`), and it saved me from writing something false:

| path | the rule | where |
|---|---|---|
| ⛔ **ordinary buildings** | `explosiveKg >= collapseMinKg` **(80 kg)** and within `collapseZ · ∛kg` — ⭐⭐ **the footprint's AREA never enters** | `BreachRule.Collapses`, `breaches.json` |
| ⭐⭐⭐ **SOLID buildings — garages, sheds, this scenario's prisms** | **`max(minKg, kgPerSquareMetre × area)`** = **`max(1.5, 0.07 × m²)`**, burst inside or within `reachZ · ∛kg` | `SolidBuildings`, **`solids.json`** |

⇒ ⭐⭐⭐ **The model's parenthetical is EXACTLY right, and now it can be checked by hand:**

| building | area | charge needed | the 6.6 kg round |
|---|---|---|---|
| Shed | ~5 m² | `max(1.5, 0.35)` = **1.5 kg** | ✅ collapses |
| Garage | ~18 m² | `max(1.5, 1.26)` = **1.5 kg** | ✅ collapses |
| ⛔ **Solid House** | **100 m²** | `max(1.5, **7.0**)` = **7.0 kg** | ⛔ **survives — 6.6 < 7.0** |

⚠ **The near-miss worth recording:** reading `BreachRule.Collapses` alone, I concluded *"area never enters the rule"* and nearly wrote that into this
design — ⛔ **true of that path, and the wrong path.** ⭐ `solid-yard`'s own description *("solid-collapse test ground", CE-11116)* is what sent me to
`SolidCollapseTests` and the second table. ⇒ 🔒 **when a measurement contradicts a check that passes, the check is usually right and I am reading the
wrong code.**

## 3 · Takes — ⏳ to be walked

⭐ Both models are on **`solid-yard`** — a small, purpose-built terrain *(develop on minimal data)*, ⛔ not a city.
🔒 **The T92 habit applies first:** read the models' own coordinates before placing, and read a failed drive as *"off the navmesh"* before anything else.
🔒 **And the T90 habit:** when the model names a unit, read its **`TkbIdentity`** rather than guessing picker words.
