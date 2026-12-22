using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>What a runway check found (CE-13144).</summary>
    public enum RunwayFindingKind : byte { TakeOffShort, LandingShort, Obstructed }

    /// <summary>One finding: <paramref name="End"/> the runway end it is about (obstacles), <paramref name="Have"/> / <paramref name="Need"/> metres (lengths) or the height above the surface and the distance out, <paramref name="What"/> the plane or the obstacle.</summary>
    public readonly record struct RunwayFinding(RunwayFindingKind Kind, int End, float Have, float Need, float Glide, string What);

    /// <summary>
    /// ⭐⭐ <c>CE-13144</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §17) — THE ONE OWNER of a runway's authoring warnings, pure over the runway, the placed planes and the terrain: ① the strip shorter than a placed plane type's
    /// take-off run or landing need (<see cref="Airfields.LongEnoughToTakeOff"/> / <see cref="Airfields.LongEnoughToLand"/> — the SAME rules the muscle refuses by); ② an obstacle above an APPROACH SURFACE: from each threshold outward along the
    /// extended centreline, starting at the threshold's height and rising at tan(glide) (the shallowest placed plane's, 3° with none), as wide as the strip plus a 10 % splay, out to where it is 150 m high. Obstacles: the terrain's solids
    /// (buildings, walls, lone trees, clutter) and its woods (ground + canopy). ⛔ The bare ground is not checked. ⚠ Allocates — call it on an edit or a timer, never per frame.
    /// </summary>
    public static class RunwayChecks
    {
        public const float DefaultGlideDeg = 3f, TopOfSurfaceM = 150f, Splay = 0.1f, SampleM = 5f;

        /// <summary>Does this type take off and land on a runway: a fixed-wing flyer with gear and a stall speed.</summary>
        public static bool UsesRunway(TkbTemplate t, out FlightParams p)
        {
            p = default;
            if (t.GetDescriptor<LocomotionDto>() is not { Class: LocomotionClass.FixedWing }) return false;
            if (t.GetDescriptor<FlightParamsDto>() is not { StallSpeedMps: > 0f } dto) return false;
            if (t.GetDescriptor<BodyGeometryDto>() is not { GroundContacts.Count: > 0 }) return false;
            p = FlightParams.From(dto);
            return true;
        }

        /// <summary>The distinct plane TYPES placed in <paramref name="world"/> that use a runway, name and numbers.</summary>
        public static void PlacedPlanes(EntityRepository world, List<(string Name, FlightParams Params)> into)
        {
            into.Clear();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) return;
            foreach (var e in world.Query().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().Build())
            {
                if (!CombatTkb.TryGetTemplate(world, e, out var t) || !UsesRunway(t, out var p)) continue;
                bool seen = false;
                for (int i = 0; i < into.Count; i++) if (into[i].Name == t.Name) seen = true;
                if (!seen) into.Add((t.Name, p));
            }
        }

        /// <summary>The terrain's runway built from the placed feature <paramref name="e"/> (its first point is a threshold), or null when the terrain built none.</summary>
        public static TerrainRunway? RunwayOf(EntityRepository world, Entity e)
        {
            if (!world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain || !world.HasComponent<SimTransform>(e)) return null;
            var at = world.GetComponentRO<SimTransform>(e).Position;
            var p = new Vector2(at.X, at.Y);
            var runways = terrain.Runways;
            for (int i = 0; i < runways.Count; i++)
                for (int end = 0; end < 2; end++)
                {
                    var t = runways[i].Threshold(end);
                    if (Vector2.DistanceSquared(new Vector2(t.X, t.Y), p) <= TerrainRunway.MatchDistance * TerrainRunway.MatchDistance) return runways[i];
                }
            return null;
        }

        /// <summary>Fills <paramref name="into"/> (cleared) with what is wrong with runway <paramref name="r"/>.</summary>
        public static void Check(TerrainWorld terrain, TerrainRunway r, IReadOnlyList<(string Name, FlightParams Params)> planes, List<RunwayFinding> into)
        {
            into.Clear();
            float glide = 0f;
            for (int i = 0; i < planes.Count; i++)
            {
                var p = planes[i].Params;
                if (!Airfields.LongEnoughToTakeOff(r, in p)) into.Add(new(RunwayFindingKind.TakeOffShort, 0, r.Length, p.TakeOffRun, 0f, planes[i].Name));
                if (!Airfields.LongEnoughToLand(r, in p)) into.Add(new(RunwayFindingKind.LandingShort, 0, r.Length, Airfields.LandingNeed(in p), 0f, planes[i].Name));
                if (glide <= 0f || p.Glide < glide) glide = p.Glide;
            }
            if (glide <= 0f) glide = DefaultGlideDeg;
            for (int end = 0; end < 2; end++)
                if (Worst(terrain, r, end, glide) is { } w)
                    into.Add(new(RunwayFindingKind.Obstructed, end, w.Over, w.Out, glide, w.What));
        }

        /// <summary>The runway number of an END: the compass heading a plane using it rolls on, in tens of degrees ("09", "27").</summary>
        public static string Designator(TerrainRunway r, int end)
        {
            var h = r.Heading(end);
            float compass = (90f - MathF.Atan2(h.Y, h.X) * 180f / MathF.PI + 360f) % 360f;
            int n = (int)MathF.Round(compass / 10f) % 36;
            return (n == 0 ? 36 : n).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>The one line a finding says.</summary>
        public static string Text(TerrainRunway r, in RunwayFinding f)
        {
            var c = CultureInfo.InvariantCulture;
            return f.Kind switch
            {
                RunwayFindingKind.TakeOffShort => $"{f.Have.ToString("0", c)} m is shorter than {f.What}'s take-off run ({f.Need.ToString("0", c)} m)",
                RunwayFindingKind.LandingShort => $"{f.Have.ToString("0", c)} m is shorter than {f.What}'s landing need ({f.Need.ToString("0", c)} m)",
                _ => $"{f.What} {MathF.Max(1f, f.Have).ToString("0", c)} m above the {f.Glide.ToString("0.0", c)}° approach to {Designator(r, f.End)}, {f.Need.ToString("0", c)} m out",
            };
        }

        // ── the approach surface of one end ──

        private static (float Over, float Out, string What)? Worst(TerrainWorld terrain, TerrainRunway r, int end, float glide)
        {
            float slope = MathF.Tan(glide * MathF.PI / 180f), reach = TopOfSurfaceM / slope;
            var t = r.Threshold(end);
            var origin = new Vector2(t.X, t.Y);
            var outward = -r.Heading(end);
            var side = new Vector2(-outward.Y, outward.X);
            (float Over, float Out, string What)? worst = null;
            // the box of the whole funnel, to skip what cannot reach it
            float wide = r.HalfWidth + Splay * reach;
            var far = origin + outward * reach;
            var lo = Vector2.Min(origin, far) - new Vector2(wide); var hi = Vector2.Max(origin, far) + new Vector2(wide);

            void At(Vector2 q, float top, string what)
            {
                var d = q - origin;
                float x = Vector2.Dot(d, outward), y = MathF.Abs(Vector2.Dot(d, side));
                if (x <= 0f || x > reach || y > r.HalfWidth + Splay * x) return;
                float over = top - (t.Z + x * slope);
                if (over > 0f && (worst is null || over > worst.Value.Over)) worst = (over, x, what);
            }

            void Area(Vector2[] poly, Func<Vector2, float> top, string what)
            {
                for (int i = 0; i < poly.Length; i++)
                {
                    var a = poly[i]; var b = poly[(i + 1) % poly.Length];
                    int n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / SampleM));
                    for (int k = 0; k < n; k++) { var q = Vector2.Lerp(a, b, k / (float)n); At(q, top(q), what); }
                }
                // the centreline through it (a footprint wider than the funnel has no edge sample inside it)
                for (float x = SampleM; x <= reach; x += SampleM * 2f)
                {
                    var q = origin + outward * x;
                    if (PolygonMath.Contains(poly, q)) At(q, top(q), what);
                }
            }

            foreach (var p in terrain.Prisms)
            {
                if (p.Max.X < lo.X || p.Min.X > hi.X || p.Max.Y < lo.Y || p.Min.Y > hi.Y || TerrainWorldMesh.IsVolumeEffect(p)) continue;
                float z = p.TopZ;
                Area(p.Footprint, _ => z, p.Kind == TerrainPrismKind.Tree ? "a tree" : p.Kind == TerrainPrismKind.Wall ? "a wall" : "a building");
            }
            foreach (var s in terrain.Surfaces)
            {
                if (s.Type != TerrainSurfaceType.Forest || s.Canopy <= 0f || s.Max.X < lo.X || s.Min.X > hi.X || s.Max.Y < lo.Y || s.Min.Y > hi.Y) continue;
                float canopy = s.Canopy;
                Area(s.Polygon, q => terrain.GroundHeightAt(q.X, q.Y) + canopy, "a wood");
            }
            return worst;
        }
    }
}
