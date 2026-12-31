<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
-->
# HANDOFF — coordinator → backend: six older red rails and one traffic-stop row (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13414** (the same kind of work — red rails). Stability first (R-4473). Found by drone ([its note](NOTE_Drone_To_Coordinator_Car_Doors_Built.md), findings 2 and 5).

| row | what | done when |
|---|---|---|
| **CE-13415** | six older red rails in `Hrot.SimHost.Tests`, red on `coordinator` `25c3acc198` too: `R1068_NoCommittedScenario_StoresADisType` (`tut-4b-defend-area-platoon`, `pd-area-wide-sector`) · `CreateTkb_StillCarriesTheNedCatalogueContent` (34 expected, 36) · `CE4208_EveryDdsType_LivesOnTheNetworkSide…` (the `Deploy…` topics in `Hrot.Gameplay`) · `CE1431_EveryBehaviourHostsAsBefore` (a snapshot to renew) · `TheCSharpTree_IsTheTreeItsJsonAssetWas("DangerCrossing")` (new `Ford`, `HeldSince`) · two of `EntityCreationPackRails.Unserviceable_…` — each: a stale expectation behind a deliberate change (renew it, naming that change) or a real defect (fix, or name the owner) | all green for the right reason; ⛔ no test loosened |
| **CE-13416** | `s6-traffic-stop` (your scenario) row *"Officer B comes up from behind"* — red with and without the doors at 46.75 s: the drunk driver is taken out and the officer stands AHEAD of him. Judge by realism (R-3130) | the row green; the golden renewed if needed |

⭐ Current rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark each row `🟡 BUILDING` and push before code (R-4470). ⛔ No submarines.
