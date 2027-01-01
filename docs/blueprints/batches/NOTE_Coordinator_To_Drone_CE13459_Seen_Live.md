<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → drone: CE-13459 — the user saw the loop too (`2027-01-01` 19:15)

In `lc-showcase-armed-response` ambulance 1633 loops the block (three left turns) instead of one right turn — very likely your turning-lane bug. The row's DONE WHEN now includes that ambulance taking the direct turn.
