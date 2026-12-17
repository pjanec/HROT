using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// The kind of an entity's collision shape (<see cref="CollisionShapeDto"/>).
    /// </summary>
    public enum CollisionShapeKind : byte
    {
        /// <summary>No physics body (visual-only / static decoration).</summary>
        None = 0,

        /// <summary>Upright capsule — humanoid characters.</summary>
        Capsule = 1,

        /// <summary>Oriented box — vehicles and crates.</summary>
        OrientedBox = 2,

        /// <summary>Sphere.</summary>
        Sphere = 3,

        /// <summary>Cylinder.</summary>
        Cylinder = 4,

        /// <summary>Convex/triangle mesh derived from a render model (an engine's choice; no HROT code builds one).</summary>
        MeshFromModel = 5,
    }

    /// <summary>
    /// ⭐ <c>CE-6562</c> — an entity type's COLLISION SHAPE (TKB descriptor <c>"CollisionShape"</c>): its kind, radius, height and box half-extents,
    /// engine-neutral. Read for the entity's height and body radius by the kinematics and combat translators, the vehicle body, the person look
    /// and the 3-D map.
    /// <para>⛔ Was <c>StrideRenderModelDefDto</c> (<c>"Stride.RenderModelDef"</c>) — the Stride node's visual + collision binding. With Stride retired
    /// (R-1070, <c>2026-12-17</c>) its Stride-only half (the model / skeleton asset URLs, scale and render offset) was dropped and the shape half,
    /// which the engine already used everywhere, kept under this name. 🔒 User: <i>"Rename StrideRenderModelDefDto using Roslyn to something more
    /// generic if it is generic"</i>.</para>
    /// </summary>
    [TkbDescriptor("CollisionShape")]
    public record CollisionShapeDto
    {
        /// <summary>The shape kind.</summary>
        public CollisionShapeKind ShapeKind { get; init; } = CollisionShapeKind.Capsule;

        /// <summary>
        /// Capsule / Cylinder / Sphere radius (m). 0 =&gt; default from the entity's
        /// <c>PhysicsCollider.Radius</c> at bind time.
        /// </summary>
        [EditUnit("m")]
        public float ShapeRadius { get; init; }

        /// <summary>Capsule / Cylinder / OrientedBox height along the up-axis (m).</summary>
        [EditUnit("m")]
        public float ShapeHeight { get; init; }

        /// <summary>
        /// Oriented-box half-extent, X (East), used when <see cref="ShapeKind"/> is
        /// <see cref="CollisionShapeKind.OrientedBox"/>. 0 =&gt; default from the entity's
        /// <c>VehicleParametersDto.Length</c>.
        /// </summary>
        [EditUnit("m")]
        public float BoxHalfX { get; init; }

        /// <summary>
        /// Oriented-box half-extent, Y (North). 0 =&gt; default from the entity's
        /// <c>VehicleParametersDto.Width</c>.
        /// </summary>
        [EditUnit("m")]
        public float BoxHalfY { get; init; }

        /// <summary>
        /// Oriented-box half-extent, Z (Up). 0 =&gt; default from <see cref="ShapeHeight"/>.
        /// </summary>
        [EditUnit("m")]
        public float BoxHalfZ { get; init; }
    }
}
