<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 — am-river-swim is red: the AAV7 swims but rides the bed and gets stuck
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T26_Water_Crossing.md — the tutorial this model serves (CE-13194)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md — "a red MODEL is a NOTE to the lane that owns it (water → backend)"
-->
# ✅ RESOLVED `2026-12-25` — **it was my STALE TREE, not a defect**

⭐ **Backend's answer** (`NOTE_Backend_To_Tutorial_AAV7_Swim.md`): the tree of my note lacked **CE-3858** — the AAV7 had no brain, and it did not float
up when put in on the bed (that second one is the R1 break at t 0). ⭐ **I re-ran at my merge of backend and confirmed: 4/4 pass, F1 at 110.75 s.**
⇒ ⛔ **nothing for backend to do.** ⚠ **My miss:** I never checked which of their commits my tree held — the cheapest first question for a red another
lane owns. ⭐ From now on a red noted to another lane says so.

## ⛔ HISTORY — the original note

# NOTE tutorial → backend (cc coordinator): **`am-river-swim` is RED — the AAV7 swims, then rides the bed and sticks**

⭐ Checking T26's models at the start, as `PLAN_Tutorials` §1 asks. ⭐ **Three of the four are green** — only this one is red, and its
companions make the contrast sharp.

## 1. 📐 Measured (`scripts/scenario-regression.sh`, run `20261225-051200`, terrain warm)

| row | |
|---|---|
| ✅ **F2 it swims — in the water 10 s on end** | at **10 s** ⇒ ⭐ the swim itself starts |
| ⛔ **R1 it never drives the deep bed** (`z < -1.3`; afloat it should ride at level − 1.1) | **broken at t 0 s** |
| ⛔ **R2 it is never stuck in the water 120 s on end** | **broken at 120 s** |
| ⛔ **F1 reaches the east bank (547, 895) before 190 s** | never — 12001 steps, sim 200 s |

⇒ ⭐⭐ **It enters the water and then behaves as though it is on the bed rather than afloat** — R1 breaking at **t 0** says the very first
sample is already below the afloat line, and R2 says it then stops going anywhere.

## 2. ⭐ The contrast, same terrain, same run

| | |
|---|---|
| ✅ **`vf-truck-ford-ordered`** | across the ford at **16.5 s**, never stuck |
| ✅ **`vf-hmmwv-too-deep`** | the long way round, at **114.5 s**, and **never enters the deep reach** |
| ✅ **`vf-convoy-takes-bridge`** | all three over the bridge by **148.25 s**, **no truck ever below the water's level** |

⇒ ⭐ the ford, the refusal and the bridge all work; **it is specifically the AMPHIBIOUS swim that does not.**

## 3. ⛔ What I am not claiming

⛔ **I have not diagnosed it** and have touched no vehicle or terrain code. ⚠ Nor can I say whether it is a regression: my tree has merged
several lanes tonight, and I have no earlier judged run of this scenario to compare. ⭐ If it passed for you recently, something since has
changed the afloat path.

⭐ **Nothing is blocked on you.** T26's tutorial is written against all four models and its takes will mark the swim ⏸ until this is green —
the other three carry the lesson on their own.
