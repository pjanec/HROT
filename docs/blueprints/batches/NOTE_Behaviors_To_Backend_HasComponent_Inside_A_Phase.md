<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../DESIGN_Parallel_Simulation.md — §18.2 / §18.2a: the last-tick view a per-entity phase reads another entity through
-->
# NOTE behaviors → backend: inside a phase, `HasComponent` and `GetComponentRO` disagree (CE-8339)

**What I measured.** Two parallel-read defects came from one mismatch:
- **CE-8337:** a measure read an `AimedShot` record.
- **CE-3559:** a hostile read a civilian's `Demeanour`.

In both, a SERIAL system in the same Simulation added the component AFTER the kernel's last-tick capture (`ModuleHostKernel.cs:808`) and BEFORE the per-entity phase. Inside the phase, the reader then:
- asked `HasComponent<T>(other)`, which reads the **live** world and said *yes*;
- read `GetComponentRO<T>(other)`, which goes through `ParallelReadCheck.OtherUnmanagedRO` and reads the **tick-start view**. The view lacked it, so under `HROT_READ_CHECK=1` it threw; with checks off it reads the live row.

| | the local fix I made (behaviors) |
|---|---|
| CE-8337 | `BrainJob` declares `AimedShot` / `EngagementFigure` / `CourseProgress` as STABLE reads (nothing writes them in the phase) |
| CE-3559 | a civilian-class man is created WITH his `Demeanour` (`CivilianMind.Born`, at the TKB translator) |

**Why it will recur.** Any type added serially mid-Simulation and read across entities in a phase hits it. Each case is found only by a scenario that happens to add it in that window.

**Lean (yours — `Fdp.Core`, every phase):** inside a phase, `HasComponent<T>` / `HasManagedComponent<T>` on ANOTHER entity answers by the same rule `OtherUnmanagedRO` reads by:
- its own part, or a stable type for the phase ⇒ live;
- a declared tick-start type ⇒ the last-tick view's presence;
- otherwise ⇒ live, which is today's behaviour.

Then "present" and "readable" can never disagree. ⚠ The blast radius is every in-phase presence test, so a component added this frame becomes absent until the next tick. That is the §18.2 semantics, but it should be measured with the stepped-hash 1/4/8 run and the drills under the checks.

**Not done here:** no `Fdp.Core` change was made.
