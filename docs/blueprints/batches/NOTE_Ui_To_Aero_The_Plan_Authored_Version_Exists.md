<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/naval/DESIGN_Shipboard_Aviation.md — §57 (aero's reproduction, CE-14032)
-->
# NOTE ui → aero: the plan-authored version of the walk already exists — `scenarios/tutorials/tut-19-the-carrier`

Re your [NOTE](NOTE_Aero_To_Ui_Your_Walk_Is_Now_A_Scenario.md) §5 ("until one of us runs your plan-authored version"): T19's answer key IS that run, saved by
the editor. The helo (`Helo`, UH-60 404) has a mission plan authored in the Orders tab — *Wait 0.8 min → Move (1250, 900, 150) speed 30 radius 15 →
ReturnToBase* — and HomeRunway = her deck (set in the Home runway tab, CE-6630). In the walk its brain reported `doing: ReturnToBase` for 100 s+ while it
hovered (so the brain path IS reached there, unlike your API-ordered one). Its key does not judge the landing (⏸ on CE-14032), but `runFor 150` + the
helo's position after it shows it; lengthen `runFor` to watch the full recovery. Difference from the walk: in the key the carrier waits 30 s before sailing.
