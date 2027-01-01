using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-4670</c> (VA-S2, VA-8; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — a type's hatches, doors and ramps, resolved ONCE per
    /// type: its class template (the body profile matched by DIS class, <see cref="Fdp.Toolkit.Physics.BodyParts.BodyZones.ClassOpeningsOf"/>) with the type's own
    /// sparse <c>Gen.Openings</c> merged over it by id (replace · <see cref="OpeningDto.Remove"/> drops · a new id adds), capped at
    /// <see cref="VehicleOpenings.Capacity"/>, in id order. The ORDER is the <see cref="VehicleOpenings"/> slot order — every node resolves the same list.
    /// </summary>
    public static class VehicleOpeningsCatalog
    {
        private static readonly ConditionalWeakTable<TkbTemplate, OpeningDto[]> s_cache = new();

        /// <summary>The openings of <paramref name="template"/>'s type; empty when it has none (a person, a type with no class template).</summary>
        public static OpeningDto[] Of(TkbTemplate? template)
            => template == null ? Array.Empty<OpeningDto>() : s_cache.GetValue(template, Resolve);

        private static OpeningDto[] Resolve(TkbTemplate t)
        {
            var all = MergeById(Fdp.Toolkit.Physics.BodyParts.BodyZones.ClassOpeningsOf(t.DisType), t.GetDescriptor<VehicleOpeningsDto>()?.Openings,
                                static o => o.Id, static o => o.Remove, VehicleOpenings.Capacity);
            for (int i = 0; i < all.Length; i++) all[i] = Shaped(t, all[i]);
            return all;
        }

        /// <summary>A rear ramp nobody measured: its hinge this high (m; the floor of the troop compartment), this long (m), at most this wide (m) and this share of the hull's width. ⚠ Design values.</summary>
        public const float RampHingeM = 0.75f, RampLengthM = 1.75f, RampWidthM = 1.8f, RampWidthShare = 0.5f;

        /// <summary>A LAND vehicle men do not walk about in: its type has ground dimensions and no deck.</summary>
        private static bool IsPlainLandVehicle(TkbTemplate t) => t.GetDescriptor<VehicleParametersDto>() is { Length: > 0f } && t.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>() == null;

        /// <summary>
        /// ⭐⭐ <c>CE-16050</c> (Vehicle Appearance §6h.3) — a land vehicle's ramp with NO SHAPE (the class template knows only that there is one: the Bradley's, the AAV7's, the demo APC's) gets one from the type's own body:
        /// hinged on its bottom edge at the rear face, its lip on the ground behind. Without one it was a state with no place: its men were set down beside the hull while it opened. A type's own measured shape wins (the Puma's).
        /// </summary>
        private static OpeningDto Shaped(TkbTemplate t, OpeningDto o)
            => o.Kind != OpeningKind.Ramp || o.LengthM > 0f || !IsPlainLandVehicle(t) ? o
               : o with
               {
                   HingeX = -0.5f * t.GetDescriptor<VehicleParametersDto>()!.Length, HingeY = 0f, HingeZ = RampHingeM, LengthM = RampLengthM,
                   WidthM = MathF.Min(RampWidthM, RampWidthShare * t.GetDescriptor<VehicleParametersDto>()!.Width),
                   DownDegrees = 90f + MathF.Asin(RampHingeM / RampLengthM) * 180f / MathF.PI, FacingDegrees = 180f,
               };

        /// <summary>
        /// ⭐ THE class-template merge (HL-12's rule, ONE copy — openings and lights share it, CE-4670): the class's entries by id, then the type's — an entry with
        /// a class id replaces it, a <paramref name="remove"/>d one drops it, a new id adds; in id order, capped at <paramref name="cap"/>.
        /// </summary>
        internal static T[] MergeById<T>(IReadOnlyList<T>? cls, IReadOnlyList<T>? own, Func<T, byte> id, Func<T, bool> remove, int cap)
        {
            var byId = new SortedDictionary<byte, T>();
            if (cls != null) for (int i = 0; i < cls.Count; i++) byId[id(cls[i])] = cls[i];
            if (own != null)
                for (int i = 0; i < own.Count; i++)
                {
                    if (remove(own[i])) byId.Remove(id(own[i]));
                    else byId[id(own[i])] = own[i];
                }
            if (byId.Count == 0) return Array.Empty<T>();
            var list = new List<T>(byId.Values);
            if (list.Count > cap) list.RemoveRange(cap, list.Count - cap);
            return list.ToArray();
        }

        /// <summary>
        /// ⭐ <c>CE-3746</c> (Vehicles_With_Decks H-8, slice A) — the RAMP with a shape (<see cref="OpeningDto.LengthM"/> &gt; 0) serving <paramref name="seat"/> of
        /// <paramref name="vehicle"/> (its seat's role, as the arbiter reads it): its slot and its entry. False for a vehicle with none (a boat without a ramp goes
        /// over the side; a land vehicle steps out beside the hull). Allocation-free once the type is resolved.
        /// </summary>
        public static bool RampServing(Fdp.Core.EntityRepository repo, Fdp.Core.Entity vehicle, int seat, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            if (!repo.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(vehicle) || !repo.HasSingletonManaged<ITkbDatabase>()
                || repo.GetSingletonManaged<ITkbDatabase>() is not { } tkb
                || !tkb.TryGetByType(repo.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(vehicle).TkbType, out var type)) return false;
            var openings = Of(type);
            if (openings.Length == 0) return false;
            var role = repo.IsComponentTypeRegistered<CarrierSeats>() && repo.HasComponent<CarrierSeats>(vehicle) && (uint)seat < (uint)PassengerBuffer.Capacity
                ? repo.GetComponentRO<CarrierSeats>(vehicle).Roles[seat] : SeatRole.Passenger;
            int mask = ServingMask(openings, seat, role);
            bool land = IsPlainLandVehicle(type);
            for (int i = 0; i < openings.Length; i++)
                if ((mask & (1 << i)) != 0 && openings[i].Kind == OpeningKind.Ramp && openings[i].LengthM > 0f) { slot = i; ramp = openings[i]; break; }
            // ⭐ CE-16050 — a crew seat with no door of its own (the gunner inside the demo APC): out through the back, as everybody
            if (slot < 0 && land && seat >= 0)
            {
                for (int i = 0; i < openings.Length; i++) if (openings[i].Kind == OpeningKind.Door && openings[i].HasPoint) return false;
                for (int i = 0; i < openings.Length && slot < 0; i++) if (openings[i].Kind == OpeningKind.Ramp && openings[i].LengthM > 0f) { slot = i; ramp = openings[i]; }
            }
            if (slot < 0) return false;
            if (!land || RampTraffic.FootInReach(repo, vehicle, ramp)) return true;
            slot = -1; ramp = null!;   // ⭐ CE-16050 — afloat (the AAV7 swims): nobody walks down it into deep water; he leaves as from a vehicle without one
            return false;
        }

        /// <summary>⭐ <c>CE-3746</c> — the ramp's progress (0 up … 1 down) on <paramref name="vehicle"/> at <paramref name="now"/>; 0 while it has no openings state yet.</summary>
        public static float RampProgress(Fdp.Core.EntityRepository repo, Fdp.Core.Entity vehicle, int slot, OpeningDto ramp, double now)
            => repo.IsComponentTypeRegistered<VehicleOpenings>() && repo.HasComponent<VehicleOpenings>(vehicle)
                ? repo.GetComponentRO<VehicleOpenings>(vehicle).ProgressAt(slot, ramp.OpenSeconds, now) : 0f;

        /// <summary>Beyond the lip, where a man steps off (m).</summary>
        public const float StepOffM = 0.6f;
        /// <summary>⭐ CE-3792 — how far beyond the ramp's edge (its half-width from the lane's centre line) a man stands clear of the vehicles' exit lane (m).</summary>
        public const float ClearOfLaneM = 1.0f;
        /// <summary>⭐ CE-3792 — each further pair of men leaving stands this much further out (m), so they never stack.</summary>
        public const float RowM = 0.8f;

        /// <summary>
        /// ⭐ <c>CE-3746</c> — where a man leaving over <paramref name="ramp"/> stands, in the VEHICLE's frame: the lip of the lowered ramp (the hinge turned
        /// <see cref="OpeningDto.DownDegrees"/> outward — the way it opens, <see cref="OpeningDto.FacingDegrees"/> — from up) and <see cref="StepOffM"/> on, spread across its width by <paramref name="index"/> of
        /// <paramref name="count"/> (men leaving together do not stack), at the lip's height.
        /// ⭐⭐ <c>CE-3792</c> (🔒 user `2026-12-22`: <i>"agreed with the side step"</i>) — CLEAR OF THE EXIT LANE: he stands BESIDE the ramp's lane, never in it — alternate men to
        /// either side, <see cref="ClearOfLaneM"/> beyond the ramp's half-width, each pair a <see cref="RowM"/> further out — the way men leave a landing craft. 📐 Measured: set down in
        /// the lane he stayed there and a jeep driving off behind him stalled for good (<c>nv-landing-craft-jeep</c>, CE-3785's opt-in).
        /// </summary>
        public static System.Numerics.Vector3 RampFootLocal(OpeningDto ramp, int index, int count)
        {
            float a = ramp.DownDegrees * (MathF.PI / 180f);
            float dirX = MathF.Sin(a), dirZ = MathF.Cos(a);
            int row = Math.Max(0, index) / 2;
            float reach = ramp.LengthM * dirX + StepOffM + row * RowM;
            float lane = (index % 2 == 0 ? 1f : -1f) * (ramp.WidthM * 0.5f + ClearOfLaneM);   // beside the lane, alternate sides
            float facing = ramp.FacingDegrees * (MathF.PI / 180f);   // ⭐ CE-3785 — out the way it opens, lanes across it
            float ox = MathF.Cos(facing), oy = MathF.Sin(facing);
            return new System.Numerics.Vector3(ramp.HingeX + reach * ox - lane * oy, ramp.HingeY + reach * oy + lane * ox, ramp.HingeZ + ramp.LengthM * dirZ);
        }

        /// <summary>⭐ <c>CE-13418</c> ⑤ — the middle of the lowered <paramref name="ramp"/>'s lip and <paramref name="beyondM"/> on, on the ground, in the vehicle's frame: where a man on foot starts up it.</summary>
        public static System.Numerics.Vector3 RampLipLocal(OpeningDto ramp, float beyondM)
        {
            float reach = ramp.LengthM * MathF.Sin(ramp.DownDegrees * (MathF.PI / 180f)) + beyondM, facing = ramp.FacingDegrees * (MathF.PI / 180f);
            return new System.Numerics.Vector3(ramp.HingeX + reach * MathF.Cos(facing), ramp.HingeY + reach * MathF.Sin(facing), 0f);
        }

        /// <summary>⭐ <c>CE-13409</c> (§6h) — the openings serving <paramref name="seat"/>: those that NAME it; when none does, those serving its <paramref name="role"/> (a class template knows no seat indices).</summary>
        public static int ServingMask(OpeningDto[] openings, int seat, SeatRole role)
        {
            int mask = 0;
            for (int i = 0; i < openings.Length; i++) if (openings[i].Seats.Contains(seat)) mask |= 1 << i;
            return mask != 0 ? mask : ServingMask(openings, role);
        }

        /// <summary>The bit mask of the openings in <paramref name="openings"/> that serve seat role <paramref name="role"/> (bit i = slot i).</summary>
        public static int ServingMask(OpeningDto[] openings, SeatRole role)
        {
            int mask = 0;
            for (int i = 0; i < openings.Length; i++)
            {
                var roles = openings[i].Roles;
                for (int r = 0; r < roles.Count; r++)
                    if (roles[r] == role) { mask |= 1 << i; break; }
            }
            return mask;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-4670</c> (VA-S3, VA-8) — a type's light GROUPS, resolved once per type exactly as <see cref="VehicleOpeningsCatalog"/> resolves openings: the class
    /// template (<see cref="Fdp.Toolkit.Physics.BodyParts.BodyZones.ClassLightsOf"/>) with the type's sparse <c>Gen.Lights</c> merged by id (the shared
    /// <see cref="VehicleOpeningsCatalog.MergeById"/>), in id order = the bit order of <see cref="VehicleLights.OnMask"/>, ≤ 32.
    /// </summary>
    public static class VehicleLightsCatalog
    {
        private static readonly ConditionalWeakTable<TkbTemplate, LightDto[]> s_cache = new();

        /// <summary>The light groups of <paramref name="template"/>'s type; empty when it has none.</summary>
        public static LightDto[] Of(TkbTemplate? template)
            => template == null ? Array.Empty<LightDto>() : s_cache.GetValue(template, static t => VehicleOpeningsCatalog.MergeById(
                   Fdp.Toolkit.Physics.BodyParts.BodyZones.ClassLightsOf(t.DisType), t.GetDescriptor<VehicleLightsDto>()?.Lights,
                   static l => l.Id, static l => l.Remove, 32));
    }
}
