using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Hrot.Editor.AiShared.Variables;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐⭐ CE-2507 (docs/designs/malfunctions/DESIGN_Malfunctions.md §8 MF-5; mockup <c>docs/designs/malfunctions/mockups/malfunctions-instructor.svg</c> M1–M4) — the INSTRUCTOR's
/// <b>Malfunctions</b> tab of Details, for one entity that carries <see cref="Malfunctions"/>: start a malfunction of a kind its TYPE lists, end one (Repaired), see the
/// Active and Ended rows and each request's verdict. ⭐ The tab never writes the registry: Start / End are <see cref="MalfunctionCommands"/> requests (Source Instructor) — the
/// entity decides at its next tick, on whichever node runs it. In REPLAY it is read-only (the recorded registry); while EDITING it says a run is needed (the scenario's pool
/// is the drone training's D5). ⭐ 0 B per steady frame: the row texts are rebuilt only when the registry or the shown second changes.
/// </summary>
public sealed class MalfunctionsDetailsView : IDetailsViewInstance
{
    private readonly Func<EntityRepository?> _world;
    private readonly Func<Fdp.Interfaces.ITkbDatabase?>? _tkb;

    /// <summary>The screen rectangles of what the last <see cref="Draw"/> placed, by name — <c>kind</c> <c>severity</c> <c>for</c> <c>until</c> <c>expected</c> <c>start</c>
    /// <c>active.N</c> <c>end.N</c> <c>ended.N</c> <c>request.N</c> (the frame rail's measure).</summary>
    public Dictionary<string, (Vector2 Min, Vector2 Max)> Rects { get; } = new();

    public MalfunctionsDetailsView(Func<EntityRepository?> world, Func<Fdp.Interfaces.ITkbDatabase?>? tkb = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _tkb = tkb;
    }

    // ── the Start row's state (this window's own: R-120) ──
    private int _kindIndex;
    private float _severity = 1f, _duration = 40f;
    private bool _untilEnded;
    private int _expected;   // 0 = the type's own
    private long _kindsType = long.MinValue;
    private MalfunctionSupport[] _kinds = Array.Empty<MalfunctionSupport>();
    private string[] _kindLabels = Array.Empty<string>();
    private string _kindsCombo = "\0";
    private static readonly string[] ExpectedLabels = { "the type's own", "Cleared", "Isolated", "Healed" };
    private static readonly string ExpectedCombo = string.Join('\0', ExpectedLabels) + "\0";
    private static readonly MalfunctionExit[] ExpectedValues = { MalfunctionExit.None, MalfunctionExit.Cleared, MalfunctionExit.Isolated, MalfunctionExit.Healed };

    // ── the requests this window sent (newest last), and their shown text ──
    private sealed class Sent { public Guid Id; public string What = ""; public EditStatus Status; public string Line = ""; public double At; }
    private readonly List<Sent> _sent = new();
    private const int MaxSent = 6;

    // ── the row texts, rebuilt when the registry or the shown second changes ──
    private readonly string[] _rowKind = new string[Malfunctions.Capacity], _rowState = new string[Malfunctions.Capacity], _rowStarted = new string[Malfunctions.Capacity],
                              _rowFor = new string[Malfunctions.Capacity], _rowSource = new string[Malfunctions.Capacity], _rowStandard = new string[Malfunctions.Capacity],
                              _rowId = new string[Malfunctions.Capacity], _endIds = new string[Malfunctions.Capacity];
    private readonly NodeEditor.Core.Widgets.IconGlyph[] _rowIcon = new NodeEditor.Core.Widgets.IconGlyph[Malfunctions.Capacity];
    private static readonly string[] ActiveKeys = Keys("active."), EndedKeys = Keys("ended."), EndKeys = Keys("end."), RequestKeys = Keys("request.");
    private static string[] Keys(string prefix) { var k = new string[Math.Max(Malfunctions.Capacity, MaxSent)]; for (int i = 0; i < k.Length; i++) k[i] = prefix + i.ToString(CultureInfo.InvariantCulture); return k; }
    private static readonly string StartLabel = Icons.Get("malfunction/start").Glyph + "  Start";
    private NodeEditor.Core.Widgets.IconGlyph[] _kindIcons = Array.Empty<NodeEditor.Core.Widgets.IconGlyph>();
    private int _sig = int.MinValue;
    private Entity _sigEntity;
    private string _activeHeader = "", _endedHeader = "";

