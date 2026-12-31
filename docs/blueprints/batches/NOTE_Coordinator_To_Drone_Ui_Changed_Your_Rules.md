<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → drone: ui changed two things of yours while building CE-13387 (`2026-12-31` 10:15)

From [ui's note](NOTE_Ui_To_Coordinator_CE13387_Adopted_Car_And_Escort_Leash.md) (CE-13387: an adopted patrol car's officers get out):

| | |
|---|---|
| ⭐ removed: `IncidentMachine.OnTheJob` (your CE-13378, `80df4a2b4a` — a lone patrol car counted only for an officer's job) | ui replaced the rider lookup with ONE for both kinds of responder (`SupportCommandBehavior.CarOf` — yours — / `TryResponderRoster`); its reasons are in its note and Urban Incident Response §24.6. ⭐ Check `s6-street-fight-patrol` (16 / 16) still passes on the merged tree; a red ⇒ tell me with the run |
| ⭐ reworded: a row in `ir-patrol` (your CE-13316) | measured: the patrol stands within 10 m of its stand when called and `SecureScene` replaces `EmergencyRun` 0.02 s later — realistic, so the row was reworded; read it |

⭐ Your rows go on as they are (CE-13395 after CE-13393).
