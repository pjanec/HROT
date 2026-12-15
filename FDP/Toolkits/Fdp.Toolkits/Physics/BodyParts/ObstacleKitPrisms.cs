using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>
    /// ⭐⭐ <c>CE-11119</c> (gateway DD-039 section 11, P-9a, R-172) — a static obstacle whose type has a vehicle KIT (<see cref="VehicleBody.Of(EntityRepository, Entity)"/>: the parked car) is baked as its
    /// KIT's boxes (posed at the entity's transform and size, at zero traverse — as <see cref="BodyPartRay"/> / <see cref="HitMarkPlace"/> pose them) instead of one bounding box, so a round, a sight line
    /// and an impact point meet the car's outline. Each box is a terrain prism with the obstacle's label, material and <c>DrawnByEntity</c>, and the WHOLE obstacle's short side × height as its
    /// contact strength. ⭐ A prism is a vertical extrusion of a footprint: a box turned about Z is its 4 corners; a PITCHED or ROLLED box (a windscreen, a canted fin) and a CYLINDER (a wheel) is its
    /// axis-aligned vertical extent over the CONVEX HULL of its 8 corners (a cylinder = its bounding box). Still TERRAIN (R-243): the bullet narrow phase still skips the entity.
    /// </summary>
    public static class ObstacleKitPrisms
    {
        [ThreadStatic] private static BodyBox[]? t_boxes;
        [ThreadStatic] private static Vector2[]? t_pts;

        /// <summary>Appends the kit prisms of obstacle <paramref name="e"/> to <paramref name="into"/>; false (nothing appended) when its type has no vehicle kit.</summary>
        public static bool TryAdd(EntityRepository world, Entity e, in SimTransform tf, in ObstacleShape shape, TerrainMaterial material, string label, bool drawnByEntity, List<TerrainPrism> into)
        {
            if (VehicleBody.Of(world, e) is not { } vehicle) return false;
            var boxes = t_boxes ??= new BodyBox[VehicleBody.MaxBoxes];
            var size = VehicleBody.SizeOf(world, e, vehicle);
            int n = VehicleBody.Pose(vehicle, size, 0f, vehicle.Kit.RestElevation, 1f, boxes);
            if (n <= 0) return false;
            var pose = BodyPartHit.Placed(in tf);
            var rot = (Quaternion)pose.Rotation;
            float thin = MathF.Min(MathF.Max(shape.Length, 0.01f), MathF.Max(shape.Width, 0.01f));
            float whole = MathF.Max(shape.Height, 0.01f);
            int before = into.Count;
            var pts = t_pts ??= new Vector2[8];
            for (int i = 0; i < n; i++)
            {
                var b = boxes[i];
                var br = Quaternion.Normalize(b.Rotation);
                float zMin = float.MaxValue, zMax = float.MinValue;
                int k = 0;
                for (int c = 0; c < 8; c++)
                {
                    var local = new Vector3((c & 1) == 0 ? -b.Half.X : b.Half.X, (c & 2) == 0 ? -b.Half.Y : b.Half.Y, (c & 4) == 0 ? -b.Half.Z : b.Half.Z);
                    var w = (Vector3)pose.Position + Vector3.Transform(b.Centre + Vector3.Transform(local, br), rot);
                    pts[k++] = new Vector2(w.X, w.Y);
                    zMin = MathF.Min(zMin, w.Z); zMax = MathF.Max(zMax, w.Z);
                }
                var hull = Hull(pts, k);
                if (hull.Length < 3 || zMax - zMin < 1e-3f) continue;
                var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                foreach (var p in hull) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                into.Add(new TerrainPrism
                {
                    Kind = TerrainPrismKind.Wall, Footprint = hull, Triangles = PolygonMath.Triangulate(hull), BaseZ = zMin, TopZ = zMax, Min = min, Max = max,
                    Material = material, Label = label, DrawnByEntity = drawnByEntity, ObstacleThin = thin, ObstacleHeight = whole,
                });
            }
            return into.Count > before;
        }

        /// <summary>The convex hull of <paramref name="pts"/>[0..n), counter-clockwise, no repeated closing point (Andrew's monotone chain; a baked prism, never a frame).</summary>
        private static Vector2[] Hull(Vector2[] pts, int n)
        {
            var p = new Vector2[n];
            Array.Copy(pts, p, n);
            Array.Sort(p, static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            var h = new List<Vector2>(2 * n);
            static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
            for (int i = 0; i < n; i++) { while (h.Count >= 2 && Cross(h[^2], h[^1], p[i]) <= 1e-6f) h.RemoveAt(h.Count - 1); h.Add(p[i]); }
            int lower = h.Count + 1;
            for (int i = n - 2; i >= 0; i--) { while (h.Count >= lower && Cross(h[^2], h[^1], p[i]) <= 1e-6f) h.RemoveAt(h.Count - 1); h.Add(p[i]); }
            if (h.Count > 1) h.RemoveAt(h.Count - 1);
            return h.ToArray();
        }
    }
}
