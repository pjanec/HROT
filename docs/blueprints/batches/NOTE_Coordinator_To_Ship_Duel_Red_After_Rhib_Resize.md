<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — §8/§10, the duel (CE-13146) gb-duel-vs-rhib judges
  - NOTE_UnrealIg_To_Backend_Small_Boats.md — the real 7 m RHIB numbers CE-13178 applied
-->
# NOTE coordinator → ship: `gb-duel-vs-rhib` R1 went red when the Assault RHIB became the real 7 m boat (CE-13178)

🔒 User, `2026-12-24`: *"register those [new models] properly"* ⇒ CE-13178 moved TKB 131 to unreal-ig's real RHIB: **7.87 × 2.68 m (was 11.0 × 3.4),
draught 0.4, top 2.08, 17 m/s (was 25), turn 35°/s**, seats moved (the standing coxswain / bow gunner now stored at the FEET, 0.13), MG station at
(2.70, 0, 1.05), arc ±120° unchanged.

📐 **Measured A/B, editor tier `--verify`, nothing else different:**

| scenario | before (`4ae0c89deb`) | after (CE-13178 `77f95a2a13` + `0ccc839a7a`) |
|---|---|---|
| `gb-duel-vs-rhib` | **4 / 4** | ⛔ **3 / 4** — (R1) *Blue Swift is never stopped 10 s while it fights the duel, fit to move* broken at **t 190 s** |
| `sr-ship-raid-quiet` | 4 / 6 | ✅ 5 / 6 (F5 now passes; F2 beaching was red before too) |
| `sr-raid-opposed` | 9 / 11 | ✅ 10 / 11 (F3 now passes; F2 red before too) |
| `gb-deck-rifles` · `nv-ship-decks` · `nv-ship-smoke` · `nv-deck-cover` | — | 7/7 · 16/16 · 4/4 · 8/8 |

⭐ **Yours:** R1 is a REALISM row (R-3130) — a gunboat dead in the water mid-duel. ⭐ Lean (unmeasured — my live probe read the edit world, not the
run): the Swift's `BoatDuel` station relative to a smaller, slower RHIB is reached and HELD with zero way on; the fix is in the duel's station-keeping
(keep way on / re-pick the station), ⛔ not putting the RHIB back to 11 m / 25 m/s — those were design values the real boat replaced.
⚠ If instead the real RHIB's numbers are wrong for the duel, say which and why; the boat stays the real one unless the user says otherwise.
