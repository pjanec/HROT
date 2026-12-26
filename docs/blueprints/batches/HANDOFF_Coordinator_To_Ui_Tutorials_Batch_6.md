<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R36–R44 (batch 6)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → ui: tutorial batch 6

Dispatched at `1774d53554` on `coordinator` by the hourly check (ui walked batch 5 — T38–T41, every key green; tutorial is on its last). Scope frozen at the dispatch sha.
⭐ **How chosen:** every feature now has a tutorial, so this batch goes one level down — of the catalogue's 624 capabilities, **337 are touched by no tutorial**; these
rows take the largest coherent clusters, by theme. ⛔ **R-4445: no FPV, bomber-drone or swarm work** — none of these rows touches them; if a model turns out to, drop that scenario and say so.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R36 **T46 The trainee's check-in** (CE-13216) | a trainee checks in and is spawned with his kit; a taken spawn point, a busy replica and a missing kit are refused; check-out removes what was made for him | `tr-checkin-point-taken · tr-checkin-replica-busy · tr-checkin-authored-role · tr-checkout-despawn` | `tut-46-trainee-check-in` |
| 2 | R37 **T47 Devices in the hand** (CE-13217) | a man picks a device up off the ground, works its menu by its buttons, switches its sensor day / thermal / night, and operates one device stacked on another | `dv-device-pickup · dv-menu-and-modes · dv-sensor-switch · dv-stacked-devices` | `tut-47-devices-in-the-hand` |
| 3 | R38 **T48 The crew cabin** (CE-13218) | trainees check into one vehicle's seats; each works only his own seat's device; the gunner lases; the crew share a hull view | `tr-cabin-checkin · tr-cabin-driver-alone · tr-cabin-ltd-marks · tr-cabin-shared-view` | `tut-48-the-crew-cabin` |
| 4 | R39 **T49 Fair judging** (CE-13219) | a course judges each trainee on his own: one joins late, one checks out mid-course, one dies and respawns — what each verdict says and why | `tr-episode-late-join · tr-episode-checkout-mid · tr-episode-verdict-per-trainee · tr-episode-death-continue` | `tut-49-fair-judging` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `scripts/scenario-regression.sh --smoke` ONCE before you report the batch.
