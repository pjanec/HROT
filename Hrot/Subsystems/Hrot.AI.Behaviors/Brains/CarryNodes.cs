using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Behavior.Diagnostics;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>The params of <see cref="CarryNodes.PickUp"/>: whom, how, how fast to walk to him.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PickUpNodeParams
    {
        /// <summary>The man to pick up (resolved from the behaviour's <c>EntityRef</c> by its resolver).</summary>
        public Entity Casualty;
        /// <summary>Carried or dragged; <see cref="CarryMode.Seated"/> ⇒ dragged.</summary>
        public CarryMode Mode;
        /// <summary>Walking speed to him (m/s); 0 ⇒ <see cref="CarryNodes.DefaultSpeed"/>.</summary>
        public float Speed;
        /// <summary>Runtime: 1 while this node's walk to him is on the locomotion channel — never authored.</summary>
        [JsonIgnore] public byte Walking;
        /// <summary>Runtime: the interaction activation this node started (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Started;
        /// <summary>⭐ <c>CE-2152</c> R-e — runtime: how many walks to him this node issued; never authored.</summary>
        [JsonIgnore] public byte Walks;
    }

    /// <summary>The params of <see cref="CarryNodes.PutDown"/>: nothing authored — the man is the one the unit carries.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PutDownNodeParams
    {
        /// <summary>Runtime: the interaction activation this node started (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Started;
        /// <summary>⭐ <c>CE-2173</c> slice 3c — 1 ⇒ keep him (Success, nothing put down); set by <c>CarryCasualty</c>'s resolver from <c>keep</c>.</summary>
        [JsonIgnore] public byte Skip;
    }

    /// <summary>The params of <see cref="CarryNodes.LoadCasualty"/>: the vehicle to seat the carried man in, how fast to walk to it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct LoadCasualtyNodeParams
    {
        /// <summary>The vehicle (resolved from the behaviour's <c>EntityRef</c> by its resolver).</summary>
        public Entity Vehicle;
        /// <summary>Walking speed to the vehicle (m/s); 0 ⇒ <see cref="EmbarkNodes.DefaultSpeed"/>.</summary>
        public float Speed;
        /// <summary>Runtime: the man being loaded (remembered once put down) — never authored.</summary>
        [JsonIgnore] public Entity Casualty;
        /// <summary>Runtime: 1 while this node's walk to the vehicle is on the locomotion channel — never authored.</summary>
        [JsonIgnore] public byte Walking;
        /// <summary>Runtime: where that walk goes — never authored.</summary>
        [JsonIgnore] public Vector3 WalkTo;
        /// <summary>Runtime: the interaction activation this node started (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Started;
        /// <summary>Runtime: which action <see cref="Started"/> is (put down / embark) — never authored.</summary>
        [JsonIgnore] public ushort StartedAction;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2152</c> C-b (C6, R-2011; 📄 docs/DESIGN_Entity_Interactions.md §7.4.10) — a soldier picks up and puts down a man who is
    /// down. Two shared nodes (BTree, HSM, blueprint) in the shape of <see cref="EmbarkNodes"/>: walk on the locomotion channel, then ONE
    /// action on the interaction channel, and forward its answer once.
    /// <list type="bullet">
    ///   <item><description><see cref="PickUp"/> — walks to the casualty (through <see cref="LocomotionMoveTo"/>) until within
    ///   <see cref="PickUpRange"/>, STOPS the walk (so a following move node does not read its old Success as "arrived"), then runs
    ///   <see cref="PickUpExecutor"/> (action 9). Success = he is carried by this unit.</description></item>
    ///   <item><description><see cref="PutDown"/> — runs <see cref="PutDownExecutor"/> (action 10). Success = carrying nobody.</description></item>
    /// </list>
    /// ⛔ Neither writes embarkation state: <c>EmbarkationSystem</c> on the carrier's owner is the only applier.
    /// </summary>
    public static class CarryNodes
    {
        /// <summary>Walking speed to the casualty when the params give none (m/s).</summary>
        public const float DefaultSpeed = 3f;
        /// <summary>How close the carrier must stand to the casualty to pick him up (m) — <see cref="PickUpExecutor"/>'s reach.</summary>
        public const float PickUpRange = PickUpExecutor.DefaultReach;
        /// <summary>The walk's arrival radius (m): inside <see cref="PickUpRange"/>, short of his body.</summary>
        public const float WalkArrival = 1f;
        /// <summary>⭐ <c>CE-2152</c> R-e — a walk that ended this close to him, still out of reach, is walked again (m).</summary>
        public const float RewalkMetres = 6f;
        /// <summary>⭐ <c>CE-2152</c> R-e — at most this many walks to him per pick-up.</summary>
        public const int MaxWalks = 3;

        /// <summary>⭐ <c>CE-3932</c> — how near the carry-in-the-arms stop the walk ends (m).</summary>
        public const float ArmsStopArrival = 0.3f;

        [SharedAiAction]
        public static unsafe NodeStatus PickUp(ref PickUpNodeParams p, Entity self, EntityRepository world)
        {
            var casualty = p.Casualty;
            if (!world.IsAlive(casualty) || !Embarkation.IsPersonCarrier(world, self) || !world.HasComponent<SimTransform>(casualty))
            {
                EndWalk(ref p, self, world);
                return NodeStatus.Failure;
            }
            if (world.HasComponent<IsEmbarkedTag>(casualty))
            {
                bool mine = world.GetComponentRO<IsEmbarkedTag>(casualty).VehicleEntity == self;
                if (mine && p.Started != 0 && EmbarkNodes.OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdPickUp))
                {
                    // ⭐ CE-3932 — in his arms, still LIFTING him (PickUpExecutor.PickUpSeconds): stand there until the lift is done
                    if (world.GetComponentRO<InteractionChannel>(self).Status == NodeStatus.Running) return NodeStatus.Running;
                    EmbarkNodes.Release(world, self);
                }
                if (mine) { EndWalk(ref p, self, world); p.Started = 0; return NodeStatus.Success; }
                if (p.Started == 0) { EndWalk(ref p, self, world); return NodeStatus.Failure; }   // C-b4: someone else has him
            }
            if (!world.HasComponent<InteractionChannel>(self) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;

            // The pick-up this node started: forward its answer once.
            if (p.Started != 0 && EmbarkNodes.OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdPickUp))
            {
                ref var running = ref world.GetComponentRW<InteractionChannel>(self);
                if (running.Status == NodeStatus.Running) return NodeStatus.Running;
                var done = running.Status;
                EmbarkNodes.Release(world, self);
                p.Started = 0;
                return done;
            }
            p.Started = 0;

            var at = world.GetComponentRO<SimTransform>(self).Position;
            var him = world.GetComponentRO<SimTransform>(casualty).Position;
            bool arms = p.Mode == CarryMode.Carried && !Fdp.Toolkit.Combat.Items.IsMountable(world, casualty);   // ⛔ a weapon is picked up where it lies
            float range = arms ? PickUpExecutor.CarriedReach : PickUpRange;
            // ⭐ CE-3932 (unreal-ig's carry note B) — to take him in his ARMS he stops with the casualty's pelvis 1.2 m ahead and 0.55 m to his right
            Vector3 stop = arms ? Embarkation.ArmsCarryStop(at, him) : (Vector3)him;
            bool outOfReach = Vector3.Distance(at, him) > range;
            bool offStop = arms && p.Walks < MaxWalks && Vector3.Distance(at, stop) > ArmsStopArrival;   // in reach, not yet at the lift's spot
            if (outOfReach || offStop)
            {
                bool walkOn = true;
                if (p.Walking != 0)
                {
                    var walk = LocomotionMoveTo.Status(world, self);
                    if (walk == NodeStatus.Running) return NodeStatus.Running;
                    EndWalk(ref p, self, world);
                    // ⭐ CE-2152 R-e — 📐 measured live (ua-casualty-care): the medic arrived 1.7 m from the man (his body had been
                    //   nudged as he came) and the node gave up for good. Close, and not walked too often ⇒ walk to him again.
                    if (p.Walks >= MaxWalks || Vector3.Distance(at, him) > RewalkMetres)
                    {
                        if (outOfReach) return NodeStatus.Failure;   // still out of reach
                        walkOn = false;                              // ⭐ CE-3932 — in reach, walks spent: take him from here
                    }
                }
                if (walkOn)
                {
                    if (!LocomotionMoveTo.Issue(world, self, stop, p.Speed > 0f ? p.Speed : DefaultSpeed, arms ? ArmsStopArrival : WalkArrival, source: MoveSource.Casualty)) return NodeStatus.Failure;
                    p.Walking = 1;
                    p.Walks++;
                    return NodeStatus.Running;
                }
            }

            EndWalk(ref p, self, world);
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdPickUp);
            Unsafe.As<byte, PickUpParams>(ref channel.Params[0]) = new PickUpParams
            {
                Casualty = casualty,
                Mode = p.Mode == CarryMode.Carried ? CarryMode.Carried : CarryMode.Dragged,   // C-b3
                Reach = range,
            };
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        [SharedAiAction]
        public static NodeStatus PutDown(ref PutDownNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Skip != 0) return NodeStatus.Success;   // ⭐ CE-2173 slice 3c — keep carrying him
            if (p.Started != 0 && EmbarkNodes.OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdPutDown))
            {
                ref var running = ref world.GetComponentRW<InteractionChannel>(self);
                if (running.Status == NodeStatus.Running) return NodeStatus.Running;
                var done = running.Status;
                EmbarkNodes.Release(world, self);
                p.Started = 0;
                return done;
            }
            p.Started = 0;
            if (Embarkation.LoadOf(world, self).IsNull) return NodeStatus.Success;   // carrying nobody: nothing to put down
            if (!world.HasComponent<InteractionChannel>(self)) return NodeStatus.Failure;
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdPutDown);
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ <c>CE-2173</c> slice 3 (B10; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9) — a soldier carrying a man seats him in
        /// <paramref name="p"/>'s vehicle: walk to its boarding point (the man carried), put him down (action 10), then board HIM (action 1
        /// with <see cref="EmbarkParams.Passenger"/> = the man — <see cref="Embarkation.TryEmbark"/> seats an incapacitated man in a
        /// vehicle). Success = he is aboard the vehicle; carrying nobody to begin with = Success at once. ⭐ Not by boarding while
        /// carrying: that would nest him inside his carrier (measured, Air Operations §1).
        /// </summary>
        [SharedAiAction]
        public static unsafe NodeStatus LoadCasualty(ref LoadCasualtyNodeParams p, Entity self, EntityRepository world)
        {
            var vehicle = p.Vehicle;
            if (!world.IsAlive(vehicle) || !world.HasComponent<PassengerBuffer>(vehicle) || !world.HasComponent<SimTransform>(vehicle))
            {
                EndWalk(ref p, self, world);
                return NodeStatus.Failure;
            }
            if (!world.HasComponent<InteractionChannel>(self) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;

            // The action this node started: forward its answer once.
            if (p.Started != 0 && EmbarkNodes.OwnsInteraction(world, self, p.Started, p.StartedAction))
            {
                ref var running = ref world.GetComponentRW<InteractionChannel>(self);
                // ⭐ CE-15051 — the seating asks nothing while the loader stands out of range, and nobody walks him back: he was jostled a step away while he laid the man down
                bool outOfReach = running.Status == NodeStatus.Running && p.StartedAction == BehaviorConstants.ActionIdEmbark && OutOfReachOrDoor(world, self, vehicle, p.Casualty);
                if (running.Status == NodeStatus.Running && !outOfReach) return NodeStatus.Running;
                var done = running.Status;
                EmbarkNodes.Release(world, self);
                p.Started = 0;
                if (!outOfReach && done != NodeStatus.Success) return NodeStatus.Failure;
            }
            p.Started = 0;

            var load = Embarkation.LoadOf(world, self);
            if (!load.IsNull) p.Casualty = load;
            if (p.Casualty.IsNull) { EndWalk(ref p, self, world); return NodeStatus.Success; }   // carrying nobody: nothing to load
            if (!world.IsAlive(p.Casualty)) { EndWalk(ref p, self, world); return NodeStatus.Failure; }
            if (world.HasComponent<IsEmbarkedTag>(p.Casualty) && world.GetComponentRO<IsEmbarkedTag>(p.Casualty).VehicleEntity == vehicle)
            {
                EndWalk(ref p, self, world);
                HoldLoadingDoors(world, vehicle, p.Casualty);   // ⭐ CE-13308 — held until it drives off; asked in his name (a seated man always reaches)
                return NodeStatus.Success;                                                          // seated
            }

            float range = Embarkation.BoardingRange(world, vehicle);
            // ⭐ CE-13409 (Vehicle Appearance §6h) — to the casualty's own door, an ambulance's REAR; where the way there ends short but the vehicle is in reach, he is loaded from there, as before
            bool toDoor = p.Walking != AtTheVehicle && BoardingDoors.TryPointFor(world, p.Casualty, vehicle, SeatRole.Passenger, out var rear)
                          && Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position.AsVector3, rear) > LoadAtDoorM;
            if (toDoor || OutOfReachOrDoor(world, self, vehicle, p.Casualty))   // ⭐ CE-15051 (⭐ CE-13455 — at his door he is in reach) — carrying him, or he already lies there: the loader walks up to the vehicle
            {
                var point = BoardingDoors.PointFor(world, p.Casualty, vehicle);   // ⭐ CE-13409 — the CASUALTY's door: an ambulance's rear ones
                if (p.Walking != 0 && Vector3.Distance(point, p.WalkTo) <= EmbarkNodes.RewalkMetres)
                {
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
                    if (!OutOfReachOrDoor(world, self, vehicle, p.Casualty)) { p.Walking = AtTheVehicle; return NodeStatus.Running; }   // ⭐ CE-13409 (CE-13455)
                    p.Walking = 0;
                    // ⭐⭐ CE-13455 — the door MOVED while he walked (📐 ir-triage-transport: the ambulance was still settling into its stand when he set
                    //   off; its rear door came to rest 1.7 m on, inside RewalkMetres, so he ended 1.7 m short of it and outside the circle) ⇒ walk again,
                    //   to where it is now. ⛔ A door that stood still and was not reached still ends the order, as before — no endless walk.
                    if (Vector3.Distance(point, p.WalkTo) <= DoorMovedM) return NodeStatus.Failure;   // the walk ended and the vehicle is still out of reach
                }
                if (!LocomotionMoveTo.Issue(world, self, point, p.Speed > 0f ? p.Speed : EmbarkNodes.DefaultSpeed, 0.5f,
                        // ⭐ CE-13472 — nobody crouches along with a man in his arms. ⛔ A carrier who felt threatened did, at half the carry's pace (0.49 m/s, unreal-ig's wire), all the way to the ambulance
                        gait: Embarkation.CarriesInArms(world, self) ? MoveGait.Upright : MoveGait.Tactical, source: MoveSource.Casualty)) return NodeStatus.Failure;
                p.Walking = 1;
                p.WalkTo = point;
                return NodeStatus.Running;
            }

            EndWalk(ref p, self, world);
            HoldLoadingDoors(world, vehicle, self);   // ⭐ CE-13308 — the doors open before he goes in
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            if (!load.IsNull)
            {
                EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdPutDown);   // first: put him down beside the vehicle
                p.StartedAction = BehaviorConstants.ActionIdPutDown;
            }
            else
            {
                SeatIn(world, self, ref channel, vehicle, p.Casualty, SeatRange(world, self, vehicle, range));   // then: seat him (⭐ CE-13455 — from the door he stands at)
                p.StartedAction = BehaviorConstants.ActionIdEmbark;
            }
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13375</c> — <paramref name="self"/> boards ANOTHER man (<paramref name="man"/>) into <paramref name="vehicle"/>: the Embark action with
        /// <see cref="EmbarkParams.Passenger"/>. The one way to seat somebody else (<see cref="LoadCasualty"/>, the arrest).</summary>
        internal static unsafe void SeatIn(EntityRepository world, Entity self, ref InteractionChannel channel, Entity vehicle, Entity man, float range)
        {
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdEmbark);
            Unsafe.As<byte, EmbarkParams>(ref channel.Params[0]) = new EmbarkParams { VehicleEntity = vehicle, MaxBoardingRange = range, Passenger = man };
        }

        /// <summary>⭐ <c>CE-13395</c> — <paramref name="self"/> takes a lying portable <paramref name="item"/> (a weapon) into his first open station: the player's "Take", asked by a behaviour.</summary>
        internal static unsafe void Take(EntityRepository world, Entity self, ref InteractionChannel channel, Entity item)
        {
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdPickUp);
            Unsafe.As<byte, PickUpParams>(ref channel.Params[0]) = new PickUpParams { Casualty = item, Mode = CarryMode.Carried, Reach = PickUpExecutor.DefaultReach };
        }

        /// <summary>
        /// ⭐ <c>CE-13308</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1, SD-7) — asks the vehicle's arbiter to open (and hold) the
        /// doors a passenger goes in by (an ambulance's two rear leaves). A request on the bus, never a write; nothing is asked for a door already held, or of an
        /// aircraft. The arbiter shuts them when the vehicle drives off. Allocation-free.
        /// </summary>
        internal static void HoldLoadingDoors(EntityRepository world, Entity vehicle, Entity asker, int seat = -1)
        {
            if (!world.Bus.IsRegistered<OpeningRequestEvent>() || Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, vehicle)
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, vehicle, out var type)) return;
            var openings = VehicleOpeningsCatalog.Of(type);
            int mask = seat >= 0 ? VehicleOpeningsCatalog.ServingMask(openings, seat, SeatRole.Passenger) : VehicleOpeningsCatalog.ServingMask(openings, SeatRole.Passenger);
            bool known = world.IsComponentTypeRegistered<VehicleOpenings>() && world.HasComponent<VehicleOpenings>(vehicle);
            for (int i = 0; i < openings.Length; i++)
            {
                if ((mask & (1 << i)) == 0 || openings[i].Kind is not (Fdp.Toolkit.Tkb.Domain.OpeningKind.Door or Fdp.Toolkit.Tkb.Domain.OpeningKind.CargoDoor)) continue;
                if (known)
                {
                    ref readonly var state = ref world.GetComponentRO<VehicleOpenings>(vehicle);
                    if (state.IsOpenOrOpening(i) && state.Slots[i].CrewExposed) continue;   // already held open
                }
                world.Bus.Publish(new OpeningRequestEvent { Vehicle = vehicle, Man = asker, Verb = OpeningVerb.Lower, DoorPlus1 = (byte)(openings[i].Id + 1) });
            }
        }

        /// <summary>⭐ CE-13409 — how near the casualty's door the bearer lays him down (m); <see cref="AtTheVehicle"/>: he could get no nearer to it.</summary>
        private const float LoadAtDoorM = 1.5f;

        /// <summary>⭐ <c>CE-13455</c> — the door he walked to has moved by more than this (m) when his walk ends: he walks again, to where it is now.</summary>
        private const float DoorMovedM = 0.5f;
        private const byte AtTheVehicle = 2;

        private static bool OutOfReach(EntityRepository world, Entity self, Entity vehicle)
            => Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, world.GetComponentRO<SimTransform>(vehicle).Position) > Embarkation.BoardingRange(world, vehicle);

        /// <summary>⭐⭐ <c>CE-13455</c> — out of reach of the vehicle AND not at <paramref name="casualty"/>'s door. ⛔ The circle round the centre alone
        /// does not hold an ambulance's REAR door (📐 <c>ir-triage-transport</c>: the bearer at the rear, 5.6 m from the middle, the circle 5.5 m), so the
        /// walk CE-13409 sends him on ended "out of reach" and his order with it, the man in his arms. ⭐ The same rule as <c>Embark</c>'s own door (CE-13409).</summary>
        private static bool OutOfReachOrDoor(EntityRepository world, Entity self, Entity vehicle, Entity casualty)
            => OutOfReach(world, self, vehicle) && !AtCasualtysDoor(world, self, vehicle, casualty);

        private static bool AtCasualtysDoor(EntityRepository world, Entity self, Entity vehicle, Entity casualty)
            => !casualty.IsNull && BoardingDoors.TryPointFor(world, casualty, vehicle, SeatRole.Passenger, out var door)
               && Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position.AsVector3, door) <= LoadAtDoorM;

        /// <summary>⭐ <c>CE-13455</c> — the seating's range, measured from the loader: the circle, or from where he stands at the door.</summary>
        private static float SeatRange(EntityRepository world, Entity self, Entity vehicle, float range)
            => MathF.Max(range, Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, world.GetComponentRO<SimTransform>(vehicle).Position) + 1f);

        private static void EndWalk(ref LoadCasualtyNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Walking != 0) LocomotionMoveTo.Stop(world, self);
            p.Walking = 0;
        }

        /// <summary>Stops this node's walk (a new action instance, so the next move node starts afresh) — the channel is handed back.</summary>
        private static void EndWalk(ref PickUpNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Walking != 0) LocomotionMoveTo.Stop(world, self);
            p.Walking = 0;
        }
    }
}
