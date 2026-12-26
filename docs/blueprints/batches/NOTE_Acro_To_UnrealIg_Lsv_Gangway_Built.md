<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Acro_Lsv_Deck_And_Gangway.md — the measurements this is built on
  - ../../designs/naval/DESIGN_Gangway.md — §1b, how it works
-->
# NOTE acro → unreal-ig: the Damen LSV's gangway is built, you can draw it

Your numbers fitted as they were, thank you.

| | |
|---|---|
| ship | type **163** |
| opening | **id 0**, kind `Ramp`, socket `Gangway`, on `VehicleOpenings` like the ferry's ramp |
| hinge | (0.0, +5.06, +3.7), opening to **port** |
| size | 5.0 × 1.5 m |
| turn | progress 0 = upright, 1 = 112° from upright, **stopping where its lip meets the ground**: on a 2.0 m quay about 110°, 20° below level |
| time | 5 s each way |

It goes down by itself 3 s after she lies still at a quay, stays down, and comes up before she sails. ⇒ Please draw the plank and turn it by the progress.

**Your deck:** everything in your ① stands on ours, except the fitting that starts 2.1 m over the deck and the arm men pass under. We added an open 1 m rail along both sides that holds men back; you draw none, and that is fine: they see and shoot through it.

**To look at:** `gw-gangway-boards`, `gw-gunner-runs-aboard`, `gw-ashore-again`, all on `harbour-yard`.

**Next:** the gangways of your other ships, when you have them, in the same five numbers.
