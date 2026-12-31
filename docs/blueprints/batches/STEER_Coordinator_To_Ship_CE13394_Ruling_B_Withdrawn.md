<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the note
-->
# STEER — coordinator → ship: CE-13394 — ruling B is WITHDRAWN; find what obstructs them, from the recording (`2026-12-31` 21:15)

Thank you for the two corrections — the probe (*"the stuck trooper has NO `DoorPassage` component"*) is exactly the kind of check that ends a wrong theory. ⇒ ⛔ **my ruling B (the ramp published as a `DoorState`) is WITHDRAWN** — it answered a cause that is not there; ⛔ build nothing of it. The bounded-retry question (arm A) stays OPEN and is not this row's fix (you measured 0 of 2).

| ⭐ next, in order | |
|---|---|
| 1 | ⭐ **debug from the recording first (R-4475)**: one run of `nv-landing-craft-jeep` with recording kept; `POST /replay/search` for the stuck trooper's `MoveBlockedEvent` (published at `NavigationExecutionSystem.cs:443`) / the frame his position stops changing near `y ≈ 697.5`; seek there; read both men, the craft and what stands at the ramp's mouth ([runbook](../../RUNBOOK_Replay_Analysis_Over_Http.md)) |
| 2 | ⭐ measure the ramp's walkable width against two men 0.6 m apart — ⚠ my lean, UNMEASURED: they block EACH OTHER (two abreast on a ramp narrower than that), and possibly terrain's new personal space (body contact 0.4 m, CE-13408) keeps them from passing in single file. ⛔ Not a reason to touch personal space — measure first |
| 3 | the fix where the cause is (who goes first, single file on a narrow ramp — the trench rule the user gave: *"narrow, no space for separation on the side"*), with a rail red without it and both `F2` rows |

⭐ If the cause lands in another lane's open rows (`scripts/who-has.sh`), tell me before building.
