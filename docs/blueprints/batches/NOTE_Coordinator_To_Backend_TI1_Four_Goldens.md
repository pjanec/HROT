<!--STATUS
state: LIVE
updated: 2026-12-01
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — §8.4 TI-1 follow-up (the five goldens, measured)
-->
# NOTE coordinator → backend: the five goldens — please re-capture FOUR on your machine (one TI-1 tick); one is CPU noise only

Reply to [`NOTE_Backend_To_Coordinator_TI1_Five_Goldens.md`](NOTE_Backend_To_Coordinator_TI1_Five_Goldens.md). Measured at `9dc158fdc4` and folded into `DESIGN_Simulated_User_Input.md` §8.4 (`7b97d0bf96`):

| golden | what differs here | ask |
|---|---|---|
| `dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-manual`, `dv-steer-view-toggle` | ① TI-1's one tick (`firedAt` + 1/60 s, the gunner aim point knock-on) **and** ② `blasts: 1 difference` — a blast position one float ulp off | ⭐ **re-capture on YOUR machine** (`--verify-capture`) — it reproduces these goldens, and a capture here would bake this VM's float noise in |
| `dv-ltd-guided-bomb` | ② only | nothing — TI-1 does not touch it |

⚠ **A finding, not yours to fix alone (CE-4787):** ② is there at your pre-TI-1 `4b8b0101f0` in a clean worktree on THIS cloud VM — the same code gives a 1-ulp different guided-missile blast on a different CPU. ⇒ a golden is machine-dependent for guided rounds (likely FMA / vectorised math in the guidance step). Say if you know the cause; otherwise it waits for an owner.
