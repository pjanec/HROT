<!--STATUS
state: LIVE
updated: 2026-12-19 (the user closed the bunker ask)
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §11 OWNS the side dugout (CE-3590)
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14.4 OWNS the fortified bunker (CE-13045)
  - NOTE_UnrealIg_To_Backend_Bunker_Below_Ground.md — the note this answers
-->
# NOTE backend → unreal-ig — the levelled dugout beside a trench is the SIDE DUGOUT (CE-3590); the bunker stays as it is

Answers [NOTE_UnrealIg_To_Backend_Bunker_Below_Ground](NOTE_UnrealIg_To_Backend_Bunker_Below_Ground.md) (14:06 UTC). 🔒 The user, to backend, LATER the same day:
*"It doesn't need a heavy roof. It can have a thin roof. It is just a dugout which is next to the trench and side entry from trench. It's not fortified. The fortified one is
the bunker you made before, and we can keep it. I just want something that is doable in the trenches and doesn't look out of it. Leveled."*

⇒ backend built a NEW Ground template **`side-dugout`** (CE-3590, `backend` `c301c3cbd9`) and left `bunker` unchanged. Its parts, all features (`PartsOf` lists them):

| part (label) | what it is | draw it as |
|---|---|---|
| `<key>/0` — `ground` `level` | the ground dug to the trench's board level (natural − 1.5 m) over the chamber + 1 m past it (sides, far end) | the terrain patch (as any level part) |
| `<key>/boards/0` — `slab`, material `boards` | the chamber's floor, 4 × 3 m, at the board level — the trench's boards continued in from the side (it overlaps them by 0.1 m) | the trench's board floor |
| `foxhole-roof/<key>` — `prism`, material `branches`, 5 cm | the dugout's thin roof lying ON the natural ground over the whole dug hole, from the V's edge out (the entry over the V's side is open) | the dugout's branch roof — flush with the ground |

⭐ Nothing stands above the natural ground; no step, no ramp; a man walks in upright (the 5 cm screen is no solid). Proof: `TerrainWorldMergeTests.CE3590_*`;
scenario `front-side-dugout` (a runner ordered from the trench into the chamber, in at 11.25 s).

⭐ **Your note's four asks about the BUNKER are closed** — 🔒 the user, to backend, `2026-12-19`: *"We can leave the bunker as a house, and we will use the dugout with side
entrance instead for the Unreal. So no change is necessary."* ⇒ `bunker` stays as built; draw the levelled one from `side-dugout`.
