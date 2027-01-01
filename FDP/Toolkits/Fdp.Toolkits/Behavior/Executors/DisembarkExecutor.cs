using Fdp.Core;
using Fbt;
using Fdp.Toolkit.Behavior.Components;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Behavior.Executors
{
    /// <summary>
    /// ⭐ Airborne insertion H-1 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §6.5 D-18) — written into
    /// <see cref="InteractionChannel.Params"/> by the <c>Disembark</c> node: how the passenger leaves (zero = step out beside the hull),
    /// by which rope or door, and a jumper's landing point (zero = none). <see cref="DisembarkExecutor"/> copies it into the command.
    /// </summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct DisembarkParams
    {
        public Fdp.Toolkit.Motion.ExitKind Exit;
        public byte AnchorIndex;
        public System.Numerics.Vector3 Landing;
    }

    /// <summary>
    /// ⭐ <c>CE-1056</c> I-2d — the PASSENGER's <c>Disembark</c> interaction action (<see cref="BehaviorConstants.ActionIdDisembark"/>):
    /// RAISES <see cref="Events.DisembarkEntityCommand"/> once (the vehicle its own <see cref="IsEmbarkedTag"/> names) and waits for the
    /// answer — the tag gone. The vehicle's owner (<c>EmbarkationSystem</c>, through <see cref="Embarkation.Disembark"/>) stands it beside
    /// the hull at its seat (CE-321) and gives back its capabilities. Not aboard ⇒ <c>Success</c> at once; no answer within
    /// <see cref="ResultTimeoutSeconds"/> ⇒ <c>Failure</c>. 📄 docs/DESIGN_Entity_Interactions.md §7.3.
    /// <para>⭐ It runs aboard: boarding strips only CanMove / CanShoot, never CanInteract (<see cref="Embarkation.StrippedAboard"/>).</para>
    /// </summary>
    public class DisembarkExecutor : IActionExecutor<InteractionChannel>
    {
        /// <summary>How long the passenger waits for the owner's answer after raising the command (s).</summary>
        public const float ResultTimeoutSeconds = 5f;

        /// <summary>⭐ <c>CE-13447</c> DB-20 — how long he waits for a vehicle that still drives to stop (s) before his order fails.</summary>
        public const float StopTimeoutSeconds = 15f;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct DisembarkState
        {
            public float SinceSent;
            public byte Sent;
            public float Limit;   // ⭐ CE-3746 — the timeout plus his ramp's lowering time (the owner holds him until it is down)
        }

        /// <inheritdoc/>
        public unsafe void OnEnter(Entity entity, ref InteractionChannel channel, EntityRepository world)
        {
            fixed (byte* p = channel.State) *(DisembarkState*)p = default;
            channel.Status = NodeStatus.Running;
        }

        /// <inheritdoc/>
        public unsafe void Execute(Entity entity, ref InteractionChannel channel, EntityRepository world, float dt)
        {
            if (!world.HasComponent<IsEmbarkedTag>(entity)) { channel.Status = NodeStatus.Success; return; }
            DisembarkState s;
            fixed (byte* p = channel.State) s = *(DisembarkState*)p;
            var vehicle = world.GetComponentRO<IsEmbarkedTag>(entity).VehicleEntity;
            // ⭐⭐ CE-13447 (Vehicle Appearance §6h.3 DB-20) — it drives: he sits and waits for it to stop, and asks then (again, when the owner said no because it had not yet)
            if (Unsafe.As<byte, DisembarkParams>(ref channel.Params[0]).Exit == Fdp.Toolkit.Motion.ExitKind.StepOut && BoardingDoors.WaitsForStop(world, entity, vehicle, Embarkation.SlotOf(world, entity, vehicle)))
            {
                if (s.Sent != 0) { s.Sent = 0; s.SinceSent = 0f; }
                channel.Status = (s.SinceSent += dt) > StopTimeoutSeconds ? NodeStatus.Failure : NodeStatus.Running;
                fixed (byte* p = channel.State) *(DisembarkState*)p = s;
                return;
            }
            if (s.Sent == 0)
            {
                DisembarkParams how;
                fixed (byte* p = channel.Params) how = *(DisembarkParams*)p;
                world.Bus.Publish(new Events.DisembarkEntityCommand
                {
                    Passenger = entity, Vehicle = world.GetComponentRO<IsEmbarkedTag>(entity).VehicleEntity,
                    Exit = how.Exit, AnchorIndex = how.AnchorIndex, Target = how.Landing,   // ⭐ H-1 (D-18)
                });
                s.Sent = 1;
                s.SinceSent = 0f;
                s.Limit = ResultTimeoutSeconds + RampSeconds(world, entity);
                channel.Status = NodeStatus.Running;
            }
            else
            {
                if (BoardingDoors.InUse(world, world.GetComponentRO<IsEmbarkedTag>(entity).VehicleEntity, entity)) s.SinceSent = 0f;   // ⭐ CE-13409 — his turn at the door comes
                channel.Status = (s.SinceSent += dt) > s.Limit ? NodeStatus.Failure : NodeStatus.Running;
            }
            fixed (byte* p = channel.State) *(DisembarkState*)p = s;
        }

        /// <summary>⭐ CE-3746 — how long the ramp serving his seat takes to come down (0 when none): the owner holds his dismount until it has.</summary>
        private static float RampSeconds(EntityRepository world, Entity man)
        {
            var vehicle = world.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity;
            int seat = Embarkation.SlotOf(world, man, vehicle);
            return seat >= 0 && VehicleOpeningsCatalog.RampServing(world, vehicle, seat, out _, out var ramp)
                ? ramp.OpenSeconds + Systems.EmbarkationSystem.RampPaceSeconds * world.GetComponentRO<PassengerBuffer>(vehicle).Count : 0f;   // ⭐ CE-13421 — and everybody before him over it
        }

        /// <inheritdoc/>
        public void OnExit(Entity entity, ref InteractionChannel channel, EntityRepository world) { }
    }
}
