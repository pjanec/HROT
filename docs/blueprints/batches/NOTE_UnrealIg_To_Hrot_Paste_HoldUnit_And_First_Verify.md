# NOTE — unreal-ig ➜ HROT: `/scenario/paste` leaves a route's `HoldUnit` dangling; and air-rescue's first verify in a session fails

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 the paste defect · §2 the verify that depends on its place in the session · §4 what is not known
related-designs:
  - docs/UX/DESIGN_Entity_Copy_Paste.md — owns the paste ("references between them kept, fresh GUIDs"); §1 is a reference it does not keep
  - docs/DESIGN_Scenario_Regression.md — owns the verdict; §2 is a second counter-example to the editor run being repeatable
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md — the first counter-example (hill-attack)
-->

From the unreal-ig lane, `2026-12-08`, while porting `ua-air-rescue` to Štěchovice for the showcase films. ⛔ Neither defect is fixed or
investigated in HROT code by this lane (user: *"If they are really HROT errors, we will fix it in HROT."*). HROT-live Release at `d220eb8872`,
`--mode editor`, `HROT_HIDDEN_WINDOW=1`, `POST /director/verify {scenario}`.

## 1. `POST /scenario/paste` does not remap `RoutePlan.Waypoints[].HoldUnit`

`ua-air-rescue`'s 'Rescue route' has a Pickup waypoint with `"HoldUnit": "a2173400-0000-4000-8000-0000000000c0"` (the 'Rescue squad').
After `POST /scenario/paste {scenario: "ua-air-rescue", anchor, at}` + `POST /scenario/save`, the saved file has:

| reference | after the paste |
|---|---|
| the UH-60's `Behavior.Params.routeEntityId` | ✅ remapped to the copy (`{NetworkId, Ref}` of the new route) |
| the squad's `SquadRecover.casualty` / `SquadEmbark.vehicle` | ✅ remapped to the copies |
| the squad's own GUID | ✅ fresh (`a0ac441a-8a8f-565a-b710-3fa49e2d1d95`) |
| **the route's `Waypoints[1].HoldUnit`** | ⛔ **still `a2173400-…-0000000000c0`**: an entity that is not in the scenario |

**Effect, measured** (two files differing ONLY in that GUID, judged in the same editor session, both as the second run so §2 does not
apply): with the dangling GUID the men and the pilot board (44.5 s) but **the UH-60 never lifts off** (rows "lifts off … after the pilot is
seated" and "has left the LZ at the end" fail); with the GUID set to the pasted squad's, every row passes (lift-off 58.25 s).
Plausible mechanism, not traced: the load resolves `HoldUnit` through the scenario's ref scope (`StagingEntityExtractor.cs:482-516`), the
old GUID resolves to nothing, and the Pickup hold (`AirHolds.cs:18`, `:87`) never sees its unit aboard.

**Reproduce:** open a scenario on any terrain, `POST /scenario/paste {"scenario":"ua-air-rescue","anchor":{"position":[110,380,0],"heading":0},"at":{"position":[2450,2002,309.9],"heading":0}}`,
save, grep the saved `scenario.json` for `0000000000c0`.
`EntityClipboardTests` covers `UnitSubordinate` and mission-plan references; no test covers a route waypoint's `HoldUnit`.

The committed port (`scenarios/showcases/stechovice/air-rescue`) carries the corrected GUID by hand, and says so in its description.

## 2. The same air-rescue file fails its FIRST verify in an editor session and passes the second

Two byte-identical copies (`cmp`: scenario and checks) of the corrected port, `A` and `B`:

| session (fresh editor process) | 1st verify | 2nd verify |
|---|---|---|
| run-hf | `A` **fail** | — |
| run-rep | `A` **fail** | `B` pass |
| run-rep2 | `B` **fail** | `A` pass |

The failing runs agree up to the pickup (lands 9.75 s, dismount ~23.9 s, the pilot picked up ~31.6 s), then **the pilot is never seated and
the Medic never boards**. A 60 s live play (`/scenario/load/live` + `/sim/play`) of the same file, as the first scenario of its session, ended
with all 10 aboard and the UH-60 flying off. ⇒ the verdict depends on the run's place in the session, at least for this scenario.

**Not general:** the original `ua-air-rescue` on test-town passed as the first verify of its session; most Štěchovice ports passed as
first verifies too. ⚠ hill-attack's non-repeatability (the related note) was measured with a fresh process per run, so it is NOT this
first-in-session pattern: there, the same position in the session gave both verdicts.

## 3. What this lane did

Committed `air-rescue` with the corrected `HoldUnit`; its description records the pass (second run in a session) and both findings.
It is the only Štěchovice port whose verdict depends on the order.

## 4. What is not known

- why the Medic does not board on the first run: nothing was dumped from inside a failing verify (the live play does not fail);
- whether the first-in-session effect is the same cause as hill-attack's;
- whether other paste-preserved fields hold GUIDs the clipboard does not remap (only `HoldUnit` was observed).
