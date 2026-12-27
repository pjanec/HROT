using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-5087 — what a ship at (or leaving) its berth is doing.</summary>
    public enum MooredState : byte { Moored = 0, Releasing = 1, BackingOut = 2 }

    /// <summary>
    /// ⭐⭐ <c>CE-5087</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R5…R7) — a ship at its BERTH (a route's Moor waypoint) and its leaving: held exactly
    /// while <see cref="MooredState.Moored"/>, then its ramps waited shut, then taken out (astern; ahead when moored stern-to) along the berth's axis to the approach point. Written by the naval mover on
    /// the hull's owner; unmanaged and recorded. ⭐ A ramp of an open-sea hull opens only while <see cref="MooredState.Moored"/> (<see cref="MayOpenRamps"/>).
    /// </summary>
    [DataPolicy(DataPolicy.NoScenario)]   // recorded, ⛔ not saved: it belongs to a navigation intent (IntentId), which a load does not keep (CE-168) — CE-5087, K-11
    [ComponentId(GlobalComponentIds.Moored)]
    [StructLayout(LayoutKind.Sequential)]
    public struct Moored
    {
        public MooredState State;
        public byte Stop;
        public byte Last;
        public byte ReleaseArmed;
        public RouteHold Hold;
        /// <summary>⭐ CE-5132 — 1: moored STERN to the quay (a stern ramp, <see cref="SternRamp"/>): she leaves ahead, not astern.</summary>
        public byte Astern;
        /// <summary>The order that moored it (a new one releases it).</summary>
        public uint IntentId;
        public float BerthX, BerthY;
        /// <summary>The HULL's heading at the berth (rad): the leg into the Moor waypoint, or its reverse when <see cref="Astern"/>.</summary>
        public float Yaw;
        /// <summary>The approach leg's length (m): how far it goes out.</summary>
        public float LegM;
        public float HoldLeft;

        /// <summary>May this body open its ramps? Every body but an OPEN-SEA hull (deeper than the ships' class) may; an open-sea hull only while moored —
        /// its ramp has no quay to meet anywhere else (OS-R6). A releasing one may not (its ramps close before it backs out).</summary>
        public static bool MayOpenRamps(EntityRepository repo, Entity body)
        {
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, body, out var t)
                || t.GetDescriptor<HullParamsDto>() is not { } hull || hull.DraughtM <= NavalClasses.ShipDraughtM) return true;
            return repo.IsComponentTypeRegistered<Moored>() && repo.HasComponent<Moored>(body) && repo.GetComponentRO<Moored>(body).State == MooredState.Moored;
        }

        /// <summary>Is any ramp of <paramref name="body"/> open or moving (a releasing ship waits for them to shut)?</summary>
        public static bool RampsDown(EntityRepository repo, Entity body)
        {
            if (!repo.IsComponentTypeRegistered<VehicleOpenings>() || !repo.HasComponent<VehicleOpenings>(body)
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, body, out var t)) return false;
            var openings = VehicleOpeningsCatalog.Of(t);
            ref readonly var state = ref repo.GetComponentRO<VehicleOpenings>(body);
            // ⭐ CE-5132 — by its PROGRESS (sim time): a ramp that has shut stays in the state Closing. 📐 os-carrier-sails: the first ship to leave a berth after using its ramp waited for Closed for good
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
            for (int i = 0; i < openings.Length && i < state.Count; i++)
                if (openings[i].Kind == OpeningKind.Ramp && (state.IsOpenOrOpening(i) || state.ProgressAt(i, openings[i].OpenSeconds, now) > 0f)) return true;
            return false;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-19038</c> (docs/designs/naval/DESIGN_Gangway.md G-4, G-5) — a ship's GANGWAY (<see cref="OpeningDto.Gangway"/>): down while she lies still with its foot ashore and has no order to
    /// sail, shut before she moves. Reads the ship's own state only; allocation-free.
    /// </summary>
    public static class Gangways
    {
        /// <summary>Slower than this she lies still (m/s).</summary>
        public const float StillMps = 0.2f;

        /// <summary>The gangway of <paramref name="ship"/>'s type; false when it has none.</summary>
        public static bool Of(EntityRepository repo, Entity ship, out int slot, out OpeningDto gangway)
        {
            slot = -1; gangway = null!;
            return Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, ship, out var t) && Of(VehicleOpeningsCatalog.Of(t), out slot, out gangway);
        }

        /// <summary>The gangway among <paramref name="openings"/> (one per ship, G-7).</summary>
        public static bool Of(OpeningDto[] openings, out int slot, out OpeningDto gangway)
        {
            for (int i = 0; i < openings.Length; i++)
                if (openings[i].Gangway && openings[i].Kind == OpeningKind.Ramp && openings[i].LengthM > 0f) { slot = i; gangway = openings[i]; return true; }
            slot = -1; gangway = null!;
            return false;
        }

        /// <summary>May it be down now: she lies still, has no order to sail, and its foot lies ashore.</summary>
        public static bool MayBeDown(EntityRepository repo, Entity ship, OpeningDto gangway)
            => Moored.MayOpenRamps(repo, ship) && !Sails(repo, ship) && FootAshore(repo, ship, gangway);

        /// <summary>Is it down or moving (she waits for it)?</summary>
        public static bool IsOut(EntityRepository repo, Entity ship)
            => Of(repo, ship, out int slot, out var g) && VehicleOpeningsCatalog.RampProgress(repo, ship, slot, g, repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d) > 0f;

        /// <summary>She is under way, or ordered to go somewhere she has not reached.</summary>
        public static bool Sails(EntityRepository repo, Entity ship)
        {
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(ship))
            {
                var v = repo.GetComponentRO<SimVelocity>(ship).Linear;
                if (v.X * v.X + v.Y * v.Y > StillMps * StillMps) return true;
            }
            if (!repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.HasComponent<NavigationIntent>(ship)) return false;
            ref readonly var intent = ref repo.GetComponentRO<NavigationIntent>(ship);
            if (intent.Mode == NavigationMode.None) return false;
            if (intent.Mode == NavigationMode.Manual)
                return repo.IsComponentTypeRegistered<ManualDrive>() && repo.HasComponent<ManualDrive>(ship) && repo.GetComponentRO<ManualDrive>(ship).Forward != 0f;
            if (repo.IsComponentTypeRegistered<Moored>() && repo.HasComponent<Moored>(ship)) return repo.GetComponentRO<Moored>(ship).State != MooredState.Moored;
            return !repo.IsComponentTypeRegistered<NavigationStatus>() || !repo.HasComponent<NavigationStatus>(ship)
                || repo.GetComponentRO<NavigationStatus>(ship) is var s && (s.IntentId != intent.IntentId || s.Result == NavigationResult.InProgress);
        }

        /// <summary>Does the ramp's foot lie on land (a quay) — is there anywhere to walk aboard from?</summary>
        public static bool FootAshore(EntityRepository repo, Entity ship, OpeningDto ramp)
        {
            if (!repo.HasComponent<SimTransform>(ship)) return false;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return true;
            var foot = Foot(repo, ship, ramp, FootM);
            return !Fdp.Toolkit.Terrain.TerrainWater.Of(terrain).Contains(new System.Numerics.Vector2(foot.X, foot.Y));
        }

        /// <summary>Beyond the ramp's lip, where the walk up starts (m). ⭐ CE-3801: OUTSIDE the lip, or a ramp lowering comes down over a man waiting there.</summary>
        public const float FootM = 0.35f;

        /// <summary>The point <paramref name="beyond"/> metres outside the lowered ramp's lip, on its middle line, in the world.</summary>
        public static System.Numerics.Vector3 Foot(EntityRepository repo, Entity ship, OpeningDto ramp, float beyond)
        {
            float a = ramp.DownDegrees * (System.MathF.PI / 180f), facing = ramp.FacingDegrees * (System.MathF.PI / 180f);
            float reach = ramp.LengthM * System.MathF.Sin(a) + beyond;
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(ship);
            return v.Position.AsVector3 + System.Numerics.Vector3.Transform(
                new System.Numerics.Vector3(ramp.HingeX + reach * System.MathF.Cos(facing), ramp.HingeY + reach * System.MathF.Sin(facing), 0f), v.Rotation);
        }
    }

    /// <summary>⭐ <c>CE-5132</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R5a) — which end of a ship meets the quay, from its type.</summary>
    public static class SternRamp
    {
        /// <summary>True when the type has a ramp facing aft and none facing forward: it berths stern-first.</summary>
        public static bool Has(Fdp.Interfaces.TkbTemplate? type)
        {
            if (type == null) return false;
            var openings = VehicleOpeningsCatalog.Of(type);
            bool aft = false;
            for (int i = 0; i < openings.Length; i++)
            {
                if (openings[i].Kind != OpeningKind.Ramp) continue;
                float c = System.MathF.Cos(openings[i].FacingDegrees * (System.MathF.PI / 180f));
                if (c > 0.5f) return false;
                aft |= c < -0.5f;
            }
            return aft;
        }

        /// <summary><see cref="Has(Fdp.Interfaces.TkbTemplate?)"/> for an entity.</summary>
        public static bool Has(EntityRepository repo, Entity ship)
            => Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, ship, out var t) && Has(t);
    }
}
