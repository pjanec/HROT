using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.3 / MD-8, mockup <c>drone-training.svg</c> D3 "Malfunctions") — ONE malfunction as the debrief's card shows it:
/// its number, its kind (the registered name, e.g. <c>drone.gps-loss</c>), when it struck (sim s from the run's start), how long it lasted, how it ended, the STANDARD expected and what the
/// trainee did, the verdict, and where a replay of it starts.
/// </summary>
public sealed record MalfunctionCard(int Number, int Kind, string KindName, string Title, string Expected, string You, ReactionVerdict Verdict, MalfunctionExit EndedBy,
                                     double StartedAt, double ReplayAt, float Seconds, bool Reacted = false, double ReactedAt = 0d)
{
    /// <summary>Met ⇒ ✓, else ✗ (missed, or pending when the run ended: not met).</summary>
    public bool Met => Verdict == ReactionVerdict.Met;
}

/// <summary>
/// ⭐⭐ CE-2510 (MD-8) — the FIRST shared debrief part (<c>DebriefParts</c>, trainee design T-53): one card per malfunction of the run, built from the LIVE registry and the judge's
/// reactions of the judged entity (<see cref="FromWorld"/> — the debrief reads the live world, <c>StationSession</c>), or from plain rows (<see cref="Build"/>, the rails). A MISSED card leads
/// (the mockup: "NO-GO puts the failed malfunction card first, in red"), then the rest in the order they struck. ⭐ Hosted by a domain's debrief controller (the drone's is DT-5,
/// CE-2515): <see cref="Draw"/> draws them, <see cref="TakeReplay"/> hands back the sim second a card's camera asked to review from. A user action may allocate; a steady frame does not.
/// </summary>
public sealed class MalfunctionCards
{
    /// <summary>A card's replay starts this long before the malfunction struck.</summary>
    public const double LeadSeconds = 2.0;

    public IReadOnlyList<MalfunctionCard> Cards { get; private set; } = Array.Empty<MalfunctionCard>();
    private double? _replay;
    private string[] _ids = Array.Empty<string>();
    private uint[] _colours = Array.Empty<uint>();

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    /// <summary>Reads the cards of <paramref name="judged"/> (the man's drone) from the live world — none when it carries no registry.</summary>
    public void Begin(EntityRepository? world, Entity judged, double runStart)
    {
        _replay = null;
        if (world == null || judged.IsNull || !world.IsAlive(judged) || !world.IsComponentTypeRegistered<Malfunctions>() || !world.HasComponent<Malfunctions>(judged))
        {
            Cards = Array.Empty<MalfunctionCard>();
        }
        else
        {
            var reactions = world.IsComponentTypeRegistered<MalfunctionReactions>() && world.HasComponent<MalfunctionReactions>(judged)
                ? world.GetComponentRO<MalfunctionReactions>(judged) : default;
            Cards = Build(world.GetComponentRO<Malfunctions>(judged), reactions, runStart);
        }
        _ids = new string[Cards.Count];
        _colours = new uint[Cards.Count];
        for (int i = 0; i < _ids.Length; i++) { _ids[i] = Inv($"##malfunction.card.{i}"); _colours[i] = U32(ColourOf(Cards[i])); }   // built once: a steady frame allocates nothing
    }

