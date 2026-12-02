<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS the design: §2.1 the scoring face, §3 the AimedShot record, §7 the review (T-74…T-85, WINS over §2–§3 where they differ), §13 episodes
  - docs/designs/training/PLAN_Training_Build.md — stage 10: every item's success conditions (the scenarios)
  - docs/designs/devices/DESIGN_Simulated_Devices.md — the rifle device you built (§3.13g); §3v D-66 / D-68 / D-69 / D-70 for SD-S8 (B-5)
  - docs/DESIGN_Scenario_Regression.md — §3, the grammar B-3 extends
  - HANDOFF_Coordinator_To_UI_Marksmanship_Views.md — ui's half (the debrief, the 3-D targets, the gizmo, watch replay); it consumes B-2
-->
# HANDOFF coordinator → backend: MARKSMANSHIP, the simulation core — the scoring face, the shot record, the test aim, pop-ups, and the sight as a view source

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-02`:** *"i am lifting the block, we can implement it now"* · *"please turn these into tracked items"* · *"don't forget to specify scenarios that are proving that the stuff in the tracked items is working. It needs to be the success condition"* · *"now please write handoffs to different lanes"*.

⭐ Why you: you built the rifle device and its fire path (CE-4783…CE-4785) and the replica weapon (§22); every item here sits on that path.

## The design — read it first, end to end

[`DESIGN_Marksmanship_Training.md`](../../designs/training/DESIGN_Marksmanship_Training.md): §2.1 (the scoring face, its classDiagram), §3 (the `AimedShot` record: classDiagram + sequenceDiagram), §4 (the gizmo — ui's), **§7 the review (T-74…T-85 WIN over §2–§3)**, §8 / §13 (lanes, courses, episodes — coordinator's, for context). Then the plan's stage 10: [`PLAN_Training_Build.md`](../../designs/training/PLAN_Training_Build.md).

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277)

| # | id | build | ⭐ done when (scenarios first; rails support them) |
|---|---|---|---|
| **B-1** | [CE-4801](../Blueprint_Issues_Tracker.md) | the TEST AIM grammar: `control: {aim: {at, offsetMm: [x, y]}, sway: {amplitudeMil, hz}}` in `ScriptedStation` (T-82); Scenario Regression §3 updated | `mk-sway`: the same 5-round string with sway 0 (group < 5 mm, every round within 2 mm of its offset) and with sway A (group within the band the sway predicts) |
| **B-2** | [CE-4798](../Blueprint_Issues_Tracker.md) | the SCORING FACE — `ScoringFaceDto` (zones, rings, the face's depth behind the prop, T-76); `ArcheryTargetDto` routed onto it; the five first target types (T-18, T-19) | `mk-face-zones` (one round at the centre, inside / outside a ring line, the rim and off the face of each type ⇒ the authored zone / ring each time; the off-face round scores none) · `bw-archery-contest` passes UNCHANGED (golden unmoved) |
| **B-3** | [CE-4799](../Blueprint_Issues_Tracker.md) | the per-shot record `AimedShot` (T-31…T-34, T-74, T-77…T-79): the device's `AimHistory` ring, `AimedShotSystem` (one serial system), `DetonationNotification.Round` APPENDED, the miss's closest face; the shot cue's `where` reads the record (zone, face x / y) | `mk-shot-record` (5 hits + 1 miss on a 25 m face ⇒ 6 records; hits within 5 mm of the predicted impact; the miss names the closest face; 15-point traces ending at the shot; a `review` run re-reads the same 6; also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) · a 0 B steady-frame rail |
| **B-4** | [CE-4802](../Blueprint_Issues_Tracker.md) | POP-UP TARGETS — `TargetMechanism` (recorded, unmanaged: Static · PopUp) driven by ONE system (T-20, T-80); the rise time recorded for `ReactionTime` | `mk-popup` (never up before its rise; hit 1.2 s after the rise ⇒ down within 0.2 s, reaction 1.2 ± 0.05 s; not shot ⇒ down at 5 s; a `review` run restores the pose) · `mk-field-fire` (M-4) — ⚠ M-4 also needs the coordinator's course (H-2); author it, and it passes once H-2 lands |
| **B-5** | [CE-4786](../Blueprint_Issues_Tracker.md) | SD-S8 — the weapon SIGHT and the COCKPIT as VIEW SOURCES (devices §3v D-66 / D-68 / D-69 / D-70). ⭐ **Step 0 is yours: design the slice in devices §3v** (classDiagram, sequenceDiagram, the module diagram — who draws each source where) and **the mockup of the sight view** (R-4143), then build. ⭐ It unblocks your own CE-4751 (the cabin's shared view) | `dv-rifle-sight-view` (aimed with the camera at its front-most position ⇒ the view's source is the rifle's sight: FOV the type's, the sight HUD's reticle element drawn; releasing aim ⇒ the previous source) · `dv-sight-device-view` (a weapon carrying a sight DEVICE shows that device) · `dv-cockpit-view` (a possessed aircraft's view uses its cockpit HUD; `FighterHud`'s rail kept) |

**Order:** B-1 → B-2 → B-3 → B-4; B-5 any time after B-3 (or first, if B-1…B-4 stall). B-1 first because B-2 / B-3 prove themselves with offset aiming.

## Hand-over points

| | from → to | what | how |
|---|---|---|---|
| **H-1** | you → coordinator **and** ui | B-2 + B-3 merged: the face and the `AimedShot` record exist | a NOTE naming the commit — the coordinator's measures (CE-4800) and ui's debrief, holes and gizmo (CE-4805…CE-4807) start from it |
| **H-2** | coordinator → you | the course as an episode (CE-4803) | a NOTE naming the commit — `mk-field-fire` can then pass (B-4's second scenario) |

⛔ Do not build H-2's side yourself; if a wait stalls you, take the next item and say so in your status.

## Decided — do not reopen

| | |
|---|---|
| ⭐ ONE fire path, unchanged | the shot record READS what the fire path already produced (the recorded fire, the strike); ⛔ no second fire event, ⛔ the device never writes the target |
| ⭐ the archery target is ROUTED, not kept beside | one face model (ruling 9); `bw-archery-contest`'s golden must not move |
| ⭐ hits in FACE coordinates | the holes ui draws come from `AimedShot` x / y (T-75), never from a prop's hit marks (there are none) |
| ⛔ not yours | the measures (CE-4800), courses and episodes (CE-4803), the `mk-*` scenarios M-1…M-6 and the plan (CE-4804) — coordinator · the debrief, the 3-D looks, the gizmo, watch replay (CE-4805…CE-4808) — ui · engagement and the later courses (CE-4809, CE-4810) — not dispatched |

## Rules that bind it

- **The parallel rule**: `AimedShotSystem` is serial; the device's `AimHistory` write is the device's own — every rail with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; `stepped-hash.py --threads 1,4,8` on `mk-shot-record`.
- **Hot path**: the history ring and the per-shot work — no LINQ, no steady-state allocation; a `GC.GetAllocatedBytesForCurrentThread()` rail.
- **New components** that are recorded (`AimedShot`, `TargetMechanism`) ⇒ unmanaged structs; `ScoringFaceDto` is TKB data.
- **Invariant output**: any number a cue or log prints — a rail under `cs-CZ`.
- **Ids**: component / TKB ids from your block; new findings from your block. The tracker rows above are yours for the batch (rule 6).
- **Fold the AS BUILT** into the marksmanship design (§2.1, §3) and devices §3v before you report; the diagrams stay in the design.
- **Autonomous running**: [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md) — your status file first, the self-wake-up (§1a).

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven pre-existing at a named base sha. Golden movement as a diff SHAPE. The working tree clean after each suite. ⭐ **Every scenario named above, with its expect rows listed.** ⭐ The integration row: the weapon / fire / ballistics suites and a JOBS=3 sweep of the scenarios that fire small arms, compared to the base (AI rounds must not move). `tracker-counts.py --check`.
