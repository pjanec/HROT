using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fhsm.Compiler;
using Fhsm.Compiler.Graph;
using Fhsm.Kernel.Attributes;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D1 / D2) — <c>Held</c>: what a person in custody does.
    /// Detained: he stands with his hands up. Restrained: his hands are behind him (<see cref="GestureKind.Cuffed"/>) and he walks after whoever holds him
    /// (<see cref="Custody.HeldBy"/>). Seated in a vehicle he does nothing. Released, he is done and his task restarts. His own brain only: he writes himself.
    /// </summary>
    public static class HeldBehavior
    {
        /// <summary>⭐ <c>CE-13472</c> — his place is BESIDE the man holding him, this far off his shoulder (m): a hand on his arm (the user, live: <i>"i would also expect the escorted prisoner to go next to
        /// the policeman escorting him, not 2 meters behind"</i>). The two keep no distance from each other (<c>CarKinematicsSystem</c>); their bodies stay 0.6 m apart.</summary>
        public const float BesideM = 0.7f;
        /// <summary>While his holder stands he walks up to him only from farther than this (m).</summary>
        public const float FollowFromM = 1.2f;
        private const float ArriveM = 0.3f;
        /// <summary>His holder walks ⇒ he walks to where the two will be this much later (s): he keeps level instead of catching up.</summary>
        private const float AheadSeconds = 2f;
        private const float WalkSpeed = 1.6f;
        /// <summary>The holder moved this far (m) from the place last walked to ⇒ a new move.</summary>
        private const float RetargetM = 0.5f;
        /// <summary>A new move is asked no sooner than this (s) after the last: each ask drops the path being planned, so a man asked again every half second never starts.</summary>
        public const double RetargetSeconds = 1.5;

        [StructLayout(LayoutKind.Sequential)]
        public struct HeldParams { public byte Unused; }

        [StructLayout(LayoutKind.Sequential)]
        public struct HeldState { public Vector3 Walking; public byte Moving; public SimInstant WalkedAt; }

        [StructLayout(LayoutKind.Sequential)]
        public struct HeldBlackboard
        {
            public HeldParams Params;
            public HeldState State;
        }

        [BehaviorResolver(BehaviorNames.Held)]
        public static void Resolve(in NoParams authored, ref HeldBlackboard block, EntityRepository world, Entity self) => block = default;

        [Behavior(BehaviorNames.Held, Classes = new[] { "Infantry", "SecurityForce", "Civilian" } /* CE-6558 */, Params = typeof(NoParams), Categories = BehaviorCategory.Civilian,
            Description = "In custody: stands, or walks after whoever holds him.")]
        [HsmDefinition(BehaviorNames.Held, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(HeldBlackboard))]
        public static StateMachineGraph BuildHeld()
        {
            var builder = new HsmBuilder("Held_HSM");
            var held = builder.State("Held").Initial()
                .Activity<HeldBlackboard, HeldParams, HeldState>(bb => bb.Params, bb => bb.State, HeldStill);
            builder.State("Done").Final();
            held.On(0).GoTo("Done").Guard<HeldBlackboard, HeldParams, HeldState>(bb => bb.Params, bb => bb.State, Released).Polled();
            return builder.Build();
        }

        /// <summary>⭐ Detained or restrained (the civilian standing orders' first row).</summary>
        [SharedAiCondition]
        public static bool InCustody(Entity self, EntityRepository world) => CustodyRules.InCustody(world, self);

        /// <summary>He is neither detained nor restrained any more.</summary>
        [SharedAiCondition]
        public static bool Released(ref HeldParams p, ref HeldState ws, Entity self, EntityRepository world) => !CustodyRules.InCustody(world, self);

        /// <summary>Held: weapons down, hands up or cuffed; restrained he walks after his holder. Running.</summary>
        [SharedAiAction]
        public static NodeStatus HeldStill(ref HeldParams p, ref HeldState ws, Entity self, EntityRepository world)
        {
            bool restrained = CustodyRules.IsRestrained(world, self);
            var look = restrained ? GestureKind.Cuffed : GestureKind.HandsUp;
            if (Gestures.Of(world, self) != look) Gestures.Set(world, self, look);
            if (!WeaponLaying.AllLaidDown(world, self)) WeaponLaying.LayDownAll(world, self);
            HeldThings.GiveUp(world, self);   // ⭐ CE-13395 — his hands are up, or cuffed: nothing stays in them
            OnHisFeet.Stand(world, self);     // ⭐ CE-13472 — 📐 lc-showcase-noticing, live: the prisoner went crouched, prone, crouched all the way to the car

            var holder = restrained && world.HasComponent<Custody>(self) ? world.GetComponentRO<Custody>(self).HeldBy : Entity.Null;
            bool seated = world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self);
            if (seated || holder.IsNull || !world.IsAlive(holder) || !world.HasComponent<SimTransform>(holder) || !world.HasComponent<SimTransform>(self))
            {
                Stand(ref ws, self, world);
                return NodeStatus.Running;
            }
            Vector3 me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            Vector3 at = Beside(world, holder, me, out bool walks);
            float far = Vector3.Distance(at, me);
            if (!walks && (ws.Moving == 0 ? Vector3.Distance(world.GetComponentRO<SimTransform>(holder).Position.AsVector3, me) <= FollowFromM : far <= ArriveM + 0.1f)) { Stand(ref ws, self, world); return NodeStatus.Running; }
            double now = world.SimulationTime;
            if (ws.Moving == 0 || (Vector3.Distance(at, ws.Walking) > RetargetM && now - ws.WalkedAt >= RetargetSeconds))
            {
                if (LocomotionMoveTo.Issue(world, self, at, WalkSpeed, ArriveM, MoveGait.Upright, source: MoveSource.Order)) { ws.Walking = at; ws.Moving = 1; ws.WalkedAt = (SimInstant)now; }
            }
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13472</c> — his place beside <paramref name="holder"/>, on the side he is already on; ahead of him by the way he makes in <see cref="AheadSeconds"/> while he walks.</summary>
        private static Vector3 Beside(EntityRepository world, Entity holder, Vector3 me, out bool walks)
        {
            ref readonly var t = ref world.GetComponentRO<SimTransform>(holder);
            Vector3 h = t.Position.AsVector3, v = world.HasComponent<SimVelocity>(holder) ? world.GetComponentRO<SimVelocity>(holder).Linear : Vector3.Zero;
            v.Z = 0f;
            walks = v.LengthSquared() > 0.25f * 0.25f;
            var way = walks ? Vector3.Normalize(v) : Vector3.Transform(Vector3.UnitX, (Quaternion)t.Rotation);
            var right = new Vector3(way.Y, -way.X, 0f);
            float side = Vector3.Dot(me - h, right) >= 0f ? 1f : -1f;
            return h + right * (side * BesideM) + (walks ? v * AheadSeconds : Vector3.Zero);
        }

        private static void Stand(ref HeldState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            ws.Moving = 0;
        }

        /// <summary>Released, or replaced: his hands come down.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.HeldBehavior.HeldStill")]
        public static void Deactivate_HeldStill(ref HeldParams p, ref HeldState ws, Entity self, EntityRepository world)
        {
            Stand(ref ws, self, world);
            Gestures.Set(world, self, GestureKind.None);
            ws = default;
        }
    }
}
