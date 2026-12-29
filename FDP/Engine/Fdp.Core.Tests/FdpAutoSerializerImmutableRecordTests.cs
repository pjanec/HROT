using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Fdp.Core.FlightRecorder;
using Xunit;

namespace Fdp.Tests
{
    /// <summary>
    /// ⭐ CE-4046 step 1 (coordinator handoff "Replay Recording Fixes" ①; docs/DESIGN_Replay_Census_H0.md §2) — the recorder's serializer
    /// round-trips the shapes an IMMUTABLE managed component takes: a record with <c>init</c> members, a positional record (no parameterless
    /// constructor), and read-only collection members (<c>IReadOnlyList</c>, <c>ImmutableArray</c>, <c>IReadOnlyDictionary</c>).
    /// 🔒 User, 2026-10-25: <i>"The managed components was meant to be csharp records"</i>.
    /// </summary>
    public class FdpAutoSerializerImmutableRecordTests
    {
        public sealed record InitRecord
        {
            public int Id { get; init; }
            public string? Name { get; init; }
            public double Speed { get; init; }
        }

        public sealed record PositionalRecord(int Id, string? Name, double Speed);

        public sealed record ReadOnlyListRecord
        {
            public int Id { get; init; }
            public IReadOnlyList<int> Numbers { get; init; } = System.Array.Empty<int>();
            public IReadOnlyList<string> Names { get; init; } = System.Array.Empty<string>();
        }

        public sealed record ImmutableArrayRecord
        {
            public ImmutableArray<float> Points { get; init; } = ImmutableArray<float>.Empty;
            public ImmutableArray<long> Ids { get; init; }
        }

        public sealed record ReadOnlyDictionaryRecord
        {
            public IReadOnlyDictionary<long, int> Owners { get; init; } = new Dictionary<long, int>();
        }

        public sealed record Inner(int A, float B);

        /// <summary>⭐ CE-4326 — nullable VALUE members (the shape of <c>VariantForms.Presence</c>).</summary>
        public sealed record NullableRecord
        {
            public double? Presence { get; init; }
            public int? Count { get; init; }
            public System.Guid? Owner { get; init; }
            public string? Name { get; init; }
        }

        public sealed record NestedRecord
        {
            public IReadOnlyList<Inner> Items { get; init; } = System.Array.Empty<Inner>();
            public Inner? One { get; init; }
        }

        private static T RoundTrip<T>(T value)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
                FdpAutoSerializer.Serialize(value, w);
            ms.Position = 0;
            using var r = new BinaryReader(ms);
            return FdpAutoSerializer.Deserialize<T>(r);
        }

        /// <summary>
        /// ⭐ CE-4326 — a nullable VALUE member round-trips, set and null. 🔴 Before the fix every <c>T?</c> came back null (the recursive struct case wrote
        /// Nullable's settable members — none): measured as <c>VariantForms.Presence</c> lost through a Preview's keyframe. Red-proof: drop the Nullable case ⇒ red.
        /// </summary>
        [Fact]
        public void ANullableValueMember_RoundTrips_SetAndNull()
        {
            var set = new NullableRecord { Presence = 0.5, Count = 3, Owner = System.Guid.NewGuid(), Name = "x" };
            Assert.Equal(set, RoundTrip(set));
            var none = new NullableRecord { Name = null };
            Assert.Equal(none, RoundTrip(none));
        }

        [Fact]
        public void AnInitOnlyRecord_RoundTrips()
        {
            var v = new InitRecord { Id = 7, Name = "Sentry", Speed = 2.5 };
            Assert.Equal(v, RoundTrip(v));
        }

        [Fact]
        public void APositionalRecord_RoundTrips_WithoutAParameterlessConstructor()
        {
            var v = new PositionalRecord(7, "Sentry", 2.5);
            Assert.Equal(v, RoundTrip(v));
        }

        [Fact]
        public void ReadOnlyListMembers_RoundTrip()
        {
            var v = new ReadOnlyListRecord { Id = 3, Numbers = new[] { 1, 2, 3 }, Names = new List<string> { "a", "b" } };
            var back = RoundTrip(v);
            Assert.Equal(3, back.Id);
            Assert.Equal(new[] { 1, 2, 3 }, back.Numbers);
            Assert.Equal(new[] { "a", "b" }, back.Names);
        }

        [Fact]
        public void ImmutableArrayMembers_RoundTrip_AndADefaultOneStaysDefault()
        {
            var v = new ImmutableArrayRecord { Points = ImmutableArray.Create(1f, 2f, 3f) };
            var back = RoundTrip(v);
            Assert.Equal(new[] { 1f, 2f, 3f }, back.Points.ToArray());
            Assert.True(back.Ids.IsDefault);
        }

