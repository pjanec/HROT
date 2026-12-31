using System;
using System.IO;
using System.Numerics;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.World;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐ <c>WL-4</c> L-1 (📄 docs/DESIGN_Weapon_Layers.md §5f) — a throw whose low arc the terrain would stop is lobbed. Measured on
    /// <c>bt-range</c>'s 1.2 m sandbags (145–153, y 40): a crouched thrower 15 m south of a man crouched 2.5 m behind them.
    /// 🔴 Red before: every hand throw flew the low arc and burst against the wall's face.
    /// </summary>
    public sealed class ThrowArcTests
    {
        private const float M67Speed = 15f;

        private static IWorldQuery BtRange()
        {
            var folder = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var w = TerrainWorldParser.Parse(File.ReadAllText(Path.Combine(folder, "bt-range.world.geojson")), "bt-range",
                TerrainAssets.ForFolder(folder));
            return new TerrainWorldQuery(w, DoorStates.Authored(w));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2637</c> — a throw from a trench's boards ROUND ITS BEND clears the bank or is refused; it never flies through the earth. The ditch
        /// runs (0,0) → a bend at (7.5,−5) → (7.5,−15), the ground at 2 m: the thrower stands on the boards 2–7 m short of the bend, the aim 3 m down the
        /// other leg. 📐 front-trench-junction: <see cref="ThrowArc.Clears"/> walked only <see cref="TerrainPenetration.Carry"/> (obstacles), so the low arc
        /// was judged clear, flew through the bank and burst on the earth at the bend's inside, 4 m short and within 5 m of the file. The flight walked
        /// here by the rules it flies by (Carry, then <c>GroundEntry</c>) must come down in the branch, near the aim. 🔴 Red-proof: the ground check
        /// removed ⇒ the low arc is chosen and comes down on the bank.
        /// </summary>
        [Fact]
        public void CE2637_AThrowRoundATrenchBend_ClearsTheBank_NeverFliesThroughIt()
        {
            var assets = TerrainAssets.ForFolder(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "solid-yard"));
            int n = 201; var h = new float[n * n]; Array.Fill(h, 2f);
            var flat = new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, h) };
            var trench = FeatureExpander.OfKind(TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, new Vector2(0, 0), new[] { new Vector2(0, 0), new Vector2(7.5f, -5), new Vector2(7.5f, -15) }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, System.Linq.Enumerable.ToList(trench)).ToJsonString();
            var ov = TerrainWorldParser.Parse(doc, flat.Name, assets, flat); ov.AttachOverlayJson(doc);
            var world = TerrainWorldMerge.Merge(flat, ov);
            IWorldQuery q = new TerrainWorldQuery(world, DoorStates.Authored(world));
            var to = new Vector3(7.5f, -8f, FightingPositions.BoardZ(world, new Vector2(7.5f, -8f)) + 0.3f);
            int thrown = 0;
            foreach (var f2 in new[] { new Vector2(1.8f, -1.2f), new Vector2(1.2f, -0.8f), new Vector2(3.3f, -2.2f) })
            {
                var from = new Vector3(f2, FightingPositions.BoardZ(world, f2) + 1.7f);
                var low = FireProcessingSystem.ArcLaunch(from, to, M67Speed, high: false);
                Assert.False(ThrowArc.Clears(q, from, to, low, 0f), $"premise, from {from}: the low arc runs into the bank");
                if (!ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out var v, 4.7f)) continue;   // refused (Masked): no grenade on the bank
                thrown++;
                var at = from; var vel = v; const float dt = 0.005f; var down = at;
                for (int i = 0; i < 4000; i++)
                {
                    var next = at + vel * dt; vel.Z -= CombatConstants.Gravity * dt;
                    float dmg = 1f, pen = 0f;
                    if (TerrainPenetration.Carry(q, at, next, ref dmg, ref pen, out float st)) { down = Vector3.Lerp(at, next, st); break; }
                    if (q.GroundEntry(at, next, out float gt)) { down = Vector3.Lerp(at, next, gt); break; }
                    at = next; down = at;
                }
                Assert.True(Vector2.Distance(new Vector2(down.X, down.Y), new Vector2(to.X, to.Y)) < 1.5f, $"from {from}: it comes down in the branch near the aim {to}, not at {down}");
                Assert.True(down.Z < 1.5f, $"from {from}: down IN the trench (the ground is 2 m), not on the bank: {down}");
            }
            Assert.True(thrown > 0, "a lob round the bend exists from these points: the bombing goes on");
        }

        [Fact]
        public void WL4_L1_ALowThrowIntoTheSandbags_IsLobbed_AndTheLobClearsThem()
        {
            var q = BtRange();
            var from = new Vector3(149f, 27.5f, 1.1f);   // crouched, 15 m from the man
            var to   = new Vector3(149f, 42.5f, 0f);     // 2.5 m behind the wall
            var low  = FireProcessingSystem.ArcLaunch(from, to, M67Speed, high: false);
            Assert.False(ThrowArc.Clears(q, from, to, low, 0f), "premise: the low arc hits the 1.2 m sandbags");

            var v = ThrowArc.Launch(q, from, to, M67Speed, 0f);
            Assert.True(v.Z > low.Z + 1f, "the throw is lobbed (a steeper launch)");
            Assert.True(ThrowArc.Clears(q, from, to, v, 0f), "the lob passes over the sandbags");
        }

        [Fact]
        public void WL4_L1_AnOpenThrow_KeepsTheLowArc()
        {
            var q = BtRange();
            var from = new Vector3(175f, 27.5f, 1.1f);   // east of every wall on the range
            var to   = new Vector3(175f, 42.5f, 0f);
            var low  = FireProcessingSystem.ArcLaunch(from, to, M67Speed, high: false);
            Assert.True(ThrowArc.Clears(q, from, to, low, 0f));
            Assert.Equal(low, ThrowArc.Launch(q, from, to, M67Speed, 0f));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3296</c> — a SHORT throw over cover is TOSSED, not lobbed at full speed: 1.5 m in front of the 1.2 m sandbags, 2.5 m
        /// behind them, the low arc hits the bags; the throw clears them on the softest toss — its apex under 3 m and its flight inside a
        /// 1.5 s fuze — where the full-speed lob climbs ~11 m and flies ~3 s (behaviors' note: a stun grenade burst 12 m up).
        /// ✅ Red-proof: the toss search removed (the full-speed lob) ⇒ apex and flight red.
        /// </summary>
        [Fact]
        public void CE3296_AShortThrowOverCover_IsASoftToss_NotAFullSpeedLob()
        {
            var q = BtRange();
            var from = new Vector3(149f, 38.5f, 1.1f);   // crouched, 1.5 m south of the bags
            var to   = new Vector3(149f, 42.5f, 0f);     // 2.5 m behind them
            Assert.False(ThrowArc.Clears(q, from, to, FireProcessingSystem.ArcLaunch(from, to, M67Speed, high: false), 0f),
                "premise: the low arc hits the 1.2 m sandbags");

            Assert.True(ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out var v));
            Assert.True(ThrowArc.Clears(q, from, to, v, 0f));
            float apex = from.Z + v.Z * v.Z / (2f * CombatConstants.Gravity);
            float flight = 4f / new Vector2(v.X, v.Y).Length();
            Assert.True(apex < 3f, $"a toss, not a lob: apex {apex:F1} m");
            Assert.True(flight < 1.5f, $"inside a stun grenade's fuze: {flight:F2} s");
            Assert.True(v.Length() < M67Speed, $"softer than the full throw: {v.Length():F1} m/s");
        }

        /// <summary>
        /// ⭐ <c>CE-3296</c> — a throw nothing clears says so: from outside closed House A to a point inside it (walls, roof) every toss and
        /// the lob are stopped ⇒ false — the muscle refuses such a throw (<c>Masked</c>) instead of bursting it on the wall at the thrower's
        /// feet (behaviors' note: an M67 on the jamb, 143 to the thrower).
        /// </summary>
        [Fact]
        public void CE3296_AThrowNothingClears_IsReportedSo()
        {
            var q = BtRange();
            var from = new Vector3(105f, 98.5f, 1.6f);   // 1.5 m outside House A's south wall
            var to   = new Vector3(105f, 104f, 0.1f);    // inside, behind closed doors
            Assert.False(ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out _));
        }

        /// <summary>
        /// ⭐ <c>CE-3296</c> — a TIME-fused round never takes an arc that outlasts its fuze: whatever clears within a limit flies within it,
        /// and a limit nothing can meet (15 m in 0.8 s needs more than the throw's 15 m/s) reports the throw unclear — the muscle refuses
        /// it. 📌 Live, behaviors' check: a stun grenade lobbed at full speed burst 12 m up. ✅ Red-proof: the limit ignored ⇒ the 0.8 s
        /// case returns a clearing toss ⇒ red.
        /// </summary>
        [Fact]
        public void CE3296_ATimeFusedRound_NeverTakesAnArcThatOutlastsItsFuze()
        {
            var q = BtRange();
            var from = new Vector3(149f, 27.5f, 1.1f);
            var to   = new Vector3(149f, 42.5f, 0f);
            foreach (float limit in new[] { 1.2f, 1.45f, 2f, 3f })
                if (ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out var v, maxFlightSeconds: limit))
                    Assert.True(15f / new Vector2(v.X, v.Y).Length() <= limit + 1e-3f, $"within a {limit} s fuze");
            Assert.False(ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out _, maxFlightSeconds: 0.8f));
            Assert.True(ThrowArc.TryLaunch(q, from, to, M67Speed, 0f, out _));
        }

        [Fact]
        public void WL4_L1_ALauncherKeepsItsHighArc_AndNoTerrainKeepsTheLowThrow()
        {
            var from = new Vector3(0f, 0f, 1.7f); var to = new Vector3(20f, 0f, 0f);
            Assert.Equal(FireProcessingSystem.ArcLaunch(from, to, 60f, high: true), ThrowArc.Launch(null, from, to, 60f, 0f));
            Assert.Equal(FireProcessingSystem.ArcLaunch(from, to, M67Speed, high: false), ThrowArc.Launch(null, from, to, M67Speed, 0f));
        }
    }
}
