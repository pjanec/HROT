using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using FDP.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13444</c> S-2 — a car at a garage: the garage it was told, what the terrain answered, and how far it has got.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct GarageState
    {
        /// <summary>A point in the garage (or at its door).</summary>
        public Vector3 Garage;
        /// <summary>A station the car goes back into the stock of; Null = it is only put away.</summary>
        public Entity Station;
        /// <summary>m/s; 0 ⇒ <see cref="GarageNodes.DefaultSpeed"/>.</summary>
        public float Speed;
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        public Entity Door;
        public Vector3 DoorAt, Inside, Outside;
        /// <summary><see cref="GarageNodes"/>' step: 0 asking, 1 to the apron, 2 through the door, 3 the door shuts, 4 done.</summary>
        public byte Step;
        public byte Issued, Tries;
        public double ToldAt;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> S-2 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.3; 🔒 user: <i>"drive the car into the garage, and remove the car after the garage door has closed, so that removal is not
    /// visually distracting, and the reverse operation when we are creating the car"</i>) — THE garage end of a drive, for ANY car and ANY garage: a taxi at its station, a household's car at its house.
    /// <list type="bullet">
    ///   <item><description><see cref="Out"/> — from where it was made, behind the shut door, straight out; the door opens for it (the mover's door passage, CE-13292) and is shut behind it. Success = clear of the
    ///   door and told to shut: the car goes on with its trip.</description></item>
    ///   <item><description><see cref="In"/> — to the apron, in through the door, the door shut, and only once it IS shut the car and everybody in it are gone (into <see cref="GarageState.Station"/>'s stock when it
    ///   is a station's). ⛔ Never while the door is open: it keeps asking, it never disappears in view.</description></item>
    /// </list>
    /// ⭐ Parallel (R-4212): a node writes its own car; the door is a command, the removal a follow-up of the phase.
    /// </summary>
    public static class GarageNodes
    {
        public const float DefaultSpeed = 3f;
        /// <summary>The ask's site; how near its place a car has arrived (m); how often a shut door is asked for again (s); how many times a move is tried.</summary>
        public const int GarageSite = 0x13444002;
        public const float ArriveM = 0.6f, ShutAgainSeconds = 3f;
        public const byte MaxTries = 5;
        /// <summary>The car's tail is this far clear of the door line before the door is told to shut (m).</summary>
        public const float ClearM = 0.4f;

        [SharedAiAction]
        public static NodeStatus Out(ref GarageState s, Entity self, EntityRepository world)
        {
            if (s.Step == 4) return NodeStatus.Success;
            if (!Known(ref s, self, world, out var failed)) return failed ? NodeStatus.Failure : NodeStatus.Running;
            if (s.Step < 2) s.Step = 2;   // it starts inside: straight through
            var way = OutWay(in s);
            float past = Vector2.Dot(Flat(Position(world, self)) - Flat(s.DoorAt), way) - Length(world, self) * 0.5f;
            if (past >= ClearM)
            {
                Shut(world, s.Door, self);
                s.Step = 4;
                return NodeStatus.Success;
            }
            return Drive(ref s, self, world, s.Outside) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
        }

        [SharedAiAction]
        public static NodeStatus In(ref GarageState s, Entity self, EntityRepository world)
        {
            if (s.Step == 4) return NodeStatus.Success;
            if (!Known(ref s, self, world, out var failed)) return failed ? NodeStatus.Failure : NodeStatus.Running;
            var at = Flat(Position(world, self));
            float length = Length(world, self);
            float depth = GarageEnds.DepthInside(Flat(s.DoorAt), OutWay(in s), at, length);
            if (s.Step < 2)   // ⭐ first straight before the door: a car that comes along the street cannot turn in the doorway
            {
                if (depth > 0f) s.Step = 2;
                else
                {
                    var step = Drive(ref s, self, world, s.Outside);
                    if (step == NodeStatus.Failure) return NodeStatus.Failure;
                    if (step == NodeStatus.Running) return NodeStatus.Running;
                    s.Step = 2; s.Issued = 0; s.Tries = 0;
                }
            }
            double now = world.SimulationTime;
            if (s.Step == 2)
            {
                var step = Drive(ref s, self, world, s.Inside);
                if (step == NodeStatus.Failure) return NodeStatus.Failure;
                if (step == NodeStatus.Running) return NodeStatus.Running;
                if (depth < 0f) { s.Issued = 0; return ++s.Tries > MaxTries ? NodeStatus.Failure : NodeStatus.Running; }   // its tail is in the doorway
                s.Step = 3; s.ToldAt = 0;
            }
            if (!IsShut(world, s.Door))
            {
                if (s.ToldAt <= 0 || now - s.ToldAt >= ShutAgainSeconds) { Shut(world, s.Door, self); s.ToldAt = Math.Max(now, 1e-3); }
                return NodeStatus.Running;
            }
            s.Step = 4;
            if (ParallelReadCheck.Defers(world)) ParallelReadCheck.CurrentBatch!.Later(PutAwayAfterPhase.Instance, self, 0, (long)s.Station.PackedValue);
            else PutAway(world, self, s.Station);
            return NodeStatus.Success;
        }

        /// <summary>The garage, asked of the terrain once (the muscle answers; a brain reads no terrain, R-3151).</summary>
        private static bool Known(ref GarageState s, Entity self, EntityRepository world, out bool failed)
        {
            failed = false;
            if (s.Step > 0) { if (world.IsAlive(s.Door)) return true; failed = true; return false; }
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref s.Sensor, ref s.LastAnswerTick, FindGarageEnd.BlueprintId, GarageSite, GarageEnds.WithinM, self, s.Garage, out var answer)) return false;
            if (!GarageEndGenerator.TryRead(answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, answer.GetSpanRO().Length)], out s.Door, out s.DoorAt, out s.Inside, out s.Outside))
            {
                Fdp.Core.Logging.FdpLog<GarageNodesLog>.Warn($"Garage: no Garage door near ({s.Garage.X:0.0}, {s.Garage.Y:0.0}). (entity {self.Index})");
                failed = true;
                return false;
            }
            s.Step = 1;
            return true;
        }

        /// <summary>Its own slow driving (never SUMO's: a garage is off the net) to <paramref name="goal"/>: Success = there, or stopped within twice the arrival of it.</summary>
        private static NodeStatus Drive(ref GarageState s, Entity self, EntityRepository world, Vector3 goal)
        {
            if (s.Issued != 0)
            {
                var status = LocomotionMoveTo.Status(world, self);
                if (status == NodeStatus.Running) return NodeStatus.Running;
                float off = Vector2.Distance(Flat(Position(world, self)), Flat(goal));
                if (status == NodeStatus.Success || off <= ArriveM * 2f) return NodeStatus.Success;
                if (++s.Tries > MaxTries) return NodeStatus.Failure;
            }
            if (!LocomotionMoveTo.Issue(world, self, goal, s.Speed > 0f ? s.Speed : DefaultSpeed, ArriveM, MoveGait.Keep, source: LocomotionMoveTo.OrderSource(world, self))) return NodeStatus.Failure;
            s.Issued = 1;
            return NodeStatus.Running;
        }

        /// <summary>Is the door shut, as this node sees it (a destroyed one never is).</summary>
        public static bool IsShut(EntityRepository world, Entity door)
            => world.IsAlive(door) && world.HasComponent<DoorState>(door) && world.GetComponentRO<DoorState>(door).State is TerrainDoorState.Closed or TerrainDoorState.Locked;

        /// <summary>⭐ G5 — THE one "shut it behind you": told to the door's owner.</summary>
        public static void Shut(EntityRepository world, Entity door, Entity actor)
        {
            if (!door.IsNull && world.IsAlive(door) && world.Bus.IsRegistered<DoorCommandEvent>())
                world.Bus.Publish(new DoorCommandEvent { Door = door, Verb = DoorVerb.Close, Actor = actor });
        }

        /// <summary>⭐ The car and everybody in it leave the world; <paramref name="station"/> (when given) has one more of its type. Serial code only.</summary>
        public static void PutAway(EntityRepository world, Entity car, Entity station)
        {
            if (!world.IsAlive(car) || world.GetLifecycleState(car) == EntityLifecycle.TearDown) return;
            if (!station.IsNull && world.IsAlive(station) && world.IsComponentTypeRegistered<DroneStock>() && world.HasComponent<DroneStock>(station)
                && world.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(car))
            {
                var stock = world.GetComponentRO<DroneStock>(station);
                if (DroneStocks.Put(ref stock, (long)world.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(car).TkbType, recovered: true)) world.SetComponent(station, stock);
            }
            ShipToShore.RemoveWithRiders(world, car, "driver and riders of a car put away in its garage", "car put away in its garage");
        }

        private sealed class PutAwayAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly PutAwayAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => PutAway(repo, e, new Entity((ulong)arg));
        }

        private static Vector2 OutWay(in GarageState s) => Vector2.Normalize(Flat(s.Outside) - Flat(s.Inside));
        private static Vector3 Position(EntityRepository world, Entity e) => world.GetComponentRO<SimTransform>(e).Position;
        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
        private static float Length(EntityRepository world, Entity car)
            => world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() && world.HasComponent<global::CarKinem.Core.VehicleParams>(car) ? world.GetComponentRO<global::CarKinem.Core.VehicleParams>(car).Length : 5f;

        private sealed class GarageNodesLog { }
    }

    /// <summary>⭐ <c>CE-13444</c> S-2 — the order: the garage (a point in it); <c>LeaveGarage</c> with none ⇒ the one the car stands in.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct GarageParams
    {
        [System.Text.Json.Serialization.JsonPropertyName("garage")] public Fdp.Toolkit.Replication.PointLink Garage;
        [System.Text.Json.Serialization.JsonPropertyName("speed")] public float Speed;
    }

    /// <summary>⭐ <c>CE-13444</c> S-2 — <c>LeaveGarage</c> and <c>EnterGarage</c>, the garage end as two library behaviours (an operator, a trigger, a trip).</summary>
    public static class GarageBehaviors
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public GarageState Garage; }

        [BehaviorResolver(BehaviorNames.LeaveGarage)]
        public static void ResolveLeave(in GarageParams authored, ref Blackboard block, EntityRepository world, Entity self)
            => block.Garage = new GarageState
            {
                Garage = (Vector3)authored.Garage != Vector3.Zero ? authored.Garage : world != null && world.IsAlive(self) && world.HasComponent<SimTransform>(self) ? (Vector3)world.GetComponentRO<SimTransform>(self).Position : default,
                Speed = authored.Speed,
            };

        [BehaviorResolver(BehaviorNames.EnterGarage)]
        public static void ResolveEnter(in GarageParams authored, ref Blackboard block, EntityRepository world, Entity self)
            => block.Garage = new GarageState { Garage = authored.Garage, Speed = authored.Speed };

        [Behavior(BehaviorNames.LeaveGarage, Classes = new[] { "LandPlatform" }, Params = typeof(GarageParams), Categories = BehaviorCategory.Civilian, Description = "Drives out of the garage it stands in; the door shuts behind it.")]
        [BTreeDefinition(BehaviorNames.LeaveGarage, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildLeave() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Garage, GarageNodes.Out);

        [Behavior(BehaviorNames.EnterGarage, Classes = new[] { "LandPlatform" }, Params = typeof(GarageParams), Categories = BehaviorCategory.Civilian, Description = "Drives into a garage; once the door is shut the car and its people are gone.")]
        [BTreeDefinition(BehaviorNames.EnterGarage, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildEnter() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Garage, GarageNodes.In);
    }
}
