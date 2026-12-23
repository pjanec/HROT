using Fbt.Compiler;
using Fbt.Kernel;
using Fbt;
using Fdp.Core.CommandHierarchy;
using Fdp.Core.Jobs;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains.Objectives;
using Hrot.Map.Definitions.Behavior;
using System.Numerics;
using System.Runtime.InteropServices;
using System;
using static Hrot.AI.Behaviors.Brains.TreeNodeIds;

namespace Hrot.AI.Behaviors.Brains
{
    [StructLayout(LayoutKind.Sequential)]
    public struct AirDropParams
    {
        public Vector3 Point;
        public float Height, Speed, RunInDeg;
        public SimDuration Gap, MenAfter;
        public NetIds8 Manifest;
        public int Count;
        public byte BearingGiven;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AirDropState
    {
        /// <summary>0 plan the run · 1 to its start · 2 on it.</summary>
        public byte Stage;
        /// <summary>Runs begun; 1 once the ramp and the doors were asked open.</summary>
        public byte Passes, Opened;
        /// <summary>Which way the run goes.</summary>
        public Vector2 Dir;
        /// <summary>The manifest's item being dropped · vehicles and men out so far.</summary>
        public int Item, Vehicles, Men;
        public SimInstant LastOut, LastVehicle;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13163</c> (📄 docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.13; HD-7, §11.8 B2–B4, R-2, R-3) — a transport aircraft's DROP: it flies to the start of a straight run over the drop zone, then along it, and is its own dispatcher:
    /// each load of the authored manifest leaves when the aircraft passes that load's release point (<see cref="ReleasePoint.For"/>, by its own canopy, the wind and the speed) and the gap since the one before has passed — the rigged vehicles over the
    /// ramp (<see cref="ExitKind.RollOut"/>), the men by the two para doors in turn. A run flown too far off its line, or past a release point, is flown again, at most <see cref="MaxPasses"/> times. Done when the manifest is empty. It writes only
    /// itself: the releases are made after the brains' phase, through the paths a dismount already uses.
    /// </summary>
    public static class AirDropBehavior
    {
        public const int MaxPasses = 3;
        /// <summary>The run's length before the point, and how far past it the aircraft aims (m) · on the line within this (m) · a release point missed by more than this means another run (m) · the ramp and the doors are asked open this long before the first release (s).</summary>
        public const float RunInM = 4000f, RunOutM = 6000f, OnLineM = 100f, MissedM = 200f, OpenBeforeSeconds = 8f;
        /// <summary>How long it waits for a rigged vehicle standing within this of it to be aboard (s, m).</summary>
        private const float LoadedSeconds = 5f, NearM = 25f;
        /// <summary>The men's landing ring round the point (m).</summary>
        public const float RingM = 30f;
        private const float DefaultHeight = 400f, DefaultGap = 1f, DefaultMenAfter = 8f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public AirDropParams Order; public AirDropState State; }

        [BehaviorResolver(BehaviorNames.AirDrop)]
        public static void Resolve(in AirDropParamsJsonDto a, ref Blackboard block, EntityRepository world, Entity self)
        {
            var p = new AirDropParams
            {
                Point = a.DropZone, Height = a.Height > 0f ? a.Height : DefaultHeight, Speed = a.Speed,
                Gap = (SimDuration)(a.GapSeconds > 0f ? a.GapSeconds : DefaultGap), MenAfter = (SimDuration)(a.MenAfterSeconds > 0f ? a.MenAfterSeconds : DefaultMenAfter),
                RunInDeg = a.RunInDeg ?? 0f, BearingGiven = a.RunInDeg.HasValue ? (byte)1 : (byte)0,
            };
            if (p.Speed <= 0f && world.HasComponent<FlightParams>(self)) p.Speed = 1.35f * world.GetComponentRO<FlightParams>(self).StallSpeedMps;
            p.Count = ObjectiveTargets.Fill(a.Manifest, ref p.Manifest);
            block.Order = p; block.State = default;
        }

        [Behavior(BehaviorNames.AirDrop, Classes = new[] { "CargoPlane" }, Params = typeof(AirDropParamsJsonDto), Description = "A transport aircraft flies a drop run over a point and releases vehicles and men by parachute.")]
        [BTreeDefinition(BehaviorNames.AirDrop, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>().StatefulAction(bb => bb.Order, bb => bb.State, Drop);

        [SharedAiAction]
        public static NodeStatus Drop(ref AirDropParams p, ref AirDropState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<SimVelocity>(self)) return NodeStatus.Failure;
            double now = HitModel.Now(world);
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position, v3 = world.GetComponentRO<SimVelocity>(self).Linear;
            var point = new Vector2(p.Point.X, p.Point.Y);
            var from = new Vector2(at.X, at.Y) - point;
            switch (ws.Stage)
            {
                case 0:
                {
                    // a vehicle placed in the hold is Aboard only after its own first step: not there yet is not "gone"
                    if (ws.LastOut == SimInstant.Zero) ws.LastOut = (SimInstant)Math.Max(now, 1e-3);
                    if (ws.Passes == 0 && now - (double)ws.LastOut < LoadedSeconds && NotLoadedYet(world, self, in p, at)) return NodeStatus.Running;
                    if (!Next(world, self, in p, ref ws, out _, out _)) return NodeStatus.Success;   // nothing (left) to drop
                    if (ws.Passes == MaxPasses) return NodeStatus.Failure;
                    ws.Passes++; ws.Opened = 0;
                    ws.Dir = Bearing(world, in p, from);
                    // already on the line, far enough back and flying it ⇒ straight on; else to the run's start
                    float back = -Vector2.Dot(from, ws.Dir), aside = MathF.Abs(from.X * ws.Dir.Y - from.Y * ws.Dir.X);
                    var v = new Vector2(v3.X, v3.Y);
                    bool there = back >= 0.4f * RunInM && aside <= OnLineM && v.LengthSquared() > 1f && Vector2.Dot(Vector2.Normalize(v), ws.Dir) > 0.98f;
                    if (there) return Run(world, self, in p, ref ws);
                    var start = point - ws.Dir * (RunInM + 2f * Radius(world, self));   // it arrives within a turn of the point: room to line up
                    if (!LocomotionMoveTo.Issue(world, self, new Vector3(start, p.Point.Z + p.Height), p.Speed, AirOrderNodes.DefaultArrivalRadius)) return NodeStatus.Failure;
                    ws.Stage = 1;
                    return NodeStatus.Running;
                }
                case 1:
                {
                    var s = LocomotionMoveTo.Status(world, self);
                    return s == NodeStatus.Success ? Run(world, self, in p, ref ws) : s;
                }
            }

            // ── on the run: the dispatcher ──
            float along = Vector2.Dot(from, ws.Dir), off = MathF.Abs(from.X * ws.Dir.Y - from.Y * ws.Dir.X);
            if (!Next(world, self, in p, ref ws, out var load, out bool vehicle)) return NodeStatus.Success;
            float release = ReleaseAlong(world, self, in p, in ws, load, vehicle, new Vector2(v3.X, v3.Y), at.Z - p.Point.Z, out var land);
            if (ws.Opened == 0 && along >= release - OpenBeforeSeconds * p.Speed) { ws.Opened = 1; After(world, OpenUp.Instance, self, 0, 0L); }
            if (along < release) return NodeStatus.Running;
            bool first = ws.Vehicles + ws.Men == 0;
            if (first && (off > OnLineM || along > release + MissedM)) { ws.Stage = 0; return NodeStatus.Running; }   // not over the zone: round again
            if (!first && now - (double)ws.LastOut < p.Gap) return NodeStatus.Running;
            if (!vehicle && ws.Vehicles > 0 && now - (double)ws.LastVehicle < p.MenAfter) return NodeStatus.Running;

            if (vehicle) { After(world, RollOut.Instance, load, 0, 0L); ws.Vehicles++; ws.LastVehicle = (SimInstant)now; ws.Item++; }
            else { After(world, JumpOut.Instance, load, ws.Men & 1, Pack(land)); ws.Men++; }
            ws.LastOut = (SimInstant)now;
            return NodeStatus.Running;
        }

        private static NodeStatus Run(EntityRepository world, Entity self, in AirDropParams p, ref AirDropState ws)
        {
            var beyond = new Vector2(p.Point.X, p.Point.Y) + ws.Dir * RunOutM;
            if (!LocomotionMoveTo.Issue(world, self, new Vector3(beyond, p.Point.Z + p.Height), p.Speed, AirOrderNodes.DefaultArrivalRadius, dropRun: true)) return NodeStatus.Failure;
            ws.Stage = 2;
            return NodeStatus.Running;
        }

        private static float Radius(EntityRepository world, Entity self) => world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self).TurnRadius : 800f;

        private static Vector2 Bearing(EntityRepository world, in AirDropParams p, Vector2 from)
        {
            if (p.BearingGiven != 0) { float a = p.RunInDeg * MathF.PI / 180f; return new Vector2(MathF.Sin(a), MathF.Cos(a)); }
            var wind = Fdp.Toolkit.Weather.WeatherField.WindAt(world, p.Point + new Vector3(0f, 0f, p.Height));
            return wind.LengthSquared() > 1f ? -Vector2.Normalize(wind) : from.LengthSquared() > 1f ? -Vector2.Normalize(from) : Vector2.UnitX;
        }

        /// <summary>The next load: a rigged vehicle standing in this aircraft's hold, or the next living man aboard of the manifest's man / unit. Items with nothing left are passed over; false = the manifest is empty.</summary>
        private static bool Next(EntityRepository world, Entity self, in AirDropParams p, ref AirDropState ws, out Entity load, out bool vehicle)
        {
            load = Entity.Null; vehicle = false;
            for (; ws.Item < p.Count; ws.Item++)
            {
                var e = new EntityRef(p.Manifest[ws.Item]).Resolve(world);
                if (e.IsNull || !world.IsAlive(e)) continue;
                if (world.HasComponent<UnitRoster>(e))
                {
                    var roster = world.GetComponentRO<UnitRoster>(e);
                    int best = int.MaxValue;
                    for (int i = 0; i < roster.Count && i < UnitRoster.Capacity; i++)
                    {
                        var m = roster.SubordinateEntities[i];
                        int seat = SeatIn(world, m, self);
                        if (seat >= 0 && seat < best && Injury.IsInTheFight(world, m)) { best = seat; load = m; }
                    }
                    if (load.IsNull) continue;
                    return true;
                }
                if (CargoRig.Holds(world, e)) { if (StandsIn(world, e, self)) { load = e; vehicle = true; return true; } continue; }
                if (SeatIn(world, e, self) >= 0) { load = e; return true; }
            }
            return false;
        }

        private static bool NotLoadedYet(EntityRepository world, Entity self, in AirDropParams p, Vector3 at)
        {
            for (int i = 0; i < p.Count; i++)
            {
                var e = new EntityRef(p.Manifest[i]).Resolve(world);
                if (e.IsNull) return true;                                                       // not created here yet
                if (CargoRig.Holds(world, e) && !StandsIn(world, e, self) && !world.HasComponent<Descent>(e) && world.HasComponent<SimTransform>(e)
                    && Vector3.Distance(world.GetComponentRO<SimTransform>(e).Position, at) < NearM) return true;
            }
            return false;
        }

        private static bool StandsIn(EntityRepository world, Entity vehicle, Entity carrier)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(vehicle)
               && world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(vehicle).Frame.Resolve(world) == carrier;

        private static int SeatIn(EntityRepository world, Entity man, Entity carrier)
            => !man.IsNull && world.IsAlive(man) && AirHolds.CarrierOf(world, man) == carrier ? Math.Max(0, Embarkation.SlotOf(world, man, carrier)) : -1;

        /// <summary>How far along the run (m from the point) the aircraft must be for this load to come down on its place: the vehicles one gap of flight apart about the point, men after vehicles as soon as they may (they fly to their ring), a stick
        /// alone one gap apart about the point.</summary>
        private static float ReleaseAlong(EntityRepository world, Entity self, in AirDropParams p, in AirDropState ws, Entity load, bool vehicle, Vector2 v, float height, out Vector2 land)
        {
            var point = new Vector2(p.Point.X, p.Point.Y);
            float spacing = p.Speed * (float)p.Gap;
            int nth = vehicle ? ws.Vehicles : ws.Men;
            int of = vehicle ? Vehicles(world, in p) : ws.Vehicles > 0 ? 0 : ws.Men + MenAboard(world, self, in p, ws.Item);
            float ring = 2f * MathF.PI * nth * 0.382f;   // the golden angle: any number of men spread evenly
            bool after = !vehicle && ws.Vehicles > 0;
            land = vehicle ? point + ws.Dir * ((nth - 0.5f * (of - 1)) * spacing) : point + new Vector2(MathF.Cos(ring), MathF.Sin(ring)) * RingM + (after ? Vector2.Zero : ws.Dir * ((nth - 0.5f * (of - 1)) * spacing));
            if (after) return float.MinValue;
            var wind = Fdp.Toolkit.Weather.WeatherField.WindAt(world, p.Point + new Vector3(0f, 0f, 0.5f * height));
            var chute = vehicle
                ? new ParachuteDto { Canopy = CanopyKind.Round, SinkMps = world.GetComponentRO<CargoRig>(load).Sink, OpenSeconds = CargoDrop.OpenSeconds }
                : ParachuteModel.Of(world, load, CanopyKind.NoCanopy);
            return Vector2.Dot(ReleasePoint.For(land, height, chute, wind, v) - point, ws.Dir);
        }

        /// <summary>The living men still aboard of the manifest's items from <paramref name="item"/> on.</summary>
        private static int MenAboard(EntityRepository world, Entity self, in AirDropParams p, int item)
        {
            int n = 0;
            for (; item < p.Count; item++)
            {
                var e = new EntityRef(p.Manifest[item]).Resolve(world);
                if (e.IsNull || !world.IsAlive(e)) continue;
                if (!world.HasComponent<UnitRoster>(e)) { if (SeatIn(world, e, self) >= 0) n++; continue; }
                var roster = world.GetComponentRO<UnitRoster>(e);
                for (int i = 0; i < roster.Count && i < UnitRoster.Capacity; i++)
                    if (SeatIn(world, roster.SubordinateEntities[i], self) >= 0 && Injury.IsInTheFight(world, roster.SubordinateEntities[i])) n++;
            }
            return n;
        }

        private static int Vehicles(EntityRepository world, in AirDropParams p)
        {
            int n = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var e = new EntityRef(p.Manifest[i]).Resolve(world);
                if (!e.IsNull && world.IsAlive(e) && world.IsComponentTypeRegistered<CargoRig>() && world.HasComponent<CargoRig>(e)) n++;
            }
            return Math.Max(1, n);
        }

