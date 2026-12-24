using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;

namespace Fdp.Toolkit.Navigation.Executors
{
    /// <summary>
    /// ⭐ <c>CE-16000</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e B) — the params of <see cref="NavigationConstants.ActionIdMoveAboard"/>: walk to a place IN a vehicle's own frame
    /// (x forward, y left, z up). <c>MoveToParams</c> is at its 32-byte limit, so this action has its own, as the door approach does.
    /// </summary>
    public struct MoveAboardParams
    {
        /// <summary>The place, in the vehicle's frame (metres).</summary>
        public Vector3 Local;
        /// <summary>The vehicle's network id.</summary>
        public int VehicleNetworkId;
        public float Speed;
        public float ArrivalRadius;
        /// <summary>The navmesh layers to plan on; 0 ⇒ the man's own.</summary>
        public uint LayerMask;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-16000</c> (§11e B; the <see cref="ApproachDoorExecutor"/> precedent, Q94 C) — a move whose goal RIDES A VEHICLE: a path-to-point intent whose
    /// <see cref="NavigationIntent.RouteEntityId"/> names the vehicle and whose <see cref="NavigationIntent.FinalDestination"/> is the place in ITS frame (no new wire field). The motion side
    /// resolves it (<see cref="NavigationDestination"/>), so a man ordered to the aft deck of a boat at 8 m/s walks to the aft deck, not to where it was when the order was given. Status and stop are
    /// exactly a <see cref="MoveToExecutor"/>'s (one implementation, delegated).
    /// </summary>
    public sealed class MoveAboardExecutor : IActionExecutor<LocomotionChannel>
    {
        private readonly MoveToExecutor _move = new();

        public unsafe void OnEnter(Entity entity, ref LocomotionChannel channel, EntityRepository world)
        {
            MoveAboardParams p;
            fixed (byte* src = channel.Params)
                p = *(MoveAboardParams*)src;
            MoveToExecutor.WriteIntent(world, entity, new MoveToParams { Destination = p.Local, Speed = p.Speed, ArrivalRadius = p.ArrivalRadius, LayerMask = p.LayerMask });
            var intent = world.GetComponent<NavigationIntent>(entity);
            intent.RouteEntityId = p.VehicleNetworkId;
            intent.MaySwim = 0;   // ⭐ CE-3824 — a place on a vehicle is never in the water (its point is FRAME-local: MaySwimOf must not read it as a world point)
            world.SetComponent(entity, intent);
            channel.Status = NodeStatus.Running;
        }

        public void Execute(Entity entity, ref LocomotionChannel channel, EntityRepository world, float dt)
            => _move.Execute(entity, ref channel, world, dt);

        public void OnExit(Entity entity, ref LocomotionChannel channel, EntityRepository world)
            => _move.OnExit(entity, ref channel, world);
    }
}
