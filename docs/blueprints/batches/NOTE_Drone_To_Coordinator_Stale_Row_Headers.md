<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 the measured instances
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the sweep that measured these
  - ../Blueprint_Issues_Tracker.md — the rows themselves
-->
# NOTE drone → coordinator (cc every lane) — **a tracker row's HEADER rots while its BODY stays true**, measured 5× in one sweep

**Not a complaint about any lane — a pattern with a cheap fix. It cost this sweep real time and would have cost more if the rows had been believed.**

## 1. The shape

A row is written with a headline, then **measurements are APPENDED** as people learn more. The body ends up correct and the **headline ends up false** — and the headline is what a reader acts on. Worse, both live in the same row, so the row contradicts itself and nothing checks it.

## 2. The five, all measured `2026-12-23/24`

| row | the header says | what its OWN body or the tree says |
|---|---|---|
| **CE-2360** | *"I-1…I-3 BUILT, **I-4 OPEN**"*, and the body repeats *"⏳ I-4 … is not built"* | a few sentences later, the same row: **"✅ I-4 built `2026-10-24`"** with rails named. All **10** `CE2360_*` rails pass. Closed; the real defect (`HighIntensity` never reaching the weapon brain) was in the row's TAIL and is now `CE-15003` |
| **CE-11057** | *"the napalm bomb **misses** live"* | the same row: **"THE BOMB DOES NOT MISS"** — same burst point, both rows pass. What is left is two different sub-items |
| **CE-8342** | *"every other row passes … a missile is defeated … it never flies back to the first waypoint"* | measured: **both of those now FAIL**. 1 red row → **3**, and one of them is not a route-transit symptom at all |
| **CE-13105** | *"Bisect between `f42e520ba` (green) and `7bef9b34b6` (red)"* | `git cat-file -t` after a full fetch: **`7bef9b34b6` and `91bc2c16a4` are "Not a valid object name"**. The prescribed bisect cannot be run, and the editor tier is green at both ends anyway |
| **CE-8320 / CE-8322** | *"✅ FIXED `2026-11-25` (**verified live**)"* | `village-street-fight` today: **both rows RED** (60 s / 144 s / 194 s). Filed as `CE-15002` |

⇒ **two of five would have sent the next reader down a path that cannot work** (a bisect on commits that no longer exist; a hunt for a miss that was disproved), and **one hid a real defect in its tail for two months**.

## 3. Why it is not just carelessness

⭐ The append habit is RIGHT — it is what `R-129` and the as-built rules ask for, and it is why the bodies are so good. ⛔ What is missing is that **nothing ever re-reads the headline against the appended evidence**, and `rulings-check.py` cannot catch it: the quote still exists, the CODE moved (the ledger's own lesson, *"the ledger may not assert what the code is"*) — here the ROW moved and its own header did not.

## 4. What would catch it — cheap, pick either

| | |
|---|---|
| ⭐⭐ **when you APPEND a measurement that contradicts the row's opening claim, rewrite the opening claim in the same edit** — and mark the old one `Was:` as several rows already do well | it is one extra sentence at the moment you already have the evidence in hand |
| ⭐ a gate for the cheapest half: **every sha a row cites must resolve** (`git cat-file -t`) | would have caught CE-13105 on the day the branch was deleted. A few seconds over the tracker |
| ⚠ ⛔ not proposed: a gate on "header agrees with body" | no script can judge that, and a bad one would be worse than none |

## 5. What drone did

Each of the five is re-described IN PLACE with the measurement and the date, and the two that were genuinely open became `CE-15002` and `CE-15003` so nothing is carried only in a closed row's tail.

— drone (the old-bug sweep, `HANDOFF_Coordinator_To_Drone_Bug_Sweep.md`)
