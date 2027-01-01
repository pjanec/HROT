using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Spatial.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13295</c> — the station's order: the vehicle type to send and how many (0 ⇒ 1).</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct StationLaunchParams
    {
        public const string BehaviorId = BehaviorNames.StationLaunch;

        /// <summary>The vehicle type (its TKB number); 0 = the first type the station holds (⭐ CE-6704).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("Type")] public long Type;
        [System.Text.Json.Serialization.JsonPropertyName("Count")] public int Count;

        /// <summary>⭐ <c>CE-13316</c> (drone, 2026-12-30) — the behaviour the launched GROUP takes once it is out, e.g. <c>CityPatrol</c> for a
        /// police shift going on the beat. Empty (the default) keeps the original contract: no play, the operator orders them.
        /// <para>⚠ <b>Why this exists.</b> A trigger cannot order a launched vehicle at all: a target is <c>"@Key"</c>, <c>"^param"</c> or an entity
        /// GUID, and a vehicle created at run time has none of the three. 📐 Measured (CE-15041). So "the station's cars patrol" had no way to be
        /// authored; this is it, and it rides the launch's EXISTING play seam rather than adding a second one.</para></summary>
        [System.Text.Json.Serialization.JsonPropertyName("OnLaunch")] public string? OnLaunch;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13295</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2 / §19.3, D-25) — a STATION post sends vehicles out: one ask of
    /// <see cref="DroneStrikeGroups.Request"/> (the stock falls, ONE creation for the group and its vehicles, their crews from their seat presets), with no play —
    /// the operator orders the vehicle. Success once asked; Failure with too few of the type in stock. They come back by <see cref="ShipToShore.TryRecover"/>.
    /// ⭐ Parallel (R-4212): inside the brains' phase the request is a FOLLOW-UP.
    /// <para>⭐ <c>CE-3922</c> (R-3151) — an AIRCRAFT from a station with a roof pad asks the EQS first what stands under the pad (<c>FindPadSurface</c>, solved where
    /// the terrain is): Running until answered; after <see cref="PadWaitSeconds"/> with no answer it launches at the type's pad height, logged once.</para>
    /// </summary>
    public static class StationLaunchBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct LaunchState
        {
            public long Type;
            public int Count;
            public byte Asked;
            public byte Waiting;   // ⭐ CE-3922 — the pad's surface is being asked
            public double Since;   // … since this sim time
        }

        /// <summary>⭐ <c>CE-3922</c> — the EQS sensor's site, and how long (sim s) its answer is waited for.</summary>
        public const int PadSite = 0x39220001;
        public const double PadWaitSeconds = 5.0;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public LaunchState Launch;
        }

        [BehaviorResolver(BehaviorNames.StationLaunch)]
        public static void Resolve(in StationLaunchParams authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Launch = new LaunchState { Type = authored.Type, Count = authored.Count > 0 ? authored.Count : 1 };
            // ⭐ CE-13316 — the follow-up carries only (int, long), so the play's NAME travels on the entity, not in the deferral.
            if (world != null && world.IsAlive(self) && !string.IsNullOrWhiteSpace(authored.OnLaunch)
                && world.IsComponentTypeRegistered<Hrot.Map.Common.Components.StationLaunchPlan>())
                world.SetComponent(self, new Hrot.Map.Common.Components.StationLaunchPlan { OnLaunch = authored.OnLaunch!.Trim() });
        }

        [Behavior(BehaviorNames.StationLaunch, Classes = new[] { "StationPost" }, Params = typeof(StationLaunchParams), Categories = BehaviorCategory.Civilian,
                  Description = "A station sends vehicles of one type out of its stock, with their crews aboard.")]
        [BTreeDefinition(BehaviorNames.StationLaunch, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Launch, Launch);

        private static long FirstStocked(in DroneStock stock)
        {
            for (int i = 0; i < DroneStock.Slots; i++)
                if (stock.TypeAt(i) != 0) return stock.TypeAt(i);
            return 0;
        }

        /// <summary>Asks once, then Success; an aircraft from a roof pad is Running while its pad's surface is asked (CE-3922).</summary>
        [Fbt.Kernel.SharedAiAction]
        public static NodeStatus Launch(ref LaunchState b, Entity self, EntityRepository world)
        {
            if (b.Asked != 0) return NodeStatus.Success;
            if (!world.IsComponentTypeRegistered<DroneStock>() || !world.HasComponent<DroneStock>(self)) return NodeStatus.Failure;
            // ⭐ CE-6704 (found walking tutorial T118) — 0 = the station's first stocked type: a person ordering a station does not know a TKB number
            if (b.Type == 0) b.Type = FirstStocked(world.GetComponentRO<DroneStock>(self));
            if (DroneStocks.CountOf(world.GetComponentRO<DroneStock>(self), b.Type) < b.Count) return NodeStatus.Failure;
            float padZ = float.NaN;
            if (DroneStrikeGroups.NeedsPadHeight(world, self, b.Type) && !PadSurface(ref b, self, world, out padZ)) return NodeStatus.Running;
            b.Asked = 1;
            if (ParallelReadCheck.Defers(world))
            {
                // the follow-up carries an int and a long: the pad's height in the int, the type and the count in the long
                ParallelReadCheck.CurrentBatch!.Later(LaunchAfterPhase.Instance, self, BitConverter.SingleToInt32Bits(padZ), (b.Type << 16) | (ushort)b.Count);
                return NodeStatus.Success;
            }
            return Request(world, self, b.Type, b.Count, padZ) ? NodeStatus.Success : NodeStatus.Failure;
        }

        /// <summary>⭐ <c>CE-3922</c> — the surface under the station's pad, asked of the EQS (the <c>AirfieldUse.Ask</c> shape). False: not answered yet.</summary>
        private static bool PadSurface(ref LaunchState b, Entity self, EntityRepository world, out float z)
        {
            z = float.NaN;
            double now = OneManCommand.Now(world);
            var child = EqsChildSensor.Find(world, self, PadSite);
            if (b.Waiting == 0) { b.Waiting = 1; b.Since = now; }
            if (!child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child) is { IsReady: true } buffer)
            {
                if (buffer.Count > 0) z = buffer.GetSpanRO()[0].PositionZ;
                EqsChildSensor.Destroy(world, child);
                return true;
            }
            if (now - b.Since >= PadWaitSeconds)
            {
                Fdp.Core.Logging.FdpLog<StationLaunchParams>.Warn($"StationLaunch: no answer for the pad's surface in {PadWaitSeconds:0} s - the type's pad height is used. (entity {self.Index})");
                EqsChildSensor.Destroy(world, child);
                return true;
            }
            if (child.IsNull)
            {
                var config = new EqsSensor { BlueprintId = FindPadSurface.BlueprintId, Epoch = 1, PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self };
                EqsChildSensor.Ensure(world, self, PadSite, in config);
            }
            return false;
        }

        private static bool Request(EntityRepository world, Entity station, long type, int count, float padZ)
        {
            // ⭐ CE-13444 — a taxi goes to work alone: no crew group, its own brain drives it out of the garage
            if (type == Hrot.Map.Common.TkbEntityTypes.Car_Taxi) return TaxiDispatchBehavior.Launch(world, station);
            Span<(long, int)> vehicles = stackalloc (long, int)[1];
            vehicles[0] = (type, count);
            // ⭐ CE-13316 — the play the station authored (CityPatrol for a shift on the beat); "" keeps the old contract (the operator orders them).
            string play = world.IsComponentTypeRegistered<Hrot.Map.Common.Components.StationLaunchPlan>()
                       && world.HasComponent<Hrot.Map.Common.Components.StationLaunchPlan>(station)
                ? world.GetComponentRO<Hrot.Map.Common.Components.StationLaunchPlan>(station).OnLaunch.ToString() : "";
            return DroneStrikeGroups.Request(world, station, vehicles, "", "", padZ, playEach: play);
        }

        private sealed class LaunchAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly LaunchAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Request(repo, e, arg >> 16, (ushort)arg, BitConverter.Int32BitsToSingle(code));
        }
    }
}
