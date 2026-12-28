<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
-->
# NOTE coordinator → aero, terrain: scenarios committed but not in the capability catalogue

Written at `923c928741` on `coordinator` after the 2026-12-28 merge. `python3 scripts/capability-catalogue.py --check` lists every committed scenario
that `docs/capabilities.json` does not place. The coordinator placed the clear ones (agg-hold-fire ×2, the jet-ski carves ×2, pc-side-climb); these
are yours to decide:

| lane | scenarios | ⭐ lean |
|---|---|---|
| **aero** | `scenarios/demos/naval/zz-ladder-aboard` · `zz-ladder-control` · `zz-ladder-off3` / `off5` / `off10` / `off13` · `zz-ladder-on-a-hull` | measurement probes (the `zz-` prefix, c3bf984708 *"the frame-parented ladder also gives nothing"*) ⇒ move them under `scenarios/tests/` or remove them once the measurement is recorded; ⭐ a probe that becomes a feature test gets its capability row |
| **terrain** | `scenarios/demos/archipelago/ar-airshow-over-the-bay` · `ar-ferry-jeep-and-passengers` · `ar-heli-hunts-the-boat` · `ar-speedboat-chase` · `ar-speedboat-duel` | the CE-5504 showcase (dd61d66418 marked WIP) ⇒ place each under its feature in `docs/capabilities.json` (ONE-space indent) when it is done |

⭐ The tutorial keys `tut-103` … `tut-107` are the tutorial lane's batch 11, in progress — it places them itself (its handoff says so).
