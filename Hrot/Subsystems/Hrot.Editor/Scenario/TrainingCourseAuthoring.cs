using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Hrot.Common;
using Hrot.Training;
using Hrot.UI.Common.Rules;

namespace Hrot.Editor.Scenario;

/// <summary>
/// ⭐ CE-6647 (DESIGN_Training_Data_And_Rules §51) — a training course set up in the editor: the resident header's <c>Training</c> block (§27), the
/// trainee's <see cref="DeployRole"/> and the <c>@Key</c>s the block names (a <see cref="RefKey"/> given to the picked entity when it has none). Every edit
/// is ONE step of the ONE undo history. No ImGui: the drawer is <see cref="TrainingCourseSection"/>; rails drive this.
/// </summary>
public sealed class TrainingCourseAuthoring
{
    private readonly Func<EntityRepository?> _world;
    private readonly Hrot.Presentation.Edits.EditHistory _history;
    private readonly Func<ITkbDatabase?> _tkb;
    private readonly Action<string, Action<EntityRepository>> _write;

    /// <param name="world">The world the section READS (the UI's).</param>
    /// <param name="write">Applies an edit to the world the scenario is saved from (the threaded editor: a job on the sim thread).</param>
    public TrainingCourseAuthoring(Func<EntityRepository?> world, Hrot.Presentation.Edits.EditHistory history, Func<ITkbDatabase?> tkb, Action<string, Action<EntityRepository>> write)
    {
        _write = write ?? throw new ArgumentNullException(nameof(write));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _history = history ?? throw new ArgumentNullException(nameof(history));
        _tkb = tkb ?? throw new ArgumentNullException(nameof(tkb));
    }

    public const string DefaultArea = "marksmanship";
    public static readonly string[] Areas = { "marksmanship", "firecontrol", "drone", "navigation" };
    public static readonly string[] Kinds = { "training", "rehearsal" };

    /// <summary>An entity the section offers: its label and the entity.</summary>
    public readonly record struct Choice(Entity Entity, string Label);

    /// <summary>What the section shows now.</summary>
    public sealed record Course(bool IsCourse, string Area, int Level, string Kind, double? TimeLimit, string Role, string Start, string Evaluation,
                                Choice[] Roles, Choice[] Starts, Choice[] Evaluations, int RoleIndex, int StartIndex, int EvaluationIndex,
                                string RoleName, long Person, string? Problem)
    {
        /// <summary>⭐ CE-13216 — the role's extra kits (<see cref="DeployRole"/> Kit1..3), up to the last one set: name and person type (0 = a gap).</summary>
        public (string Name, long Person)[] Kits { get; init; } = Array.Empty<(string, long)>();
    }

    /// <summary>How many extra kits a role can offer beside its own (<see cref="DeployRole"/>).</summary>
    public const int MaxKits = 3;

    // ── read ────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    private JsonObject? Block() => _world() is { } w ? ScenarioDescription.HeaderOf(w)?.Training : null;

    public Course Read()
    {
        var w = _world();
        var block = Block();
        var roles = w is null ? Array.Empty<Choice>() : Roles(w);
        var starts = w is null ? Array.Empty<Choice>() : Starts(w);
        var evaluations = w is null ? Array.Empty<Choice>() : Evaluations(w);
        string role = Str(block, "role"), start = Str(block, "start").TrimStart('@'), eval = Str(block, "evaluation").TrimStart('@');
        int ri = -1;
        if (w is not null)
            for (int i = 0; i < roles.Length; i++)
                if (string.Equals(w.GetComponentRO<DeployRole>(roles[i].Entity).Name.ToString(), role, StringComparison.Ordinal)) { ri = i; break; }
        string roleName = ""; long person = 0;
        var kits = Array.Empty<(string, long)>();
        if (ri >= 0)
        {
            var r = w!.GetComponentRO<DeployRole>(roles[ri].Entity); roleName = r.Name.ToString(); person = r.PersonTkbType.Value;
            int last = r.Kit3Tkb.Value != 0 ? 3 : r.Kit2Tkb.Value != 0 ? 2 : r.Kit1Tkb.Value != 0 ? 1 : 0;
            kits = new (string, long)[last];
            for (int k = 1; k <= last; k++) kits[k - 1] = (KitName(r, k), r.KitTkb(k));
        }
        int si = IndexOfKey(w, starts, start), ei = IndexOfKey(w, evaluations, eval);
        double? limit = block?["timeLimitSeconds"] is JsonValue tv && tv.TryGetValue<double>(out var t) ? t : null;
        int level = block?["level"] is JsonValue lv && lv.TryGetValue<int>(out var l) ? l : 1;
        return new Course(block is not null, Str(block, "area"), level, Str(block, "kind"), limit, role, start, eval,
                          roles, starts, evaluations, ri, si, ei, roleName, person, Problem(block, ri, person, start, si, eval, ei, w, evaluations)) { Kits = kits };
    }

