<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R79 (this row, CE-13259)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md — batch 3 row 1 (dispatched at `fbda9ba9ad`; retargeted from drone, which never started it)
  - docs/presentation/tutorials/TUTORIAL_T107_Rescue_And_The_Air_Threat.md — the SAM's own sequence (`sam-site`); THIS row is what happens when its radar is taken away
-->
# T89 — Pilots and radars  *(batch 3 row 1, CE-13259)*

## 1 · ⭐ What it teaches — **a radar is a thing you can break, and a pilot is a man who can be late**

| | |
|---|---|
| ⭐⭐⭐ **kill the radar and the SAM goes BLIND — proved by what STOPS** | `ad-radar-hit` (4): *(F1)* the Apache **is warned** before the hit → *(F2)* **the warning CLEARS** after it, *"the SAM lost its track"* → ⛔ *(R1)* **never warned again while the radar is out** · ⛔ *(R2)* **the SAM fires no missile after the hit** ⇒ ⭐⭐ two positive rows then two negatives: the lesson is the SILENCE |
| ⭐⭐ **being warned is not enough — you must get DOWN** | `rs-transit-react` (4): the UH-60 and the recon drone are each *warned `TRACKED`*, and each is **below 15 m within 30 s** ⇒ ⭐ the drill is measured in **metres and seconds**, not named |
| ⭐⭐ **a pilot who is LATE loses** | `ac-ir-hits-late`: *the MiG fires* · **the late F-16 is hit** ⇒ ⭐ the same duel, decided by who acted first |
| ⭐ **…and a pilot who FIXATES eventually loses too** | `ac-stalemate-lapse`: *a pilot lapses* → *someone is down* |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*RadarWarning.*|.*PilotSkill.*|.*Fixation.*|.*ClutterFloor.*","label":"Class"}` → **2**, both the
RECEIVING half: **`RadarWarning`** (`FDP/Toolkits/Fdp.Toolkits/Perception/Radar/RadarComponents.cs`) and **`RadarWarningReceiverSystem`**.
⇒ ⭐ the same pair T107 found — **`SEARCHED` / `TRACKED` are states a target HOLDS**, which is why `ad-radar-hit` can assert that one *clears*.
⛔ **No `PilotSkill`, no `Fixation`, no `ClutterFloor` class** — ⇒ the pilot's lateness, his fixation and the clutter floor are **not named types**.
⚠ `label:"Class"` hides structs, fields and rules; after T105 *(`AmmoLoadout` was data, not a behaviour)* and T26 *(the fording depths were fields)*,
⭐ **the strong prior is that all three are DATA on the type or the brain** — ⛔ not established here, and the walk should say which.

## 3 · Takes — ⏳ to be walked

⚠ **Two terrains, deliberately:** `air-range` for the duels, `city-battle` for the radar and the transit — ⭐ both small (R-4440).
⭐ **T107 is the companion:** it walks the SAM doing its job; **this row walks the same machine losing its eyes.** ⇒ the two should be read together,
and a reader who did T107 already knows the warning words.
