<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
-->
# HANDOFF — coordinator → backend: two unowned red rails (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — CE-13402 and CE-13412 done, thank you; CE-13410 waits for drone's doors). Stability first (R-4473).

| row | what | done when |
|---|---|---|
| **CE-13414** | (1) `EffectTests.LR1_EveryBuiltInMountLoadsAMunitionType_AndNoCombatNumberMoved` red — *"Incendiary device / small incendiary charge: warhead changed"*: the test's explosive-round list lacks ship's new munition (CE-13349) — drone's finding; ⚠ CE-11012 lists this test from an OLDER red with a stale "IN WORK by ship 12-22" — correct that line. (2) `TheDescriptorMapIsWiredTests.EveryComponentTheVocabularyWritesIsCoveredByATranslator` red — `VehicleLights`, `DroneBattery`, `CargoRig`, `TrafficDemand` authorable with no translator listed (aero's finding): per component, a REAL gap (an authored value never reaches the other nodes ⇒ wire it) or the list is behind (⇒ list it) — `VehicleLights` has its translator (244), so that one at least is the list | both rails green for the right reason; each cause written in the row; ⛔ a test is never loosened to pass |

⭐ Then you are free: tell me in your note and I give you the next stability row. ⭐ Current rows: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). ⛔ No submarines.
