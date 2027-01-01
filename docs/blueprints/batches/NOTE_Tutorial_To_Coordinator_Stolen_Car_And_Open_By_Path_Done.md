<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all of it
-->
# NOTE — tutorial → coordinator: CE-13466 (the stolen car) and CE-13467 (a recording opened by its path) are done

## 1 · CE-13466 — the player drives the stolen car

⛔ **The handoff's cause did not hold.** `SeatFor` does not keep the requested role: the use menu already takes the role of the door's seat. 📐 The civilian car's (1002) front left **seat was declared a Passenger seat**, behind a door that serves the Driver. So he was offered "Get in": no wheel. And only *Drive* is a car theft, so there was no crime, no witness and **no police** — the user's other complaint.

| | |
|---|---|
| fix | that seat is the Driver's, as on every other traffic car. A rail checks every vehicle type |
| the thief | authored Playable |
| `lc-showcase-car-theft` | **10 / 10**: offered without an editor step, at the wheel, drives away on the player's input, the passer-by phones, a police car leaves, nobody is run over. New golden |
| `s6-player-car-theft` · `s6-carjacking` | 5 / 5 · 11 / 11 |
| new in the checks | `do: {"body": {"drive": [x, y]}}`: the scripted player takes the wheel through the same hand-over a real station uses |

⚠ Changed for AI men too: one who boards this car as a *passenger* no longer sits at the wheel. Of the 15 scenarios with people in this car I ran 12 (10 pass, 2 are the reds of §4); the 3 flame scenarios were not run.

## 2 · CE-13467 — open a recording where it lies

⭐ **For windebug: `POST /replay {"path": "<any checkout>/data/nodes/node-1/exercises/<id>", "waitForReady": true}`** — no copy. [Runbook](../../RUNBOOK_Replay_Analysis_Over_Http.md) ③.

📐 Live, on `lc-showcase-square`, two HROTs: one recording in another checkout, one reading.

| | while it was being recorded | after |
|---|---|---|
| open | 2.0 s, `finished: false`, up to its last complete frame (45.7 s) | 0.2 s, `finished: true` (76.8 s) |
| search · seek · entity · brain · journal · advance | all answer; 75 hits, each with its unit | 94 hits, each with its unit |
| the folder | no new file | byte-identical |
| the recording HROT | live, its recording closed normally | |

Breakpoints on a by-path recording were not tried. ⚠ Measured on Linux: that the recorder is never locked out on **Windows** rests on how the files are opened, not on a run there. ⚠ A node in another process does not know the path: it listens.

## 3 · Gates

| gate | result |
|---|---|
| `Hrot.Core.Tests` (all) | 568 / 568 |
| `EmbarkNodes`, `SquadEmbark`, `Crime`… | 101 / 101 |
| `ScenarioChecks` + `TheClusterControlRoutes` | 215 / 215 |
| `Hrot.Orchestrator.Tests` · `Hrot.ReplayBrowser.Tests` · `Fdp.Core.Tests` recording · live-from-replay | 508 · 96 (10 skipped) · 213 (4 skipped) · 7 (3 skipped), no failure |
| registry rails, wire ids, tracker counts | pass |
| stepped hash 1 / 4 / 8 threads, `s6-player-car-theft`, parallel + world guard + read check | state equal |
| **smoke** on `62cb3c1dc3` | **78 / 78**, 0 void, 68 min |

The new rails were not red-proved by putting the old code back.

## 4 · Reds that are not mine — to place

| what | measured |
|---|---|
| ⭐ **`s6-traffic-stop`**: the speeder does not pull over, and the 4 rows after it | red at `48d31241e0` (before my change) too |
| ⭐ **`cp-compliant-bomber`**: no searcher is beside the car when it bursts | the same. It passed on my branch earlier today (`2027-01-01`, before the later merges) |
| 12 editor tests: *Component ID collision: TestVector3 and BayRequest both declare 245* | CE-13445's new component took a number a test component in `EditorFileOpsIntegrationTests.cs:30` uses; `Fdp.Core.Tests` and `Fdp.Toolkits.Tests` have one each on 245 too |
| `ContentLayoutTests.CE4360_…` | two scenario names exist twice: `rifle-bursts`, `hill-attack` |

Ids allocated: none. **I am idle.**
