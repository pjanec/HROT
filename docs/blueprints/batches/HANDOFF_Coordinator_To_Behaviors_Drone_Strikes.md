<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14 coordinated drone strikes, the drone HQ, the control model (R-4423)
  - ../../designs/group-maneuvers/DESIGN_Squad_Tactics.md — OWNS SquadManeuverRunner / ISquadPlay, which DroneStrike runs on
-->
# HANDOFF coordinator → behaviors — the attack choice, the drone strike play, the control model (R-4423)

**Dispatched at** the commit that adds this file. ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item
and report. **Order:** after the queued drone items (STEER Drones_First, the indoor drone handoff); CE-13084 needs backend's CE-13082, CE-13085
the post (CE-13027) — build against rail doubles until they land, then go on (R-106).

🔒 **User, `2026-12-20`:** *"the drone group needs some kind of higher level command … similar technology also for individual drones to avoid
duplicating the decision-making code … something similar to Squad Commander virtual unit"* · *"I would like our solution architecturally support
both modes"*.

**Design:** [Drone_War §14](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — §14.3 decisions, §14.4 classes, §14.5 the sequence, §14.6 the phases.

| id | what | judged by |
|---|---|---|
| **CE-13084** | DW-19 pure `DroneAttackPlan.For(drone, target state, role)` ⇒ the part and the bearing; the lone FPV's dive asks it (with CE-13032 / CE-13034) | rails + `front-lone-fpv-stops-tank` |
| **CE-13085** | DW-20…22 `DroneStrikePlay : ISquadPlay` — Assemble · Stop/Converge · Assess · Finish · Retarget; roles stopper / finisher / watcher; the HQ's seats cap the drones in the air; `DroneTeam` / `DroneOperator` folded into the HQ running plays (⛔ no second coordinator) | rails + `front-drones-converge`, `front-drones-stop-and-finish`, `front-post-seats` |
| **CE-13086** | DW-23 / DW-25 the control model's reads — the play's Holding state (Supervised: the last play for N s, then home; Autonomous: never holds), onboard recognition for an autonomous drone | `front-swarm-autonomous`, `front-swarm-supervised-link-loss` |
| **CE-13087** | the six scenarios of §14.8 — realism rows, `description` + `checks.json` | `scripts/scenario-regression.sh <name>` |

⭐ Parallel rules: the HQ writes only its own state and orders its drones by command; the machine checks on every rail. Report each item's
scenario rows; I re-verify on merge.
