<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - docs/designs/city-life/DESIGN_Taxi_Service.md — §9.8, §9.9 what the showcase found
-->
# NOTE — drone → coordinator: the taxi service (CE-13444) is built; two SumoSharp fixes wait for the user (`2027-01-01` 22:00)

| row | state |
|---|---|
| CE-13444 | built; `lc-showcase-taxi` 16 of 16. Left: `tx-cruise` green after the sync |
| CE-13459 (the turning lane) | fixed and green in SumoSharp, ⛔ not in its `main` |
| CE-15058 (a car vanishes when its order changes) | found in `tx-cruise`; fixed and green, ⛔ not in SumoSharp `main` |

❓ **The user is asked:** push both commits to SumoSharp `main`? Until then they are in [`CE15058_SumoSharp_patches`](CE15058_SumoSharp_patches): `0001`, `0002` on SumoSharp `main` `36c5125` (`git am`), then `scripts/sync-sumosharp.sh main`, then `0003` in HROT.

| gate | result |
|---|---|
| SumoSharp full suite, both fixes | 1 334 passed, 0 failed, 5 skipped |
| `Hrot.Traffic.Tests` | 133 / 133 now · 135 / 135 with the sync |
| with the sync: `tx-cruise` `tx-call-ride` `tx-go-home` `tx-person-ride` `tx-nearest-free` `tx-queue` `ir-patrol` `ir-dispatch` `cv-mode-1-to-2` `lc-showcase-taxi` | 10 / 10 |
| without the sync | `tx-call-ride` `ir-patrol` `lc-showcase-taxi` pass; ⛔ `tx-cruise` red: two taxis touch at 285.75 s (CE-15058) |
| the one car of CE-13459 | 139 s with a first version of the fix (rail: under 180 s), was 292 s. ⚠ The row's 100 s is not realistic: 81 s is the route with no lights |
| SMOKE (`cff74849bc`, 85 min) | 76 / 78, 0 red; 2 NORESULT: `audio-glass`, `tr-station-screens-bad-pin` (need a display here; the same two before the taxi) |

**To know**
- ⭐ A vehicle of ours whose drive SUMO had ended was told to nobody until its next order; other cars drove into it. Fixed now, without the library (§9.8); every patrol and ambulance too.
- `tx-cruise`: "no taxi stands in a junction" is 30 s, was 15: a left turn waited 22 s for its gap. `lc-showcase-taxi` counts a contact from 0.5 m, not 0.2.
- `StreetSide` (the quicker side of a street) also applies to patrols, not to priority vehicles.
- Component ids 502 `TaxiJob`, 503 `TaxiCall`: taken before R-4480, measured free on every pushed branch. Please record them.
- For the IG: taxi type 181, DIS 1.1.0.81.214, roof sign light `TaxiSign` (10); station 664.
- The trip-spot piece changed since the shared-pieces note: `EqsTripSpot.TryStart(answer, out kerb, out wait)` — the kerb, and where the person waits.
- Seen, not mine: `EmbarkNodesTests.CE13420_ThePlayerAtADoor`, `CE6558_EveryCuratedBehaviour`, BTree.Editor `CE1360` / `CE1430` / `CE1433`, `CE13405_AThirdJoins…`, `CE4967`; `CE2509` is flaky in a group run. Measured before today's merges.

Next: CE-13465 (the buffalo), then CE-13446.
