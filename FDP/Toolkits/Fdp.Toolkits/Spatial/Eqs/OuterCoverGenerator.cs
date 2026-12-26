using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-5097</c> (sparse terrain B6 ④; 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §17 B6 ④, §19.6) — COVER on the OUTER of a sparse terrain, where
    /// there are no buildings, walls or cover soup: only the ground's relief and the woods. The candidates are the outer mesh's sample LATTICE round the self
    /// (<see cref="INavmeshProvider.SampleNavmeshPoints"/> — the domain provider's B6 ⑤ lattice, evenly strided, so every point is on the mesh), and a point is
    /// KEPT only where the composed sight (<see cref="EqsTerrainSight.Sight"/>: the composed ground trace and the woods' loss) hides it from the threat in context
    /// slot <see cref="ThreatSlot"/> — crouched where a crouch is hidden, else prone. ⛔ Never invented: on open ground (📐 Z6: 22–41 % of outer points) the answer is
    /// EMPTY, which is a valid answer the behaviour handles (go prone, or withdraw to the nearest wood or ridge beyond the radius).
    /// <para>⭐ Picked BY DOMAIN inside <see cref="CoverPointsGenerator"/> (<see cref="OnOuter"/>), so every cover template (<c>FindCoverFromTarget</c>,
    /// <c>FindCoverPosts*</c>) asks it by construction; it is also a generator of its own.</para>
    /// <para>⚠ Per-entity parallel safe: reads only the view; no shared state. Allocates nothing warm (stack buffers; the sight is the solver's per-thread one).</para>
    /// </summary>
    public sealed class OuterCoverGenerator : IEqsGenerator
    {
        /// <summary>The context slot (0..2) whose entity / point is the threat the cover hides from. Default 1 (the target / the sector point).</summary>
        public byte ThreatSlot { get; set; } = 1;

        /// <summary>§4.2 bit 10 <c>OuterCover</c>: the point's cover toward <see cref="ThreatSlot"/> was proven by the composed sight (relief or woods), not by a
        /// piece of cover in front of the man — <see cref="CoverTowardTest"/> keeps it (its 3 m low line cannot see a crest 50 m off).</summary>
        public const short FlagOuterCover = 1 << 10;

        /// <summary>How many lattice points one query reads before the hidden ones are strided into the candidate span (≈ §19.6's 120-point cap).</summary>
        public const int LatticePoints = 128;

        /// <summary>The seed score of a crouched cover point (a prone one scores half: he cannot fire or move from it as well).</summary>
        public const float CrouchQuality = 1f;

        /// <summary>
        /// ⭐ Is (x, y) on the OUTER: the world has an outer ground, and the point lies in no inset's rectangle and farther than the ring
        /// (<see cref="TerrainWorldMesh.InsetRingMetres"/>) from every inset — the domain whose cover the fine soup cannot answer
        /// (the same rule as <c>DomainNavmeshProvider.DomainOf</c> = <c>Outer</c>).
        /// </summary>
        public static bool OnOuter(TerrainWorld world, float x, float y)
        {
            if (world.Outer == null) return false;
            float ring = TerrainWorldMesh.InsetRingMetres(world);
            var insets = world.Insets;
            for (int i = 0; i < insets.Count; i++)
            {
                var s = insets[i];
                if (s.Whole || s.InRect(x, y) || s.DistanceTo(x, y) <= ring) return false;
            }
            return true;
        }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo) return 0;
            if (!EqsContext.SelfPosition(repo, observer, sensor, out var self)) return 0;
            return Fill(repo, observer, ref sensor, self, ThreatSlot, candidates);
        }

        /// <summary>The hidden lattice points round <paramref name="center"/>, strided evenly into <paramref name="candidates"/>; the count written.</summary>
        internal static int Fill(EntityRepository repo, Entity observer, ref EqsSensor sensor, Vector3 center, byte threatSlot, Span<EqsResult> candidates)
        {
            if (candidates.IsEmpty || !repo.HasSingletonManaged<INavmeshProvider>()) return 0;
            var los = EqsTerrainSight.Sight(repo, null);
            if (los == null) return 0;                                                        // sight unknown ⇒ no cover can be judged
            if (!EqsContext.AnchorPosition(repo, observer, sensor, threatSlot, out var threat)) return 0;   // cover is FROM something
            var navmesh = repo.GetSingletonManaged<INavmeshProvider>()!;
            var mount = Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.DefaultMount;
            var eye = threat + new Vector3(0f, 0f, mount.Standing);

            Span<Vector3> lattice = stackalloc Vector3[LatticePoints];
            int n = navmesh.SampleNavmeshPoints(center, sensor.SearchRadius, lattice, EqsContext.SelfLayer(repo, observer, sensor));
            Span<byte> hidden = stackalloc byte[LatticePoints];   // 0 seen · 1 crouch hidden · 2 only prone hidden
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                var p = lattice[i];
                if (!los.HasLineOfSight(eye, p + new Vector3(0f, 0f, mount.Crouched))) hidden[i] = 1;
                else if (!los.HasLineOfSight(eye, p + new Vector3(0f, 0f, mount.Prone))) hidden[i] = 2;
                else { hidden[i] = 0; continue; }
                total++;
            }

            int take = Math.Min(total, candidates.Length), chosen = 0, at = 0;
            for (int i = 0; i < n && chosen < take; i++)
            {
                if (hidden[i] == 0) continue;
                if (at++ != (int)((long)chosen * total / take)) continue;   // even stride over the hidden set (⛔ not the first N: a lattice runs south → north)
                var p = lattice[i];
                bool crouch = hidden[i] == 1;
                candidates[chosen++] = new EqsResult
                {
                    EntityId = 0, PositionX = p.X, PositionY = p.Y, PositionZ = p.Z,
                    Score = crouch ? CrouchQuality : CrouchQuality * 0.5f,
                    Stance = EqsResult.EncodeStance(crouch ? Fdp.Toolkit.Tkb.Domain.StanceId.Crouched : Fdp.Toolkit.Tkb.Domain.StanceId.Prone),
                    Kind = EqsResult.EncodeKind(CoverKind.Cover),
                    Flags = FlagOuterCover, FlagsMeaningful = FlagOuterCover,
                };
            }
            return chosen;
        }
    }
}
