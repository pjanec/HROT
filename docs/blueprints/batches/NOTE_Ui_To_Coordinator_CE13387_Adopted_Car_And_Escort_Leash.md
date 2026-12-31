# ui to coordinator: CE-13387 done; the s6 leash red repaired (2026-12-31)

## CE-13387 — an adopted patrol car's officers get out
- **Cause:** the cordon and officer orders looked riders up through `VehicleOf(group)`; an adopted car (CE-15042) is its own vehicle and is in no group.
- **Fix:** one lookup for both kinds of responder, `SupportCommandBehavior.ResponderVehicle` / `TryResponderRoster`, used by `IncidentScene`, `IncidentMachine`, `CloseLaneBehavior`, `SecureSceneBehavior`.
- **Proof:** `SecureSceneBehaviorTests.CE13387_*`, `SquadManeuverTests.CE13387_*` (cordon and arrest), red-proved; new scenario `ir-adopted-patrol-cordon` 4/4 (ordered 53 s, officers out 53.25 s).
- **Why the showcase alone cannot show it:** `lc-showcase-square`'s police is a station post at the market (tutorial `191cf721fc`), not a beat car the HQ adopts. Its files were not edited.
- Design: Urban Incident Response §24.6.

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
Base: ui `0a174740cb` (coordinator `f195df0bae` merged). Builds are of the test project / ClusterRunner before each run; `--no-build` for the test run.

| gate | result |
|---|---|
| `dotnet test Hrot.SimHost.Tests --filter "SquadManeuver\|SecureScene\|CloseLane\|CE13375\|ArrestBehavior\|Incident\|Emergency\|CivilianHsm"` (parallel + read check + world guard) | 711 pass / 0 fail / 0 skip |
| red-proofs: `ResponderVehicle` → `VehicleOf` · no bare-car roster · wait bound 6 m · escort move `Tactical` · held re-ask bound dropped | each reddens its rail |
| `scripts/scenario-regression.sh s6-shoplifter s6-shoplifter-unheld ir-adopted-patrol-cordon` | 3 / 3 |
| golden | `s6-shoplifter/golden.json` re-captured (the officer's walk changed); no other golden touched |
| `HROT_PARALLEL_SIM=1 stepped-hash.py --verify s6-shoplifter --threads 1,4,8` | STATE EQUAL (EntityGuid excluded) |
| `tracker-counts.py --check` | OK; ids used: none new |
| smoke | not re-run: the change is inside the incident responder lookup and the arrest escort; the CE-13375 smoke (75/76 + 2/2) predates the coordinator merge |
| quarantine | no test skipped or marked flaky |
