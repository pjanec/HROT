# HANDOFF — `unreal-ig` → `backend`: the marksmanship records and the pop-up state on the BRAIN node (CE-3519, CE-11088)

| | |
|---|---|
| **From** | the HROT-integration session (`unreal-ig`), 2026-12-03 |
| **For** | `backend` (owner of the marksmanship core: `AimedShot` B-3, `TargetMechanism` B-4, and CE-3519) |
| **Dispatched at** | `unreal-ig` @ `f4feb5a03` + the commit adding this revision. ⚠ **RE-DISPATCHED (rule 1a)**: the first version (`644bff496`) was not yet in `backend` (`git merge-base --is-ancestor 644bff496 origin/backend` ⇒ no), so this revision replaces it — it adds the design basis per item, the scenarios, the precedent and the gates; the two items are unchanged |
| **User, verbatim** | *"It needs to work on the brain node And in the editor, in both cases, it should fulfill the simulation on one node, because only the muscle would be on different node if we use CGFX and SimHost cluster."* (gateway R-165) · *"Holes as state. If the HROT remembers them as state, we need to publish them as state to the Unreal."* (gateway R-164) · *"Write a handoff for the backend."* |
| **Scope** | ⭐ frozen at the dispatch sha; documents that change after it are FYI only. A later document that invalidates an item ⇒ STOP that item and report it — never adapt silently |

## 1. Why

Instructor-led marksmanship is ordinary multiplayer: every trainee has his own Unreal as IG and controls, through the SimNetGateway, which runs on the
**BRAIN** — the editor (all-in-one) or CGF with SimHost as the muscle. The gateway is built
([DD-039](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md), gateway `3becbd2`)
and works on the editor and `--mode all`. It reads two things on the brain that, in a CGF + SimHost cluster, exist only on SimHost:

| the gateway publishes | from | on a CGF + SimHost cluster today |
|---|---|---|
| `TargetHoles` — every hole in a target, as state | the `AimedShot` records (on-face hits, by `Target`) | ⛔ made by `AimedShotSystem` on SimHost (`CombatModule.cs:48`); no translator |
| `TargetState` — a pop-up's up / down | `TargetMechanism` (component 12) | ⛔ authored on the brain, changed by `TargetMechanismSystem` on SimHost (combat module PostSimulation); no translator — the brain's copy never goes down |
| `HitMarks` — marks on bodies | `HitMarks` | ✅ already replicated (`dtHitMarks`) — the precedent below |
| trainee seats | `TrainingSeats` / `TrainingFlow` | ✅ on the brain (R-4310; published on the world by `b4aa62eec`) |

⚠ The second gap is HROT's own as well: on the brain, `PhysicalPresence.IsLoweredPopUp` sees a pop-up that SimHost has lowered as UP, so the brain's AI
perception and EQS treat a lowered target as present.

## 2. The items

| id | what | design basis | ⭐ lean | accept |
|---|---|---|---|---|
| **CE-3519** *(your row, open)* | `AimedShot` reaches the brain | marksmanship [§16 B3-1 / B3-7](../../designs/training/DESIGN_Marksmanship_Training.md) (T-83: "the cluster tier is later and must carry the trace window with the shot"), §24 (the records outlive the course); data-and-rules [§18.3](../../designs/training/DESIGN_Training_Data_And_Rules.md) TDR-8 ("the first feature that runs one of them on ANOTHER node must build the translators it needs — with `AimedShot`") | your row's own lean: an egress / ingress pair that sends a record ONCE when it CLOSES (with its trace and the §24 copied mark), and the brain makes a local copy entity; the record's `Target`, `Man`, `Shooter`, `Device`, `Round` travel as network ids and resolve to the brain's entities (`Round` may be gone: 0) | a CGF + SimHost run of `mk-grouping-25` and `mk-popup`: the brain holds the same closed records as the all-in-one run (count, `Target`, `Outcome`, `FaceX` / `FaceY`, `Zone`, `Score`, `Man`, `FiredAt`); the brain's evaluation (`MarksmanshipEvidence`) gives the same indicators |
| **CE-11088** | the pop-up STATE reaches the brain | marksmanship [§17 B4-1 … B4-3](../../designs/training/DESIGN_Marksmanship_Training.md) (the schedule authored on the target, the system raises / lowers, a lowered pop-up is hidden from every hit and every look) | replicate the CHANGING fields (`Up`, `UpSince`, `Exposure`, `DownReason`, `Origin`) from the node that runs `TargetMechanismSystem` to every node, sent on change; the authored schedule (`Rise`, `Hold`, `Count`, `FallsWhenHit`) stays scenario data | the same `mk-popup` run on CGF + SimHost: the brain's `TargetMechanism` follows SimHost's within a frame, and the brain's `PhysicalPresence.IsLoweredPopUp` agrees with SimHost's at every exposure |

**The precedent to copy:** `HitMarks` — an unmanaged component written on the muscle and replicated to every node: `EntityHitMarksEgressTranslator`
(`Hrot/Network/Hrot.Network.NED/Replication/Map/EntityBodyPartTranslators.cs:89-104`), its descriptor `dtHitMarks` (`AllDescriptors.cs`) and its
ownership group (`HrotOwnershipGroups.cs`, `NedOwnershipGroupBinding.cs`).

**The harness to prove it:** `scripts/tr-cgf-self-training.py` — the two-process run (`--mode orchestrator,cgf` + `--mode simhost --headless`) that proved
self-training on the CGF brain (trainee §19a.6 C-3).

## 3. The scenarios (R-4277)

| scenario | expect rows to add / keep |
|---|---|
| `mk-popup` | unchanged on the editor; ⭐ NEW cluster run (CGF + SimHost): the brain's records and pop-up state equal the editor run's (the rows above) |
| `mk-grouping-25` | unchanged on the editor; ⭐ NEW cluster run: the brain's 15 records and the group size equal the editor run's |
| `mk-popup-review`, `mk-face-zones`, `mk-field-fire`, `mk-qualification` | unchanged (a regression on the editor) |

## 4. Rules that apply

- ⭐ R-157 / ruling 9: ONE writer of each record — the brain's copy is a COPY, never a second `AimedShotSystem`; the brain never runs `TargetMechanismSystem`.
- ⭐ parallel rules (CLAUDE.md "behaviour code runs in parallel"): an ingress that creates the brain's copy runs serially, never inside a parallel phase.
- ⭐ new components: the record and the mechanism are unmanaged (already) — keep them so.
- ⭐ **fold the as-built into the owning designs**: marksmanship §16 (CE-3519: how a record reaches another node) and §17 (CE-11088), and data-and-rules §18.3's table (`AimedShot`, `TargetMechanism` replicated ✓).

## 5. Gates — report per the gate-report contract (CLAUDE.md, rule 8)

One row per gate with the verbatim command, the counts and the delta; the `--no-build` column; every red named and proved pre-existing at the base sha;
the tree clean after each run; `tracker-counts.py --check` and the ids allocated; and ⭐ **row 8: the INTEGRATION run** — the two-process CGF + SimHost runs
above. If they cannot gate, that is a finding with its evidence, not a silent omission.

⭐ Report the commits and the cluster runs in a NOTE to `unreal-ig`; the gateway reads the brain's own copies, so nothing changes on its side.
