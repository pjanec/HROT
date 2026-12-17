<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Backend_Modern_Front_MF1.md — the running batch; this steer adds to B-3 only
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — behaviors' H-2 / H-3, which read what B-3 publishes
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-8 / DA-J: the FightingPosition
-->
# STEER coordinator → backend — MF-1 B-3: the hole reaches the brain through the muscle (R-4405)

**For the running MF-1 batch** (started at `02792ed11f`). It ADDS to **B-3** only; B-1, B-2 and B-2a are unchanged. It does not withdraw anything.
If you have already designed B-3 differently, keep what is built and reconcile it to this in the design; report the difference.

🔒 User, `2026-12-17`: *"in cluster mode, where behavior is not running on the same process as the sim host, which knows the terrain, the brain doesn't
know. The brain needs to ask using EQS query or something. Brain doesn't have access to the holes. It has the terrain loaded, but only for showing the
3D map. It should not query it."* ⇒ R-4405, which applies R-2037 ("the brain never reads world geometry") to the fighting position.

| B-3 must also | why |
|---|---|
| ⭐ **write the occupant's state on the MAN, on the muscle, replicated** — "in fighting position P, its lip faces X, its depth D" (an unmanaged component, CLAUDE.md "NEW COMPONENTS") | behaviors' H-2 (low in the hole) and H-3 (stay down under a drone) read it on CGF; ⛔ they may not read the earthwork, the terrain or `ICoverProvider` |
| ⭐ **make fighting positions an EQS source** — a brain can ask "the nearest free hole / trench bay within R" and get it back from the SimHost solver | H-3's man in the open, and later MF-3 / MF-6 (holes, trench bays, dispersed posts), find holes only this way. ⭐ Extend the existing EQS generators; ⛔ no second query path |
| ⭐ **prove both across processes** — the cluster EQS rail precedent is `EqsDistributedTests.CE3249_AWorldSurvey_AcrossHosts_TheSolverAnswersTheBrain` | in the single-process editor the brain could "see" the terrain by accident; only the split shows it does not |

⭐ B-1, B-2 and B-2a are already muscle-side (`CarKinematicsSystem` on SimHost) and need nothing from this steer.
⚠ The existing brain-side terrain reads stay tracked where they are (CE-2286 behaviors, CE-2287 backend); this steer does not widen them into MF-1.
