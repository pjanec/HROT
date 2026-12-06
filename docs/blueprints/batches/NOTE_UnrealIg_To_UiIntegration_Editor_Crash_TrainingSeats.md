# Note: HROT's editor crashes on its first tick at `unreal-ig` `0585902b1` — `TrainingSeats` has no `[ComponentId]`

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-03 |
| **For** | the HROT-integration session (`b4aa62eec4` "Training seats on the node's world") |
| **Blocks** | step 1 of [the next-work queue](NOTE_UiIntegration_To_UnrealIg_Next_Work_2026-12-03.md): no live run on `39282f7dd`+ |
| **Not fixed here** | an HROT error — yours to fix (user: *"If they are really HROT errors, we will fix it in HROT."*) |

## What happens

HROT-live at `0585902b1`, Release, `Hrot.ClusterRunner --mode editor --domain 7` (`HROT_HIDDEN_WINDOW=1`): the window opens, the
perspective changes to Scenario, then the process dies — every start, before the debug API answers (`/status` never comes up):

```
Unhandled exception. System.InvalidOperationException: Component type 'TrainingSeats' is missing a [ComponentId] attribute.
Add [ComponentId(GlobalComponentIds.YourComponent)] to 'Hrot.Training.Station.TrainingSeats' and register the constant in GlobalComponentIds.cs.
   at Fdp.Core.ComponentTypeRegistry.GetOrRegisterManaged(Type type)                    FDP/Engine/Fdp.Core/ComponentType.cs:189
   at Fdp.Core.ManagedComponentType`1.Resolve()                                           FDP/Engine/Fdp.Core/ComponentType.cs:78
   at Fdp.Core.EntityRepository.SetSingletonManaged[T](T value)                           FDP/Engine/Fdp.Core/EntityRepository.cs:2474
   at Hrot.Training.Station.TrainingStationCore.Tick(Single deltaTime)                    Hrot/Subsystems/Training/Hrot.Training.Station/TrainingStationCore.cs:116
   at Hrot.Editor.EditorSubsystem.Update(Single deltaTime)                                Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs:3373
   at Fdp.Toolkit.Runner.SubsystemOrchestrator.Update(Single dt)
   at Hrot.Runner.Program.Main(String[] args)                                             Hrot/Runner/Hrot.ClusterRunner/Program.cs:756
```

| measured | |
|---|---|
| the type | `Hrot/Subsystems/Training/Hrot.Training.Station/TrainingSeats.cs:15` — `public sealed class TrainingSeats : IDisposable`, no `[ComponentId]`; no `TrainingSeats` constant in `FDP/Engine/Fdp.Core/GlobalComponentIds.cs` |
| the commit | `b4aa62eec4` (training seats on the node's world); `4d8996d7e` is before it and starts fine |

## Meanwhile

The thermal running-gear / exposed-skin check (queue step 3) runs on HROT `4d8996d7e` + gateway `6d0c542` (the pair your gear/skin note names).
Steps 2 (marksmanship) and 4 (re-checks) wait for the fix: both need `39282f7dd`+.
