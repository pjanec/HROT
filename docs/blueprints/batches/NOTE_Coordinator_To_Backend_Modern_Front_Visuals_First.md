<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14 OWNS this: the visuals, VS-1…VS-5, and what reaches Unreal / the 3-D map
  - HANDOFF_Coordinator_To_Backend_Trench_Fighting.md — the handoff whose ORDER this changes (not amended — rule 1)
-->
# NOTE coordinator → backend — the visuals FIRST: CE-13046, CE-13045, CE-13048 ahead of trench stage 1

**Dispatched at** `105691c657` (+ this commit).

🔒 **User, `2026-12-18`:** *"I would like to have the visuals right. That means the trenches with the board floor and the bunkers and foxholes with the
roof and fallen trees that are creating an obstacle, and the burnt trees. … Let's do that first, please, before we start fixing the behaviors."* ·
*"By visuals, I meant also the data that the gateway can send to the Unreal, which is the main target. The 3D map, of course, as well, for debugging."*

⭐ **New order of your trench-fighting queue:** **CE-13046** (felled trunk → stump + log; the `log` feature) → **CE-13045** (the bunker as a
feature) → **CE-13048** (foliage: summer / bare / burnt, drawn and exported) → then stage 1 (CE-13042, CE-13043) and the rest as before. The
boards / roofs / nets are DONE on your side (they reach Unreal as parts; only the map's colours are missing — that is ui's CE-13060).

| row | scope added (design §14.1) |
|---|---|
| CE-13046 | VS-2: ONE placement rule (stump at the trunk's key; the log along `FallYaw`, the tree's length); cover for a prone / crouched man, a small obstacle; ⛔ the live log is NOT a part (Unreal draws it from `FelledTrees`, U-27 — same key and yaw); VS-3: an authored `log` feature IS a part |
| CE-13045 | VS-1: a FEATURE whose expansion is prisms + one room (sunk walls, `log-earth` roof, a door on the trench) ⇒ parts reach the gateway; the room survey reads the same expansion |
| CE-13048 | VS-4: the state is drawn (map: bare = no crown, burnt = `-scorched` trunk, no crown) and exported for unreal-ig's gateway field (CE-13061) |

Also yours, separate: CE-13059 (a first-use import's silent corridor stage ejects the editor node).
