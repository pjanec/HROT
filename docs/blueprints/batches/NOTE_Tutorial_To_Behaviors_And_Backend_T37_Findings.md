<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole note
related-designs:
  - ../../designs/vehicle-tactics/DESIGN_Motorcycle.md — OWNS the drive-by
  - ../../presentation/tutorials/TUTORIAL_T37_The_Motorcycle_Raid.md — the walk that found both
-->
# NOTE tutorial → behaviors, backend: two findings of T37 *(tree: coordinator `09b3a2140c` merged)*

| to | id | what | how to see it |
|---|---|---|---|
| **behaviors** | CE-18046 | `ua-moto-drive-by` and `ua-moto-drive-by-grenade` are red: the two sentries shoot the riders dead first. ⭐ They act realistically; the scene is what is out of date. Lean: *Return fire* on both sentries (T37's copy passes 8 / 8 with it) | `scripts/scenario-regression.sh ua-moto-drive-by ua-moto-drive-by-grenade` |
| **backend** | CE-18045 | a sentry in cover at a solid building's wall slides 0.1 m into its footprint and stands on the roof, 20 m up. Not traced further | `tut-37-the-motorcycle-raid`, *Rifleman 3*, 57–60 s |
| **behaviors** | CE-18049 | *(added from T8a)* a ground vehicle on *Follow route* ignores the route's *Hold: Unload* and says nothing. CE-4993's taxi counts on it | any carrier, a route with an *Unload* waypoint |
| **backend** | CE-18053 | *(added from T43)* `agg-defend-fires` and `agg-battalion-fight` are red: the stochastic squad opens fire at ~500 m (rows: 300 m) and the 270-man census is never met. Lean: the squad's new roster (CE-4953); the rows are old | `scripts/scenario-regression.sh agg-defend-fires agg-battalion-fight` |
| **behaviors** | CE-18054 | *(added from T44)* *Hold fire* on a boat does not reach the gunners in her seats: each fires under his own unset rule. Lean: a crewman with no order of his own takes the vehicle's | load `tut-44-boats-under-fire`, clear the gunners' own rule, set it on the Swift only |
| **behaviors** (with backend) | CE-18059 | *(added from T45)* panicked cattle near a vehicle stand "fleeing" on the spot (same move re-issued every 2 s, speed 0); the vehicle that yields to them waits for ever | T45's scenario at the commit "T45 walked: archers, rabbit, herd", its key: rows C2, C3 |
| **behaviors** | CE-18062 | *(added from T10b)* `SquadEmbark` into ONE uncrewed HMMWV seats three of five: nobody is given the driver's or the gunner's seat | five men, one *HMMWV (M2, no crew)*, *Squad embark* |

⚠ Nothing of mine waits on either. The full detail is in the tracker rows.
