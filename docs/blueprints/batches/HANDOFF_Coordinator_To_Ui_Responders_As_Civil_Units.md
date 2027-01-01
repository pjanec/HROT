<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → ui: CE-13439 (`2027-01-01`)

Dispatched at `0871b35731`. Your scope is FROZEN at that sha. ⭐ Start: **now, before your tutorial rows**. From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) of today's `lc-showcase-square` recording. Realism defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13439** | THE RESPONDERS ARE SENT AS US INFANTRY SQUADS AND RADIO SPOT REPORTS ABOUT A WRECK: ① each responder group is created as `Unit_InfantrySquad` (TKB 302; `DroneStrikeGroups.cs:167`), whose DIS type is a US infantry squad 11.1.225.1.2.1 ⇒ a CIVIL group type (police / fire / ambulance crew) with a civil DIS type, used wherever a responder group is created; ② the responder units send `Spot` to dispatch (2116: 620 reports by 400 s) mostly about the ram car at (703, 441), `Hostile` and never removed — tutorial's CE-13436 ② removes the car; check what remains and whether a civil responder should send military spot reports at all (realism: a police unit reports what it sees to its dispatch in its own words, not a contact report per tick). Done: rails; the showcase's responders carry the civil type; spot reports from responders bounded. |

⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Ui_What_Others_Do.md](NOTE_Coordinator_To_Ui_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
