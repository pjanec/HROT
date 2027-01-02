using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13465</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — <c>ShootAnimal</c>: a marksman shoots ONE named animal whenever he SEES it, from where he is (the helicopter's open door), until it is down.
    /// <para>⛔ Not <c>FireAtTarget</c>: it fires at what a man REMEMBERS, and a calm animal is kept out of everybody's memory (CE-3453). 📐 <c>s6-buffalo</c>: the sniper circled the standing buffalo for four minutes with
    /// that order and never raised his rifle. ⭐ His own eyes instead (<see cref="AnimalInView.SeenBy"/>), as the officer deals with a dog; the animal is DESIGNATED by his order, which lifts the hold on a neutral for it alone.</para>
    /// <para>⭐ His seat's arc, a person on the line of fire: his weapon holds (<c>AimAndFireExecutor</c>). ⭐ He writes only himself.</para>
    /// </summary>
    public static class ShootAnimalBehavior
    {
        /// <summary>Between two aimed shots (s).</summary>
        public const float CooldownSeconds = 2.5f;

        [StructLayout(LayoutKind.Sequential)]
        public struct ShootAnimalState
        {
            public Entity Animal;
            public EngageState Engage;
            public byte Designated;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ShootAnimalBlackboard { public ShootAnimalState State; }

        [BehaviorResolver(BehaviorNames.ShootAnimal)]
        public static void Resolve(in ShootAnimalParamsJsonDto authored, ref ShootAnimalBlackboard block, EntityRepository world, Entity self)
            => block.State = new ShootAnimalState { Animal = authored.Animal.Ref.Resolve(world) };

        [Behavior(BehaviorNames.ShootAnimal, Classes = new[] { "Infantry", "SecurityForce" }, Params = typeof(ShootAnimalParamsJsonDto), Categories = BehaviorCategory.AllMilitary,
            Description = "A marksman shoots one named animal whenever he sees it, until it is down.")]
        [BTreeDefinition(BehaviorNames.ShootAnimal, Curated = true, Group = "Library/Combat", ParamsType = typeof(ShootAnimalBlackboard))]
        public static BTreeBuilder<ShootAnimalBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ShootAnimalBlackboard, BTreeContext>()
                .Action(bb => bb.State, Shoot);

        [SharedAiAction]
        public static NodeStatus Shoot(ref ShootAnimalState s, Entity self, EntityRepository world)
        {
            if (s.Animal.IsNull || !world.IsAlive(s.Animal) || !Injury.IsInTheFight(world, s.Animal)) { PostureNodes.StopFiring(world, self, ref s.Engage); return NodeStatus.Success; }
            if (s.Designated == 0) { s.Designated = 1; DesignatedTarget.Set(world, self, s.Animal); }
            if (AnimalInView.SeenBy(world, self, out _, any: true) != s.Animal) { PostureNodes.StopFiring(world, self, ref s.Engage); return NodeStatus.Running; }
            return PostureNodes.Fire(world, self, ref s.Engage, CooldownSeconds, 0, s.Animal) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>He is told to stop, or something else comes first.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.ShootAnimalBehavior.Shoot")]
        public static void Deactivate_Shoot(ref ShootAnimalState s, Entity self, EntityRepository world) => PostureNodes.StopFiring(world, self, ref s.Engage);
    }
}
