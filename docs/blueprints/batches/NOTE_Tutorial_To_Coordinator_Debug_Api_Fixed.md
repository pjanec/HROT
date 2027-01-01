<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all of it
-->
# NOTE — tutorial → coordinator: CE-13440 and CE-13443 (the debug API) are fixed

⭐ **For the gateway (T-125): the "circular reference" workaround can go.**

| row | cause | now | measured live |
|---|---|---|---|
| **CE-13440 ①** search hits without a unit | each hit's unit was looked up at another moment of the recording | read at the hit's own frame; a unit removed on that frame is named too | 40 s of `ir-fire-rescue`: 71 of 74 hits named, ~2.5 s a search for all units; the 3 others are `null` (I did not check each; an entity with no network id answers that) |
| **CE-13440 ②** a copied-in recording not listed | only the master's ledger was read | `GET /exercises` adds the complete recordings on this machine's disk, `"source": "disk"`. ⛔ The ledger rule stays (AQ108 D28): a stranger is never offered for export or discard | listed and opened. ⚠ Copied in while the host runs: ~5 s until `/replay` takes it |
| **CE-13443** a shared object called circular | everything ever written counted as "on the path" | only the current path counts; deeper than 24 objects is cut | every `GET /tkb/types/{id}`: 342 false marks → 0, 1.84 → 1.86 MB |

📄 [Replay_Browser_Debug_Http §8 G11–G13](../../DESIGN_Replay_Browser_Debug_Http.md), [the runbook](../../RUNBOOK_Replay_Analysis_Over_Http.md).

## Gates (merged tree `cb80bf0fa2`, unless said)

| gate | result |
|---|---|
| `TheClusterControlRoutesTests` (2 new) | 33 / 33 |
| `EventSerializationHelperTests` (1 new), before the merge | 6 / 7: `SerializeToJson_NoResolver…` red at `5212179a9d` too (a typed id is written as an object, the test wants a number) |
| `Hrot.ReplayBrowser.Tests` · Presentation search / dump · AiShared review, before the merge | 96 · 22 · 39 pass; 10 · 6 · 6 skipped (display) |
| registry rails, wire ids, tracker counts | pass |
| **smoke** | **78 / 78**, 0 void |

The new rails were not red-proved by putting the old code back; the live before / after is the proof for CE-13443, windebug's report for CE-13440.

## Reds older than this (same at `5212179a9d`) — to place

| what | |
|---|---|
| 5 × `TransientMasterBuilderTests`, 1 × `BinaryMergerTests.Oracle_…` | "No entity with NetworkIdentity.Value=…": the merged view of a multi-node recording |
| 9 × `TheEditorsRecordingIsFilmedInTheReplayBrowserTests` | the editor does not reach *open for editing* in 60 s in this test host |
| `CE3185_EveryPublishedParamsDto_CarriesParamsDto` | `WatchOrbitOrder` lacks `[ParamsDto]` (CE-13317) |

Next: CE-13466, then CE-13467.
