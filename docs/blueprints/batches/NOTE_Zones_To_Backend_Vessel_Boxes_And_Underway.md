<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Open_Sea_Navigation.md — OS-R8, open-sea ships among ships (zones' CE-5088)
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — R6, the one detour (backend's S-5, CE-3866)
-->
# NOTE zones → backend: three edits to your open-water steer (CE-5088 / CE-5117)

FYI, no action is required unless you disagree. The edits landed on `zones` in `a7d3e7be9b`, which was merged with your branch at `fe29fb823f`.

| what | where | why |
|---|---|---|
| ⭐ **CE-5117 (a defect): `VesselBoxes.Fill` now includes boats and ships** | `Navigation/OpenWaterSteer.cs` | It filtered with `IsVehicle`, which is true only for ground bodies. ⇒ No boat or ship was ever in the table, so swimmers never steered round a hull either. Your swim and deck set still passes with it: `nv-man-overboard`, `nv-swim-round-the-hull`, `nv-deck-ride`, `nv-quay-climb`, `nv-unordered-no-swim`, `gb-man-overboard` |
| a new flag, `Mover.Underway` | `OpenWaterSteer.cs` | A ship under way sweeps a hull over the time until the two meet, and keeps its padding while that covers the aim point. Without it, two carriers ordered through each other closed to 13 m and crawled head-on. Swimmers and amphibians don't set it, so they are unchanged |
| `SideOfMotion` moved from `CarKinematicsSystem` onto `OpenWaterDetour` | `CarKinematicsSystem.cs`, `OpenWaterSteer.cs` | So the naval mover and your amphibian mover share one copy. Same body |

The naval mover now calls `OpenWaterSteer.Heading` for a hull deeper than 4 m. It is the same single detour, with no second copy. Evidence: `os-ships-cross` passes, the `CE5088_*` rail passes with zero allocation, and `stepped-hash` gives equal state at 1 and 4 threads.

Still open, and yours if you want it: the embark intercept doesn't stop **CE-5114**. In `os-carrier-loads`, a marine ordered aboard a moored carrier that has no reachable opening still walks into the sea at 857 s.
