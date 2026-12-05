using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Physics.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ E-1 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md §22 EF-5) — the points a hit on a FIGURE (a man) scores, by the class of the part the round met: head · torso · limb. Authored in the scenario on any
    /// entity (as the other scenario-wide settings are); absent ⇒ <see cref="Default"/> (5 · 4 · 2). Unmanaged. A figure is not paper, so there is no scoring face on a man: the PART is the zone.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FigureScoring)]
    [DataPolicy(DataPolicy.Default)]
    public struct FigureScoring
    {
        public short Head, Torso, Limb;

        /// <summary>The scoring when a scenario authors none.</summary>
        public static FigureScoring Default => new() { Head = 5, Torso = 4, Limb = 2 };

        /// <summary>The points for a zone class (<see cref="Engagement.ZoneOf"/>: 0 head · 1 torso · 2 limb).</summary>
        public readonly short PointsOf(int zone) => zone switch { 0 => Head, 1 => Torso, 2 => Limb, _ => (short)0 };
    }

    /// <summary>
    /// ⭐⭐ E-1 (§22 EF-6 / EF-7) — what the engagement records, indicators and debrief ask about the men on a lane, in ONE place: <see cref="Figures"/> (the men of a course run) and <see cref="IsNoShoot"/> (the ONE
    /// no-shoot predicate), plus the part → zone-class rule. ⛔ No second scan, no second spelling.
    /// </summary>
    public static class Engagement
    {
        /// <summary>The zone class of a person's part: 0 head · 1 torso · 2 limb (an arm or a leg). A hit with no part ⇒ the torso (the centre of mass).</summary>
        public static int ZoneOf(bool hasPart, byte part) => !hasPart ? 1 : part == PersonPart.Head ? 0 : part == PersonPart.Torso ? 1 : 2;

        /// <summary>The name a figure zone class is reported under (<c>GET /combat/shots</c> <c>zone</c>).</summary>
        public static string ZoneName(int zone) => zone switch { 0 => "head", 1 => "torso", 2 => "limb", _ => "" };

        /// <summary>The scoring authored in <paramref name="world"/> (the first entity carrying one), else <see cref="FigureScoring.Default"/>. Read at a strike, never per frame.</summary>
        public static FigureScoring ScoringOf(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<FigureScoring>()) return FigureScoring.Default;
            foreach (var e in world.Query().With<FigureScoring>().WithLifecycle(EntityLifecycle.All).Build())
                return world.GetComponentRO<FigureScoring>(e);
            return FigureScoring.Default;
        }

        /// <summary>Is <paramref name="e"/> a FIGURE a round can be fired at: a live pedestrian (<c>VehicleClass.Pedestrian</c>, the one person test) — or, ⭐ FC-3, a live LANE VEHICLE (<see cref="IsVehicleFigure"/>) — never a scoring face.</summary>
        public static bool IsFigure(EntityRepository world, Entity e)
            => !e.IsNull && world.IsAlive(e) && world.HasComponent<SimTransform>(e) && (PhysicsColliderReaders.IsPerson(world, e) || IsVehicleFigure(world, e))
               && !(world.IsComponentTypeRegistered<ScoringTarget>() && world.HasComponent<ScoringTarget>(e))
               && !(world.IsComponentTypeRegistered<Health>() && world.HasComponent<Health>(e) && world.GetComponentRO<Health>(e).Current <= 0f);

        /// <summary>A figure, alive or not: the strike test (<see cref="IsFigure"/> without the health check — the round that kills it arrives before it is judged dead). ⭐ FC-3: a man, or a lane vehicle.</summary>
        public static bool IsMan(EntityRepository world, Entity e)
            => !e.IsNull && world.IsAlive(e) && world.HasComponent<SimTransform>(e) && (PhysicsColliderReaders.IsPerson(world, e) || IsVehicleFigure(world, e))
               && !(world.IsComponentTypeRegistered<ScoringTarget>() && world.HasComponent<ScoringTarget>(e));

        /// <summary>
        /// ⭐ FC-3 (CE-4824; docs/designs/training/DESIGN_Fire_Control_Training.md §3) — a VEHICLE figure: a wheeled / tracked body (<c>VehicleParams.Class</c> not a pedestrian and not an animal) of a LANE — its <c>EpisodeTag.SiteNetworkId</c> is not 0, i.e. a
        /// vehicle a course run made — and not a part mounted on another body (<c>IsEmbarkedTag</c>: a weapon, a device). ⛔ Not every vehicle of every scenario: a battle's trucks would otherwise each open a record per round and replicate it (the lane is what scopes a figure; the persons' arm is unchanged).
        /// </summary>
        public static bool IsVehicleFigure(EntityRepository world, Entity e)
        {
            if (e.IsNull || !world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() || !world.HasComponent<global::CarKinem.Core.VehicleParams>(e)) return false;
            var cls = world.GetComponentRO<global::CarKinem.Core.VehicleParams>(e).Class;
            if (cls == global::CarKinem.Core.VehicleClass.Pedestrian || cls == global::CarKinem.Core.VehicleClass.Quadruped) return false;
            if (!world.IsComponentTypeRegistered<EpisodeTag>() || !world.HasComponent<EpisodeTag>(e) || world.GetComponentRO<EpisodeTag>(e).SiteNetworkId == 0) return false;
            return !(world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e));
        }

        /// <summary>
        /// ⭐ FC-6 (CE-4824; DESIGN_Fire_Control_Training §3 / §11.2 FC-Q6, approved) — is <paramref name="figure"/> VISIBLE FROM THE FIRING POINT: the line from the fire-control device's OPTIC (<c>DevicePoses.TryWorld</c>, D-171) to the figure's plane centre
        /// (<see cref="FigurePlane.TorsoCentre"/>) meets the figure first, or nothing at all (<c>SightTrace.Trace</c>, the one trace the weapon's ranging uses). The trace IGNORES the firing vehicle's own hull and everything mounted on or riding it
        /// (<c>SightTrace</c>'s own rule: the console's host chain and what rides it are never met) — a gun on a hull must not "not see" behind itself. ⛔ Not the man's eye (<c>SightNow</c>: measured by <c>fc-sight-record</c> not to follow the console's sight) and no
        /// field-of-view cone: the lay does not decide whether a target is exposed, the terrain and the bodies between do. <paramref name="crossings"/> is the caller's scratch (0 B).
        /// </summary>
        public static bool SeenFromOptic(EntityRepository world, Entity console, Entity figure, List<Fdp.Toolkit.World.TraceCrossing> crossings)
        {
            if (!Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(world, console, out var from, out _) || !FigurePlane.TorsoCentre(world, figure, out var to)) return false;
            if (!Fdp.Toolkit.Behavior.Devices.SightTrace.Trace(world, Fdp.Toolkit.World.WorldQuery.Of(world), console, from, to, crossings, out _, out var met, out _)) return true;   // nothing on the way: clear
            return met == figure;   // the figure itself ends the line; terrain (a null entity) or another body does not
        }

        /// <summary>⭐ FC-4 — has the figure stopped being a fighter: a man ⇒ no longer in the fight (<c>Injury</c>); a vehicle ⇒ DISABLED (<see cref="CombatLife.IsDisabled"/>: destroyed, a mobility kill, a firepower kill). The ONE "down" test of the row writer.</summary>
        public static bool IsDown(EntityRepository world, Entity figure)
            => IsVehicleFigure(world, figure) ? CombatLife.IsDisabled(world, figure) : !Injury.IsInTheFight(world, figure);

        /// <summary>Is <paramref name="e"/> of the course run <paramref name="site"/> (the network id of the training site; 0 = every site)?</summary>
        public static bool OfSite(EntityRepository world, Entity e, int site)
            => site == 0 || (world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(e) && world.GetComponentRO<EpisodeTag>(e).SiteNetworkId == site);

        /// <summary>
        /// ⭐ EF-6 — the figures of the course run at <paramref name="site"/> (0 = every figure but <paramref name="except"/>, the shooter), written into <paramref name="into"/> (cleared first; the caller keeps ONE buffer,
        /// so the steady state allocates nothing). Returns the count. ⭐ E-2: <paramref name="includeDown"/> lists the men who are down too (the indicators count an enemy after he fell). Everything that asks "who is on this lane" — <c>ClosestFigure</c>, the engagement indicators, the debrief — asks here.
        /// </summary>
        public static int Figures(EntityRepository world, int site, Entity except, List<Entity> into, bool includeDown = false)
        {
            into.Clear();
            if (!world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) return 0;
            if (!ReferenceEquals(world, t_world) || t_query is null) { t_world = world; t_query = world.Query().With<global::CarKinem.Core.VehicleParams>().With<SimTransform>().Build(); }   // ⭐ E-2 — one cached query per thread: the per-tick readers allocate nothing
            foreach (var e in t_query)
            {
                if (e == except || !OfSite(world, e, site) || !(includeDown ? IsMan(world, e) : IsFigure(world, e)) || CarriesShooter(world, e, except)) continue;
                into.Add(e);
            }
            return into.Count;
        }

        /// <summary>⭐ FC-3 — is <paramref name="vehicle"/> the body the shooter <paramref name="except"/> sits in (its own vehicle is never its target)? Only a vehicle can carry him.</summary>
        private static bool CarriesShooter(EntityRepository world, Entity vehicle, Entity except)
            => !except.IsNull && world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.IsAlive(except) && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(except)
               && world.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(except).VehicleEntity == vehicle;

        [ThreadStatic] private static EntityRepository? t_world;
        [ThreadStatic] private static EntityQuery? t_query;

        /// <summary>
        /// ⭐ EF-7 — a NO-SHOOT figure: a civilian (<c>CivilianState</c>, or a person of the <c>Civilian</c> class). The ONE predicate: <c>CivilianFearSystem</c>'s "afraid kind" and the engagement's no-shoot hits both ask it,
        /// so a card cannot be red where the verdict is not.
        /// </summary>
        public static bool IsNoShoot(EntityRepository world, Entity man)
            => !man.IsNull && world.IsAlive(man)
               && ((world.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>() && world.HasComponent<Fdp.Toolkit.Civilians.CivilianState>(man))
                   || Armament.IsCivilianClass(world.GetDisType(man))
                   || IsNeutralVehicle(world, man));

        /// <summary>⭐ FC-5 — the course's no-fire VEHICLE: a lane vehicle (<see cref="IsVehicleFigure"/>) authored on the <c>Neutral</c> side (<c>EntityInfo.ForceId</c> — the scenario flag every unit already has; a civilian-class vehicle is caught by the DIS test above).</summary>
        private static bool IsNeutralVehicle(EntityRepository world, Entity e)
            => IsVehicleFigure(world, e) && world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) && world.GetComponentRO<EntityInfo>(e).ForceId == ForceId.Neutral;
    }

    /// <summary>
    /// ⭐⭐ E-1 (§22 EF-2; T-99) — the PLANE a shot at a figure is projected onto: through his TORSO centre (the pose's torso box, scaled by his height, placed by his transform), its normal level and toward the shooter's start, its
    /// right = up × normal (the faces' convention). ⚠ An APPROXIMATION and labelled so: his real surface needs the pose, which the review (DAR) shows; the plane is what lets a figure share the faces' trace and debrief.
    /// Re-computed each tick by the caller (he moves).
    /// </summary>
    public static class FigurePlane
    {
        /// <summary>The extent a silhouette is judged on: a trace point beyond ±half of these is OFF the figure.</summary>
        public const float Width = 0.8f, Height = 2.0f;

        /// <summary>His torso centre in the world (the pose's torso box centre; his position when the pose has none); false when he is gone. ⭐ FC-3: a VEHICLE's is its <see cref="HullCentre"/>.</summary>
        public static bool TorsoCentre(EntityRepository world, Entity man, out Vector3 centre)
        {
            if (Engagement.IsVehicleFigure(world, man)) return HullCentre(world, man, out centre);
            return PartPoint(world, man, PersonPart.Torso, Vector3.Zero, out centre);
        }

        /// <summary>⭐ FC-3 (CE-4824) — the height (m) a vehicle's plane is drawn at when its type states no collider height (a hull box's usual 2 m: a truck's body).</summary>
        public const float UnknownHullHeight = 2.0f;

        /// <summary>⭐ FC-3 — the vehicle's hull height: its collider's (<see cref="PhysicsColliderReaders.Height"/>), else <see cref="UnknownHullHeight"/>.</summary>
        public static float HullHeightOf(EntityRepository world, Entity vehicle)
        {
            float h = PhysicsColliderReaders.Height(world, vehicle);
            return h > 0f ? h : UnknownHullHeight;
        }

        /// <summary>⭐ FC-3 — the hull's centre: its position (the ground under it) raised by half its height; false when it is gone.</summary>
        public static bool HullCentre(EntityRepository world, Entity vehicle, out Vector3 centre)
        {
            centre = default;
            if (vehicle.IsNull || !world.IsAlive(vehicle) || !world.HasComponent<SimTransform>(vehicle)) return false;
            centre = world.GetComponentRO<SimTransform>(vehicle).Position + new Vector3(0f, 0f, HullHeightOf(world, vehicle) * 0.5f);
            return true;
        }

        /// <summary>
        /// ⭐ FC-3 — the extent a silhouette is judged on, seen along <paramref name="normal"/> (the plane's level normal toward the shooter, <see cref="Basis"/>): a person's is the fixed <see cref="Width"/> × <see cref="Height"/> torso plane; a VEHICLE's is its hull's SIDE extent — its
        /// footprint (<c>VehicleParams.Length</c> × <c>Width</c>, turned by its transform) projected on the plane's right axis, so a truck seen from the side is as wide as it is long and one seen head-on as wide as it is broad — by the hull height. 0 B.
        /// </summary>
        public static void Extent(EntityRepository world, Entity e, Vector3 normal, out float width, out float height)
        {
            if (!Engagement.IsVehicleFigure(world, e)) { width = Width; height = Height; return; }
            ref readonly var p = ref world.GetComponentRO<global::CarKinem.Core.VehicleParams>(e);
            var fwd = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(e).Rotation); fwd.Z = 0f;
            float fl = fwd.Length();
            fwd = fl > 1e-4f ? fwd / fl : Vector3.UnitX;
            var side = new Vector3(-fwd.Y, fwd.X, 0f);
            var right = Vector3.Cross(Vector3.UnitZ, normal);
            float length = p.Length > 0f ? p.Length : 4.5f, broad = p.Width > 0f ? p.Width : 2f;   // a type with no size: a car's
            width = MathF.Abs(length * Vector3.Dot(fwd, right)) + MathF.Abs(broad * Vector3.Dot(side, right));
            height = HullHeightOf(world, e);
        }

        /// <summary>
        /// ⭐ CE-4817 (E9-9) — the ONE composition pose box → the part's point → scale → his transform: the point at <paramref name="local"/> (the part's unit box, −0.5…0.5, as <c>HitMarks</c> stores it) of <paramref name="part"/>
        /// as he stands. <c>local</c> zero is the box centre; a pose with no such box falls back to his (scaled) body origin. False when he is gone.
        /// </summary>
        public static bool PartPoint(EntityRepository world, Entity man, byte part, Vector3 local, out Vector3 point)
        {
            point = default;
            if (man.IsNull || !world.IsAlive(man) || !world.HasComponent<SimTransform>(man)) return false;
            var tf = BodyPartHit.Placed(world.GetComponentRO<SimTransform>(man));
            var inBody = Vector3.Zero;
            var pose = PersonBody.PoseOf(world, man);
            foreach (var box in PersonBody.Boxes(pose))
                if (box.Part == part) { inBody = box.Centre + Vector3.Transform(local * 2f * box.Half, box.Rotation); break; }
            point = tf.Position + Vector3.Transform(inBody * PersonBody.ScaleOf(PhysicsColliderReaders.Height(world, man)), tf.Rotation);
            return true;
        }

        /// <summary>⭐ CE-4817 (E9-9) — the plane basis for a shot from <paramref name="shooterStart"/> at a plane through <paramref name="centre"/>: level normal toward the shooter, right = up × normal. <see cref="Of"/>'s maths, shared.</summary>
        public static void Basis(Vector3 centre, Vector3 shooterStart, out Vector3 normal, out Vector3 right)
        {
            var n = shooterStart - centre; n.Z = 0f;
            float l = n.Length();
            normal = l > 1e-4f ? n / l : Vector3.UnitX;
            right = Vector3.Cross(Vector3.UnitZ, normal);
        }

        /// <summary>The figure's plane for a shot from <paramref name="shooterStart"/>: centre, level normal toward the shooter, right = up × normal. False when he is gone.</summary>
        public static bool Of(EntityRepository world, Entity man, Vector3 shooterStart, out Vector3 centre, out Vector3 normal, out Vector3 right)
        {
            normal = right = default;
            if (!TorsoCentre(world, man, out centre)) return false;
            Basis(centre, shooterStart, out normal, out right);
            return true;
        }
    }
}
