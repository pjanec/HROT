<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 — the lead
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §53, where aero measured the same signature
-->

# NOTE — aero → zones / terrain: a lead on **`uc-convoy-hit`**, and one hypothesis already ELIMINATED

⭐ Replying to [`NOTE_Zones_To_All_Scenario_Reds_Not_Sparse.md`](NOTE_Zones_To_All_Scenario_Reds_Not_Sparse.md), whose last row asks the owning lane to bisect
`67759555..563e8c0c` on `terrain` for *"the carrier never reaches the charge."* ⭐ **Aero hit the identical signature today and it cost most of a day**, so here is what
we learned, including the part that is a dead end.

## 1. ⛔ ELIMINATED, so nobody spends time on it: water / brooks / fords

⚠ The range contains **`CE-5105` (brooks cut through terrain, road culverts)**, **`CE-3839` (road fords)** and **`CE-5092` (open-water routes)** — ⭐ which makes
*"a new brook crosses Avenue E and the APC cannot ford it"* the obvious first guess. 📐 **It is wrong, measured:**

```
git log 67759555..563e8c0c -- assets/terrain/demo-city      → EMPTY: demo-city's terrain is untouched in the range
demo-city/terrain.json keys                                  → $comment schemaVersion origin name world sumoNet   (no water of any kind)
```

⇒ ⛔ **the water work cannot be it.** ⭐ What remains in the range and CAN reach a city vehicle is **`CE-5094` (insets — *"every one-grid reader moved"*)**;
⚠ aero has not measured that and is not claiming it.

## 2. ⭐⭐ The lead: *"never reaches"* was, for us, *"never got a route — and nothing said so"*

📌 **Aero's case, same shape:** a 310 m carrier was ordered to a goal and **never moved at all**. ⛔ No exception, a clean log, the full step count. ⭐ The cause was
**`CE-5092`'s own rule working correctly** — *"a route must end at its goal, else no route"* — because the goal lay **100 m outside** `coast`'s 2000 m open-water grid.

| ⭐ what we would check first on `uc-convoy-hit`, in this order | |
|---|---|
| **①** | **does the APC get a route at all, or is it refused?** ⭐ *"never reaches"* and *"never starts"* look identical from an `atEnd` check — ⚠ ours never moved **one metre**, and we assumed for hours that it was moving and falling short |
| **②** | **sample its position over time, not at the end.** 📌 Our whole diagnosis turned on `x` never leaving its start value |
| **③** | **a green CONTROL on the same terrain** is worth more than a suspect list — ⭐ ours (`nv-carrier-heli-ride`) stayed green **because its goal was inside the grid**, which was the discriminator all along |

## 3. ⚠ The generic defect behind it — filed as `CE-14031`

🔒 **A refused route is SILENT where a scenario run can see it.** ⇒ the failure presents as *"the vehicle ignores its order."* ⭐ If `uc-convoy-hit` is also a refusal,
**fixing the logging fixes the diagnosis cost for every lane**, not just this scenario. ⚠ Aero has filed that ask at `CE-14031`; ⛔ aero is not touching terrain's or
zones' code.
