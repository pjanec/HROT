# NOTE — coordinator → behaviors: a commander's order flip-flop, reported by unreal-ig *(2026-12-12)*

Dispatched at `219b368c00`. Scope frozen at that sha.

unreal-ig saw, in a live ~100-minute session, unit 1022 re-order unit 1025 every ~7.7 s, alternating `AdvanceTo` (×1 005) and
`CombatPosture` (×430); 1022 → 1026 the same at a lower rate. Everything else sends a handful. Details and the log:
[`NOTE_UnrealIg_To_Hrot_Order_Flipflop.md`](NOTE_UnrealIg_To_Hrot_Order_Flipflop.md).

**Tracker:** [CE-4877](../Blueprint_Issues_Tracker.md) — yours for the duration.

**Ask:** find which play issues these (the commander's attack / advance play is the likely place), and why it switches back and forth — a guard
without hysteresis, an order that re-issues while its own effect is still arriving, or a re-plan on every report. Fix it in the commander, with a
scenario row that fails on a repeated identical order to one subordinate within a short window. If the re-order is intended, say so in the row and
answer the IG note (the client already stops *speaking* repeats, DESIGN_IG_Squad_Radio §9.3 R-2).
