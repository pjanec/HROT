<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
related-designs:
  - NOTE_UnrealIg_To_Coordinator_Noticing_Arrest_Live.md — the same crouch / prone flipping in the other arrest
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-shoplifter` live (`2027-01-02` 01:10)

✅ What worked: the thief held with her hands up, cuffed (hands behind her back), and seated in the back with the cuffed rear-seat clip (`Board.Enter.RearCuffed`).

| # | the user saw | measured on the wire (the IG's log) | whose |
|---|---|---|---|
| 1 | the officer lying prone beside the car; aiming in odd poses | officer **1522** (Arrest): PersonState stance **1 (crouched) ↔ 2 (prone)** cycling with his pistol through the arrest — crouch walk → crouch-to-prone → prone crawl → crouch … | ❓ HROT — an arresting officer with a compliant thief stands (or kneels to cuff); the same flipping as the noticing arrest's prisoner |
| 2 | *"the prisoner went to left rear seat … i surprised saw the policeman (likely the driver) sitting on that same seat"* · in the review *"sometimes there was prisoner, sometimes the policeman driver sitting on the rear seat - seems like client has its own memory"* | — | ⭐ the IG's: its drawn seat came from a remembered crossing (not rebuilt on a seek); fixed (U-102) — a seat index is drawn on the kit seat nearest the TYPE's own seat point (CarrierDefDto.Seats), the same after any seek |