    private float Scale => ImGui.GetFontSize() / FormGrid.ReferenceFontSize;
    private const string Form = "malfunctions.start";
    /// <summary>The mockup's Kind / Expected control width (px at the reference font).</summary>
    public const float KindWidth = 190f, NumberWidth = 64f;

    public void Draw(DetailsContext context, string idScope)
    {
        if (context.Entities is not { Count: 1 } || _world() is not { } w) return;
        var e = context.Entities[0];
        if (!w.IsAlive(e) || !w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(e)) { ImGui.TextDisabled("Select one entity that can have malfunctions."); return; }
        Rects.Clear();
        ImGui.PushID(idScope);
        ImGui.PushID("malfunctions");
        double now = w.HasSingletonUnmanaged<GlobalTime>() ? w.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
        bool live = context.Mode is VariableRunState.Running or VariableRunState.Paused;
        bool replay = context.Mode == VariableRunState.Replay;

        if (!live && !replay)
        {
            // M4 — editing: the scenario's pool is the drone training's D5 (specified elsewhere); requests need a run
            ImGui.TextDisabled("Start / End need a live run.");
            ImGui.PopID(); ImGui.PopID();
            return;
        }

        ref readonly var m = ref w.GetComponentRO<Malfunctions>(e);
        Refresh(w, e, in m, now, replay);
        if (live) DrawStart(w, e);
        DrawRows(w, e, in m, active: true, canEnd: live);
        DrawRows(w, e, in m, active: false, canEnd: false);
        if (live) DrawRequests(w);
        else ImGui.TextDisabled("Replay shows what was recorded — the controls appear in a live run.");
        ImGui.PopID(); ImGui.PopID();
    }

    // ── M1 / M2 — the Start row: only the kinds the TYPE lists ───────────────────────────────────────────────────────────────────────────────────────────

