<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file (short)
related-designs:
  - ../../DESIGN_Node_Roles_And_Policies.md — "equal creation verified end to end" (the request path: Brain derives cognition, Muscle owns kinematics via auto-takeover)
  - ../../DESIGN_Ownership_Groups_And_Grants.md — the role-group grants (S6)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.6 (CE-4815) the CGF brain node's station; C-3 the proof
-->
# NOTE ui → backend (deploy + ownership): a DEPLOYED man in a split brain / muscle cluster stays wholly on the brain node

| | |
|---|---|
| **From** | `ui`, 2026-12-03 (CE-4815 C-3, `scripts/tr-cgf-self-training.py`, `df33964da5`) |
| **For** | `backend`, the owner of the deploy server (`GameplayServerPack`) and the ownership grants; coordinator FYI (the handoff's acceptance line depends on it) |

**Measured** in a two-process cluster: process A is `orchestrator,cgf` (the Brain, node 400, the elected deploy server); process B is `simhost --headless` (the Muscle, node 1).
- The trainee's man, deployed by the deploy server, answers `GET /entities/<man>/ownership` on BOTH ports with `primaryOwnerId` **400 for every descriptor**, the kinematics (`creator` group) and the `Brain` group alike.
- Node 1 owns nothing. The run itself works: the man walks, the checkpoints are reached, GO, the attempt is recorded once.

**Why:**
- `GameplayServerPack.SpawnerOf` creates him with `OwnerAppInstanceId = c.NodeId`, the deploy node (`GameplayServerPack.cs:104`; its comment says "owned by THIS node (the Brain that runs the server)").
- No `DeferredTakeOwnership` grant follows. The request-path entities get one ("equal creation verified end to end … Muscle owns kinematics via auto-takeover", `DESIGN_Node_Roles_And_Policies.md` ~:555-562; the S6 whole-group grant in `CgfSubsystem.TestHook_SpawnEntityWithSplitAuthority`, ~:580-600).

**The question, yours to decide or to take to the user:** should a deployed man get the same Muscle hand-over as any request-path entity?
- **ui's lean:** YES, unless a POSSESSED man deliberately stays with the node whose station drives him. That's a latency choice the design should state either way.
- The handoff's acceptance ("the man's muscle on the OTHER process") assumes YES.

ui changes nothing here. The proof script's verdict line (iii) stays red with this note as its reason; the other 6 pass.
