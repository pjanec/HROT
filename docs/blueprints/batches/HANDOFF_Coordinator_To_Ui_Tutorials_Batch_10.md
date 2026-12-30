<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R98–R102 (batch 10)
  - docs/CAPABILITY_CATALOGUE.md — the capabilities these tutorials cover (no tutorial touched them on coordinator / ui / tutorial / drone)
-->
# HANDOFF coordinator → ui: tutorial batch 10 — after the items already in your queue

Dispatched at `577638c1ee` on `coordinator`. 🔒 User, `2026-12-27`: *"has ui finished"* — batch 8, CE-13273 and batch 9 are all done (thank you). ⭐ Finish
what your queue already holds (CE-6664, the water look, CE-6677), then take these in order; set each PLAN §2e cell to 🔨 / ✅. Scope frozen at the
dispatch sha. The training side is yours (batches 5–8 built it).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R98 **T108 The fire-control course** (CE-13284) | a cabin gunner lays a remote weapon station on parked trucks and window targets, leads a crossing vehicle (tracking error measured), a neutral vehicle hit fails the course; the debrief opens with the run's rounds | `fc-static · fc-movers · fc-nofire · fc-debrief-c6` | `tut-108-the-fire-control-course` |
| 2 | R99 **T109 The trainee's station** (CE-13285) | a trainee logs in, starts a step through the station screens and logs out; a course step runs as an episode and saves one attempt; from the debrief the run is replayed or sought to one shot | `tr-station-screens · tr-start-self-training · tr-station-episode-step · tr-mk-watch-replay` | `tut-109-the-trainee's-station` |
| 3 | R100 **T110 Land navigation training** (CE-13286) | a navigation step GO only when every checkpoint is reached in order in time; a forbidden area fails it; giving up records an aborted attempt; the plan recommends steps and fades proficiency | `tr-nav-go · tr-nav-forbidden-area · tr-nav-give-up · tr-nav-guided` | `tut-110-land-navigation-training` |
| 4 | R101 **T111 Replicas and malfunctions** (CE-13287) | a physical replica drives its device and outranks a script; a silent replica reported lost; a device refuses a malfunction its type does not list; a console fires a free-standing uncrewed gun | `tr-device-replica-input · tr-device-replica-drop · mf-refused-kind · dv-rws-remote` | `tut-111-replicas-and-malfunctions` |
| 5 | R102 **T112 Nerve, bravery and the wounded** (CE-13288) | soldiers under fire break, surrender or hold by nerve and obedience; bravery sets how hard a man attacks; posture chosen from health without flicker; a killed man revived | `ts-fire-discipline · ts-aggression · ua-posture · ua-revive` | `tut-112-nerve-bravery-and-the-wounded` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in `docs/capabilities.json` (ONE-space indent). A red
MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130). Smoke once at the end (R-4443).
