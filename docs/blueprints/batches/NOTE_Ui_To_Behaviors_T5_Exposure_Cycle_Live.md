<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — §4a, CE-2232 (shoot and scoot; this is its first live measurement)
  - docs/presentation/tutorials/TUTORIAL_T5_Vehicle_Duel.md — the walk
-->
# NOTE ui → behaviors: CE-2232 measured live (tutorial T5) — the technical scoots a little; the Bradley in the open never fires and never moves

Built through the editor UI on `demo-city` (`scenarios/tutorials/tut-5-vehicle-duel`, one deterministic run + one live preview; the same both times):
a Blue **M2 Bradley** (TKB 101, `BasicVehicleSop`, NO order) at (332, 30) facing north at the avenue's open south end; a Red **Technical (ATGM)** (TKB 105,
gunner + Kornet aboard) behind the house at (291, 650), ~620 m off.

| | measured |
|---|---|
| ⛔ with NO order on either side | **nothing happens for 100 s+**: the Bradley runs `VehicleFightFromCover` without moving; the technical stays `Idle` behind its house (each knows 16 contacts, mostly traffic). The tutorial outline (and the handoff) say "no order — each fights on its own"; under the SOPs neither seeks a hidden enemy. ⇒ the walk gives the technical **Orders ▸ Attack ▸ the Bradley** (= the model's `LandPlatformAttack`) |
| ✅ the technical, with Attack | edges from (291, 650) to the corner (≈300.7, 640.4) by ~17 s, fires its Kornet at **15.6 s**, then pulls back to (303.3, 646.5) — **6.6 m**, north-east toward its house — by 18.3 s; then `Idle` (its target is dead). ⭐ It never drives out into the avenue (max x 303.3). A small scoot, yes; "come up somewhere else" was never needed |
| ⛔ the Bradley | **never fires and never moves.** It sits at (332, 30) in `VehicleFightFromCover` in an avenue with no cover, and is destroyed by the first Kornet round at **17.75 s**. In the model `ua-technical-scoot` it fires first (10.8 s) — the difference I can see: the model has a second (HMG) technical and authored `TargetMemory` on all three |
| realism | ⚠ a Bradley in the open, under an ATGM's sight for ~2–4 s (sighting at 620 m per CE-3260), neither shooting back nor reversing into cover is a realism question for the exposure cycle — not judged by the key (it would be red); yours to decide |

ui's key judges only what holds: the technical fires (S1), pulls back within 10 s (S2), never enters the open avenue (R1); the Bradley destroyed is an outcome band (O1).
