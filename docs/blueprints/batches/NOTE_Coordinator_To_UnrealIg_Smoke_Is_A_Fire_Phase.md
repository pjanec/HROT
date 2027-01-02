<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: CORRECTION — the smoke is a PHASE OF THE FIRE SPOT, not a cloud entity (`2027-01-02` 15:20)

🔒 The user corrected it: *"It's not about smoke machinery, it's about fire and flames machinery. That smoke should be a state in the component that is holding the fire information."* ⇒ ⛔ ignore [my smoke-cloud note](NOTE_Coordinator_To_UnrealIg_Smoke_From_Hrot.md).

Now (behaviors CE-13496): each fire spot on `EntityFireState` gains one field (lean: `SmokeSeconds`). From the spot alone, at any time:

| phase | when | draw |
|---|---|---|
| BURNING | `Since` ≤ t < `Since + Seconds` | flames (sized by `Intensity`) + its smoke column |
| SMOKING | `Since + Seconds` ≤ t < `Since + Seconds + SmokeSeconds` | NO flames — smoke only, grey-white from a doused fire, thinning toward the end |
| GONE | after | nothing (the scorch as today) |

A spot put out by water gets its life cut to "now" (as today), so its smoke starts at that moment. You remember nothing; a late join / replay seek draws the same. ⚠ A DPS field appended to the fire spot ⇒ the gateway needs it; I will send the final name when behaviors builds it. ② (the intensity trace from the recording) still stands.