        // ── what happens to others: after the brains' phase ──

        private static void After(EntityRepository world, IPhaseFollowUp what, Entity e, int code, long arg)
        {
            if (ParallelReadCheck.Defers(world)) ParallelReadCheck.CurrentBatch!.Later(what, e, code, arg); else what.Apply(world, e, code, arg);
        }

        /// <summary>A landing point in one number: x and y in centimetres.</summary>
        private static long Pack(Vector2 at) => ((long)(int)MathF.Round(at.X * 100f) << 32) | (uint)(int)MathF.Round(at.Y * 100f);
        private static Vector2 Unpack(long v) => new((int)(v >> 32) / 100f, (int)(v & 0xFFFFFFFF) / 100f);

        /// <summary>A vehicle leaves over the ramp: the carrier's release, applied by the node that owns the vehicle's position.</summary>
        private sealed class RollOut : IPhaseFollowUp
        {
            public static readonly RollOut Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
            {
                if (!repo.IsAlive(e) || !repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e)) return;
                Embarkation.ExitIntoDescent(repo, e, repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(e).Frame.Resolve(repo), ExitKind.RollOut, 0, default, HitModel.Now(repo));
            }
        }

        /// <summary>A man leaves by a para door, his landing point with him: the order a dismount gives.</summary>
        private sealed class JumpOut : IPhaseFollowUp
        {
            public static readonly JumpOut Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
            {
                if (!repo.IsAlive(e) || !repo.Bus.IsRegistered<DisembarkEntityCommand>()) return;
                var at = Unpack(arg);
                float z = Fdp.Toolkit.World.WorldQuery.Of(repo)?.GroundHeightAt(at.X, at.Y) ?? 0f;
                repo.Bus.Publish(new DisembarkEntityCommand { Passenger = e, Vehicle = AirHolds.CarrierOf(repo, e), Exit = ExitKind.JumpOut, AnchorIndex = (byte)code, Target = new Vector3(at, z) });
            }
        }

        /// <summary>The ramp and the para doors, asked open by the first man aboard (the arbiter takes a request from a man in the vehicle).</summary>
        private sealed class OpenUp : IPhaseFollowUp
        {
            public static readonly OpenUp Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
            {
                if (!repo.IsAlive(e) || !repo.HasComponent<PassengerBuffer>(e) || !repo.Bus.IsRegistered<OpeningRequestEvent>()) return;
                var riders = repo.GetComponentRO<PassengerBuffer>(e);
                if (riders.Count == 0 || !CombatTkb.TryGetTemplate(repo, e, out var type) || type.GetDescriptor<VehicleOpeningsDto>() is not { } ways) return;
                foreach (var way in ways.Openings)
                    if (way.Kind is OpeningKind.Ramp or OpeningKind.Door)
                        repo.Bus.Publish(new OpeningRequestEvent { Vehicle = e, Man = riders.Passengers[0], Verb = OpeningVerb.Lower, DoorPlus1 = (byte)(way.Id + 1) });
            }
        }
    }
}
