# ui to coordinator: CE-13405 done — people talk and argue (2026-12-31)

## What works now
- A civilian with `talkShare` > 0 (default 0, so nothing existing changes) stops, pairs with another, or joins a pair; they face each other, take turns one at a time, say goodbye. New `Talk` state of `CivilianHsm`.
- `inject/street-fight` takes `quarrel` (seconds, 0) and `blows` (true): talk, then yelling and pointing with insults and rising anger, then fists, or they part.
- On the wire: gestures `Talking` 15, `Pointing` 16, `Yelling` 17; `dtPartner` 286 (`EntityPartner {EntityId, PartnerId}`) from the brain owner; component `Partner` 161. The gateway and unreal-ig asks are unchanged from `NOTE_Ui_To_Coordinator_CE13405_Asks_To_Relay.md`.
- Scenarios `lc-street-talk`, `lc-street-argument`. Design: City Pattern Of Life §10, as built §10.12.

## Please relay
- **drone (cross-lane edit):** ui edited `StreetFightBehavior` and `StreetFightParamsJsonDto` (CE-13378): a `Quarrel` phase appended ahead of `Argue`, `quarrel` / `blows` params, and a man talking / yelling / pointing counts as still in the fight. The macro `inject/street-fight` has the two new params with defaults.
- **drone / whoever owns civilians:** in `lc-street-argument` one fighter, after walking off, runs indoors (mode Shelter) and is gone. That is today's behaviour after a fight, not changed here; I did not investigate it.

## Design deviations (all in §10.12)
- A standing person CAN turn to someone (`LookRequest`); the planned turn-step was dropped — a move under 1.5 m never turns the body (CE-2528). Step 0 had measured only the arrival heading of a long walk.
- Listeners are held still by `RestlessHolds` through `Partner`.

## Gates
Base for "older": ui `4fb3fe4afb` (before step 1). Runs after `3f755aeb47`; `--no-build` after a build of each test project. Behaviour rails with `HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`, `HROT_WORLD_GUARD=1`.

| gate | result |
|---|---|
| `Hrot.SimHost.Tests`, filter `CivilianHsm\|StreetFight\|BreakUp\|CE13405\|CE18132\|CE2368\|PeopleDisplayWire\|TheDescriptorMapIsWired\|Restless\|ArrestBehavior\|Incident` | 154 / 155; red `EveryComponentTheVocabularyWritesIsCoveredByATranslator` (VehicleLights, DroneBattery, CargoRig, TrafficDemand) — same list at `d2c47a7ae9` |
| the FULL `Hrot.SimHost.Tests` | NOT run: it is known not to finish (a run here was cut at 40 min with no result) |
| `Hrot.Network.NED.Tests` (full) | 218 / 218 (after adding `EntityPartner` to `docs/reference/NED_DDS_Protocol.md`, which one rail found missing) |
| `Hrot.Presentation.Tests` (full) | 2671 pass / 12 fail / 424 skip. 9 fail the same at the base; 3 allocation rails (`B5_*` x2, `CE11031_*`) fail only in the full run and pass alone |
| `ComponentIdCatalogueTests`, `wire-id-check.py`, `tracker-counts.py --check` | pass; ids: component 161, descriptor 286; no new tracker id |
| scenarios | `lc-street-talk`, `lc-street-argument` pass with goldens; `stepped-hash.py --threads 1,4,8` on `lc-street-talk`: STATE EQUAL |
| goldens | two new; `s6-street-fight` re-captured before step 1 (ui's escort fix and tutorial CE-18132); later merges move it and `s6-street-fight-patrol`, identically with and without step 5 |
| SMOKE (on `3f755aeb47`) | **75 / 76 + 2 / 2**, no VOID; red `bc-room-clear`, older (red since CE-13375's base) |
| integration suite | none gates cross-node replication of `dtPartner`; proved by the wire round trip and the descriptor-map rails only — ⚠ not run on a multi-process cluster |
| quarantine | no test skipped or marked flaky |
