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
        public static float SecondsOut(EntityRepository repo, Entity vehicle, int seat) => RampOf(repo, vehicle, seat, out _, out var ramp) ? (ramp.LengthM + 1f) / RampWalkMps : Of(repo, vehicle, seat, out var door, out _) ? ClipOf(door, @out: true).Seconds : 0f;

        /// <summary>A man just given a seat crosses to it from within this of its door point (m); from farther he is put in it, as before.</summary>
        public const float NearDoorM = 2.5f;

        /// <summary>He stands at the door within this of its point (m). 📐 CE-13418: 0.5 was tried, for the IG draws his clip at the point — three men who all wanted the seat beside the driver then stood jammed at its door for
        /// 12 s (<c>lc-car-doors</c>), each kept off the point by the others.</summary>
        public const float AtDoorM = 0.8f;

        /// <summary>⭐ CE-13447 — how fast a man walks up or down a ramp (m/s).</summary>
        public const float RampWalkMps = 1.3f;

        /// <summary>He is in his seat within this of it (m).</summary>
        public const float SeatedM = 0.5f;

        /// <summary>A vehicle pushed or driven off at this speed (m/s) with a man half in: he is in his seat at once.</summary>
        public const float DrivingMps = 0.5f;

        /// <summary>⭐ <c>CE-13470</c> — a vehicle slower than this STANDS (m/s), and only then does anybody begin to get in or out. 📐 At 0.5 an officer opened his door while his car still rolled (the user, live).</summary>
        public const float StandsMps = 0.15f;

        /// <summary>
        /// The door serving <paramref name="seat"/> of <paramref name="vehicle"/> that a man crosses through, and the place inside he crosses to; false when the type declares none.
        /// ⭐ <c>CE-13447</c> (§6h.3) — DB-22: a seat no door names takes the nearest one that serves any (a ramp's seat its ramp) · DB-19: a man who STANDS at his seat (the HMMWV's gunner, in the roof ring) gets down
        /// into the cab and out by the door that names him: the crossing runs to the first seat that door serves.
        /// </summary>
        public static bool Of(EntityRepository repo, Entity vehicle, int seat, out OpeningDto door, out Vector3 seatLocal)
        {
            door = null!; seatLocal = default;
            if (!Carrier(repo, vehicle, seat, out var openings, out var carrier)) return false;
            bool placed = carrier.Seats[seat].HasPlace && carrier.Seats[seat].Pose != SeatPose.Stand;   // ⭐ CE-13470 — who stands in a pickup's bed has no door unless one NAMES his seat: he climbs over the side, as before
            float best = float.MaxValue;
            for (int i = 0; i < openings.Length; i++)
            {
                if (!Serves(openings[i])) continue;
                if (openings[i].Seats.Contains(seat)) { door = openings[i]; break; }
                if (!placed) continue;
                float dx = openings[i].PointX - carrier.Seats[seat].X, dy = openings[i].PointY - carrier.Seats[seat].Y;
                if (dx * dx + dy * dy < best) { best = dx * dx + dy * dy; door = openings[i]; }
            }
            if (door is null) return false;
            int to = placed && door.Seats.Contains(seat) ? seat : door.Seats[0];
            if (to >= carrier.Seats.Count || !carrier.Seats[to].HasPlace) return false;
            seatLocal = new Vector3(carrier.Seats[to].X, carrier.Seats[to].Y, carrier.Seats[to].Z);
            return true;
        }

        private static bool Serves(OpeningDto o) => o.Kind == OpeningKind.Door && o.HasPoint && o.Seats.Count > 0;

        private static bool Carrier(EntityRepository repo, Entity vehicle, int seat, out OpeningDto[] openings, out CarrierDefDto carrier)
        {
            openings = null!; carrier = null!;
            if (seat < 0 || seat >= PassengerBuffer.Capacity || !repo.IsAlive(vehicle) || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)) return false;
            openings = VehicleOpeningsCatalog.Of(type);
            if (openings.Length == 0 || type.GetDescriptor<CarrierDefDto>() is not { } c || seat >= c.Seats.Count) return false;
            carrier = c;
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13447</c> DB-23 — the door he takes NOW: his own (<see cref="Of"/>), or, when something stands in it (a parked hull over its point, no ground to walk on), the nearest other one of the vehicle.
        /// With none free, <paramref name="blocked"/> says whether he must wait: only a HULL makes him wait; where no door has walkable ground (a car on a ferry's deck) he goes by his own. False: no doors.
        /// </summary>
        public static bool DoorFor(EntityRepository repo, Entity man, Entity vehicle, int seat, out OpeningDto door, out Vector3 seatLocal, out bool blocked)
        {
            blocked = false;
            if (!Of(repo, vehicle, seat, out door, out seatLocal)) return false;
            if (!repo.HasComponent<SimTransform>(vehicle)) return true;
            bool hull = UnderHull(repo, vehicle, door);
            if (!hull && Ground(repo, vehicle, door)) return true;
            Carrier(repo, vehicle, seat, out var openings, out _);
            OpeningDto? other = null;
            float best = float.MaxValue;
            for (int i = 0; i < openings.Length; i++)
            {
                if (!Serves(openings[i]) || ReferenceEquals(openings[i], door)) continue;
                float dx = openings[i].PointX - seatLocal.X, dy = openings[i].PointY - seatLocal.Y, d = dx * dx + dy * dy;
                if (d < best && !UnderHull(repo, vehicle, openings[i]) && Ground(repo, vehicle, openings[i])) { best = d; other = openings[i]; }
            }
            if (other is not null) door = other; else blocked = hull;
            return true;
        }

        private static bool UnderHull(EntityRepository repo, Entity vehicle, OpeningDto door)
            => Fdp.Toolkit.Navigation.VesselBoxes.InStanding(repo, ExitPointOf(repo, vehicle, door), global::CarKinem.Systems.CarKinematicsSystem.VehicleStandingMps, 0.1f, vehicle);

        // ⛔ the walking mesh as such, never the man's own layers: a bearer asks for the casualty he loads, and another man's components are not his to read in the parallel phase (R-4214)
        private static bool Ground(EntityRepository repo, Entity vehicle, OpeningDto door)
        {
            if (!repo.HasSingletonManaged<INavmeshProvider>() || repo.GetSingletonManaged<INavmeshProvider>() is not { } mesh) return true;
            var at = ExitPointOf(repo, vehicle, door);
            return global::CarKinem.Controllers.ManualMotion.IsOnMesh(mesh, (uint)NavLayerMask.Infantry, new Vector2(at.X, at.Y), at.Z);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13447</c> DB-20 — <paramref name="vehicle"/> still drives and <paramref name="man"/>, on his feet, has a door or a ramp to use: he waits until it stands, in and out.
        /// </summary>
        public static bool WaitsForStop(EntityRepository repo, Entity man, Entity vehicle, int seat)
            => repo.IsAlive(vehicle) && Drives(repo, vehicle) && Crosses(repo, man, vehicle, seat);

        /// <summary>⭐ <c>CE-13447</c> — a man on his feet with a door or a ramp for <paramref name="seat"/> of <paramref name="vehicle"/>: he gets in and out over time, never at once.</summary>
        public static bool Crosses(EntityRepository repo, Entity man, Entity vehicle, int seat)
            => repo.IsComponentTypeRegistered<LinkTraversal>() && repo.IsAlive(vehicle) && repo.IsAlive(man) && Walks(repo, man)
               && (Of(repo, vehicle, seat, out _, out _) || RampOf(repo, vehicle, seat, out _, out _));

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
            if (!DoorFor(repo, man, vehicle, seat, out var door, out _, out _) || !repo.HasComponent<SimTransform>(vehicle)) return false;
            point = PointOf(repo, vehicle, door);
            return true;
        }

        /// <summary>The boarding point of <paramref name="man"/>: his seat's door, else beside the hull.</summary>
        public static Vector3 PointFor(EntityRepository repo, Entity man, Entity vehicle, SeatRole role = SeatRole.Passenger)
            => TryPointFor(repo, man, vehicle, role, out var point) ? point : Embarkation.BoardingPoint(repo, vehicle);

        /// <summary>Can <paramref name="man"/> cross by himself: a person, on his feet.</summary>
        internal static bool Walks(EntityRepository repo, Entity man)
            => !Fdp.Toolkit.Combat.Items.IsMountable(repo, man) && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, man);

        /// <summary>It moves (<see cref="StandsMps"/>), or it is in the air (a hovering helicopter): nobody steps in or out through its door.</summary>
        private static bool Drives(EntityRepository repo, Entity vehicle)
            => (repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightState>() && repo.HasComponent<Fdp.Toolkit.Motion.FlightState>(vehicle) && repo.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(vehicle).Airborne != 0)
               || repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(vehicle)
               && repo.GetComponentRO<SimVelocity>(vehicle).Linear.LengthSquared() >= StandsMps * StandsMps;

        /// <summary>
        /// <paramref name="man"/> has just been given <paramref name="seat"/> and stands at its door: the crossing in, begun where his position is owned (the carry). False: he is put in the seat, as before.
        /// </summary>
        public static bool TryEnter(EntityRepository repo, Entity man, Entity vehicle, int seat, out LinkTraversal crossing)
        {
            crossing = default;
            if (!Walks(repo, man) || Drives(repo, vehicle)) return false;
            var at = repo.GetComponentRO<SimTransform>(man).Position.AsVector3;
            if (RampOf(repo, vehicle, seat, out _, out var ramp))   // ⭐ CE-13447 DB-18 — up the ramp, to its top: inside, the vehicle's own carry takes him
                return Vector3.Distance(at, ToWorld(repo, vehicle, VehicleOpeningsCatalog.RampLipLocal(ramp, 0f))) <= NearDoorM
                       && Begin(repo, TraversalKind.EnterVehicle, at, ToWorld(repo, vehicle, TopOf(ramp)), vehicle, ramp, out crossing);
            if (!DoorFor(repo, man, vehicle, seat, out var door, out var place, out _)) return false;
            if (Vector3.Distance(at, PointOf(repo, vehicle, door)) > NearDoorM) return false;
            return Begin(repo, TraversalKind.EnterVehicle, at, ToWorld(repo, vehicle, place), vehicle, door, out crossing);
        }

        /// <summary>The top of a ramp, where the vehicle's floor begins (its frame).</summary>
        private static Vector3 TopOf(OpeningDto ramp) => new(ramp.HingeX, ramp.HingeY, ramp.HingeZ);

        /// <summary><paramref name="man"/> leaves <paramref name="seat"/>: the crossing out, from the seat's place to its door's point, or from a ramp's top to its foot.</summary>
        /// <param name="decided">The vehicle's owner has let him go already (this node only moves him): that the vehicle rolls by this node's picture of it changes nothing.</param>
        public static bool TryExit(EntityRepository repo, Entity man, Entity vehicle, int seat, out LinkTraversal crossing, bool decided = false)
        {
            crossing = default;
            if (!repo.IsComponentTypeRegistered<LinkTraversal>() || !Walks(repo, man) || (!decided && Drives(repo, vehicle)) || !repo.HasComponent<SimTransform>(vehicle)) return false;
            if (RampOf(repo, vehicle, seat, out _, out var ramp))   // ⭐ DB-18 — each to his own place beside the foot (the next man follows 0.9 s behind)
                return Begin(repo, TraversalKind.ExitVehicle, ToWorld(repo, vehicle, TopOf(ramp)), ToWorld(repo, vehicle, VehicleOpeningsCatalog.RampFootLocal(ramp, seat, PassengerBuffer.Capacity)), vehicle, ramp, out crossing);
            return DoorFor(repo, man, vehicle, seat, out var door, out var place, out _)
                   && Begin(repo, TraversalKind.ExitVehicle, ToWorld(repo, vehicle, place), ExitPointOf(repo, vehicle, door), vehicle, door, out crossing);
        }

        private static bool Begin(EntityRepository repo, TraversalKind kind, Vector3 from, Vector3 to, Entity vehicle, OpeningDto door, out LinkTraversal crossing)
        {
            crossing = default;
            if (LinkTraversals.Begin(kind, from, to, 0, 0f) is not { } c) return false;
            c.OpeningIdPlus1 = (byte)(door.Id + 1);
            c.Side = (sbyte)MathF.Sign(door.PointY);
            c.Vehicle = vehicle;
            if (door.Kind == OpeningKind.Ramp)   // ⭐ CE-13447 DB-18 — he WALKS it: an even pace, facing the way he goes
            {
                var way = to - from;
                c.Side = 0;
                c.Duration = MathF.Max(way.Length() / RampWalkMps, 0.1f);
                c.MovesTo = 1f;
                c.YawFrom = MathF.Atan2(way.Y, way.X);
                crossing = c;
                return true;
            }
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
            int seat = repo.GetComponentRO<IsEmbarkedTag>(man).Seat;
            if (RampOf(repo, vehicle, seat, out _, out var ramp)) return Vector3.Distance(at, ToWorld(repo, vehicle, VehicleOpeningsCatalog.RampLipLocal(ramp, 0f))) <= NearDoorM;
            return DoorFor(repo, man, vehicle, seat, out var door, out _, out _) && Vector3.Distance(at, PointOf(repo, vehicle, door)) <= NearDoorM;
        }

        /// <summary>⭐ <c>CE-13447</c> — has anyone a seat in <paramref name="vehicle"/> and is not in it yet (<see cref="StillGettingIn"/>)? 0 B.</summary>
        public static bool AnyoneGettingIn(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsComponentTypeRegistered<LinkTraversal>() || !repo.IsComponentTypeRegistered<PassengerBuffer>() || !repo.HasComponent<PassengerBuffer>(vehicle)) return false;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            if (list.Count == 0) return false;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
                if (!list.Passengers[i].IsNull && repo.IsAlive(list.Passengers[i]) && StillGettingIn(repo, list.Passengers[i], vehicle)) return true;
            return false;
        }

        /// <summary>Is somebody other than <paramref name="but"/> using the door of <paramref name="seat"/> now, in or out (DB-3)? He waits his turn.</summary>
        public static bool Busy(EntityRepository repo, Entity vehicle, int seat, Entity but) => Busy(repo, vehicle, seat, but, but);

        private static bool Busy(EntityRepository repo, Entity vehicle, int seat, Entity goes, Entity but)
        {
            if (!repo.IsComponentTypeRegistered<LinkTraversal>() || RampOf(repo, vehicle, seat, out _, out _)) return false;   // a ramp has its own pace (DB-16)
            OpeningDto door;
            if (goes.IsNull) { if (!Of(repo, vehicle, seat, out door, out _)) return false; }
            else if (!DoorFor(repo, goes, vehicle, seat, out door, out _, out _)) return false;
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

        /// <summary>⭐ <c>CE-13448</c> — is a man crossing in a door of <paramref name="vehicle"/> right now, in or out? The mover's own test, for whoever else moves it (SUMO). 0 B.</summary>
        public static bool SomeoneInTheDoor(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsComponentTypeRegistered<LinkTraversal>()) return false;
            foreach (var man in repo.Query().With<LinkTraversal>().Build())
                if (repo.GetComponentRO<LinkTraversal>(man) is { Kind: TraversalKind.EnterVehicle or TraversalKind.ExitVehicle } c && c.Vehicle == vehicle) return true;
            return false;
        }

        /// <summary>Is anybody getting into or out of <paramref name="vehicle"/> through a door now? (A man waiting for his turn does not give up meanwhile.)</summary>
        public static bool InUse(EntityRepository repo, Entity vehicle, Entity but)
        {
            for (int seat = 0; seat < PassengerBuffer.Capacity; seat++) if (Busy(repo, vehicle, seat, Entity.Null, but)) return true;
            if (repo.IsComponentTypeRegistered<LinkTraversal>())   // ⭐ CE-13447 — and over its ramp
                foreach (var man in repo.Query().With<LinkTraversal>().Build())
                    if (man != but && InDoorwayOf(repo, man, vehicle)) return true;
            return false;
        }
    }
}
