using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// Generates positional (EntityId=0) EQS candidates from the ICoverProvider singleton.
    /// Uses stackalloc for the intermediate CoverPoint buffer -- zero heap allocation.
    /// </summary>
    public sealed class CoverPointsGenerator : IEqsGenerator
    {
        /// <summary>⭐ Stage 7a — which points to generate: cover (the default, so <see cref="FindCoverFromTarget"/> keeps its
        /// meaning) or window firing positions (<see cref="FindWindowFiringPosition"/>). 📄 docs/DESIGN_Building_Interiors.md §3l C5.</summary>
        public CoverKind Kind { get; set; } = CoverKind.Cover;

        /// <summary>⭐ <c>CE-2165</c> V3 — for a VEHICLE querier, size every point by its hull (<see cref="Eqs.VehicleFootprint"/>): pushed out to
        /// half its width + a margin, kept only where its box is clear, none round its own box. A person querier is unchanged. Default off.</summary>
        public bool VehicleFootprint { get; set; }

        /// <summary>⭐ <c>CE-2275</c> D-2b (DA-6, DA-41) — with <see cref="CoverKind.WindowFiring"/>, each window point is set back into the room
        /// this far (else <see cref="MinSetBackMetres"/>, else left at the sill — <see cref="TerrainCoverProvider.SetBack"/>). 0 = at the sill.</summary>
        public float SetBackMetres { get; set; }

        /// <summary>The shorter set-back tried when <see cref="SetBackMetres"/> does not fit (DA-6's 1.5 m).</summary>
        public const float MinSetBackMetres = 1.5f;

        /// <summary>⭐ <c>CE-2275</c> D-2g (DA-5, DA-22, DA-47) — only points ON A ROOF: the point's own surface is the top one at its (x, y)
        /// and above the ground's (a roof storey, not a floor with another above it; under a stair house's lid is not on the roof).</summary>
        public bool RoofOnly { get; set; }

        /// <summary>⭐ D-2g — a roof pass reads this many raw points before filtering, so ground points round the self cannot crowd the
        /// roof out of the candidate cap.</summary>
        public const int RoofRawPoints = 256;

        /// <summary>⭐ <c>CE-2275</c> D-2j (DA-16, DA-50) — §4.2 bit 8 <c>IsSetBack</c>: a window point a set-back pass really moved back from
        /// the sill (meaningful on every point of a set-back pass; unset = the room was too shallow and the point stayed at the sill).</summary>
        public const short FlagSetBack = 1 << 8;

        /// <summary>⭐ <c>CE-3627</c> — §4.2 bit 9 <c>OnFrame</c>: the point rides on a moving building (its path is the frame's own, not the world navmesh's).</summary>
        public const short FlagOnFrame = 1 << 9;

        [ThreadStatic] private static System.Collections.Generic.List<CoverPoint>? _frameScratch;   // ⭐ CE-3627

        /// <summary>⭐ <c>CE-13010</c> (MF-1 B-3, FP-5) — only points no OTHER man stands in (a <see cref="Fdp.Toolkit.Terrain.FightingPositionOccupant"/> at the point —
        /// the muscle's own record, replicated): the nearest FREE hole. The self's own hole stays free for him.</summary>
        public bool FreeOnly { get; set; }

        /// <summary>⭐ <c>CE-6605</c> (R-4437) — search round the ask's POINT (<see cref="EqsSensor.ContextPoint1"/>, when the ask set it) instead of round the self:
        /// "the bays AT the objective" (<see cref="FindFightingPositionAtPoint"/>), the self staying the one the path test starts from.</summary>
        public bool AroundPoint1 { get; set; }

        [ThreadStatic] private static System.Collections.Generic.List<CoverPoint>? _vehicleScratch;
        [ThreadStatic] private static System.Collections.Generic.List<Vector3>? _takenScratch;   // ⭐ CE-13010 — the occupied points, per thread, reused
        [ThreadStatic] private static System.Collections.Generic.List<CoverPoint>? _craterScratch;   // ⭐ CE-4591 (G-35)

        /// <summary>⭐ CE-13010 — the points other men stand in (their <see cref="Fdp.Toolkit.Terrain.FightingPositionOccupant.At"/>), into a per-thread list.</summary>
        private static System.Collections.Generic.List<Vector3> Taken(EntityRepository repo, Entity self)
        {
            var taken = _takenScratch ??= new System.Collections.Generic.List<Vector3>();
            taken.Clear();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) return taken;
            foreach (var e in repo.Query().With<Fdp.Toolkit.Terrain.FightingPositionOccupant>().Build())
                if (e != self) taken.Add(repo.GetComponentRO<Fdp.Toolkit.Terrain.FightingPositionOccupant>(e).At);
            return taken;
        }

        /// <summary>⭐ <c>CE-13015</c> (DA-107) — a fighting position is listed once per lip (a trench bay faces each bank, a foxhole each long
        /// side) at ONE point, and the answer carries no facing — the man in it takes the lip nearest the way he faces
        /// (<c>FightingPositions.TryStandingIn</c>). So the second lip is a pure duplicate: it halved the bays a top-16 answer could hold.
        /// 📐 front-trench-occupy: 16 results = the nearest 8 bays (~18 m of trench) ⇒ three posts. A scan of what is emitted — no allocation.</summary>
        private static bool Emitted(Span<EqsResult> candidates, int count, Vector3 at)
        {
            for (int k = 0; k < count; k++)
                if (MathF.Abs(candidates[k].PositionX - at.X) < 0.05f && MathF.Abs(candidates[k].PositionY - at.Y) < 0.05f && MathF.Abs(candidates[k].PositionZ - at.Z) < 0.05f)
                    return true;
            return false;
        }

        private static bool IsTaken(System.Collections.Generic.List<Vector3> taken, Vector3 at)
        {
            for (int k = 0; k < taken.Count; k++)
                if (Vector2.DistanceSquared(new Vector2(taken[k].X, taken[k].Y), new Vector2(at.X, at.Y)) < 0.25f) return true;
            return false;
        }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo) return 0;

            // ⭐ §19 H3 — the self, not the observer: a child sensor's carrier has no position.
            if (!EqsContext.SelfPosition(repo, observer, sensor, out var selfPos)) return 0;
            bool aroundPoint = AroundPoint1 && (sensor.ContextPointMask & EqsSensor.Point1Bit) != 0;
            var center = aroundPoint
                ? new Vector2(sensor.ContextPoint1.X, sensor.ContextPoint1.Y)   // ⭐ CE-6605 — round the ask's point
                : new Vector2(selfPos.X, selfPos.Y);

            // ⭐⭐ CE-5097 (sparse terrain B6 ④) — on the OUTER of a sparse terrain the fine cover soup holds nothing: the outer cover generator answers (picked by
            //   DOMAIN here, so every cover template asks it by construction). A man's plain cover only; a vehicle's hide, a roof, a fighting position keep the soup.
            if (Kind == CoverKind.Cover && !RoofOnly && !FreeOnly && !VehicleFootprint
                && EqsTerrainSight.World(repo) is { } sparse && OuterCoverGenerator.OnOuter(sparse, center.X, center.Y))
                return OuterCoverGenerator.Fill(repo, observer, ref sensor, aroundPoint ? sensor.ContextPoint1 : selfPos, threatSlot: 1, candidates);

            if (!repo.HasSingletonManaged<ICoverProvider>()) return 0;
            ICoverProvider provider = repo.GetSingletonManaged<ICoverProvider>()!;

            // Intermediate stackalloc buffer for raw cover points.
            Span<CoverPoint> rawPoints = stackalloc CoverPoint[RoofOnly ? Math.Max(candidates.Length, RoofRawPoints) : candidates.Length];
            int found = provider.GetCoverPointsInRadius(center, sensor.SearchRadius, rawPoints, Kind);
            var roofWorld = RoofOnly ? EqsTerrainSight.World(repo) : null;   // ⭐ D-2g

            // ⭐ CE-2165 V3 — a vehicle's hide point is sized by its hull (DESIGN_Vehicle_Exposure_Cycle §3).
            var self = VehicleFootprint ? EqsContext.Self(repo, observer, sensor) : Entity.Null;
            float hullLength = 0f, hullWidth = 0f, hullHeight = 0f;
            bool hull = VehicleFootprint && Eqs.VehicleFootprint.Hull(repo, self, out hullLength, out hullWidth, out hullHeight);
            var world = hull ? EqsTerrainSight.World(repo) : null;
            Vector3? hullFrom = hull && repo.HasComponent<SimTransform>(self) ? repo.GetComponentRO<SimTransform>(self).Position : null;   // ⭐ CE-5048 (b)
            var terrain = Kind == CoverKind.WindowFiring && SetBackMetres > 0f ? EqsTerrainSight.World(repo) : null;   // ⭐ D-2b

            var taken = FreeOnly ? Taken(repo, EqsContext.Self(repo, observer, sensor)) : null;   // ⭐ CE-13010 (FP-5)
            int rawCount = 0;
            for (int i = 0; i < found && rawCount < candidates.Length; i++)
            {
                var at = new Vector3(rawPoints[i].PositionX, rawPoints[i].PositionY, rawPoints[i].PositionZ);
                if (taken != null && IsTaken(taken, at)) continue;
                if (Kind == CoverKind.FightingPosition && Emitted(candidates, rawCount, at)) continue;   // ⭐ CE-13015 — one point per bay
                if (RoofOnly && (roofWorld == null || !OnRoof(roofWorld, at))) continue;   // ⭐ D-2g
                if (hull && !Sized(world, ref at, new Vector2(rawPoints[i].DirectionX, rawPoints[i].DirectionY), hullLength, hullWidth, hullHeight, hullFrom)) continue;
                short flags = 0, meaningful = 0;
                if (terrain != null)
                {
                    var sill = at;
                    at = TerrainCoverProvider.SetBack(terrain, in rawPoints[i], SetBackMetres, MinSetBackMetres);   // ⭐ D-2b
                    meaningful = FlagSetBack;   // ⭐ D-2j — whether it moved is part of the answer
                    if (Vector3.Distance(sill, at) > 0.1f) flags = FlagSetBack;
                }
                // EntityId = 0 marks a positional candidate (no entity attached).
                candidates[rawCount++] = new EqsResult
                {
                    EntityId  = 0,
                    PositionX = at.X,
                    PositionY = at.Y,
                    PositionZ = at.Z, // P3D-203: stream cover altitude.
                    Score     = rawPoints[i].Quality, // Seed score with cover quality.
                    // ⭐ CE-3135 (peek-and-fire D5) — the point's stance travels with the answer, so a window point says
                    //   "crouch here" to the node and to the LOS test (CoverPoint.StanceHeight: 0 prone, 1 crouch, 2 stand).
                    Stance    = EqsResult.EncodeStance(StanceOf(rawPoints[i].StanceHeight)),
                    // ⭐ CE-3158 G1 — and what the point IS (a cover, a window to fire from): the peek is chosen from the point
                    Kind      = EqsResult.EncodeKind(rawPoints[i].Kind),
                    Flags     = flags,
                    FlagsMeaningful = meaningful,
                    // ⛔ SUPERSEDED (§19): Flags = StanceHeight — it wrote stance into the §4.2 flag bits 0–1 (HasLOSToContext).
                };
            }

            // ⭐ CE-3142 (P-7a O5) — a STANDING vehicle's sides are cover too, read live from this view (never baked: a car that drives
            //   away is gone from the next query). Same rule as a terrain piece (TerrainCoverProvider.PointsAround); the tests after this
            //   generator see the vehicle as opaque (EqsTerrainSight.Sight), so only the side away from the threat survives.
            if (Kind == CoverKind.Cover && !RoofOnly && rawCount < candidates.Length)
            {
                var around = _vehicleScratch ??= new System.Collections.Generic.List<CoverPoint>();   // R-220 — per thread, reused
                around.Clear();
                if (VehicleCover.StandingPoints(view, EqsTerrainSight.World(view), around))
                    foreach (var p in around)
                    {
                        if (rawCount >= candidates.Length) break;
                        if (Vector2.Distance(new Vector2(p.PositionX, p.PositionY), center) > sensor.SearchRadius) continue;
                        var at = new Vector3(p.PositionX, p.PositionY, p.PositionZ);
                        if (hull)
                        {
                            // its own box is not its cover: the points round it stand within its half diagonal + a stand-off
                            if (Vector2.Distance(new Vector2(at.X, at.Y), center) < OwnBoxReach(hullLength, hullWidth)) continue;
                            if (!Sized(world, ref at, new Vector2(p.DirectionX, p.DirectionY), hullLength, hullWidth, hullHeight, hullFrom)) continue;
                        }
                        candidates[rawCount++] = new EqsResult
                        {
                            EntityId  = 0,
                            PositionX = at.X,
                            PositionY = at.Y,
                            PositionZ = at.Z,
                            Score     = p.Quality,
                            Stance    = EqsResult.EncodeStance(StanceOf(p.StanceHeight)),
                            Kind      = EqsResult.EncodeKind(CoverKind.Cover),   // ⭐ CE-3158 G1 — a vehicle's side is cover
                        };
                    }
            }

            // ⭐⭐ CE-4591 (P-4, G-35) — a CRATER's rim is cover once its gases have cleared: read live from this view's craters (D-1 — the same tick on every node,
            //   never baked), each point available from BornAt + coverAfterSeconds (the sim clock — V-13 without an interface change: the provider stays immutable).
            if (Kind == CoverKind.Cover && !RoofOnly && !hull && rawCount < candidates.Length
                && EqsTerrainSight.World(repo) is { } cratered && Fdp.Toolkit.Terrain.DoorStates.Of(repo, cratered).Craters is { } craters)
            {
                var rim = _craterScratch ??= new System.Collections.Generic.List<CoverPoint>();   // R-220 — per thread, reused
                rim.Clear();
                var now = (Fdp.Core.SimInstant)Fdp.Toolkit.Time.SimClock.Of(repo).TotalTime;
                Fdp.Toolkit.Terrain.CraterCover.Points(craters, cratered, Fdp.Toolkit.Terrain.CraterRuleTable.Shared, now, center, sensor.SearchRadius, rim);
                for (int i = 0; i < rim.Count && rawCount < candidates.Length; i++)
                {
                    var p = rim[i];
                    candidates[rawCount++] = new EqsResult
                    {
                        EntityId = 0, PositionX = p.PositionX, PositionY = p.PositionY, PositionZ = p.PositionZ, Score = p.Quality,
                        Stance = EqsResult.EncodeStance(StanceOf(p.StanceHeight)), Kind = EqsResult.EncodeKind(CoverKind.Cover),
                    };
                }
            }

            // ⭐⭐ CE-3627 (C9, §7.12) — a moving building's points, placed by this view's pose of it: normal cover for a man aboard, a last resort for others and only
            //   while it stands (FrameCover). Appended last, so static and vehicle points take the candidate slots first.
            if (!RoofOnly && !hull && rawCount < candidates.Length)
            {
                var framed = _frameScratch ??= new System.Collections.Generic.List<CoverPoint>();   // R-220 — per thread, reused
                framed.Clear();
                int own = FrameCover.Append(repo, EqsContext.Self(repo, observer, sensor), center, sensor.SearchRadius, Kind, framed);
                for (int i = 0; i < framed.Count && rawCount < candidates.Length; i++)
                {
                    var p = framed[i];
                    candidates[rawCount++] = new EqsResult
                    {
                        EntityId = 0, PositionX = p.PositionX, PositionY = p.PositionY, PositionZ = p.PositionZ,
                        Score = p.FrameId == own ? p.Quality : p.Quality - FrameCover.LastResortPenalty,
                        Stance = EqsResult.EncodeStance(StanceOf(p.StanceHeight)), Kind = EqsResult.EncodeKind(p.Kind),
                        Flags = FlagOnFrame, FlagsMeaningful = FlagOnFrame,
                    };
                }
            }

            return rawCount;
        }

        /// <summary>Pushes a man's cover point out to the hull's stand-off along its protection direction and checks the box is clear.</summary>
        /// <summary>⭐ D-2g — <paramref name="at"/> stands on the TOP surface at its (x, y), and that surface is above the ground's.</summary>
        internal static bool OnRoof(Fdp.Toolkit.Terrain.TerrainWorld world, Vector3 at)
        {
            var surfaces = world.SurfacesAt(at.X, at.Y, out int ground);
            if (surfaces.Length == 0) return false;
            int best = 0;
            for (int k = 1; k < surfaces.Length; k++)
                if (MathF.Abs(surfaces[k] - at.Z) < MathF.Abs(surfaces[best] - at.Z)) best = k;
            return best > ground && best == surfaces.Length - 1 && MathF.Abs(surfaces[best] - at.Z) <= 0.5f;
        }

        private static bool Sized(Fdp.Toolkit.Terrain.TerrainWorld? world, ref Vector3 at, Vector2 towardCover, float hullLength, float hullWidth, float hullHeight,
                                  Vector3? from = null)
        {
            Vector2 away = default;
            if (towardCover.LengthSquared() > 1e-6f)
            {
                away = -Vector2.Normalize(towardCover);
                float push = Eqs.VehicleFootprint.StandOff(hullWidth) - TerrainCoverProvider.StandOff;
                if (push > 0f) at = new Vector3(at.X + away.X * push, at.Y + away.Y * push, at.Z);
            }
            if (world == null) return true;
            if (!Eqs.VehicleFootprint.Clear(world, at, towardCover, hullLength, hullWidth, hullHeight)) return false;
            if (from is not { } f) return true;
            // ⭐ CE-5048 (b) — and in the pose the hull ARRIVES in (from where it is now): a hide it can only reach nose-first into the wall is pushed
            //   farther off the wall, up to half a hull length, before it is dropped — so a building keeps its hides, a little farther out
            for (float extra = 0f; extra <= hullLength * 0.5f + 1e-3f; extra += Eqs.VehicleFootprint.SampleStep)
            {
                var p = new Vector3(at.X + away.X * extra, at.Y + away.Y * extra, at.Z);
                if (Eqs.VehicleFootprint.FitsArriving(world, p, new Vector2(p.X - f.X, p.Y - f.Y), hullLength, hullWidth, hullHeight)) { at = p; return true; }
                if (away == default) break;
            }
            return false;
        }

        private static float OwnBoxReach(float hullLength, float hullWidth)
            => 0.5f * MathF.Sqrt(hullLength * hullLength + hullWidth * hullWidth) + TerrainCoverProvider.StandOff + Eqs.VehicleFootprint.Margin;

        /// <summary><see cref="CoverPoint.StanceHeight"/> (0 prone, 1 crouch, 2 stand) as the engine's stance.</summary>
        internal static Fdp.Toolkit.Tkb.Domain.StanceId StanceOf(byte stanceHeight) => stanceHeight switch
        {
            0 => Fdp.Toolkit.Tkb.Domain.StanceId.Prone,
            1 => Fdp.Toolkit.Tkb.Domain.StanceId.Crouched,
            _ => Fdp.Toolkit.Tkb.Domain.StanceId.Standing,
        };
    }
}
