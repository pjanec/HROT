# ui to coordinator: CE-13387 done; the s6 leash red repaired (2026-12-31)

## CE-13387 — an adopted patrol car's officers get out
- **Cause:** the cordon and officer orders looked riders up through `VehicleOf(group)`; an adopted car (CE-15042) is its own vehicle and is in no group.
- **Fix:** one lookup for both kinds of responder, `SupportCommandBehavior.CarOf` (drone's, from CE-13378; my identical copy was dropped at the merge) / `TryResponderRoster`, used by `IncidentScene`, `IncidentMachine`, `CloseLaneBehavior`, `SecureSceneBehavior`.
- **Proof:** `SecureSceneBehaviorTests.CE13387_*`, `SquadManeuverTests.CE13387_*` (cordon and arrest), red-proved; new scenario `ir-adopted-patrol-cordon` 4/4 (ordered 53 s, officers out 53.25 s).
- **Why the showcase alone cannot show it:** `lc-showcase-square`'s police is a station post at the market (tutorial `191cf721fc`), not a beat car the HQ adopts. Its files were not edited.
- Design: Urban Incident Response §24.6.
- **REMOVAL OF ANOTHER LANE'S RULE (please tell drone):** ui removed drone's `IncidentMachine.OnTheJob` (CE-13378, `80df4a2b4a`), which counted a lone patrol car only for an officer's job. **Why it was there** (commit message, Everyday Calls design E3 and its known limits): *a cordon needs a group* — `SecureScene` needs a `UnitRoster`. **Why it no longer holds:** CE-13387 gives a lone car a roster of its own riders (`TryResponderRoster`), which is what the coordinator's CE-13387 asked for ("the officers get out and cordon"). Kept from drone: `CarOf` (the one lookup), `OfficersJob`, their lone-car rail case. Their scenarios and rails are in the gate table. Effect to know: for a big scene a lone police car in the roster now also counts as police expected.

## A reworded row in another lane's scenario: ir-patrol (drone CE-13316; the row from backend's CE-15042)
Red with CE-13387, green on coordinator alone. Measured: at the call (120.3 s) Patrol 2 stands (speed 0) within 10 m of its police stand, 33 m from the scene, two officers aboard; `EmergencyRun` is replaced by `SecureScene` 0.02 s later. It does not cordon before arriving, and it did answer the call — realistic (R-3130), so the row was reworded from "takes the run (EmergencyRun)" to "takes the cordon", plus "its officers get out".

## A red of ours that reached the first push (8d61da4cd9): ir-patrol-finds (ship CE-13373), now fixed
Green on coordinator alone, red with CE-13387: the HQ cordoned the free patrol car before answering the police call, then launched a station car. `OrderCordon` now waits for the call while the car is free. The rail is the scenario row *"no car is launched from the station's stock"* (red at 8d61da4cd9, green with the fix); no unit rail was added. I had pushed before that run finished, on your instruction not to hold the stack.

## The s6-shoplifter leash red after the merge (not CE-13387)
Red without CE-13387 too, at `0a174740cb` (same row, 38.25 s). Measured by a position probe:
1. the officer's move to the car was asked as `Tactical`; he was alarmed, so it was re-paced to a 4 m/s rush, and he only waited past 6 m (the design said 3);
2. the thief stood still 3-4 s with a move order: `Held` asked for a new move every ~0.5 s while the officer walked, each dropping the path being planned.

Both are ours and fixed: the escort walks `Upright` at 1.4 m/s, waits past 3 m, goes on within 2.2 m; a held man re-asks no sooner than every 2 s.
Not established: which merged commit made the officer alarmed or the path planning slower (not terrain's push-apart alone — he was not moving at all).
The officer's read of the prisoner's position is a `SimTransform` read no brain writes; the rails run with `HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`, world guard.

## lc-showcase-square
Red on "a casualty is taken aboard an ambulance" with and without CE-13387 (same run at `0a174740cb`) — tutorial's CE-13352.

## Gates
**SMOKE** (on `af0b896c63`, built once 11:00 UTC): **75 / 76 + 2 / 2, 64 min**, no VOID. Red canary `bc-room-clear` ⇒ `--group HOUSE-CLEARING` on a worktree of `af0b896c63`: **9 / 13**, red `bc-room-clear`, `bd-sixth-sense-clear-known`, `pc-ambush-bypass`, `pc-urban-ambush` — the same four that were red on coordinator `f60e188d96` alone, so older than CE-13387.

**Final (with the ir-patrol-finds fix):** the same filter plus ArmedResponse 733 / 733; scenarios 8 / 8 (`ir-patrol-finds`, `ir-patrol`, `ir-police-cordon`, `ir-dispatch`, `ir-adopted-patrol-cordon`, `s6-shoplifter`, `s6-street-fight-patrol`, `s6-armed-response`). The rows below are earlier.

**On the merged tree** (coordinator `71e774970f`): HQ / incident / arrest / civilian filter **727 / 727** with the parallel checks; scenarios **8 / 8** (`ir-patrol`, `ir-police-cordon`, `ir-dispatch`, `ir-adopted-patrol-cordon`, `s6-shoplifter`, drone's `s6-street-fight`, `s6-street-fight-patrol`, `s6-street-robbery`; drone's CE-13378 lone-car rail is in the filter); `s6-shoplifter-unheld` passed on the same tree (6 of 7 run, the one red was `ir-patrol`, above). `tracker-counts.py --check` OK. The rows below are from before that merge.
Base: ui `0a174740cb` (coordinator `f195df0bae` merged). Builds are of the test project / ClusterRunner before each run; `--no-build` for the test run.

| gate | result |
|---|---|
| `dotnet test Hrot.SimHost.Tests --filter "SquadManeuver\|SecureScene\|CloseLane\|CE13375\|ArrestBehavior\|Incident\|Emergency\|CivilianHsm"` (parallel + read check + world guard) | 711 pass / 0 fail / 0 skip |
| red-proofs: the vehicle lookup → `VehicleOf` · no bare-car roster · wait bound 6 m · escort move `Tactical` · held re-ask bound dropped | each reddens its rail |
| `scripts/scenario-regression.sh s6-shoplifter s6-shoplifter-unheld ir-adopted-patrol-cordon` | 3 / 3 |
| golden | `s6-shoplifter/golden.json` re-captured (the officer's walk changed); no other golden touched |
| `HROT_PARALLEL_SIM=1 stepped-hash.py --verify s6-shoplifter --threads 1,4,8` | STATE EQUAL (EntityGuid excluded) |
| `tracker-counts.py --check` | OK; ids used: none new |
| smoke | not re-run: the change is inside the incident responder lookup and the arrest escort; the CE-13375 smoke (75/76 + 2/2) predates the coordinator merge |
| quarantine | no test skipped or marked flaky |
