using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13444</c> — a taxi's order: the district it cruises while it is free.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct TaxiDriverParams
    {
        /// <summary>How far round where it came on duty it cruises (m); 0 ⇒ <see cref="TaxiDriverBehavior.DefaultRadiusM"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("radius")] public float RadiusMetres;
        /// <summary>m/s; 0 ⇒ the type's own.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("speed")] public float Speed;
        /// <summary>Free this long with no fare it goes home to its station's garage (s); 0 ⇒ <see cref="TaxiDriverBehavior.DefaultHomeAfterSeconds"/>; below 0 ⇒ never.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("homeAfterSeconds")] public float HomeAfterSeconds;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct TaxiDriverState
    {
        public float RadiusMetres, Speed, HomeAfterSeconds;
        public Vector3 Centre;
        public byte Started, Issued, Tries;
        /// <summary>The fare he is working on (its number), the phase it was last in, and since when.</summary>
        public uint Fare;
        public TaxiPhase Phase;
        public double Since, NextStationAt;
        public CruiseLegState Cruise;
        /// <summary>⭐ The garage end of the day: out of it when he was made there, into it when he goes home.</summary>
        public GarageState Garage;
        public byte InGarage;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §3, §9.5, §9.6) — THE TAXI. Free, it cruises its district in traffic by the police car's own legs (<see cref="CruiseLegs"/>). A fare order on
    /// its <see cref="TaxiJob"/>: to the kerb point, stand until he sits, to where he wants to go, stand until he is out, free again. With nothing to do for long it goes home into its garage (<see cref="GarageNodes"/>).
    /// ⭐ T-9 — every road leg is SUMO's (<see cref="RoadUse.InTraffic"/>, never priority); only the garage end and the stand at the kerb are ours.
    /// ⭐ Parallel (R-4212): it writes only its own job and its own channel.
    /// </summary>
    public static class TaxiDriverBehavior
    {
        public const float DefaultRadiusM = 400f, DefaultHomeAfterSeconds = 600f;
        /// <summary>How near the kerb point it stops (m), and across how wide a street that is still there (m); how slow is standing (m/s); how near the street before his garage it is when he takes no more fares (m), and how far before the station that street is (m).</summary>
        public const float KerbM = 3f, AcrossM = 12f, StandsMps = 0.3f, ParkingM = 25f, StreetM = 10f;
        /// <summary>How long he waits at the kerb for a fare who does not come (s), stands after the fare got out (s), and looks for his station (s).</summary>
        public const double WaitSeconds = 120, MoveOffSeconds = 2, StationSeconds = 5;
        public const byte MaxTries = 5;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public TaxiDriverState Taxi; }

        [BehaviorResolver(BehaviorNames.TaxiDriver)]
        public static void Resolve(in TaxiDriverParams authored, ref Blackboard block, EntityRepository world, Entity self)
            => block.Taxi = new TaxiDriverState
            {
                RadiusMetres = authored.RadiusMetres > 0f ? authored.RadiusMetres : DefaultRadiusM, Speed = authored.Speed,
                HomeAfterSeconds = authored.HomeAfterSeconds == 0f ? DefaultHomeAfterSeconds : authored.HomeAfterSeconds,
            };

        [Behavior(BehaviorNames.TaxiDriver, Classes = new[] { "LandPlatform" }, Params = typeof(TaxiDriverParams), Categories = BehaviorCategory.Civilian, Description = "A taxi on duty: cruises its district, sign lit; takes the fares its station gives it.")]
        [BTreeDefinition(BehaviorNames.TaxiDriver, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Taxi, Drive);

        [SharedAiAction]
        public static NodeStatus Drive(ref TaxiDriverState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.IsComponentTypeRegistered<TaxiJob>()) return NodeStatus.Failure;
            var at = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            double now = world.SimulationTime;
            if (s.Started == 0) { Begin(ref s, self, world, at, now); return NodeStatus.Running; }
            if (!world.HasComponent<TaxiJob>(self)) return NodeStatus.Running;   // added at the end of the phase it began in

            var job = world.GetComponentRO<TaxiJob>(self);
            if (s.InGarage != 0)   // ⭐ made behind the shut door: out first, whatever it has been told meanwhile
            {
                var outStep = GarageNodes.Out(ref s.Garage, self, world);
                if (outStep == NodeStatus.Running) return NodeStatus.Running;
                s.InGarage = 0; s.Since = now;
            }
            if (job.Station.IsNull && now >= s.NextStationAt)   // an authored taxi belongs to the nearest station
            {
                s.NextStationAt = now + StationSeconds;
                var station = StationOf(world, self);
                if (!station.IsNull) { job.Station = station; world.SetComponent(self, job); }
            }
            if (job.Fare != s.Fare || job.Phase != s.Phase)   // ⭐ a new fare: whatever he was driving to is dropped
            {
                if (job.Fare != s.Fare) s.Cruise.HasLeg = 0;
                s.Fare = job.Fare; s.Phase = job.Phase; s.Since = now; s.Issued = 0; s.Tries = 0;
            }

            switch (job.Phase)
            {
                case TaxiPhase.Free:
                    if (s.HomeAfterSeconds > 0f && now - s.Since >= s.HomeAfterSeconds && !job.Station.IsNull && world.IsAlive(job.Station))
                    {
                        s.Garage = new GarageState { Garage = DroneHqs.BayPointOf(world, job.Station), Station = job.Station };
                        Enter(ref s, self, world, in job, TaxiPhase.GoingHome, now);
                        return NodeStatus.Running;
                    }
                    return CruiseLegs.Next(ref s.Cruise, self, world, at, s.Centre, s.RadiusMetres, s.Speed) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;

                case TaxiPhase.ToPickup:
                    if (!Wants(world, in job, self)) { Free(ref s, self, world, in job, now); return NodeStatus.Running; }
                    if (Leg(ref s, self, world, at, job.Pickup)) Enter(ref s, self, world, in job, TaxiPhase.Waiting, now);
                    return NodeStatus.Running;

                case TaxiPhase.Waiting:
                    if (RideNodes.IsIn(world, job.Customer, self))
                    {
                        if (!BoardingDoors.On(world, job.Customer, TraversalKind.EnterVehicle)) Enter(ref s, self, world, in job, TaxiPhase.ToDropoff, now);   // he sits, the door is shut behind him
                    }
                    else if (!Wants(world, in job, self) || now - s.Since > WaitSeconds && !BoardingDoors.On(world, job.Customer, TraversalKind.EnterVehicle)) Free(ref s, self, world, in job, now);
                    return NodeStatus.Running;

                case TaxiPhase.ToDropoff:
                    if (Leg(ref s, self, world, at, job.Dropoff)) Enter(ref s, self, world, in job, TaxiPhase.Dropping, now);
                    return NodeStatus.Running;

                case TaxiPhase.Dropping:
                    if (world.IsAlive(job.Customer) && (RideNodes.IsIn(world, job.Customer, self) || BoardingDoors.On(world, job.Customer, TraversalKind.ExitVehicle))) { s.Since = now; return NodeStatus.Running; }
                    if (now - s.Since >= MoveOffSeconds) Free(ref s, self, world, in job, now);
                    return NodeStatus.Running;

                case TaxiPhase.GoingHome:
                    if (Leg(ref s, self, world, at, DroneHqs.LaunchPointOf(world, job.Station, StreetM), ParkingM))   // ⭐ the street before the garage: SUMO's as far as the road goes
                        Enter(ref s, self, world, in job, TaxiPhase.Parking, now);
                    return NodeStatus.Running;

                default:   // Parking
                    if (GarageNodes.In(ref s.Garage, self, world) == NodeStatus.Failure) Free(ref s, self, world, in job, now);   // no garage, or its door gone: back to work
                    return NodeStatus.Running;
            }
        }

        private static void Begin(ref TaxiDriverState s, Entity self, EntityRepository world, Vector3 at, double now)
        {
            s.Started = 1; s.Centre = at; s.Since = now;
            var station = DroneHqs.HqOf(world, self);
            if (!world.HasComponent<TaxiJob>(self)) world.AddComponent(self, new TaxiJob { Station = station });
            else { var job = world.GetComponentRO<TaxiJob>(self); s.Fare = job.Fare; }
            if (station.IsNull || Flat(DroneHqs.BayPointOf(world, station), at) > 2f) return;
            s.InGarage = 1;
            s.Garage = new GarageState { Garage = at };
        }

        private static Entity StationOf(EntityRepository world, Entity self)
        {
            var own = DroneHqs.HqOf(world, self);
            return own.IsNull ? EmergencyDispatch.HqFor(world, self, TaxiDispatchBehavior.Hash) : own;
        }

        /// <summary>Does the fare still want this taxi: he lives, and his call stands.</summary>
        private static bool Wants(EntityRepository world, in TaxiJob job, Entity self)
            => TaxiCall.Of(world, job.Customer, out _) || RideNodes.IsIn(world, job.Customer, self);

        private static void Enter(ref TaxiDriverState s, Entity self, EntityRepository world, in TaxiJob job, TaxiPhase phase, double now)
        {
            var next = job;
            next.Phase = phase;
            world.SetComponent(self, next);
            s.Phase = phase; s.Since = now; s.Issued = 0; s.Tries = 0;
        }

        private static void Free(ref TaxiDriverState s, Entity self, EntityRepository world, in TaxiJob job, double now)
        {
            world.SetComponent(self, new TaxiJob { Station = job.Station, Fare = job.Fare, Phase = TaxiPhase.Free });
            s.Phase = TaxiPhase.Free; s.Since = now; s.Issued = 0; s.Tries = 0; s.Cruise.HasLeg = 0;
        }

        /// <summary>One road leg, SUMO's: true once it stands at the kerb point (or, for <paramref name="within"/> larger than that, is that near).</summary>
        private static bool Leg(ref TaxiDriverState s, Entity self, EntityRepository world, Vector3 at, Vector3 goal, float within = KerbM)
        {
            float off = Flat(at, goal);
            if (within > KerbM && off <= within) { LocomotionMoveTo.Stop(world, self); return true; }
            var status = s.Issued != 0 ? LocomotionMoveTo.Status(world, self) : NodeStatus.Failure;
            if (s.Issued != 0 && status == NodeStatus.Running) return false;
            // ⭐ SUMO ends the drive level with the kerb point, in whichever lane it was in: that is there. 📐 On a six-lane street it stood 6.6 m off and asked again for a minute
            if (s.Issued != 0 && Standing(world, self) && (off <= (status == NodeStatus.Success ? AcrossM : KerbM * 2f) || s.Tries >= MaxTries)) return true;
            if (s.Issued != 0 && !Standing(world, self)) return false;
            if (s.Issued != 0) s.Tries++;
            LocomotionMoveTo.Issue(world, self, goal, s.Speed > 0f ? s.Speed : 0f, KerbM, roadUse: CruiseLegs.Road(world), source: MoveSource.Order);
            s.Issued = 1;
            return false;
        }

        private static bool Standing(EntityRepository world, Entity self)
            => !world.HasComponent<SimVelocity>(self) || world.GetComponentRO<SimVelocity>(self).Linear.LengthSquared() <= StandsMps * StandsMps;

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();
    }
}
