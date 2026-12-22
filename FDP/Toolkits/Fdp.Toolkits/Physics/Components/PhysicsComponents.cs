using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Physics.Components
{
    // ── PhysicsCollider ───────────────────────────────────────────────────────────

    /// <summary>
    /// Bounding-circle collider for broadphase and raycast intersection tests.
    /// Used by <see cref="Systems.RaycastSolverSystem"/> to check which entities
    /// a ray can hit.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.PhysicsCollider)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐⭐ CE-168 (user 2026-12-21: "In scenario, we certainly doesn't want to save derived data"; R-136; DESIGN_Entity_State_Sourcing §3) —
                                          //   TKB-derived (the type's body): never saved, and ignored in an old file on load. Still recorded and snapshotted. ⛔ was: Default (CE-3299 D7)
    public struct PhysicsCollider
    {
        /// <summary>Radius of the bounding circle (metres). Used by Intersection2D.RaycastCircle.</summary>
        public float Radius;

        /// <summary>
        /// Layer bitmask. Rays only hit this entity if (request.LayerMask &amp; CollisionLayer) != 0.
        /// </summary>
        public int CollisionLayer;

        /// <summary>
        /// Height of the collider above the entity's Z (metres). ⭐ <c>0 = unknown</c>, which a 3-D sight line
        /// treats as blocking at EVERY height — exactly the 2-D behaviour from before this field existed, so an
        /// unset value never makes something see-through. Filled from <c>CollisionShapeDto.ShapeHeight</c>
        /// by the TKB translators that stamp the collider. 📄 docs/DESIGN_Terrain_World.md §4.3.
        /// </summary>
        public float Height;
    }

    /// <summary>
    /// ⭐ The ONE pair of collider readers every host hands perception — radius and height of an entity's
    /// <see cref="PhysicsCollider"/>, 0 when it has none. (Three hosts used to inline the radius lambda.)
    /// </summary>
    public static class PhysicsColliderReaders
    {
        public static float Radius(ISimulationView view, Entity e)
            => view.HasComponent<PhysicsCollider>(e) ? view.GetComponentRO<PhysicsCollider>(e).Radius : 0f;

        public static float Height(ISimulationView view, Entity e)
            => view.HasComponent<PhysicsCollider>(e) ? view.GetComponentRO<PhysicsCollider>(e).Height : 0f;

        /// <summary>⭐ <c>CE-2340</c> — the height a man lying on the floor blocks a line up to (m): a prone body.</summary>
        public const float LyingBlockerHeight = 0.4f;

        /// <summary>
        /// ⭐ <c>CE-2340</c> — what a body BLOCKS a line up to, for sight and for fragments (<c>ColliderOcclusion</c>): its collider height
        /// (<see cref="Height"/>), except a PERSON down — dead or incapacitated (<c>Injury.IsInTheFight</c> false) — who lies on the floor:
        /// <see cref="LyingBlockerHeight"/> (CE-2318: a man down is Prone for aim, sight and the round). 📌 <c>bc-house-clear</c>: a soldier
        /// lying dead between his comrade and the insurgent 2 m away hid each from the other for ~4 minutes. ⚠ <see cref="Height"/> itself
        /// is unchanged — <c>AimPoint</c> scales a body by it.
        /// </summary>
        public static float BlockerHeight(ISimulationView view, Entity e)
        {
            float h = Height(view, e);
            if (!IsLegged(view, e) || global::Fdp.Toolkit.Combat.Injury.IsInTheFight(view, e)) return h;   // ⭐ CE-4623: a dead cow lies low
            return h > 0f ? MathF.Min(h, LyingBlockerHeight) : LyingBlockerHeight;
        }

        /// <summary>
        /// ⭐ <c>CE-3116</c> — the height a TARGET's body profile scales by: its collider height for a vehicle, ⛔ 0 for a person
        /// (<see cref="global::CarKinem.Core.VehicleClass.Pedestrian"/>), whose profile follows its posture instead (Buildings §3f). A soldier's
        /// collider is 1.8 m tall (its capsule), and using that as a hull made sight, aim and fragments ignore prone and crouched on
        /// the live world. ⚠ <see cref="Height"/> stays what a BLOCKER is: a body still blocks a line up to its full height.
        /// </summary>
        public static float HullHeight(ISimulationView view, Entity e)
        {
            float h = Height(view, e);
            return h > 0f && IsPedestrian(view, e) ? 0f : h;
        }

        /// <summary>⭐ <c>CE-3136</c> P-2 — a PERSON (<see cref="global::CarKinem.Core.VehicleClass.Pedestrian"/>): hit only within its
        /// body band (peek-and-fire D2), where a vehicle is hit anywhere in its circle.</summary>
        public static bool IsPerson(ISimulationView view, Entity e) => IsPedestrian(view, e);

        private static bool IsPedestrian(ISimulationView view, Entity e)
            => (view is not EntityRepository repo || repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>())
               && view.HasComponent<global::CarKinem.Core.VehicleParams>(e)
               && view.GetComponentRO<global::CarKinem.Core.VehicleParams>(e).Class == global::CarKinem.Core.VehicleClass.Pedestrian;

        /// <summary>⭐ CE-4623 (AB-2) — a body on LEGS (a man or an animal): lies low when down. ⛔ Not <see cref="IsPerson"/> (an animal is no person).</summary>
        private static bool IsLegged(ISimulationView view, Entity e)
            => IsPedestrian(view, e)
               || (view.HasComponent<global::CarKinem.Core.VehicleParams>(e)
                   && view.GetComponentRO<global::CarKinem.Core.VehicleParams>(e).Class == global::CarKinem.Core.VehicleClass.Quadruped);
    }

    // ── RaycastRequest ────────────────────────────────────────────────────────────

    /// <summary>
    /// One ray submitted to the <see cref="Systems.RaycastSolverSystem"/> for resolution.
    /// Added to <see cref="RaycastBatchData.Requests"/> each frame before the solver runs.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RaycastRequest
    {
        /// <summary>World-space start point (XYZ; Z is elevation).</summary>
        public Vector3 Start;

        /// <summary>World-space end point (XYZ; Z is elevation).</summary>
        public Vector3 End;

        /// <summary>
        /// Packed uint64 ray identifier.
        /// LOS ray:    <c>high 32 = ObserverIndex | low 32 = TargetIndex</c> (bit 63 = 0).
        /// Bullet ray: <c>low 31 bits = BulletEntityIndex</c>                (bit 63 = 1).
        /// See <see cref="PhysicsConstants.PackLosRayId"/> and <see cref="PhysicsConstants.PackBulletRayId"/>.
        /// </summary>
        public long RayId;

        /// <summary>
        /// Full <see cref="Fdp.Core.Entity"/> handle of the entity to ignore during this cast
        /// (e.g. the shooter or the LOS observer that submitted the ray).  When no entity should
        /// be excluded, leave this field at its default value; <see cref="Fdp.Core.Entity.Null"/>
        /// has <c>IsNull == true</c>, which the solver uses as the "no ignore" sentinel.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Using the full handle (Index + Generation) rather than a bare index means a re-used
        /// entity slot is never accidentally skipped.
        /// </para>
        /// <para>
        /// <b>Convention for bullet rays (TD-7):</b>
        /// <c>BallisticsSystem</c> populates this field with the shooter entity handle (the entity
        /// that owns <c>BallisticProjectile.Shooter</c>) when submitting a swept-bullet ray.
        /// <c>HitResolutionSystem</c> relies on this convention to recover the shooter's network ID
        /// via <c>NetworkEntityMap.TryGetNetworkId(request.IgnoreEntity, out long shooterNetId)</c>
        /// and embed it in the emitted <see cref="Fdp.Toolkit.Combat.Contracts.DetonationNotification"/>.
        /// Callers that add bullet rays to <see cref="RaycastBatchData"/> <b>must</b> set
        /// <c>IgnoreEntity</c> to the shooter entity, or the shooter ID in
        /// <c>DetonationNotification</c> will be zero (unknown).
        /// </para>
        /// </remarks>
        public Entity IgnoreEntity;

        /// <summary>
        /// For LOS rays: the observer entity (full handle: index + generation).
        /// Zero/Null for bullet rays.
        /// Propagated unchanged to <see cref="RaycastHit.Observer"/> for recovery in
        /// <see cref="Systems.HitResolutionSystem"/> without bit-unpacking from <see cref="RayId"/>.
        /// </summary>
        public Entity Observer;

        /// <summary>
        /// For LOS rays: the target entity (full handle: index + generation).
        /// Zero/Null for bullet rays.
        /// Propagated unchanged to <see cref="RaycastHit.Target"/>.
        /// </summary>
        public Entity Target;

        /// <summary>
        /// Layer bitmask. The ray only interacts with entities whose
        /// <see cref="PhysicsCollider.CollisionLayer"/> has at least one shared bit.
        /// </summary>
        public int LayerMask;
        /// <summary>
        /// Originating Brain node ID stamped by the network ingress translator.
        /// Propagated through the solver to <see cref="RaycastHit.SourceNodeId"/> so that
        /// the egress translator can demultiplex hits back to the requesting Brain node.
        /// 0 = local-only (no distributed routing required).
        /// </summary>
        public NodeId SourceNodeId;    }

    // ── RaycastHit ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Result of resolving one <see cref="RaycastRequest"/>.
    /// Written by <see cref="Systems.RaycastSolverSystem"/> and consumed by
    /// <see cref="Systems.HitResolutionSystem"/> in the same frame.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RaycastHit
    {
        /// <summary>Hit parameter ∈ [0,1] along <c>Start→End</c>. Undefined when <see cref="HasHit"/> == 0.</summary>
        public float T;

        /// <summary>The entity that was hit. Undefined when <see cref="HasHit"/> == 0.</summary>
        public Entity HitEntity;

        /// <summary>Mirrors <see cref="RaycastRequest.RayId"/> for correlation with the original request.</summary>
        public long RayId;

        /// <summary>
        /// For LOS rays: observer entity propagated from <see cref="RaycastRequest.Observer"/>.
        /// Lets the requester correlate a result without bit-unpacking <see cref="RayId"/>.
        /// </summary>
        public Entity Observer;

        /// <summary>
        /// For LOS rays: target entity propagated from <see cref="RaycastRequest.Target"/>.
        /// </summary>
        public Entity Target;

        /// <summary>0 = miss, 1 = hit.</summary>
        public byte HasHit;
        /// <summary>
        /// Propagated from <see cref="RaycastRequest.SourceNodeId"/> by <c>RaycastSolverSystem</c>.
        /// Used by the egress translator to route the result back to the originating Brain.
        /// </summary>
        public NodeId SourceNodeId;
        /// <summary>World-space ray start point propagated from the original request. Used by <c>HitResolutionSystem</c> to compute detonation position.</summary>
        public Vector3 Start;
        /// <summary>World-space ray end point propagated from the original request.</summary>
        public Vector3 End;
        /// <summary>Entity to ignore propagated from the original request (e.g. the shooter). Used by <c>HitResolutionSystem</c> to populate <c>DetonationNotification.Shooter</c>.</summary>
        public Entity IgnoreEntity;

        // ⭐⭐ CE-3209 (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-2, HL-5) — APPENDED: the PART a round met
        //   (a person's head, torso or limb — S1; vehicles S2), the face it entered, and the point inside the part (−0.5 … 0.5 per axis).

        /// <summary>1 when <see cref="BodyPart"/> / <see cref="Face"/> / <see cref="LocalPoint"/> are set (a part hit).</summary>
        public byte HasBodyPart;

        /// <summary>The part id within the body plan (<c>PersonPart</c> for a person).</summary>
        public byte BodyPart;

        /// <summary>The face entered (<c>Facing</c>: front, side, rear, top), in the body's frame.</summary>
        public byte Face;

        /// <summary>Where it entered, in the part's own unit box (−0.5 … 0.5).</summary>
        public Vector3 LocalPoint;

        /// <summary>⭐ CE-11113 — APPENDED: the kit part (the posed box's index in the vehicle kit's Parts) the round entered, PLUS ONE; 0 = unknown, and always 0 for a person. The hit's local point is relative to THAT box.</summary>
        public byte BodyBox;
        /// <summary>⭐ CE-11119 — the round's travel in the struck box's own axes (unit; zero = unknown).</summary>
        public Vector3 BodyDir;
    }

    // ── RaycastBatchData ──────────────────────────────────────────────────────────

    /// <summary>
    /// Singleton. Pre-allocated on module init. Holds the ring buffer of raycast hit results.
    /// Requests are submitted as <see cref="RaycastRequestEvent"/> events via <see cref="FdpEventBus"/>;
    /// results are written here by <c>RaycastResultMaterializationSystem</c> after the solver resolves them.
    /// Indexed by <c>RayId % RaycastBatchCapacity</c> (modulo ring buffer).
    /// </summary>
    // ⭐ CE-3132 — NoScenario | NoReplay: the NativeArray is this process's memory; recorded, it carried raw pointers into a replay
    //   (the class ZoneEnvironmentData showed, CE-3118). docs/DESIGN_Geo_Origin.md §5.6.
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay)]
    [ComponentId(GlobalComponentIds.RaycastBatchData)]
    public struct RaycastBatchData
    {
        /// <summary>
        /// Pre-allocated hit-result ring buffer.
        /// Length == <see cref="PhysicsConstants.RaycastBatchCapacity"/>.
        /// Allocated with <c>Allocator.Persistent</c>; owned by <see cref="PhysicsToolkitModule"/>.
        /// Indexed via <c>RayId % RaycastBatchCapacity</c>.
        /// </summary>
        public NativeArray<RaycastHit> Hits;
    }
}
