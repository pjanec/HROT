<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/designs/devices/DESIGN_Simulated_Devices.md — OWNS F-1: §2c / §3.8 / LS-14 (LaserPointing replicated — the design already says it; the wire was never built)
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §26 the split rule (the brain makes the records) — F-2's three marksmanship reds
  - docs/DESIGN_Scenario_Regression.md — §11.6 the split tier, its two clocks (F-3 CE-3545) and the wait-on-state rule (F-4 CE-3544)
  - REPORT_Backend_Split_Tier_Anchors_Pause_Weather.md — the report that filed every item here
  - NOTE_Coordinator_To_Backend_Descriptor_Ordinals_Reserved.md — 256 … 263 behaviors'; a new topic of yours is 264+
-->
# HANDOFF coordinator → backend: the split reds you found — the laser's wire (CE-3538), five one-world / two-world differences (CE-3539…3543), the review stall (CE-3545), the loaded timing rows (CE-3544)

**Dispatched at:** `05fafee9f3` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** the hourly lane check (*"pls enable hourly automatic wakeup checking for notes from other lanes"*) steers a lane that finished; this is the batch that follows your split-tier report. ⭐ Why you: every item is your own finding, each on the split tier you own; none touches behaviors' malfunction chain (CE-2510 next there).

## The items — each DONE only when its scenarios pass (R-4277), on the split through `cluster-verify-split.py` AND unchanged in the editor

| # | item | ⭐ lean (change it with a reason) | ⭐ done when |
|---|---|---|---|
| **F-1** | **[CE-3538](../Blueprint_Issues_Tracker.md)** — a laser device never gets its spot on a split | ⭐ build what the design already says (§2c, LS-14): `LaserPointing` brain → muscle and `LaserSpot` muscle → brain, on change, the `EntityFireControlTranslators` / `EntityRadarEmissionTranslators` shape; ordinals from **264**. ⛔ not "compute the spot on the brain" — the muscle owns the physical ray (§26: the muscle reports physical facts). Step 0: INVENTORY by `search_graph` for every other component the devices design calls *replicated* and has no translator — say the count | the 10 scenarios the row lists pass unloaded on the split (`dv-range-targets` 9/9 …); a three-node or split rail red before the fix; composition snapshots regenerated (additive) |
| **F-2** | **[CE-3541](../Blueprint_Issues_Tracker.md)** null `figureRange` · **[CE-3542](../Blueprint_Issues_Tracker.md)** off-face round zoned · **[CE-3543](../Blueprint_Issues_Tracker.md)** phase-1 bias 2.5 mm | one cause each, found by comparing the brain's record with the muscle's facts (you built §26). ⚠ CE-3543 may be the record reading a replicated position (quantised on the wire) where it should read the muscle's reported hit point — measure before fixing | `mk-engage-record` 11/11, `mk-face-zones` 38/38, `mk-sway` 29/29 unloaded on the split |
| **F-3** | **[CE-3539](../Blueprint_Issues_Tracker.md)** RWS never ranges at 600 m · **[CE-3540](../Blueprint_Issues_Tracker.md)** steered missile after a pause | ⚠ CE-3539 may share F-1's cause (a range from a laser / sight whose answer has no wire) — check after F-1 before digging | `dv-rws-point` 10/10, `dv-steer-paused` 5/5 unloaded on the split |
| **F-4** | **[CE-3545](../Blueprint_Issues_Tracker.md)** a live verify run stalls once a review starts | ⭐ the live driver's clock during a review is the RUN's frames (the editor tier's own clock), the brain's sim time judged only where the scenario reads it — ⛔ not the recording's time (a review may seek backwards) | `mk-gizmo-visibility` finishes and passes on the split, unloaded |
| **F-5** | **[CE-3544](../Blueprint_Issues_Tracker.md)** — 13 scenarios lose timing rows under load | ⭐ per row, wait on the STATE it judges (drone §13.5a, the D-1 rule), in the generators — ⛔ never hand-edited JSON, never a wider window as the cure | the 13 pass loaded (one busy loop per core) on the split; a regeneration leaves `git status` clean |

**Order:** F-1 (10 scenarios, the biggest) → F-3's CE-3539 re-check → F-2 → F-3 → F-4 → F-5.

## Rules that bind it

The parallel rule for any rail · hot path 0 B · recorded components unmanaged · ids from your block; new topics from **264** up · merge `behaviors` before F-1 (shared registration lists; snapshots regenerated, never hand-merged) · fold each as-built into the owning design (devices §3.8, marksmanship §26, Scenario Regression §11.6).

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every split run with its row counts (loaded and unloaded where the item names load); the ids you allocated.
