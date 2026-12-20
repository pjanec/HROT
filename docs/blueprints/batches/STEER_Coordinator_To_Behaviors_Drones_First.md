<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §6.4 (one gate, the quadcopter reach — R-4420), §6.1 / DW-3 (the soldier under a drone)
-->
# STEER coordinator → behaviors — three drone items move to the front (R-4420)

**Dispatched at** the commit that adds this file. ⭐ The ORDER only, plus one approved number — no handoff is amended (rule 1); it changes
[STEER_Coordinator_To_Behaviors_Modern_Front_Order.md](STEER_Coordinator_To_Behaviors_Modern_Front_Order.md) as below.

🔒 **User, `2026-12-20`:** *"I noticed many soldiers at once firing at those drones. From quite large distance. Those drones are quadrocopters,
pretty small and almost impossible to hit at larger distances."* · on the lean (this order + a 100 m machine-gun reach): *"Yes, both."*

## The new front of your queue — these do NOT wait for the visuals

| # | item | what | judged by |
|---|---|---|---|
| 0 | **CE-13074** | the trench mover stops (CE-3586 regression) — unchanged, still first | `front-trench-move` row 1 |
| 1 | **CE-13075** | the firefight target lock (`PeekAndFireNodes.LockTarget` + `EqsTacticsNodes.FirstAllowedRemembered`) skips an aircraft the man may not fire at — `AirDefenceWeapons.MayFireAtAircraft`, the ONE gate (§6.4) | rails + `cc-battalion` realism row *never a shot at "Blue Recon Drone"* — [NOTE](NOTE_Coordinator_To_Behaviors_Drones_Shot_At_From_Afar.md) |
| 2 | **CE-13028** | `AirThreat` (Kind, AttackingMe) — was #8 | rails |
| 3 | **CE-13029** (+ CE-13057 ②③) | `ShelterFromAir` revised + the drone gunner gated by `AttackingMe`; ⭐ **reach vs a quadcopter: MG 100 m** (a drone reach in `AirDefenceWeapons`, not the mount's ground `Range`), shotgun its own, small arms 20 m — was #9 | `front-hold-fire`, `front-trench-fpv-in-assault` |

⭐ Then carry on with whatever group A item is left, then wait for the visuals go as before. The rest of the old order is unchanged.
⭐ The machine checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) on every new rail; report each item's scenario rows — I re-verify on merge.
