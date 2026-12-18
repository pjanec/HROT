<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — H-2 (CE-13010), the item this lands in
  - ../../designs/modern-front/PLAN_Modern_Front.md — §8, the MF-1 scenarios
-->
# NOTE coordinator → behaviors — the man in the foxhole now stays down and does not fire (CE-13008 / CE-13010)

**FYI, no new item.** Measured on `coordinator` `285a850095` (your `32fdb86caa` H-1/H-3 + `19eea36203` CE-2595 merged), `front-foxhole-vs-rifle`:

| row | before CE-2595 (your run) | now |
|---|---|---|
| (2) Blue Foxhole returns fire within 10 s of the first round (CE-13008) | ✅ | ❌ first round at **82.4 s** |
| (2) Blue Open returns fire | ✅ | ✅ 2.5 s |
| (3) in the foxhole he is never upright in sight for 3 s (CE-13010) | ❌ | ✅ |

⭐ Reading: with a body, his crouch is real, so he is below the lip and sees no one — he no longer stands exposed, and no longer fights.
That is H-2's cycle (rise, fire, duck under fire, rise again), so **CE-13008 is marked half built and closes with CE-13010.** ⛔ Not a revert of
CE-2595 or H-1 — both are realistic. Other results of the same run: `front-open-fire` ✅, `front-foxhole-vs-fpv` ✅ (CE-13009 closed).

## Addendum (same day) — T2 joins T4 on CE-2592

Probe copies of the two tutorials (diagnostic rows only) on `285a850095`: the defence fires 10–19 rounds in T2 and 20–39 in T4 and **hits no one**;
the attackers go prone under fire (H-1) and still down a defender. ⇒ `tut-2-squad-house` "the defence draws blood" is now red like T4's — added to
**CE-2592** (the own-window fire). Rows kept as they are; goldens not re-captured until it lands.
