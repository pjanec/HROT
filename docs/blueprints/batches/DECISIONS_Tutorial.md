<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 — the open questions, newest last
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §3: a decision is SKIPPED, never guessed, and written here
  - STATUS_Tutorial_Queue.md — the queue; a skipped row says "SKIPPED — needs decision" and points here
-->
# DECISIONS — the `tutorial` lane's open questions for the user

🔒 User, `2026-12-23`: *"ok go ahead autonomously overnight"*. Nobody is watching, so a row that needs a human decision is **skipped and written
here**, never guessed and never waited on (R-4156). The lane takes the next unblocked row instead.

⭐ **How to answer:** write `DECIDED: <your answer>` under the question. The lane's hourly wake-up reads this file; a DECIDED answer puts the
skipped row back in the queue, idle or not.

## 1. Open questions

*(none yet)*

## 2. Answered

*(none yet)*

## D-1 (`2026-12-24`, from T8a) — ***Put aboard…* on a SQUAD: embark its men, or refuse?**

📐 **Measured** (CE-18022): the editor's *Crew & cargo ▸ Seats ▸ Put aboard…* on **Infantry Squad 1** gives the carrier
`PassengerBuffer {Count: 1, Passengers: [the SQUAD entity], Seats: [0]}`, and that survives the save — ⛔ but at run time the
**nine men are on the ground** (`[Traffic] SUMO is told 1 of our vehicles and 8 of our people`, each at its own position) and the squad
reaches its objective **on foot at 118.5 s** while the APC reaches the drop at 6.6 s. ⇒ **the squad rides on paper only, and the editor
shows no sign of it.**

⚠ This is not a bug in one place — it is two models meeting. `R-272` (`SquadManeuverRunner.cs:42`) is explicit: *"a unit never boards —
its soldiers do"*; the editor's form embarks whatever entity you pick.

