using System;
using System.Numerics;
using Fdp.Presentation.Fonts;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.Scenario;

/// <summary>
/// ⭐ CE-6647 (DESIGN_Training_Data_And_Rules §51; mockup training/mockups/training-course-editor.svg) — the <b>Training course</b> section under the
/// Scenario tab, above Parameters. ⛔ The snapshot is re-read at most four times a second (and after every edit), never per frame (the hot-path rule).
/// </summary>
public sealed class TrainingCourseSection
{
    private readonly TrainingCourseAuthoring _model;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private TrainingCourseAuthoring.Course? _course;
    private long _readAt;
    private (long Type, string Name)[]? _persons;
    private string _roleName = "";
    private int _roleNameFor = -1;
    private bool _editingName;
    private readonly string[] _kitNames = { "", "", "" };
    private int _editingKit = -1;

    public TrainingCourseSection(TrainingCourseAuthoring model) => _model = model ?? throw new ArgumentNullException(nameof(model));

    // probes (rails): where each control was drawn
    internal (Vector2 Min, Vector2 Max) HeaderRect, ToggleRect, AreaRect, LevelRect, KindRect, LimitRect, RoleRect, RoleNameRect, PersonRect, StartRect, EvaluationRect, StatusRect, KitNameRect, KitPersonRect, AddKitRect;
    internal bool Open { get; private set; }
    internal string? Status { get; private set; }
    internal TrainingCourseAuthoring Model => _model;

    private TrainingCourseAuthoring.Course Course()
    {
        long now = _clock.ElapsedMilliseconds;
        if (_course is null || now - _readAt > 250) { _course = _model.Read(); _readAt = now; }
        return _course;
    }

    private void Changed() => _course = null;

    public void DrawHeader()
    {
        ImGui.Separator();
        Open = SectionHeader.Draw("hdr.training", "Training course", "section/training");
        HeaderRect = Rect();
        if (Open) Draw();
    }

    /// <summary>The section's body (the header is <see cref="DrawHeader"/>).</summary>
    public void Draw()
    {
        var c = Course();
        float column = ImGui.GetCursorPosX() + ImGui.GetFontSize() * 10f;

        Label("Training course", column);
        bool on = c.IsCourse;
        if (ImGui.Checkbox("##tc_on", ref on)) { _model.SetCourse(on); Changed(); }
        ToggleRect = Rect();
        if (!c.IsCourse)
        {
            Status = null;
            ImGui.TextDisabled("Tick to let a trainee check in and be scored");
            return;
        }

        Label("Area", column);
        if (Combo("##tc_area", c.Area, TrainingCourseAuthoring.Areas, out var area)) { _model.SetField("area", area, "Set the course's area"); Changed(); }
        AreaRect = Rect();

        Label("Level", column);
        int level = c.Level;
        ImGui.SetNextItemWidth(Width());
        ImGui.InputInt("##tc_level", ref level, 0);
        if (ImGui.IsItemDeactivatedAfterEdit()) { _model.SetField("level", Math.Clamp(level, 1, 9), "Set the course's level"); Changed(); }
        LevelRect = Rect();

        Label("Kind", column);
        if (Combo("##tc_kind", c.Kind, TrainingCourseAuthoring.Kinds, out var kind)) { _model.SetField("kind", kind, "Set the course's kind"); Changed(); }
        KindRect = Rect();

        Label("Time limit", column);
        float limit = (float)(c.TimeLimit ?? 0);
        ImGui.SetNextItemWidth(Width());
        ImGui.InputFloat("##tc_limit", ref limit, 0, 0, "%.0f s");
        if (ImGui.IsItemDeactivatedAfterEdit()) { _model.SetField("timeLimitSeconds", limit > 0 ? (double)limit : null, "Set the time limit"); Changed(); }
        LimitRect = Rect();

        ImGui.SeparatorText("Trainee");
        Label("Role", column);
        if (Pick("##tc_role", c.Roles, c.RoleIndex, c.Role, out var role)) { _model.PickRole(role); Changed(); }
        RoleRect = Rect();
        if (c.RoleIndex >= 0)
        {
            var roleEntity = c.Roles[c.RoleIndex].Entity;
            Label("   Role name", column);
            if (!_editingName || _roleNameFor != roleEntity.Index) { _roleName = c.RoleName; _roleNameFor = roleEntity.Index; }
            ImGui.SetNextItemWidth(Width());
            ImGui.InputText("##tc_rolename", ref _roleName, 31);
            _editingName = ImGui.IsItemActive();
            if (ImGui.IsItemDeactivatedAfterEdit()) { _model.SetRoleName(roleEntity, _roleName); Changed(); }
            RoleNameRect = Rect();

            Label("   Person", column);
            _persons ??= _model.Persons();
            string shown = "(none)";
            for (int i = 0; i < _persons.Length; i++) if (_persons[i].Type == c.Person) { shown = _persons[i].Name; break; }
            ImGui.SetNextItemWidth(Width());
            if (ImGui.BeginCombo("##tc_person", shown))
            {
                for (int i = 0; i < _persons.Length; i++)
                {
                    ImGui.PushID(i);
                    if (ImGui.Selectable(_persons[i].Name, _persons[i].Type == c.Person)) { _model.SetPerson(roleEntity, _persons[i].Type); Changed(); }
                    ImGui.PopID();
                }
                ImGui.EndCombo();
            }
            PersonRect = Rect();
            DrawKits(c, roleEntity, column);
        }

        Label("Starts at", column);
        if (Pick("##tc_start", c.Starts, c.StartIndex, c.Start, out var start)) { _model.PickStart(start); Changed(); }
        StartRect = Rect();

        Label("Scored by", column);
        if (Pick("##tc_eval", c.Evaluations, c.EvaluationIndex, c.Evaluation, out var eval)) { _model.PickEvaluation(eval); Changed(); }
        EvaluationRect = Rect();

        Status = c.Problem;
        ImGui.PushStyleColor(ImGuiCol.Text, c.Problem is null ? new Vector4(0.36f, 0.82f, 0.42f, 1f) : new Vector4(0.95f, 0.75f, 0.2f, 1f));
        ImGui.TextUnformatted(c.Problem is null ? IconsFontAwesome6.CircleCheck : IconsFontAwesome6.TriangleExclamation);
        ImGui.SameLine();
        ImGui.TextWrapped(c.Problem ?? "A check-in can run this course");
        ImGui.PopStyleColor();
        StatusRect = Rect();
    }

