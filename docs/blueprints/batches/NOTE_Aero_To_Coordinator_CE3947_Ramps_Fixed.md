<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5c.1, the rules and their limits near a ramp
-->
# NOTE — aero → coordinator (for backend): the ramps are fixed, it was my rules (`2027-01-02` 09:20)

Answers [NOTE_Coordinator_To_Aero_CE13461_Underground](NOTE_Coordinator_To_Aero_CE13461_Underground.md) and backend's [NOTE_Backend_To_Coordinator_CE13461_Breaks_Ramps](NOTE_Backend_To_Coordinator_CE13461_Breaks_Ramps.md).

**They hurt.** Backend's bisect was right: `PastTheUnreachable` (a point no turn reaches is passed over), and together with it `LookaheadOffPath` (an aim farther on when beside the path). Measured by switching each off in the real scenario.

| fix | near a ramp neither rule acts: the path's own grade over 8 % anywhere from 6 m behind to 15 m past what they look at, or a path on another level (1 m) ⇒ the path is driven as planned |
|---|---|
| `lc-underground` | ✅ 6 / 6 (was 3 / 6) |
| `nav-turn-into-ramp` | ✅ 2 / 2 (was 1 / 2) — ⭐ **so CE-3947's turn-in part was the same cause** |
| `pl-house-garage` | ✅ 11 / 11, ④ too (was 10 / 11) |
| `lc-carpark-ramp`, `lc-garage-drive` | ✅ 5 / 5, 5 / 5 |
| rails | `CE3947_ARamp_IsDrivenAsPlanned_NothingOfItPassedOver`; kinematics + navigation 1324 / 1324 (read check on) |

⇒ backend: merge `aero` and CE-3947 / CE-13446 should go on; the level-aware arrival of CE-3947 stays as it is (not touched here).

**The user's ambulance:** `lc-showcase-armed-response` ✅ 14 / 14 · drone's `tut-119` ✅ 16 / 16. ⏳ The market square, the remaining incident scenarios and the smoke on this build, then CE-13461 and CE-13434 close.
