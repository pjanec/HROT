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
    public enum HouseholdTripPhase : byte { Waiting = 0, Asked = 1, Ours = 2, WithSumo = 3, LastLeg = 4, Done = 5, Reserving = 6 }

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
        /// <summary>⭐ CE-13446 (⑤) — a lot trip's open lot, and the planner's bay request it waits on (0 = none).</summary>
        public short Lot;
        public uint Asked;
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
        public const int Rows = 8;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public PlannerTable Table; }

        /// <summary>The planner's one field: the rows and the pacing (a selector names ONE field).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PlannerTable { public HouseholdTripRows Trips; public PlannerPacing Pacing; }

        /// <summary>⭐ <c>CE-13446</c> (pl-rush-hour) — the paced planner's state: the rate, cap and seed as authored; the draws so far; when the next trip is due (sim s, &lt; 0 = not yet set).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PlannerPacing { public float Rate; public int Cap; public uint Seed; public uint Picks; public double NextAt; }

        [BehaviorResolver(BehaviorNames.HouseholdPlanner)]
        public static void Resolve(in HouseholdPlannerParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Table.Trips[0] = RowOf(in authored.Trip0); block.Table.Trips[1] = RowOf(in authored.Trip1);
            block.Table.Trips[2] = RowOf(in authored.Trip2); block.Table.Trips[3] = RowOf(in authored.Trip3);
            block.Table.Trips[4] = RowOf(in authored.Trip4); block.Table.Trips[5] = RowOf(in authored.Trip5);
            block.Table.Trips[6] = RowOf(in authored.Trip6); block.Table.Trips[7] = RowOf(in authored.Trip7);
            block.Table.Pacing = new PlannerPacing { Rate = authored.Rate, Cap = authored.Cap, Seed = authored.Seed, NextAt = -1.0 };
            if (authored.Rate > 0f)
                for (int r = 0; r < Rows; r++) if (block.Table.Trips[r].At >= 0) block.Table.Trips[r].At = int.MaxValue;   // paced: a household goes when it is drawn, never by its minute
        }

        private static HouseholdTripRow RowOf(in HouseholdTripDto t) => new()
        {
            At = t.End is null ? -1 : t.At, From = t.From, To = t.To, Heading = t.Heading,
            End = string.Equals(t.End, "garage", StringComparison.OrdinalIgnoreCase) ? TripLegKind.GarageIn
                : string.Equals(t.End, "lot", StringComparison.OrdinalIgnoreCase) ? TripLegKind.ParkInLot : TripLegKind.ParkHidden,
            Lot = (short)t.Lot,
        };

        [Behavior(BehaviorNames.HouseholdPlanner, Classes = new[] { "ControlMarker" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.HouseholdPlannerParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "Plans the households' car trips: when each car leaves its garage or a hidden place, and where it goes — home into its garage, or parked out of sight.")]
        [BTreeDefinition(BehaviorNames.HouseholdPlanner, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Table, PlanAll);

        /// <summary>The planner's one node: the paced draw (when authored), then each row's step.</summary>
        [SharedAiAction]
        public static NodeStatus PlanAll(ref PlannerTable bb, Entity self, EntityRepository world)
        {
            if (bb.Pacing.Rate > 0f) Pace(ref bb, self, world);
            return Plan(ref bb.Trips, self, world);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13446</c> (📄 DESIGN_City_Pattern_Of_Life.md §8.3 pl-rush-hour ①–④, §8.5 sequence "due? CityPacing.Due(rate × Hourly[h]) — draw a household") — when a trip is due
        /// (<see cref="CityPacing.NextDue"/> at the rate scaled by the scenario's ONE hourly profile, <c>TrafficDemand.Hourly</c>), ONE household AT HOME (its row waiting) is drawn
        /// (<see cref="CityPacing.Pick"/>, the seed and the count of draws) and its row released at once — unless the household cars ours at once are at the cap. ⛔ A household whose car is out is
        /// never drawn (its row is not waiting). Pure of the clock but for the hour; cold: a draw every few minutes.
        /// </summary>
        private static void Pace(ref PlannerTable bb, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            int hour = Fdp.Toolkit.Weather.ScenarioTime.TryClock(world, out var clock)
                ? Fdp.Toolkit.CityLife.CityPacing.HourOf(clock.StartUtcTicks, clock.DisplayUtcOffsetMinutes, now) : 0;
            ref var p = ref bb.Pacing;
            if (p.NextAt < 0.0) { p.NextAt = Fdp.Toolkit.CityLife.CityPacing.NextDue(now, p.Rate, CurveOf(world), hour, p.Seed, p.Picks); return; }
            if (now < p.NextAt) return;
            int ours = 0;
            Span<float> home = stackalloc float[Rows];
            for (int r = 0; r < Rows; r++)
            {
                ref var row = ref bb.Trips[r];
                if (row.At < 0) continue;
                if (row.Phase is HouseholdTripPhase.Asked or HouseholdTripPhase.Ours or HouseholdTripPhase.LastLeg) ours++;
                home[r] = row.Phase == HouseholdTripPhase.Waiting ? 1f : 0f;
            }
            if (p.Cap <= 0 || Fdp.Toolkit.CityLife.CityPacing.UnderCap(ours, p.Cap))
            {
                int pick = Fdp.Toolkit.CityLife.CityPacing.Pick(p.Seed, p.Picks, hour, home);
                if (pick >= 0)
                {
                    bb.Trips[pick].At = 0;   // due now: the row's own step makes the car
                    Fdp.Core.Logging.FdpLog<HouseholdPlannerLog>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                        $"[Trips] planner {self.Index}: draw {p.Picks} at hour {hour} — household {pick} goes ({ours} ours)"));   // cold: once per draw
                }
            }
            p.Picks++;
            p.NextAt = Fdp.Toolkit.CityLife.CityPacing.NextDue(now, p.Rate, CurveOf(world), hour, p.Seed, p.Picks);
        }

        /// <summary>⭐ B-1 — the scenario's ONE hourly profile: its <c>TrafficDemand.Hourly</c> (flat when none is authored). Read at a draw only.</summary>
        private static Fdp.Toolkit.CityLife.HourlyCurve CurveOf(EntityRepository world)
        {
            if (world.IsComponentTypeRegistered<TrafficDemand>())
                foreach (var e in world.Query().With<TrafficDemand>().Build())
                {
                    var d = world.GetComponentRO<TrafficDemand>(e);
                    var c = d.Hourly;
                    bool any = false;
                    for (int h = 0; h < 24; h++) if (c.At(h) > 0f) { any = true; break; }
                    return any ? c : Fdp.Toolkit.CityLife.HourlyCurve.Flat();
                }
            return Fdp.Toolkit.CityLife.HourlyCurve.Flat();
        }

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
                        if (row.End == TripLegKind.ParkInLot) { row.Phase = HouseholdTripPhase.Reserving; break; }   // ⭐ ⑤ the bay first, then the car
                        MakeNow(ref row, r, me, self, world);
                        break;
                    case HouseholdTripPhase.Reserving:   // ⭐ ⑤ (B-3) — the planner's OWN request, for this row: granted ⇒ the car is made; refused ⇒ the next lot with a free bay, else no trip
                    {
                        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.BayRequest>()) { row.Phase = HouseholdTripPhase.Done; break; }
                        if (row.Asked == 0)
                        {
                            if (world.HasComponent<Fdp.Toolkit.Terrain.BayRequest>(self) && world.HasComponent<Fdp.Toolkit.Terrain.BayGrant>(self)
                                && world.GetComponentRO<Fdp.Toolkit.Terrain.BayGrant>(self).Seq != world.GetComponentRO<Fdp.Toolkit.Terrain.BayRequest>(self).Seq) break;   // another row's answer still due: one request at a time
                            uint seq = (world.HasComponent<Fdp.Toolkit.Terrain.BayRequest>(self) ? world.GetComponentRO<Fdp.Toolkit.Terrain.BayRequest>(self).Seq : 0u) + 1u;
                            if (seq == 0) seq = 1;
                            world.SetComponent(self, new Fdp.Toolkit.Terrain.BayRequest { Seq = seq, Lot = row.Lot, Op = Fdp.Toolkit.Terrain.BayOp.Reserve, For = (short)r });
                            row.Asked = seq;
                            break;
                        }
                        if (!world.HasComponent<Fdp.Toolkit.Terrain.BayGrant>(self)) break;
                        var grant = world.GetComponentRO<Fdp.Toolkit.Terrain.BayGrant>(self);
                        if (grant.Seq != row.Asked) break;
                        row.Asked = 0;
                        if (grant.Result == Fdp.Toolkit.Terrain.BayResult.Granted) { MakeNow(ref row, r, me, self, world); break; }
                        if (grant.NextLot >= 0 && grant.NextLot != row.Lot) { row.Lot = grant.NextLot; break; }   // asked there next tick
                        row.Phase = HouseholdTripPhase.Done;   // ⛔ no bay anywhere: the car is never made
                        break;
                    }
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
                        var last = new TripLeg { State = TripLegState.Asked, Leg = row.End, End = row.To, Taker = me, Row = (short)r, Lot = row.Lot };
                        Objectives.RuleAfterPhase.Run(world, self, w => { if (w.IsAlive(back)) w.SetComponent(back, last); });
                        row.Phase = HouseholdTripPhase.LastLeg;
                        break;
                    }
                    case HouseholdTripPhase.LastLeg:   // put away in its garage, or gone where it parked
                    {
                        var car = NetworkIdResolver.ResolveNetworkId(world, row.Car);
                        if (car.IsNull || !world.IsAlive(car)
                            || world.HasComponent<TripLeg>(car) && world.GetComponentRO<TripLeg>(car).Leg == TripLegKind.Done) row.Phase = HouseholdTripPhase.Done;   // ⭐ ⑤ parked in its bay: the trip is over, the car stays
                        break;
                    }
                }
        }

        /// <summary>The row's car is made now (after the phase) and the row waits for it.</summary>
        private static void MakeNow(ref HouseholdTripRow row, int r, int me, Entity self, EntityRepository world)
        {
            var made = row; short index = (short)r;
            Objectives.RuleAfterPhase.Run(world, self, w => Make(w, me, index, in made));
            row.Phase = HouseholdTripPhase.Asked;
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