    private static string? Problem(JsonObject? block, int roleIndex, long person, string start, int startIndex, string eval, int evalIndex, EntityRepository? w, Choice[] evaluations)
    {
        if (block is null) return null;
        if (roleIndex < 0) return "Pick the trainee's role (Add Entity > Map Graphics > Deploy Role)";
        if (person == 0) return "The role has no person";
        if (startIndex < 0) return start.Length == 0 ? "Pick where the trainee starts" : $"No spawn area is '@{start}'";
        if (evalIndex < 0) return eval.Length == 0 ? "Pick what scores the trainee (Rules > + Add > MemberEvaluation)" : $"No member evaluation is '@{eval}'";
        if (LibraryOf(w!, evaluations[evalIndex].Entity).Length == 0) return "The evaluation names no library";
        using var doc = JsonDocument.Parse(block.ToJsonString());
        var parsed = TrainingBlocks.ParseScenario(doc.RootElement, "this scenario");
        return parsed.Ok ? null : parsed.Refusal!.Message;
    }

    /// <summary>The evaluation macro a member evaluation names ("" = none).</summary>
    public static string LibraryOf(EntityRepository w, Entity e)
    {
        if (RuleSentence.ParamsOf(w, e) is not { } p || string.IsNullOrWhiteSpace(p.Json)) return "";
        try
        {
            using var doc = JsonDocument.Parse(p.Json);
            return doc.RootElement.TryGetProperty("library", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() ?? "" : "";
        }
        catch (JsonException) { return ""; }
    }

    private static string Str(JsonObject? block, string name) => block?[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private static int IndexOfKey(EntityRepository? w, Choice[] choices, string key)
    {
        if (w is null || key.Length == 0 || !w.IsComponentTypeRegistered<RefKey>()) return -1;
        for (int i = 0; i < choices.Length; i++)
            if (w.HasComponent<RefKey>(choices[i].Entity) && w.GetComponentRO<RefKey>(choices[i].Entity).Value.ToString() == key) return i;
        return -1;
    }

    private static Choice[] Roles(EntityRepository w)
    {
        if (!w.IsComponentTypeRegistered<DeployRole>()) return Array.Empty<Choice>();
        var list = new List<Choice>();
        foreach (var e in w.Query().With<DeployRole>().Build())
        {
            string name = w.GetComponentRO<DeployRole>(e).Name.ToString();
            list.Add(new Choice(e, name.Length > 0 ? name : NameOf(w, e)));
        }
        return list.ToArray();
    }

    private static Choice[] Starts(EntityRepository w)
    {
        if (!w.IsComponentTypeRegistered<SpawnArea>()) return Array.Empty<Choice>();
        var list = new List<Choice>();
        foreach (var e in w.Query().With<SpawnArea>().Build()) list.Add(new Choice(e, NameOf(w, e)));
        return list.ToArray();
    }

    private static Choice[] Evaluations(EntityRepository w)
    {
        if (!w.IsComponentTypeRegistered<EntityInfo>()) return Array.Empty<Choice>();
        var list = new List<Choice>();
        foreach (var e in w.Query().With<EntityInfo>().Build())
        {
            if (RuleSentence.ParamsOf(w, e) is not { } p || p.Name != Hrot.Map.Definitions.Behavior.BehaviorNames.MemberEvaluation) continue;
            list.Add(new Choice(e, TitleOf(p.Json) is { Length: > 0 } t ? t : NameOf(w, e)));
        }
        return list.ToArray();
    }

    private static string TitleOf(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("common", out var c) && c.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "" : "";
        }
        catch (JsonException) { return ""; }
    }

    private static string NameOf(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(e) && w.GetComponentRO<EntityInfo>(e).Name.ToString() is { Length: > 0 } n ? n : "(unnamed)";

    /// <summary>The person types a role may spawn, by name (built on demand, not per frame).</summary>
    public (long Type, string Name)[] Persons()
    {
        if (_tkb() is not { } db) return Array.Empty<(long, string)>();
        var list = new List<(long, string)>();
        foreach (var t in db.GetAll())
            if (Hrot.Core.Tkb.StochasticUnitFill.IsPerson(db, (TkbTypeId)t.TkbType)) list.Add((t.TkbType, t.Name));
        list.Sort(static (a, b) => string.CompareOrdinal(a.Item2, b.Item2));
        return list.ToArray();
    }

    // ── edits ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
    // ⭐ CE-6649 — every write goes through the host's writer: in the threaded editor the UI's world is a copy the next tick overwrites, so a write there is lost.

    /// <summary>Makes the scenario a course (taking the only role / spawn area / evaluation there is), or a plain scenario again — ONE undo step.</summary>
    public void SetCourse(bool on)
    {
        if (_world() is not { } w) return;
        var before = Block();
        if (on == (before is not null)) return;
        if (!on) { Do("Make this a plain scenario", x => Stamp(x, null), x => Stamp(x, before)); return; }
        var roles = Roles(w);
        var starts = Starts(w);
        var evals = Evaluations(w);
        var after = new JsonObject
        {
            ["schemaVersion"] = 1, ["version"] = 1, ["area"] = DefaultArea, ["level"] = 1, ["kind"] = "training", ["debrief"] = null,
            ["role"] = roles.Length == 1 ? w.GetComponentRO<DeployRole>(roles[0].Entity).Name.ToString() : "", ["start"] = "", ["evaluation"] = "",
            ["timeLimitSeconds"] = 1800,
        };
        var taken = TakenKeys(w);
        var start = starts.Length == 1 ? Key(w, starts[0].Entity, taken) : default;
        var eval = evals.Length == 1 ? Key(w, evals[0].Entity, taken) : default;
        if (start.Name is not null) after["start"] = "@" + start.Name;
        if (eval.Name is not null) after["evaluation"] = "@" + eval.Name;
        Do("Make this a training course",
           x => { start.Add?.Invoke(x); eval.Add?.Invoke(x); Stamp(x, after); },
           x => { start.Remove?.Invoke(x); eval.Remove?.Invoke(x); Stamp(x, null); });
    }

    /// <summary>One field of the block (<c>area</c>, <c>level</c>, <c>kind</c>, <c>timeLimitSeconds</c>).</summary>
    public void SetField(string name, JsonNode? value, string label)
    {
        if (Block() is not { } before) return;
        if (JsonNode.DeepEquals(before[name], value)) return;
        var after = (JsonObject)before.DeepClone();
        after[name] = value?.DeepClone();
        Do(label, x => Stamp(x, after), x => Stamp(x, before));
    }

    public void PickRole(Entity role)
    {
        if (_world() is not { } w || !w.IsAlive(role)) return;
        SetField("role", w.GetComponentRO<DeployRole>(role).Name.ToString(), "Pick the trainee's role");
    }

    /// <summary>Renames the role the block names AND the block's role, one step.</summary>
    public void SetRoleName(Entity role, string name)
    {
        if (_world() is not { } w || !w.IsAlive(role) || Block() is not { } before) return;
        name = name.Trim();
        var was = w.GetComponentRO<DeployRole>(role);
        if (name.Length == 0 || Encoding.UTF8.GetByteCount(name) > 31 || was.Name.ToString() == name) return;
        var now = was; now.Name = new FixedString32(name);
        var after = (JsonObject)before.DeepClone(); after["role"] = name;
        Do("Rename the trainee's role", x => { Set(x, role, now); Stamp(x, after); }, x => { Set(x, role, was); Stamp(x, before); });
    }

    public void SetPerson(Entity role, long tkbType)
    {
        if (_world() is not { } w || !w.IsAlive(role)) return;
        var was = w.GetComponentRO<DeployRole>(role);
        if (was.PersonTkbType.Value == tkbType) return;
        var now = was; now.PersonTkbType = (TkbTypeId)tkbType;
        Do("Set the trainee's person", x => Set(x, role, now), x => Set(x, role, was));
    }

    /// <summary>⭐ CE-13216 — sets extra kit <paramref name="kit"/> (1..3) of the role: the person it spawns (0 removes the kit) and its name ("" = "Kit n"). ONE undo step.</summary>
    public void SetKit(Entity role, int kit, long tkbType, string name)
    {
        if (_world() is not { } w || !w.IsAlive(role) || kit < 1 || kit > MaxKits) return;
        name = name.Trim();
        if (Encoding.UTF8.GetByteCount(name) > 31) return;
        var was = w.GetComponentRO<DeployRole>(role);
        if (tkbType == 0) name = "";
        if (was.KitTkb(kit) == tkbType && KitName(was, kit) == name) return;
        var now = was;
        var type = (TkbTypeId)tkbType;
        var label = new FixedString32(name);
        if (kit == 1) { now.Kit1Tkb = type; now.Kit1Name = label; }
        else if (kit == 2) { now.Kit2Tkb = type; now.Kit2Name = label; }
        else { now.Kit3Tkb = type; now.Kit3Name = label; }
        Do(tkbType == 0 ? "Remove the role's kit" : "Set the role's kit", x => Set(x, role, now), x => Set(x, role, was));
    }

    private static string KitName(in DeployRole r, int kit) => (kit == 1 ? r.Kit1Name : kit == 2 ? r.Kit2Name : r.Kit3Name).ToString();

    public void PickStart(Entity area) => PickKeyed("start", area, "Pick where the trainee starts");

    public void PickEvaluation(Entity rule) => PickKeyed("evaluation", rule, "Pick what scores the trainee");

    private void PickKeyed(string field, Entity entity, string label)
    {
        if (_world() is not { } w || !w.IsAlive(entity) || Block() is not { } before) return;
        var key = Key(w, entity, TakenKeys(w));
        var after = (JsonObject)before.DeepClone();
        after[field] = "@" + key.Name;
        Do(label, x => { key.Add?.Invoke(x); Stamp(x, after); }, x => { key.Remove?.Invoke(x); Stamp(x, before); });
    }

    private static HashSet<string> TakenKeys(EntityRepository w)
    {
        var taken = new HashSet<string>(StringComparer.Ordinal);
        if (!w.IsComponentTypeRegistered<RefKey>()) return taken;
        foreach (var e in w.Query().With<RefKey>().Build()) taken.Add(w.GetComponentRO<RefKey>(e).Value.ToString());
        return taken;
    }

    /// <summary>The entity's key: its own when it has one (never renamed), else a new one from its shown name and how to add / remove it.</summary>
    private static (string Name, Action<EntityRepository>? Add, Action<EntityRepository>? Remove) Key(EntityRepository w, Entity entity, HashSet<string> taken)
    {
        if (w.IsComponentTypeRegistered<RefKey>() && w.HasComponent<RefKey>(entity)) return (w.GetComponentRO<RefKey>(entity).Value.ToString(), null, null);
        string source = RuleSentence.ParamsOf(w, entity) is { } p && TitleOf(p.Json) is { Length: > 0 } t ? t : NameOf(w, entity);
        var b = new StringBuilder();
        bool up = true;
        foreach (char c in source)
        {
            if (!char.IsAsciiLetterOrDigit(c)) { up = true; continue; }
            b.Append(up ? char.ToUpperInvariant(c) : c);
            up = false;
            if (b.Length >= 27) break;
        }
        string stem = b.Length > 0 ? b.ToString() : "Entity";
        string key = stem;
        for (int i = 2; !taken.Add(key); i++) key = stem + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return (key,
                x => { if (!x.IsComponentTypeRegistered<RefKey>()) x.RegisterComponent<RefKey>(); if (x.IsAlive(entity) && !x.HasComponent<RefKey>(entity)) x.AddComponent(entity, new RefKey(key)); },
                x => { if (x.IsAlive(entity) && x.HasComponent<RefKey>(entity)) x.RemoveComponent<RefKey>(entity); });
    }

    private static void Set(EntityRepository w, Entity e, DeployRole role) { if (w.IsAlive(e)) w.SetComponent(e, role); }

    private void Do(string label, Action<EntityRepository> apply, Action<EntityRepository> undo)
        => _history.Do(label, () => _write(label, apply), () => _write("Undo " + label, undo));

    /// <summary>A NEW header carrying a copy of <paramref name="training"/> (the Parameters table's own shape).</summary>
    private static void Stamp(EntityRepository w, JsonObject? training)
    {
        var header = ScenarioDescription.HeaderOf(w) ?? new ScenarioHeader("");
        var next = header with { Training = training is null ? null : (JsonObject)training.DeepClone() };
        var held = w.HasSingletonManaged<ScenarioDescriptionResident>() ? w.GetSingletonManaged<ScenarioDescriptionResident>() : null;
        ScenarioDescription.Stamp(w, held?.Text, held?.Name, held?.Hash, held?.Args, ScenarioDescription.HeaderJsonOf(next));
    }
}
