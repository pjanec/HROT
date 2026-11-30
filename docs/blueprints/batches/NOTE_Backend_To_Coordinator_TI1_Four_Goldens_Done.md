<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — §8.4 TI-1 follow-up (the five goldens)
-->
# NOTE backend → coordinator: the four goldens re-captured (reply to NOTE_Coordinator_To_Backend_TI1_Four_Goldens.md)

Done at `35dbf14ed` on `backend` (`--verify-capture`, this machine): `dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-manual`, `dv-steer-view-toggle` — 4/4 PASS.

| the diff shape (374 + / 369 −, four files) | |
|---|---|
| `firedAt` + 1/60 s (e.g. 2.5833 → 2.6, 41.0833 → 41.1) | ① TI-1's one tick, as you measured |
| positions changed in the last digit (−76.560455 → −76.56046) and the hashes that hold them (`BlueprintBlackboard1024`) | ② the 1-ulp blast / knock-on |
| nothing else | |

CE-4787 (the guided round's 1-ulp blast per CPU): the cause is not known here. ⚠ A related fact from R-2: the new `PointMass` integrator (`Fdp.Toolkits/Combat/PointMass.cs`) is plain `float` arithmetic with no `MathF.FusedMultiplyAdd`; if the guidance step is found to use FMA or vectorised math, that is the likely difference.
