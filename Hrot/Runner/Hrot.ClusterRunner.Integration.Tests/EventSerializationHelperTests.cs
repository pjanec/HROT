using System.Collections.Generic;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics;
using Fdp.Toolkit.NetworkSpawning.Events;
using Xunit;

namespace Hrot.ClusterRunner.Integration.Tests;

/// <summary>
/// ADA-BATCH-02 corrective C1 — EventSerializationHelper verification.
///
/// Proves the inspector-grade DTO path produces readable JSON for the three
/// failure-prone shapes called out in ADA-P0-T03:
///   - a boxed component in <see cref="SpawnEntityCommand.InitialComponents"/>
///     (boxed <c>List&lt;object&gt;</c>), with a readable name;
///   - a struct field backed by a fixed buffer (FixedString) → readable string,
///     not raw bytes;
///   - the no-resolver path (entity-ref resolution stays deferred per ADA-01-D01).
/// </summary>
public sealed class EventSerializationHelperTests
{
    private sealed class Link { public string Name = ""; public Link? Next; public Link? Other; public System.Type? Kind; }

    /// <summary>⭐ <c>CE-13443</c> — an object reached twice side by side is SHARED: written twice. One that contains itself is a cycle: cut. A chain deeper than the JSON
    /// writer takes is cut too, and a <c>Type</c> is its name. 🔴 Before: everything ever written counted as "circular".</summary>
    [Fact]
    public void CE13443_ASharedObject_IsWrittenTwice_ACycleIsCut()
    {
        var clips = new Link { Name = "clips", Kind = typeof(string) };
        var door = new Link { Name = "door", Next = clips, Other = clips };
        string json = EventSerializationHelper.SerializeToJson(door);
        Assert.DoesNotContain("circular", json);
        using (var doc = JsonDocument.Parse(json))
            Assert.Equal(("clips", "clips", "System.String"), (doc.RootElement.GetProperty("Next").GetProperty("Name").GetString(),
                doc.RootElement.GetProperty("Other").GetProperty("Name").GetString(), doc.RootElement.GetProperty("Other").GetProperty("Kind").GetString()));

        clips.Next = door;   // now a real cycle
        using (var doc = JsonDocument.Parse(EventSerializationHelper.SerializeToJson(door)))
            Assert.Equal("<<circular reference>>", doc.RootElement.GetProperty("Next").GetProperty("Next").GetString());

        var chain = new Link { Name = "0" };
        for (int i = 1; i < 200; i++) chain = new Link { Name = "n", Next = chain };
        Assert.Contains("<<too deep>>", EventSerializationHelper.SerializeToJson(chain));
    }

    /// <summary>
    /// A SpawnEntityCommand carrying a boxed EntityInfo in InitialComponents must
    /// serialize with the EntityInfo.Name (a FixedString64) readable as a string.
    /// </summary>
    [Fact]
    public void SerializeToJson_BoxedComponentInList_NameIsReadable()
    {
        var cmd = new SpawnEntityCommand
        {
            TkbType           = (Fdp.Core.TkbTypeId)(1L),
            NetworkId         = 42,
            InitialComponents = new List<object>
            {
                new EntityInfo { Name = new FixedString64("Alpha") },
            },
        };

        var json = EventSerializationHelper.SerializeToJson(cmd);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // The boxed component list is present and the name is the readable string.
        Assert.True(root.TryGetProperty("InitialComponents", out var comps));
        Assert.Equal(JsonValueKind.Array, comps.ValueKind);

        var entityInfo = comps[0];
        Assert.True(entityInfo.TryGetProperty("Name", out var name));
        Assert.Equal(JsonValueKind.String, name.ValueKind);
        Assert.Equal("Alpha", name.GetString());

        // And the readable name appears verbatim in the JSON text (not as a byte array).
        Assert.Contains("Alpha", json);
    }

    /// <summary>
    /// A struct event whose field is a FixedString (fixed byte buffer) must serialize
    /// to a readable DTO string, not a raw list of 64 byte values.
    /// </summary>
    [Fact]
    public void SerializeToJson_FixedBufferField_ReadableNotRawBytes()
    {
        var info = new EntityInfo { Name = new FixedString64("Bravo") };

        var json = EventSerializationHelper.SerializeToJson(info);

        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("Name", out var name));
        Assert.Equal(JsonValueKind.String, name.ValueKind);
        Assert.Equal("Bravo", name.GetString());

