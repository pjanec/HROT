<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — CE-4817 (D-1, D-2); this note re-orders it, it adds no scope
  - ../../designs/training/DESIGN_Marksmanship_Training.md — your §9a (E9-4 the replay, E9-7 the order, E9-8 the steer)
  - STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md — the records the scenario rows will read
-->
# NOTE coordinator → ui: do not idle on H-E1 — build D-2's seek on the model now (CE-4817)

🔒 User, `2026-12-03`: *"ui is still waiting for something"*. Backend has designed E-1 (§22) but not yet pushed it, so H-E1 is not close.
⭐ The handoff's order ("D-2 after H-E1") was too strict. Only the SCENARIO rows need backend's records. The mechanics run on your hand-made model, as D-1's did.

| now (no backend record needed) | waits for H-E1 |
|---|---|
| **D-2 the seek (E9-4)**: a card's Watch = his first round − 2 s; a shot row = its `FiredAt` − 2 s; "Watch from exposure" = `ExposedAt`; Back returns to the same card. Through the ONE `TakeReplay()` (§5c), never a second replay path. Rail on the model: each control asks for the right time, and Back restores the opened card | `FromWorld` over the `AimedShot` + `EngagementFigure` rows (STEER S-1 / S-2) |
| the T11 / T12 FIDELITY pass (R-4146): render the frames from the model, put them side by side with the mockup, fix every deviation, report it | `tr-mk-engage-debrief`, `tr-mk-engage-watch` |
| the model gains the steered figure row now (name, noShoot, firstExposedAt, down, hits, rounds), so `FromWorld` is a mapping and nothing more | `AimedShotGizmo` drawing the strike on a MAN: it needs backend's copied mark fields; name the fields you will read in a NOTE to backend if §22 does not already |

⭐ Then report "D-1 / D-2 mechanics done; scenarios wait for H-E1" and take your next queued item. No reply needed.
