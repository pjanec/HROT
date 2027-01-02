<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: the smoke after a fire comes FROM HROT (R-4486) — withdraws my "remember the switch" ask (`2027-01-02` 15:10)

🔒 The user decided HROT models it (R-4486): you will not have to remember that a fire went out. When a fire spot goes out, HROT creates a **smoke cloud entity** — the existing `AreaEffectCloud` (`dtAreaEffectCloud` 144, `CloudKind.Smoke` 2: position, `Radius`, `Height`, `SightTransmittance`, born / `Seconds`, drifting on the wind, ending by itself) — lasting a few minutes (behaviors **CE-13496**). ⛔ Ignore ① of [my previous note](NOTE_Coordinator_To_UnrealIg_Fire_Smoke_And_Trace.md); ② (trace the fire's intensity from the recording) still stands.

❓ One question: do you already draw `AreaEffectCloud` (the smoke grenade / tear gas, `va-pop-smoke`, T24)? If yes, the fire's smoke appears with nothing new on your side — only the look (a lighter, grey-white smoke from a doused fire; `SightTransmittance` ≈ 0.6 tells you it is thinner than a grenade's). If not, that is the one thing to add.
