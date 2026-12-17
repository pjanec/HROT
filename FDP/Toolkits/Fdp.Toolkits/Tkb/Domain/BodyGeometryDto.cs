using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>What an entity's position (<c>SimTransform.Position</c>) IS for a type.</summary>
    public enum ReferencePointKind : byte
    {
        /// <summary>The centre of the footprint, on the ground — ground vehicles and people today.</summary>
        GroundCentre = 0,

        /// <summary>The centre of gravity — aircraft. The body rests on its <see cref="BodyGeometryDto.GroundContacts"/>.</summary>
        CentreOfGravity = 1,
    }

    /// <summary>How a ground-contact point touches the ground.</summary>
    public enum GroundContactKind : byte
    {
        Wheel = 0,
        /// <summary>One end of a skid (a helicopter's runner); the two ends on one side make the skid.</summary>
        Skid = 1,
    }

    /// <summary>
    /// ⭐ One point where the body touches the ground — a wheel's tyre bottom or a skid end — in metres, BODY axes, from the type's
    /// reference point: x forward, y left, z up (below a centre of gravity, so z &lt; 0).
    /// </summary>
    public record GroundContactPoint
    {
        /// <summary>Human label ("nose", "main left", "tail").</summary>
        public string Name { get; init; } = "";

        [EditUnit("m")] public float X { get; init; }
        [EditUnit("m")] public float Y { get; init; }
        [EditUnit("m")] public float Z { get; init; }

        public GroundContactKind Kind { get; init; } = GroundContactKind.Wheel;

        /// <summary>True when the gear folds away in flight.</summary>
        public bool Retractable { get; init; }

        /// <summary>Tyre radius (m); 0 for a skid.</summary>
        [EditUnit("m")] public float WheelRadius { get; init; }

        /// <summary>Length of the leg above the wheel centre / skid (m) — what a drawing shows; 0 ⇒ 1 m.</summary>
        [EditUnit("m")] public float StrutLength { get; init; }
    }

    /// <summary>
    /// ⭐ CE-1041 — the BODY's geometry relative to its reference point, engine-neutral (TKB descriptor <c>"Body.Geometry"</c>).
    /// 📄 docs/DESIGN_Body_Geometry_And_Ground_Contact.md. 🔒 User, 2026-10-10: <i>"the aircraft model need to 'know' where their
    /// landing gear is relative to their center of gravity (reference point) so that we can simulate the landing."</i>
    /// <para>⛔ Not <see cref="VehicleParametersDto"/> (it gives the type CAR kinematics) and not <see cref="StrideRenderModelDefDto"/>
    /// (engine-specific by its own rule) — so an aircraft carries its size here.</para>
    /// </summary>
    [TkbDescriptor("Body.Geometry")]
    public record BodyGeometryDto
    {
        /// <summary>What the entity's position is for this type.</summary>
        public ReferencePointKind ReferencePoint { get; init; } = ReferencePointKind.GroundCentre;

        /// <summary>Overall length (m), nose to tail (rotor tip to tail rotor for a helicopter).</summary>
        [EditUnit("m")] public float Length { get; init; }

        /// <summary>Overall width (m) — the wingspan / main-rotor diameter for an aircraft.</summary>
        [EditUnit("m")] public float Width { get; init; }

        /// <summary>Overall height (m), ground to the highest point with the gear down.</summary>
        [EditUnit("m")] public float Height { get; init; }

        /// <summary>The centre of the Length × Width × Height box from the reference point (m, body axes).</summary>
        [EditUnit("m")] public float BodyCentreX { get; init; }
        [EditUnit("m")] public float BodyCentreY { get; init; }
        [EditUnit("m")] public float BodyCentreZ { get; init; }

        /// <summary>Where the body touches the ground (gear down).</summary>
        public List<GroundContactPoint> GroundContacts { get; init; } = new();
    }

    /// <summary>Where a body resting on its contacts sits: the reference point's height, and its pitch (nose up +) and roll
    /// (left side up +), radians.</summary>
    public readonly record struct RestingPose(float Z, Fdp.Core.Angle Pitch, Fdp.Core.Angle Roll);

    /// <summary>
    /// ⭐ CE-1041 — the one implementation of "where does this body sit on the ground" (<c>DESIGN_Body_Geometry_And_Ground_Contact.md</c>
    /// G3): for a lander, a parked aircraft, a ground clamp, and the 3-D map. Pure; the ground comes in as a function (R-252 — never
    /// the stand-in terrain).
    /// </summary>
    public static class BodyGeometry
    {
        /// <summary>Height of the reference point above LEVEL ground when resting on every contact (0 without contacts, or for a
        /// ground-referenced type).</summary>
        public static float RestingHeight(BodyGeometryDto geometry)
        {
            if (geometry is null) throw new ArgumentNullException(nameof(geometry));
            if (geometry.ReferencePoint == ReferencePointKind.GroundCentre || geometry.GroundContacts.Count == 0) return 0f;
            float lowest = float.MaxValue;
            foreach (var c in geometry.GroundContacts) lowest = MathF.Min(lowest, c.Z);
            return -lowest;
        }

        /// <summary>
        /// The pose of a body resting on the ground at <paramref name="xy"/> facing <paramref name="yaw"/> (radians from east,
        /// counter-clockwise): a plane through the ground heights under the contacts gives the pitch and roll, and the reference
        /// point sits <see cref="RestingHeight"/> above that plane along its normal. Fewer than three contacts (or a
        /// ground-referenced type) ⇒ level, on the ground under the reference point.
        /// </summary>
        public static RestingPose RestingPose(BodyGeometryDto geometry, Vector2 xy, float yaw, Func<float, float, float> groundHeightAt)
        {
            if (geometry is null) throw new ArgumentNullException(nameof(geometry));
            if (groundHeightAt is null) throw new ArgumentNullException(nameof(groundHeightAt));
            float h = RestingHeight(geometry);
            var contacts = geometry.GroundContacts;
            if (geometry.ReferencePoint == ReferencePointKind.GroundCentre || contacts.Count < 3)
                return new RestingPose(groundHeightAt(xy.X, xy.Y) + h, (Fdp.Core.Angle)(0f), (Fdp.Core.Angle)(0f));

            // Least-squares plane g = a + b·u + c·v in BODY-horizontal axes (u forward, v left) through the ground under each contact.
            float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);
            int n = contacts.Count;
            Span<float> u = n <= 32 ? stackalloc float[n] : new float[n];
            Span<float> v = n <= 32 ? stackalloc float[n] : new float[n];
            Span<float> g = n <= 32 ? stackalloc float[n] : new float[n];
            for (int i = 0; i < n; i++)
            {
                var c = contacts[i];
                float wx = xy.X + c.X * cos - c.Y * sin, wy = xy.Y + c.X * sin + c.Y * cos;
                u[i] = c.X; v[i] = c.Y; g[i] = groundHeightAt(wx, wy);
            }
            if (!PlaneFit(u, v, g, out double a, out double b, out double cc))
                return new RestingPose(groundHeightAt(xy.X, xy.Y) + h, (Fdp.Core.Angle)(0f), (Fdp.Core.Angle)(0f));   // collinear contacts: no plane
            return PoseOn(a, b, cc, h);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13011</c> (MF-1 B-2a, R-4404; 📄 docs/DESIGN_Terrain_Height.md §10.1 VG-6) — the pose of a ground HULL <paramref name="length"/> × <paramref name="width"/>
        /// (ground-centred) at <paramref name="xy"/> facing <paramref name="yaw"/>: the ground under its FOUR corners (<see cref="Fdp.Toolkit.World.IWorldQuery.HullPointZ"/>,
        /// a deck counts, a wall top never, a solid's top never — <see cref="Fdp.Toolkit.World.IWorldQuery.TryStandAt"/>) through the same plane fit as <see cref="RestingPose"/> — pitch from the front pair against the rear, roll from the left
        /// against the right, the centre ON the plane (so a hull bridges a ditch). Allocation-free: the per-entity kinematics phase calls it every step.
        /// </summary>
        public static RestingPose HullPose(float length, float width, Vector2 xy, float yaw, Fdp.Toolkit.World.IWorldQuery world, float zHint)
        {
            float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw), hl = length * 0.5f, hw = width * 0.5f;
            Span<float> u = stackalloc float[4] { hl, hl, -hl, -hl };
            Span<float> v = stackalloc float[4] { hw, -hw, hw, -hw };
            Span<float> g = stackalloc float[4];
            for (int i = 0; i < 4; i++)
            {
                float x = xy.X + u[i] * cos - v[i] * sin, y = xy.Y + u[i] * sin + v[i] * cos;
                // a corner INSIDE a solid (an obstacle's box a hull is crushing, a wall it is held at) does not rest on its top: the ground there
                // (📐 found by CE4600's rail: two corners on a sandbag box lifted an IFV 0.5 m)
                g[i] = world.TryStandAt(x, y, zHint, out _) ? world.HullPointZ(x, y, zHint) : world.GroundHeightAt(x, y);
            }
            if (!PlaneFit(u, v, g, out double a, out double b, out double cc))
                return new RestingPose(world.HullPointZ(xy.X, xy.Y, zHint), (Fdp.Core.Angle)(0f), (Fdp.Core.Angle)(0f));
            return PoseOn(a, b, cc, 0f);
        }

        /// <summary>The least-squares plane g = a + b·u + c·v through the samples (Cramer's rule on the 3×3 normal equations); false when they are collinear.</summary>
        private static bool PlaneFit(ReadOnlySpan<float> u, ReadOnlySpan<float> v, ReadOnlySpan<float> g, out double a, out double b, out double c)
        {
            double su = 0, sv = 0, sg = 0, suu = 0, svv = 0, suv = 0, sug = 0, svg = 0;
            int n = u.Length;
            for (int i = 0; i < n; i++)
            {
                su += u[i]; sv += v[i]; sg += g[i]; suu += u[i] * u[i]; svv += v[i] * v[i]; suv += u[i] * v[i]; sug += u[i] * g[i]; svg += v[i] * g[i];
            }
            double det = Det3(n, su, sv, su, suu, suv, sv, suv, svv);
            if (Math.Abs(det) < 1e-9) { a = b = c = 0; return false; }
            a = Det3(sg, su, sv, sug, suu, suv, svg, suv, svv) / det;
            b = Det3(n, sg, sv, su, sug, suv, sv, svg, svv) / det;
            c = Det3(n, su, sg, su, suu, sug, sv, suv, svg) / det;
            return true;
        }

        /// <summary>The pose on plane (a, b, c): ground rising ahead ⇒ nose up, rising to the left ⇒ left side up; the reference point <paramref name="h"/> above it
        /// along its normal (for these slopes h / cos tilt over the plane at the reference XY).</summary>
        private static RestingPose PoseOn(double a, double b, double c, float h)
        {
            float pitch = MathF.Atan((float)b), roll = MathF.Atan((float)c);
            float tilt = MathF.Atan(MathF.Sqrt((float)(b * b + c * c)));
            return new RestingPose((float)a + h / MathF.Cos(tilt), (Fdp.Core.Angle)(pitch), (Fdp.Core.Angle)(roll));
        }

        /// <summary>The rotation of a resting pose: yaw about up, then pitch (nose up), then roll (left side up), body axes.</summary>
        public static Quaternion Rotation(float yaw, RestingPose pose)
            => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw)
               * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -pose.Pitch)
               * Quaternion.CreateFromAxisAngle(Vector3.UnitX, pose.Roll);

        private static double Det3(double m00, double m01, double m02, double m10, double m11, double m12, double m20, double m21, double m22)
            => m00 * (m11 * m22 - m12 * m21) - m01 * (m10 * m22 - m12 * m20) + m02 * (m10 * m21 - m11 * m20);
    }
}
