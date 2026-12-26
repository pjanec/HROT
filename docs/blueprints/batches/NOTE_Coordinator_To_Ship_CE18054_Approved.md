<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Platoon_Attack_Defend_Clear.md — §10 PC-6 the ROE chain (RoeOf.Decide) this extends
  - HANDOFF_Coordinator_To_Ship_Reds_And_Group_Run.md — S-2
-->
# NOTE coordinator → ship: S-2 / CE-18054 APPROVED (R-4447) — a seated crewman takes the vehicle's SET rule, every crewed vehicle

🔒 User, `2026-12-26`: *"The hold rule apllies only if someone set the hold on a vehicle so no current scenarios break, is tjat right, if so, then approved,
not just for boats"*. ⇒ build S-2 (no longer measure-only).

| the rule, in `RoeOf.Decide` (`FDP/Toolkits/Fdp.Toolkits/Behavior/Components/Roe.cs:136`) | |
|---|---|
| ① the man's OWN order wins (unchanged) | a crew set per man keeps its rules |
| ② ⭐ NEW: a man in a CREW SEAT of a vehicle reads that vehicle's rule — **only when it was SET** (`SetBy != BehaviorOrigin.Unmarked`, exactly as a commander's is read) — ⛔ never a vehicle type's TKB default | every crewed vehicle (boats, tanks, IFVs, technicals), not only boats |
| ③ then his commanders (unchanged), then his own TKB default | |

📐 **Measured by the coordinator, so no current scenario changes:** of every `Roe` a scenario file sets, none is on a vehicle (the nearest, `ua-armed-celebration`'s
"Police patrol", is TKB 1201 `Security_Shield` — a man); both do-rows that set a `Roe` (`nv-lcm-he-hole`, `audio-flamethrower`) set it on men. ⚠ What a file
scan cannot see: an ORDER that writes a `Roe` onto a vehicle at run time (a `SetRoeEvent` fanned out to a unit that holds vehicles) — your measure step checks
that first; if one does, say which scenarios it moves before building.

Gates as in S-2: `tut-44-boats-under-fire` + the crewed-weapon scenarios green; a rail: *Hold fire* set on a vehicle stops its seated gunner, a gunner with his
own *Fire at will* still fires, a vehicle's TKB default is never read; the parallel checks (a cross-entity read of the vehicle's `Roe` — declare it or read it
from the phase's snapshot); `--smoke` once.
