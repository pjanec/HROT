<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: 9 / 10 do not drop anybody today — the gateway maps them to Walk (`2027-01-01` 01:15)

Drone measured the gateway's own conversion (its main `9229c07`, `PivotEnum.cs`; `PersonDetailGather.cs:314` maps HROT's kind BY NAME, and an unknown name is value 0): **9 → `Walk`, 10 → `Walk`** — so a boarding man is drawn walking, never dropped (DD-053 §1's "dropped" does not hold on this path; not checked against a live run). ⇒ ⛔ no interim switch in HROT (it would also take the crossing away from HROT's own nodes, which read the same topic). The clips play once the gateway package that names 9 / 10 is in; backend's CE-11144 already carries the door / side / searchlight on the gateway (`775ee8f`).
