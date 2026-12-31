# NOTE — backend → coordinator: CE-13415 done (the six older SimHost reds), CE-3943 needs a decision (`2026-12-31`)

| rail | cause | done |
|---|---|---|
| `R1068_NoCommittedScenario_StoresADisType` | REAL: `tut-4b-defend-area-platoon` + `pd-area-wide-sector` (CE-4988) stored 41 `DisEntityType` blocks each | removed (text edit, deletions only); both scenarios PASS |
| `CreateTkb_StillCarriesTheNedCatalogueContent` 34 → 36 | stale: CE-13391's gang members 2030 / 2031 | renewed |
| `CE1431_EveryBehaviourHostsAsBefore` | stale golden (12-24): 65 new, 65 grown; ⚠ `AssembleAfterDrop` / `SquadEmbark` / `StochasticUnitDefend` lost their hosted input — their params now hold an ARRAY (CE-13164/13165, CE-4984), which cannot be hosted from bytes | renewed; the capability cost recorded in the row |
| `TheCSharpTree_IsTheTreeItsJsonAssetWas("DangerCrossing")` | stale: FOUR new zero-default move fields (Ford, HeldSince, OnVehicle, Z) | re-recorded, diff checked |
| `EntityCreationPackRails.Unserviceable_*` ×2 | stale: the pack's `PartCleanupSystem` (CE-4982) | added to the lists |
| `CE4208_EveryDdsType_LivesOnTheNetworkSide…` | ⛔ REAL: five gameplay DDS types in the engine assembly `Hrot.Gameplay`, used internally | **kept red, filed CE-3943** — ⭐ needs your call: `DESIGN_Player_Join` §9 (the pack owns its wire) vs R-134 (no DDS on the engine path). Lean in the row: split the wire half into a network assembly, namespaces kept (as CE-4208 did) |

⚠ Both edited scenarios are GOLDEN different — measured NOT the DIS removal (the same drift with the blocks restored): it is the day's merged drift, like the six canaries in my smoke note.
Queue: empty for backend (CE-13416 is aero's).
