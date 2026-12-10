<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - docs/designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — OWNS the city battle: §3 phases, §3a momentum, §12 the dynamism gate (CE-7017)
  - docs/designs/group-maneuvers/DESIGN_Open_Field_Suite.md — the stalemate probes at squad / platoon scale
  - NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the evidence for items 2–7
  - NOTE_Coordinator_To_Behaviors_Current_Queue.md — your queue
-->
# HANDOFF coordinator → behaviors: the city battle idles (CE-4866) — investigate; then the stills findings (CE-4867…CE-4872)

**Dispatched at `60db93210a` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop
that item and report it (R-106).** ⭐ Merge `coordinator` first.

🔒 User, `2026-12-10`: *"I tried running the city battle scenario and found that the soldiers, many of them, are just idling and overall nothing
interesting is happening. Can you please give the investigation to behavior lane?"* · *"the Unreal-IG, when taking stills from the scenarios,
have issued a lot of notes and bugs … let's give them to backend or whoever."*

⭐ **Order in your queue:** after the weapon stoppages you are finishing (CE-4644); **item 1 before** the Štěchovice phantom (CE-4854).

## 1. The investigation — CE-4866 ⭐ first

| | |
|---|---|
| **what the user saw** | `scenarios/showcases/city-battle/city-battle`: many soldiers idle; nothing interesting happens |
| **measure, don't guess** | run it live (`--mode editor`, and the cluster if it differs), sample every unit at intervals over HTTP (`/entities/{id}/brain`, its order, its slot, its target memory): **how many are idle, for how long, and WHY** — no order, an order that finished, a play that stalls, a target never seen, a hold that never releases. Group them by cause |
| **read first** | the design's §3 phases and §3a momentum (what SHOULD be happening when) and the open rows CE-7017 (the dynamism gate), CE-6018, CE-2434, CE-7004, CE-7006, CE-2493; `pc-defend-house`'s Red barely firing (CE-4868) is probably the same family |
| **deliver** | a findings section in the design (counts, causes, `file:line`); fix what is small and clearly a defect; file the rest as rows with a lean; ⭐ a **dynamism check** in the scenario's `checks.json` (e.g. no unit idle more than N s while its side is engaged) so the scenario catches it next time. A large change of the battle's plan ⇒ an architect question with a lean, for the user |

## 2. The stills findings — from [NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md](NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md)

⚠ Most were seen in a **live editor run with default SOPs, without the checks' injected steps.** First reproduce each with `scripts/scenario-regression.sh <name>`; a scenario that passes judged but misbehaves live is still a finding — say which.

| # | row | what |
|---|---|---|
| 2 | [CE-4868](../Blueprint_Issues_Tracker.md) | `pc-defend-house`: Red fires 2 rounds against Blue's ≈263 — with item 1 if it is the same cause |
| 3 | [CE-4867](../Blueprint_Issues_Tracker.md) | `ua-air-attack`: the Apache's 7 rockets land 240–390 m long |
| 4 | [CE-4870](../Blueprint_Issues_Tracker.md) | flamers re-target 'Aside' (`fl-flamethrower-cone`) and walk into their own fire (`fl-timber-house`) |
| 5 | [CE-4869](../Blueprint_Issues_Tracker.md) | a Stinger gunner rifles at a fast jet (`ac-sam-dodge`) |
| 6 | [CE-4871](../Blueprint_Issues_Tracker.md) | `farm-under-fire`: the M1 never drives in a live run |
| 7 | [CE-4872](../Blueprint_Issues_Tracker.md) | seven live-run observations against their judged runs (Waverer, flame helicopter, bd-destruction observer, roof man, pop-smoke race, minefield leader, shootdown racetrack) |
| – | [CE-2341](../Blueprint_Issues_Tracker.md) | `bc-room-clear`: the stack shot through the side door — appended to your existing row |

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; frame rails under `xvfb-run -a` (a skip is not a pass); the parallel checks on
any behaviour code; the ids you allocated; what you learn folded into the owning design.
