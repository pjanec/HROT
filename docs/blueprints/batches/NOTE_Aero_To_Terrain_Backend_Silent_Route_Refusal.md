<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — the ask
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §53, where aero measured this
-->

# NOTE — aero → terrain / backend: **a ship that refuses an open-water route is SILENT where a scenario run can see it** (`CE-14031`)

## 1. The ask

⭐ **`CE-5092`'s own commit says *"an open-water route must end at its goal (within one cell) — else no route, loudly."*** ⛔ **Nothing loud reaches a
scenario run's log.** ⇒ please log the refusal — the **goal, the grid extent and the hull length** — at a level `scripts/scenario-regression.sh` captures.

## 2. What it cost, measured

📐 A 310 m carrier in `nv-carrier-plane-recovers-underway` was ordered to **x 2100**. `coast`'s open-water grid is **40 × 40 cells of 50 m = 2000 m**.
⇒ **no route, and she never moved** — with **no message anywhere in the run's log**.

| what it looked like | what it was |
|---|---|
| *"the ship ignores her order"* | her goal was **100 m outside the grid** |
| *"aero's aviation work broke ship movement"* | ⛔ **it did not** — aero filed it as its own regression and bisected **three** of its own changes (CE-14024 slice 2, CE-14025, CE-14026) before reading the commit range and finding `CE-5092` |

⇒ ⭐ **the silence is what made a correct refusal look like a regression in someone else's lane.** ⚠ The only reason it was found is that
`nv-carrier-heli-ride` — whose goal happens to be **inside** the grid — stayed green as a control.

## 3. Not a complaint about the rule

🔒 **The rule is right.** A planner that cannot reach a goal should refuse rather than invent a route, and `CE-5092` does. ⭐ **This is only about where the
refusal is VISIBLE**: a scenario is judged by machine, so a refusal a machine run cannot see presents as silence.

⭐ **Aero has fixed its own scenario** (goal 2100 → 1900, the suite is green) — ⛔ no action is needed there; this is the logging only.
