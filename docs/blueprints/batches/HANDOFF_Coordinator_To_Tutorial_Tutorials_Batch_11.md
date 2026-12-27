<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R93–R97 (batch 11)
  - docs/CAPABILITY_CATALOGUE.md — the capabilities these tutorials cover (148 had no tutorial on coordinator / ui / tutorial / drone)
-->
# HANDOFF coordinator → tutorial: tutorial batch 11 — take these IN ORDER

Dispatched at `c3f1a9ee94` on `coordinator`. Your batch 10 is closed (smoke 75/75). 🔒 User, `2026-12-27`: *"Has tutor finished?"* — and the standing
`2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick it using their hourly wakeups"*. ⭐ Merge `coordinator` first; start each row
yourself, setting its PLAN §2e cell to 🔨 / ✅. Scope frozen at the dispatch sha. ⛔ R-4445: no FPV / bomber / swarm content.
⭐ Finish recording CE-18102 / CE-18031 / CE-18103 (your open gaps) first if they are yours to build (R-18000); the T96 re-walk waits on CE-18102.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R93 **T103 Slopes and steep ground** (CE-13279) | a vehicle drives only the slopes its type allows and slows on steep ones, its hull pitching with the ground; one sent where it cannot go stops at the nearest point it can reach; a man slowed by banks; a destroyed ladder ends a climb | `front-slope-vehicles · front-vehicle-unreachable · front-slope-walk · lt-ladder-removed` | `tut-103-slopes-and-steep-ground` |
| 2 | R94 **T104 Mines that tell man from vehicle** (CE-13280) | an anti-tank mine ignores a man and fires under a vehicle; a squad halts short of a known field; a route skirts it; the side's mine knowledge survives save and replay | `mf-at-vs-vehicle · mf-no-way-round · mf-way-round · mf-knowledge-survives` | `tut-104-mines-that-tell-man-from-vehicle` |
| 3 | R95 **T105 Armour against armour** (CE-13281) | a tank picks kinetic rounds for armour and HE for soft targets; an IFV fights from stand-off beyond RPG reach; a tank platoon attacks a hill from hull-down in alternating pairs | `ua-tank-ammo · ua-ifv-standoff · hill-attack` | `tut-105-armour-against-armour` |
| 4 | R96 **T106 Calling for help** (CE-13282) | a platoon relays a spot and asks for fire support and the HQ sends an aircraft (air defence first); a platoon in crisis gets the free reserve squad; a squad's call brings a gunboat on station | `uc-request-chain · uc-a10-zu23-dry · uc-reinforce-dry · sr-call-for-fire` | `tut-106-calling-for-help` |
| 5 | R97 **T107 Rescue and the air threat** (CE-13283) | a helicopter brings a squad to a downed pilot, seats the wounded and lifts off with everyone; a cued radar SAM searches, warns and fires; two fighters merge and fight to a kill inside the arena | `ua-air-rescue · sam-site · ac-dogfight-1v1` | `tut-107-rescue-and-the-air-threat` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in `docs/capabilities.json` (ONE-space indent).
A red MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130). Smoke once at the end (R-4443).
