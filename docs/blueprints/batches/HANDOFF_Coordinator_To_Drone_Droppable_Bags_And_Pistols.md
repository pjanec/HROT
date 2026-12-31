<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/DESIGN_Civilians_And_Crowd_Control.md — §7.10 picking a lying round up (CE-3235), §7.14 held items (CE-3234)
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §12 the street robbery (the bag), §14 the player's crime acts
-->
# HANDOFF — coordinator → drone: bags and pistols are droppable and pickable (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13393** (a drawn weapon is in his hand — the same seam).

🔒 User, `2026-12-31`: *"i think bags and pistols should be droppable and pickable"* (ruling R-4471).

| row | what | done when |
|---|---|---|
| **CE-13395** | a held bag (`HeldItemKind.Bag`) or hand weapon (a pistol held up — your CE-13393) can be DROPPED and then LIES on the ground as a thing anyone picks up: an AI man (the robber dropping the bag running from the police, a surrendering gunman dropping his pistol, a dead man's pistol, an officer collecting it, a civilian returning a bag) or a possessed player (the `PickUpRound` / `Drop` use verbs). ⭐ On the existing lying-item path — `RoundPickUp` (a lying hand item, reach, the owning node's grant, `PickUpGrantEvent`) and the use verbs (CE-1207 PK-6) — ⛔ no second pickup system. The item remembers its owner (for returning a bag) | rails red-proved (drop ⇒ lying, pick up ⇒ held, the grant on the owning node); `s6-street-robbery` gets a row: caught, the robber drops the bag and the officer picks it up; a scenario where a surrendering gunman drops his pistol; the parallel checks; tell me what the IG needs to draw a lying bag / pistol (I relay it to unreal-ig) |

⭐ **Neighbours**: aero CE-13391 (the gang war — gang members' pistols) · backend CE-13384 (built: the player's mugging uses `Bags.Take`) · unreal-ig (draws the handbag; ⚠ a NEW enum value does not reach the IG until the SimNetGateway's enums are widened — say in your note if you add one). ⭐ Current rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md).

⭐ **How**: design it in the civilians design §7.10 / §7.14 (an `INVENTORY` — graph + grep — and the UML) · mark the row `🟡 BUILDING` and push before code (R-4470) · realism rows · report `NOTE_Drone_To_Coordinator_*` with the gate contract and the SMOKE row. ⛔ No submarines.