        // Defensive: the raw-byte rendering would have produced a JSON array under Name.
        Assert.NotEqual(JsonValueKind.Array, name.ValueKind);
    }

    /// <summary>
    /// The no-resolver path is callable off-thread and never throws (entity-ref
    /// resolution to networkId remains deferred per ADA-01-D01).
    /// </summary>
    [Fact]
    public void SerializeToJson_NoResolver_DoesNotThrow_AndProducesJson()
    {
        var cmd = new SpawnEntityCommand { TkbType = (Fdp.Core.TkbTypeId)(7L), NetworkId = 99 };

        // resolver omitted (no-resolver path)
        var json = EventSerializationHelper.SerializeToJson(cmd);

        Assert.False(string.IsNullOrWhiteSpace(json));
        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("TkbType", out var tkb));
        Assert.Equal(7L, tkb.GetInt64());
        Assert.True(doc.RootElement.TryGetProperty("NetworkId", out var nid));
        Assert.Equal(99L, nid.GetInt64());
    }

    // ── CE-476: an [InlineArray] whose element the marshaller cannot size ───────────────────
    private enum Lane : byte { None, Left, Right }

    [System.Runtime.CompilerServices.InlineArray(3)]
    private struct LaneBuffer { private Lane _e0; }

    private struct WithLanes { public int Count; public LaneBuffer Items; }

    /// <summary>
    /// 🔴 Measured on <c>--mode all</c>: the blueprint commander's root block carries an <c>[InlineArray]</c> of an ENUM
    /// (<c>HillAttackSlot</c>); the mapper sized elements with <c>Marshal.SizeOf</c>, which throws for any enum type, so every
    /// <c>GET /entities</c> on that node answered 500. ⭐ Each element must come back, exactly, as its name.
    /// </summary>
    [Fact]
    public void MapObject_InlineArrayOfAnEnum_ReadsEveryElementExactly()
    {
        var value = new WithLanes { Count = 3 };
        value.Items[0] = Lane.Left;
        value.Items[1] = Lane.None;
        value.Items[2] = Lane.Right;

        var mapped = Assert.IsType<Dictionary<string, object?>>(
            DtoDiagnosticMapper.MapObject(value, typeof(WithLanes), new HashSet<object>()));

        Assert.Equal(new object?[] { "Left", "None", "Right" }, Assert.IsType<List<object?>>(mapped["Items"]));
    }

    // ── CE-3144: a non-finite float leaves the graph as a sentinel string ───────────────────
    private struct WithTimes { public double LastSeenAt; public float Heat; public double Ok; }

    /// <summary>
    /// ⭐ <c>CE-3144</c> — a behaviour block holding <c>-Infinity</c> made every <c>GET /entities</c> on the brain node 500
    /// (the mapped graph reached <c>ToJsonString</c>). ⭐ Non-finite values map to the DebugApi sentinel strings and the graph
    /// serialises with stock options.
    /// </summary>
    [Fact]
    public void CE3144_MapObject_NonFiniteFloats_BecomeSentinelStrings_AndSerialise()
    {
        var value = new WithTimes { LastSeenAt = double.NegativeInfinity, Heat = float.NaN, Ok = 2.5 };
        var mapped = Assert.IsType<Dictionary<string, object?>>(
            DtoDiagnosticMapper.MapObject(value, typeof(WithTimes), new HashSet<object>()));

        Assert.Equal("-Infinity", mapped["LastSeenAt"]);
        Assert.Equal("NaN", mapped["Heat"]);
        Assert.Equal(2.5, mapped["Ok"]);
        var json = System.Text.Json.JsonSerializer.SerializeToNode(mapped)!.ToJsonString();
        Assert.Contains("\"-Infinity\"", json);
    }

    // ── CE-2030: a `fixed bool` buffer, read exactly ────────────────────────────────────────
    private unsafe struct WithFixedFlags { public int Count; public fixed bool Flags[3]; }

    /// <summary>
    /// ⭐ <c>CE-2030</c> — the fixed-buffer arm reads through the SAME exact reader as the [InlineArray] arm
    /// (<c>DtoDiagnosticMapper.ReadBufferElements</c>). 🔴 It marshalled the buffer: the marshaller widens a <c>bool</c> to a
    /// 4-byte BOOL, so the elements after the first were read from the padding of the first.
    /// </summary>
    [Fact]
    public unsafe void CE2030_MapObject_FixedBoolBuffer_ReadsEveryElementExactly()
    {
        var value = new WithFixedFlags { Count = 3 };
        value.Flags[0] = true;
        value.Flags[1] = false;
        value.Flags[2] = true;

        var mapped = Assert.IsType<Dictionary<string, object?>>(
            DtoDiagnosticMapper.MapObject(value, typeof(WithFixedFlags), new HashSet<object>()));

        Assert.Equal(new object?[] { true, false, true }, Assert.IsType<List<object?>>(mapped["Flags"]));
    }
}
