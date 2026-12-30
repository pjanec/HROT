<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R60 (this row, CE-13240)
  - ../../designs/animals/DESIGN_Animals.md — OWNS the species, their fear, the areas and the shootable birds
  - ../../UX/DESIGN_Initial_State.md — §4.4 the height row, birds included
  - TUTORIAL_T45_Animals_And_Archers.md — a herd in the road, an archery contest
-->
# T70 — Animals in the field *(batch 8 row 1, CE-13240)*

## 1 · The models

`an-duck-hunt` · `ua-animal-flock-flush` · `ua-animal-village-fight` pass (`2026-12-27`). `ua-animal-guard-dog` is red in one row, *the dog bites a soldier* (known: CE-3893, backend); the tutorial's key does not judge the bite. Terrain `farm`.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 70.1 | 🖥 | a blank scenario on `farm` · *Friendly* two **Hunter (12-gauge)** at (100, 100) and (100, 200) | Two hunters. No orders. | ✅ TKB 214 ⚠ from `POST /scenario/new`, as in T17 |
| 70.2 | 🖥 | *Neutral* **Duck** and **DuckFlock**, 30 m east of each · *Unit* ▸ *Height above ground* **8** | One duck. Forty ducks. Eight metres up. | ✅ TKB 713 · 714 ⭐ after CE-18082: a bird could only sit on the ground |
| 70.3 | 🎬 | Preview | Nobody told them to shoot. They are hunters. | rows of the first key ⚠ film it at 60 frames a second: at about 12 they never hit (CE-18084) |
| 70.4 | 🖥 | a second scenario · *Neutral* **BirdFlock** in the orchard (240, 120) · three *Hostile* **InfantrySoldier** ▸ **Move** through it to (224, 102) · three *Friendly* ones on the road ▸ **Move** east | An ambush party, a patrol, and some birds. | ✅ TKB 712 is not needed: birds and dogs are placed from the picker, herds as an area |
| 70.5 | 🎬 | Preview | The birds go up. Now everybody knows. | rows of the second key |
| 70.6 | 🖥 | a third scenario · *Neutral* **Dog** in the yard (40, 108) · three *Friendly* **InfantrySoldier** ▸ **Move** straight through | His yard. Their road. | ✅ TKB 705 |
| 70.7 | 🎬 | Preview | It barks. It comes. Only then do they shoot. | rows of the third key |
| 70.8 | 🖥 | a fourth scenario · *Map Graphics… ▸* **Animal Area** twice: a pasture with 8 *Cattle*, a yard with 6 *Hens* · three **CivilianAdultMale** · three soldiers on each side of the pasture | Eight cows in the middle of a war. | ✅ TKB 712 · 1101 ⭐ after CE-18083: an area could be clicked only at the middle of its edges |
| 70.9 | 🎬 | Preview | They run. Nobody aims at them. | rows of the fourth key |

## 3 · The answer keys

`scenarios/tutorials/tut-70-animals-in-the-field` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): the lone duck down at 2 s, a bird out of the flock at 1.3 s.
`scenarios/tutorials/tut-70b-the-birds-give-them-away` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): the birds up at 23.5 s, the first shot at 79 s.
`scenarios/tutorials/tut-70c-the-farm-dog` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): it barks at 2.5 s, attacks at 8.5 s, is shot at 12 s.
`scenarios/tutorials/tut-70d-shooting-over-the-cattle` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): the first shot at 3.6 s, the herd in panic at 4 s, no animal ever aimed at.
