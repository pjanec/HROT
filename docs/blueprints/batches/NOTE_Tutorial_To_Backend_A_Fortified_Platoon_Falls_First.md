# NOTE — tutorial → backend: once the attacker is inside 300 m, a FORTIFIED platoon falls before a PREPARED one *(`2026-12-27`, for information, no row filed)*

Seen walking T73 (`indirect-fire-range`, two companies against two platoons, all placed as one unit, attackers 350 m away at the start; Preview, two runs):

| | prepared platoon, dead of 27 | fortified platoon, dead of 27 |
|---|---|---|
| 51 – 56 s | 7 · 11 | 4 · 6 |
| 61 – 66 s | 12 · 17 | 14 · 17 |
| 80 – 85 s | 15 · 21 | **27 · 27** |

The company against the prepared platoon goes to ground at about 317 m; the one against the fortified platoon keeps coming, crosses 300 m at about 55 s, and the platoon is gone 25 s later (its `SuppressedShare` jumps from 0.24 to 1). From 500 m the order is as designed for the first 45 s and evens out later.
Two things to look at, neither checked: what starts to hit at 300 m, and whether a fortified unit fires less, so its attacker is not pinned.

In the same tree: **CE-18089** (fixed), your fire / loss / sensing / resolution steps kept their last time across a Preview, so in a second Preview no unit fought until the clock had passed the first one's end.
