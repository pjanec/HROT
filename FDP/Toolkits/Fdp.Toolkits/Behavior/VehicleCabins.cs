using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>A door of a vehicle's cabin (<see cref="VehicleCabins"/>), in the vehicle's frame: the opening it is, and where a man stands just inside and just outside it.</summary>
    public readonly record struct CabinDoor(byte Opening, Vector3 Inside, Vector3 Outside);

    /// <summary>
    /// ⭐⭐ <c>CE-3759</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11c, §11e C / F) — what a behaviour knows of a vehicle with a CABIN (a type with a layout men walk in, <c>pathsAboard</c>): its doors,
    /// where its seats are, whether a door stands open. Type data and the vehicle's own replicated state only — no terrain is read (R-2037) — so the brain and the muscle answer alike.
    /// 0 B after the first ask of a type.
    /// </summary>
    public static class VehicleCabins
    {
        /// <summary>How far from the door's middle a man stands inside and outside it (m).</summary>
        public const float InsideM = 0.8f, OutsideM = 1.0f;

        private static readonly ConditionalWeakTable<FramePieces, CabinDoor[]> s_doors = new();

        /// <summary>The cabin of <paramref name="vehicle"/>, or null: no layout, or one men do not walk about in.</summary>
        public static FramePieces? Of(EntityRepository repo, Entity vehicle)
        {
            if (vehicle.IsNull || !repo.IsAlive(vehicle) || !repo.IsComponentTypeRegistered<FramedBuilding>() || !repo.HasComponent<FramedBuilding>(vehicle)
                || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return null;
            var pieces = FramePieces.Of(world.FrameAssets, repo.GetComponentRO<FramedBuilding>(vehicle).Template.ToString());
            return pieces.PathsAboard ? pieces : null;
        }

        /// <summary>Its doors that are the vehicle's openings; empty for a deck without any.</summary>
        public static CabinDoor[] DoorsOf(FramePieces cabin) => s_doors.GetValue(cabin, static c =>
        {
            var list = new List<CabinDoor>();
            var centre = (new Vector2(c.Min.X, c.Min.Y) + new Vector2(c.Max.X, c.Max.Y)) * 0.5f;
            foreach (var d in c.Local.Doors)
            {
                if (d.VehicleOpening < 0) continue;
                var wall = c.Local.Panels[d.Panel];
                var along = Vector2.Normalize(wall.B - wall.A);
                var outward = new Vector2(along.Y, -along.X);
                if (Vector2.Dot(outward, d.Center - centre) < 0f) outward = -outward;
                var inside = d.Center - outward * InsideM; var outside = d.Center + outward * OutsideM;
                list.Add(new CabinDoor((byte)d.VehicleOpening, new Vector3(inside, d.SillZ), new Vector3(outside, 0f)));
            }
            return list.ToArray();
        });

        private static readonly ConditionalWeakTable<Fdp.Toolkit.Tkb.Domain.OpeningDto[], CabinDoor[]> s_usable = new();

        /// <summary>
        /// ⭐⭐ <c>CE-13159</c> follow-up (mb-c130-board) — the doors of <paramref name="vehicle"/>'s cabin a man GETS IN AND OUT BY: its cabin doors whose vehicle opening serves a
        /// seat role. ⛔ A door with no role (the C-130's para doors: only the drop opens them, their sill a metre up) is not a way in or out — 📌 the loadmaster walked to
        /// one that nothing would open, and the ramp was never lowered. A type with no openings data keeps every cabin door.
        /// </summary>
        public static CabinDoor[] DoorsOf(EntityRepository repo, Entity vehicle, FramePieces cabin)
        {
            var all = DoorsOf(cabin);
            if (all.Length == 0 || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)) return all;
            var openings = VehicleOpeningsCatalog.Of(type);
            if (openings.Length == 0) return all;
            if (s_usable.TryGetValue(openings, out var usable)) return usable;   // one type, one template: keyed by the type's openings
            var list = new List<CabinDoor>();
            foreach (var d in all)
                for (int i = 0; i < openings.Length; i++)
                    if (openings[i].Id == d.Opening) { if (openings[i].Roles.Count > 0) list.Add(d); break; }
            return s_usable.GetValue(openings, _ => list.ToArray());
        }

        /// <summary>The door nearest <paramref name="local"/> (a place in the vehicle's frame), <paramref name="notBeside"/> a wall's side to avoid (a direction in the frame the fire comes from; zero = any).
        /// False when it has none.</summary>
        public static bool NearestDoor(FramePieces cabin, Vector3 local, Vector2 notBeside, out CabinDoor door)
            => NearestDoor(DoorsOf(cabin), local, notBeside, out door);

        /// <summary>⭐ CE-3810 follow-up (mb-c130-board) — as above, over <paramref name="doors"/> (a type's own: <see cref="DoorsOf(EntityRepository, Entity, FramePieces)"/>).</summary>
        public static bool NearestDoor(CabinDoor[] doors, Vector3 local, Vector2 notBeside, out CabinDoor door)
        {
            door = default;
            float best = float.MaxValue;
            for (int i = 0; i < doors.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(local.X, local.Y), new Vector2(doors[i].Inside.X, doors[i].Inside.Y));
                var outward = new Vector2(doors[i].Outside.X - doors[i].Inside.X, doors[i].Outside.Y - doors[i].Inside.Y);
                if (notBeside != Vector2.Zero && Vector2.Dot(outward, notBeside) > 0f) d += 100f;   // toward the fire: only when there is no other
                if (d < best) { best = d; door = doors[i]; }
            }
            return best < float.MaxValue;
        }

        /// <summary>Whether the opening <paramref name="id"/> of <paramref name="vehicle"/> stands fully open.</summary>
        public static bool IsOpen(EntityRepository repo, Entity vehicle, byte id)
        {
            if (!repo.IsComponentTypeRegistered<VehicleOpenings>() || !repo.HasComponent<VehicleOpenings>(vehicle) || !repo.HasSingletonUnmanaged<GlobalTime>()
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)) return false;
            var openings = VehicleOpeningsCatalog.Of(type);
            for (int i = 0; i < openings.Length; i++)
                if (openings[i].Id == id)
                    return repo.GetComponentRO<VehicleOpenings>(vehicle).ProgressAt(i, openings[i].OpenSeconds, repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime) >= 1f;
            return false;
        }

        /// <summary><paramref name="world"/> in <paramref name="vehicle"/>'s frame.</summary>
        public static Vector3 ToLocal(EntityRepository repo, Entity vehicle, Vector3 world)
        {
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(vehicle);
            return Vector3.Transform(world - t.Position.AsVector3, Quaternion.Conjugate(Quaternion.Normalize(t.Rotation)));
        }

        /// <summary>The vehicle <paramref name="man"/> STANDS in (<see cref="Aboard"/>), or null.</summary>
        public static Entity StandsIn(EntityRepository repo, Entity man)
            => repo.IsComponentTypeRegistered<Aboard>() && repo.HasComponent<Aboard>(man) ? repo.GetComponentRO<Aboard>(man).Frame.Resolve(repo) : Entity.Null;

        /// <summary>The free passenger seat of <paramref name="vehicle"/> nearest <paramref name="local"/> and its place in the vehicle's frame; −1 when none is free (or the type states no places).</summary>
        public static int NearestFreeSeat(EntityRepository repo, Entity vehicle, Vector3 local, out Vector3 place)
        {
            place = default;
            if (!repo.HasComponent<PassengerBuffer>(vehicle) || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type)
                || type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() is not { } carrier) return -1;
            ref readonly var list = ref repo.GetComponentRO<PassengerBuffer>(vehicle);
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < carrier.Seats.Count && i < PassengerBuffer.Capacity; i++)
            {
                var s = carrier.Seats[i];
                if (s.Role != SeatRole.Passenger || !list.Passengers[i].IsNull) continue;
                float d = Vector2.DistanceSquared(new Vector2(s.X, s.Y), new Vector2(local.X, local.Y));
                if (d < bestD) { bestD = d; best = i; place = new Vector3(s.X, s.Y, s.Z); }
            }
            return best;
        }
    }
}
