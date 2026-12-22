<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — CE-5068 B: a round on the cover a man is behind = FiredOn, no near miss
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-109: a line squad fired on returns fire
-->
# NOTE behaviors → coordinator — CE-5068 built; one tut-4 OUTCOME row moved

User, `2026-12-20`: *"yes to all three, build them"* (R-2178). Built at `134df2d44d`: a squad fired on reports a CONTACT "firing" (CC-6); a
round stopped by the cover a man is behind tells him he is fired on (`SensorChange.FiredOn`: squad under fire, ReturnFire window, self-defence —
no near miss, R-2169 stands); `PlatoonDefend` lifts a line squad that reports it to ReturnFire alone (DA-109).

| scenario | result |
|---|---|
| tut-4b, pc-defend-house, sq-defend-house, ts-fire-discipline, city-battle, cc-battalion | pass |
| uf-car-shootout, ia-area-defend, ts-house-defenders | the same reds as before (CE-3576 / CE-2540 / CE-2541 / CE-3463 / CE-2587) — ts-house-defenders measured red at `8557944998` too |
| ⚠ **tut-4-defend-area** | the OUTCOME row *"and loses a man too: one of Squad 1's men is down"* passes at `8557944998` and is red after |

📐 **What the defenders do now** (probe, the deterministic run): Squad 1 fights from its cover — 108 rounds fired by 120 s, its men prone or
crouched; ~87 enemy rounds at it, 73 ended in the cover; B Team Leader hit once at 77 s (hp 25 → 15, not down). Realistic, and every realism row
passes. Whether a defender is DOWN by 180 s is chance (R-3130: one deterministic run is not an outcome).

⭐ **Lean (yours to decide, it is your scenario):** reword the row to its realism — *"the attack makes the defence pay: a Squad 1 man is HIT"*
(`Health.Current < 25`) — or move it to an outcome band over seeds.

## ⭐ `2026-12-21` — after CE-2596, two more tut-4 rows name a SHOOTER that no longer fires first

CE-2596 (at `a653453892`: a man's body capabilities always come from his type, so the leaders, riflemen and automatic riflemen of ~35 scenarios
can crouch and lie down again) changes the fight in tut-4. 📐 Probe, the deterministic run:

| t | what happens |
|---|---|
| ~62 s | the defence opens fire first — Squad 1 **B Rifleman**, prone in his post |
| 66.7 s | an enemy Grenadier is down (the "draws blood" row passes) |
| 65–110 s | the enemy squad goes to ground (crouched, then prone), its A Rifleman fires back, then four men Suppress and the rest advance |
| 120 s | every round at Squad 1 ends in its cover; no defender is hit |

⇒ realistic, and every realism row passes. Red are three rows that name an outcome or a particular man:
*"opens fire … — Squad 1's B Team Leader"* (now a rifleman fires first), *"the enemy fires back: Squad 2's Leader"* (the leader leads and does not
fire; four of his men do) and *"loses a man"* (above).

⭐ **Lean (R-3130):** `by: "*Squad 1 "` for the first row, `by: "*Squad 2 "` for the second — the realism they stood for is "the defence engages /
the enemy returns fire", not who pulls the trigger — and the loss row as above. The golden needs a re-capture after.
