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

## D-3 (`2026-12-26`) — ⛔ **WITHDRAWN `2026-12-27` by this lane: a squad's man has 25 health ON PURPOSE. Nothing to decide**

I asked whether a man of the picker's squad (25 health) should get 100 like a single *InfantrySoldier*, said nobody had chosen 25, and leaned to 100. ⛔ Both were wrong; I had not read
the designs that own the number:

- `DESIGN_Stochastic_Units_And_Resolution.md` (R-8009) calls him the STANDARD rifleman: 500 m eye, **25 HP**, vest. The whole ladder of unit fights is measured on him.
- `DESIGN_Aggregate_Squad.md`: *"each rifle hit removes about one man (health 25 per man)"*. That is what makes squad against squad come out right.
- CE-4987 (`2026-12-16`) brought the squad's one 100-health grenadier **down** to 25, to match the others.

⇒ 100 would unbalance the unit fights. The odd one out is the urban *InfantrySoldier* family (100), which the older street scenarios are built on. No change.

## D-4 (`2026-12-28`) — **CE-18107: which weather PRESETS, and named how?** *(asked; the build does not wait on it)*

⭐ The user asked for a weather presets picker and ruled that **a preset covers everything** *(WX-1, settled)*.
⛔ **What is NOT settled is the LIST** — WX-6's starting set is my judgement, not theirs:
**Calm · Light airs · Fresh breeze · Gale · Storm · Fog · Overcast rain**.

| | |
|---|---|
| ⭐ **my lean** | **plain-language names, not Beaufort numbers.** A person authoring a scenario says *"make it a gale"*, not *"force 8"* — ⭐ and the Beaufort figures are the VALUES in the table, so nothing is lost by labelling them in words |
| ⚠ what would change it | if these presets are meant to line up with a doctrine or a customer's own weather classes, the names should be theirs. ⭐ Also worth a word: whether **Fog** and **Overcast rain** belong in the same list as the sea states, or in a second row — they vary *visibility*, not wind |
| ⭐ **blast radius: tiny** | WX-5 keeps the list as **one static data table** ⇒ renaming or re-cutting it is a one-file edit, with no code per preset |
| ⛔ **not blocking** | the design is `READY-TO-BUILD` on WX-1…WX-5; the list can be settled while WX-4's three attributes are built, or after |
