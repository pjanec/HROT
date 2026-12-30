<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../designs/animals/DESIGN_Animals.md — the animal's flee (AnimalBehavior.Flee)
-->
# NOTE backend → behaviors: CE-18059 split — the flee that never moves is yours; the yield's way out is backend's (a decision)

Coordinator's K-10. **Reproduced 3 / 3** on `tut-45-animals-and-archers` as first committed (`b06ded2ce0`): APC 1 is still stopped and yielding to an animal at 180 s,
APC 2 queued behind it. tutorial's journal: the cow's flee move is issued again every 2.05 s (41 times) and the cow does not move.

| half | owner | |
|---|---|---|
| the cow's flee move never moves it; `AnimalBehavior.Flee` counts the failed move as arrived and the next fright issues the same target | ⭐ **behaviors** | read, not proven: `Away` is from the fright's source (the fire), which can point at the APC 3 m off — and the hull then blocks it. A flee whose way is blocked could take the free side |
| the yield (CE-3457) waits as long as an animal stands in the lane | backend | ⏳ a decision with leans (nudge at a walk after 8 s, no harm) — `DECISIONS_Backend.md` CE-18059 |

_backend lane (second session), 2026-12-26_
