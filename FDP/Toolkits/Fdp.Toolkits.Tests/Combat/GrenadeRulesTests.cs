using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.World;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>The friend check every thrower shares (<see cref="GrenadeRules.Hurts"/>) — measured against a real trench's earth.</summary>
    public class GrenadeRulesTests
    {
        private static readonly WarheadDto Frag = new() { Kind = WarheadKind.Fragmentation, ExplosiveKg = 0.2f, FragmentRadiusM = 30f, FragmentCount = 800f,
                                                          FragmentHitDamage = 5f, FragmentWoundDamage = 20f, FragmentPenetrationMm = 3.5f };

        /// <summary>A flat world with a 1 m trench (the <c>ditch</c> preset: a V and its boards) from (−20, 0) to a 90° bend at the origin and north to (0, 20).</summary>
        private static TerrainWorldQuery BentTrench()
        {
            int n = 161;
            var baseW = new TerrainWorld { Name = "b", BoundsMin = new Vector2(-80f), BoundsMax = new Vector2(80f), Height = new TerrainHeightGrid(new Vector2(-80f), 1f, n, n, new float[n * n]) };
            var line = new[] { new Vector2(-20f, 0f), Vector2.Zero, new Vector2(0f, 20f) };
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "t", "ditch", 0f, 0f, 3, line[0], line, baseW, new TerrainAssets(), Array.Empty<string?>());
            var doc = new System.Text.Json.Nodes.JsonObject { ["type"] = "FeatureCollection",
                ["features"] = new System.Text.Json.Nodes.JsonArray(parts.Select(f => (System.Text.Json.Nodes.JsonNode)f.DeepClone()).ToArray()) };
            return new TerrainWorldQuery(TerrainWorldMerge.Merge(baseW, TerrainWorldParser.Parse(doc.ToJsonString(), "overlay")));
        }

        /// <summary>A friend <paramref name="d"/> m down one leg on the boards, the burst <paramref name="d"/> m round the bend (0.3 m up) — and the same pair in the open, 40 m north.</summary>
        private static (bool Trench, bool Open) RoundTheBend(TerrainWorldQuery q, WarheadDto w, float d)
        {
            var scratch = new List<TraceCrossing>();
            var friend = new Vector3(-d, 0f, q.SurfaceZ(-d, 0f, 0.5f));
            var burst = new Vector3(0f, d, q.SurfaceZ(0f, d, 0.5f) + 0.3f);
            bool trench = GrenadeRules.Hurts(q, w, burst, friend, scratch);
            bool open = GrenadeRules.Hurts(q, w, new Vector3(0f, 40f + d, 0.3f), new Vector3(-d, 40f, 0f), scratch);
            return (trench, open);
        }

        /// <summary>
        /// ⭐ <c>CE-13042</c> (Trench Fighting §12 stage 1, review R-4) — a FRAGMENTATION grenade thrown round a trench's bend does not hurt the file 2–3 m behind
        /// the bend: the earth stops its fragments (the trace's ground crossing). The same distance in the open hurts — else this proves nothing.
        /// 📐 Measured: this held BEFORE CE-13042 too — the review's "every corner grenade is vetoed" was true of the STUN path only (next rail).
        /// </summary>
        [Theory]
        [InlineData(2f)]
        [InlineData(3f)]
        public void CE13042_AFragGrenadeRoundATrenchBend_SparesTheFileBehindIt(float d)
        {
            var (trench, open) = RoundTheBend(BentTrench(), Frag, d);
            Assert.True(open, $"{d} m in the open is inside the burst — else this proves nothing");
            Assert.False(trench, $"{d} m round the bend: the earth should stop the fragments");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13042</c> — the STUN prediction counts the terrain SHADOW the burst applies (<c>AreaEffectSystem</c>: EffectSeconds × fall-off × barrier × shadow):
        /// a short stun 2 m round the bend is under <see cref="GrenadeRules.FriendStunSeconds"/> once the earth shades him (shadow 0.55 measured), over it in the open.
        /// 🔴 Red-proof: the shadow left out of <c>Hurts</c> (as before) ⇒ predicted stunned round the bend ⇒ red.
        /// </summary>
        [Fact]
        public void CE13042_AStunRoundATrenchBend_CountsTheEarthsShadow_AsTheBurstDoes()
        {
            var stun = new WarheadDto { Kind = WarheadKind.Stun, ExplosiveKg = 0.05f, BlastLethalRadiusM = 0.5f, BlastInjuryRadiusM = 5f, EffectSeconds = 1.5f };
            var (trench, open) = RoundTheBend(BentTrench(), stun, 2f);
            Assert.True(open, "2 m in the open is stunned for longer than the line — else this proves nothing");
            Assert.False(trench, "2 m round the bend: the earth's shadow takes the stun under the line");
        }
    }
}
