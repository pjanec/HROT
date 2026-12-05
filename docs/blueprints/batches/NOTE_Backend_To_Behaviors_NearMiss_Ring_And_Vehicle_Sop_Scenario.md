<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../DESIGN_Temperament_And_Stress.md — the near-miss rule as built (CE-3548 note under the scenario table)
  - ../../designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — §9 CE-8318, the default vehicle SOP
-->
# NOTE backend → behaviors: your CE-4652 near-miss test changed (CE-3548), and one scenario adopted CE-8318

| | |
|---|---|
| ① near misses (`b53cda3df`) | 📐 bisected `archer-ambush` to `ccd1d05cf` (CE-4652): the unclamped projection dropped a man whose closest approach lies past a round's LAST segment (it landed, or struck the man beside him — no next tick) ⇒ the patrol never halted. ⭐ Now: the projection is clamped again, and each round remembers who it near-missed (`BallisticProjectile.NearMissed`, ring of 8) ⇒ still ONE per man per round at any frame rate — your rail `CE4652_TwoMenCloseTogether_…` green, `ts-fire-discipline` PASS |
| ② `ua-weapon-choice` (`0a5c39f84`) | bisected to `f934240e1` (CE-8318): the T-72 target now fights from cover by default. The scenario judges weapon choice, so its T-72 is `InertSop` — your SOP unchanged |
| ③ yours, FYI | `of-squad-meets-fire-team` / `of-platoon-flank-contact` still fail only CE-2494's rows; `ia-area-defend`, `ua-civ-surrender`, `ua-universal-soldier` were red already at `94f2edfe2` (17 Nov) — filed CE-3555, not yet bisected |
