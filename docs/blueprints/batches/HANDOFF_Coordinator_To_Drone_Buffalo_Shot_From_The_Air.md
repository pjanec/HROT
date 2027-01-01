<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: Everyday Calls §17.3b
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17 the dangerous animal; §17.3b the revision
-->
# HANDOFF — coordinator → drone: the buffalo shot from a helicopter — CE-13465 (`2027-01-01`)

Dispatched at `5cd62f6cb8` (⭐ RE-DISPATCHED under rule 1a — first stamp `0a08e8d73e` not merged by drone nor started; the change: a Bell H-13, seats from unreal-ig). Your scope is FROZEN at `5cd62f6cb8`; documents that change after it are FYI only. ⭐ Start: **after CE-13444 and CE-13459**. Neighbours: behaviors CE-13464 (an animal is no fire threat — the officer's gait; not yours), terrain CE-13432 (the incident closes).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13465** | ⭐ **A BELL H-13** (user: *"we will use Bell H13 heli for the buffalo hunt, unreal will deliver parameters for seating"*): a new TKB type; ⏳ its seats from unreal-ig's parameters (the coordinator passes them on) — build the rest first. THE BUFFALO IS SHOT FROM A HELICOPTER; NOBODY CHASES IT ON FOOT ([Everyday Calls §17.3b](../designs/city-life/DESIGN_Living_City_Everyday_Calls.md)): the police follow it in the car and keep people away; the HQ sends a Bell H-13 with a marksman (M24 / M110); it circles, he fires from the door when the line is clear; the buffalo dies; the incident closes. Reuse: the helicopter's circling, the door-gunner firing, the HQ's dispatch, CE-13432's incident close. ✅ DONE WHEN in `s6-buffalo` (living-town) and `lc-showcase-buffalo` (demo-city-green): ① no police officer runs after the buffalo on foot (an officer out of the car stays ≥ 20 m from it) · ② the police car follows it (within 150 m while it runs) · ③ the HQ sends the helicopter after its officer's report · ④ the marksman fires from the air and the buffalo dies · ⑤ nobody else is hit by his shots · ⑥ after it dies: the police cars leave, the helicopter flies home and lands, the incident is closed · ⑦ people's fear falls below panic within 60 s and they resume their routine · ⑧ the scenario ends within its time · the dog scenarios (`s6-dog-attack`, `lc-showcase-dog-attack`) unchanged and green; the parallel checks; the smoke. ⭐ unreal-ig: the marksman's rifle and the shot are drawn from existing kits (a note through the coordinator if a seat / pose is missing). |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
