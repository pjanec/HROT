<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS engagement: §9 (T-96…T-100), §11 mockups T11 / T12, §13 a course run is an episode; your §14–§21 as built (the shot record, the measures, courses)
  - docs/DESIGN_Body_Parts_And_Hit_Location.md — HL-3 (the part boxes per stance), HL-8 (`HitMarks`: part + point in the part's unit box)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — ui's half (the debrief cards, the seek into DAR); your H-E1 starts it
-->
# HANDOFF coordinator → backend: MARKSMANSHIP ENGAGEMENT — shooting at live figures, the simulation side (CE-4809)

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-03`:** *"i wish you keep working on the determinism while ui and backend can together work on marksmanship engagement"*. The original ask (`2026-11-29`, §9): *"in the scenarios where the trainee is shooting at enemy soldiers … this is likely different type of scenario which requires different type of debriefing"*.

⭐ Why you: you built the shot record (`AimedShot`), the measures and courses-as-episodes (CE-4799…CE-4804); engagement extends exactly those. ui builds the debrief.

## The design — read first

[`DESIGN_Marksmanship_Training.md`](../../designs/training/DESIGN_Marksmanship_Training.md) §9 (T-96…T-100 — the INVENTORY there: `HitMarks` already records a hit per body part as a point in the part's unit box, pose-free), §13, and your own §14–§21. ⭐ Step 0 of each item: its design detail in the marksmanship doc (the UML where systems are added, an INVENTORY), then build.

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277)

| # | build | ⭐ done when |
|---|---|---|
| **E-1** | **the `AimedShot` for a FIGURE** (T-99): a shot at or near a man records him as its target (struck, or the one the bore line passed closest to); its trace projected onto the plane through his torso centre facing the shooter; hit x / y empty, the hit is his `HitMarks` entry (part + point); zone points from a per-part table in the scenario (head, torso, limb) | `mk-engage-record` (a scripted trainee fires at a standing enemy: a head hit, a torso hit, a miss ⇒ three records naming him, the two hits' parts as authored, the miss's closest man him) |
| **E-2** | **the ENGAGEMENT INDICATORS** (T-100): hits per enemy, first-round hit ratio, time to the first hit (from his first exposure), rounds per enemy down, the share of torso / head hits, no-shoot hits (required 0), exposure time — measures the evaluation macro can use, as your CH-1 measures | `mk-engage-patrol` (three enemies advancing and one civilian; scripted shots ⇒ each indicator as authored; civilian hits 0 ⇒ GO) · `mk-engage-civilian-hit` (one civilian hit ⇒ NO-GO naming him) |
| **E-3** | **the ENGAGEMENT scenario family** (T-96): the scenario header's `debrief: engagement` (the training block), an engagement course macro (figures that appear, advance, take cover — existing behaviours, ⛔ no new AI), run as an episode on a lane; added to the marksmanship plan as a level-3 step | the two scenarios above run through the station flow; `tr-mk-plan-unlock` and your `mk-*` scenarios unchanged |

**Order:** E-1 → E-2 → E-3. ⭐ After E-1 + `mk-engage-record` pass ⇒ **H-E1 to ui**: a NOTE naming the commit (ui's debrief cards read the records and `HitMarks`).

## Decided — do not reopen

| | |
|---|---|
| ⭐ WHERE he was hit is pose-free | `HitMarks` part + point — the debrief draws it on a standard standing figure without the replay (T-97, ui's) |
| ⭐ the trace on a figure is an APPROXIMATION (T-99) | the plane through his torso centre facing the shooter — say so in the design and the HUD / debrief labels |
| ⭐ the 3-D truth is the review (T-98) | ui seeks into DAR; you only make sure every record names its shot time and man |
| ⛔ not yours | the debrief cards and the seek (ui) · the determinism defects CE-4794 / CE-4792 (coordinator) |

## Rules that bind it

The parallel rule (every rail with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; R-4309: parallel safety is a run setting) · hot path 0 B · recorded components unmanaged · invariant output under cs-CZ · ids from your block · ⚠ CE-4797: copy changed `training/` files into `data/shared/training` by hand · fold the AS BUILT into the marksmanship doc · [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md).

## Gates (rule 8)

One row per gate, `--no-build` column, reds proven pre-existing at a named base sha (known: `tr-episode-seek`, `tr-cabin-replay` — CE-4792; `tr-mk-debrief` — CE-3517 / CE-3518), golden movement as a diff shape, every scenario above with its expect rows, every `mk-*` and `tr-mk-*` scenario still passing, `tracker-counts.py --check`.
