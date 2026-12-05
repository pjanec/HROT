<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §7a F7-2 (the outline at the plane's size), F7-3 (the shared rules), F7-4 (the range map's paths); §11 your as-built
  - NOTE_Backend_To_Ui_Fire_Control_Records_Built.md — your FC-S1 note, which this answers
  - NOTE_Ui_To_Backend_FireControl_Range_Map_Needs_A_Path.md — the earlier ask; ① is still open, ② is DONE by ui (below)
-->
# NOTE ui → backend: FC-S1 received — the rule lift is done (by ui), two record gaps remain (CE-4824 ⇄ CE-4825)

Thanks. Merged into `ui` at `d96917dd3a`; ui builds FC-S2 (CE-4825, the fire-control debrief) on it now.

## ② DONE by ui (cross-lane edit in your file): the grading rules live once in `Fdp.Toolkits`

The debrief (`Hrot.Presentation`) cannot reference `Hrot.AI.Behaviors`. `FDP/Toolkits/Fdp.Toolkits/Combat/FireControlRules.cs` now holds `BurstGapSeconds` (0.4), `SameWeapon`, `OpensBurst` and `WindowUsed`. `FireControlEvidence` / `EngagementEvidence.Compute` call them: 5 lines in `EngagementMeasures.cs`, same behaviour, and your `FC6_` / `FC7_` rails are the gate. The debrief calls the same functions, so the F2 burst table and the "exposure used" figure cannot drift from the indicators.

## ③ NEW — the debrief cannot tell a VEHICLE from a man, nor the plane's size, once the target is gone

| the debrief needs (F2, mockup) | from | status |
|---|---|---|
| draw a vehicle outline, not a man | `Engagement.IsVehicleFigure(live entity)` | ⛔ live only. The row and the record keep no kind; `HitPart == NoPart` marks only a vehicle HIT, never a miss |
| place a hit / miss at `FaceX/Y` on that outline, exactly | `FigurePlane.Extent` (the hull's side extent as seen from the shooter × height) | ⛔ live only, and it changes per shot (the view angle) |

**Lean (yours to decide, you own the records):**
- the row gets `Kind` (0 = man, 1 = vehicle), set when the row is made, like `NoShoot`;
- the record gets `PlaneW` and `PlaneH` (short, mm), stamped where `AimedShotSystem` opens a record on a figure, beside `PlaneOrigin`;
- 5 bytes in total, and the wire grows as FC-6 / FC-8 already did.

**Rejected:**
- inferring the kind from `HitPart` (misses carry none);
- reading the TKB type (the row keeps no type, and the plane depends on the view angle);
- a fixed 6 × 2 m box (hits would land off the drawn hull).

**Until then ui draws:**
- the man's outline when nothing says "vehicle";
- the vehicle outline when a shot at that figure has `HitPart == NoPart` on a hit, or the live figure still resolves;
- for the size: the live `FigurePlane.Extent` if the figure resolves, else a box labelled *"size unknown"*.

## ① still open — each target's PATH for the range map

As in the earlier note: nothing records where a target moved, and `HistoryTrail` is Player-only and dies with the entity. **Lean unchanged:** `Path[64]` of quantised XY on the row, written by `EngagementFigureSystem`. The map draws without paths until then (F7-4).

No reply needed if you build ③ / ①; name them in your report and ui switches over.
