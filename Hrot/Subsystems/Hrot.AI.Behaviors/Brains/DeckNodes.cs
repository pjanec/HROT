using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-3738</c> (backend, cross-lane; 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d BW-4) — NO FREE SEAT, ON THE DECK: a man ordered to embark a
    /// craft with a lowered-ramp deck (a landing craft) and no free passenger seat walks to the ramp's foot, asks the ramp down, walks up it in the craft's frame
    /// (<see cref="LocomotionMoveTo.WalkAboard"/>, CE-16000) to a place of his own behind the seats, and stands there, carried (<see cref="Aboard"/>). No seat
    /// limit. A cabin with doors (a bus) stands its men by <see cref="CabinNodes"/> instead; a craft with no ramp (a patrol boat) cannot be walked onto.
    /// Writes his own channels only; the ramp is asked for by event.
    /// </summary>
    internal static class DeckNodes
    {
        /// <summary>His pace up the ramp and on the deck (m/s); how near his place counts as there (m).</summary>
        private const float Pace = 1.4f, ThereM = 0.8f;
        private const float ArriveM = 0.5f, AtFootM = 1.2f;

        /// <summary>True when <paramref name="vehicle"/> has no free passenger seat and a deck a man can walk onto over its ramp.</summary>
        public static bool Applies(EntityRepository world, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return Fdp.Toolkit.Behavior.Embarkation.FreeSeat(world, vehicle, SeatRole.Passenger) < 0
                && world.IsComponentTypeRegistered<FramedBuilding>() && world.HasComponent<FramedBuilding>(vehicle)
                && VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out slot, out ramp);
        }

        /// <summary>⭐⭐ <c>CE-5132</c> (📄 docs/designs/naval/DESIGN_Open_Sea_Navigation.md §7 OS-R5a) — an OPEN-SEA hull (deeper than the ships' class: its ramp opens only at a berth) with a deck and a ramp: a man
        /// boards it over the ramp, seat or no seat. ⛔ Never at the point abeam of its middle, a small craft's rule: 📐 os-carrier-loads, that point lay in the sea 95 m off the quay, and a marine swam for it.</summary>
        public static bool OverTheRamp(EntityRepository world, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, vehicle, out var type) && type.GetDescriptor<HullParamsDto>() is { } hull && hull.DraughtM > Fdp.Toolkit.Navigation.NavalClasses.ShipDraughtM
                && world.IsComponentTypeRegistered<FramedBuilding>() && world.HasComponent<FramedBuilding>(vehicle)
                && VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out slot, out ramp);
        }

        /// <summary>⭐ <c>CE-16043</c> (§5q) — a BOAT with a ramp to its deck that lies still, on the beach or afloat (not an open-sea hull: <see cref="OverTheRamp"/>): it is boarded over the ramp, seat or no
        /// seat, by men on their feet and by swimmers. ⛔ Never at her side (CE-16039's rule, for a hull with no such ramp): 📐 nv-board-and-stand, five men on the sand before her bow waded 30 m to a point abeam
        /// of her middle and none got aboard; tut-81-swimmers, three swimmers sent to a landing craft's 1.6 m gunwale.</summary>
        public static bool OverABoatsRamp(EntityRepository world, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return Fdp.Toolkit.Behavior.Embarkation.IsBoat(world, vehicle) && world.IsComponentTypeRegistered<FramedBuilding>() && world.HasComponent<FramedBuilding>(vehicle)
                && VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out slot, out ramp) && !ramp.Gangway && RampTraffic.Stands(world, vehicle)
                && !(Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, vehicle, out var type) && type.GetDescriptor<HullParamsDto>() is { } hull && hull.DraughtM > Fdp.Toolkit.Navigation.NavalClasses.ShipDraughtM);
        }

        /// <summary>Does the ramp's foot lie on land (a quay) — is there anywhere to walk aboard from?</summary>
        public static bool FootAshore(EntityRepository world, Entity vehicle, OpeningDto ramp) => Fdp.Toolkit.Motion.Gangways.FootAshore(world, vehicle, ramp);

        /// <summary>The ramp's foot in the world: just outside its lip, where the arbiter still counts him as at the hull.</summary>
        private static Vector3 Foot(EntityRepository world, Entity vehicle, OpeningDto ramp) => Fdp.Toolkit.Motion.Gangways.Foot(world, vehicle, ramp, Fdp.Toolkit.Motion.Gangways.FootM);

        // ── ⭐⭐ CE-19039 (📄 docs/designs/naval/DESIGN_Gangway.md G-6) — a man on foot goes aboard a ship over her GANGWAY, whatever he is to do there ──

        /// <summary>On its middle line: this near it (m), and how far inside the hinge he is aboard (m).</summary>
        private const float OnLineM = 0.4f, InsideHingeM = 0.5f;

        /// <summary>The ship <paramref name="target"/> is, or stands on; null when neither.</summary>
        public static Entity CraftOf(EntityRepository world, Entity target)
        {
            if (!world.IsComponentTypeRegistered<FramedBuilding>()) return Entity.Null;
            if (world.HasComponent<FramedBuilding>(target)) return target;
            if (VehicleCabins.StandsIn(world, target) is { IsNull: false } frame) return frame;
            if (!world.HasComponent<SimTransform>(target) || (Fdp.Toolkit.World.WorldQuery.Of(world) as TerrainWorldQuery)?.Doors?.Frames is not { Count: > 0 } frames) return Entity.Null;
            int i = TerrainWorld.FloorFrameAt(frames, world.GetComponentRO<SimTransform>(target).Position.AsVector3, 0.3f);   // a gun set down on her deck
            return i >= 0 ? frames[i].Entity : Entity.Null;
        }

        /// <summary>True while <paramref name="self"/>, a man on foot, still has the gangway of <paramref name="craft"/> before him: he is ashore, or on it.</summary>
        public static bool ByTheGangway(EntityRepository world, Entity self, Entity craft, out int slot, out OpeningDto gangway)
        {
            slot = -1; gangway = null!;
            if (craft.IsNull || !world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(craft) || Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, self)
                || !world.IsComponentTypeRegistered<FramedBuilding>() || !world.HasComponent<FramedBuilding>(craft)
                || !Fdp.Toolkit.Motion.Gangways.Of(world, craft, out slot, out gangway)) return false;
            var on = VehicleCabins.StandsIn(world, self);
            if (on.IsNull) return true;
            return on == craft && Along(gangway, VehicleCabins.ToLocal(world, craft, world.GetComponentRO<SimTransform>(self).Position), out float side) > -InsideHingeM && MathF.Abs(side) < gangway.WidthM;
        }

        /// <summary>
        /// One tick of going aboard over the gangway: to its foot, wait for it to be down, up its middle line. Success = he stands on the deck inside it. Failure = she lies at no quay (he holds) or he
        /// cannot get there. Stateless: where he stands and the move he runs say which leg is next.
        /// </summary>
        // ⭐⭐⭐ CE-13359 (R-4465) — `gait` is the ORDER's, carried in (🔒 user: "it's part of the order"). 📐 Measured: the Deck Gunner of
        //   usv-harbour-attack goes aboard BY THE GANGWAY, and this walk was issued with the default `Tactical`, which the under-fire reflex KEEPS ⇒ with
        //   his unit in contact he bounded the whole way (act 1 = MoveTo, reflex cycling Prone/Down ↔ Crouched/Moving). ⭐ This is also the user's SECOND
        //   report — "the guy was running on the board of a ship from the land using the gangway" — so one parameter serves both.
        public static NodeStatus GoAboard(Entity self, EntityRepository world, Entity craft, int slot, OpeningDto gangway, float speed,
                                          Fdp.Toolkit.Behavior.Components.MoveGait gait = Fdp.Toolkit.Behavior.Components.MoveGait.Tactical)
        {
            if (!world.HasComponent<LocomotionChannel>(self) || !world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(craft)) return NodeStatus.Failure;
            int id = (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(craft).Value;
            float a = gangway.FacingDegrees * (MathF.PI / 180f);
            var inside = new Vector3(gangway.HingeX - 1.2f * MathF.Cos(a), gangway.HingeY - 1.2f * MathF.Sin(a), gangway.HingeZ);
            float along = Along(gangway, VehicleCabins.ToLocal(world, craft, world.GetComponentRO<SimTransform>(self).Position), out float side);
            bool climbing = VehicleCabins.StandsIn(world, self) == craft
                || world.GetComponentRO<LocomotionChannel>(self) is { ActiveAction: Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveAboard, Status: NodeStatus.Running };
            if (!climbing)
            {
                if (!FootAshore(world, craft, gangway))
                {
                    Fdp.Core.Logging.FdpLog<EmbarkNodesLog>.Warn($"{craft} lies at no quay (her gangway's foot is over water) - refused, he holds. (entity {self.Index})");
                    LocomotionMoveTo.Stop(world, self);
                    return NodeStatus.Failure;
                }
                float lip = gangway.LengthM * MathF.Sin(gangway.DownDegrees * (MathF.PI / 180f));
                if (along < lip - 0.1f || along > lip + 1.5f || MathF.Abs(side) > OnLineM)
                {
                    var foot = Foot(world, craft, gangway);
                    if (Heading(world, self, foot))
                    {
                        var going = LocomotionMoveTo.Status(world, self);
                        if (going != NodeStatus.Success) return going;   // on his way — or no way there (Failure)
                    }
                    return LocomotionMoveTo.Issue(world, self, foot, speed, OnLineM * 0.75f, gait, onSurface: true, source: MoveSource.Embark,
                                                  // ⭐⭐ CE-13394 — a man blocked on the ramp REPLANS instead of giving up for good
                                                  allowReplan: true) ? NodeStatus.Running : NodeStatus.Failure;   // ⭐ CE-13359 — the order's gait
                }
                if (!RampDown(world, craft, slot, gangway))
                {
                    if (!RampMoving(world, craft, slot)) Ask(world, self, craft, gangway, OpeningVerb.Lower);
                    LocomotionMoveTo.Stop(world, self);
                    return NodeStatus.Running;
                }
            }
            return LocomotionMoveTo.WalkAboard(world, self, id, inside, Pace, 0.3f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15028</c> / <c>CE-13394</c> (§5p) — before a move OFF the deck starts: true while the ramp he leaves over is not down. It is asked down (to pass, not held) and he waits where he
        /// is; ⛔ before, he walked or drove into the raised ramp and gave up. False when he stands on no deck, or its ramp is no way off (<see cref="RampTraffic.Off"/>): he goes as before.
        /// </summary>
        public static bool WaitsForTheRampOff(EntityRepository world, Entity self, Vector3 goal)
        {
            if (!RampTraffic.Off(world, self, goal, out var vehicle, out int slot, out var ramp) || !world.Bus.IsRegistered<OpeningRequestEvent>() || RampDown(world, vehicle, slot, ramp)) return false;
            if (!RampMoving(world, vehicle, slot)) Ask(world, self, vehicle, ramp, OpeningVerb.LowerToPass);
            LocomotionMoveTo.Stop(world, self);
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3794</c> (§5q) — a MAN ordered to a place on a vehicle whose ramp is UP: to a spot at its foot, the ramp asked down (to pass), waited for. True while that goes on (his status in
        /// <paramref name="status"/>); false when there is nothing to wait for (the ramp down, already climbing, in the water, no usable ramp): he goes as before. Stateless: where he stands says which leg is next.
        /// </summary>
        public static bool WaitsForTheRampOn(EntityRepository world, Entity self, Entity vehicle, float speed, out NodeStatus status)
        {
            status = NodeStatus.Running;
            if (Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, self) || !world.HasComponent<LocomotionChannel>(self) || !world.HasComponent<SimTransform>(self) || !world.Bus.IsRegistered<OpeningRequestEvent>()
                || !RampTraffic.On(world, self, vehicle, out int slot, out var ramp)
                || world.GetComponentRO<LocomotionChannel>(self) is { ActiveAction: Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveAboard, Status: NodeStatus.Running }) return false;
            // the ramp's lane: well inside its width. 📐 mb-c130-board-ramp-up: a man waiting 0.15 m inside its edge was nudged, and walked in UNDER it
            float lane = MathF.Max(0f, ramp.WidthM * 0.5f - LaneEdgeM), lip = ramp.LengthM * MathF.Sin(ramp.DownDegrees * (MathF.PI / 180f));
            float along = Along(ramp, VehicleCabins.ToLocal(world, vehicle, world.GetComponentRO<SimTransform>(self).Position), out float side);
            bool down = RampDown(world, vehicle, slot, ramp), near = along < lip + NearFootM;
            if (down && (!near || (MathF.Abs(side) <= lane && along >= lip - 0.1f))) return false;   // up it — from afar, or in its lane at the foot

            // each man his own place at the foot, across the lane and in rows behind it (by his index — no one reads another's)
            float a = ramp.FacingDegrees * (MathF.PI / 180f), off = ((self.Index % 3) - 1) * MathF.Min(lane * 0.8f, 1.1f), row = (self.Index / 3 % 3) * 0.9f;
            var turn = world.GetComponentRO<SimTransform>(vehicle).Rotation;
            var foot = Foot(world, vehicle, ramp) + Vector3.Transform(new Vector3(-MathF.Sin(a) * off + MathF.Cos(a) * row, MathF.Cos(a) * off + MathF.Sin(a) * row, 0f), turn);
            if (Vector2.Distance(Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3), Flat(foot)) > (down ? ArriveM * 0.6f : AtFootM))
            {
                if (Heading(world, self, foot) && LocomotionMoveTo.Status(world, self) is var going && going != NodeStatus.Success) { status = going; return true; }   // on his way — or no way there (Failure)
                status = LocomotionMoveTo.Issue(world, self, foot, speed, ArriveM * 0.5f, onSurface: true, source: MoveSource.Embark) ? NodeStatus.Running : NodeStatus.Failure;
                return true;
            }
            if (down) return false;
            if (!RampMoving(world, vehicle, slot)) Ask(world, self, vehicle, ramp, OpeningVerb.LowerToPass);
            LocomotionMoveTo.Stop(world, self);
            return true;
        }

        /// <summary>⭐ CE-3794 — a man goes up the ramp this far (m) inside its edges at least; within this of its foot (m) he steps into that lane first.</summary>
        private const float LaneEdgeM = 0.7f, NearFootM = 3f;

        /// <summary>One tick: Success once he stands on the deck at his place.</summary>
        public static NodeStatus Stand(ref EmbarkNodeParams p, Entity self, EntityRepository world, Entity vehicle, int slot, OpeningDto ramp)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(vehicle)
                || !world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle)) return NodeStatus.Failure;
            int id = (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle).Value;
            float speed = p.Speed > 0f ? p.Speed : EmbarkNodes.DefaultSpeed;
            var at = world.GetComponentRO<SimTransform>(self).Position.AsVector3;

            // where he stands on the deck: behind the rearmost passenger seat, each man his own place (by his index — no one reads another's)
            var spot = Place(world, vehicle, ramp, self);
            bool aboard = VehicleCabins.StandsIn(world, self) == vehicle;
            if (aboard && Vector2.Distance(Flat(VehicleCabins.ToLocal(world, vehicle, at)), Flat(spot)) <= ThereM)
            {
                LocomotionMoveTo.Stop(world, self);
                Ask(world, self, vehicle, ramp, OpeningVerb.Raise);   // the arbiter refuses while a man is on it
                p.Walking = 0; p.Walks = 0;
                return NodeStatus.Success;
            }

            var foot = Foot(world, vehicle, ramp);
            if (!aboard && p.Walking != 2)
            {
                // ⛔ let a walk to the foot END: sent again, or cut short, from the water he is planned by way of the bank
                if (p.Walking == 1 && Vector3.Distance(foot, p.WalkTo) <= EmbarkNodes.RewalkMetres && LocomotionMoveTo.Status(world, self) == NodeStatus.Running)
                    return NodeStatus.Running;
                if (Vector2.Distance(Flat(at), Flat(foot)) > AtFootM)
                {
                    if (p.Walking != 1) p.Walks = 0;
                    if (p.Walks >= EmbarkNodes.MaxWalks) { p.Walking = 0; p.Walks = 0; return NodeStatus.Failure; }
                    if (!LocomotionMoveTo.Issue(world, self, foot, speed, ArriveM, p.Gait, onSurface: true, source: MoveSource.Embark, allowReplan: true,   // ⭐⭐ CE-13394 + ⭐ CE-13359 — the order's gait
                                                layerMask: Embarkation.BoardingWaterMask(world, vehicle))) return NodeStatus.Failure;   // ⭐ CE-3824 (R3 ②)
                    p.Walking = 1; p.WalkTo = foot; p.Walks++;
                    return NodeStatus.Running;
                }
            }

            if (!aboard && !RampDown(world, vehicle, slot, ramp))
            {
                if (!RampMoving(world, vehicle, slot)) Ask(world, self, vehicle, ramp, OpeningVerb.Lower);
                LocomotionMoveTo.Stop(world, self);
                p.Walking = 0;
                return NodeStatus.Running;
            }

            p.Walking = 2;
            return LocomotionMoveTo.WalkAboard(world, self, id, spot, Pace, ThereM * 0.5f) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
        }

        // ── ⭐⭐ CE-5123 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5n) — a VEHICLE drives aboard over the ramp ──

        /// <summary>How clear of the swinging ramp a vehicle's nose waits (m); how much farther out it comes into the ramp's line first (m).</summary>
        private const float SwingClearM = 1.5f, LineUpM = 14f;
        /// <summary>…or this many of its turn radii, whichever is more. 📐 a HMMWV coming round onto the line needs ~25 m: with 14 it stood 3.5 m beside it.</summary>
        private const float LineUpRadii = 3.5f;
        /// <summary>In line with the ramp: this near its axis (m), and the nose within this of straight at it (cosine, 25°).</summary>
        private const float OnAxisM = 1.5f, OnAxisCos = 0.9f;
        /// <summary>Dry ground (m) between the waiting vehicle and the water: the vehicles' navmesh ends short of it.</summary>
        private const float DryM = 3f;
        /// <summary>The craft must be slower than this (m/s) before its ramp is asked for.</summary>
        private const float CraftStandsMps = 0.5f;

        /// <summary>True when <paramref name="self"/> is a vehicle outside <paramref name="vehicle"/>, a craft with a ramp to its deck — or still on its ramp.</summary>
        public static bool DrivesOn(EntityRepository world, Entity self, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            if (vehicle.IsNull || !Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, self) || !world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(vehicle)
                || !world.IsComponentTypeRegistered<FramedBuilding>() || !world.HasComponent<FramedBuilding>(vehicle)
                || !VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out slot, out ramp)) return false;
            return VehicleCabins.StandsIn(world, self) != vehicle || Along(ramp, VehicleCabins.ToLocal(world, vehicle, world.GetComponentRO<SimTransform>(self).Position), out _) > -HalfLength(world, self);
        }

        /// <summary>
        /// One tick of driving aboard: into the ramp's line, to a point clear of its swing, the ramp asked down and waited for, then up it to <paramref name="goal"/> in the craft's frame. Stateless: where
        /// the vehicle stands and the move it runs say which leg is next. Once it stands aboard the ordinary walk in the frame goes on (<see cref="LocomotionMoveTo.WalkAboard"/>).
        /// </summary>
        public static NodeStatus DriveOn(Entity self, EntityRepository world, Entity vehicle, int slot, OpeningDto ramp, Vector3 goal, float speed, float arrivalRadius, ref ushort heldSince)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(vehicle) || !world.HasComponent<LocomotionChannel>(self)
                || !world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle)) return NodeStatus.Failure;
            int id = (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle).Value;
            float half = HalfLength(world, self);
            // a place off the ramp's line: through the middle of the bow first, never across a corner of the side wall
            if (Along(ramp, goal, out float off) > -(half + InsideM) || MathF.Abs(off) > OnAxisM)
            {
                float a = ramp.FacingDegrees * (MathF.PI / 180f);
                goal = new Vector3(ramp.HingeX - (half + InsideM) * MathF.Cos(a), ramp.HingeY - (half + InsideM) * MathF.Sin(a), goal.Z);
            }
            // on its way up already, or on the ramp: the climb is one move, never cut short half way
            if (VehicleCabins.StandsIn(world, self) == vehicle
                || world.GetComponentRO<LocomotionChannel>(self) is { ActiveAction: Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveAboard, Status: NodeStatus.Running })
                return LocomotionMoveTo.WalkAboard(world, self, id, goal, speed, arrivalRadius) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;

            ref readonly var craft = ref world.GetComponentRO<SimTransform>(vehicle);
            ref readonly var me = ref world.GetComponentRO<SimTransform>(self);
            float facing = ramp.FacingDegrees * (MathF.PI / 180f);
            var outward = new Vector2(MathF.Cos(facing), MathF.Sin(facing));
            var hinge = new Vector2(ramp.HingeX, ramp.HingeY);
            float along = Along(ramp, VehicleCabins.ToLocal(world, vehicle, me.Position), out float side);
            var nose = Vector3.Transform(Vector3.Transform(Vector3.UnitX, me.Rotation), Quaternion.Conjugate(Quaternion.Normalize(craft.Rotation)));
            bool facesIt = -(nose.X * outward.X + nose.Y * outward.Y) >= OnAxisCos;
            float near = DryFrom(world, vehicle, hinge, outward, ramp.LengthM * MathF.Sin(MathF.Min(ramp.DownDegrees, 90f) * (MathF.PI / 180f)) + half + SwingClearM);

            if (along >= near - 2f && along <= near + 1.5f && MathF.Abs(side) <= OnAxisM && facesIt)
            {
                if (RampDown(world, vehicle, slot, ramp) && !(MenInTheLane(world, self, vehicle, ramp, along) && MayHold(world, ref heldSince))) return LocomotionMoveTo.WalkAboard(world, self, id, goal, speed, arrivalRadius) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
                LocomotionMoveTo.Stop(world, self);
                bool stands = !world.HasComponent<SimVelocity>(vehicle) || world.GetComponentRO<SimVelocity>(vehicle).Linear.Length() < CraftStandsMps;
                if (stands && !RampMoving(world, vehicle, slot)) Ask(world, self, vehicle, ramp, OpeningVerb.Lower);
                return NodeStatus.Running;
            }
            // in line and farther out ⇒ straight to the near point; else to the far one first, to come round into the line
            var nearAt = World(world, vehicle, hinge + outward * near);
            float lineUp = MathF.Max(LineUpM, LineUpRadii * Fdp.Toolkit.Navigation.PathRequests.TurnRadiusOf(world, self));
            var farAt = World(world, vehicle, hinge + outward * (near + lineUp));
            bool inLine = along > near && MathF.Abs(side) <= OnAxisM * 1.5f + (along - near) * 0.15f && facesIt;
            var to = inLine || Heading(world, self, nearAt) || (Heading(world, self, farAt) && LocomotionMoveTo.Status(world, self) == NodeStatus.Success) ? nearAt : farAt;
            // ⭐⭐ CE-16032 — men on foot at the ramp go first: in line, it stands off until nobody is between it and the deck. 📐 os-carrier-loads: driving in among four marines waiting at the ramp's foot, avoidance
            //   bent the jeep off the line, and it went round again and gave up on the quay
            if (to == nearAt && MenInTheLane(world, self, vehicle, ramp, along) && MayHold(world, ref heldSince))
            {
                LocomotionMoveTo.Stop(world, self);
                return NodeStatus.Running;
            }
            if (Heading(world, self, to))
            {
                var going = LocomotionMoveTo.Status(world, self);
                if (going == NodeStatus.Failure && Blocked(world, self) && MayHold(world, ref heldSince)) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Running; }   // blocked on the way: round again
                if (going != NodeStatus.Success) return going;   // on its way there — or no way there (Failure)
                to = farAt;                                      // there, but not in line: round again
            }
            // the far point is only passed (a wide arrival); standing too near to turn away from the water, it backs off
            return LocomotionMoveTo.Issue(world, self, to, speed, to == farAt ? ArriveM * 6f : ArriveM * 2f, reverseAllowed: to == farAt && along < near + lineUp * 0.5f, onSurface: true,
                                          source: MoveSource.Embark) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ CE-16032 — how long (s) it waits for men and tries again after a blocked leg, all told; then it drives on, or fails.</summary>
        private const float HoldS = 180f;
        /// <summary>How far beside the vehicle's own width a man still stands in its way (m).</summary>
        private const float LaneM = 1f;

        /// <summary>True while its time to wait is not used up (from the first time it had to).</summary>
        private static bool MayHold(EntityRepository world, ref ushort heldSince)
        {
            int now = world.HasSingletonUnmanaged<GlobalTime>() ? (int)world.GetSingletonUnmanagedRO<GlobalTime>().TotalTime % ushort.MaxValue : 0;
            if (heldSince == 0) heldSince = (ushort)(now + 1);
            int held = now + 1 - heldSince;
            return (held < 0 ? held + ushort.MaxValue : held) < HoldS;
        }

        private static bool Blocked(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationStatus>() && world.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(self)
               && world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(self).Result == Fdp.Toolkit.Navigation.NavigationResult.FailedBlocked;

        /// <summary>Is a man on foot between the vehicle (its nose <paramref name="along"/> − half its length out) and the deck, on the ramp's line?</summary>
        private static bool MenInTheLane(EntityRepository world, Entity self, Entity vehicle, OpeningDto ramp, float along)
        {
            float width = world.HasComponent<global::CarKinem.Core.VehicleParams>(self) ? world.GetComponentRO<global::CarKinem.Core.VehicleParams>(self).Width : 2.5f;
            var lane = new InTheLane { World = world, Self = self, Craft = vehicle, Ramp = ramp, To = along, Half = width * 0.5f + LaneM };
            float a = ramp.FacingDegrees * (MathF.PI / 180f), mid = MathF.Max(0f, along) * 0.5f;
            var centre = World(world, vehicle, new Vector2(ramp.HingeX + mid * MathF.Cos(a), ramp.HingeY + mid * MathF.Sin(a)));
            return UnderFire.AnyMan(world, Flat(centre), mid + lane.Half, ref lane);
        }

        private struct InTheLane : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Self, Craft; public OpeningDto Ramp; public float To, Half;
            public bool Test(Entity e)
            {
                if (e.Equals(Self) || !World.IsAlive(e) || !World.HasComponent<SimTransform>(e)
                    || Fdp.Toolkit.Motion.Locomotions.Of(World, e) != LocomotionClass.Pedestrian
                    || (World.IsComponentTypeRegistered<IsEmbarkedTag>() && World.HasComponent<IsEmbarkedTag>(e))) return false;
                float along = Along(Ramp, VehicleCabins.ToLocal(World, Craft, World.GetComponentRO<SimTransform>(e).Position), out float side);
                return along > 0f && along < To && MathF.Abs(side) <= Half;
            }
        }

        /// <summary>How far in from the bow a place off the ramp's line is turned to (m, past the vehicle's half length).</summary>
        private const float InsideM = 2f;

        private static float HalfLength(EntityRepository world, Entity self)
            => world.HasComponent<global::CarKinem.Core.VehicleParams>(self) ? world.GetComponentRO<global::CarKinem.Core.VehicleParams>(self).Length * 0.5f : 2.5f;

        /// <summary>How far <paramref name="local"/> (the craft's frame) lies out from the ramp's hinge, the way it opens; and across it.</summary>
        private static float Along(OpeningDto ramp, Vector3 local, out float side)
        {
            float a = ramp.FacingDegrees * (MathF.PI / 180f), x = local.X - ramp.HingeX, y = local.Y - ramp.HingeY;
            side = x * MathF.Sin(a) - y * MathF.Cos(a);
            return x * MathF.Cos(a) + y * MathF.Sin(a);
        }

        /// <summary>The first place on the ramp's line, from <paramref name="along"/> outward, that is dry ground with <see cref="DryM"/> of it behind: a ground vehicle's plan never ends in the wash a beached
        /// craft's ramp comes down in. 📐 nv-ferry-jeep-drives-on: the ferry's foot is 5 m short of the water's edge. None within <c>RampWaitM</c> ⇒ <paramref name="along"/> (its plan then says no).</summary>
        private static float DryFrom(EntityRepository world, Entity vehicle, Vector2 hinge, Vector2 outward, float along)
        {
            if (!world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return along;
            var water = TerrainWater.Of(terrain);
            if (!water.Any) return along;
            // the polygon, not the bed's height: water drawn on ground with no carved bed is water too (📐 the beach-yard terrain)
            bool Wet(float d) => water.Contains(Flat(World(world, vehicle, hinge + outward * d)));
            float dry = float.NaN;
            for (float d = along - DryM; d <= along + Fdp.Toolkit.Behavior.Systems.VehicleOpeningsSystem.RampWaitM - DryM; d += 1f)
            {
                if (Wet(d)) dry = float.NaN;
                else if (float.IsNaN(dry)) dry = d;
                if (d >= along && d - dry >= DryM) return d;
            }
            return along;
        }

        /// <summary>It is there: the ramp goes up behind it (the arbiter refuses while anything is on it).</summary>
        public static void RampUp(EntityRepository world, Entity self, Entity vehicle)
        {
            if (VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out _, out var ramp)) Ask(world, self, vehicle, ramp, OpeningVerb.Raise);
        }

        private static Vector3 World(EntityRepository world, Entity vehicle, Vector2 local)
        {
            ref readonly var v = ref world.GetComponentRO<SimTransform>(vehicle);
            return v.Position.AsVector3 + Vector3.Transform(new Vector3(local, 0f), v.Rotation);
        }

        /// <summary>Its running (or ended) ground move goes to <paramref name="point"/> — within what a moored craft swings.</summary>
        private static unsafe bool Heading(EntityRepository world, Entity self, Vector3 point)
        {
            ref readonly var c = ref world.GetComponentRO<LocomotionChannel>(self);
            if (c.ActiveAction != Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo) return false;
            fixed (byte* src = c.Params) return Vector2.Distance(Flat(((Fdp.Toolkit.Navigation.MoveToParams*)src)->Destination), Flat(point)) <= EmbarkNodes.RewalkMetres;
        }

        /// <summary>His place on the deck (the craft's frame): further in from the ramp than the innermost passenger seat.</summary>
        private static Vector3 Place(EntityRepository world, Entity vehicle, OpeningDto ramp, Entity self)
        {
            float facing = ramp.FacingDegrees * (MathF.PI / 180f);
            var inward = new Vector2(-MathF.Cos(facing), -MathF.Sin(facing));
            var across = new Vector2(-inward.Y, inward.X);
            var hinge = new Vector2(ramp.HingeX, ramp.HingeY);
            float seats = 3f;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, vehicle, out var type) && type.GetDescriptor<CarrierDefDto>() is { } carrier)
                for (int i = 0; i < carrier.Seats.Count; i++)
                    if (carrier.Seats[i].Role == SeatRole.Passenger) seats = MathF.Max(seats, Vector2.Dot(new Vector2(carrier.Seats[i].X, carrier.Seats[i].Y) - hinge, inward));
            double f = self.Index * 0.6180339887498949;
            if (ramp.Gangway) seats = 1.3f;   // ⭐ CE-19039 — a narrow deck: near the gangway, clear of its end
            var p = hinge + inward * (seats + 1.2f + 3f * (float)(f - Math.Floor(f))) + across * (((self.Index % 3) - 1) * 1.1f);
            return new Vector3(p.X, p.Y, ramp.HingeZ);
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        private static bool RampDown(EntityRepository world, Entity vehicle, int slot, OpeningDto ramp)
            => world.HasSingletonUnmanaged<GlobalTime>()
               && VehicleOpeningsCatalog.RampProgress(world, vehicle, slot, ramp, world.GetSingletonUnmanagedRO<GlobalTime>().TotalTime) >= 1f;

        private static bool RampMoving(EntityRepository world, Entity vehicle, int slot)
            => world.IsComponentTypeRegistered<VehicleOpenings>() && world.HasComponent<VehicleOpenings>(vehicle)
               && world.GetComponentRO<VehicleOpenings>(vehicle).IsOpenOrOpening(slot);

        private static void Ask(EntityRepository world, Entity self, Entity vehicle, OpeningDto ramp, OpeningVerb verb)
        {
            if (world.Bus.IsRegistered<OpeningRequestEvent>())
                world.Bus.Publish(new OpeningRequestEvent { Vehicle = vehicle, Man = self, Verb = verb, DoorPlus1 = (byte)(ramp.Id + 1) });
        }
    }
}
