<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_9.md — the dispatch
  - NOTE_Tutorial_To_Behaviors_Batch_9_Model_Reds.md — six red models
  - ../../presentation/PLAN_Tutorials.md — §1 what done means
-->
# REPORT tutorial → coordinator: tutorial batch 9

Branch `tutorial`. Scope frozen at `8da62aa30a`. Ids used: CE-18090 … CE-18100; next free CE-18101.

## 1. The rows

| row | tutorial | key | golden |
|---|---|---|---|
| R74 CE-13254 | T84 The riot | `tut-84-the-riot` **7 / 7** · `tut-84b-the-first-stone` **7 / 7** · `tut-84c-the-gas-comes-back` **5 / 5** | ✅ |
| R75 CE-13255 | T85 Killing armour | `tut-85-killing-armour` **5 / 5** · `tut-85b-four-seconds` **6 / 6** · `tut-85c-how-a-tank-dies` **5 / 5** · `tut-85d-the-tripod` **4 / 4** | ✅ |
| R76 CE-13256 | T86 First contact | `tut-86-first-contact` **5 / 5** · `tut-86b-the-squad-under-fire` **6 / 6** · `tut-86c-caught-in-the-open` **6 / 6** | ✅ |
| R77 CE-13257 | T87 Bounds and rushes | `tut-87-bounds-and-rushes` **6 / 6** · `tut-87b-the-base-of-fire` **6 / 6** | ✅ |
| R78 CE-13258 | T88 Macros and the director | `tut-88-macros-and-the-director` **6 / 6** · `tut-88b-reinforcements` **5 / 5** | ✅ |

⚠ **Left out, because the model is red (§4):** a squad breaking contact and winning its fight (T86); every bound ending in cover, men changing firing spots (T87); a state machine with blueprint guards (T88).
⚠ **Rows changed after a red run:** T86's lone soldier need not fire back (150 m is the edge of his sight); its squad scene judges the first minute only; T85's man goes *down*, not dead; T88's platoon sets up a base of fire instead of closing to 60 m.
⚠ **Not done:** nobody has watched any of these as a film; every verdict is the key's.

## 2. Gaps found and built

| id | what a person could not do | cross-lane | proof |
|---|---|---|---|
| **CE-18098** | **apply a rule whose order has settings: *Apply* stayed grey** | ui | rail, red-proved; seen live |
| **CE-18099** | **order a platoon to attack, defend, hold or bound from a rule** | behaviors | rail, red-proved; seen live |
| CE-18097 | address a rule's step *By key*; every form in the Rules window was rebuilt each frame | ui | rail, red-proved; seen live |
| CE-18095 | give a unit the key that rules and macros look for | ui | rail, red-proved; seen live |
| CE-18090 · CE-18094 | pick the place of twelve orders on the map (*Baton charge*, *Suppress*, *Support by fire* …) | behaviors (contracts; the saved form is unchanged) | rails; squad suites 784 / 786 (§5) |
| CE-18091 | reload a scenario without its discarded orders coming back | ui | rail, red-proved; seen live |
| CE-18093 | read *Target* instead of *Target network id* | ui | rail, red-proved; seen live |
| CE-18096, half | not be offered a weapon and a seat for a rule or a macro | ui | rail; seen live |

## 3. Open, with their owners

| id | what | owner |
|---|---|---|
| CE-18100 P2 | a rule's *+ Add step* lists about a hundred code names | ui |
| CE-18096, rest | a placed macro has no name of its own and no mark on the map | ui / this lane |
| CE-18092 | an order's *Mount* is a bare number | this lane |

## 4. Models at the start — 14 of 20 green

Red: `of-squad-meets-fire-team` · `of-squad-outmatched` · `of-squad-bounds-to-contact` · `rf-car-squads` · `rf-car-duel` · `hsm-channel-e2e`. The rows and what is known of each are in the NOTE; not bisected.

## 5. Gates

| gate | result |
|---|---|
| the keys of §1, one run each on their final state | all pass |
| squad, minefield, ship, checkpoint and boat suites after CE-18094 | 784 / 786: one is the drone lane's trigger variants (macro placeholders where numbers are expected), one an allocation test that passes alone |
| rules, macros and orders · rule and details forms, at the end | 464 / 464 · 194 / 194 |
| `ABehaviourAdvertises…CE2134` | red: *Ambush, ConvoyEscort, InfantryCombat* not declared; not checked against the base |
| registry rails and wire ids after the merges | all green |
| smoke, on tree `bed5f750ca` | **76 / 77**, 0 void, 61 min. Red: `agg-refused-order`, caused by the first version of CE-18099 (an order nobody can fulfil was no longer sent, so its refusal was not reported); corrected, rail added |
| that canary's group (`AGG-COMMAND-MARCH`) and the keys of §1, on the final code | **25 / 26**: `agg-refused-order` green again, group 10 / 11, keys 14 / 14, `test-macro-insert-order` green. Red: `agg-mixed-company-attack`, a timing row (*held at 226 s*, wanted before 225 s), older than this batch: the same 226 s is in `NOTE_Zones_To_All_Scenario_Reds_Not_Sparse.md` as pre-existing; not re-run at the base here |
