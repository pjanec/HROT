<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — the programme (S0–S5) the showcase puts together
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — every service it shows (§16 the run, §16b fire, §21 the HQ, §22 the cordon, §23 helicopters, §10 the hospital)
  - docs/DESIGN_Scenario_Macros.md — §19.3 the emergency-services macro (LC-1), the incident injects (LC-2), the incident-response evaluation (LC-5)
  - docs/presentation/PLAN_Tutorials.md — the tutorial that follows it (row 2, later)
-->
# HANDOFF — coordinator → tutorial: the Living City SHOWCASE on demo-city — the whole incident response in one scenario (`2026-12-30`, R-4461)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. **After T114.**

🔒 User, `2026-12-30`: *"I would like to have a scenario showing the complete incident response in living city. Some kind of a showcase created on the demo
city terrain. Something that combines all parts, like firefighters and medics and police. That means the incident needs to light the building and wound people
around. something like a car ramming a building on the square and exploding where there are walkers around."* → *"showcase scenario approved. give it to
tutorial lane please as later i need a tutorial for that."*

⭐ **Build it in the EDITOR, the way a tutorial would** — every gap you meet is filed AND fixed by you (R-18000), so the later tutorial walks a path that works.
⭐ Only EXISTING pieces; a defect in a service goes to its owning lane as a NOTE, never a local stand-in.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13352** — `lc-showcase-square` on **demo-city** | ⭐ **the square:** a population area of walkers on the market square by `com-hall`, live traffic (a `TrafficDemand`) round it. ⭐ **the stations** — hospital, fire station, police station (and a news station) — added as SCENARIO buildings from the Living City templates (`ScenarioTerrain` templated buildings) at the city's edges, each with its linked station entity; ⛔ demo-city itself is NOT changed (the urban-battle scenarios use it). ⭐ **the dispatch HQ** macro takes them under it. ⭐ **the attack:** `incident-ram-then-blast` — a car rams `com-hall` and explodes among the walkers; the hall catches fire; people drop, freeze, run; the walking wounded go to the collection point; a witness phones it in. ⭐ **the response, unscripted:** a patrol car first, the cordon on every road into the square, traffic held out, the police and news helicopters circling; ambulances staged then called in, triage, treatment, stretchers, the air ambulance from the square to the hospital roof; the fire engine at its stand 15 m off, monitor and crews putting the hall out | ⭐ `scripts/scenario-regression.sh lc-showcase-square` with REALISM rows per service (R-3130) and the end state: the fire OUT, the scene SECURED, every living casualty treated and moved (and the dead taken in — R-4462, when ship's CE-13354 lands). ⚠ Rows that are red because a service is not finished stay as honest rows naming the owning row (CE-13348 admission, `ir-fire-rescue`'s carry, CE-13334 one incident for many calls) — ⛔ never reworded to pass. The `description` tells the story for a viewer; `preview.jpg` |
| 2 | **the tutorial** — LATER | the tutorial the user asked for, walking the build of row 1 in the editor | ⏸ not now — it follows when the Living City programme closes (T117 / T118 are deferred the same way) |

⚠ demo-city is big: its load time on every run is the deliberate exception to "develop on minimal data" — debug a single service on `living-town`, where
its feature scenario lives. ⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row.
