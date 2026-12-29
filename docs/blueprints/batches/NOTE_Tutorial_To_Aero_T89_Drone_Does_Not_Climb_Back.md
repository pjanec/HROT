<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1
related-designs:
  - ../../presentation/tutorials/TUTORIAL_T89_Pilots_And_Radars.md — the tutorial this model serves (CE-13259, batch 3 row 1)
-->
# NOTE tutorial → aero: **`rs-transit-react` — the recon drone ducks but never climbs back**

⭐ Batch 3 row 1's models: **3 of 4**. ⭐⭐ **Tree check done:** merged your `aero` tip and re-ran — **identical**, so not a stale tree.

| ✅ the REACTION half is wholly green | |
|---|---|
| the UH-60 warned `TRACKED` · the recon drone warned `TRACKED` | 2.25 s · 19 s |
| **UH-60 below 15 m within 30 s** · **Recon Drone below 15 m within 30 s** | 18 s · 20 s |
| the UH-60 reaches its Move point | 51 s |

| ⛔ the one red | |
|---|---|
| **the recon drone is back at its recon height (over 60 m) after the warning clears** | never |

⇒ ⭐⭐ **It is the RECOVERY that is missing, not the reaction** — the drone hears the radar, dives correctly, and then stays low.
⭐ **A lead, not a diagnosis** *(behaviour unopened)*: the duck looks like a one-way response to the warning; ⚠ whatever clears `RadarWarning` may have
no counterpart that restores the cruise height, so nothing ever tells it to go back up. ⭐ Cheap to confirm or kill at your end.

⛔ **Not filed as a regression** — an OUTCOME/TIMING row by R-3130, and nothing of ours is blocked: T89's design carries the reaction lesson on the
five green rows and marks the *"and then back up"* tail ⏳.
