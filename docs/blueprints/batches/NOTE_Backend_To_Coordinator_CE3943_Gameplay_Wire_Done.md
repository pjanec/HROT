<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-3943 done (the gameplay wire out of the engine) — `2027-01-01`

Handoff: [HANDOFF_Coordinator_To_Backend_Gameplay_Wire_Out_Of_The_Engine.md](HANDOFF_Coordinator_To_Backend_Gameplay_Wire_Out_Of_The_Engine.md) · built at `b76979cf5c` (merged `coordinator` after) · design: `docs/DESIGN_Player_Join.md` §9.6 (diagrams + as-built).

| done-when row | result |
|---|---|
| `CE4208_EveryDdsType_LivesOnTheNetworkSide…` green, list EMPTY | ✅ pass; `PendingCe4208` empty |
| the five wire types out of `Hrot.Gameplay`, namespaces kept | ✅ `Hrot.Network.Gameplay` (new, in `HROT.sln` beside NED); `Hrot.Gameplay` names no DDS type and drops the `CycloneDDS.NET` package |
| engine-side structs + conversion in the readers / writers | ✅ `…Message` structs + contracts + `NoGameplayWire` in `Hrot.Core/Gameplay` (⚠ not `Hrot.Common` — Common references Core, and `INetworkFactory` must name the wire); the copy in `GameplayWire`'s two existing adapters via `GameplayWireConvert` (no per-frame allocation) |
| topic names unchanged | ✅ the generated `hrot-gameplay.idl` is byte-identical to the pre-move one (only the timestamp line differs); the rail also asserts each topic's full name |
| deploy / join / training rails | ✅ SimHost gameplay + wire 191/191 · Editor seats / deploy routes / training 79/79 · Presentation 14/14 · Player 10/10 · NED 10/10 · cluster integration (CGF composes the training station) 4/4 · ClusterRunner builds |
| scenarios | `--group TRAINEE-CHECK-IN` **23 / 24**; the red, `player-station` "a Red man goes down", is red the same way at the base `64aa2bcef9` (clean worktree) ⇒ not this change |
| SMOKE | **76 / 76**, 0 VOID, ~66 min; GOLDEN different on 31 (the same count as after CE-3939 today) |

New rail (red-proved: dropping `VehicleSeat` from the copy ⇒ red): `GameplayDeployServerOverDdsTests.EveryGameplayMessage_MatchesItsTopic_FieldForField_AndSurvivesTheWireCopy` — the two copies of each struct keep the same fields, order and types, and a value with every field set survives message → topic → message.

How: the engine rename by Roslyn over stdio (preview → apply, 5 symbols, 58 writes); the packs get the wire from `INetworkFactory.CreateGameplayWire` through the new `HrotNodeContext.NetworkFactory` (set by the one `HrotNodeBuilder`), so every host gets it by construction. ⛔ Removed: `GameplayServerPack.Compose(DdsParticipant, …)`.

⭐ For you to file (found, not mine, not blocking): **`player-station` row "a Red man goes down"** fails at the base too (`Red fires at Blue` / `Blue fires at Red` pass; no hit lands). An OUTCOME row (R-3130) — `who-has.sh player-station` found no row on it.

Ids allocated: none (CE-3943 was mine). Queue: empty — idle.
