using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13409</c> (📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6h; the motion contract agreed with the IG) — getting in and out of a vehicle through a DOOR: a timed crossing
    /// (<see cref="LinkTraversal"/>, <see cref="TraversalKind.EnterVehicle"/> / <see cref="TraversalKind.ExitVehicle"/>) between the point where a man stands to use the door and the seat's declared place.
    /// <para>⭐ Only a door that declares its point and a seat that declares its place (DB-1): every other type boards as before. A man who is down or carried does not cross (DB-7). ⛔ The trench climb is another arm:
    /// nothing here touches it.</para>
    /// </summary>
    public static class BoardingDoors
    {
        /// <summary>⭐ <c>CE-13418</c> — getting in or <paramref name="out"/> by <paramref name="door"/>: its own data (the TKB), else its style's.</summary>
        public static BoardingClipDto ClipOf(OpeningDto door, bool @out) => (@out ? door.Out : door.In) ?? BoardingClipDto.Of(door.Style, @out);

        /// <summary>How long a man takes to get out of <paramref name="seat"/> by its door (s); 0 when it has none.</summary>
        public static float SecondsOut(EntityRepository repo, Entity vehicle, int seat) => Of(repo, vehicle, seat, out var door, out _) ? ClipOf(door, @out: true).Seconds : 0f;

        /// <summary>A man just given a seat crosses to it from within this of its door point (m); from farther he is put in it, as before.</summary>
        public const float NearDoorM = 2.5f;

        /// <summary>He stands at the door within this of its point (m). 📐 CE-13418: 0.5 was tried, for the IG draws his clip at the point — three men who all wanted the seat beside the driver then stood jammed at its door for
        /// 12 s (<c>lc-car-doors</c>), each kept off the point by the others.</summary>
        public const float AtDoorM = 0.8f;

        /// <summary>He is in his seat within this of it (m).</summary>
        public const float SeatedM = 0.5f;

        /// <summary>A vehicle at this speed or faster is driving (m/s): nobody crosses to it.</summary>
        public const float DrivingMps = 0.5f;

        /// <summary>The door serving <paramref name="seat"/> of <paramref name="vehicle"/> that a man crosses through; false when the type declares none, or the seat no place.</summary>
        public static bool Of(EntityRepository repo, Entity vehicle, int seat, out OpeningDto door, out Vector3 seatLocal)
        {
            door = null!; seatLocal = default;
            if (seat < 0 || seat >= PassengerBuffer.Capacity || !repo.IsAlive(vehicle) || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)) return false;
            var openings = VehicleOpeningsCatalog.Of(type);
            for (int i = 0; i < openings.Length; i++)
            {
                if (openings[i].Kind != OpeningKind.Door || !openings[i].HasPoint || !openings[i].Seats.Contains(seat)) continue;
                if (type.GetDescriptor<CarrierDefDto>() is not { } carrier || seat >= carrier.Seats.Count || !carrier.Seats[seat].HasPlace) return false;
                door = openings[i];
                seatLocal = new Vector3(carrier.Seats[seat].X, carrier.Seats[seat].Y, carrier.Seats[seat].Z);
                return true;
            }
            return false;
        }

        /// <summary>Where a man stands to use <paramref name="door"/>, in the world, on the ground the vehicle stands on.</summary>
        public static Vector3 PointOf(EntityRepository repo, Entity vehicle, OpeningDto door) => ToWorld(repo, vehicle, new Vector3(door.PointX, door.PointY, 0f));

        /// <summary>Where he stands when he has got out by <paramref name="door"/> (the clip out ends nearer the car than the clip in begins).</summary>
        public static Vector3 ExitPointOf(EntityRepository repo, Entity vehicle, OpeningDto door)
            => door.HasExitPoint ? ToWorld(repo, vehicle, new Vector3(door.ExitPointX, door.ExitPointY, 0f)) : PointOf(repo, vehicle, door);

        private static Vector3 ToWorld(EntityRepository repo, Entity vehicle, Vector3 local)
        {
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(vehicle);
            return v.Position.AsVector3 + Vector3.Transform(local, v.Rotation);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13420</c> (📄 docs/DESIGN_Entity_Control.md §8t D-1) — the door <paramref name="man"/> stands at: of the doors of <paramref name="vehicle"/> that declare where a man stands and
        /// the seats they serve, the one whose point is nearest him. False: the type declares none. Allocation-free (the station's HUD asks it every frame).
        /// </summary>
        public static bool DoorAt(EntityRepository repo, Entity man, Entity vehicle, out OpeningDto door)
        {
            door = null!;
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<SimTransform>(vehicle) || !repo.HasComponent<SimTransform>(man)
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)) return false;
            var openings = VehicleOpeningsCatalog.Of(type);
            var at = repo.GetComponentRO<SimTransform>(man).Position.AsVector3;
            float best = float.MaxValue;
            for (int i = 0; i < openings.Length; i++)
            {
                if (openings[i].Kind != OpeningKind.Door || !openings[i].HasPoint || openings[i].Seats.Count == 0) continue;
                float d = Vector3.DistanceSquared(at, PointOf(repo, vehicle, openings[i]));
                if (d < best) { best = d; door = openings[i]; }
            }
            return door is not null;
        }

        /// <summary>The role of <paramref name="seat"/> of <paramref name="vehicle"/> (a list with no declared seats: Passenger).</summary>
        public static SeatRole RoleOf(EntityRepository repo, Entity vehicle, int seat)
            => repo.HasComponent<CarrierSeats>(vehicle) && seat >= 0 && seat < PassengerBuffer.Capacity ? repo.GetComponentRO<CarrierSeats>(vehicle).Roles[seat] : SeatRole.Passenger;

        /// <summary>The first free seat <paramref name="door"/> serves whose role is <paramref name="role"/> (any role when null), in the door's own order; −1: none.</summary>
        public static int FreeSeatOf(EntityRepository repo, Entity vehicle, OpeningDto door, SeatRole? role = null)
        {
            if (!repo.HasComponent<PassengerBuffer>(vehicle)) return -1;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            for (int i = 0; i < door.Seats.Count; i++)
            {
                int seat = door.Seats[i];
                if (seat < 0 || seat >= PassengerBuffer.Capacity || !list.Passengers[seat].IsNull) continue;
                if (role is { } r && RoleOf(repo, vehicle, seat) != r) continue;
                return seat;
            }
            return -1;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13420</c> (§8t D-4) — the seat a PLAYER boarding as <paramref name="role"/> takes: a free one of that role served by the door he stands at (<see cref="DoorAt"/>); −1: none
        /// there (or no doors). <see cref="Embarkation.SeatFor"/> asks it first for a possessed man, so the menu, his walk and the owner's seat agree by construction.
        /// </summary>
        public static int SeatAtDoor(EntityRepository repo, Entity man, Entity vehicle, SeatRole role)
            => DoorAt(repo, man, vehicle, out var door) ? FreeSeatOf(repo, vehicle, door, role) : -1;

        /// <summary>
        /// ⭐ <c>CE-13418</c> ⑤ — the ramp men board <paramref name="seat"/> of <paramref name="vehicle"/> by, on foot from its lip: a LAND vehicle's, one with no deck men walk about on (an infantry fighting vehicle).
        /// ⛔ Not a landing craft's, a ferry's or an aircraft's: those have a deck and their own way aboard (<c>DeckNodes</c>).
        /// </summary>
        public static bool RampOf(EntityRepository repo, Entity vehicle, int seat, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return seat >= 0 && repo.IsAlive(vehicle) && VehicleOpeningsCatalog.RampServing(repo, vehicle, seat, out slot, out ramp) && !Embarkation.IsBoat(repo, vehicle)
                   && !Fdp.Toolkit.Motion.Locomotions.IsAircraft(repo, vehicle)
                   && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type) && type.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>() == null;
        }

        /// <summary>⭐ <c>CE-13418</c> ⑤ — a man on his feet waits for that ramp: it is not down yet. ⛔ Not for a vehicle that drives (he is put in, as through a door).</summary>
        public static bool WaitsForRamp(EntityRepository repo, Entity man, Entity vehicle, int seat, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return repo.HasSingletonUnmanaged<GlobalTime>() && RampOf(repo, vehicle, seat, out slot, out ramp) && Walks(repo, man) && !Drives(repo, vehicle)
                   && VehicleOpeningsCatalog.RampProgress(repo, vehicle, slot, ramp, repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime) < 1f;
        }

        /// <summary>Where <paramref name="man"/> walks to board <paramref name="vehicle"/> as <paramref name="role"/>: the door of the seat he would get; false ⇒ <see cref="Embarkation.BoardingPoint"/>.</summary>
        public static bool TryPointFor(EntityRepository repo, Entity man, Entity vehicle, SeatRole role, out Vector3 point)
        {
            point = default;
            int seat = Embarkation.SeatFor(repo, man, vehicle, role);
            if (repo.HasComponent<SimTransform>(vehicle) && RampOf(repo, vehicle, seat, out _, out var ramp)) { point = ToWorld(repo, vehicle, VehicleOpeningsCatalog.RampLipLocal(ramp, 0f)); return true; }
            if (!Of(repo, vehicle, seat, out var door, out _) || !repo.HasComponent<SimTransform>(vehicle)) return false;
            point = PointOf(repo, vehicle, door);
            return true;
        }

        /// <summary>The room a man keeps off the hull he walks round, and his own half width (m).</summary>
        public const float HullRoomM = 0.3f, HalfManM = 0.25f;
        /// <summary>A walk ends within 0.5 m of its point, with others round it: this near a corner (itself 1 m off the hull), he has reached it (m).</summary>
        public const float AtCornerM = 1f;

        [System.ThreadStatic] private static Fdp.Toolkit.Navigation.VesselBoxes? t_hull;

        /// <summary>
        /// ⭐⭐ <c>CE-13421</c> — where <paramref name="man"/>, on foot, heads for NOW on his way to <paramref name="point"/> at <paramref name="vehicle"/>: the point itself when the hull is not in the way, else the
        /// corner he goes round it by. The swimmers' one detour (<see cref="Fdp.Toolkit.Navigation.OpenWaterSteer"/>) on dry ground, with the one vehicle he boards. ⛔ Only a standing land vehicle.
        /// 📐 Six men in front of a Puma walked to its ramp THROUGH it, 0.6 m inside the hull: a live vehicle is not in the walking mesh, and avoidance knows only its middle.
        /// </summary>
        public static Vector3 RoundHull(EntityRepository repo, Entity man, Entity vehicle, Vector3 point)
        {
            if (Embarkation.IsBoat(repo, vehicle) || Fdp.Toolkit.Motion.Locomotions.IsAircraft(repo, vehicle) || Drives(repo, vehicle)
                || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>() || !repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(vehicle)) return point;
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(vehicle);
            var (length, width) = Fdp.Toolkit.Spatial.Eqs.VehicleCover.DimensionsOf(repo, vehicle, in repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(vehicle));
            float yaw = Fdp.Toolkit.Terrain.TerrainObstacles.Yaw(t.Rotation);
            var boxes = t_hull ??= new Fdp.Toolkit.Navigation.VesselBoxes();
            boxes.Clear();
            boxes.Add(new Fdp.Toolkit.Navigation.VesselBox { Centre = new Vector2(t.Position.X, t.Position.Y), Axis = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), HalfLength = length * 0.5f, HalfWidth = width * 0.5f, Entity = vehicle });
            var at = repo.GetComponentRO<SimTransform>(man).Position;
            var from = new Vector2(at.X, at.Y);
            var goal = new Vector2(point.X, point.Y);
            var head = goal;
            // ⭐ the straight line clears the hull by his own width ⇒ he goes: the corners are set further out than this test, so he never turns back to one. 📐 With one distance for both, a man 2 cm outside it
            //   was sent to the corner and to the ramp in turn, each time a new walk, and never got aboard
            if (HeadFor(from, goal, 0f) == goal) return point;
            for (int corner = 0; corner < 4; corner++)   // a corner he is as good as at is behind him: from there to the next
            {
                head = HeadFor(from, goal, HullRoomM);
                if (head == goal || Vector2.Distance(head, new Vector2(at.X, at.Y)) > AtCornerM) break;
                from = head;
            }
            return head == goal ? point : new Vector3(head, point.Z);

            Vector2 HeadFor(Vector2 a, Vector2 b, float room)
            {
                var detour = default(Fdp.Toolkit.Navigation.OpenWaterDetour);
                return Fdp.Toolkit.Navigation.OpenWaterSteer.Heading(new Fdp.Toolkit.Navigation.Mover { Position = a, Speed = 1.5f, HalfWidth = HalfManM, HalfLength = HalfManM, Pad = room, Self = man },
                                                                     b, boxes, ref detour, new DryGround());
            }
        }

        private readonly struct DryGround : Fdp.Toolkit.Navigation.IOpenWater { public bool IsOpen(Vector2 p) => true; }

        /// <summary>The boarding point of <paramref name="man"/>: his seat's door, else beside the hull.</summary>
        public static Vector3 PointFor(EntityRepository repo, Entity man, Entity vehicle, SeatRole role = SeatRole.Passenger)
            => TryPointFor(repo, man, vehicle, role, out var point) ? point : Embarkation.BoardingPoint(repo, vehicle);

        /// <summary>Can <paramref name="man"/> cross by himself: a person, on his feet.</summary>
        private static bool Walks(EntityRepository repo, Entity man)
            => !Fdp.Toolkit.Combat.Items.IsMountable(repo, man) && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, man);

        /// <summary>It moves, or it is in the air (a hovering helicopter): nobody steps in or out through its door.</summary>
        private static bool Drives(EntityRepository repo, Entity vehicle)
            => (repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightState>() && repo.HasComponent<Fdp.Toolkit.Motion.FlightState>(vehicle) && repo.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(vehicle).Airborne != 0)
               || repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(vehicle)
               && repo.GetComponentRO<SimVelocity>(vehicle).Linear.LengthSquared() >= DrivingMps * DrivingMps;

        /// <summary>
        /// <paramref name="man"/> has just been given <paramref name="seat"/> and stands at its door: the crossing in, begun where his position is owned (the carry). False: he is put in the seat, as before.
        /// </summary>
        public static bool TryEnter(EntityRepository repo, Entity man, Entity vehicle, int seat, out LinkTraversal crossing)
        {
            crossing = default;
            if (!Walks(repo, man) || Drives(repo, vehicle) || !Of(repo, vehicle, seat, out var door, out var place)) return false;
            var at = repo.GetComponentRO<SimTransform>(man).Position.AsVector3;
            if (Vector3.Distance(at, PointOf(repo, vehicle, door)) > NearDoorM) return false;
            return Begin(repo, TraversalKind.EnterVehicle, at, ToWorld(repo, vehicle, place), vehicle, door, out crossing);
        }

        /// <summary><paramref name="man"/> leaves <paramref name="seat"/>: the crossing out, from the seat's place to its door's point.</summary>
        public static bool TryExit(EntityRepository repo, Entity man, Entity vehicle, int seat, out LinkTraversal crossing)
        {
            crossing = default;
            return repo.IsComponentTypeRegistered<LinkTraversal>() && Walks(repo, man) && !Drives(repo, vehicle) && Of(repo, vehicle, seat, out var door, out var place)
                   && Begin(repo, TraversalKind.ExitVehicle, ToWorld(repo, vehicle, place), ExitPointOf(repo, vehicle, door), vehicle, door, out crossing);
        }

        private static bool Begin(EntityRepository repo, TraversalKind kind, Vector3 from, Vector3 to, Entity vehicle, OpeningDto door, out LinkTraversal crossing)
        {
            crossing = default;
            if (LinkTraversals.Begin(kind, from, to, 0, 0f) is not { } c) return false;
            c.OpeningIdPlus1 = (byte)(door.Id + 1);
            c.Side = (sbyte)MathF.Sign(door.PointY);
            c.Vehicle = vehicle;
            var clip = ClipOf(door, kind == TraversalKind.ExitVehicle);
            float full = MathF.Max(clip.Seconds, 0.01f), side = c.Side < 0 ? -1f : 1f, rad = side * MathF.PI / 180f;
            c.Duration = full;
            c.MovesFrom = clip.MovesFrom / full; c.MovesTo = MathF.Max(clip.MovesTo / full, 1e-4f);
            c.TurnsFrom = clip.TurnsFrom / full; c.TurnsTo = clip.TurnsTo / full;
            var ahead = Vector3.Transform(Vector3.UnitX, repo.GetComponentRO<SimTransform>(vehicle).Rotation);
            c.YawFrom = MathF.Atan2(ahead.Y, ahead.X) + clip.HeadingFromDegrees * rad;
            c.YawTurn = (clip.HeadingToDegrees - clip.HeadingFromDegrees) * rad;
            crossing = c;
            return true;
        }

        /// <summary>Is <paramref name="man"/> on a crossing of <paramref name="kind"/>?</summary>
        public static bool On(ISimulationView view, Entity man, TraversalKind kind)
            => !(view is EntityRepository r && !r.IsComponentTypeRegistered<LinkTraversal>()) && view.HasComponent<LinkTraversal>(man) && view.GetComponentRO<LinkTraversal>(man).Kind == kind;

        /// <summary>
        /// Is <paramref name="man"/> in <paramref name="vehicle"/>'s own doorway, getting in or out? Its hull never strikes or crushes him there. 📐 Two medics stepped out while their 5 t
        /// ambulance still rolled at 0.4 m/s, and the run-over rule (from 0.3 m/s) killed both under it.
        /// </summary>
        public static bool InDoorwayOf(EntityRepository repo, Entity man, Entity vehicle)
            => repo.IsComponentTypeRegistered<LinkTraversal>() && repo.HasComponent<LinkTraversal>(man)
               && repo.GetComponentRO<LinkTraversal>(man) is { Kind: TraversalKind.EnterVehicle or TraversalKind.ExitVehicle } c && c.Vehicle == vehicle;

        /// <summary>
        /// <paramref name="man"/> has a seat in <paramref name="vehicle"/> and is not in it yet: on the crossing, or — on a node the crossing has not reached — standing at its door still.
        /// </summary>
        public static bool StillGettingIn(EntityRepository repo, Entity man, Entity vehicle)
        {
            if (On(repo, man, TraversalKind.EnterVehicle)) return true;
            if (!repo.HasComponent<IsEmbarkedTag>(man) || !repo.HasComponent<SimTransform>(man) || !repo.HasComponent<SimTransform>(vehicle)) return false;
            var at = repo.GetComponentRO<SimTransform>(man).Position.AsVector3;
            if (Vector3.Distance(at, repo.GetComponentRO<SimTransform>(vehicle).Position.AsVector3) <= SeatedM || !Walks(repo, man) || Drives(repo, vehicle)) return false;   // seated: the carry holds him at the vehicle's own place
            return Of(repo, vehicle, repo.GetComponentRO<IsEmbarkedTag>(man).Seat, out var door, out _) && Vector3.Distance(at, PointOf(repo, vehicle, door)) <= NearDoorM;
        }

        /// <summary>Is somebody other than <paramref name="but"/> using the door of <paramref name="seat"/> now, in or out (DB-3)? He waits his turn.</summary>
        public static bool Busy(EntityRepository repo, Entity vehicle, int seat, Entity but)
        {
            if (!repo.IsComponentTypeRegistered<LinkTraversal>() || !Of(repo, vehicle, seat, out var door, out _)) return false;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var other = list.Passengers[i];
                if (other.IsNull || other == but || !repo.IsAlive(other) || !door.Seats.Contains(i)) continue;
                if (StillGettingIn(repo, other, vehicle)) return true;
            }
            var point = ExitPointOf(repo, vehicle, door);
            foreach (var man in repo.Query().With<LinkTraversal>().Build())
            {
                if (man == but) continue;
                ref readonly var c = ref repo.GetComponentRO<LinkTraversal>(man);
                if (c.Kind == TraversalKind.ExitVehicle && Vector3.Distance(c.To, point) < SeatedM) return true;
            }
            return false;
        }

        /// <summary>Is anybody getting into or out of <paramref name="vehicle"/> through a door now? (A man waiting for his turn does not give up meanwhile.)</summary>
        public static bool InUse(EntityRepository repo, Entity vehicle, Entity but)
        {
            for (int seat = 0; seat < PassengerBuffer.Capacity; seat++) if (Busy(repo, vehicle, seat, but)) return true;
            return false;
        }
    }
}
