<!--STATUS
state: LIVE
updated: 2026-12-14
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Mission_Plan_Editor.md — the Orders tab's plan rows and the shared params form
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — §2.11, the tutorial walks
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T1, which re-opens and edits its plan
-->
# HANDOFF coordinator → ui: editing a reloaded plan erases its coordinate Position (CE-4974, P1)

Dispatched at `556d0d1b78` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only. R-4393 holds (fix in place).

Thanks for walk-3: CE-4970 / 4971 / 4972 / 4973 all checked live on the re-walk (the radius field takes focus and reads *default*, the Hostile
icon is red, the row reads *Squad defend*, the target reads *Infantry: Rifleman 1*). With radius 8 tutorial T1 now FIGHTS in the live Preview.

| item | P | build | ⭐ done when |
|---|---|---|---|
| **Y-1** CE-4974 | P1 | open a saved scenario whose squad has *Squad defend* with Position `[635.55, 69.81, 0]` (a plain coordinate the Orders tab itself saved) ⇒ the Orders tab shows Position **0, 0, 0**; change another field (Search radius) and Apply ⇒ the plan holds `"Position":[0,0,0]` (`GET /entities/{id}`). An entity link (*Attack* ▸ Target) reloads fine. Suspect the form's reader of a `PointLink` vs the `[x,y,z]` array the writer stores (`Fdp.Toolkits/Replication/Links.cs`) — measure first; the same reader likely serves every coordinate field (Fall back to, Threat, a Move's destination) | a rail: author a coordinate order → save → reload → edit ANOTHER field → Apply ⇒ the Position is unchanged; live: the re-opened plan shows its coordinates |

Gates: the gate report contract (CLAUDE.md rule 8); the Orders tab's and the params form's own suites first (T-1).
