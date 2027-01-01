using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Fdp.Core;
using Hrot.Editor.Director;
using Hrot.UI.Common.Map3D.Director;

namespace Hrot.ClusterRunner;

/// <summary>
/// ⭐ RT-5 (R-4279, docs/DESIGN_Scenario_Regression.md §11.3) — the THIRD <see cref="IVerifyWorld"/>: a running cluster's node read over its debug
/// HTTP (the editor reads its own process — <c>EditorVerifyWorld</c>; the replay harness reads a recording). No repository: the condition book
/// judges every cue on the dumped components (<c>ConditionBook.StateHolds</c>, R-3094). One HTTP read per unit per sample, cached for the sample.
/// </summary>
internal sealed class ClusterVerifyWorld : IVerifyWorld, IShotWorld, IDisposable
{
    private readonly HttpClient _http;
    private List<(int Id, string Name)> _named = new();
    private readonly Dictionary<int, string> _taskNames = new();

    public ClusterVerifyWorld(int port)
    {
        // ⚠ the HOSTNAME: 127.0.0.1 404s every route (RUNBOOK_Cluster_Debugging_Over_Http §2)
        _http = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}"), Timeout = System.Threading.Timeout.InfiniteTimeSpan };   // ⭐ CE-5135 — bounded per call: a load's wait is the route's (LoadWait)
    }

    public EntityRepository? World => null;
    public IShotWorld Units => this;

    /// <summary>The <c>data</c> of a debug-API answer, or null (nothing listening yet, or <c>ok:false</c>).</summary>
    public JsonNode? Get(string path)
    {
        try
        {
            using var limit = new System.Threading.CancellationTokenSource(RequestTimeout);
            return Data(_http.GetStringAsync(path, limit.Token).GetAwaiter().GetResult());
        }
        catch (HttpRequestException) { return null; }
        catch (TaskCanceledException) { return null; }
        catch (System.Text.Json.JsonException) { return null; }   // ⭐ CE-3524 — an EMPTY or half-written answer (a node busy at that instant) is "nothing yet", never a throw: Post already read it so; Get threw JsonReaderException and, run inside a node's frame, killed the node
    }

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(60);

    public (JsonNode? Data, string? Error) Post(string path, JsonNode? body) => Post(path, body, RequestTimeout);

    public (JsonNode? Data, string? Error) Post(string path, JsonNode? body, TimeSpan timeout)
    {
        try
        {
            using var content = new StringContent(body?.ToJsonString() ?? "{}", Encoding.UTF8, "application/json");
            using var limit = new System.Threading.CancellationTokenSource(timeout);
            using var r = _http.PostAsync(path, content, limit.Token).GetAwaiter().GetResult();
            var text = r.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            var json = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
            if (json?["ok"]?.GetValue<bool>() == true) return (json["data"], null);
            return (null, json?["error"]?.ToString() ?? $"HTTP {(int)r.StatusCode}");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { return (null, e.Message); }
    }

    private static JsonNode? Data(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var json = JsonNode.Parse(text);
        return json?["ok"]?.GetValue<bool>() == true ? json["data"] : null;
    }

    /// <summary>Re-reads the cast (units inserted during the run — the checks' <c>later</c> — appear here).</summary>
    public void Refresh()
    {
        if (Get("/entities") is not JsonArray rows) return;
        var named = new List<(int, string)>();
        _at.Clear();
        foreach (var r in rows.OfType<JsonObject>())
        {
            var name = r["name"]?.ToString();
            int id = (int)(ConditionBook.Num(r["networkId"]) ?? 0);
            if (id != 0 && !string.IsNullOrEmpty(name)) named.Add((id, name));
            if (id != 0 && r["position"] is JsonArray { Count: >= 3 } p) _at[id] = new((float)(ConditionBook.Num(p[0]) ?? 0), (float)(ConditionBook.Num(p[1]) ?? 0), (float)(ConditionBook.Num(p[2]) ?? 0));
        }
        _named = named;
    }

    /// <summary>⭐ CE-19004 — every unit where it was in the last <c>/entities</c> answer: one frame for all.</summary>
    public System.Numerics.Vector3? PositionNow(int networkId) => _at.TryGetValue(networkId, out var at) ? at : null;
    private readonly Dictionary<int, System.Numerics.Vector3> _at = new();

    public IReadOnlyList<(int Id, string Name)> Named() { Refresh(); return _named; }

    /// <summary>⭐ CE-13151 — every unit of a TKB type, named or not. The list carries no type, so a unit not yet seen is read once and its type kept (a type never changes).</summary>
    public IReadOnlyList<int> OfType(long type)
    {
        var found = new List<int>();
        if (Get("/entities") is not JsonArray rows) return found;
        foreach (var r in rows.OfType<JsonObject>())
        {
            int id = (int)(ConditionBook.Num(r["networkId"]) ?? 0);
            if (id == 0) continue;
            if (!_typeOf.TryGetValue(id, out long of))
            {
                if (ConditionBook.Num((Get($"/entities/{id}")?["Components"] as JsonObject)?["TkbIdentity"]?["TkbType"]) is not { } t) continue;   // not whole yet: asked again next time
                _typeOf[id] = of = (long)t;
            }
            if (of == type) found.Add(id);
        }
        return found;
    }
    private readonly Dictionary<int, long> _typeOf = new();

    /// <summary>⭐ CE-13290 — the entity whose <c>RefKey</c> the dump carries: each unit is read once until found, its key kept (authored, it never changes).</summary>
    public int? KeyedUnit(string key)
    {
        if (_keyed.TryGetValue(key, out int found)) return found;
        if (Get("/entities") is not JsonArray rows) return null;
        foreach (var r in rows.OfType<JsonObject>())
        {
            int id = (int)(ConditionBook.Num(r["networkId"]) ?? 0);
            if (id == 0 || _keyRead.Contains(id)) continue;
            if (Get($"/entities/{id}")?["Components"] is not JsonObject comps) continue;   // not whole yet: asked again next time
            _keyRead.Add(id);
            if (comps["RefKey"]?["Value"]?.ToString() is { Length: > 0 } k) _keyed.TryAdd(k, id);
        }
        return _keyed.TryGetValue(key, out found) ? found : null;
    }
    private readonly Dictionary<string, int> _keyed = new(StringComparer.Ordinal);
    private readonly HashSet<int> _keyRead = new();

    /// <summary>Not carried over HTTP (an entity index is the node's own): a golden's <c>@index</c> reads <c>?</c> — this tier keeps no golden.</summary>
    public string? NameOfEntityIndex(int index) => null;

    public string? BehaviourName(int hash) => _taskNames.TryGetValue(hash, out var n) ? n : null;

    public JsonObject? Components(int networkId)
    {
        var comps = Get($"/entities/{networkId}")?["Components"] as JsonObject;
        // the dump carries the running behaviour's HASH and its start record's NAME: remember the pair (a task cue reads hash → name)
        if (comps?["BehaviorState"]?["ActiveBehaviorHash"] is { } h && comps["BehaviorStartRecord"]?["BehaviorName"]?.ToString() is { Length: > 0 } name
            && ConditionBook.Num(h) is { } hash && hash != 0)
            _taskNames[(int)hash] = name;
        if (comps != null) AddOwnerOnly(comps, networkId);
        return comps;
    }

    /// <summary>
    /// ⭐ CE-13137 (aero lane, cross-lane; measured on af-takeoff: the A-10 lifted off in the cluster and "F LIFT-OFF" still read nothing) — components that are never replicated and live only on the node that computes them
    /// (the Muscle). A row that reads one is answered through that node's perspective. Asked for ONLY when the scenario's checks name it (<see cref="OwnerOnly"/>), so no other scenario pays the extra reads.
    /// </summary>
    internal static readonly string[] OwnerOnlyComponents = { "RunwayLog" };

    /// <summary>The <see cref="OwnerOnlyComponents"/> this scenario's checks read.</summary>
    public IReadOnlyList<string> OwnerOnly { get; init; } = Array.Empty<string>();

    private void AddOwnerOnly(JsonObject comps, int networkId)
    {
        if (OwnerOnly.All(comps.ContainsKey) || !comps.ContainsKey("FlightState")) return;   // only a flyer has one
        foreach (var owner in OwnerPerspectives)
        {
            Post("/perspective", new JsonObject { ["name"] = owner });
            var there = Get($"/entities/{networkId}")?["Components"] as JsonObject;
            Post("/perspective", new JsonObject { ["name"] = "Scenario" });
            foreach (var name in OwnerOnly)
                if (!comps.ContainsKey(name) && there?[name] is { } found) comps[name] = found.DeepClone();
        }
    }

    /// <summary>
    /// ⭐ CE-3525 — a split run's muscle is a standalone node polled on every sample: <c>last=100000</c> each time is heavy and was measured to coincide with the muscle crashing (3 of 3 runs with it, 0 of 3 without; CE-5050).
    /// <c>Incremental</c> asks the node's log COUNT first (<c>last=1</c>) and then only the rows newer than the last seen, merging them newest-first; <c>PollEvery</c> reads the node at most every N calls (the rows keep their own
    /// <c>firedAt</c>, so a later read still judges them at their own time). Off by default: the cluster tier's one-process node keeps its perspective-aware full read.
    /// </summary>
    public bool Incremental { get; init; }
    public int PollEvery { get; init; } = 1;
    private sealed class LogCache { public JsonArray Rows = new(); public long Total; public int Calls; }
    private readonly LogCache _shotLog = new(), _blastLog = new();

    private JsonArray Incr(LogCache c, string route, string field)
    {
        if (++c.Calls % Math.Max(1, PollEvery) != 1 && c.Calls > 1) return c.Rows;
        long count = (long)(ConditionBook.Num(Get($"{route}?last=1")?["count"]) ?? c.Total);
        if (count < c.Total) { c.Rows = new JsonArray(); c.Total = 0; }   // the log was reset (a new run)
        // the NEWEST rows are read again (Overlap): a round read while its record was still open has no zone / score yet, and a cached row never changes by itself
        const int Overlap = 64;
        long want = Math.Min(count, count - c.Total + Overlap);
        if (want <= 0 || Get($"{route}?last={want}")?[field] is not JsonArray fresh) return c.Rows;   // an empty answer is "nothing yet": try again next time
        var seqs = new HashSet<long>();
        foreach (var r in fresh) if (ConditionBook.Num(r?["seq"]) is { } sq) seqs.Add((long)sq);
        var merged = new JsonArray();
        foreach (var r in fresh) merged.Add(r?.DeepClone());
        foreach (var r in c.Rows) if (!(ConditionBook.Num(r?["seq"]) is { } os && seqs.Contains((long)os))) merged.Add(r?.DeepClone());
        c.Rows = merged; c.Total = count;
        return c.Rows;
    }

    public JsonArray Shots() => Incremental ? Incr(_shotLog, "/combat/shots", "shots") : CombatRows("/combat/shots?last=100000", "shots");

    public JsonArray Figures() => CombatRows("/combat/shots?last=1", "figures");   // ⭐ §24 EO-3 — the engagement rows ride the /combat/shots reply

    public JsonArray Flights() => CombatRows("/combat/shots?last=1", "flights");   // ⭐ CE-2515 — the drones' sealed flight segments ride the /combat/shots reply

    public JsonArray Blasts() => Incremental ? Incr(_blastLog, "/combat/detonations", "detonations") : CombatRows("/combat/detonations?last=100000", "detonations");

    /// <summary>
    /// ⭐ CE-9016 (found by the convoy lane, cv-ambush / uc-convoy-hit-ifv) — the combat log lives on the node that RESOLVES combat (the Muscle,
    /// SimHost), not on the Scenario (brain) node the run reads: measured on --mode all, the IED's detonation was logged on SimHost (count 1) and
    /// Scenario held none, so every shot / blast row of the cluster tier read nothing ("the charge goes off" FAIL while it went off). ⇒ read each
    /// world node's log and take the one that holds rows (the larger; a tie keeps Scenario). ⛔ Not a merge: a row's <c>seq</c> is per node.
    /// </summary>
    private JsonArray CombatRows(string path, string field)
    {
        var best = Get(path)?[field] as JsonArray ?? new JsonArray();
        foreach (var owner in OwnerPerspectives)
        {
            Post("/perspective", new JsonObject { ["name"] = owner });
            var rows = Get(path)?[field] as JsonArray;
            Post("/perspective", new JsonObject { ["name"] = "Scenario" });
            if (rows != null && rows.Count > best.Count) best = rows;
        }
        return best;
    }

    public string? SetComponent(int networkId, string component, JsonObject patch)
    {
        string? error = PostComponent(networkId, component, patch);
        // ⭐ CE-9021 (found by the convoy lane, cv-blocked-road) — the run reads the Scenario (brain) node, but a component another node OWNS (a body's
        //   SimTransform is the Muscle's) is refused there: "owned by another node … would be overwritten by the owner". ⛔ Before, the `do` was only
        //   noted as a problem and the run went on with the world unchanged (the broken truck never cleared, the convoy rightly waited for ever).
        //   ⇒ apply it through the owner's perspective, then return to Scenario.
        if (error is null || !error.Contains("owned by another node", StringComparison.Ordinal)) return error;
        foreach (var owner in OwnerPerspectives)
        {
            Post("/perspective", new JsonObject { ["name"] = owner });
            string? again = PostComponent(networkId, component, patch);
            Post("/perspective", new JsonObject { ["name"] = "Scenario" });
            if (again is null) return null;
        }
        return error;
    }

    /// <summary>⭐ CE-3494 F3 — the <c>POST /orders</c> route, one item.</summary>
    public string? Order(int networkId, JsonObject order)
    {
        var item = (JsonObject)order.DeepClone();
        item["networkId"] = networkId;
        var (body, error) = Post("/orders", new JsonObject { ["orders"] = new JsonArray(item) });
        if (error != null) return error;
        var r = (body?["results"] as JsonArray)?[0];
        return r?["accepted"]?.GetValue<bool>() == true ? null : (r?["detail"] ?? r?["refusal"])?.ToString() ?? "refused";
    }

    /// <summary>⭐ CE-3494 F3 — the <c>POST /missions/{id}/resume</c> route.</summary>
    public string? ResumePlan(int networkId) => Post($"/missions/{networkId}/resume", new JsonObject()).Error;

    /// <summary>⭐ CE-11061 — the <c>POST /entities/{id}/revive</c> route.</summary>
    public string? Revive(int networkId) => Post($"/entities/{networkId}/revive", new JsonObject()).Error;
    public string? Report(int networkId, JsonObject body) => Post($"/entities/{networkId}/reports", body).Error;
    /// <summary>⭐ CE-13428 — an <c>incident</c> row on the cluster: the same route.</summary>
    public string? InsertIncident(JsonObject body) => Post("/incidents/insert", body).Error;

    /// <summary>⭐ CE-2505 — the instructor's malfunction request (<c>POST /entities/{id}/malfunction</c>) on the node this world talks to; its request id, or why not.</summary>
    public (Guid? RequestId, string? Error) Malfunction(int networkId, JsonObject body)
    {
        var (data, error) = Post($"/entities/{networkId}/malfunction", body.DeepClone());
        if (error != null) return (null, error);
        return (Guid.TryParse(data?["requestId"]?.ToString(), out var id) ? id : null, null);
    }

    /// <summary>⭐ CE-2505 — the latest outcome that node knows (<c>GET /edits/{requestId}</c>); null when none yet (404).</summary>
    public (string Status, string Reason)? EditOutcome(Guid requestId)
        => Get($"/edits/{requestId}") is { } d ? (d["status"]?.ToString() ?? "", d["reason"]?.ToString() ?? "") : null;

    /// <summary>⭐ CE-9021 — the other perspectives that hold a world and may own a component (the Muscle: bodies' poses, health …).</summary>
    private static readonly string[] OwnerPerspectives = { "SimHost" };

    private string? PostComponent(int networkId, string component, JsonObject patch)
        => Post($"/entities/{networkId}/component", new JsonObject { ["networkId"] = networkId, ["componentType"] = component, ["patch"] = patch.DeepClone() }).Error;

    // ── IShotWorld: the units by name ─────────────────────────────────────────────

    public int? Resolve(string who) { foreach (var (id, n) in _named) if (string.Equals(n, who, StringComparison.Ordinal)) return id; return null; }

    IReadOnlyList<int> IShotWorld.ResolveAll(string who) => _named.Where(x => string.Equals(x.Name, who, StringComparison.Ordinal)).Select(x => x.Id).ToList();

    public Vector3? PositionOf(int networkId)
        => Components(networkId)?["SimTransform"]?["Position"] is JsonArray p && p.Count >= 3
            ? new Vector3((float)(ConditionBook.Num(p[0]) ?? 0), (float)(ConditionBook.Num(p[1]) ?? 0), (float)(ConditionBook.Num(p[2]) ?? 0))
            : null;

    public IReadOnlyCollection<string> Names => _named.Select(x => x.Name).Distinct().ToList();

    public void Dispose() => _http.Dispose();
}
