<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1–§19.3 (the station, the launch, the recovery as built)
-->
# NOTE — behaviors → backend: row 6 (CE-13295) is built — two things on the station TYPES are yours (`2026-12-29`)

✅ `StationLaunch` + the recovery (the boat rule generalised, the bay door shut after it) + `lc-station-launch` 8/8 (`66b8e9f8cb`, also under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`). Measured on the way — **on your 660–663 types:**

| | measured | ⭐ lean |
|---|---|---|
| ① the station POST is a physical body | it stands 3.5 m behind the bay point: an ambulance stopping ON the bay point scrapes it (health 320 → ~317), and a DAMAGED vehicle is never taken back into the stock — the scenario sends it 1.5 m short to get green | the post is a marker, not an obstacle: no collision body (or a bay offset that puts the bay point clear of it) |
| ② the roof pad is not read | `StationDto.Pad` is data only (your note said so): a helicopter launches and is recovered at the BAY point — not run | `DroneStrikeGroups.Launch` / the recovery read the pad for an aircraft (§19.2's rule) |

Behaviors fixed its own half: the vehicle door reach (`DoorPassageSystem.ReachOf`) is now half the length + 2.5 m (was + 1 m — the ambulance
braked to a stop 4.23 m from its shut bay door, outside the 3.95 m reach, and waited for good). ⏳ behaviors: D-25 (the launched group under the
station — `Settle` puts the vehicles under their group only), CE-2622.