    /// <summary>The cards of a registry and its reactions (a row before <paramref name="runStart"/> is not this run's).</summary>
    public static MalfunctionCard[] Build(in Malfunctions m, in MalfunctionReactions reactions, double runStart)
    {
        var rows = new List<MalfunctionRow>();
        for (int i = 0; i < Malfunctions.Capacity; i++)
            if (m.Rows[i].Kind != 0 && m.Rows[i].StartedAt >= runStart - 1e-6) rows.Add(m.Rows[i]);
        rows.Sort((a, b) => a.StartedAt.CompareTo(b.StartedAt));
        var cards = new List<MalfunctionCard>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int at = reactions.IndexOf(r.RowId);
            var x = at >= 0 ? reactions.Rows[at] : default;
            cards.Add(Card(i + 1, in r, at >= 0, in x, runStart));
        }
        cards.Sort((a, b) => a.Met == b.Met ? a.Number.CompareTo(b.Number) : a.Met ? 1 : -1);   // a missed card leads
        return cards.ToArray();
    }

    private static MalfunctionCard Card(int number, in MalfunctionRow r, bool judged, in MalfunctionReaction x, double runStart)
    {
        string name = MalfunctionKinds.NameOf(r.Kind);
        float within = judged ? x.Within : DroneReactions.DefaultWithin(r.Kind);
        string title = Inv($"#{number}  {Headline(name)} · {Clock(r.StartedAt - runStart)}");
        if (r.State == MalfunctionState.Ended && r.EndedAt > r.StartedAt) title += Inv($" · {Math.Round(r.EndedAt - r.StartedAt):0} s");
        var verdict = judged ? x.Verdict : ReactionVerdict.Pending;
        return new MalfunctionCard(number, r.Kind, name, title, "expected: " + Standard(name, within), "you: " + What(name, verdict, r.EndedBy, judged ? x.ReactedAt : 0d, judged ? x.Seconds : 0f, within, judged),
            verdict, r.EndedBy, r.StartedAt, Math.Max(runStart, r.StartedAt - LeadSeconds), judged ? x.Seconds : 0f, judged && x.ReactedAt != 0d, judged ? x.ReactedAt : 0d);
    }

    /// <summary>"2:34" — minutes and seconds into the run.</summary>
    public static string Clock(double seconds)
    {
        int s = (int)Math.Max(0d, Math.Floor(seconds));
        return Inv($"{s / 60}:{s % 60:00}");
    }

    /// <summary>The card's headline for a kind, as a real station names the failure (never "injected").</summary>
    public static string Headline(string kind) => kind switch
    {
        "drone.link-loss" => "LINK LOST", "drone.gps-loss" => "GPS LOST", "drone.fast-drain" => "FAST BATTERY DRAIN", "drone.motor-failure" => "MOTOR FAILURE", "drone.wind-gust" => "WIND GUST",
        _ => MalfunctionKinds.TryGet(MalfunctionKinds.HashOf(kind), out var k) ? k.Label.ToUpperInvariant() : kind.ToUpperInvariant(),
    };

    /// <summary>The standard, in the trainee's terms (§10.3).</summary>
    public static string Standard(string kind, float within) => kind switch
    {
        "drone.link-loss" => Inv($"let the failsafe work; re-take control within {within:0} s of the link back"),
        "drone.gps-loss" => Inv($"fly in ATTI by eye and land within {within:0} s (no RTH without GPS)"),
        "drone.fast-drain" => Inv($"return home or land within {within:0} s"),
        "drone.motor-failure" => Inv($"put it down within {within:0} s"),
        "drone.wind-gust" => Inv($"fly back to your point (within {DroneReactions.GustBackM:0} m) within {within:0} s of the gust's end"),
        _ => "deal with it",
    };

    private static string What(string kind, ReactionVerdict v, MalfunctionExit endedBy, double reactedAt, float seconds, float within, bool judged)
    {
        if (!judged) return "not judged";
        if (v == ReactionVerdict.Missed && endedBy == MalfunctionExit.Repaired && reactedAt == 0d) return "the instructor ended it before a reaction ✗";
        if (v == ReactionVerdict.Pending) return "no reaction before the run ended ✗";
        if (reactedAt == 0d) return Inv($"no reaction within {within:0} s ✗");
        string did = kind switch
        {
            "drone.link-loss" => "re-took control", "drone.gps-loss" => "brought it down", "drone.fast-drain" => "turned for home / landed",
            "drone.motor-failure" => "put it down", "drone.wind-gust" => "flew back to the point", _ => "reacted",
        };
        string after = kind is "drone.link-loss" ? "after the link came back" : kind is "drone.wind-gust" ? "after the gust" : "after it struck";
        return v == ReactionVerdict.Met ? Inv($"{did} {seconds:0} s {after} ✓") : Inv($"{did} {seconds:0} s {after} — too late ✗");
    }

    /// <summary>A replay a card's camera asked for since the last call — the sim second to review from — else null (one-shot).</summary>
    public double? TakeReplay() { var r = _replay; _replay = null; return r; }

    // ── drawing (the mockup's D3 "Malfunctions": a 50 px card per malfunction, its kind's colour on the border — red when missed — the camera at its right) ─────────────

    public const float CardH = 50f, CardGap = 4f;

    private static uint U32(Vector4 c) => ImGui.ColorConvertFloat4ToU32(c);
    private static readonly uint CardBg = U32(new Vector4(0x1A / 255f, 0x1A / 255f, 0x20 / 255f, 1f)), Note = U32(new Vector4(0.62f, 0.62f, 0.68f, 1f)), Sub = U32(new Vector4(0.78f, 0.78f, 0.82f, 1f)),
        Red = U32(new Vector4(0.90f, 0.33f, 0.33f, 1f)), Hot = U32(new Vector4(1f, 1f, 1f, 0.06f));

    /// <summary>The colour of a card: its kind's icon colour (the one icon map), red when missed.</summary>
    public static Vector4 ColourOf(in MalfunctionCard c)
        => c.Verdict == ReactionVerdict.Missed ? IconPalette.Error : Icons.Get("malfunction/" + After(c.KindName)).Color;

    private static string After(string name) { int dot = name.IndexOf('.'); return dot >= 0 ? name[(dot + 1)..] : name; }

    /// <summary>Draws the cards at the cursor, <paramref name="width"/> wide; a click on a card's camera asks for its replay.</summary>
    public void Draw(float width)
    {
        var dl = ImGui.GetWindowDrawList();
        var font = ImGui.GetFont();
        var video = Icons.Get("malfunction/video-loss");
        for (int i = 0; i < Cards.Count; i++)
        {
            var c = Cards[i];
            var p = ImGui.GetCursorScreenPos();
            uint col = _colours[i];
            dl.AddRectFilled(p, p + new Vector2(width, CardH), CardBg, 3f);
            dl.AddRect(p, p + new Vector2(width, CardH), col, 3f, ImDrawFlags.None, 1f);
            dl.AddText(font, 13f, p + new Vector2(10f, 4f), col, c.Title);
            dl.AddText(font, 12f, p + new Vector2(10f, 19f), Note, c.Expected);
            dl.AddText(font, 12f, p + new Vector2(10f, 33f), c.Verdict == ReactionVerdict.Met ? Sub : Red, c.You);
            var cam = p + new Vector2(width - 30f, 15f);
            ImGui.SetCursorScreenPos(cam);
            if (ImGui.InvisibleButton(_ids[i], new Vector2(22f, 20f))) _replay = c.ReplayAt;
            if (ImGui.IsItemHovered()) dl.AddRectFilled(cam, cam + new Vector2(22f, 20f), Hot, 3f);
            dl.AddText(font, 15f, cam + new Vector2(2f, 2f), U32(IconPalette.Teal), video.Glyph);
            ImGui.SetCursorScreenPos(p + new Vector2(0f, CardH + CardGap));
        }
        if (Cards.Count > 0) ImGui.Dummy(new Vector2(width, 0f));
    }
}
