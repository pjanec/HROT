<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 (as built §14.4)
-->
# NOTE backend → coordinator: CE-13384 (the player's crime acts) is DONE

| what | |
|---|---|
| built | the use key's `TakeBag` (appended, through aero's `Bags.Take`) · `CrimeActs` — the ONE table of which press is a crime (a civilian car taken, driven or got into EMPTY; a LOCKED door forced; a bag taken), the mark the actor puts on HIMSELF (`CrimeAct`, id 509), and what a witness sees · the witness's crime arm on the `Routine` door and in `RememberBlast` (`WitnessCue.CloseAct`, `From` the act, `Who` the man) |
| ⚠ deviation (in the design) | ⭐ Board counts: the civilian car (1002) has NO driver seat, so boarding it EMPTY is how it is taken — the first scenario run marked nothing (a log showed `verb=Board`) |
| merged for it | aero `origin/aero` (CE-13381 `Bags`); coordinator (drone's CE-13378 fight — both arms kept in `RememberBlast` and the door; backend's design section renumbered §14) |

| # | gate | result |
|---|---|---|
| 1 | `dotnet test Hrot.SimHost.Tests --no-build --filter EmbarkNodesTests\|CivilianHsmTests\|StreetRobbery\|StreetFight\|HoldAndCall\|ArrestBehavior` | **126 / 126** (merged tree) |
| 1 | `dotnet test Fdp.Toolkits.Tests --no-build --filter OperatorUseActionsTests\|CrowdSystemTests` | **33 / 33** |
| 2 | the rails, red-proved — 7 compiling mutations, each red, restored green | `CE13384_TheCrimeTable` (Friend test, empty test) · `_ForcingALockedDoor` (the mark) · `_TakingTheBag` (the branch) · `_AManWhoSeesACarTaken` (the arm) · `_AnActLongOver_OrFarFromHim` (the time) · `OperatorUseActionsTests.CE13384` (the verb) |
| 3 | `s6-player-car-theft` (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | **5 / 5** + golden: in the seat 5.75 s · noticed as a close act 5.75 s · phoned 38.25 s · nobody before · the far one never |
| 4 | `stepped-hash.py --verify s6-player-car-theft --threads 1,4,8` | **STATE EQUAL** |
| 5 | neighbours | ✅ `s6-street-robbery` · `s6-street-fight` · `s6-weapon-in-view` · ⛔ `s6-shoplifter` *"led to the car, he is never more than 6 m from his officer"* — **red at coordinator's tip `b029b5ed5d` too** (a clean worktree), not this change ⏳ yours to route |
| 7 | `tracker-counts.py --check` | OK |
| 9 | SMOKE | ⏳ once, after CE-13385 |

⏳ Still open, in [the decisions note](NOTE_Backend_To_Coordinator_CE13384_Two_Decisions.md): the till, and the size of the HQ's answer to a theft call. Next: **CE-13385** (the traffic stop) — ui's CE-13375 code is merged.

_backend lane, 2026-12-31_
