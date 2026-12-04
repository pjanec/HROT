using System.Collections.Generic;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics.Systems;

namespace Hrot.SimHost.Modules
{
    /// <summary>
    /// Grouping for combat, perception, and physics systems that are present on all node roles.
    ///
    /// <para><b>Systems registered (in execution order):</b></para>
    /// <list type="number">
    ///   <item><b>Input phase</b> — <see cref="FireProcessingSystem"/>, <see cref="RaycastSolverSystem"/>, <see cref="HitResolutionSystem"/></item>
    ///   <item><b>Post-sim phase</b> — <see cref="BallisticsSystem"/> (and the rest of the round path), then the device lasers' <see cref="Fdp.Toolkit.Behavior.Devices.LaserSpotSystem"/></item>
    /// </list>
    ///
    /// <para>
    /// <see cref="Fdp.Toolkit.Behavior.Systems.HsmDamageBridgeSystem"/> was relocated
    /// to <see cref="Fdp.Toolkit.Behavior.Modules.CognitiveRuntimeModule"/> (PACK-M001)
    /// so it runs on the Brain tier where the root HSM slot (<c>O7c</c>-④) resides.
    /// </para>
    /// </summary>
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class CombatModule
    {
        /// <summary>Systems that run in the Input phase.</summary>
        public IReadOnlyList<IEcsModuleSystem> InputSystems { get; }

        /// <summary>Systems that run in the PostSimulation phase.</summary>
        public IReadOnlyList<IEcsModuleSystem> PostSimulationSystems { get; }

        public CombatModule()
        {
            InputSystems = new IEcsModuleSystem[]
            {
                // ⭐ WL-2 (DESIGN_Weapon_Layers §5c) — the weapon muscle slews turrets to their tasks, before a round is born.
                new WeaponTaskDispatcherSystem(),
                new FireProcessingSystem(),
                new RaycastSolverSystem(),
                new HitResolutionSystem(),
            };
            PostSimulationSystems = new IEcsModuleSystem[]
            {
                new CountermeasureSystem(),   // ⭐ CE-2188 (§3c) — flares / chaff: decoys thrown, homing rounds seduced, before they steer
                new GuidedRoundSystem(),   // ⭐ M4 (DESIGN_Missiles_And_Ammo §3) — steer the guided rounds, then sweep them
                new BallisticsSystem(),
                new CombatTraceSystem(),   // ⭐ CE-3117 — the recorded traces the map draws, after the systems that end a shot
                // ⛔ CE-3533 (marksmanship §26 D-1, S3) — AimedShotSystem is NOT here: the shot record is the brain's (the device's steadiness and aim trace live there); it joins the
                //   muscle's strike by the shot identity the strike echoes (dtMunitionDetonation RequestId / BurstIndex).
                // ⛔ CE-3533 (marksmanship §26 D-1, S2) — EngagementFigureSystem is NOT here: training logic runs on the brain (CgfLogicPack), which holds TraineeOf, the sight and Health.
                // ⛔ CE-3533 (marksmanship §26 D-1) — CourseSystem is NOT here: training logic runs on the brain (CgfLogicPack); the muscle only actuates the mechanism it is given.
                new TargetMechanismSystem(),   // ⭐ B-4 (CE-4802) — pop-up targets rise, fall when hit and time out (§17), after the record has read their state
                // ⭐ Simulated devices S1c (DESIGN_Simulated_Devices §3.8 LS-15) — every device laser's spot, synchronous, EVERY frame (paused ⇒ a Preview)
                new Fdp.Toolkit.Behavior.Devices.LaserSpotSystem(),
                // Simulated devices SD-S4 (DESIGN_Simulated_Devices sec 3.13b D-99) - a fire-control device's flight ends when its round is gone (after the systems that end a round)
                new Fdp.Toolkit.Behavior.Devices.GuidedFlightSystem(),
            };
        }
    }
}
