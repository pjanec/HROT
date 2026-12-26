using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Terrain.Tests;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation.Recast
{
    /// <summary>⭐ <c>CE-5134</c> — what versions a navmesh bake stamp: its inputs and <see cref="RecastNavmeshBaker.BakeFormat"/>, never the build.</summary>
    public sealed class NavBakeStampTests
    {
        private const int PinnedBakeFormat = 2;
        private const string PinnedStampKey = "1837da92a0fc04178fccaa806845719bdbd907f86cc90fcd836cc52df8b83919";
        private const string PinnedTiles = "11fb894b555e4708d0f0ae677bd734d1cbfa929316ba61945572067febf7010f";

        private static TerrainWorld Read(OverlayFixture f)
            => TerrainFolderWorld.ReadWorld(f.Definition, TerrainFolderWorld.ReadDefinition(f.Definition), "base-t")!;

        /// <summary>The same inputs give the same key on every build (pinned here, so it holds across rebuilds). 🔴 Red-proof: an assembly's <c>ModuleVersionId</c> in <c>KeyFor</c> ⇒ the key differs.</summary>
        [Fact]
        public void CE5134_TheStampKey_IsOfTheInputsAndTheFormat_NotOfTheBuild()
        {
            using var f = new OverlayFixture();
            var key = NavBakeStamp.KeyFor(new RecastNavmeshFactory(), Read(f));
            Assert.True(PinnedBakeFormat == RecastNavmeshBaker.BakeFormat && PinnedStampKey == key,
                $"the stamp key of the pinned world changed (format {RecastNavmeshBaker.BakeFormat}, key {key}): if a key input was meant to change, update the pins here.");
        }

        /// <summary>
        /// A stamped load gathers nothing, so the format number is all that says the gather or the bake now produce something else. 🔴 This failing with the format unchanged means
        /// existing stamps would serve stale tiles: bump <see cref="RecastNavmeshBaker.BakeFormat"/>, then update the pins.
        /// </summary>
        [Fact]
        public void CE5134_TheGatheredTiles_ChangeOnlyWithTheBakeFormat()
        {
            using var f = new OverlayFixture();
            var built = new RecastNavmeshFactory { TileCache = new NavTileCache(null), IgnoreStamp = true }.BuildWithKeys(Read(f), null);   // ⚠ keys carry content hashes only with a cache
            var lines = built.Keys.OrderBy(k => (int)k.Key.Layer).ThenBy(k => k.Key.Ax).ThenBy(k => k.Key.Az)
                .Select(k => $"{(int)k.Key.Layer} {k.Key.Ax} {k.Key.Az} {k.Value.Hash}");
            Assert.Contains(built.Keys, k => k.Value.Hash != RecastNavmeshBaker.EmptyLayerHash);   // the pin is of real tiles
            var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines)))).ToLowerInvariant();
            Assert.True(PinnedBakeFormat == RecastNavmeshBaker.BakeFormat && PinnedTiles == digest,
                $"the pinned world's tiles changed (format {RecastNavmeshBaker.BakeFormat}, digest {digest}, {built.Keys.Count} tiles): bump RecastNavmeshBaker.BakeFormat, then update the pins here.");
        }
    }
}
