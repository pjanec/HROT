using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.NetworkSpawning.Events;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    [StructLayout(LayoutKind.Sequential)]
    public struct TaxiDispatchState
    {
        /// <summary>The last fare's number; when the last one was asked for.</summary>
        public uint Fares;
        public double LaunchedAt, NextLookAt;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> stage 3 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.6, T-2) — THE TAXI STATION'S DISPATCHER: the oldest caller (<see cref="TaxiCall"/>) gets the nearest FREE taxi of the station
    /// (<see cref="TaxiJob"/>); none free ⇒ one more out of the garage while there is stock. Greedy, deterministic (ties by entity), at any thread count.
    /// <para>⭐ Parallel (R-4212): it reads callers and taxis (declared, a tick old) and writes only its own state; the order to the taxi and the launch are follow-ups of the phase.</para>
    /// </summary>
    public static class TaxiDispatchBehavior
    {
        public static readonly int Hash = BehaviorHash.FromName(BehaviorNames.TaxiDispatch);
        /// <summary>How often it looks (s), and how long a launched taxi has to show itself before another is asked for (s).</summary>
        public const double LookSeconds = 0.5, LaunchSeconds = 20;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public TaxiDispatchState Desk; }

        [BehaviorResolver(BehaviorNames.TaxiDispatch)]
        public static void Resolve(in NoParams authored, ref Blackboard block, EntityRepository world, Entity self) => block.Desk = default;

        [Behavior(BehaviorNames.TaxiDispatch, Classes = new[] { "StationPost" }, Params = typeof(NoParams), Categories = BehaviorCategory.Civilian, Description = "A taxi station takes calls and sends the nearest free taxi.")]
        [BTreeDefinition(BehaviorNames.TaxiDispatch, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Desk, Dispatch);

        [ThreadStatic] private static EntityQuery? t_callers;
        [ThreadStatic] private static EntityQuery? t_taxis;
        [ThreadStatic] private static EntityRepository? t_for;

        [SharedAiAction]
        public static NodeStatus Dispatch(ref TaxiDispatchState s, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (now < s.NextLookAt || !world.IsComponentTypeRegistered<TaxiCall>() || !world.IsComponentTypeRegistered<TaxiJob>()) return NodeStatus.Running;
            s.NextLookAt = now + LookSeconds;
            if (!ReferenceEquals(t_for, world) || t_callers == null || t_taxis == null)
            {
                t_callers = world.Query().With<TaxiCall>().With<SimTransform>().Build();
                t_taxis = world.Query().With<TaxiJob>().With<SimTransform>().Build();
                t_for = world;
            }

            // ⭐ one fare per look: the next look sees the order it gave
            var caller = Entity.Null;
            TaxiCall fare = default;
            foreach (var c in t_callers)
            {
                if (!world.IsAlive(c)) continue;
                var call = world.GetComponentRO<TaxiCall>(c);
                if (call.Station != self || (!caller.IsNull && (call.Since > fare.Since || call.Since == fare.Since && c.Index > caller.Index)) || Served(world, c)) continue;
                caller = c; fare = call;
            }
            if (caller.IsNull) return NodeStatus.Running;

            var taxi = Entity.Null;
            float best = float.MaxValue;
            foreach (var t in t_taxis)
            {
                if (!world.IsAlive(t)) continue;
                var job = world.GetComponentRO<TaxiJob>(t);
                if (job.Station != self || !job.IsFree) continue;
                float d = Vector2.DistanceSquared(Flat(world.GetComponentRO<SimTransform>(t).Position), Flat(fare.Pickup));
                if (d > best || d == best && t.Index > taxi.Index) continue;
                taxi = t; best = d;
            }
            if (!taxi.IsNull)
            {
                s.Fares++;
                uint number = s.Fares;
                Objectives.RuleAfterPhase.Run(world, self, w => Order(w, taxi, caller, fare, number));
                return NodeStatus.Running;
            }
            if (s.LaunchedAt > 0 && now - s.LaunchedAt < LaunchSeconds) return NodeStatus.Running;   // one is on its way out
            if (!world.IsComponentTypeRegistered<DroneStock>() || !world.HasComponent<DroneStock>(self) || DroneStocks.CountOf(world.GetComponentRO<DroneStock>(self), Hrot.Map.Common.TkbEntityTypes.Car_Taxi) < 1) return NodeStatus.Running;
            s.LaunchedAt = now;
            Objectives.RuleAfterPhase.Run(world, self, w => Launch(w, self));
            return NodeStatus.Running;
        }

        /// <summary>Has a taxi of any station taken him?</summary>
        private static bool Served(EntityRepository world, Entity caller)
        {
            foreach (var t in t_taxis!) if (world.IsAlive(t) && world.GetComponentRO<TaxiJob>(t) is { IsFree: false } job && job.Customer == caller) return true;
            return false;
        }

        /// <summary>⭐ The fare order, on the taxi: only while it is still free and he still wants it. Serial code only.</summary>
        internal static bool Order(EntityRepository world, Entity taxi, Entity caller, in TaxiCall fare, uint number)
        {
            if (!world.IsAlive(taxi) || !TaxiJob.FreeAt(world, taxi) || !TaxiCall.Of(world, caller, out _)) return false;
            var job = world.GetComponentRO<TaxiJob>(taxi);
            world.SetComponent(taxi, new TaxiJob { Station = job.Station, Customer = caller, Pickup = fare.Pickup, Dropoff = fare.Dropoff, Fare = number, Phase = TaxiPhase.ToPickup });
            return true;
        }

        /// <summary>⭐ One taxi out of the stock, made at the bay — inside the garage, its door shut; its own brain drives it out (<see cref="GarageNodes.Out"/>). The one creation request of a carrier's item. Serial code only.</summary>
        internal static bool Launch(EntityRepository world, Entity station)
        {
            if (!world.IsAlive(station) || !world.Bus.IsRegisteredManaged<EntityCreationRequest>() || !DroneStocks.TryRead(world, station, out var stock) || !world.HasComponent<EntityInfo>(station)) return false;
            int id = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, station);
            if (id == 0 || !DroneStocks.TryTake(ref stock, Hrot.Map.Common.TkbEntityTypes.Car_Taxi, 1)) return false;
            world.SetComponent(station, stock);
            var info = world.GetComponentRO<EntityInfo>(station);
            DroneStrikeGroups.AskForItem(world, Hrot.Map.Common.TkbEntityTypes.Car_Taxi, (string)info.Name + " taxi " + stock.Launched.ToString(System.Globalization.CultureInfo.InvariantCulture), id,
                                         DroneHqs.BayPointOf(world, station), world.GetComponentRO<SimTransform>(station).Rotation, info.ForceId, null, null);
            return true;
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
    }
}
