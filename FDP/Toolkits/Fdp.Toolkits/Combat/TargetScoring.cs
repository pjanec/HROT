using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ B-2 (CE-4798; docs/designs/training/DESIGN_Marksmanship_Training.md §15) — the ONE scoring rule: where a round struck a prop's SCORING FACE (<see cref="ScoringFaceDto"/>, or the
    /// <see cref="ArcheryTargetDto"/> shorthand turned into ten circles) and which zone it scores. The face is a vertical plane through the prop's front (its local +X at
    /// <c>BodyGeometry.Length / 2</c>, <c>Depth</c> behind it), <c>FaceCentreZ</c> up; <b>face x = right as the SHOOTER facing it sees (world cross(up, n)), y = up</b>.
    /// The strike is the round's LINE (strike point along its travel) meeting that plane; a zone is hit when the bullet's EDGE touches it (each shape grown by the round's radius); inner zones first.
    /// ⛔ No allocation per call (the faces are cached per descriptor instance).
    /// </summary>
    public static class TargetScoring
    {
        /// <summary>What a strike scored. <see cref="HasFace"/> false = the prop is no scoring target; <see cref="OnFace"/> false = the strike is off the face's plane extent (no zone).</summary>
        public readonly struct Result
        {
            public readonly bool HasFace, OnFace;
            /// <summary>The strike on the face plane, metres: x right (as the shooter sees), y up, from the face centre.</summary>
            public readonly float X, Y;
            /// <summary>The zone's index in <see cref="ScoringFaceDto.Zones"/>, −1 = none.</summary>
            public readonly int Zone;
            public readonly string? ZoneName;
            public readonly int Score;
            /// <summary>The zone is <see cref="ScoringZoneDto.Required"/>.</summary>
            public readonly bool Required;
            public Result(bool hasFace, bool onFace, float x, float y, int zone, string? name, int score, bool required)
            { HasFace = hasFace; OnFace = onFace; X = x; Y = y; Zone = zone; ZoneName = name; Score = score; Required = required; }
            public static Result NoFace => default;
        }

        // ── the archery shorthand, once per descriptor instance ─────────────────────────────────────────────────────────────────────────────
        private static readonly ConditionalWeakTable<ArcheryTargetDto, ScoringFaceDto> s_archery = new();

        /// <summary>⭐ B2-4 — <paramref name="a"/>'s rings as a <see cref="ScoringFaceDto"/>: <c>Rings</c> circles of radius k·<c>RingWidthM</c> scoring <c>Rings − k + 1</c>; the face a square of the rim's diameter;
        /// <paramref name="depthM"/> behind the prop's front (the old rule measured in the plane through the prop's origin: half the body length).</summary>
        public static ScoringFaceDto FromArchery(ArcheryTargetDto a, float depthM = 0f)
        {
            var zones = new System.Collections.Generic.List<ScoringZoneDto>(Math.Max(0, a.Rings));
            for (int k = 1; k <= a.Rings; k++)
                zones.Add(new ScoringZoneDto { Name = (a.Rings - k + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Shape = ZoneShape.Circle, SizeX = k * a.RingWidthM, Score = a.Rings - k + 1 });
            float side = 2f * Math.Max(0, a.Rings) * a.RingWidthM;
            return new ScoringFaceDto { FaceCentreZ = a.FaceCentreZ, Width = side, Height = side, Depth = depthM, Zones = zones };
        }

        /// <summary>The scoring face of <paramref name="target"/>'s type and the distance of its plane in FRONT of the prop's origin along the prop's +X, or null. A type carrying both a face and the archery shorthand uses the face.</summary>
        public static ScoringFaceDto? FaceOf(EntityRepository world, Entity target, out float planeAlongNormalM)
        {
            planeAlongNormalM = 0f;
            if (!CombatTkb.TryGetTemplate(world, target, out var t)) return null;
            return FaceOf(t, out planeAlongNormalM);
        }

        /// <summary>⭐ ui lane (U-1b, cross-lane refactor) — the SAME rule for a TYPE (no entity: the thumbnails, Add Entity, the face-picture cache): <see cref="FaceOf(EntityRepository, Entity, out float)"/> is this one on the entity's template.</summary>
        public static ScoringFaceDto? FaceOf(Fdp.Interfaces.TkbTemplate t, out float planeAlongNormalM)
        {
            planeAlongNormalM = 0f;
            float front = (t.GetDescriptor<BodyGeometryDto>()?.Length ?? 0f) * 0.5f;
            if (t.GetDescriptor<ScoringFaceDto>() is { } face) { planeAlongNormalM = front - face.Depth; return face; }
            if (t.GetDescriptor<ArcheryTargetDto>() is not { } a) return null;
            if (!s_archery.TryGetValue(a, out var made)) { made = FromArchery(a, front); s_archery.TryAdd(a, made); }
            planeAlongNormalM = front - made.Depth;
            return made;
        }

        /// <summary>The strike on the face (B2-1, B2-2): the round's line through <paramref name="hit"/> along <paramref name="travel"/> (zero = unknown: the strike projected onto the plane) meets the plane <paramref name="planeM"/> along the prop's +X;
        /// returns the face x (the shooter's right) and y (up) from the centre, metres.</summary>
        public static void StrikeOnFace(Vector3 position, Quaternion rotation, float planeM, float centreZ, Vector3 hit, Vector3 travel, out float x, out float y)
        {
            FrameOf(position, rotation, planeM, centreZ, out var centre, out var n, out var right);
            OnFace(centre, n, right, hit, travel, out x, out y);
        }

        /// <summary>The face frame: its centre, the outward normal (the prop's +X, level) and the shooter's right (world cross(up, n)).</summary>
        public static void FrameOf(Vector3 position, Quaternion rotation, float planeM, float centreZ, out Vector3 centre, out Vector3 normal, out Vector3 right)
        {
            var n = Vector3.Transform(Vector3.UnitX, rotation);
            n.Z = 0f;   // a vertical face: the prop's yaw only
            float nl = n.Length();
            normal = nl > 1e-6f ? n / nl : Vector3.UnitX;
            centre = position + normal * planeM + new Vector3(0f, 0f, centreZ);
            right = Vector3.Cross(Vector3.UnitZ, normal);
        }

        /// <summary>⭐ B-3 — <paramref name="p"/> carried along <paramref name="travel"/> (zero = projected straight) onto the face plane: x = the shooter's right, y = up, metres from the centre. A line parallel to the plane is projected straight.</summary>
        public static void OnFace(Vector3 centre, Vector3 normal, Vector3 right, Vector3 p, Vector3 travel, out float x, out float y)
        {
            float tn = Vector3.Dot(travel, normal);
            if (travel.LengthSquared() > 1e-8f && MathF.Abs(tn) > 1e-4f * travel.Length()) p += travel * (Vector3.Dot(centre - p, normal) / tn);
            else p -= normal * Vector3.Dot(p - centre, normal);
            var d = p - centre;
            x = Vector3.Dot(d, right);
            y = d.Z;
        }

        /// <summary>⭐ B-3 — <paramref name="target"/>'s face in the world: centre, outward normal, the shooter's right, and the face; false when it has none.</summary>
        public static bool PlaneOf(EntityRepository world, Entity target, out Vector3 centre, out Vector3 normal, out Vector3 right, out ScoringFaceDto face)
        {
            centre = normal = right = default; face = null!;
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)) return false;
            if (FaceOf(world, target, out float plane) is not { } f) return false;
            ref readonly var tr = ref world.GetComponentRO<SimTransform>(target);
            FrameOf(tr.Position, (Quaternion)tr.Rotation, plane, f.FaceCentreZ, out centre, out normal, out right);
            face = f;
            return true;
        }

        /// <summary>⭐ B2-3 — the zone of <paramref name="face"/> that a bullet of <paramref name="radiusM"/> at (<paramref name="x"/>, <paramref name="y"/>) touches: the first in order (inner first), −1 when none; false when the point is off the face.</summary>
        public static bool ZoneAt(ScoringFaceDto face, float x, float y, float radiusM, out int zone)
        {
            zone = -1;
            if (MathF.Abs(x) > face.Width * 0.5f || MathF.Abs(y) > face.Height * 0.5f) return false;
            var zs = face.Zones;
            for (int i = 0; i < zs.Count; i++)
                if (Touches(zs[i], x, y, radiusM)) { zone = i; break; }
            return true;
        }

        private static bool Touches(ScoringZoneDto z, float x, float y, float r)
        {
            float dx = x - z.CentreX, dy = y - z.CentreY;
            switch (z.Shape)
            {
                case ZoneShape.Circle: { float rr = z.SizeX + r; return dx * dx + dy * dy <= rr * rr; }
                case ZoneShape.Ellipse:
                {
                    float a = z.SizeX + r, b = z.SizeY + r;
                    return a > 0f && b > 0f && (dx * dx) / (a * a) + (dy * dy) / (b * b) <= 1f;
                }
                case ZoneShape.Rect:
                {
                    float ox = MathF.Max(MathF.Abs(dx) - z.SizeX, 0f), oy = MathF.Max(MathF.Abs(dy) - z.SizeY, 0f);
                    return ox * ox + oy * oy <= r * r;
                }
                default:
                {
                    var p = z.Points;
                    int n = p.Count / 2;
                    if (n < 3) return false;
                    bool inside = false; float best = float.MaxValue;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                        if ((yi > dy) != (yj > dy) && dx < (xj - xi) * (dy - yi) / (yj - yi) + xi) inside = !inside;
                        if (r > 0f)
                        {
                            float ex = xj - xi, ey = yj - yi, len2 = ex * ex + ey * ey;
                            float t = len2 > 0f ? Math.Clamp(((dx - xi) * ex + (dy - yi) * ey) / len2, 0f, 1f) : 0f;
                            float qx = dx - (xi + ex * t), qy = dy - (yi + ey * t);
                            best = MathF.Min(best, qx * qx + qy * qy);
                        }
                    }
                    return inside || (r > 0f && best <= r * r);
                }
            }
        }

        /// <summary>The whole rule: <paramref name="target"/>'s face, the strike on it and its zone. <paramref name="radiusM"/> = the bullet's radius (<see cref="BulletRadiusM"/>; 0 = a point).</summary>
        public static Result ScoreAt(EntityRepository world, Entity target, Vector3 hit, Vector3 travel, float radiusM)
        {
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)) return Result.NoFace;
            if (FaceOf(world, target, out float plane) is not { } face) return Result.NoFace;
            ref readonly var tr = ref world.GetComponentRO<SimTransform>(target);
            StrikeOnFace(tr.Position, (Quaternion)tr.Rotation, plane, face.FaceCentreZ, hit, travel, out float x, out float y);
            if (!ZoneAt(face, x, y, radiusM, out int zi)) return new Result(true, false, x, y, -1, null, 0, false);
            if (zi < 0) return new Result(true, true, x, y, -1, "", 0, false);
            var z = face.Zones[zi];
            return new Result(true, true, x, y, zi, z.Name, z.Score, z.Required || face.NoShoot);
        }

        // ── the bullet's radius (B2-3): half the round's calibre, from the ammo TKB; 0 when unknown ───────────────────────────────────────────
        private static readonly ConcurrentDictionary<(ITkbDatabase, long), float> s_radius = new();

        /// <summary>Half the round's calibre: the munition's drawn <c>Diameter</c> when it has a look (an arrow), else the reference library's calibre by the munition's name (5.56x45 ball: 5.56 mm), else 0. Cached per ammo.</summary>
        public static float BulletRadiusM(EntityRepository world, long ammo)
        {
            if (ammo == 0 || world == null || !world.HasSingletonManaged<ITkbDatabase>()) return 0f;
            var db = world.GetSingletonManaged<ITkbDatabase>();
            if (db == null) return 0f;
            if (s_radius.TryGetValue((db, ammo), out float known)) return known;
            float r = 0f;
            if (db.TryGetByType(ammo, out var t) && t != null)
            {
                if (t.GetDescriptor<MunitionVisualDto>() is { Diameter: > 0f } v) r = v.Diameter * 0.5f;
                else if (Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.TryGetAmmo(t.Name, out var a) && a.CalibreMm > 0f) r = a.CalibreMm * 0.0005f;
            }
            s_radius[(db, ammo)] = r;
            return r;
        }
    }
}
