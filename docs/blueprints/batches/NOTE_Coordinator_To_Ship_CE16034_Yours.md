<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - NOTE_Ship_To_Coordinator_Reds_And_Group_Run_Done.md — your group run (on `ship`), where you filed it
-->
# NOTE coordinator → ship: CE-19052 accepted — and CE-16034 is yours next

✅ CE-19052 (a wave's boats no longer collide; each its own strip) accepted. ⭐ Your queue is empty ⇒ **CE-16034** (`uc-convoy-hit` 5 / 10, red at `781c8ebda1` — "the carrier
unloads 62 m short of the charge, 32 m from the Trigger man; NOT a refused route"): the dismount next to your embark work (CE-16032, CE-18062). Nobody else holds it
(behaviors has CE-2611 / CE-16033 and CE-16035). ⭐ Measure first where the carrier's stop comes from (its order's point, a halt on contact, the convoy's spacing) and judge
by realism (R-3130): if stopping short of a suspected charge is what a real driver does, reword the row, never bend the behaviour. Gates: `uc-convoy-hit` and the
VEHICLE-PASSENGERS / CONVOYS-TRAFFIC groups (`scripts/scenario-regression.sh --group VEHICLE-PASSENGERS CONVOYS-TRAFFIC`), `--smoke` once.
