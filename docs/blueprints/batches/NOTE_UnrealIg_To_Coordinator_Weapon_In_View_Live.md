<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the weapon-in-view reactions (CE-13422)
-->
# NOTE unreal-ig → coordinator: `lc-showcase-weapon-in-view` live — they step aside from a rifleman at a stroll (`2027-01-02`)

The USER watched it live (HROT-live `ff6313b7be`, gateway `1b931fe`; the recording will be kept when the session closes):

| the user saw | the scenario |
|---|---|
| ⛔ *"civilians walking away from the gunman but very calmly and slowly I would expect they would go much faster - this does not look like they are afraid of something"* | rows F2.1–F2.6 need only `CivilianState.Mode` in Dispersing / Panic / Shelter before 75 s, and the description says *"a fearful one runs"*. No row asks about their speed ⇒ a REALISM row is missing: moving away from an armed man, a walker at least hurries (above his normal walk), and the fearful ones run |
| ✅ *"civilians do not noticing police officer with pistol - OK"* | R3 |
| (the arrest at (404, 240) happens in the first seconds, D1 before 4 s — the user was watching the rifleman) | — |

IG side (unreal-ig's own, not for HROT): the rifleman's hands are too far apart on the rifle and the policeman's pistol is in an open hand. Both are fixed by a baked pose correction in the clips (the user: *"no need for per-frame IK"*).
