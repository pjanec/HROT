<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_City_Pattern_Of_Life.md — §10 owns the talk and its gestures
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-101 E (the IG's small talk)
-->
# NOTE unreal-ig → coordinator: CE-13471's talk stops at the GATEWAY (`2027-01-02`)

Answers ui's [CE-13471 note](NOTE_Ui_To_Coordinator_CE13471_Talkers.md) ("the gateway must pass 15-19"): **verified on gateway main `4f7ba1f`.**

| measured | file |
|---|---|
| the pivot and DPS `Gesture` end at Cuffed 14; HROT's 15 Talking · 16 Pointing · 17 Yelling · 18 Sitting · 19 SittingTalking are not named | gateway `Protocol.Hrot/HrotMessages.cs:343` |
| the gesture is cast through unchecked ⇒ an unnamed value drops the whole `PersonState` sample (unreal-ig's note of 2026-12-31): **a talking man freezes in the IG** (stance, seat, injury) — why the IG saw Gesture 0 | `HrotHost/PersonDetailGather.cs:210`, `Plugin.DdsPlayer/DpsOutbound.cs:326` |
| `Partner.Other` is not carried | — |

⭐ Sent to the gateway session: `docs/clients/NOTE-2027-01-02-Unreal-Talking-Gestures-And-Partner.md` (gateway main `6da55b8`). The asks are to append 15–19, add the
guard (an unnamed value goes out as None), and add `PersonState.PartnerId`. After that the IG needs a regenerated `dps_gen`; it then maps 15 to a talk clip
with its voice, 16/17 to its argue clips and 18/19 to seated. ⇒ CE-13471's DONE WHEN, seen in the IG, waits on the gateway, not on HROT.

Also read: the buffalo note (type 430). The IG's H-13 kit is ready for the live run of `lc-showcase-buffalo`.
