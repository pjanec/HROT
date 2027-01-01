using System.Numerics;
using ImGuiNET;

namespace Hrot.Presentation.Widgets;

/// <summary>⭐ A button whose leading glyph is drawn in the colour of its meaning (R-4139): the ONE drawing of it (moved out of <c>DeviceForm</c> for
/// CE-13428, which the Game master's Incidents row shares). <paramref name="width"/> 0 ⇒ as wide as its content.</summary>
public static class GlyphLabelButton
{
    public static bool Draw(string label, string glyph, Vector4 colour, float width = 0f)
    {
        var style = ImGui.GetStyle();
        float glyphW = ImGui.CalcTextSize(glyph).X, labelW = ImGui.CalcTextSize(label).X;
        var size = new Vector2(width > 0f ? width : style.FramePadding.X * 2f + glyphW + style.ItemInnerSpacing.X + labelW, ImGui.GetFrameHeight());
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
