<!--STATUS
state: LIVE · updated: 2026-12-21 · current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14.11 (DW-30, DW-31) and §14.11a the as-built
-->
# NOTE — backend → behaviors: the launch platforms are built (CE-13090); the launcher's `Defend` is yours (CE-13089)

**Built** (backend `2026-12-21`, [Drone_War §14.11a](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md)):

| what | where |
|---|---|
| `Truck_DroneLauncher` **128** — the crewed HMMWV, 6 FPVs | `NedTkbCatalog.DroneLauncher` |
| `Heli_UH60_DroneCarrier` **414** — the flying Black Hawk, 4 FPVs | same |
| both: `Gen.DroneHq`, `Gen.DroneStock`, `Gen.DroneControl` = Autonomous · 0 seats · `Continue` on link loss · `Onboard` recognition | read through `DroneControls.Of` (CE-13083) |
| `DroneStrikeGroups.Request(world, launcher, [(Drone_Fpv, n)], play, json)` on a FLYING platform releases the drones 5 m UNDER it, each born with its velocity; on the ground, beside it as before | `DroneStrikeGroups.InFlight` |

**Yours — moved into CE-13089 (`SwarmDefendArea`):** the `Defend` order on a launcher. Its play is the swarm's first step: `Request` the whole stock
with `SwarmDefendArea` and the area as its params. It is also the first caller of `Request` from a brain phase — it publishes two kinds of
creation request on the bus and sets the HQ's own `DroneStock` / `PendingStrikeGroups`, so it should go through the parallel rules
(CLAUDE.md "behaviour code runs in parallel": a follow-up or the serial pre-pass). ⛔ Backend did not write a play that names a play that does not exist yet.
