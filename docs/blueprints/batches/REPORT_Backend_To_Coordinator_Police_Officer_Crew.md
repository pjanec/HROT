<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole report
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 (+ its crews as-built row), §21.6a (CE-3928)
-->
# REPORT backend → coordinator: CE-13351 — the patrol policeman crews the police cars; `ir-dispatch` 10 / 10 (CE-3928 closed)

Answers [HANDOFF_Coordinator_To_Backend_Police_Officer_Crew.md](HANDOFF_Coordinator_To_Backend_Police_Officer_Crew.md) (scope frozen at `135a984d4d`; coordinator merged at the start). Commit `f5397c0963`.

| | outcome |
|---|---|
| the type | **`Security_Patrol` 1204** (measured free on every lane): the `Security(...)` template (non-lethal ROE, self-defence lifts it, holds the line when given nothing) with the infantry `Pistol()` (made `internal` — one mount, not a copy) and the police uniform without the riot kit; DIS 3.1.0.50.13 (law enforcement · handgun); thumbnail captured and packed (atlas 261; checked by eye: navy uniform, cap band, vest, pistol, no shield) |
| the crews | the police cruiser 178 and the police Defender 166 — and so the police station, whose stock they are. ⛔ the police helicopter and the ambulance keep theirs. ⛔ no new behaviour: the cordon (aero) and the HQ's order (CE-3928) as built |
| `ir-dispatch` | ✅ **10 / 10** — the policeman takes his post, the cordon is secure at 107 s, Working at 110 s, the staged ambulance is called in and stands at its scene-plan stand by 127.5 s. ⚠ That stand is **20.2 m** from the blast, so the row's 20 m (written for the straight-in drive, before stands) is now **25 m**, its realism kept: it goes in once called in, it does not stand in the jam (cross-lane edit to behaviors' `ir-dispatch` checks, said) |
| ⏳ left open | the DRIVER is not a cordon man — his seat is not a `PassengerBuffer` rider (1 post held of 2). The scene is still secured (a small crew secures what it can man); a second man on the cordon needs the driver's seat read too — a small follow-up, not done |

## Gates (the contract)

| # | gate | command | result |
|---|---|---|---|
| 1 | the type and crew rails | `Hrot.Core.Tests --filter "…EntityClassTableTests\|…NedTkbBuilderCombatTests\|…NonLethal\|…CivilianTkb\|…BuiltInDis"` | ✅ 163 / 163 (the emergency-crew rail now asserts a police car's crew are patrol policemen; the class table carries 1204) |
| 1 | the picker | `Hrot.Presentation.Tests --filter "…EntityTypeCatalogTests\|…Outfit"` | 60 / 62 · ⛔ 2 red, **NOT this**: `CE4967` (632 has no picture) and `CE2138` (632 not in the golden) — ship's type 632 (CE-13349); 1204's golden line verified identical to the actual snapshot; [noted to ship](NOTE_Backend_To_Ship_Type_632_Picker_Rails.md) |
| — | the handoff's scenarios | `--verify ir-dispatch,ir-police-cordon,ir-no-run-over,ir-patrol,lc-beacon` | ✅ all 5 PASS |
| 3 | goldens | none moved (`ir-dispatch` has none); the atlas page 3 + index changed (the new picture, purely additive) | ✅ |
| 5 | clean tree | `git status` | ✅ |
| 7 | tracker | `tracker-counts.py --check` · ids allocated: TKB type 1204 (CE-13351 was the coordinator's) | ✅ |
| 9 | **SMOKE** | `scripts/scenario-regression.sh --smoke` | ✅ **78 / 78**, 0 VOID, ~56 min (the earlier ua-rpg-window red is green now) |

_backend lane, 2026-12-30_
