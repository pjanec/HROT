using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ Simulated devices SD-S4e (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-149 / D-150) - <c>RemoteOperated</c>, the brain of an UNCREWED weapon commanded by a control unit it is not mounted
    /// on (a free-standing remote weapon station, a launcher of a wire-guided box): the weapon is its OWN controller (<c>WeaponSystems.ControllerOf</c>, W-E), and its console is the device whose
    /// <see cref="ControlledEntities"/> names it (<see cref="ControlledBy"/>, the serial pre-pass index - D-147). While its console selects it (<see cref="FireControl.Selected"/>) it does what a possessed
    /// gunner's controller does with the same <see cref="FireControl"/> - literally the same routine (<c>OperatorControlBehavior.OperateWeaponWith</c>, the one weapon-order path): the sight LINE (or a locked
    /// target, led by the muscle) as the order, a SINGLE round / a BURST per new <c>LaunchSeq</c>, AUTO while <c>Trigger</c> is held; the muscle ranges, lays and fires. Unpaired, or another weapon selected, it
    /// HOLDS (the turret keeps its pose, no autonomous engagement while paired, D-149) and a press made meanwhile is never carried to it. A console that is OFF publishes no ready and a frozen lay, so the weapon
    /// stays where it was.
    /// <para>⭐ Parallel (R-4212): it writes only its own entity (its weapon channel, its turret's order); the console's <see cref="FireControl"/> is a declared tick-start read, the pairing a pre-pass index.</para>
    /// </summary>
    public static class RemoteOperatedBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RemoteOperatedParams { public byte Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RemoteOperatedBlackboard
        {
            public RemoteOperatedParams Control;
            public OperatorControlBehavior.ManualControlState ControlState;
        }

        [BehaviorResolver(BehaviorNames.RemoteOperated)]
        public static void Resolve(in NoParams authored, ref RemoteOperatedBlackboard block, EntityRepository world, Entity self) => block = default;

        // NOTE: offered to a weapon system only (Requires WeaponSystemParams); its console is the device that names it (ControlledEntities)
        [Behavior(BehaviorNames.RemoteOperated, Params = typeof(NoParams), Requires = new[] { typeof(WeaponSystemParams) },
                  Description = "Commanded by a control unit (a remote weapon station's console, a launcher box): lays and fires as the console says while it is selected, holds otherwise.")]
        [BTreeDefinition(BehaviorNames.RemoteOperated, Curated = true, Group = "Library/Orders", ParamsType = typeof(RemoteOperatedBlackboard))]
        public static BTreeBuilder<RemoteOperatedBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<RemoteOperatedBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Control, bb => bb.ControlState, Operate);

        /// <summary>Does <paramref name="weapon"/>'s console select it now? Its console is <see cref="FireControls.Of"/>; the slot <see cref="FireControl.Selected"/> names must be this weapon (0 B).</summary>
        public static bool CommandedNow(EntityRepository world, Entity weapon)
        {
            var console = FireControls.Of(world, weapon);
            return !console.IsNull && ControlledBy.SlotOf(world, console, world.GetComponentRO<FireControl>(console).Selected) == weapon;
        }

        /// <summary>One tick (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Operate(ref RemoteOperatedParams p, ref OperatorControlBehavior.ManualControlState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<Fdp.Toolkit.Behavior.Components.WeaponChannel>(self)) return NodeStatus.Running;
            if (CommandedNow(world, self)) OperatorControlBehavior.OperateWeaponWith(world, self, ref ws, 0u, new OperatorInput { Mount = 0 });
            else OperatorControlBehavior.HoldWeapon(world, self, ref ws);
            return NodeStatus.Running;
        }
    }
}
