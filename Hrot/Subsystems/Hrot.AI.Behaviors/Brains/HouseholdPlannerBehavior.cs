using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Traffic;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13446</c> — where one household's trip stands.</summary>
    public enum HouseholdTripPhase : byte { Waiting = 0, Asked = 1, Ours = 2, WithSumo = 3, LastLeg = 4, Done = 5 }

    /// <summary>⭐ <c>CE-13446</c> — one row of the planner's trip table (its blackboard: unmanaged, recorded).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct HouseholdTripRow
    {
        public int At;
        public Vector3 From, To;
        public float Heading;
        public TripLegKind End;
        public HouseholdTripPhase Phase;
        /// <summary>The car's network id, once it is made (it keeps it through the switches).</summary>
        public int Car;
    }

    [InlineArray(HouseholdPlannerBehavior.Rows)]
    public struct HouseholdTripRows { private HouseholdTripRow _row; }

    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.5; DESIGN_City_Director.md §9 — the planner is a BRAIN behaviour on a control marker) — <c>HouseholdPlanner</c>:
    /// WHEN each household drives (its row's minute of the day, the scenario clock) and WHERE to. For each row: at its time the car is made — a HOUSEHOLD CAR (its driver at the wheel, <c>CarTrip</c> its
    /// brain) inside its garage or in a hidden place, with a <see cref="TripLeg"/> { Switch, the end, this planner, the row } — through the one creation request, after the phase; the planner learns
    /// the car's id from that leg; when the car comes BACK from SUMO (the same id, a new entity — §8.4 Q3) it gives it its last leg (into the garage, or parked hidden), after the phase (B-6).
    /// ⛔ Nothing planned on the muscle; the planner never drives a car — it only writes each car's leg.
    /// </summary>
    public static class HouseholdPlannerBehavior
    {
        public const int Rows = 4;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public HouseholdTripRows Trips; }

        [BehaviorResolver(BehaviorNames.HouseholdPlanner)]
        public static void Resolve(in HouseholdPlannerParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Trips[0] = RowOf(in authored.Trip0); block.Trips[1] = RowOf(in authored.Trip1);
            block.Trips[2] = RowOf(in authored.Trip2); block.Trips[3] = RowOf(in authored.Trip3);
        }

        private static HouseholdTripRow RowOf(in HouseholdTripDto t) => new()
        {
            At = t.End is null ? -1 : t.At, From = t.From, To = t.To, Heading = t.Heading,
            End = string.Equals(t.End, "garage", StringComparison.OrdinalIgnoreCase) ? TripLegKind.GarageIn : TripLegKind.ParkHidden,
        };

        [Behavior(BehaviorNames.HouseholdPlanner, Classes = new[] { "ControlMarker" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.HouseholdPlannerParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "Plans the households' car trips: when each car leaves its garage or a hidden place, and where it goes — home into its garage, or parked out of sight.")]
        [BTreeDefinition(BehaviorNames.HouseholdPlanner, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Trips, Plan);

        private sealed class HouseholdPlannerLog { }

        private static void Said(Entity self, int row, HouseholdTripPhase to, int car)
            => Fdp.Core.Logging.FdpLog<HouseholdPlannerLog>.Info($"[Trips] planner {self.Index} row {row}: {to} (car {car})");

        [SharedAiAction]
        public static NodeStatus Plan(ref HouseholdTripRows trips, Entity self, EntityRepository world)
        {
            int me = NetworkIdResolver.RuntimeNetworkIdOf(world, self);
            if (me == 0) return NodeStatus.Running;
            int minute = Fdp.Toolkit.Weather.ScenarioTime.TryClock(world, out var clock)
                ? Fdp.Toolkit.CityLife.CityPacing.MinuteOfDay(clock.StartUtcTicks, clock.DisplayUtcOffsetMinutes, world.SimulationTime)
                : (int)(world.SimulationTime / 60f);   // no clock: the rows count minutes from the start
            for (int r = 0; r < Rows; r++)
            {
                ref var row = ref trips[r];
                if (row.At < 0 || row.Phase == HouseholdTripPhase.Done) continue;
                var was = row.Phase;
                Step(ref row, r, me, minute, self, world);
                if (row.Phase != was) Said(self, r, row.Phase, row.Car);   // ⭐ cold: once per phase change
            }
            return NodeStatus.Running;
        }

        private static void Step(ref HouseholdTripRow row, int r, int me, int minute, Entity self, EntityRepository world)
        {
                switch (row.Phase)
                {
                    case HouseholdTripPhase.Waiting:
                        if (minute < row.At) break;
                        var made = row; short index = (short)r;
                        Objectives.RuleAfterPhase.Run(world, self, w => Make(w, me, index, in made));
                        row.Phase = HouseholdTripPhase.Asked;
                        break;
                    case HouseholdTripPhase.Asked:   // the car is made: it carries this row's leg
                        foreach (var car in world.Query().With<TripLeg>().With<NetworkIdentity>().Build())
                        {
                            var leg = world.GetComponentRO<TripLeg>(car);
                            if (leg.Taker != me || leg.Row != r) continue;
                            row.Car = world.GetComponentRO<NetworkIdentity>(car).Value;
                            row.Phase = HouseholdTripPhase.Ours;
                            break;
                        }
                        break;
                    case HouseholdTripPhase.Ours:   // its switch leg gone from the world ⇒ SUMO's (the switch)
                    {
                        // ⚠ 📐 pl-house-garage: the resolver can still hand back the DEAD car (its map entry not yet pruned) until the returning one takes the id — so "gone" is "no live
                        //   entity with this id still carrying the switch leg", never only "no entity"
                        var car = NetworkIdResolver.ResolveNetworkId(world, row.Car);
                        if (car.IsNull || !world.IsAlive(car) || !world.HasComponent<TripLeg>(car) || world.GetComponentRO<TripLeg>(car).Leg != TripLegKind.Switch) row.Phase = HouseholdTripPhase.WithSumo;
                        break;
                    }
                    case HouseholdTripPhase.WithSumo:   // back: the same id, a new entity with no leg ⇒ its last leg (B-6)
                    {
                        var back = NetworkIdResolver.ResolveNetworkId(world, row.Car);
                        if (back.IsNull || !world.IsAlive(back) || world.HasComponent<TripLeg>(back)) break;
                        var last = new TripLeg { State = TripLegState.Asked, Leg = row.End, End = row.To, Taker = me, Row = (short)r };
                        Objectives.RuleAfterPhase.Run(world, self, w => { if (w.IsAlive(back)) w.SetComponent(back, last); });
                        row.Phase = HouseholdTripPhase.LastLeg;
                        break;
                    }
                    case HouseholdTripPhase.LastLeg:   // put away in its garage, or gone where it parked
                    {
                        var car = NetworkIdResolver.ResolveNetworkId(world, row.Car);
                        if (car.IsNull || !world.IsAlive(car)) row.Phase = HouseholdTripPhase.Done;
                        break;
                    }
                }
        }

        /// <summary>The household car of row <paramref name="row"/>: the one creation request (serial, after the phase) — at its place, its driver aboard by its type, its leg on it.</summary>
        private static void Make(EntityRepository world, int planner, short row, in HouseholdTripRow trip)
        {
            if (!world.Bus.IsRegisteredManaged<EntityCreationRequest>()) return;
            float yaw = (90f - trip.Heading) * MathF.PI / 180f;
            world.Bus.PublishManaged(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Urban_HouseholdCar,
                IsTransient = true,
                InitialComponents = new System.Collections.Generic.List<object>
                {
                    new SimTransform { Position = trip.From, Rotation = SimMath.FromYaw(yaw) },
                    new EntityInfo { Name = "Household car " + planner + "." + row, ForceId = ForceId.Neutral },
                    new TripLeg { State = TripLegState.Asked, Leg = TripLegKind.Switch, End = trip.To, Taker = planner, Row = row },
                },
            });
        }
    }
}
