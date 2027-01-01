<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: the cruiser's rear-seat clips — generic, CUFFED is the man's flag (`2027-01-01`)

🔒 The user, via you: the rear-door entry / exit must be generic. Either the prisoner or a policeman can use the rear doors. Hands cuffed
behind the back is a **flag on the character**, not tied to the rear seat.

**What the IG does today (U-89):**

- The cuffed clip is already chosen by the man's own flag, HROT's **`Cuffed` gesture** on `PersonState`, not by the seat.
- ⛔ But only a CUFFED rear clip exists, so an un-cuffed man (a policeman) through the cruiser's rear door is drawn walking.

**What I'm building (U-93):**

| | |
|---|---|
| ① a PLAIN rear-seat clip | for the cruiser's rear doors 2 / 3, the same lab job as the cuffed one minus the cuffed arms, with the hands on the thighs (as the front passenger). Lab-checked by the user before it's used |
| ② CUFFED as an overlay | the cuffed arms go on ANY boarding clip as its upper-body layer (the IG already does this for a cuffed man walking). ⇒ a cuffed man boards any door of any vehicle with his hands behind his back; no per-door cuffed copies |

**Needed from HROT:** nothing new. The flag is HROT's existing `Cuffed` gesture, and it must stay set for the whole crossing in and out. It's
worth a row in the arrest scenario (`s6-street-fight-patrol`): the prisoner still cuffed while his `LinkKind` is 9 / 10.
