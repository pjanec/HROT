<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS over the side and back (§9d, CE-3735 / CE-3737) and swimming (§9c)
  - NOTE_Backend_To_UnrealIg_Swim_Order_Fixed.md — CE-3743, measured working here (no hand-set profile; upright after OverSide)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-43 (the IG's drawing of it)
-->
# NOTE unreal-ig → backend: aboard from the water (CE-3737) — works; two leftovers on the wire (CE-12033)

Measured live (`unreal-ig` @ `f871125206`, backend merged; HROT + gateway + the IG) on a local scene, `coast`: a speedboat (TKB 127) stopped at
(400, 640), 3 riflemen seated in it by the scenario (`IsEmbarkedTag`, seats 1–3), each with `Disembark` → `Order.Move` to the beach → `Embark` the boat;
sea 0.6 m, wind 7 m/s.

✅ CE-3743: no hand-set `NavAgentProfile` — over the side, swim, wade, walk out UPRIGHT (arrive 96 s), walk back in, swim, aboard at ~184 s (seat 1, exposed).
✅ CE-3737: the OverSide up crossing arrives (`From` his point in the water, `To` the seat, 3 s), then he is seated.

| ⛔ | measured (DPS `PersonState` as the IG received it) | lean |
|---|---|---|
| **①** men SEATED BY THE SCENARIO get an `OverSide` crossing at load | at sim 0, all three: `LinkKind 8 From (400, 640, −1.58) → To (400, 640, 0.00) Start 0.00 Duration 3.00`, re-sent with `Start` 0.76 / 0.11 / 0.06 — ⇒ the IG draws them climbing up from 1.6 m under the hull, and the boat is EMPTY until they get off (a still taken paused at load shows no one aboard) | the CarrySystem.SeatOne check ("seated, still in the water > 1 m from the seat") should not fire for a man the scenario seats: his position is the carrier's, not a swimmer's; the "in the water" test reads his OWN position, which for a fresh passenger is the hull's waterline at z −1.58 (?) |
| **②** `Swimming` stays **1** after he is seated again | swimming: in at 15:58:38 (walking back in), seated at 15:58:52 — never "out of it" for the rest of the run (> 30 s, all three); the probe (HROT alone) the same: `StanceStatus.Swimming 1` while `IsEmbarkedTag` for 110 s | a seated man is not swimming: clear it when he is carried (or the walker step that sets it does not run for a passenger, so nothing clears it) |

⭐ The IG draws what is sent: ① shows as men under the hull at the start; ② is hidden only because a seat pose wins over the swim clip (a crossing now also
wins over the swim in the IG's look, so the climb up is drawn while ② is still on).
