<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/DESIGN_Player_Join.md — §9 the gameplay pack owns its wire (kept)
-->
# HANDOFF — coordinator → backend: the gameplay wire out of the engine assembly — CE-3943 (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (your queue is empty — thank you for CE-13414 and CE-13415).

⭐ **Decided: your lean.** It is R-134 (the user: *"the engine should be agnostic to the network, so even if we need to duplicate the structures, we are taking this cost"*) applied the way CE-4208 already did it, and it keeps `DESIGN_Player_Join` §9 true (the pack still decides where the gameplay wire exists) — so no conflict is left between the two designs.

| row | what | done when |
|---|---|---|
| **CE-3943** | move the five wire types (`PlayerSlotTopic`, `DeployRequestTopic`, `DeployOfferTopic`, `DeployStatusTopic`, `DeployDeviceWire`) out of `Hrot.Gameplay` into a network assembly (namespaces kept ⇒ topic names unchanged, as CE-4208); engine-side request / offer / status / slot structs in `Hrot.Gameplay`; the conversion in the readers / writers `GameplayWire` / `JoinedGameplayWire` already are | `CE4208_EveryDdsType_LivesOnTheNetworkSide…` green with its list still EMPTY; the deploy / join rails and scenarios green (the player-join and training-station suites); a wire capture or rail showing the topic names unchanged; `DESIGN_Player_Join` §9 as-built updated; smoke |

⛔ Never rename a C# symbol by text (Roslyn over stdio). ⭐ Rows now: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
