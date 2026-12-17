<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Coordinator_To_Backend_CE4852_Reproduced_On_Front_Line.md — the earlier note (SUPERSEDED: front-line's silence was the carve, not CE-4852)
  - NOTE_Coordinator_To_UnrealIg_CE4852_Rerun_With_CE12021.md — the re-run that decides it
-->
# NOTE coordinator → backend — PARK CE-4852 until unreal-ig's Windows re-run

🔒 User, `2026-12-17`: *"yes, send it"* — on the lean: do not spend backend time on CE-4852 until one Windows re-run says whether it still exists.

⭐ **Why:** the only scenario that ever failed (`showcases/stechovice/platoon-attack`) carries its own earthworks (6 foxholes, 1 ditch) in a terrain overlay that is
generated on save and git-ignored — which is why your checkout never reproduced it. unreal-ig's CE-12021 (`55d743c8b0`, today) fixed a silent brute-force
ground carve (2.5 min on front-line); merging an overlay with ground shapes runs that same carve over the whole Štěchovice grid. ⇒ probably the same cause
(inference — not measured).

| if unreal-ig reports | you |
|---|---|
| ✅ it loads | nothing — the coordinator closes CE-4852 against CE-12021 |
| ⛔ still ejected | take CE-4852 back, with their longest-silence line and the overlay folder |

⏭ Meanwhile: your batch 2 (dugout, netted road, fibre-optic share) as dispatched. If you already changed code for CE-4852, keep it only if it is a progress
report the load lacked (harmless and useful); say what you did in your status.
