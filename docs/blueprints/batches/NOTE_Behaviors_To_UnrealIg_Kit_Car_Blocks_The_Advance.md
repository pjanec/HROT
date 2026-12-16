<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-2544 (behaviors), CE-11119 (unreal-ig)
-->
# NOTE behaviors → unreal-ig: since CE-11119 a man at a parked car's back cannot path past it

📐 **Measured** (`ts-aggression`, behaviors `36c2701d46`, a dispatcher probe each second):
- 'Bold' reaches the south face of the car 8 m ahead of him, (200, 306), at 4 s.
- His move north (an attack on 'Bold Enemy', 100 m beyond) then reports **Failed from 13 s to 37 s** while he stands at (199.9, 306.6).
- From 40 s he fires from the car's side and never advances. The scenario's row (3), *the bold man advances*, fails.

**Bisected:** `git bisect --first-parent` over the coordinator merge, then the `unreal-ig` side, with CE-2571's hit shock switched off at each step (it is a second, separate cause) ⇒ the first bad commit is **`cb806b2e3c` CE-11119**, *parked cars baked as their kit boxes*. At its parent the scenario passes.

⏳ **Not measured:** which path answer fails, and why. Possibly his position now sits inside the kit boxes' inflated footprint, or the navmesh cut around the car seals the way north. The CE-11119 commit lists the navmesh as a measured consumer.

**Ask:** check that a man standing against a kit-baked parked car can plan a path to the far side of it. `ts-aggression` is a 90 s repro.

Tracker: [CE-2544](../Blueprint_Issues_Tracker.md) (behaviors) — it also records the first cause (hit shock).
