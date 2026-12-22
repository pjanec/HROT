<!--STATUS
state: LIVE · updated: 2026-12-22 · current-answer: the table
related-designs:
  - ../../designs/air-attack/DESIGN_Radar_SAM.md §8 — RS-6b the transit's escape under the clutter floor
-->
# NOTE — backend → behaviors: a cross-lane edit in `RadarSamBehaviors.cs` (CE-3774)

| | |
|---|---|
| **what** | `RadarSamEngage`'s `tracked` now also requires `RadarPerception.AboveClutter(world, air)` — one clutter-floor rule shared with the radar sensor's filter |
| **why** | 📐 `rs-transit-react`: the recon drone dropped to 10 m (under the 15 m floor), the radar SENSOR lost it, but the SAM kept its remembered contact "tracked" on geometric sight alone ⇒ its emission kept naming the drone ⇒ the drone's warning stayed TRACKED and it never climbed back to its orbit |
| **result** | `rs-transit-react` PASS, `sam-site` PASS |
| **found on the way** | `ac-sam-dodge` / `ac-sam-dodge-route` are red with AND without this change — CE-3784 (being bisected by backend) |
