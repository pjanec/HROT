using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Look;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13328</c> (MD-1; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1, §20.1a) — <c>TreatCasualty</c>, THE ONE
    /// TREATMENT STEP: to the casualty's side facing him · <see cref="StanceId.Crouched"/> + <see cref="GestureKind.Treating"/> for the treatment
    /// time (Unreal picks a kneel-and-treat clip per medic) · then STABILISE him · gesture cleared.
    ///
    /// <para>⭐ <b>Two users, never two steps</b> (§20.1): the civil medic's <c>MedicalResponse</c> (CE-13329) and the squad medic's
    /// <c>CasualtyCare</c>, which treats BEFORE it carries.</para>
    ///
    /// <para>⛔⛔ <b>Stabilising is NOT healing.</b> The man stays Incapacitated and still needs a stretcher — he simply stops bleeding toward
    /// death (<c>BleedOutSystem</c> honours <see cref="EffectState.Stabilised"/>). ⛔ <see cref="CombatLife.Revive"/> is the heal, and it is a
    /// different verb for a different purpose. 📌 If treatment healed, nothing would be left for MD-4's stretcher to carry.</para>
    ///
    /// <para>⭐ <b>The write is a FOLLOW-UP</b>: the casualty is ANOTHER entity, so inside the parallel brain phase the stabilise is queued on the
    /// batch (<c>BatchContext.Later</c>) and played serially — the parallel rule, the <c>ReturnToBase</c> rearm precedent.</para>
    /// </summary>
    public static class TreatCasualtyNodes
    {
        /// <summary>How long a medic kneels over a casualty before he is stabilised (s); 0 keeps this default.</summary>
        public const float DefaultTreatSeconds = 12f;

        /// <summary>How near the casualty the medic must be to begin (m).</summary>
        public const float ReachMetres = 1.6f;

        /// <summary>His walk to the casualty (m/s).</summary>
        public const float ApproachSpeed = 2.5f;

        /// <summary>⭐ <c>CE-13328</c> (MD-3) — what a tree binds: whom to treat and for how long. <see cref="Seconds"/> 0 ⇒ no treatment,
        /// and <see cref="TreatStep"/> succeeds at once, so a carry that asks for none is exactly what it was.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct TreatParams
        {
            public Entity Casualty;
            public float Seconds;
        }

        /// <summary>
        /// ⭐ <c>CE-13328</c> (MD-3) — the BTree action: <see cref="Treat"/> on the params' casualty, or Success at once when the order asks
        /// for no treatment. ⛔ Failure (nobody to treat, or he is dead) is also Success here: the carry must go on — a medic who finds a body
        /// still brings it in, he simply does not kneel.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus TreatStep(ref TreatParams p, ref TreatState ws, Entity self, EntityRepository world)
        {
            if (p.Seconds <= 0f || p.Casualty.IsNull) return NodeStatus.Success;
            var status = Treat(world, self, p.Casualty, p.Seconds, ref ws);
            return status == NodeStatus.Failure ? NodeStatus.Success : status;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TreatState
        {
            /// <summary>The casualty being treated (0 = none yet).</summary>
            public long CasualtyPacked;
            /// <summary>When the kneeling began; valid while <see cref="Kneeling"/> is 1.</summary>
            public SimInstant Since;
            /// <summary>1 once he is down beside the casualty with the gesture on.</summary>
            public byte Kneeling;
            /// <summary>1 once the stabilise has been asked for — ⛔ asked ONCE, never every tick.</summary>
            public byte Asked;
        }

        /// <summary>
        /// One tick of the treatment. <see cref="NodeStatus.Success"/> once the casualty is stabilised; <see cref="NodeStatus.Failure"/> when
        /// there is nobody to treat or he is dead; otherwise Running.
        /// </summary>
        public static NodeStatus Treat(EntityRepository world, Entity self, Entity casualty, float treatSeconds, ref TreatState ws)
        {
            if (!world.IsAlive(casualty) || !world.HasComponent<SimTransform>(casualty) || !world.HasComponent<SimTransform>(self))
                return NodeStatus.Failure;
            // ⛔ the dead are passed by (the scenario's realism row): a medic never kneels over a body
            if (world.HasComponent<Health>(casualty))
            {
                ref readonly var hp = ref world.GetComponentRO<Health>(casualty);
                if (Injury.StateOf(world, casualty, in hp) == InjuryState.Dead) return NodeStatus.Failure;
            }
            if (ws.CasualtyPacked != (long)casualty.PackedValue) ws = new TreatState { CasualtyPacked = (long)casualty.PackedValue };

            var him = world.GetComponentRO<SimTransform>(casualty).Position;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;

            // ⭐ CE-13364 (Everyday Calls §9) — a man in a vehicle's seat is reached at its SIDE. 📐 Before, the medics circled a crashed car: its hull kept them out of reach
            var side = Beside(world, casualty, new Vector2(him.X, him.Y), new Vector2(me.X, me.Y));
            if (side is { } door) him = new WorldPoint(door.X, door.Y, him.Z);

            if (Vector2.Distance(new Vector2(me.X, me.Y), new Vector2(him.X, him.Y)) > ReachMetres)
            {
                // to his side; the walk itself turns the medic toward him
                if (ws.Kneeling != 0) { Gestures.Set(world, self, GestureKind.None); ws.Kneeling = 0; }
                if (LocomotionMoveTo.Status(world, self) != NodeStatus.Running)
                    LocomotionMoveTo.Issue(world, self, him, ApproachSpeed, ReachMetres * 0.75f, MoveGait.Upright, source: MoveSource.SquadPost);
                return NodeStatus.Running;
            }

            if (ws.Kneeling == 0)
            {
                LocomotionMoveTo.Stop(world, self);
                ws.Kneeling = 1;
                ws.Since = (SimInstant)now;
            }
            // ⭐ §20.1 — the posture IS the treatment as every host sees it: crouched, facing him, the one Treating byte
            uint run = world.HasComponent<BehaviorState>(self) ? world.GetComponentRO<BehaviorState>(self).InstanceId : 0u;
            LookRequest.AtEntity(world, self, casualty, behaviorInstance: run);
            StanceRequest.Set(world, self, StanceId.Crouched, 0f);
            Gestures.Set(world, self, GestureKind.Treating);

            float wanted = treatSeconds > 0f ? treatSeconds : DefaultTreatSeconds;
            if (now - ws.Since < wanted) return NodeStatus.Running;

            if (ws.Asked == 0) { ws.Asked = 1; Stabilise(world, self, casualty); }
            GetUp(world, self);
            return NodeStatus.Success;
        }

        /// <summary>⭐⭐ <c>CE-13472</c> — done with him: the gesture off, and he STANDS UP (he stays down only while he is threatened, as he would move). ⛔ The kneel was never taken back: an officer
        /// whose work was over stayed crouched beside the man until the ambulance came (the user, live: "then crouched there with pistol aimed until doctor came").</summary>
        private static void GetUp(EntityRepository world, Entity self)
        {
            Gestures.Set(world, self, GestureKind.None);
            if (TacticalGait.StanceFor(world, self, MoveGait.Tactical) is { } stance) StanceRequest.Set(world, self, stance, TacticalGait.BlendSeconds);
        }

        /// <summary>How far from the hull's side the medic works on a seated man (m).</summary>
        public const float BesideHullMetres = 0.6f;

        /// <summary>⭐ <c>CE-13364</c> — where to stand for a man SEATED in a vehicle: beside its hull, level with him, on the side the medic is on; null for a man who is not.</summary>
        internal static Vector2? Beside(EntityRepository world, Entity casualty, Vector2 him, Vector2 me)
        {
            if (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(casualty)) return null;
            var tag = world.GetComponentRO<IsEmbarkedTag>(casualty);
            var v = tag.VehicleEntity;
            if (tag.Mode != CarryMode.Seated || v.IsNull || !world.IsAlive(v) || Embarkation.IsPersonCarrier(world, v) || !world.HasComponent<SimTransform>(v)
                || !world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() || !world.HasComponent<CarKinem.Core.VehicleParams>(v)) return null;
            var t = world.GetComponentRO<SimTransform>(v);
            var f = Vector3.Transform(Vector3.UnitY, t.Rotation);
            var left = Vector2.Normalize(new Vector2(f.X, f.Y));
            var centre = new Vector2(t.Position.X, t.Position.Y);
            var way = new Vector2(left.Y, -left.X);
            float along = Vector2.Dot(him - centre, way), hand = Vector2.Dot(me - centre, left) >= 0f ? 1f : -1f;
            return centre + way * along + left * hand * (world.GetComponentRO<CarKinem.Core.VehicleParams>(v).Width * 0.5f + BesideHullMetres);
        }

        /// <summary>Leaving the treatment (a new order, the casualty gone): the gesture and the walk stop.</summary>
        public static void Leave(EntityRepository world, Entity self, ref TreatState ws)
        {
            if (ws.Kneeling != 0) GetUp(world, self);
            LocomotionMoveTo.Stop(world, self);
            ws = default;
        }

        /// <summary>⭐ The casualty is ANOTHER entity: inside the parallel phase the write waits for the phase's end (the parallel rule).</summary>
        private static void Stabilise(EntityRepository world, Entity medic, Entity casualty)
        {
            if (ParallelReadCheck.Defers(world))
            {
                ParallelReadCheck.CurrentBatch!.Later(StabiliseAfterPhase.Instance, medic, 0, (long)casualty.PackedValue);
                return;
            }
            CombatLife.Stabilise(world, casualty);
        }

        private sealed class StabiliseAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly StabiliseAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => CombatLife.Stabilise(repo, new Entity((ulong)arg));
        }
    }
}
