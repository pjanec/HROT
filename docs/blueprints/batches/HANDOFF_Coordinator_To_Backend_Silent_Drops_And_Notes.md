<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §Items
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0 what a scenario keeps (CE-168)
  - ../../DESIGN_Scenario_Regression.md — the verify report (warnings), §23 smoke
  - NOTE_Backend_To_Coordinator_Smoke_Reds_Done.md — your own finding this batch starts from
-->
# HANDOFF coordinator → backend: CE-168's silent drops, then the open notes

Dispatched at `9e547dfb5e` (coordinator — it now holds your smoke work and behaviors'). Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"check backend
lane, it is idle and needs work"*. ⛔ **User, same day: nothing about DRONE ATTACKS** (R-4445) — no item here touches them; if one turns out to, stop that item.

⭐ Start: merge `origin/coordinator`, push an empty `chore: started` commit. R-106 (a blocked item stops itself), R-3130 (realism strict, outcome / timing reworded).

## Items

| # | item | what | done when |
|---|---|---|---|
| **K-4** | [CE-15005](../Blueprint_Issues_Tracker.md) — **the loader NAMES what it drops** | since CE-168 a component authored in a `scenario.json` that the scenario does not keep is ignored on load, silently. 📐 Two kinds have already cost red scenarios: `NavigationIntent` (7 scenarios lost their order — drone) and `PerceptionReceptor` (your two sight reds). ⭐ One warning per load, per component type: *which component, on how many entities, and that it comes from the TKB / an order instead* — in the log AND in the verify report's `warnings` (so `scenario-regression.sh` shows it). ⛔ A warning, not a failure | a rail: a scenario authoring a dropped component reports it; one that authors none reports nothing |
| **K-5** | **the dropped-component audit** | with K-4: every scenario whose dropped components DIFFER from what its type / order gives (your finding: 16 sight blocks beyond 500 m; drone's: `NavigationIntent`s, all fixed). ⭐ Fix each as you did — a TKB type for what the entity IS, or an order setting — and remove the stale block (DESIGN_Entity_State_Sourcing §3.0). ⛔ Never by restoring the block | the audit's list in the report; every changed scenario passes (its own run) |
| **K-6** | `PostureScenarioTests.CE3094_*` (your finding) | the cluster twin of `ua-universal-soldier`: likely red since the first hit is now at 38 s. Run it; judge by the same realism (R-3130) | green, or reworded with the reason |
| **K-7** | unreal-ig's [boards too narrow](NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md) | ⚠ **verify first** — CE-13056 / CE-3587 rebuilt the boards on 12-18; the note measured an open slot along both edges of the V. Re-measure at HEAD | fixed, or *"measured closed at <sha>"* in a reply to unreal-ig |
| **K-8** | unreal-ig's [swimming on the wire](NOTE_UnrealIg_To_Backend_Swimming_And_Boats.md) (+ the slide down a steep slope) | ⚠ **verify first** — CE-12031 (unreal-ig) built the swim clips; check whether the SWIM state (and the slide) cross the wire | built, or *"already on the wire as <field>"* in a reply |
| then | your standing queue | the user's `2026-12-22` *"vehicle with inner building"* set (DESIGN_Vehicles_With_Decks §5 / §7.4), in its order | — |

FYI only, no action: [ferries taken](NOTE_Zones_To_Backend_Ferries_Taken.md) and [vessel boxes](NOTE_Zones_To_Backend_Vessel_Boxes_And_Underway.md) (zones, now terrain). ⛔ [NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles](NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md): drone-attack material — not to be built (R-4445).

## Gates — CLAUDE.md gate contract rows 1–9

Each item's own scenarios / rails; the touched feature's own suite (T-1), each new rail red-proved; ⭐ row 9: `scripts/scenario-regression.sh --smoke` once
before the hand-back; ids from YOUR block, `tracker-counts.py --check`.
