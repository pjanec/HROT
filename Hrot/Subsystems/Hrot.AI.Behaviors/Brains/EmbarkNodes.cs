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
    /// <summary>The params of <see cref="EmbarkNodes.Embark"/>: which vehicle, how fast to walk to it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EmbarkNodeParams
    {
        /// <summary>The vehicle to board (resolved from the behaviour's <c>EntityRef</c> by its resolver).</summary>
        public Entity Vehicle;
        /// <summary>Walking speed (m/s); 0 ⇒ <see cref="EmbarkNodes.DefaultSpeed"/>.</summary>
        public float Speed;

        /// <summary>⭐⭐ <c>CE-13359</c> (R-4465) — HOW he goes, carried from the authored order (🔒 user: <i>"it's part of the order"</i>).
        /// <c>Upright</c> is the ordered dash — the under-fire reflex does not keep an upright move, so he does not bound on the way to the gun.
        /// Default <c>Tactical</c>: an order that does not say behaves as before, and the setting ends when the order does.</summary>
        public Fdp.Toolkit.Behavior.Components.MoveGait Gait;
        /// <summary>Runtime: 1 while this node's walk to the boarding point is on the locomotion channel — never authored.</summary>
        [JsonIgnore] public byte Walking;
        /// <summary>Runtime: where that walk goes (re-issued when the vehicle moved) — never authored.</summary>
        [JsonIgnore] public Vector3 WalkTo;
        /// <summary>Runtime: the interaction activation this node started (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Started;
        /// <summary>⭐ <c>CE-2176</c> — the seat role to take: Passenger (0) rides; Gunner MANS a crew weapon (<c>ManWeapon</c>,
        /// Weapon Systems §4b). Appended.</summary>
        public Fdp.Toolkit.Behavior.Components.SeatRole Role;
        /// <summary>⭐ WS-6 — runtime: how many walks to the boarding point this node issued; never authored. Appended.</summary>
        [JsonIgnore] public byte Walks;
        /// <summary>⭐ CE-3866 — runtime: the gap to the boarding point when the last walk was issued (a swimmer closing it keeps walking); never authored. Appended.</summary>
        [JsonIgnore] public float Gap;
    }

    /// <summary>The params of <see cref="EmbarkNodes.Disembark"/>: the vehicle is the one the unit is aboard; HOW he leaves is authored
    /// (zero = step out beside the hull).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DisembarkNodeParams
    {
        /// <summary>Runtime: the interaction activation this node started (0 = none) — never authored.</summary>
        [JsonIgnore] public uint Started;
        /// <summary>⭐ CE-1118 H-1 (Airborne Insertion §6.5 D-18) — step out, down the rope, or out of the door. Appended.</summary>
        public Fdp.Toolkit.Motion.ExitKind Exit;
        /// <summary>⭐ H-1 — which rope or door. Appended.</summary>
        public byte AnchorIndex;
        /// <summary>⭐ H-1 — a jumper's landing point (zero = none): his <c>Descent.Target</c>. Appended.</summary>
        public Vector3 Landing;
        /// <summary>⭐ CE-15033 — runtime: the place clear of the door he steps to once he is out of a cabin (<see cref="CabinNodes.StepClear"/>), and whether it waits (1) or he walks (2). Never authored. Appended.</summary>
        [JsonIgnore] public Vector3 ClearTo;
        [JsonIgnore] public byte Clear;
    }

    /// <summary>Log category of the embark nodes.</summary>
    public sealed class EmbarkNodesLog { }

    /// <summary>
    /// ⭐⭐ <c>CE-1056</c> I-2d (📄 docs/DESIGN_Entity_Interactions.md §7.3) — the AI asks to board or leave a vehicle. Two shared nodes
    /// (BTree, HSM, blueprint), the shape of <c>DoorNodes</c>: walk on the locomotion channel, then ONE action on the interaction
    /// channel, and forward its answer once.
    /// <list type="bullet">
    ///   <item><description><see cref="Embark"/> — walks to <see cref="Embarkation.BoardingPoint"/> (through <see cref="LocomotionMoveTo"/>,
    ///   the one way a C# node moves its unit) until within <see cref="Embarkation.BoardingRange"/>, then runs
    ///   <see cref="EmbarkExecutor"/> (action 1), which raises the command the vehicle's owner applies. Success = aboard.</description></item>
    ///   <item><description><see cref="Disembark"/> — runs <see cref="DisembarkExecutor"/> (action 2). Success = not aboard.</description></item>
    /// </list>
    /// ⛔ Neither writes embarkation state: <c>EmbarkationSystem</c> on the vehicle's owner is the only applier (§7.1b).
    /// </summary>
    public static class EmbarkNodes
    {
        /// <summary>Walking speed when the params give none (m/s).</summary>
        public const float DefaultSpeed = 2f;
        /// <summary>A walk is re-issued when the boarding point moved this far from where it was sent (m).</summary>
        public const float RewalkMetres = 2f;
        /// <summary>⭐ WS-6 — at most this many walks to the boarding point per boarding (as <c>CarryNodes.MaxWalks</c>): a walk that
        /// ended still out of reach is walked again. 📐 Live <c>ua-weapon-systems</c>: the gunner's FIRST walk failed in its first second
        /// and the node gave up for good; the pick-up beside him (which re-walks, CE-2152 R-e) went on and took its Javelin.</summary>
        public const int MaxWalks = 3;

        [SharedAiAction]
        public static unsafe NodeStatus Embark(ref EmbarkNodeParams p, Entity self, EntityRepository world)
        {
            var vehicle = p.Vehicle;
            if (!world.IsAlive(vehicle) || !world.HasComponent<PassengerBuffer>(vehicle))
            {
                Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: no carrier {vehicle} on this node. (entity {self.Index})");
                EndWalk(ref p, self, world);
                return NodeStatus.Failure;
            }
            if (world.HasComponent<IsEmbarkedTag>(self) && world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity == vehicle)
            {
                EndWalk(ref p, self, world);
                if (BoardingDoors.StillGettingIn(world, self, vehicle)) return NodeStatus.Running;   // ⭐ CE-13409 — aboard when he sits
                if (p.Started != 0 && OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdEmbark)) Release(world, self);
                p.Started = 0;
                return NodeStatus.Success;
            }
            if (!world.HasComponent<InteractionChannel>(self) || !world.HasComponent<SimTransform>(self))
            {
                Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: the entity has no InteractionChannel / SimTransform. (entity {self.Index})");
                return NodeStatus.Failure;
            }

            // ⭐⭐ CE-3759 (Fighting_Aboard §11c) — a vehicle with a cabin is boarded through its DOOR, then he walks to a seat
            if (p.Role == SeatRole.Passenger && CabinNodes.HasDoors(world, vehicle, out var cabin))
            {
                if (p.Started == 0 || !OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdEmbark)) return CabinNodes.Board(ref p, self, world, vehicle, cabin);
            }

            // ⭐⭐ CE-19039 (DESIGN_Gangway G-6) — a ship with a gangway, or a gun on her deck: whatever seat he is to take, he goes aboard over the gangway first
            var ship = DeckNodes.CraftOf(world, vehicle);
            bool byGangway = !ship.IsNull && Fdp.Toolkit.Motion.Gangways.Of(world, ship, out _, out _);
            if (byGangway && p.Started == 0 && DeckNodes.ByTheGangway(world, self, ship, out int gwSlot, out var gangway))
            {
                var over = DeckNodes.GoAboard(self, world, ship, gwSlot, gangway, p.Speed > 0f ? p.Speed : DefaultSpeed, p.Gait);   // ⭐ CE-13359 — the gangway walk is part of the order
                if (over != NodeStatus.Success) return over;
            }

            // The boarding action this node started: forward its answer once.
            if (p.Started != 0 && OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdEmbark))
            {
                ref var running = ref world.GetComponentRW<InteractionChannel>(self);
                if (running.Status == NodeStatus.Running) return NodeStatus.Running;
                var done = running.Status;
                Release(world, self);
                p.Started = 0;
                // ⭐ CE-3738 — the seat went to another man while he walked: the deck, not a failure
                if (done != NodeStatus.Failure || p.Role != SeatRole.Passenger || !DeckNodes.Applies(world, vehicle, out _, out _)) return done;
            }
            p.Started = 0;

            // ⭐⭐ CE-3738 (backend, cross-lane; W&B §9d BW-4) — no free seat on a craft with a ramp: he stands on its deck
            if (p.Role == SeatRole.Passenger && DeckNodes.Applies(world, vehicle, out int rampSlot, out var deckRamp))
                return DeckNodes.Stand(ref p, self, world, vehicle, rampSlot, deckRamp);

            // ⭐⭐ CE-5132 (Open_Sea_Navigation §7 OS-R5a) — a deep ship at its berth: over the ramp onto its deck, then to his seat; not at a quay ⇒ refused, he holds
            // ⭐⭐⭐ CE-16037 (ship, 2026-12-28; user approved) — ⛔ BUT NOT FOR A MAN IN THE WATER: he takes no ramp route at all, he CLIMBS OVER HER SIDE
            //   (the muscle's CE-16032 side climb, or CE-3801's climb onto a lowered ramp's lip). 🔒 This is CE-19039 / DESIGN_Gangway G-6's existing ruling —
            //   "a MAN ashore goes aboard a ship over her gangway first; ⛔ not one in the water (he climbs over the side)" — which CgfNodes already applies to
            //   the GANGWAY branch (CgfNodes.cs:329) and which this sibling branch never got. ⇒ before, a swimmer beside a ship whose ramp's foot is over water
            //   was REFUSED and held, with no water-side route tried at all.
            //   ⭐ Swimming is the muscle's own flag on his StanceStatus, not a terrain read (R-2037: the brain reads no water) — the same test CgfNodes makes.
            // ⭐⭐ CE-16043 — a landing craft or a car ferry lying still: over her bow ramp, on foot or out of the water, never round to her side
            bool byRamp = false; int berthSlot = -1; Fdp.Toolkit.Tkb.Domain.OpeningDto berthRamp = null!;
            if (p.Role == SeatRole.Passenger
                && ((byRamp = DeckNodes.OverABoatsRamp(world, vehicle, out berthSlot, out berthRamp)) || (!InTheWater(world, self) && DeckNodes.OverTheRamp(world, vehicle, out berthSlot, out berthRamp))))
            {
                if (!byRamp && VehicleCabins.StandsIn(world, self) != vehicle && !DeckNodes.FootAshore(world, vehicle, berthRamp))
                {
                    Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: {vehicle} is not at a quay (its ramp's foot is over water) - refused, he holds. (entity {self.Index})");
                    EndWalk(ref p, self, world);
                    return NodeStatus.Failure;
                }
                var walked = DeckNodes.Stand(ref p, self, world, vehicle, berthSlot, berthRamp);
                if (walked != NodeStatus.Success) return walked;
                return TakeSeatFromDeck(ref p, self, world, vehicle);
            }
            // ⭐ CE-19039 — on her deck: a seat of the ship's is taken from there (none free ⇒ refused below); a gun on it is walked to over the deck
            if (byGangway && VehicleCabins.StandsIn(world, self) == ship)
            {
                if (ship == vehicle) { if (Embarkation.FreeSeat(world, vehicle, p.Role) >= 0) return TakeSeatFromDeck(ref p, self, world, vehicle); }
                else if (Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, world.GetComponentRO<SimTransform>(vehicle).Position) > Embarkation.BoardingRange(world, vehicle))
                {
                    var beside = VehicleCabins.ToLocal(world, ship, Embarkation.BoardingPoint(world, vehicle));
                    beside.Z = VehicleCabins.ToLocal(world, ship, world.GetComponentRO<SimTransform>(vehicle).Position).Z;
                    var on = LocomotionMoveTo.WalkAboard(world, self, (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(ship).Value, beside, p.Speed > 0f ? p.Speed : DefaultSpeed, 0.4f);
                    return on == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
                }
                else LocomotionMoveTo.StopAboard(world, self);
            }

            // ⭐⭐ CE-3875 (CE-5114; DESIGN_Swimmers_On_The_Navmesh §8.5 ⑫) — a vessel IN THE WATER that has no seat for him (and no deck, above) cannot take him: the
            //   embark is REFUSED at the order, before a step, and he holds where he stands. ⛔ Never a swim to a hull he cannot board (📌 os-carrier-loads: a marine on
            //   the quay swam to the abeam point of a seatless carrier, the boarding failed, and he was left in the sea). Decided once, before the first walk.
            if (p.Walking == 0 && p.Walks == 0 && Embarkation.BoardingWaterMask(world, vehicle) != 0u && Embarkation.FreeSeat(world, vehicle, p.Role) < 0)
            {
                Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: {vehicle} is in the water and has no seat for him - refused, he holds. (entity {self.Index})");
                return NodeStatus.Failure;
            }

            float range = Embarkation.BoardingRange(world, vehicle);
            var at = world.GetComponentRO<SimTransform>(self).Position;
            var centre = world.GetComponentRO<SimTransform>(vehicle).Position;
            // ⭐⭐⭐ CE-16039 / CE-16038 (🔒 user, 2026-12-30: "even the seat route should make the swimmer first go to the side of the ship, then climb
            //   up to the board"; decided "side-distance, water vessels only") — A WATER VESSEL IS JUDGED BY HER SIDE, not by her middle.
            //   ⛔ BoardingRange is a circle round her CENTRE; on a long hull it swallows the water off her side, so the brain thought he had arrived
            //   while he was still swimming, and the un-gated seated climb then flew him to a seat 16 m away (CE-16039) or up a 2.13 m side above his
            //   1.8 m reach (CE-16038). ⭐ Swimming to her SIDE first puts him inside TryBeginSideClimb's 0.6 m, so the reach-gated climb takes him and
            //   the order of the three movements holds BY CONSTRUCTION. ⛔ Land vehicles keep the centre test, untouched.
            bool far = Embarkation.SideDistance(world, vehicle, at.AsVector3, out float side)
                     // ⭐⭐⭐ MEASURED `2026-12-30`: the two thresholds MUST MEET. A first build stopped him at `BoardingSlack` (1.0 m) and a probe
                     //   showed him sitting at **sd 0.97 m** while the muscle's side climb needs `StartReachM` **0.6 m** — 0.37 m too far, every
                     //   tick, so the climb NEVER fired and he fell through to the seated flight. ⇒ he swims INSIDE the climb's own window.
                     ? side > Fdp.Toolkit.Navigation.LinkTraversals.StartReachM * 0.5f
                     : BoardingDoors.TryPointFor(world, self, vehicle, p.Role, out var door)   // ⭐ CE-13409 — his seat's door; where he has gone as near as he can (a car by a wall), the circle counts
                     ? Vector3.Distance(at.AsVector3, door) > BoardingDoors.AtDoorM && (p.Walks < MaxWalks || Vector3.Distance(at, centre) > range)
                     : Vector3.Distance(at, centre) > range;     // ⭐ everything else: exactly as before
            if (far)
            {
                var point = BoardingDoors.PointFor(world, self, vehicle, p.Role);
                // ⭐⭐ CE-3866 (DESIGN_Swimmers_On_The_Navmesh §8.2 ⑦) — a swimmer meets a moving vessel at the intercept; a faster one is not chased
                if (!Embarkation.TryInterceptAim(world, self, vehicle, point, out point))
                {
                    Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: {vehicle} is faster than a swimmer - not chased. (entity {self.Index})");
                    EndWalk(ref p, self, world);
                    p.Walks = 0;
                    return NodeStatus.Failure;
                }
                // ⭐ CE-13421 — round the vehicle to its door or ramp, never through it: a corner on the way is no walk that failed
                var door2 = point;
                if (BoardingDoors.TryPointFor(world, self, vehicle, p.Role, out _)) point = BoardingDoors.RoundHull(world, self, vehicle, point);
                if (p.Walks > 0 && point != door2 && Vector3.Distance(point, p.WalkTo) > RewalkMetres) p.Walks = 0;
                float gap = Vector3.Distance(at, point);
                if (p.Walks > 0 && gap < p.Gap - 1f) p.Walks = 0;   // closing on it: not a walk that failed
                if (p.Walking != 0 && Vector3.Distance(point, p.WalkTo) <= RewalkMetres)
                {
                    var walk = LocomotionMoveTo.Status(world, self);
                    if (walk == NodeStatus.Running) return NodeStatus.Running;
                    p.Walking = 0;
                    if (p.Walks >= MaxWalks) { p.Walks = 0; return NodeStatus.Failure; }   // walked MaxWalks times, still out of reach
                    // ⭐ WS-6 — the walk ended (arrived short, or failed) and the unit is out of reach: walk again (below)
                }
                // ⭐⭐⭐ CE-13359 (R-4465) — the gait comes from the ORDER (🔒 user: "it's part of the order"), not inferred here. `Upright` is the
                //   ordered dash: the under-fire reflex does not keep an upright move, so a man sent to the gun RUNS instead of bounding. Unauthored
                //   ⇒ Tactical, i.e. today's behaviour. ⛔ An earlier attempt inferred it from the SEAT ROLE inside the engine; the user ruled that
                //   out — the author says how the order is executed, and the setting ends with the order.
                if (!LocomotionMoveTo.Issue(world, self, point, p.Speed > 0f ? p.Speed : DefaultSpeed, 0.5f,
                                            gait: p.Gait, source: MoveSource.Embark,
                                            layerMask: Embarkation.BoardingWaterMask(world, vehicle)))   // ⭐ CE-3824 (R3 ②) — a vessel in the water: the walk may swim to it
                {
                    Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Embark: the entity has no LocomotionChannel. (entity {self.Index})");
                    return NodeStatus.Failure;
                }
                p.Walking = 1;
                p.WalkTo = point;
                p.Gap = gap;
                p.Walks++;
                return NodeStatus.Running;
            }

            EndWalk(ref p, self, world);
            p.Walks = 0;
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            Start(world, self, ref channel, BehaviorConstants.ActionIdEmbark);
            Unsafe.As<byte, EmbarkParams>(ref channel.Params[0]) = new EmbarkParams { VehicleEntity = vehicle, MaxBoardingRange = range, Role = p.Role };
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        /// <summary>He stands on the vehicle's deck: he takes his seat from where he is, however far along the hull it is.</summary>
        private static unsafe NodeStatus TakeSeatFromDeck(ref EmbarkNodeParams p, Entity self, EntityRepository world, Entity vehicle)
        {
            ref var seat = ref world.GetComponentRW<InteractionChannel>(self);
            Start(world, self, ref seat, BehaviorConstants.ActionIdEmbark);
            float across = Vector3.Distance(world.GetComponentRO<SimTransform>(self).Position, world.GetComponentRO<SimTransform>(vehicle).Position);
            Unsafe.As<byte, EmbarkParams>(ref seat.Params[0]) = new EmbarkParams { VehicleEntity = vehicle, MaxBoardingRange = MathF.Max(Embarkation.BoardingRange(world, vehicle), across + 1f), Role = p.Role };
            p.Started = seat.ActionInstanceId;
            return NodeStatus.Running;
        }

        [SharedAiAction]
        public static unsafe NodeStatus Disembark(ref DisembarkNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Started != 0 && OwnsInteraction(world, self, p.Started, BehaviorConstants.ActionIdDisembark))
            {
                ref var running = ref world.GetComponentRW<InteractionChannel>(self);
                if (running.Status == NodeStatus.Running) return NodeStatus.Running;
                var done = running.Status;
                Release(world, self);
                p.Started = 0;
                if (p.Exit != Fdp.Toolkit.Motion.ExitKind.StepOut || done != NodeStatus.Success || CabinNodes.Inside(world, self).IsNull) return done;   // stood up in a cabin: on to the door
            }
            p.Started = 0;
            // ⭐⭐ CE-3759 — out of a cabin he leaves by its door: up from his seat, to the door, out
            if (p.Exit == Fdp.Toolkit.Motion.ExitKind.StepOut && CabinNodes.Inside(world, self) is var bus && !bus.IsNull && CabinNodes.HasDoors(world, bus, out var cabin))
                return CabinNodes.Leave(ref p, self, world, bus, cabin, default);
            if (!world.HasComponent<IsEmbarkedTag>(self)) return CabinNodes.StepClear(ref p, self, world);   // not aboard: nothing to leave — but out of the next man's way
            if (!world.HasComponent<InteractionChannel>(self))
            {
                Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"Disembark: the entity has no InteractionChannel. (entity {self.Index})");
                return NodeStatus.Failure;
            }
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            Start(world, self, ref channel, BehaviorConstants.ActionIdDisembark);
            Unsafe.As<byte, DisembarkParams>(ref channel.Params[0]) = new DisembarkParams { Exit = p.Exit, AnchorIndex = p.AnchorIndex, Landing = p.Landing };   // ⭐ H-1 (D-18)
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        internal static void Start(EntityRepository world, Entity self, ref InteractionChannel channel, ushort action)
        {
            if (world.HasComponent<BehaviorState>(self)) channel.BehaviorInstanceId = world.GetComponent<BehaviorState>(self).InstanceId;
            unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
            channel.ActiveAction = action;
            channel.Status = NodeStatus.Running;
        }

        internal static bool OwnsInteraction(EntityRepository world, Entity self, uint started, ushort action)
        {
            if (!world.HasComponent<InteractionChannel>(self)) return false;
            ref readonly var channel = ref world.GetComponentRO<InteractionChannel>(self);
            return channel.ActionInstanceId == started && channel.ActiveAction == action;
        }

        /// <summary>A node hands its channel back when its action ends (no action, a new activation id) — the <c>DoorNodes</c> rule:
        /// a finished action left on the channel would read as the NEXT node's answer.</summary>
        internal static void Release(EntityRepository world, Entity self)
        {
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            channel.ActiveAction = 0;
            unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
        }

        private static void EndWalk(ref EmbarkNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Walking != 0) LocomotionMoveTo.Stop(world, self);
            p.Walking = 0;
        }

        /// <summary>⭐ <c>CE-16037</c> — is he AFLOAT? The muscle's own <c>StanceStatus.Swimming</c>, never a terrain read (<c>R-2037</c>: the brain reads no
        /// water). ⚠ A man WADING is not swimming, so he still takes the ramp route — which is right: he can walk up it.</summary>
        private static bool InTheWater(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceStatus>()
               && world.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(self)
               && world.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(self).Swimming != 0;
    }
}
