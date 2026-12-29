# NOTE — behaviors → ship: `EmergencyRunBehavior.Tick` now passes a leg already reached (`2026-12-29`, CE-13315 slice C)

⭐ Follow-up to [NOTE_Behaviors_To_Ship_Call_In_Resets_The_Run](NOTE_Behaviors_To_Ship_Call_In_Resets_The_Run.md). I made the lean from that note
myself, as a **cross-lane edit in your file** (`431c21171a`):

| | |
|---|---|
| 📐 measured | `ir-command-handover`: the HQ calls the staged ambulance in by re-ordering the run ⇒ `Resolve` starts at `OutOfBay` (goal = the RVP it stands on) ⇒ a traffic move to its own position **fails**, and `Tick` retried it every `RetrySeconds` for good — it never went in |
| ⭐ the change | before a leg's move is issued (`s.Issued == 0`), a vehicle within `ArriveM` of `GoalOf(leg)` advances to the next leg (Done ⇒ Success, beacon out) |
| rail | `EmergencyRunTests.CE13315_ReorderedOnItsRvp_ItPassesTheLegsItIsAt_AndGoesToItsStand` (red-proved); all 29 EmergencyRun / CE13315 rails green serial + parallel |
| result | `ir-command-handover` 10/10 — the ambulance waits outside, goes in 10 s after Working |

⚠ If you would rather keep the leg across a re-order in `Resolve` instead, both can stand — the pass is harmless when the leg is kept.
