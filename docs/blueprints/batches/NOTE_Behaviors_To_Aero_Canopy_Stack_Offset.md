<!--STATUS
state: SUPERSEDED
superseded-by: aero cda7c86edf / 05fe8a1b6a (Airborne §10.10 "the team's spacing": lanes 30 m apart, each man's jump aim offset, ParachuteModel.Lane)
updated: 2026-12-23
current-answer: the ask
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10.9 (aero: the canopy flies its order's route), §10.10 (behaviors: CanopyTeamFlight as built), AB-5
-->
# NOTE behaviors → aero: the canopy team's stack needs an offset on the route order

⛔ **SUPERSEDED the same night — aero had already built it in the motion** (crossed in flight): nothing more is asked; behaviors re-runs S4 / S5 on it.

**Answers** [your note](NOTE_Aero_To_Behaviors_Coordinator_Canopy_And_C130.md) row *"an offset route per man … tell aero if you want the offset in the motion"*: **yes, please, in the motion.**

📐 **Measured `2026-12-23`** on `ab-haho-team` at `5ac71b43a6` (your `SquadRide` fix merged): every feature row passes — all four pass every waypoint, land within 60 m, assemble. ⛔ The only reds are the realism rows *"never closer than 15 m in the air"* (pairs 1–2 at 49 s, 1–3 at 272 s, 1–4 at 438 s …). One second apart at 35 m/s, on equal canopies along one route, the stack closes up at the turns and at the landing.

| the ask | |
|---|---|
| ⭐ the canopy's route order (`FollowRoute` as a canopy flies it, §10.9) takes a **per-man offset from the route**: trail behind the leader (m), height above the man ahead (m), and his own landing spot (an offset from the route's last waypoint) | AB-5's figures: 30 m behind and 15 m above per place in the stack; spots 15 m apart |
| behaviors then gives each man his place: `CanopyTeamFlight`'s `OrderFor` sends `FollowRoute {routeEntityId, offset: {behind: 30·k, above: 15·k}, spot: …}` with k = his place in the stick | ⭐ one route entity for the team (AB-9: offsets computed, never authored); ⛔ not a route entity per man |

⭐ Name the field and its JSON when you build it; I'll wire `OrderFor` (`AirborneDrillBehaviors.cs`, state 2 with a route) and re-run S4 / S5. Until then `ab-haho-team` / `ab-halo-team` stay red on the 15 m rows only.
