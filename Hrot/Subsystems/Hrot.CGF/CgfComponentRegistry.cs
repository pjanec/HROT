using Fdp.Core;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Map.Common;
using Hrot.SimHost;

namespace Hrot.CGF;

public static class CgfComponentRegistry
{
    public static void RegisterAll(EntityRepository world)
    {
        HrotSharedComponentRegistry.RegisterAll(world);

        CognitiveComponentRegistry.RegisterAll(world);
        // ⭐⭐ BEHAVIOUR-PRESERVING (2026-09-12, CE-259bf): the EQS trio + raycast events moved OUT of
        //   CognitiveComponentRegistry into the Perception role's own registry. CGF obtained them via
        //   the cognitive set before, so it calls the new one to keep its registered set IDENTICAL.
        // ⚠ Whether CGF actually NEEDS Perception is a separate question with its own evidence —
        //   ⛔ do not drop this line as "obvious cleanup" without measuring what CGF schedules.
        PerceptionRoleComponentRegistry.RegisterAll(world);
        // ⭐ Cross-role sets extracted 2026-09-12 from CognitiveComponentRegistry (CE-259bf slice 3a).
        //   ⚠ BOTH hosts call them, so each host's registered set is unchanged by the move.
        EmbarkationComponentRegistry.RegisterAll(world);
        BehaviorDiagnosticsComponentRegistry.RegisterAll(world);
        HierarchyComponentRegistry.RegisterAll(world);

        KinematicComponentRegistry.RegisterAll(world);
        CombatComponentRegistry.RegisterAll(world);
        // ⭐ CE-2121 — the body-stance set; the Brain writes StanceIntent (HoldProne) and reads StanceStatus.
        Hrot.MuscleCharacter.Animation.Stance.StanceComponentRegistry.RegisterAll(world);
        // ⭐ CE-3089 (G7) — weapon MOUNT children (mount ≥ 1) on the Brain, where ammo is spent and the weapon is chosen;
        //   registering it turns on CombatTkbTranslator's child branch. Local parts, never on the wire (Q79 F-6), not saved
        //   (CE-3045). ⛔ Not in the shared CombatComponentRegistry: SimHost resolves a shot from the TKB by index and needs
        //   no child. 📄 docs/DESIGN_Utility_AI_Demo_Scenarios.md §12 W1.
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
        world.RegisterComponent<ActiveSensorTracks>();

        PresentationComponentRegistry.RegisterAll(world);
        // UXI-23 S1: MapDisplayComponent moved to the shared map list (it lives in
        // Fdp.Presentation, which Hrot.Core cannot reference -- see MapPresentationRegistry).
        Hrot.Presentation.Map.MapPresentationRegistry.RegisterAll(world);
        RouteComponentRegistry.RegisterAll(world);
        MissionComponentRegistry.RegisterAll(world);
        ZoneComponentRegistry.RegisterAll(world);
        NavigationSolverComponentRegistry.RegisterAll(world);

        world.RegisterComponent<Hrot.CGF.Components.MissionAdapterState>();
        world.RegisterComponent<Hrot.CGF.Commander.CommanderSeat>();   // ⭐ CE-4676 — a commander whose orders come from a mind (a scenario field)
        world.RegisterComponent<Hrot.CGF.Commander.CommanderBrief>();   // ⭐ CE-4680 B-2 — the seated commander's mission (authoring-only)
        world.RegisterComponent<Hrot.CGF.Commander.PlaceNote>();        // ⭐ CE-4680 B-6 — a terrain note on a named place (authoring-only)
        world.RegisterComponent<Hrot.CGF.Orchestration.Handlers.EpisodeRemoval>();   // ⭐ CE-4746 B-3 (197) — a stopped course episode's pending removal, in the world so a restore carries it

        world.RegisterEvent<DamageAssessedEvent>();
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.ManDownedEvent>();   // ⭐ CE-3364 — the one kill authority, read by the scenario measures
        world.RegisterEvent<WeaponFireIntent>();
        world.RegisterEvent<SensorTrackStateEvent>();

        GenesisIntentRegistry.RegisterAll(world);
    }
}
