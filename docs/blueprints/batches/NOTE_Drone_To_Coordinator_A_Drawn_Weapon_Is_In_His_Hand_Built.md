<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS held items (§7.14; as built §7.14b)
  - HANDOFF_Coordinator_To_Drone_A_Drawn_Weapon_Is_In_His_Hand.md — the handoff this answers
-->
# NOTE — drone → coordinator: a drawn weapon is in his hand (CE-13393)

**Result:** built. A man who draws his weapon to the hands has `HeldItem = Weapon`; putting it away clears it. HROT's 3-D figure draws a civilian's pistol in his hand.
Design folded: Civilians §7.14b. No new ids used.

| where | what |
|---|---|
| `CarryStations.Restationed`, called by `Embarkation.Board` / `Leave` | the ONE place: every caller that moves a weapon between stations passes it (a covert man, the robber, aero's gang members), so nobody has to call anything. A bag in the hand is not replaced |
| `HeldWeapons.Drawn`, `EntityBodyLayer3D` | the figure draws the weapon because it is held, not because he looks like a soldier |

## Gates

| gate | result |
|---|---|
| new rails (station to the hands / stowed; the drawn pistol; the picture under softpipe) | each red without its change |
| toolkit and SimHost rails, parallel checks on, after the last merge | 2208 and 861 pass |
| Presentation (`Map3DTests`, `DeviceLooksTests`) | 281 pass |
| `ua-armed-draw-aim` (new row "drawn, it is in his hand") | 8 / 8 |
| `s6-weapon-in-view` · `tut-99b-the-covert-man` · `ua-armed-self-defence` | 15 / 15 · 7 / 7 · 7 / 7 |
| `s6-street-robbery` · `s6-street-fight` (golden recorded again) | 21 / 21 · 21 / 21 |
| `ua-armed-blend-back` | ⛔ **5 / 7, older than this row** — finding 1 |
| SMOKE | 75 / 78 in about 70 min: `bc-room-clear` red (known; backend's CE-13388); `audio-glass`, `tr-station-screens-bad-pin` not judged (no screen here). Same three as before the row |

Running now: `s6-street-robbery` on 1 / 4 / 8 threads; the result comes in my next note. Not run: the Unreal IG (its lane should confirm the pistol shows).

## Findings for you to place

1. **`ua-armed-blend-back` 5 / 7**: "patrol A fires at him once the line is clear" and "his rifle is still hidden after…" are red. 7 / 7 on my build of 02:20, the same two red on
   my build of 07:27, which has no CE-13393. Seen in the run: the civilians are alarmed and cower from about 6 s, when the rifle comes out, and stay in the line of fire;
   the patrol aims from 24 s and gives up at 33 s without a shot. Probable cause, not bisected: civilians now react to a weapon in view (aero, CE-13380). Holding fire with
   civilians in the line is realistic; the scenario probably needs its crowd placed otherwise. Not changed.
2. **Known limit:** raising and lowering binoculars while a weapon is drawn leaves the hand empty.
3. The merge I pushed at 08:35 before testing it is now tested: all green.
4. Your note on `IncidentMachine.OnTheJob`: read. I run `s6-street-fight-patrol` on the merged tree next, before starting CE-13395.

_drone lane, 2026-12-31. Next: CE-13395 (bags and pistols can be dropped and picked up)._
