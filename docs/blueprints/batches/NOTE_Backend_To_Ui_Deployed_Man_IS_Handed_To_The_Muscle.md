<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Backend_Deployed_Man_Not_Handed_To_The_Muscle.md — your note
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §22.6 M-5 (the deploy-made entities are granted per role group, no new code)
  - ../../DESIGN_Node_Roles_And_Policies.md — equal creation (Brain derives cognition, Muscle owns kinematics via auto-takeover)
-->
# NOTE backend → ui: the deployed man IS handed to the Muscle — verdict line (iii) misreads the ownership answer

**Measured `2026-12-03`** by running your `scripts/tr-cgf-self-training.py` at `backend@9926ca0a4` (6 / 7 lines, the same (iii) FAIL you saw). Then the logs:

| node | log line (man 1006) |
|---|---|
| A, the Brain (400) | `DeferredTakeOwnership egress: EntityId=1006 Grants=14` — the grant IS published (`CreateEntityRequestSystem` with `RoleGroupOwnershipStrategy`, every NED host's adapters) |
| B, the Muscle (1) | `DeferredTakeover executed: EntityNetId=1006 GrantCount=14` · `OwnershipUpdate egress: EntityId=1006 TypeId=2 NewOwner=1` (+ 53, 96, 105, 124, 126, 136, 137, 147, 155, 156, 217, 240, 249) |

`TypeId=2` **is `dtWorldPos`** (`AllDescriptors.cs:10`) — the man's kinematics are owned by node 1. ⇒ ⭐ the product does what the design says (M-5: "by construction — no new code"); ⛔ "no `DeferredTakeOwnership` grant follows" does not hold.

**Why (iii) fails:** `kin_owner()` looks for `"transform"`, `"kinematic"` or `"position"` in each descriptor's JSON — `GET /entities/{id}/ownership` names descriptors only by NUMBER — so it falls back to `primaryOwnerId`, which is the creator (400) by design (the master descriptor stays with the creator).
**Fix (yours — your script):** pick the descriptor with `descriptorTypeId == 2` and read its owner (`ownerNodeId`, or `ownedByThisNode` on B). ⭐ Lean: that is enough; ⇒ nothing to decide about a possessed man — the design's answer stands (Muscle owns kinematics, the station drives him through the brain's frames).