    /// <summary>⭐ CE-13216 — the role's extra kits (mockup: a name and a person per row, "+ Add kit" below up to three).</summary>
    private void DrawKits(TrainingCourseAuthoring.Course c, Fdp.Core.Entity role, float column)
    {
        for (int k = 1; k <= c.Kits.Length; k++)
        {
            var (name, person) = c.Kits[k - 1];
            ImGui.PushID(k);
            Label(k == 1 ? "   Kit 1" : k == 2 ? "   Kit 2" : "   Kit 3", column);
            if (_editingKit != k) _kitNames[k - 1] = name;
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 7f);
            ImGui.InputTextWithHint("##tc_kitname", "name", ref _kitNames[k - 1], 31);
            if (ImGui.IsItemActive()) _editingKit = k; else if (_editingKit == k) _editingKit = -1;
            if (ImGui.IsItemDeactivatedAfterEdit()) { _model.SetKit(role, k, person, _kitNames[k - 1]); Changed(); }
            if (k == 1) KitNameRect = Rect();
            ImGui.SameLine();
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 10.5f);
            if (ImGui.BeginCombo("##tc_kitperson", PersonName(person)))
            {
                if (ImGui.Selectable("(remove the kit)", false)) { _model.SetKit(role, k, 0, ""); Changed(); }
                for (int i = 0; i < _persons!.Length; i++)
                {
                    ImGui.PushID(i);
                    if (ImGui.Selectable(_persons[i].Name, _persons[i].Type == person)) { _model.SetKit(role, k, _persons[i].Type, name); Changed(); }
                    ImGui.PopID();
                }
                ImGui.EndCombo();
            }
            if (k == 1) KitPersonRect = Rect();
            ImGui.PopID();
        }
        if (c.Kits.Length < TrainingCourseAuthoring.MaxKits && c.Person != 0)
        {
            Label("", column);
            if (ImGui.SmallButton("+ Add kit")) { _model.SetKit(role, c.Kits.Length + 1, c.Person, ""); Changed(); }
            AddKitRect = Rect();
        }
    }

    private string PersonName(long type)
    {
        for (int i = 0; i < _persons!.Length; i++) if (_persons[i].Type == type) return _persons[i].Name;
        return type == 0 ? "(none)" : "(unknown)";
    }

    private static (Vector2 Min, Vector2 Max) Rect() => (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());

    private static float Width() => MathF.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 18f);

    private static void Label(string label, float column)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        ImGui.SameLine(column);
    }

    private static bool Combo(string id, string value, string[] choices, out string picked)
    {
        picked = value;
        ImGui.SetNextItemWidth(Width());
        if (!ImGui.BeginCombo(id, value)) return false;
        bool hit = false;
        for (int i = 0; i < choices.Length; i++)
            if (ImGui.Selectable(choices[i], choices[i] == value)) { picked = choices[i]; hit = true; }
        ImGui.EndCombo();
        return hit && picked != value;
    }

    private static bool Pick(string id, TrainingCourseAuthoring.Choice[] choices, int index, string stored, out Fdp.Core.Entity picked)
    {
        picked = default;
        ImGui.SetNextItemWidth(Width());
        if (!ImGui.BeginCombo(id, index >= 0 ? choices[index].Label : stored.Length > 0 ? stored + " (missing)" : "(none)")) return false;
        bool hit = false;
        for (int i = 0; i < choices.Length; i++)
        {
            ImGui.PushID(i);
            if (ImGui.Selectable(choices[i].Label, i == index)) { picked = choices[i].Entity; hit = true; }
            ImGui.PopID();
        }
        ImGui.EndCombo();
        return hit;
    }
}
