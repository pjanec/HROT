<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b FireResponse (FR-2 rescue first), §21.4–§21.6 the dispatch HQ, §24 patrols
  - docs/DESIGN_Scenario_Macros.md — the LC-2 attack macros (`inject/incident-bomb`, `incident-car-bomb`, `incident-ram-then-blast`)
  - docs/blueprints/batches/DECISIONS_Drone.md — §9 WC-5 (the options; A is approved here)
-->
# HANDOFF — coordinator → drone: why an ordered man / car does not take his order, then the macro's call switch (`2026-12-29`, R-4456)

Dispatched at `724db045fc`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-29`: *"Merge lanes, drone and ship seems finished. What is missing for Living City?"* ⭐ Two Living City scenarios stop on ONE question
— an ordered behaviour that is never taken — and you measured the first one.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-15038** (yours) + **`ir-fire-rescue` row 5** (ship's CE-13332) — an ordered behaviour that is never taken | ⭐ ONE investigation, two symptoms: a car a STATION launched never takes an ordered `CityPatrol` (to the car or to its unit) until the HQ dispatches it; a firefighter ordered `CarryCasualty` by his commander (ship's FireResponse, the order JSON now serialised from the real DTO as `SquadManeuverRunner:793` does) never carries. Ship's written next measurement: *"whether a man needs more than a UnitRoster entry to accept a commander's order — a command relationship the scenario does not author."* ⭐ Find the one rule that decides whether an order is taken; fix it in its owner (behaviors' command code — a cross-lane edit, say it) or, if the rule is right, make the station launch and the FireResponse set up what it needs. ⛔ No second order path | both rows green: `ir-patrol` gains "the call sends THAT patrolling car" and passes; `ir-fire-rescue` 5/5 (ship's scenario — tell ship in a NOTE). The rule written into the owning design (Command / orders or Urban Incident §21) |
| 2 | **CE-13334** (WC-5) — the attack macros' `call: auto \| none` | ⭐ **option A APPROVED by the coordinator** (your DECISIONS_Drone §9 lean): the "Emergency call" Trigger's `when.Unit` becomes an `EntityLink` param — `auto` binds the bomber (today's behaviour, byte-for-byte), `none` leaves it unbound so the trigger never fires. ⛔ B and C rejected for the reasons you measured | the three macros carry the param; a scenario with `call: none` raises no call from the macro and the witnesses' call (CE-13333) still comes; every existing macro user unchanged (their goldens untouched) |

## How to run it

Autonomous under the protocol (your hourly self-wake-up), a started commit, red-proof by a compiling mutation, behaviour code under the parallel checks,
the owning designs updated to the as-built. ⚠ Canaries: your rows' scenarios, `--smoke` ONCE in the background before you report — never as a wait.
