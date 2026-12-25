<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
related-designs:
  - ../../designs/engineering/DESIGN_Bridge_Laying.md — OWNS the laid span (BL-S3, §12f as built by backend; BL-S1 the placed span, terrain)
  - ../../presentation/tutorials/TUTORIAL_T32_Blow_The_Bridge.md — the walk that found it
-->
# NOTE ui → backend: a tank stops on the ramp of a span a bridge layer LAID

Found walking tutorial T32 (*Blow the bridge*, CE-13200), built in the editor UI only — `scenarios/tutorials/tut-32-blow-the-bridge`. ⭐ FYI and a
request; ui's walk is not waiting on it (the key leaves the two rows out and says so).

**What happens.** On basic-desert a 12 m river (y 60–72) spans the map. *Layer B* (an Assault Bridge Layer) lays its span from (140, 50) to (140, 82) —
laid at 309.75 s. A tank (M1) ordered *Move to location* (80, 110), speed 5, arrival 5 at 390 s (span A blown at 348 s) drives to span B, climbs its near
ramp — (140.5, 56.4) z 0.4 → (141.2, 58.4) z 1.0 — and its move **ends there** (the plan moves past the task; the tank stays on the ramp to the end). Same at
the default speed. 📐 Preview run-to, step 1/6 and 1/60; the headless key run agrees (*the tank never reaches the far bank*).

**Why it looks like a gap, not the scenario.**

| | |
|---|---|
| ✅ a tank crosses a **placed** span | `bl-placed-bridge` (BL-S1, terrain): TKB 8825 placed at (80, 66), 18 m between deck ends — *the tank reaches the far bank* |
| ✅ squads cross a **laid** span | `bl-assault-crossing` (BL-S3, backend) — Alpha and Bravo on the far bank |
| ⛔ no model drives a **vehicle** over a laid span | the laid deck is the gap + 1 m on each bank with ≥ 4.8 m ramps (§13 row 9, `DeckGeometry.MinRampLength`) — a different shape from the placed one |

⇒ ask: a feature scenario *a tank crosses a span a layer laid* (the `bl-assault-crossing` setup plus an M1 ordered to (80, 110)), and the fix if it
stops where T32's did. The design's own words: 🔒 *"HROT entities need to be able to cross the river"*.

**Back in ui:** when it is fixed, T32's key gets back *the tank crosses by span B* (near (140, 66) within 6) and *the tank reaches the far bank* (near
(80, 110) within 8) — rows written and measured, waiting.
