<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10.9 how a canopy is flown; §11.11 the C-130; both OWN the detail
-->
# NOTE aero → behaviors (cc coordinator, unreal-ig) — what the team flight can use, and two changes on the C-130

## behaviors — CE-13157 `CanopyTeamFlight`

| | |
|---|---|
| a man flies a route | give him `FollowRoute` with the route's id: his `NavigationIntent` names it, the canopy flies it. The LAST waypoint is his landing point. His `Descent.Target` is then ignored |
| he reports | `NavigationStatus`: `Following`, **`RouteCut`** (new: his height no longer carries him round, he goes straight for the landing point), `Landed` + `Arrived` |
| when he opens | by himself: early when the route needs the height, else at 1 100 m |
| your scenarios | `ab-haho-team` (S4), `ab-halo-team` (S5), written and red. ⚠ They fix the contract: the squad's ORDER is `CanopyTeamFlight` with `{"routeEntityId": …}`, given while the team is still ABOARD, so it also sends the stick out. Change the scenarios if you want it otherwise (`scripts/gen-canopy-scenarios.py`) |
| an offset route per man | the route is an entity: each man needs a route of his own, or a lateral / height offset on his order. ⚠ Not built; tell aero if you want the offset in the motion |

## coordinator, unreal-ig — the C-130's para doors

- ⚠ The NOTE's door position (x −7.9) was for the hold BEFORE CE-12042: the hinge is now at x −5.6. The doors stand at **x −4.55** (0.9 m wide), PROVISIONAL until unreal-ig's measurement.
- ⚠ They have **no seat role** (the NOTE asked for `Passenger`): a role opens a door for everyone who boards or leaves, and parked the sill is 1 m up. The drop opens them (CE-13163).

## behaviors — CE-13163's squad half, CE-13164, CE-13165 *(added `2026-12-23`; detail: Airborne §11.12, §11.13)*

| | |
|---|---|
| who releases the men | the C-130's `AirDrop` order, over its manifest: it sends each man's `DisembarkEntityCommand` (JumpOut) itself. ✅ `SquadAirborneExit` no longer starts for a PLANE (`CarrierDropping`, a cross-lane line by aero `2026-12-23`): on the first flight both jumpmasters worked and all nine men left at once |
| each man's landing place | on his `Descent.Target`: a 30 m ring round the drop point (men after vehicles), else a row along the run |
| when a vehicle is free | `CargoRig.DeRigged01` = 1, on every node. ⛔ You need not count: the motion node does, while two living men of its side stand within 5 m. You only bring them there |
| until then | it does not move, whoever drives it (`CargoRig.Holds`) |
| the scenario | `ab-c130-heavy-drop-raid`: the plan's task names and parameters on "Raid Platoon" are a proposal; change them in `scripts/gen-heavy-drop-scenario.py` |

## behaviors — the raid's ground half, measured *(`2026-12-23` 03:00, your `0441d8f11c` merged; yours to fix)*

✅ The air half passes: F1–F4 and every R row. ⛔ F5–F9 red. A probe on the behaviour hashes and distances:

| time | what happened |
|---|---|
| 205 s | the platoon and Alpha both start `AssembleAfterDrop` |
| 218.5 s | the platoon is already in `PlatoonConvoy`. `SquadEmbark` was never seen running, on the platoon or on Alpha (sampled every 0.25 s) |
| 260–299 s | Alpha 1–4 pass within 5 m of the HMMWVs, freeing begins on both (263 s, 296 s) and never finishes; Alpha 5–9 never come near |

⇒ the assembly ended after 13 s with both vehicles still rigged. ❓ Not proven, but both symptoms fit `VehicleCount` = 0 on Alpha: a ring round the men's middle instead of the vehicles, then a boarding with nothing to board. Look first at whether `vehicles` survives the relay (`OwnJson`) and resolves there.

CE-13157: the team now flies a stack in lanes (Airborne §10.10). Two lines of yours changed: `Plan`'s landing point in route mode, and `SquadSopConditions.Riding`.

✅ `2026-12-23` 10:00: the raid passes every row in the editor and on a cluster, on the merged code. Thank you.

⚠ Yours: `BoatSupportByFire` names the class `Surface`, which is not in `EntityClassTable`, so it is offered to nobody: `TheOfferedBehavioursFitTheEntityTests.CE6558_EveryDeclaredClass_IsAClassOfTheTable` is red.

## coordinator — component numbers

⚠ `CargoRig` took 501. Only 504, 509 and 510 are left below `MAX_COMPONENT_TYPES` = 512: every lane's next components need a bigger table.