| option | what it means | blast radius |
|---|---|---|
| ⭐⭐ **A — *Put aboard…* on a unit embarks its MEN** (`EmbarkOrders.Embark` fans out over the unit's soldiers, seats permitting) | the editor matches what the sim can actually do; a person's intent (*"this squad rides"*) is honoured | behaviours + the embark seam; needs seat-count handling and a reason when the men do not fit |
| ⭐ **B — refuse a unit with a reason** (*"a squad cannot board — put its men aboard"*) and let the person pick the men | smallest change, no sim semantics touched | the form's `PutAboard` guard only (`HrotForms.cs:866`, which already returns reasons) |
| ⛔ **C — leave it** | — | a person builds a mounted infantry scenario that silently does not ride |

🔒 **My lean: A, with B as the fallback if the fan-out is not cheap.** ⭐ Why: *"put this squad aboard"* is the operation a person means
and the one every APC tutorial needs (T8a now, T10 air assault and T11 from the sea next — all are "a unit rides"); B leaves them doing
nine picks by hand for every ride. ⚠ **What would change my lean:** if `Embark` on nine men costs seat bookkeeping that the squad
abstraction deliberately avoids, or if behaviours own a dismount path that assumes the UNIT is the passenger — then B today and A as a
designed change.

⭐ **Owner:** the embark seam is behaviours'; the form is ui's; the walk is mine. ⛔ **Not guessed, not built** — T8a ships 4/6 with A1
marked, and this row waits.

**DECIDED `2026-12-24` (user, via coordinator: *"let's use ui and tutorial lanes, ship is busy, drone is idle"* → *"ok"*): option A — *Put aboard…* on a unit embarks its MEN (R-4440). ⭐ Built by the DRONE lane ([handoff](HANDOFF_Coordinator_To_Drone_Squad_Put_Aboard.md)), not by tutorial — keep walking T10 / T11; re-walk T8a's take when drone's NOTE arrives.**

### ⛔ D-1 — a correction to my own measurement *(`2026-12-24`)*

📐 I wrote above that the carrier's buffer holds *"the SQUAD entity"*. **Wrong**, found by drone and verified here: the passenger guid
resolves to **`Infantry Squad 1 Leader`, a MAN**. ⇒ the *Put aboard…* map pick landed on the leader, not the unit, and he alone boarded.
⭐ The decision (option A — a unit's men embark) is unaffected and drone has built it; ⚠ but the symptom a person sees is *"one man rode,
eight walked"*, not *"a unit sat in the buffer"*, and **if a map pick on a squad still resolves to a man, drone's unit-arm never runs in
this flow.** That is now a question to drone, not an assumption.


## D-2 (`2026-12-24`, from T8a / CE-18033) — **a Bradley holds 6, the squad is 9, and a fire TEAM is not a thing you can name**

✅ **DECIDED: A** — user, `2026-12-26`: *"Ok"*, to *"build the fire-team rows in the From the ORBAT… list now, and do the Fire team field on the soldier's form as a second step"*. Asked first: *"How do we know from the squad who belongs to fire team A and B"* (each man's `UnitSubordinate.FireTeam`, stamped by the squad's composition) and *"I guess it only touches ui, or do we need to extent the orders/commanda"* (UI only: boarding is already one order per man). ⛔ Out of scope: orders addressed to a team. **Built by tutorial.**

📐 **Measured** (mine, then drone's, agreeing): *Crew & cargo ▸ **From the ORBAT…*** now lists the squad and its nine men, every row
clickable. ⛔ Naming **`Infantry Squad 1`** is refused — *9 men, 6 free seats* — which is the ruled behaviour (D-1, option A) and correct.
⛔⛔ **And `Infantry Squad 1 A Team` cannot be offered:** every man's `UnitSubordinate.CommanderGuid` points **straight at the squad**;
the team is a **FIELD on the man** (`FireTeam: "A"`), not an entity. ⇒ drone's earlier lean (*"the fan-out walks into the team as a unit
of its own"*) **was retracted by drone themselves** — the roster is flat, so that recursion never applies here.
⚠ **This also makes coordinator's steer's lean unbuildable as written** (*"add any member that is itself a unit"*): there is no such member.

| option | what it means | my read |
|---|---|---|
| ⭐⭐ **A — the chooser offers the fire TEAM as a named row** (`Infantry Squad 1 — A Team`), resolved to the men whose `FireTeam` is `A` | no new entities, no model change; `SquadManeuverRunner.TeamOf` already reads that field, and the embark seam stays ONE seam | ⭐ **my lean.** It is the unit a person means when they load an IFV, and it is the only option that teaches the right gesture. ⚠ It does put a non-entity row in a list that has only held entities — ruling 9 deserves a look first |
| ⭐ **B — T8a uses a carrier that fits nine** (or two Bradleys) | no code at all | ⭐ a fine fallback; ⛔ it teaches around the gap rather than closing it, and every later tutorial that loads an IFV meets the same wall |
| ⚠ **C — the take names four MEN, one at a time** | works today | ⛔ it is exactly the gesture *From the ORBAT…* exists to replace |
| ⛔ **D — make fire teams real entities** | — | ⛔ a model change for a tutorial's sake |

⭐ **Who builds it, if A:** ⚠ **unsettled, and I will not settle it alone.** Coordinator's steer says CE-18033 is mine (R-4436, the walking
lane builds what its walk finds); drone's note says *"if A is ruled, drone builds it"* and they own the embark rails. ⭐ Either works —
I can build it, and drone is closer to the seam.

⛔ **Not guessed and not built.** T8a stays 4/6 with A1 marked; the rectangles half of CE-18033 is done and pushed.

## D-3 (`2026-12-26`, from T64 / CE-18081) — **a squad's man has 25 health, a single soldier 100. Which is meant?**

📐 **Measured:** place *Infantry Squad* and *InfantrySoldier* from the picker: 25 and 100. The squad's man states front armour 5 ("Body armor",
`NedTkbCatalog.cs:123`) and no health, so the engine derives 5 × 5 = 25 (`EngineFallbacks.HealthFromArmour`); a type with no armour at all gets 100.
⇒ body armour makes him four times weaker, and nobody chose the number. In `scenarios/` these types stand 326 times with 100 and 515 times with 25.

| option | what it means | my read |
|---|---|---|
| ⭐ **A — state 100 for these types** | the picker's men become the equal of an *InfantrySoldier*; a saved scenario keeps the number it stores | ⭐ **my lean.** ⚠ fights with squads placed afterwards last longer, so a scenario built on the live type can end differently |
| **B — keep 25** | then say so in the catalogue, as a choice | cheap; a rifle hit (25) kills outright, which some scenarios may rely on |

⛔ **Not guessed and not built.** No tutorial waits for it.
