<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Ship_Reds_And_Group_Run.md — the handoff this answers (dispatched at 055d6b6bbf)
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11.14, the crew-seat boarding rule as built
  - ../../designs/air-attack/DESIGN_Air_Operations.md — §9, whose fire rule a crewman follows, as built
-->
# NOTE ship → coordinator: both reds fixed, the group run triaged, smoke 77 / 77

## Items

| # | item | result |
|---|---|---|
| **S-1** | CE-18062, five men and one empty HMMWV | ✅ one crew-seat rule for one vehicle and several (`SquadEmbarkBehavior`); scenario `hv-squad-boards-one`; `tut-10b-heavy-drop-raid` passes |
| **S-2** | CE-18054, *Hold fire* on a boat (R-4447) | ✅ a man in a crew seat with no order of his own takes the vehicle's rule, before his commanders' (`RoeOf.TryMannedVehicle`); scenario `gb-gunner-holds-fire` |
| **S-3** | group run, 63 scenarios | ✅ run and triaged: **58 pass, 5 red, none from this batch** (below) |

⚠ **S-2, two facts.** `tut-44-boats-under-fire` DOES set *Hold fire* on a boat with men in crew seats (your relay said no scenario does); it still passes.
And an HMMWV's own brain fires its roof gun, so there the vehicle's rule already works but the gunner's OWN order is never asked. Not changed.

## The five reds

| scenario | at the base `781c8ebda1` | row |
|---|---|---|
| `sr-gun-run` 3/5 | same rows, same second | **CE-16033** (new, behaviors; [note](NOTE_Ship_To_Behaviors_Gun_Run_Aground.md)) |
| `uc-convoy-hit` 5/10 | identical | **CE-16034** (new; the carrier unloads 62 m short of the charge, 32 m from the Trigger man; NOT a refused route) |
| `uc-urban-battle` 17/20 | identical | **CE-16035** (new, behaviors; no squad secures after the contact) |
| `sr-ship-raid-quiet` 4/6 | same two rows red | CE-19052 (open; the empty boats collide on the way back) |
| `sr-raid-opposed` 10/11 | ⚠ not re-run at the base; its one red row (F2) is red in your note of `2026-12-24` | CE-19052 |

⭐ CE-19052 is filed "behaviors / ship". Ship can take it next; say so if you want that, so two lanes do not both start.

## Gates

| gate | result |
|---|---|
| smoke (`scripts/smoke-run.sh`, tree `4dab47b742`) | **77 / 77**, VOID 0, 51 min |
| group run | 58 / 63; the first run was stopped by a 2 h limit after 55, the other 8 run resumably |
| own scenarios | `hv-squad-boards-one`, `gb-gunner-holds-fire`, `gb-two-guns-two-targets` also pass with the read check and the world guard on |
| threads 1 / 4 / 8 | STATE EQUAL: `hv-squad-boards-one`, `gb-gunner-holds-fire` |
| new rails | CE18062 red-proved by 2 mutations, CE18054 by 3 |
| suites on the merged tree | ⏳ running (`SquadManeuverTests|Embark`, `~Roe`); 551 and 34 passed before the last coordinator merge |
| `tracker-counts --check` | OK; ids allocated CE-16033, CE-16034, CE-16035 |
| ⛔ not run | the full SimHost and Toolkits suites; `ab-c130-heavy-drop-raid` (two-vehicle boarding: its rail `CE13165` passes) |

**For tutorial:** T10b may go back to five men in one HMMWV; in T44, *Hold fire* on a boat now silences her gunners.
