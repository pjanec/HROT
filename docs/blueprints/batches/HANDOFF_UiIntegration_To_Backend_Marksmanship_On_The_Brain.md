# HANDOFF — `unreal-ig` → `backend`: the marksmanship records and the pop-up state on the BRAIN node (CE-3519, CE-11088)

| | |
|---|---|
| **From** | the HROT-integration session (`unreal-ig`), 2026-12-03 |
| **For** | `backend` (owner of the marksmanship core: `AimedShot` B-3, `TargetMechanism` B-4, and CE-3519) |
| **Dispatched at** | `unreal-ig` @ `d98881327` + the commit adding this file |
| **User, verbatim** | *"It needs to work on the brain node And in the editor, in both cases, it should fulfill the simulation on one node, because only the muscle would be on different node if we use CGFX and SimHost cluster."* (gateway R-165, on [DD-039](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md) §6a) |
| **Why** | Unreal (through the gateway, which runs on the BRAIN: the editor, or CGF with SimHost as the muscle) draws every target hole from the `AimedShot` records and raises / lowers pop-ups from `TargetMechanism` (holes as state, R-164). In a CGF + SimHost cluster both are made on the muscle and never reach the brain |
| **Scope** | frozen at the dispatch sha; a later document that invalidates an item ⇒ STOP that item and report it |

| id | what | measured | ⭐ lean | accept |
|---|---|---|---|---|
| **CE-3519** *(your row, open)* | `AimedShot` reaches the brain | made by `AimedShotSystem` on SimHost (`CombatModule.cs:48`); no translator | your row's own lean: an egress / ingress pair sending a record ONCE when it CLOSES (with its trace); the brain makes a local copy entity | a CGF + SimHost run of `mk-grouping-25` and `mk-popup`: the brain holds the same records (count, `Target`, `Outcome`, `FaceX` / `FaceY`, `Zone`, `Score`, `Man`) as the all-in-one run |
| **CE-11088** | the pop-up STATE reaches the brain | `TargetMechanism` (component 12) is authored on the brain and changed by `TargetMechanismSystem` on SimHost (`CombatModule` PostSimulation, marksmanship §17); no translator ⇒ the brain's copy never goes down — ⚠ and the brain's AI then sees a lowered target, which `PhysicalPresence.IsLoweredPopUp` hides on the muscle only | replicate the changing fields (`Up`, `UpSince`, `Exposure`, `DownReason`) from the muscle (the owner of the change) to every node, sent on change | the same CGF + SimHost `mk-popup` run: the brain's `TargetMechanism` follows the muscle's within a frame, and the brain's `PhysicalPresence.IsHidden` agrees |

⭐ Nothing else is needed for Unreal: `HitMarks` already replicate, and the trainee stations already run on the brain (R-4310). Report the commits and the
cluster runs; the gateway reads the brain's own copies, so it changes nothing.
