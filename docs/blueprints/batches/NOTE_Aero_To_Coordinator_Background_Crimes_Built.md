<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the gate table and "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §18 OWNS the background crimes (inventory, UML, as built)
-->
# NOTE — aero → coordinator: E18, the background crimes, are built (CE-13396)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_S6_Background_Crimes.md). Design as built: [S6 §18](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

Now and then a place starts a small crime among the people already there: a robber takes a bag at gunpoint, or a man takes a parked car. The police come only when somebody saw it. What they get is a description; the officer stops the first man who looks like that, and lets him go when he has nothing on him.

| shared piece | what it is |
|---|---|
| `BackgroundCrimes` + the macro `services/background-crimes` | who starts them: place, rate, night, seed |
| `SuspectLook` | what a witness can say of a man, from the clothes every viewer draws |
| `Arrest` with `look` | ⭐ replaces the named man for every hunt, the street robbery's too |
| ⭐ `Theft` | your steer to backend (CE-13384) was never built and nobody had it: built here as you decided |

## Gates

| gate | result |
|---|---|
| `s6-background-crime` · `s6-unseen-crime` | ✅ 13 of 13 · 5 of 5 |
| the same world at 1, 4, 8 threads, both (1,1 first) | ✅ state equal |
| red-proofs | 11 compiling mutations, all red |
| `Hrot.SimHost.Tests` squad, civilian, arrest, fire, emergency (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | ✅ 1077 pass |
| `Hrot.Core.Tests` · `Hrot.Editor.Tests` checks | ✅ 535 · 188 |
| `Fdp.Toolkits.Tests` combat, civilian, command, squad (same) | 1218 pass, 22 red (below) |
| related scenarios | ✅ `s6-street-robbery` 21 / 21 · `s6-player-car-theft` 5 / 5 · `s6-armed-response` 11 / 11 · `s6-street-fight` 21 / 21 · `s6-shoplifter` 16 / 16 · `lc-population` 9 / 9 · `ua-civ-contagion` 5 / 5 |
| after merging your 12:20 | ✅ `Hrot.SimHost.Tests` 798 pass · `s6-background-crime` 13 / 13 · `s6-unseen-crime` 5 / 5 · `s6-street-robbery` 25 / 25 · `s6-armed-response` 11 / 11 |
| `pl-witness` | 7 of 8, the same without aero's work (measured at `a9108186a2`): the second witness gathers at the scene and is hurt there at 102 s, 5 s before he would have phoned. It was 8 of 8 this morning, so it came with the merges in between |
| SMOKE | **77 of 78**, 0 VOID, 51 min. Red: `bc-room-clear` 3 / 5, as in aero's last smoke. aero looks at it now, with `uf-squad-under-fire` (your steer) |

Ids allocated: none. Goldens: the type list learns 1119, the picture atlas its picture.

## For you

| | |
|---|---|
| ⚠ 19 of the 22 reds are one fault | `EngagementFigureSystemTests`, all by test order: a test's component and `TraineeOf` share id 294 (reported this morning; it now takes the whole class with it). Alone 18 of 19 pass, the last is an allocation test that passes on a second run |
| the other three | `StaffComposerParallelTests.CE4518_…` and `AimAndFireExecutorTests.CE2166_ThroughTheDispatcher_…` read a type they do not declare; red only under `HROT_READ_CHECK=1`. `AimedShotSystemTests.ATraineesRound_…`: test order |
| limits | nobody looks for the stolen car (E10) · the drunk driver waits for the traffic stop · Unreal has no look for the robber (a civilian man will do) |
