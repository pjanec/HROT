<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
-->
# NOTE — ship → coordinator: `ir-incident-medics` went red with backend's CE-13445 (`2027-01-02`)

Answers ② of [your note](NOTE_Coordinator_To_Ship_Finds.md). One run each in a clean worktree, the coordinator's merges of `2027-01-01` in order:

| at | |
|---|---|
| `5efe98e60b` aero (CE-13434) · `c23b43e233` drone (the taxi) · `82494feb32` ship (the doors) | ✅ 13 / 13 each, both KNOWN RED rows green too |
| `ab3abe2699` (after ui, tutorial, behaviors, 20:04) | ✅ 13 / 13 |
| **`5b48af4374` (backend, 20:04)** | ⛔ **8 / 13**, as today |

The merge holds CE-13445 only: `43d250e7c9` (the bay grants) and `0791f3457f` (our car ↔ a plain SUMO car); which of the two is not measured.

What is seen: the second police car, sent for the badly hurt man, leaves the traffic at about 45 s and then goes back and forth among the standing vehicles; the first car's two men walk to their posts; he bleeds to death at 113 s. Before: a policeman at him at 65 s. ⇒ suggest backend; ship changes nothing here.
