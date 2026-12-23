using System.Text.Json.Nodes;
using Xunit.Abstractions;

namespace Hrot.SystemTests;

/// <summary>
/// ⭐⭐⭐ <b>A PREVIEW MUST LEAVE NO TRACE — the system-level rails.</b>
/// 📄 <c>docs/DESIGN_Deterministic_Network_Ids.md</c> §1 *(the requirement, in the user's words)* · §6 *(the rails)*.
///
/// <para>🔒 <b>User, `2026-08-23`:</b> <i>"the reset is still wanted feature in scenario preview — when we
/// finish the preview the world resets but not so the network id allocator — so next preview (without
/// restart of the app) does not start from same id as previous preview, but continues. Not desired; for
/// repeated runs of the same we would like to have same ids."</i></para>
///
/// <para>⭐ The requirement itself is asserted by <c>APreviewLeavesNoTraceTests</c> (<c>Fdp.Toolkits.Tests</c>; fixed by <c>HN-017</c>).
/// What lives here is what only the real editor can show.</para>
/// </summary>
[Trait("Category", "SystemSmoke")]
[Trait("Category", "SystemPreview")]
public sealed class PreviewLeavesNoTraceRails : SystemTestBase
{
    public PreviewLeavesNoTraceRails(EditorProcessFixture fixture, ITestOutputHelper output)
        : base(fixture, output) { }

    /// <summary>
    /// ⭐⭐ <b>A tkbType DISCOVERED from the running editor, never hard-coded.</b>
    /// <para>⚠⚠ 📐 Measured `2026-08-23`: <c>POST /entities/spawn</c> with a type that does not resolve
    /// answers <c>{"spawned":true, "reason":null}</c> and creates NOTHING — it publishes a
    /// <c>SpawnEntityCommand</c> on the bus and returns success unconditionally *(<c>HN-014</c>)*. ⇒ ⛔ a
    /// hard-coded type is indistinguishable from a broken spawn path, so the type comes from
    /// <c>GET /tkb/types</c>.</para>
    /// </summary>
    private async Task<long?> FirstSpawnableTkbTypeAsync()
    {
        var types = await Mcp.ListTkbTypesAsync();
        if (!types.Ok || types.Data is not JsonArray arr || arr.Count == 0)
        {
            Output.WriteLine($"GET /tkb/types gave nothing usable: {types.StatusCode} {types.Error}");
            return null;
        }
        var t = arr[0]!["tkbType"]!.GetValue<long>();
        Output.WriteLine($"using tkbType {t} ({arr[0]!["name"]}) of {arr.Count} available");
        return t;
    }

    // ⚠ HN-017's END-TO-END RAIL (two previews, ids read from GET /entities) IS NOT HERE YET. It was blocked by HN-015; that block
    //   is gone (CE-394), so it can be written. The requirement is asserted today in APreviewLeavesNoTraceTests (Fdp.Toolkits.Tests).

    /// <summary>
    /// ⭐⭐ <c>HN_015</c> (closed; <c>CE-394</c>) — <b>a runtime-spawned entity does not break <c>GET /entities</c>.</b>
    ///
    /// <para>📐 `2026-08-23`: after an <c>M1 Abrams</c> (tkbType 100) was spawned inside a running preview, the whole listing answered
    /// HTTP 500 (a non-finite float cannot be written as JSON). This rail began as a tripwire asserting that 500; it was inverted
    /// `2026-12-23`, when it measured 200. The API's dump options now carry the non-finite-safe converters
    /// (<c>DebugApiService.BuildDebugApiDumpOptions</c>).</para>
    /// </summary>
    [SystemSmokeFact]
    public async Task The_entity_listing_survives_a_runtime_spawn()
    {
        var tkbType = await FirstSpawnableTkbTypeAsync();
        Assert.True(tkbType.HasValue, "no TKB type is available, so no spawn can be attempted");

        (await Mcp.EnterPreviewIfNeededAsync(startPaused: false)).EnsureOk();
        (await Mcp.PlayAsync()).EnsureOk();
        await Task.Delay(300);

        // ⭐ The listing works BEFORE the spawn — so a failure is attributable to the spawn, not to the
        //   endpoint being broken generally. ⛔ Without this the rail would prove much less.
        int before = (await Mcp.ListEntitiesAsync()).EnsureOk().DataOrThrow().AsArray().Count;

        (await Mcp.SpawnEntityAsync(tkbType!.Value)).EnsureOk();
        await Task.Delay(600);

        var after = await Mcp.ListEntitiesAsync();
        Output.WriteLine($"after a runtime spawn, GET /entities → {after.StatusCode}: {after.Error}");

        // ⚠ The count: a spawn that creates nothing (HN-014 reports success anyway) would leave this rail with nothing to prove.
        int count = after.EnsureOk().DataOrThrow().AsArray().Count;
        Assert.True(count > before, $"the spawned entity is not listed: {before} before, {count} after");

        // ⭐ Leave the fixture usable for the cases that follow: exit the preview so the spawned entity is
        //   rewound away. ⚠ The collection shares one editor — a rail that poisons it fails its neighbours.
        (await Mcp.ExitPreviewAsync()).EnsureOk();
        await Mcp.StepAsync(2);
    }
}
