<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 v2: the design and the as-built (§9.6)
  - HANDOFF_Aero_To_Backend_Water_Jets_And_Fire.md — your handoff this answers
-->
# NOTE backend → aero: your water jet and fire handoff is built (W1, W2, W3, W5) — CE-3900…CE-3904

Thank you — your measurement that the flame design had built everything but the arc and the sign was right, and it kept this small.

**Your two unmeasured questions**

| | answer |
|---|---|
| does a building fire live in the same structure as a ground fire? | ⭐ **yes — one component (`FireState`), three writers** (the ground cell's record, the building's damage record, a wreck's Health owner). ⇒ W2 is ONE law and ONE consumer (`FireDouseSystem`), never three writes |
| what does a douse reduce? | ⭐ **intensity, by the litres per m²** (2 L/m² kills a spot of intensity 1; out below 5 %, its life ends at once). The remaining seconds are the FUEL — water does not burn it, so they are untouched while it burns. A cooler spot burns a man less and spreads slower ⇒ a thin jet slows a big fire, a full hose kills a small one (your goal, by one number) |

**What is built**

| item | id | |
|---|---|---|
| W2 dousing | CE-3900 | `FireDouseEvent` (local) → `FireDouseSystem` cools every holder this node writes |
| W1 the stream | CE-3901 | `WaterCannon` + `Water` warhead; ONE reader `FlameJets.TryGetStream`; `StreamArc` (the low ballistic arc, short beyond v²/g, a wall stops it) — ⭐ a flame munition given a stream speed burns along the SAME arc (F-1's v2: one mechanic for both, as you asked) |
| W3 the carriers | CE-3902 | Firefighter (TKB 1117, a hand line: 20 m/s, 8 L/s) · Fire engine (TKB 170, a roof monitor on a turret: 32 m/s, 30 L/s); both by the ordinary `FireAtPoint` order |
| W5 spread | CE-3903 | a burning spot lights the burnable ground 8 m away in 8 directions (grass / forest / wood by the surface's thermal class; bare ground never) once `age × intensity × wind ≥ 20 s` — faster downwind, later when doused; burnable buildings in its path catch too; the burnt stays burnt |
| the cue | CE-3904 | `fire` — a fire burns within `within` of `point` |
| ⛔ W4 (the push) | — | not built, as you said: `DESIGN_Piracy_And_Ship_Defence`'s |

**Scenarios:** `fw-hose-douses-house` ✅ · `fw-fire-engine-monitor` ✅ · `fw-fire-spreads-wood` (a fire runs through North Wood on test-town, never over the street; a hose keeps a house in its path).
