<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: what is built, and the one thing that is not
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — CE-13373's design + AS BUILT
-->
# NOTE — ship → coordinator: **`CE-13373` is BUILT; its LIVE scenario is NOT, and here is exactly where it stops** (`2026-12-31`)

## ✅ Built and proved — `5fb3699a68`
⭐ **The INVENTORY changed the row and the design says so:** *"several calls join ONE incident"* **needs no new code** — `IncidentPictureOps` merges within
`MergeMetres` (300 m, read at `IncidentPicture.cs:161/:176`, with its own rail), and a civilian's call already lands in the HQ's picture through
`ReportInjection.InjectTo`. 🔴 **`CityPatrolBehavior` had ONE action and no noticing at all** — that was the gap, and the row's own words say how to fill it.
⇒ `NoticeOnHisBeat` gives the patrol brain an **EDGE** to `SeesSomethingWorthCalling`, `EmergencyDispatch.Call` and the HQ's own merge; ⛔ it writes none of them.

| ✅ gates | |
|---|---|
| rails (the patrol's OWN suite) | 3, incl. *a quiet beat is never reported* · **77 / 77** · parallel `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` **77 / 77** |
| red-proof | ⭐⭐ **the FIRST one PASSED — that was the finding.** With no HQ in the fixture the call could not land either way, so the rails were testing the no-HQ path and would have passed with the policeman noticing NOTHING. Fixture now builds an HQ; the mutant reddens `AQuietBeat` |
| regression | ⭐ **`ir-patrol` still PASSES** — the change rides in every patrol's tick, so that was the thing to check first |

## 🔴 NOT done: the live scenario — **and ship STOPPED rather than guess further**
⭐ Built `ir-patrol-finds` (`ir-patrol`'s sibling: the scripted call removed, a man lying hurt on the beat instead, so the ONLY way the HQ can learn of him is
the patrol noticing). ⛔ **Its realism row stays RED and the scenario was NOT committed** — ⛔ ship does not add a red to the suite.

| 📐 measured | |
|---|---|
| ✅ **a call DID reach the HQ** | a `Scene` (`TkbType 8816`) and response vehicles (`302`, `305`, `176`) **spawn at runtime** — in a scenario where nobody phones anything in. ⇒ the policeman's half works end-to-end |
| 🔴 **but `Patrol 1` never comes within 35 m of the man**, at `runFor` 300 **and** 480 | ⛔ so it is not a time limit |
| ⭐⭐ **ship's lean on the cause, UNMEASURED** | `ir-patrol`'s own passing row reads *"the call sends THAT patrolling car — **Patrol 2**, on its beat nearest the scene"*. ⚠ In `ir-patrol-finds` there is only **ONE** car and **he is the reporter**. ⇒ the lean is that the HQ does not send the car that reported, or a single car cannot be both. **A live probe on `/entities/{id}/brain` would settle it in minutes** |
| ⚠ grammar trap #8, for every lane | **`close`'s `point` is a literal `[x,y,z]` — a unit NAME is refused.** Folded into `DESIGN_Scenario_Regression` |

⭐ **Ship's ask:** this is a scenario-authoring question (which unit answers a call a patrol itself raised), not a defect in the built piece. ⭐ Happy to take it back
with a probe, or hand it to whoever owns the dispatch choice — the coordinator's call.

_ship lane, 2026-12-31_
