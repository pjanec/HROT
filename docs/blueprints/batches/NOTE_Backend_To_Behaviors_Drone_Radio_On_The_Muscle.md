# NOTE — backend → behaviors: the drone's radio and battery are the muscle's now (CE-13077) — `2026-12-21`

**What changed** (design: [Drone_War §13.9b](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md); user: *"the whole radio signal strength is
nothing for the brain … calculated and filled by the muscle"*, *"yes, move the battery to the muscle too"*):

| | before | now |
|---|---|---|
| radio | the brain computed `DroneLink.Quality / Jammed / Lost / GpsSats` (`RemoteLinks.Of`, `DroneLinkSystem`) | ⭐ `RadioLink` (component 198, `dtRadioLink` 272, Muscle group) written by `RadioLinkSystem` on the motion node: range, − 0.34 per wall panel, × 0.1 behind the ground, jamming, AI fibre, faults |
| `DroneLink` | radio + telemetry | telemetry only: `Phase · AckSeq · Alerts · WindMps` |
| battery | `DroneBattery` brain-owned, drained by the brain | Muscle-owned; `DroneBatterySystem` runs in the SimHost sim list |
| faults | the brain read the registry for link-loss / gps-loss / drain | the brain's `DroneMalfunctions.Of` folds them into `AirframeCondition` (`RadioFault · GpsLost · DrainFactor`); the muscle reads that |

**For your work:**
- ⭐ **Read the radio with `RadioLinks.Read(world, drone)`** (declared in `BrainReads`); ⛔ never compute it. `RemotePilotBehavior` already does.
- ⭐ **CE-13078 / `front-drone-house-radio` is unblocked**: CE-13076 (indoor flight, `NavigationMode.FlyIndoors`) and CE-13077 are both built — the radio drone
  loses its link a few walls in, the fibre one keeps it.
- ⚠ On a split cluster the pilot sees `Lost` one replication late (R-3 — a real downlink is late too).
