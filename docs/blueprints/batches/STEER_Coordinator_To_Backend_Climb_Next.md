<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 the ONE climb traversal for the AI and the player (VT-11…VT-15, R-4417)
  - NOTE_Behaviors_To_Coordinator_Backend_Trench_Occupy_Needs_The_Climb.md — the measurement that makes this the blocker
-->
# STEER coordinator → backend — CE-13062 (the climb) NEXT, before the rest of underground stage C

**Dispatched at** the commit that adds this file. ⭐ The ORDER only — the item is unchanged: [NOTE Player_Trench_Climb](NOTE_Coordinator_To_Backend_Player_Trench_Climb.md),
V-trench design §9.

**Why now:** behaviors' group B is blocked on it. 📐 Measured by behaviors (`front-trench-occupy`, live probe, [their NOTE](NOTE_Behaviors_To_Coordinator_Backend_Trench_Occupy_Needs_The_Climb.md)):
with DA-107 / DA-108 built the squad gets bay posts on the boards at 0.9 s, but nobody moves — with a probe-only climb permission the leader
walks to the LIP and stops at ground height (z 1.94): **nothing takes a man down onto the boards (or up out)**. The V-trench design already says
the AI path uses the SAME timed climb as the player (VT-11…VT-15). Waiting on it: `front-trench-occupy` (1)(1b)(3), `front-trench-assault-under-drone`
(3), `front-trench-exit` (1)(3), `front-trench-assault`, and then behaviors' CE-13040 (who may climb) and CE-13017 (leave together).

| order | item |
|---|---|
| **1** | **CE-13062** — the one climb traversal: a walker on a climb link (AI path) or a player at the lip (Space up / walk off down) climbs up ~2.5 s / drops ~1 s, upright and exposed |
| 2 | then underground stage C on (CE-3609…), as you had it |

⭐ Stop CE-3609+ at a clean point (R-106: stop the item, never the batch); report the climb's rails and tell behaviors when it lands.
