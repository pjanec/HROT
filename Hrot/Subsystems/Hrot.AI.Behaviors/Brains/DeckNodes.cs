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
        /// <summary>Beyond the ramp's lip, where the walk up starts (m) — within the arbiter's reach of the hull. ⭐ CE-3801 (backend, cross-lane): OUTSIDE the lip — it was
        /// 0.3 m inside, so a ramp lowering came down over a man waiting there (and from the water he could not climb onto what was above him).</summary>
        private const float FootM = 0.35f, ArriveM = 0.5f, AtFootM = 1.2f;

        /// <summary>True when <paramref name="vehicle"/> has no free passenger seat and a deck a man can walk onto over its ramp.</summary>
        public static bool Applies(EntityRepository world, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return Fdp.Toolkit.Behavior.Embarkation.FreeSeat(world, vehicle, SeatRole.Passenger) < 0
                && world.IsComponentTypeRegistered<FramedBuilding>() && world.HasComponent<FramedBuilding>(vehicle)
                && VehicleOpeningsCatalog.RampServing(world, vehicle, -1, out slot, out ramp);
        }

        /// <summary>One tick: Success once he stands on the deck at his place.</summary>
        public static NodeStatus Stand(ref EmbarkNodeParams p, Entity self, EntityRepository world, Entity vehicle, int slot, OpeningDto ramp)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(vehicle)
                || !world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle)) return NodeStatus.Failure;
            int id = (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle).Value;
            float speed = p.Speed > 0f ? p.Speed : EmbarkNodes.DefaultSpeed;
            ref readonly var v = ref world.GetComponentRO<SimTransform>(vehicle);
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

            // the ramp's foot in the world: just outside its lip, where the arbiter still counts him as at the hull
            float a = ramp.DownDegrees * (MathF.PI / 180f), facing = ramp.FacingDegrees * (MathF.PI / 180f);
            float reach = ramp.LengthM * MathF.Sin(a) + FootM;
            var foot = v.Position.AsVector3 + Vector3.Transform(new Vector3(ramp.HingeX + reach * MathF.Cos(facing), ramp.HingeY + reach * MathF.Sin(facing), 0f), v.Rotation);
            if (!aboard && p.Walking != 2)
            {
                // ⛔ let a walk to the foot END: sent again, or cut short, from the water he is planned by way of the bank
                if (p.Walking == 1 && Vector3.Distance(foot, p.WalkTo) <= EmbarkNodes.RewalkMetres && LocomotionMoveTo.Status(world, self) == NodeStatus.Running)
                    return NodeStatus.Running;
                if (Vector2.Distance(Flat(at), Flat(foot)) > AtFootM)
                {
                    if (p.Walking != 1) p.Walks = 0;
                    if (p.Walks >= EmbarkNodes.MaxWalks) { p.Walking = 0; p.Walks = 0; return NodeStatus.Failure; }
                    if (!LocomotionMoveTo.Issue(world, self, foot, speed, ArriveM, onSurface: true, source: MoveSource.Embark,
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
