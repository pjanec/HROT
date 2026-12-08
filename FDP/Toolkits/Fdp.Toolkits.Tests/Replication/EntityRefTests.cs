using System.Collections.Generic;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Tests.Replication
{
    /// <summary>
    /// ⭐ <c>DESIGN_Entity_Reference.md</c> — the <see cref="EntityRef"/> type: its JSON form (D1), its resolve (D2) and the
    /// one remap plan's two appliers over lists and nested values (D3).
    /// </summary>
    public sealed class EntityRefTests
    {
        private static readonly Dictionary<int, int> Map = new() { [1006] = 1001, [7] = 70, [8] = 80 };

        // ── D1: JSON is the bare number ──────────────────────────────────────────────────────────────────────────

        private sealed class Holder { public EntityRef Target { get; set; } }

        [Theory]
        [InlineData("{\"Target\":1001}", 1001)]
        [InlineData("{\"Target\":null}", 0)]
        [InlineData("{\"Target\":\"1001\"}", 1001)]
        [InlineData("{\"Target\":{\"NetworkId\":1001}}", 1001)]
        [InlineData("{}", 0)]
        public void D1_ReadsEveryForm(string json, long expected)
            => Assert.Equal(expected, JsonSerializer.Deserialize<Holder>(json)!.Target.NetworkId);

        /// <summary>⭐ A file written when the field was a <c>long</c> loads unchanged, and saving writes the same number back.</summary>
        [Fact]
        public void D1_WritesTheBareNumber_SoALongFieldsFileRoundTrips()
            => Assert.Equal("{\"Target\":1001}", JsonSerializer.Serialize(new Holder { Target = new EntityRef(1001) }));

        // ── D2: resolve through the one stale-checked resolver ───────────────────────────────────────────────────

        [Fact]
        public void D2_ResolvesToTheEntityCarryingThatNetworkId_AndOfIsTheInverse()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<NetworkIdentity>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new NetworkIdentity(1001));

            Assert.Equal(e, new EntityRef(1001).Resolve(repo));
            Assert.True(new EntityRef(1002).Resolve(repo).IsNull);
            Assert.True(EntityRef.None.Resolve(repo).IsNull);
            Assert.Equal(new EntityRef(1001), EntityRef.Of(repo, e));
        }

        // ── D3: the object applier (the scenario genesis intents' shapes) ────────────────────────────────────────

        private struct Entry { public EntityRef NetworkId; public float Score; }

        private sealed class IntentShape
        {
            public EntityRef Single { get; set; }
            public List<EntityRef> Many { get; set; } = new();
            public List<Entry> Entries { get; set; } = new();
            public Entry Inline { get; set; }
            public long NotARef { get; set; }
        }

        /// <summary>
        /// ⭐⭐ One plan rewrites a reference, a list of them, a list of STRUCTS holding them and a nested struct — in place —
        /// and never touches a bare <c>long</c>. 🔴 These are the six <c>Initial*Intent</c> shapes the extractor hand-coded.
        /// </summary>
        [Fact]
        public void D3_RemapObject_ReachesEveryShape_AndOnlyReferences()
        {
            var o = new IntentShape
            {
                Single  = new EntityRef(1006),
                Many    = { new EntityRef(7), new EntityRef(9) },
                Entries = { new Entry { NetworkId = new EntityRef(8), Score = 0.5f } },
                Inline  = new Entry { NetworkId = new EntityRef(7) },
                NotARef = 1006,
            };

            Assert.True(EntityRefRemap.RemapObject(o, Map));

            Assert.Equal(1001, o.Single.NetworkId);
            Assert.Equal(new int[] { 70, 9 }, o.Many.ConvertAll(r => r.NetworkId));
            Assert.Equal(80, o.Entries[0].NetworkId.NetworkId);
            Assert.Equal(0.5f, o.Entries[0].Score);
            Assert.Equal(70, o.Inline.NetworkId.NetworkId);
            Assert.Equal(1006, o.NotARef);
        }

        [Fact]
        public void D3_RemapObject_NothingToRewrite_ReportsNoChange()
            => Assert.False(EntityRefRemap.RemapObject(new IntentShape { Single = new EntityRef(5) }, Map));

        /// <summary>⭐ The JSON applier reaches arrays of references and arrays of objects too; other bytes stay as authored.</summary>
        [Fact]
        public void D3_RemapJson_ReachesArrays()
        {
            const string json = "{\"Many\":[7,9],\"Entries\":[{\"NetworkId\":8,\"Score\":0.50}],\"NotARef\":1006}";
            string? result = EntityRefRemap.CompileJson(typeof(IntentShape))(json, Map);
            Assert.Equal("{\"Many\":[70,9],\"Entries\":[{\"NetworkId\":80,\"Score\":0.50}],\"NotARef\":1006}", result);
        }

        // ── CE-4856: a read-only collection INTERFACE member (an immutable record's IReadOnlyList) is a sequence too ──────────────

        private struct Stop { public float Speed; public EntityLink Hold; }

        private sealed record Route
        {
            public IReadOnlyList<Stop> Stops { get; init; } = System.Array.Empty<Stop>();
            public IReadOnlyList<EntityRef> Escorts { get; init; } = System.Array.Empty<EntityRef>();
            public IEnumerable<EntityRef> Lazy { get; init; } = System.Array.Empty<EntityRef>();
        }

        /// <summary>⭐ <c>CE-4856</c> — <c>RoutePlan.Waypoints</c> is an <c>IReadOnlyList&lt;RouteWaypoint&gt;</c>: the plan did not enter it, so a pasted route's <c>HoldUnit</c> kept the SOURCE scenario's id.
        /// 🔴 Red-proof: <c>ElementType</c> not accepting the read-only interfaces ⇒ the plan is empty ⇒ red. The shared list is never written in place (a copy is stored back).</summary>
        [Fact]
        public void CE4856_ReadOnlyCollectionMembers_AreWalked_ObjectAndJson_WithoutWritingTheSharedList()
        {
            Assert.True(EntityRefRemap.HoldsRefs(typeof(Route)));
            var paths = EntityRefRemap.LeafPaths(typeof(Route));
            Assert.Contains("Stops[].Hold:EntityLink", paths);
            Assert.Contains("Escorts[]:EntityRef", paths);
            Assert.Contains("Lazy[]:EntityRef", paths);

            var stops = new List<Stop> { new() { Speed = 3, Hold = new EntityLink(new EntityRef(7)) }, new() { Speed = 4 } };
            var o = new Route { Stops = stops, Escorts = new List<EntityRef> { new(8), new(9) }, Lazy = new[] { new EntityRef(7) } };
            Assert.True(EntityRefRemap.RemapObject(o, Map));
            Assert.Equal(70, o.Stops[0].Hold.Ref.NetworkId);
            Assert.Equal(3f, o.Stops[0].Speed);
            Assert.Equal(new[] { 80, 9 }, new[] { o.Escorts[0].NetworkId, o.Escorts[1].NetworkId });
            Assert.Equal(70, System.Linq.Enumerable.Single(o.Lazy).NetworkId);
            Assert.Equal(7, stops[0].Hold.Ref.NetworkId);   // the list the record was built from is untouched: a NEW list went back

            const string json = "{\"Stops\":[{\"Speed\":3,\"Hold\":7}],\"Escorts\":[8]}";
            var outJson = EntityRefRemap.CompileJson(typeof(Route))(json, Map)!;
            var n = System.Text.Json.Nodes.JsonNode.Parse(outJson)!;
            Assert.Equal(70, (int)n["Stops"]![0]!["Hold"]!);
            Assert.Equal(80, (int)n["Escorts"]![0]!);
        }
    }
}
