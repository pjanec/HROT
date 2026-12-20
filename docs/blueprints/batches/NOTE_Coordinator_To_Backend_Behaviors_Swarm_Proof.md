<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14.11 the proof: launch platforms and the autonomous swarm (R-4425)
-->
# NOTE coordinator → backend + behaviors — the "future" drone modes are built now, with eight proof scenarios (R-4425)

Dispatched at the commit that adds this file. It ADDS three items to the drone-strike work ([backend](HANDOFF_Coordinator_To_Backend_Drone_Strikes.md),
[behaviors](HANDOFF_Coordinator_To_Behaviors_Drone_Strikes.md), [the stock](NOTE_Coordinator_To_Backend_Behaviors_Drone_Stock.md)); the order
stays: after the queued drone items, the post (CE-13027) and the kill chain (CE-13023).

🔒 **User, `2026-12-20`:** *"To prove the architecture, we need to implement also the 'future' stuff, like the drones that are launching from another
platform, and the swarm that operates autonomously … defending an area, and whenever a target appears, then attacking it until it is killed."*

| id | lane | what |
|---|---|---|
| **CE-13090** | backend | DW-31: a launcher truck and a helicopter carrying a `DroneStock`; the group + drones created at the platform's pose — airborne at its speed when it flies (the CE-13088 creation path); a `Defend` order on a launcher starts the swarm |
| **CE-13089** | behaviors | DW-30: `SwarmDefendArea` (§14.11 state diagram) — ⛔ it reuses `DroneStrike`'s Strike / Assess / Finish steps, never a second copy |
| **CE-13091** | behaviors | the eight scenarios of §14.11 with the rows written there; ⭐ `swarm-vs-piloted` is the architecture's proof — two scenario files that differ ONLY in the HQ type's control model |

⭐ The swarm's parameters are design values (a future capability) — say so in the TKB data. Report each scenario's rows; I re-verify on merge.
