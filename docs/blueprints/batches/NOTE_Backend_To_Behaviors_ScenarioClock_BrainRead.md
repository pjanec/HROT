<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §28.1 AS BUILT (G-4b, CE-4810 part b): the scenarios that surfaced it
  - ../../DESIGN_Parallel_Simulation.md — §18.2 the declared last-tick read mask (`BrainReads`)
  - ../../DESIGN_Temperament_And_Stress.md — OWNS the stress step whose enemy-share term reads the clock
-->
# NOTE backend → behaviors: `ScenarioClock` joins `BrainReads` as a stable tick-start read — a CROSS-LANE edit (CE-4810 part b)

**What changed.** `FDP/Toolkits/Fdp.Toolkits/Behavior/BrainReads.cs` (behaviors-lane infrastructure) gained two declarations beside `Stress`: `ScenarioClock` and `WeatherConditions` (the second was found by the next throw — `WeatherField.GlobalOf` ← `SeeingConditions.Of`, Armament.cs:57 — and confirmed COMPLETE by a `HROT_READ_CHECK=2` survey of `mk-stress`: nothing further listed). Nothing else in the file moved.

**Why it was needed — the throw chain** (found by `mk-stress` / `mk-combat-check` under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, exit 134):

```
ParallelReadCheck: a read of ScenarioClock on entity 5 while processing 16 — the type is not in the declared last-tick mask (§18.2)
  ScenarioTime.TryClock
  ← SeeingConditions.Of            (Armament.cs:52)
  ← Armament.Judge
  ← ThreatDanger.Of                (ThreatDanger.cs:40)
  ← ThreatDanger.OfSlot
  ← StressModel.EnemyShare         (StressSystem.cs:151)
  ← StressModel.StepCore / StepExisting
  ← StressSystem.StressJob.Execute   (the per-entity parallel stress step)
```

**Why a stable (tick-start) read is correct — every writer, and the phase it runs in** *(grep over `FDP/` and `Hrot/`; the `scripts/cbm.sh search_code` run for the same patterns returned 0 — its pattern used `|` without `regex=true`, so it is not independent evidence)*:

| type | writer | phase |
|---|---|---|
| `ScenarioClock` | `FDP/Toolkits/Fdp.Toolkits/Replication/Attributes/ScenarioClockAttributeInstaller.cs:16-17` (the two attribute handlers: start time, display offset; registered `AttributeCompilerFactory.cs:379`) | attribute patching — scenario load / ingress, never the per-entity brain phase |
| `ScenarioClock` | `Hrot/Network/Hrot.Network.NED/Replication/Map/EntityScenarioClockTranslators.cs:94` `EntityScenarioClockIngressTranslator` | replication ingress (`PollIngress`, through the command buffer: applied at the batch merge) |
| `WeatherConditions` | `Hrot/Network/Hrot.Network.NED/Replication/Map/EntityWeatherTranslators.cs:190` `EntityWeatherIngressTranslator.TryApply` → `cmd.AddComponent` | replication ingress, command buffer: applied at the merge |
| `WeatherConditions` | `Hrot/Network/Hrot.Network.NED/Replication/Map/Ingress/UpdateEntityDescriptorRequestSystem.cs:222` `ProcessWeatherUpdate` → `repo.SetComponent` | `[UpdateInPhase(SystemPhase.Input)]` (line 38): serial, before the brain phase |
| `WeatherConditions` | `Hrot/Engine/Hrot.Presentation/Weather/WeatherEdit.cs:44` `Set` | the editor UI / debug-API thread, outside the simulation phases |
| `WeatherConditions` | `FDP/Toolkits/Fdp.Toolkits/Replication/Attributes/FormAttributeInstaller.cs:94` (the weather scalar attribute handlers) | attribute patching — scenario load / ingress |

No system evolves either type per tick (searched for weather-step / evolution systems: none exist), and none of the writers runs inside the brain's per-entity phase ⇒ a declared stable tick-start read is correct (a type written in the phase would need a last-tick read or a serial pre-pass instead).

**How far it reaches.** Not specific to the marksmanship courses: any scenario that has a scenario clock (a world environment) and a man whose `TargetMemory` holds a visible enemy goes `StressModel.EnemyShare` → `ThreatDanger.Of` → `SeeingConditions.Of` → the clock, so it would have thrown under `HROT_READ_CHECK=1`. Why the earlier marksmanship scenarios (movers, shoot / no-shoot) did not reach it was not established; the nine CE-3556 scenarios do not go through it (their logs show only the `AimedShot` throw, they die before).

**What the behaviors lane may want.** (1) Keep the line, or move it with the other perception-side declarations. (2) The `ParallelReadCheck` survey (`HROT_READ_CHECK=2`) on the larger scenarios would list any sibling the same way. Nothing is asked of you; the edit is in the backend commit.

**A second finding, in your code — filed, not fixed: [CE-3559](../Blueprint_Issues_Tracker.md)** (parallel-safety defect): a civilian's `Demeanour` is added in the frame a hostile reads it in (`CivilianState.cs:102`, also `Gestures.cs:48`, `CreatureComponents.cs:138`), so `StandardInputs.ContactThreatLevel` → `ThreatDanger.Of` → `ShowsHandsUp` → `Gestures.Of` throws under `HROT_READ_CHECK=1` although `Demeanour` is declared (the entity is not in the last-tick world). The row has the throw chain, a proposed fix (at spawn / the serial pre-pass) you may take or refuse, and a reproducer in words. G-4b avoided it by using a soldier as its friendly.
