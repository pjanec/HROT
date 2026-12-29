using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Motion;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13295</c> — the station's order: the vehicle type to send and how many (0 ⇒ 1).</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct StationLaunchParams
    {
        public const string BehaviorId = BehaviorNames.StationLaunch;

        [System.Text.Json.Serialization.JsonPropertyName("Type")] public long Type;
        [System.Text.Json.Serialization.JsonPropertyName("Count")] public int Count;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13295</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2 / §19.3, D-25) — a STATION post sends vehicles out: one ask of
    /// <see cref="DroneStrikeGroups.Request"/> (the stock falls, ONE creation for the group and its vehicles, their crews from their seat presets), with no play —
    /// the operator orders the vehicle. Success once asked; Failure with too few of the type in stock. They come back by <see cref="ShipToShore.TryRecover"/>.
    /// ⭐ Parallel (R-4212): inside the brains' phase the request is a FOLLOW-UP.
    /// </summary>
    public static class StationLaunchBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct LaunchState
        {
            public long Type;
            public int Count;
            public byte Asked;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public LaunchState Launch;
        }

        [BehaviorResolver(BehaviorNames.StationLaunch)]
        public static void Resolve(in StationLaunchParams authored, ref Blackboard block, EntityRepository world, Entity self)
            => block.Launch = new LaunchState { Type = authored.Type, Count = authored.Count > 0 ? authored.Count : 1 };

        [Behavior(BehaviorNames.StationLaunch, Classes = new[] { "StationPost" }, Params = typeof(StationLaunchParams), Categories = BehaviorCategory.Civilian,
                  Description = "A station sends vehicles of one type out of its stock, with their crews aboard.")]
        [BTreeDefinition(BehaviorNames.StationLaunch, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Launch, Launch);

        /// <summary>One tick: ask once, then Success.</summary>
        [Fbt.Kernel.SharedAiAction]
        public static NodeStatus Launch(ref LaunchState b, Entity self, EntityRepository world)
        {
            if (b.Asked != 0) return NodeStatus.Success;
            if (!world.IsComponentTypeRegistered<DroneStock>() || !world.HasComponent<DroneStock>(self)) return NodeStatus.Failure;
            if (DroneStocks.CountOf(world.GetComponentRO<DroneStock>(self), b.Type) < b.Count) return NodeStatus.Failure;
            b.Asked = 1;
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(LaunchAfterPhase.Instance, self, b.Count, b.Type); return NodeStatus.Success; }
            return Request(world, self, b.Type, b.Count) ? NodeStatus.Success : NodeStatus.Failure;
        }

        private static bool Request(EntityRepository world, Entity station, long type, int count)
        {
            Span<(long, int)> vehicles = stackalloc (long, int)[1];
            vehicles[0] = (type, count);
            return DroneStrikeGroups.Request(world, station, vehicles, "", "");
        }

        private sealed class LaunchAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly LaunchAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Request(repo, e, arg, code);
        }
    }
}
