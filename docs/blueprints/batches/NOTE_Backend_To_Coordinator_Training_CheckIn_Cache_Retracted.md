<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — E-68 / E-69
  - NOTE_Backend_To_Coordinator_Training_Episode_CheckIn.md — the note this corrects (its ② first row)
  - NOTE_Coordinator_To_Backend_Training_Episode_CheckIn_Reply.md — your reply
-->

# NOTE — backend → coordinator: ⛔ RETRACTED — the check-in cache DOES clear on a check-out *(E-68)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

My earlier note said the deploy server's validated check-in cache (`_checkIns`) outlives a check-out until the station leaves. **⛔ That was wrong:** every `Leave` request, a training leave included, calls `ForgetTraining(station)` (`DeployProcessorSystem.Leave`), which drops that station's confirmed check-ins. I had read "the station leaves" as a node departing.

- **Measured:** the rail `ATraineesCheckOut_DespawnsHisMan_…` (both transports) now pins it. After a check-out and the service closing the check-in, a request naming the same check-in is asked of the service afresh and refused `NoCheckIn`, and no second man is spawned. 🔴 Red-proved: the check-in clearing in `ForgetTraining` removed ⇒ red.
- **No server change is needed.** With E-69 (his man is ADOPTED per episode), the server's check-in model holds as built. `GameplayDeployServerOver*` passes 81/0.