        [Fact]
        public void ReadOnlyDictionaryMembers_RoundTrip()
        {
            var v = new ReadOnlyDictionaryRecord { Owners = new Dictionary<long, int> { [10] = 1, [11] = 2 } };
            var back = RoundTrip(v);
            Assert.Equal(2, back.Owners.Count);
            Assert.Equal(2, back.Owners[11]);
        }

        [Fact]
        public void NestedRecords_RoundTrip()
        {
            var v = new NestedRecord { Items = new[] { new Inner(1, 1.5f), new Inner(2, 2.5f) }, One = new Inner(9, 9f) };
            var back = RoundTrip(v);
            Assert.Equal(v.Items, back.Items);
            Assert.Equal(v.One, back.One);
        }

        public readonly struct ReadonlyLink
        {
            public readonly long Ref;
            public readonly string? Spec;
            public ReadonlyLink(long r, string? s) { Ref = r; Spec = s; }
        }

        public struct Waypoint { public float X; public ReadonlyLink Hold; }

        public sealed record RouteLike { public IReadOnlyList<Waypoint> Waypoints { get; init; } = System.Array.Empty<Waypoint>(); }

        /// <summary>
        /// ⭐ CE-4267 — the shape of <c>RoutePlan → RouteWaypoint → EntityLink</c> (a <c>readonly struct</c> with public readonly fields) round-trips.
        /// ⛔ Was: "Expression must be writeable" on the read — leaving a preview of a scenario with a held route killed the editor.
        /// </summary>
        [Fact]
        public void CE4267_AReadonlyStructInARecordsList_RoundTrips()
        {
            var v = new RouteLike { Waypoints = new[] { new Waypoint { X = 1, Hold = new ReadonlyLink(7, "Exact") }, new Waypoint { X = 2 } } };
            var back = RoundTrip(v);
            Assert.Equal(2, back.Waypoints.Count);
            Assert.Equal((1f, 7L, "Exact"), (back.Waypoints[0].X, back.Waypoints[0].Hold.Ref, back.Waypoints[0].Hold.Spec));
            Assert.Equal((2f, 0L, (string?)null), (back.Waypoints[1].X, back.Waypoints[1].Hold.Ref, back.Waypoints[1].Hold.Spec));
        }

        public sealed record SpecHolder { public Fdp.Core.RefSpec Exact { get; init; } public Fdp.Core.RefSpec Key { get; init; } public Fdp.Core.RefSpec None { get; init; } }

        /// <summary>⭐ <c>CE-6701</c> — a reference's GUID survives the managed serializer (a preview's exit, a replay): <c>RefSpec</c> overlays
        /// its GUID and its key, and the key read after the GUID wiped it. 🔴 Red-proof: drop <c>ReadRefSpec</c> ⇒ the Exact comes back empty.</summary>
        [Fact]
        public void CE6701_ARefSpec_KeepsItsGuid_ItsKey_AndNone()
        {
            var v = new SpecHolder { Exact = Fdp.Core.RefSpec.ByExact(System.Guid.Parse("2cc55e5d-1b1e-4b16-8bb4-fbda540ea890")), Key = Fdp.Core.RefSpec.ByKey("BlueHQ") };
            var back = RoundTrip(v);
            Assert.Equal((v.Exact.ToString(), "@BlueHQ", true), (back.Exact.ToString(), back.Key.ToString(), back.None.IsNone));
        }

        /// <summary>⭐ <c>CE-6701</c> — an OLDER recording wrote no text for a Key form: it reads as an empty key and the stream does not
        /// shift. 🔴 Red-proof: read the text for every Key form (no flag) ⇒ the sentinel is eaten.</summary>
        [Fact]
        public void CE6701_AnOlderRecordingsKeyRef_IsReadWithoutItsText_AndTheStreamDoesNotShift()
        {
            var old = new MemoryStream();
            using (var w = new BinaryWriter(old, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                w.Write((byte)0); w.Write(new byte[16]); w.Write((byte)Fdp.Core.RefForm.Key);   // Bound, Exact, Form: what the old writer wrote
                w.Write(0x1234567);
            }
            old.Position = 0;
            using var r = new BinaryReader(old);
            var spec = FdpAutoSerializer.Deserialize<Fdp.Core.RefSpec>(r);
            Assert.Equal((Fdp.Core.RefForm.Key, "", 0x1234567), (spec.Form, spec.KeyText, r.ReadInt32()));
        }

        [Fact]
        public void ARecord_IsClonedByReference()
        {
            var v = new ReadOnlyListRecord { Id = 1, Numbers = new[] { 1 } };
            Assert.Same(v, FdpAutoSerializer.DeepClone(v));
        }
    }
}
