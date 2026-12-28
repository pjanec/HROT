using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Presentation.Editing;
using Fdp.Presentation.Fonts;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Hrot.Common.EntityCreation;
using Hrot.Presentation.Behavior;
using Hrot.Presentation.Renderers;
using ImGuiNET;
using StructEdit.Core;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐⭐ CE-6672 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10c P-1, P-2, P-5; mockup <c>designs/devices/mockups/device-params.svg</c> panels 32 / 33) — the
/// Device form's <b>Parameters</b> section, the form's <see cref="FormDecl.After"/> block: the params of the device's behaviour (<c>DeviceInfo.Behavior</c>) drawn by the
/// ONE params form (<see cref="BehaviorParamsForm"/>), seeded from <see cref="DeviceParams.Json"/>. <b>Apply</b> checks with <see cref="BehaviorParamsValidation"/> (the
/// device tick's own check) and writes ONE attribute (<see cref="DeviceEquip.SetParams"/>); <b>Revert</b> reopens from the saved JSON. In a running run the rows are
/// disabled with a line saying why. The session is reopened only when the device's params record changes, so a steady frame builds nothing of its own.
/// </summary>
public static partial class DeviceForm
{
    /// <summary>The line under the rows while the simulation runs (P-5).</summary>
    public const string RunningReason = "Read-only while running — the device started with these. Change them in Edit.";
    /// <summary>The line for a behaviour with no params type (P-1).</summary>
    public const string NoParamsLine = "(this device has no parameters)";
    private const string AppliedLine = "Applied - the device restarts with these.";

    private static readonly Vector4 Orange = new(0.95f, 0.62f, 0.25f, 1f), Green = new(0.36f, 0.80f, 0.42f, 1f), Grey = new(0.62f, 0.62f, 0.66f, 1f),
        Red = new(0.93f, 0.40f, 0.36f, 1f), CaptionColour = new(0.55f, 0.72f, 0.95f, 1f), Note = new(0.55f, 0.55f, 0.58f, 1f);

    private static IComponentEditService? s_edit;
    private static IComponentEditService EditService => s_edit ??= ComponentEditServices.CreateBuilder().Build();

    /// <summary>One device's open params form (a UI-thread cache; reopened when the device's record or behaviour changes).</summary>
    public sealed class ParamsState
    {
        internal ParamsState() { }
        public FixedString64 Behavior;
        public string Name = "";
        public Type? Type;
        public IEditSession? Session;
        public DeviceParams? Source;
        public bool Opened;
        public List<string> Problems = new();
        public bool Applied;
        // where the last drawn frame put the buttons and the reason line (rails measure them)
        public Vector2 ApplyMin, ApplyMax, RevertMin, RevertMax;
        public bool DrewReason, DrewRows, DrewNoParams;
    }

    [ThreadStatic] private static EntityRepository? t_paramsFor;
    [ThreadStatic] private static Dictionary<Entity, ParamsState>? t_params;

    private static DeviceParams? RecordOf(EntityRepository w, Entity d)
        => w.TryGetTable(typeof(DeviceParams), out _) && w.HasManagedComponent<DeviceParams>(d)
            ? ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<DeviceParams>(d) : null;

    /// <summary>The device's params form state, (re)opened when its record or behaviour changed (rails drive the session through it).</summary>
    public static ParamsState ParamsStateOf(EntityRepository w, Entity device)
    {
        if (!ReferenceEquals(w, t_paramsFor) || t_params == null) { t_params = new Dictionary<Entity, ParamsState>(); t_paramsFor = w; }
        if (!t_params.TryGetValue(device, out var s)) t_params[device] = s = new ParamsState();
        var behavior = w.HasComponent<DeviceInfo>(device) ? w.GetComponentRO<DeviceInfo>(device).Behavior : default;
        var record = RecordOf(w, device);
        if (!s.Opened || !s.Behavior.Equals(behavior) || !ReferenceEquals(s.Source, record)) Open(s, behavior, record);
        return s;
    }

    private static void Open(ParamsState s, FixedString64 behavior, DeviceParams? record)
    {
        bool sameRecordAfterApply = s.Applied && record != null && s.Behavior.Equals(behavior);
        s.Session?.Dispose();
        s.Behavior = behavior;
        s.Name = behavior.ToString();
        s.Source = record;
        s.Type = BehaviorParamsForm.ParamsTypeOf(s.Name, BlueprintBlackboardRenderers.BehaviorRegistry);
        s.Session = s.Type == null ? null : BehaviorParamsForm.Open(EditService, s.Type, record?.Json ?? "{}");
        s.Problems.Clear();
        s.Applied = sameRecordAfterApply;   // the status line stays over the reopen our own Apply causes
        s.Opened = true;
    }

