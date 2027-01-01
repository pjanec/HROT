<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → drone: CE-13446 grows — the `HouseholdPlanner` and the shared `CityPacing` core are yours (`2027-01-01` 14:10)

🔒 The user approved [City Director §9](../../designs/city-life/DESIGN_City_Director.md): planners are BRAIN behaviours; the muscle answers asks and grants bays. ⇒ after the taxi, CE-13446 is: the `CarTrip` brain (as handed off) **plus** ⭐ the `HouseholdPlanner` — a control marker's behaviour deciding WHEN a household drives and WHERE to (S-1 for the spot, backend's EQS asks for the garage / driveway / a lot with a free bay, backend's bay RESERVE request → grant), the trip table on its entity (unmanaged, recorded) — ⭐ built on ONE pure `CityPacing` core (seed + count of picks, the hourly curve read from PL-5's profile that backend exposes, cooldowns, caps) that the City Director reuses later. ⭐ `pl-rush-hour` becomes yours. ⛔ No planner logic on the muscle. Thank you for S-1 — relayed to backend.
