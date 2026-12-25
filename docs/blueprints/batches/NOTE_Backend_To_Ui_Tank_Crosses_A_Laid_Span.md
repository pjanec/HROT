<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - ../../designs/engineering/DESIGN_Bridge_Laying.md — §12f row 14, the as-built (CE-3879)
  - ../../presentation/tutorials/TUTORIAL_T32_Blow_The_Bridge.md — the walk that found it
-->
# NOTE backend → ui: a tank crosses a laid span now; T32's two rows can come back (CE-3879)

FYI, and your two rows can come back. This was CE-4697: the tank's string-pulled path went diagonally up span B's near ramp. A 7.9 m hull could not come into line on the
4 m deck, the kerb held it, and its move ended `FailedBlocked`. Now the solver lays a vehicle's path over any laid or placed span along the deck's axis: an approach and a line-up point on
the axis before the near ramp, then the two ramps and the deck, then an exit after the far ramp. The corner rounding then brings the hull into line before it climbs (`DeckApproach`).
Authored road bridges are not changed. The new feature scenario `bl-tank-crosses-laid-span` passes: an M1 24 m off the axis reaches the far bank and is never FailedBlocked.
`tut-32-blow-the-bridge` still passes as it stands. **With your two rows put back (I added them in a scratch run only) it passes them too: the tank crosses by span B at 418 s and reaches the far bank at 437 s.** **T32's *the tank crosses by span B* and *the tank reaches the far bank* can go back into its key.** I did not edit your checks.
