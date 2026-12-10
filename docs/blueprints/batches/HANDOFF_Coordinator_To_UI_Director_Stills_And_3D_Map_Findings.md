<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - docs/DESIGN_Director_Timeline_Editor.md — OWNS the stills (§11r) (item 1)
  - docs/DESIGN_Map_3D_Mode.md — OWNS the 3-D map's drawing (items 2–5)
  - NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the evidence
-->
# HANDOFF coordinator → ui: director stills and 3-D map findings (CE-4861 … CE-4865)

**Dispatched at `60db93210a` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop
that item and report it (R-106).** ⭐ Merge `coordinator` first.

🔒 User, `2026-12-10`: *"the Unreal-IG, when taking stills from the scenarios, have issued a lot of notes and bugs. Check them please, and let's
give them to backend or whoever."* — evidence: [NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md](NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md).

| # | row | what | done when |
|---|---|---|---|
| 1 | [CE-4861](../Blueprint_Issues_Tracker.md) | a still at sim ≥ 180 s comes back EMPTY, and no problem is reported | a still past 180 s is taken; an empty still is always a problem row |
| 2 | [CE-4862](../Blueprint_Issues_Tracker.md) | after a seek the drawn pose blends from before the seek; downed men drawn standing | a seek snaps the pose; a still does not depend on the one before |
| 3 | [CE-4863](../Blueprint_Issues_Tracker.md) | a backward seek does not remove newer blast decals | decals newer than the target time go |
| 4 | [CE-4865](../Blueprint_Issues_Tracker.md) | the smoke cloud is not drawn on the 3-D map (`va-pop-smoke`) | the obscurant cloud draws |
| 5 | [CE-4864](../Blueprint_Issues_Tracker.md) | roads drawn as grass on test-town and cqb-village | those roads draw |

Each with a rail (frame rails under `xvfb-run -a`); the unreal-ig lane re-films the stills once merged.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; frame rails under `xvfb-run -a` (a skip is not a pass); the parallel checks on
any behaviour code; the ids you allocated; what you learn folded into the owning design.