    private void DrawStart(EntityRepository w, Entity e)
    {
        long type = w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(e) ? w.GetComponentRO<TkbIdentity>(e).TkbType.Value : 0;
        if (type != _kindsType) LoadKinds(w, type);
        SectionHeader.Draw("malfunctions.start", "Start a malfunction", "malfunction/start", ImGuiTreeNodeFlags.DefaultOpen);
        if (_kinds.Length == 0) { ImGui.TextDisabled("This type lists no malfunctions (its Gen.Malfunctions)."); return; }
        var s = _kinds[_kindIndex];

        FormGrid.BeginField(Form, "Kind");
        var icon = _kindIcons[_kindIndex];
        ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine();
        ImGui.SetNextItemWidth(KindWidth * Scale);
        ImGui.Combo("##kind", ref _kindIndex, _kindsCombo);
        Rects["kind"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(_kindLabels[_kindIndex]);
        FormGrid.EndField();

        FormGrid.BeginField(Form, "Severity");
        ImGui.SetNextItemWidth(KindWidth * Scale);
        if (s.SeverityMax > s.SeverityMin) ImGui.SliderFloat("##severity", ref _severity, s.SeverityMin, s.SeverityMax, "%.2f");
        else { ImGui.BeginDisabled(); float one = s.SeverityMax; ImGui.SliderFloat("##severity", ref one, 0f, Math.Max(1f, one), "%.2f"); ImGui.EndDisabled(); }
        Rects["severity"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        FormGrid.BeginField(Form, "For");
        ImGui.SetNextItemWidth(NumberWidth * Scale);
        ImGui.BeginDisabled(_untilEnded);
        ImGui.InputFloat("##for", ref _duration, 0f, 0f, "%.0f s");
        ImGui.EndDisabled();
        Rects["for"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine();
        ImGui.Checkbox("until ended", ref _untilEnded);
        Rects["until"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        FormGrid.BeginField(Form, "Expected");
        ImGui.SetNextItemWidth(KindWidth * Scale);
        ImGui.Combo("##expected", ref _expected, ExpectedCombo);
        Rects["expected"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine();
        ImGui.PushStyleColor(ImGuiCol.Button, IconPalette.Blue * new Vector4(1f, 1f, 1f, 0.85f));
        bool start = ImGui.Button(StartLabel);
        ImGui.PopStyleColor();
        Rects["start"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (!start) return;
        string name = MalfunctionKinds.NameOf(s.Kind);
        float duration = _untilEnded ? 0f : Math.Max(0.001f, _duration);
        var ticket = MalfunctionCommands.Start(w, e, name, s.SeverityMax > s.SeverityMin ? _severity : -1f, duration, ExpectedValues[_expected], -1f, MalfunctionSource.Instructor);
        Remember(ticket.RequestId, "Start " + Label(s.Kind) + " (you)", w);
    }

    /// <summary>⭐ CE-6659 — the type's kinds from its TKB record. The per-world catalog is filled only where an entity is CREATED (the sim world); the UI reads a
    /// presentation copy of it, whose catalog is empty — without this the tab said every device "lists no malfunctions".</summary>
    private MalfunctionSupport[] KindsOfType(long type)
    {
        if (_tkb?.Invoke() is not { } db || !db.TryGetByType(type, out var t) || t is null) return Array.Empty<MalfunctionSupport>();
        var dto = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.MalfunctionsDto>();
        return dto is null ? Array.Empty<MalfunctionSupport>()
                           : MalfunctionCatalog.Resolve(dto, t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>() != null, t.Name);
    }

    private void LoadKinds(EntityRepository w, long type)
    {
        _kindsType = type;
        _kinds = MalfunctionCatalog.Of(w).For(type).ToArray();
        if (_kinds.Length == 0) _kinds = KindsOfType(type);
        _kindLabels = new string[_kinds.Length];
        for (int i = 0; i < _kinds.Length; i++)
        {
            var k = _kinds[i];
            string range = k.DurationMax > 0f ? $"{k.DurationMin.ToString("0", CultureInfo.InvariantCulture)}–{k.DurationMax.ToString("0", CultureInfo.InvariantCulture)} s" : "until ended";
            _kindLabels[i] = $"{Label(k.Kind)} — {MalfunctionKinds.NameOf(k.Kind)}\nDuration {range} (the TKB range of this type)"
                             + (k.Expected != MalfunctionExit.None ? $"\nStandard: {k.Expected} within {k.WithinSeconds.ToString("0", CultureInfo.InvariantCulture)} s" : "");
        }
        _kindIcons = new NodeEditor.Core.Widgets.IconGlyph[_kinds.Length];
        for (int i = 0; i < _kinds.Length; i++) _kindIcons[i] = IconOf(_kinds[i].Kind);
        var names = new string[_kinds.Length];
        for (int i = 0; i < _kinds.Length; i++) names[i] = Label(_kinds[i].Kind);
        _kindsCombo = string.Join('\0', names) + "\0";
        _kindIndex = 0;
        if (_kinds.Length > 0) { _severity = _kinds[0].SeverityMax; if (_kinds[0].DurationMax > 0f) _duration = _kinds[0].DurationMax; }
    }

    // ── M1 / M3 — the Active and Ended tables ────────────────────────────────────────────────────────────────────────────────────────────────────────────

    private void DrawRows(EntityRepository w, Entity e, in Malfunctions m, bool active, bool canEnd)
    {
        SectionHeader.Draw(active ? "malfunctions.active" : "malfunctions.ended", active ? _activeHeader : _endedHeader, active ? "tab/malfunctions" : "malfunction/applied", ImGuiTreeNodeFlags.DefaultOpen);
        const ImGuiTableFlags flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.BordersInnerH;
        if (!ImGui.BeginTable(active ? "##active" : "##ended", canEnd ? 8 : 7, flags)) return;
        ImGui.TableSetupColumn("#"); ImGui.TableSetupColumn("kind"); ImGui.TableSetupColumn("state"); ImGui.TableSetupColumn("started");
        ImGui.TableSetupColumn("for"); ImGui.TableSetupColumn("source"); ImGui.TableSetupColumn("reaction standard");
        if (canEnd) ImGui.TableSetupColumn("");
        ImGui.TableHeadersRow();
        int n = 0;
        for (int i = 0; i < Malfunctions.Capacity; i++)
        {
            ref readonly var r = ref m.Rows[i];
            if (r.Kind == 0 || r.IsLive != active) continue;
            ImGui.TableNextRow();
            ImGui.TableNextColumn(); ImGui.TextDisabled(_rowId[i]);
            var rowMin = ImGui.GetItemRectMin();
            ImGui.TableNextColumn(); var icon = _rowIcon[i]; ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine(); ImGui.TextUnformatted(_rowKind[i]);
            ImGui.TableNextColumn(); StateChip(_rowState[i], ChipColour(in r));
            ImGui.TableNextColumn(); ImGui.TextUnformatted(_rowStarted[i]);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(_rowFor[i]);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(_rowSource[i]);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(_rowStandard[i]);
            if (canEnd)
            {
                ImGui.TableNextColumn();
                bool end = ImGui.SmallButton(_endIds[i]);
                Rects[EndKeys[n]] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                if (end)
                {
                    var ticket = MalfunctionCommands.End(w, e, r.RowId, null, MalfunctionSource.Instructor);
                    Remember(ticket.RequestId, "End #" + r.RowId.ToString(CultureInfo.InvariantCulture) + " " + _rowKind[i] + " (you)", w);
                }
            }
            Rects[(active ? ActiveKeys : EndedKeys)[n]] = (rowMin, ImGui.GetItemRectMax());
            n++;
        }
        ImGui.EndTable();
        if (n == 0) ImGui.TextDisabled(active ? "none active" : "none ended");
    }

    private void Refresh(EntityRepository w, Entity e, in Malfunctions m, double now, bool replay)
    {
        int sig = HashOf(in m) * 31 + (int)Math.Floor(now);
        if (sig == _sig && e == _sigEntity) return;
        _sig = sig; _sigEntity = e;
        int active = 0, ended = 0;
        string at = Clock(now);
        for (int i = 0; i < Malfunctions.Capacity; i++)
        {
            ref readonly var r = ref m.Rows[i];
            if (r.Kind == 0) continue;
            if (r.IsLive) active++; else ended++;
            _rowId[i] = "#" + r.RowId.ToString(CultureInfo.InvariantCulture);
            _rowKind[i] = Label(r.Kind);
            _rowIcon[i] = IconOf(r.Kind);
            _rowState[i] = r.State == MalfunctionState.Ended ? r.EndedBy.ToString() : r.State.ToString();
            _rowStarted[i] = Clock(r.StartedAt);
            double length = r.EndsAt > 0d ? r.EndsAt - r.StartedAt : 0d;
            _rowFor[i] = r.IsLive
                ? $"{Secs(now - r.StartedAt)} / {(length > 0d ? Secs(length) : "—")}"
                : Secs(r.EndedAt - r.StartedAt);
            _rowSource[i] = r.Source == MalfunctionSource.Instructor ? "Instructor" : r.Source.ToString();
            _rowStandard[i] = r.Expected != MalfunctionExit.None
                ? r.WithinSeconds > 0f ? $"{r.Expected} ≤ {Secs(r.WithinSeconds)}" : r.Expected.ToString()
                : "—";
            _endIds[i] = Icons.Get("malfunction/end").Glyph + " End##end" + r.RowId.ToString(CultureInfo.InvariantCulture);
        }
        _activeHeader = replay ? $"Active at {at}  ({active})" : $"Active  ({active})";
        _endedHeader = replay ? $"Ended before {at}  ({ended})" : $"Ended this run  ({ended})";
    }

    // ── M1 — the Requests strip: the verdicts of what THIS window sent (EditOutcomeLog) ──────────────────────────────────────────────────────────────

    private void Remember(Guid id, string what, EntityRepository w)
    {
        if (id == Guid.Empty) return;
        if (_sent.Count == MaxSent) _sent.RemoveAt(0);
        double at = w.HasSingletonUnmanaged<GlobalTime>() ? w.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
        _sent.Add(new Sent { Id = id, What = what, Status = EditStatus.None, At = at });
    }

    private void DrawRequests(EntityRepository w)
    {
        SectionHeader.Draw("malfunctions.requests", "Requests  (the verdicts)", "malfunction/pending", ImGuiTreeNodeFlags.DefaultOpen);
        if (_sent.Count == 0) { ImGui.TextDisabled("nothing asked from this window yet"); return; }
        var log = EditOutcomeLog.Of(w);
        for (int i = 0; i < _sent.Count; i++)
        {
            var s = _sent[i];
            if (log.TryGet(s.Id, out var o) && (o.Status != s.Status || s.Line.Length == 0))
            {
                s.Status = o.Status;
                s.Line = $"{Clock(s.At)}  {s.What} — {o.Status}: {o.Reason}";
            }
            else if (s.Line.Length == 0) s.Line = $"{Clock(s.At)}  {s.What} — sent";
            var icon = s.Status switch
            {
                EditStatus.Applied => Icons.Get("malfunction/applied"),
                EditStatus.Refused => Icons.Get("malfunction/refused"),
                _ => Icons.Get("malfunction/pending"),
            };
            var min = ImGui.GetCursorScreenPos();
            if (s.Status == EditStatus.Refused)
            {
                float hgt = ImGui.GetTextLineHeightWithSpacing();
                ImGui.GetWindowDrawList().AddRectFilled(min, min + new Vector2(ImGui.GetContentRegionAvail().X, hgt), ImGui.GetColorU32(IconPalette.Error * new Vector4(1f, 1f, 1f, 0.30f)), 3f);
            }
            ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine(); ImGui.TextUnformatted(s.Line);
            Rects[RequestKeys[i]] = (min, ImGui.GetItemRectMax());
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>⭐ The exit colours (the debrief's MalfunctionCards): Passed grey · Healed green · Cleared teal · Repaired violet · Isolated amber · Active orange.</summary>
    public static Vector4 ChipColour(in MalfunctionRow r) => r.State switch
    {
        MalfunctionState.Active => IconPalette.Orange,
        MalfunctionState.Isolated => IconPalette.Amber,
        _ => r.EndedBy switch
        {
            MalfunctionExit.Healed => IconPalette.Green,
            MalfunctionExit.Cleared => IconPalette.Teal,
            MalfunctionExit.Repaired => IconPalette.Violet,
            MalfunctionExit.Isolated => IconPalette.Amber,
            _ => IconPalette.Grey,
        },
    };

    private static void StateChip(string text, Vector4 colour)
    {
        var size = ImGui.CalcTextSize(text);
        var pad = new Vector2(6f, 1f) * (ImGui.GetFontSize() / FormGrid.ReferenceFontSize);
        var min = ImGui.GetCursorScreenPos();
        var max = min + size + pad * 2f;
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(min, max, ImGui.GetColorU32(colour * new Vector4(1f, 1f, 1f, 0.18f)), (max.Y - min.Y) / 2f);
        dl.AddRect(min, max, ImGui.GetColorU32(colour), (max.Y - min.Y) / 2f);
        ImGui.SetCursorScreenPos(min + pad);
        ImGui.TextColored(colour, text);
        ImGui.SetCursorScreenPos(new Vector2(min.X, max.Y));
        ImGui.Dummy(new Vector2(max.X - min.X, 0f));
    }

    /// <summary>The kind's icon: <c>malfunction/&lt;name after the dot&gt;</c> when the map has one, else the generic warning.</summary>
    public static IconGlyph IconOf(int kind)
    {
        string name = MalfunctionKinds.NameOf(kind);
        int dot = name.IndexOf('.');
        return Icons.TryGet("malfunction/" + (dot >= 0 ? name[(dot + 1)..] : name), out var icon) ? icon : Icons.Get("tab/malfunctions");
    }

    private static string Label(int kind) => MalfunctionKinds.TryGet(kind, out var k) ? k.Label : MalfunctionKinds.NameOf(kind);

    private static string Clock(double seconds)
    {
        int s = (int)Math.Max(0d, Math.Floor(seconds));
        return (s / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    private static string Secs(double seconds) => Math.Max(0d, seconds).ToString("0", CultureInfo.InvariantCulture) + " s";

    private static int HashOf(in Malfunctions m)
    {
        var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref Unsafe(in m), 1));
        var h = new HashCode();
        h.AddBytes(bytes);
        return h.ToHashCode();
    }

    private static ref Malfunctions Unsafe(in Malfunctions m) => ref System.Runtime.CompilerServices.Unsafe.AsRef(in m);

    public void Dispose() { }
}

/// <summary>⭐ CE-2507 — the Malfunctions tab's descriptor: one entity that carries <see cref="Malfunctions"/>, in every mode (live: the controls · replay: read-only · edit: a note).</summary>
public static class MalfunctionsDetailsViewDescriptor
{
    public const string ViewId = "details.malfunctions";
    /// <summary>Just below the Rule tab (33): an instructor's runtime tab.</summary>
    public const int Rank = 32;

    /// <param name="tkb">The TKB the type's kinds are read from when the shown world's catalog has none (CE-6659); a host that has one passes it.</param>
    public static DetailsViewDescriptor For(Func<EntityRepository?> world, Func<Fdp.Interfaces.ITkbDatabase?>? tkb = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        var instance = new MalfunctionsDetailsView(world, tkb);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Malfunctions",
            Rank:      Rank,
            AppliesTo: ctx => DetailsViewPredicates.ExactlyOneEntity(ctx) && world() is { } w && w.IsAlive(ctx.Entities[0]),
            Create:    () => instance)
        {
            Requires     = new[] { typeof(Malfunctions) },
            Availability = Hrot.Common.Actions.ActionAvailability.Always,
        };
    }
}
