using System.Numerics;
using System.Runtime.InteropServices;
using System;
using FDP.Eqs;
using Fbt.Kernel;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Creatures;
using Fdp.Toolkit.Determinism;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.ScenarioRules.Actions;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Tkb.Domain;
using Fhsm.Compiler.Graph;
using Fhsm.Compiler;
using Fhsm.Kernel.Attributes;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13444</c> — where a civilian's taxi ride stands.</summary>
    public enum TaxiRidePhase : byte { Ask = 0, Phone = 1, ToKerb = 2, Wait = 3, Board = 4, Ride = 5, Alight = 6, Over = 7 }

    /// <summary>⭐ <c>CE-13444</c> stage 4 — whether he takes taxis, and the ride under way.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TaxiRideState
    {
        /// <summary>The chance, per <see cref="TaxiRide.SlotSeconds"/>, that he wants to go somewhere far while he stands (0 = never); how far (m).</summary>
        public float Share, MinMetres, MaxMetres;
        public TaxiRidePhase Phase;
        public byte Asked, Walking;
        public EqsSensorHandle Sensor;
        /// <summary>Where he goes, its road point; the road point where he is picked up, and where he stands by it.</summary>
        public Vector3 Spot, Dropoff, Pickup, Stand;
        public Entity Taxi;
        public RideStepState Step;
        public SimInstant Until, LastEnded;
    }

    /// <summary>Log category of the taxi ride.</summary>
    public sealed class TaxiRideLog { }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> stage 4 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.6, T-1, T-5) — A CALM CIVILIAN TAKES A TAXI, a state of his day beside the bench and the talk: he picks a place far off, phones
    /// the nearest taxi station, waits at the kerb, gets into the back of HIS taxi, rides, gets out and walks on to the place, where his day goes on.
    /// <para>⭐ His call is his own (<see cref="TaxiCall"/>); he learns that his taxi has come by READING its <see cref="TaxiJob"/>. ⭐ Parallel (R-4212): he writes only himself.</para>
    /// </summary>
    public static class TaxiRide
    {
        /// <summary>How often a standing man draws whether he wants to go (s), and how long he stays where he went (s).</summary>
        public const float SlotSeconds = 30f, CooldownSeconds = 600f;
        public const float DefaultMinMetres = 300f, DefaultMaxMetres = 1500f;
        /// <summary>How long he waits for a taxi before he gives up (s); how long a place is asked for (s).</summary>
        public const double PatienceSeconds = 600, AnswerSeconds = 5;
        public const int SpotSite = 0x13444004;

        [ThreadStatic] private static EntityQuery? t_taxis;
        [ThreadStatic] private static EntityRepository? t_for;

        /// <summary>He wants a taxi now — or he already sits in his (a fright on the way is over): the ride goes on. Reads only.</summary>
        [SharedAiCondition]
        public static bool Due(ref CivilianBehavior.CivilianParams p, ref TaxiRideState ws, Entity self, EntityRepository world)
        {
            if (ws.Share <= 0f) return false;
            if (!ws.Taxi.IsNull && RideNodes.IsIn(world, self, ws.Taxi)) return true;
            if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return false;
            double now = world.SimulationTime;
            if (ws.LastEnded != (SimInstant)0 && now - ws.LastEnded < CooldownSeconds) return false;
            float slot = (float)(Math.Floor(now / SlotSeconds) * SlotSeconds);
            if (SimRng.FromSim((int)self.Index, 0x134440, slot).NextSingle() >= ws.Share) return false;
            return !EmergencyDispatch.HqFor(world, self, TaxiDispatchBehavior.Hash).IsNull;   // ⭐ last: it walks the world — only for one who would go
        }

        [SharedAiCondition]
        public static bool Done(ref CivilianBehavior.CivilianParams p, ref TaxiRideState ws, Entity self, EntityRepository world) => ws.Phase == TaxiRidePhase.Over;

        [SharedAiAction]
        public static NodeStatus Ride(ref CivilianBehavior.CivilianParams p, ref TaxiRideState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Routine);
            double now = world.SimulationTime;
            switch (ws.Phase)
            {
                case TaxiRidePhase.Ask:
                {
                    if (!ws.Taxi.IsNull && RideNodes.IsIn(world, self, ws.Taxi)) { ws.Phase = TaxiRidePhase.Ride; break; }
                    if (ws.Asked == 0) { LocomotionMoveTo.Stop(world, self); ws.Asked = 1; ws.Taxi = Entity.Null; ws.Until = (SimInstant)(now + AnswerSeconds); }
                    if (Answered(ref ws, self, world))
                    {
                        Gestures.Set(world, self, GestureKind.PhoneCall);
                        ws.Until = (SimInstant)(now + CivilianBehavior.CallSecondsDefault);
                        ws.Phase = TaxiRidePhase.Phone;
                    }
                    else if (now >= ws.Until)
                    {
                        var child = ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId) ? ws.Sensor.ChildId : Entity.Null;
                        string got = child.IsNull || !world.HasComponent<EqsCognitiveBuffer>(child) ? "no answer"
                                   : world.GetComponentRO<EqsCognitiveBuffer>(child) is { IsReady: true } b ? b.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " points" : "not ready";
                        Fdp.Core.Logging.FdpLog<TaxiRideLog>.Warn($"TaxiRide: no place {ws.MinMetres:0} to {ws.MaxMetres:0} m off to go to ({got}). (entity {self.Index})");
                        ws.Phase = TaxiRidePhase.Over;
                    }
                    break;
                }

                case TaxiRidePhase.Phone:
                {
                    if (now < ws.Until) break;
                    Gestures.Set(world, self, GestureKind.None);
                    var station = EmergencyDispatch.HqFor(world, self, TaxiDispatchBehavior.Hash);
                    if (station.IsNull || !world.IsComponentTypeRegistered<TaxiCall>()) { ws.Phase = TaxiRidePhase.Over; break; }
                    Put(world, self, new TaxiCall { Station = station, Pickup = ws.Pickup, Dropoff = ws.Dropoff, Since = now });
                    ws.Walking = LocomotionMoveTo.Issue(world, self, ws.Stand, p.WalkSpeed, 0.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander) ? (byte)1 : (byte)0;
                    ws.Until = (SimInstant)(now + PatienceSeconds);
                    ws.Phase = TaxiRidePhase.ToKerb;
                    break;
                }

                case TaxiRidePhase.ToKerb:
                case TaxiRidePhase.Wait:
                {
                    if (ws.Phase == TaxiRidePhase.ToKerb && (ws.Walking == 0 || LocomotionMoveTo.Status(world, self) != NodeStatus.Running))
                    {
                        Hrot.MuscleCharacter.Animation.Look.LookRequest.AtPoint(world, self, ws.Pickup);   // he looks out for it
                        ws.Phase = TaxiRidePhase.Wait;
                    }
                    if (ws.Taxi.IsNull || !His(world, self, ws.Taxi)) ws.Taxi = TaxiOf(world, self);
                    if (!ws.Taxi.IsNull && world.GetComponentRO<TaxiJob>(ws.Taxi).Phase == TaxiPhase.Waiting)
                    {
                        Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
                        ws.Step = new RideStepState { Speed = p.WalkSpeed };
                        ws.Phase = TaxiRidePhase.Board;
                    }
                    else if (now >= ws.Until && ws.Taxi.IsNull) ws.Phase = TaxiRidePhase.Over;
                    break;
                }

                case TaxiRidePhase.Board:
                {
                    var step = RideNodes.GetIn(ref ws.Step, ws.Taxi, SeatRole.Passenger, self, world);
                    if (step == NodeStatus.Success) { Put(world, self, default); ws.Step = default; ws.Phase = TaxiRidePhase.Ride; }   // ⭐ answered: he sits. 📐 Left standing, the station sent the taxi back for him
                    else if (step == NodeStatus.Failure || !His(world, self, ws.Taxi)) ws.Phase = TaxiRidePhase.Over;   // full, gone, or it drove off without him
                    break;
                }

                case TaxiRidePhase.Ride:
                {
                    if (His(world, self, ws.Taxi) && world.GetComponentRO<TaxiJob>(ws.Taxi).Phase != TaxiPhase.Dropping) break;
                    ws.Step = new RideStepState { Spot = ws.Spot, Speed = p.WalkSpeed };   // there — or it is no longer his taxi: out as soon as it stands
                    ws.Phase = TaxiRidePhase.Alight;
                    break;
                }

                case TaxiRidePhase.Alight:
                {
                    var step = RideNodes.GetOutAndWalkOn(ref ws.Step, self, world);
                    if (step == NodeStatus.Running) break;
                    Settle(world, self, ws.Spot);
                    ws.Phase = TaxiRidePhase.Over;
                    break;
                }
            }
            return NodeStatus.Running;
        }

        /// <summary>Leaving the ride, however it ends (a fright too): the call is off, the phone away. A man who sits in his taxi keeps it: <see cref="Due"/> takes the ride up again.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.TaxiRide.Ride")]
        public static void Deactivate_Ride(ref CivilianBehavior.CivilianParams p, ref TaxiRideState ws, Entity self, EntityRepository world)
        {
            bool aboard = !ws.Taxi.IsNull && RideNodes.IsIn(world, self, ws.Taxi);
            if (Gestures.Of(world, self) == GestureKind.PhoneCall) Gestures.Set(world, self, GestureKind.None);
            if (ws.Phase == TaxiRidePhase.Wait) Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
            if (!aboard && ws.Phase != TaxiRidePhase.Over) LocomotionMoveTo.Stop(world, self);
            if (!aboard) { Put(world, self, default); ws.Taxi = Entity.Null; ws.LastEnded = (SimInstant)world.SimulationTime; }
            if (ws.Sensor.IsValid) PostureNodes.Drop(world, ws.Sensor);
            ws.Sensor = default;
            ws.Phase = TaxiRidePhase.Ask;
            ws.Asked = 0; ws.Walking = 0;
            ws.Step = default;
        }

        private static void AskWhere(ref TaxiRideState ws, Entity self, EntityRepository world)
        {
            var config = new EqsSensor
            {
                BlueprintId = FindTripSpots.BlueprintId, Epoch = 1, SearchRadius = ws.MaxMetres, KeepOutRadius = ws.MinMetres,
                PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self, ContextSlot1 = self,
            };
            var child = EqsChildSensor.Ensure(world, self, SpotSite, in config);
            ws.Sensor = child.IsNull ? default : new EqsSensorHandle(child);
        }

        private static bool Answered(ref TaxiRideState ws, Entity self, EntityRepository world)
        {
            if (!ws.Sensor.IsValid || !world.IsAlive(ws.Sensor.ChildId)) { AskWhere(ref ws, self, world); return false; }   // ⭐ made at the end of the phase: asked again until it is there
            if (!world.HasComponent<EqsCognitiveBuffer>(ws.Sensor.ChildId)) return false;
            ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(ws.Sensor.ChildId);
            if (!buffer.IsReady) return false;
            var answer = buffer.GetSpanRO();
            answer = answer[..Math.Clamp(buffer.Count, 0, answer.Length)];
            if (!EqsTripSpot.TryRead(answer, 0, out _, out ws.Spot, out ws.Dropoff) || !EqsTripSpot.TryStart(answer, out ws.Pickup, out ws.Stand)) return false;
            PostureNodes.Drop(world, ws.Sensor);
            ws.Sensor = default;
            return true;
        }

        private static void Put(EntityRepository world, Entity self, in TaxiCall call)
        {
            if (!world.IsComponentTypeRegistered<TaxiCall>()) return;
            if (world.HasComponent<TaxiCall>(self)) world.SetComponent(self, call);
            else if (!call.Station.IsNull) world.AddComponent(self, call);
        }

        /// <summary>His day goes on where he went: his home is there now.</summary>
        private static void Settle(EntityRepository world, Entity self, Vector3 at)
        {
            if (!world.HasComponent<Fdp.Toolkit.Creatures.Home>(self)) return;
            var home = world.GetComponentRO<Fdp.Toolkit.Creatures.Home>(self);
            home.Centre = at;
            world.SetComponent(self, home);
        }

        private static bool His(EntityRepository world, Entity self, Entity taxi)
            => !taxi.IsNull && world.IsAlive(taxi) && world.HasComponent<TaxiJob>(taxi) && world.GetComponentRO<TaxiJob>(taxi) is { IsFree: false } job && job.Customer == self;

        private static Entity TaxiOf(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<TaxiJob>()) return Entity.Null;
            if (!ReferenceEquals(t_for, world) || t_taxis == null) { t_taxis = world.Query().With<TaxiJob>().Build(); t_for = world; }
            foreach (var t in t_taxis) if (His(world, self, t)) return t;
            return Entity.Null;
        }
    }
}