    /// <summary>⭐ P-2 — the Apply button: the form's JSON, checked as the device tick checks it; a problem is kept (shown in red) and nothing is written.</summary>
    public static bool ApplyParams(EntityRepository w, Entity device)
    {
        var s = ParamsStateOf(w, device);
        s.Problems.Clear();
        s.Applied = false;
        if (s.Session == null || s.Type == null) return false;
        string json;
        try { json = BehaviorParamsForm.CommitToJson(s.Session, s.Type); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { s.Problems.Add(ex.Message); return false; }
        if (BlueprintBlackboardRenderers.BehaviorRegistry is { } registry)
            s.Problems.AddRange(BehaviorParamsValidation.Validate(registry, s.Name, json));
        if (s.Problems.Count > 0) return false;
        if (DeviceEquip.SetParams(w, device, json) is { } why) { s.Problems.Add(why); return false; }
        s.Applied = true;
        return true;
    }

    /// <summary>Revert: reopens from the saved JSON (the typed values are dropped).</summary>
    public static void RevertParams(EntityRepository w, Entity device)
    {
        var s = ParamsStateOf(w, device);
        s.Opened = false;
        s.Applied = false;
    }

    private static void DrawParams(EntityRepository w, Entity device, FormAccess access)
    {
        var s = ParamsStateOf(w, device);
        s.DrewRows = s.DrewReason = s.DrewNoParams = false;
        ImGui.PushID("device.params");
        ImGui.PushID(device.Index);
        CaptionWithGlyph();
        if (s.Session == null)
        {
            s.DrewNoParams = true;
            ImGui.TextColored(Note, NoParamsLine);
        }
        else
        {
            bool running = access == FormAccess.Running;
            if (running) ImGui.BeginDisabled();   // ⚠ over an already-disabled (read-only) form this only deepens the dim
            BehaviorParamsForm.DrawFields(s.Session, null, "devparams", labelColumn: LabelColumn());   // the values line up with the form's controls (R-4138)
            if (running) ImGui.EndDisabled();
            s.DrewRows = true;
            float valueX = StructTable.LastValueX;   // the buttons and the reason line start where the values do (the mockup)
            if (running)
            {
                s.DrewReason = true;
                ToValueColumn(valueX);
                ImGui.PushTextWrapPos(0f);
                ImGui.TextColored(Note, RunningReason);
                ImGui.PopTextWrapPos();
            }
            else if (access == FormAccess.Edit)
            {
                ToValueColumn(valueX);
                if (GlyphLabelButton("Apply", IconsFontAwesome6.Check, Green)) ApplyParams(w, device);
                s.ApplyMin = ImGui.GetItemRectMin(); s.ApplyMax = ImGui.GetItemRectMax();
                ImGui.SameLine();
                if (GlyphLabelButton("Revert", IconsFontAwesome6.RotateLeft, Grey)) RevertParams(w, device);
                s.RevertMin = ImGui.GetItemRectMin(); s.RevertMax = ImGui.GetItemRectMax();
                if (s.Applied && s.Problems.Count == 0) { ImGui.SameLine(); ImGui.AlignTextToFramePadding(); ImGui.TextColored(Green, AppliedLine); }
                for (int i = 0; i < s.Problems.Count; i++)
                {
                    ImGui.PushTextWrapPos(0f);
                    ImGui.TextColored(Red, s.Problems[i]);
                    ImGui.PopTextWrapPos();
                }
            }
        }
        ImGui.PopID();
        ImGui.PopID();
    }

    /// <summary>The form's own label column, by its rule (<see cref="NodeEditor.Core.Widgets.FormGrid.LabelColumn"/> over the same labels and width).</summary>
    private static float LabelColumn()
    {
        var labels = Decl.Labels;
        float widest = 0f;
        for (int i = 0; i < labels.Length; i++) widest = MathF.Max(widest, ImGui.CalcTextSize(labels[i]).X);
        return NodeEditor.Core.Widgets.FormGrid.LabelColumn(widest, ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() / NodeEditor.Core.Widgets.FormGrid.ReferenceFontSize);
    }

    private static void ToValueColumn(float screenX) => ImGui.SetCursorScreenPos(new Vector2(screenX, ImGui.GetCursorScreenPos().Y));

    /// <summary>The section's caption in the form's caption colour, its orange sliders glyph (the mockup), and the rule to the right edge.</summary>
    private static void CaptionWithGlyph()
    {
        ImGui.Spacing();
        ImGui.TextColored(CaptionColour, "Parameters");
        ImGui.SameLine();
        ImGui.TextColored(Orange, IconsFontAwesome6.Sliders);
        ImGui.SameLine();
        var p = ImGui.GetCursorScreenPos();
        float mid = p.Y + ImGui.GetTextLineHeight() * 0.5f;
        float right = p.X + ImGui.GetContentRegionAvail().X;
        ImGui.GetWindowDrawList().AddLine(new Vector2(p.X, mid), new Vector2(right, mid), ImGui.GetColorU32(ImGuiCol.Separator), 1f);
        ImGui.Dummy(new Vector2(0f, ImGui.GetTextLineHeight()));
    }

    /// <summary>A button whose leading glyph is drawn in the colour of its meaning (R-4139).</summary>
    private static bool GlyphLabelButton(string label, string glyph, Vector4 colour)
    {
        var style = ImGui.GetStyle();
        float glyphW = ImGui.CalcTextSize(glyph).X, labelW = ImGui.CalcTextSize(label).X;
        var size = new Vector2(style.FramePadding.X * 2f + glyphW + style.ItemInnerSpacing.X + labelW, ImGui.GetFrameHeight());
        ImGui.PushID(label);
        bool clicked = ImGui.Button("##b", size);
        var min = ImGui.GetItemRectMin();
        var dl = ImGui.GetWindowDrawList();
        var at = new Vector2(min.X + style.FramePadding.X, min.Y + style.FramePadding.Y);
        dl.AddText(at, ImGui.GetColorU32(colour), glyph);
        dl.AddText(new Vector2(at.X + glyphW + style.ItemInnerSpacing.X, at.Y), ImGui.GetColorU32(ImGuiCol.Text), label);
        ImGui.PopID();
        return clicked;
    }
}
