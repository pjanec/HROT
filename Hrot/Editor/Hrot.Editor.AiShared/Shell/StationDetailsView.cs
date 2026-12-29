using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Tkb.Domain;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐ <c>CE-13305</c> (docs/DESIGN_Add_Entity_Picker.md §2l, LP-5; mockup station-placement.svg panel B) — the <b>Station</b> tab of Details for a placed station post: its service (read-only),
/// its vehicle stock (<see cref="DroneStock"/>, one row per type, the count editable, one undo step each) and a hospital's beds by priority (the TYPE's, read-only).
/// </summary>
public sealed class StationDetailsView : IDetailsViewInstance
{
    private readonly Func<EntityRepository?> _world;

    /// <summary>The screen rectangles of the last <see cref="Draw"/>, by name — <c>service</c>, <c>stock0</c>…, <c>beds0</c>… (the frame rail's measure).</summary>
    public Dictionary<string, (Vector2 Min, Vector2 Max)> Rects { get; } = new();

    public StationDetailsView(Func<EntityRepository?> world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>The station descriptor of <paramref name="e"/>'s type, or null.</summary>
    public static StationDto? StationOf(EntityRepository w, Entity e)
        => w.IsAlive(e) && CombatTkb.TryGetTemplate(w, e, out var t) ? t.GetDescriptor<StationDto>() : null;

    /// <summary>One undo step: the count of stock slot <paramref name="slot"/> (the type stays).</summary>
    public static void SetStock(EntityRepository w, Entity e, int slot, int count)
    {
        ushort n = (ushort)Math.Clamp(count, 0, ushort.MaxValue);
        EditSteps.Run(w, e, "Set station stock", (sim, x) =>
        {
            if (!sim.HasComponent<DroneStock>(x)) return;
            ref var stock = ref sim.GetComponentRW<DroneStock>(x);
            stock.Set(slot, stock.TypeAt(slot), n);
        });
    }

    public void Draw(DetailsContext context, string idScope)
    {
        if (context.Entities is not { Count: 1 } || _world() is not { } world) return;
        var e = context.Entities[0];
        if (StationOf(world, e) is not { } station || !CombatTkb.TryGetTemplate(world, e, out var template)) { ImGui.TextDisabled("Select one station."); return; }
        Rects.Clear();
        ImGui.PushID(idScope + "/station");

        ImGui.SeparatorText("Station");
        FormGrid.BeginField(Form, "Service");
        ImGui.TextUnformatted(ServiceName(station.Service));
        Rects["service"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (DroneStocks.TryRead(world, e, out var stock))
            for (int i = 0; i < DroneStock.Slots; i++)
            {
                if (stock.TypeAt(i) == 0) continue;
                ImGui.PushID(i);
                FormGrid.BeginField(Form, NameOf(world, stock.TypeAt(i)));
                int count = stock.CountAt(i);
                ImGui.SetNextItemWidth(-1f);
                if (ImGui.InputInt("##stock", ref count, 1, 10) && count != stock.CountAt(i)) SetStock(world, e, i, count);
                Rects["stock" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                FormGrid.EndField();
                ImGui.PopID();
            }

        if (template.GetDescriptor<HospitalDto>() is { } beds)
        {
            ImGui.SeparatorText("Beds by priority");
            Bed("beds0", "P1 immediate", beds.BedsP1);
            Bed("beds1", "P2 urgent", beds.BedsP2);
            Bed("beds2", "P3 delayed", beds.BedsP3);
        }
        ImGui.PopID();
    }

    private void Bed(string rect, string label, int count)
    {
        FormGrid.BeginField(Form, label);
        ImGui.TextUnformatted(count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Rects[rect] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();
    }

    /// <summary>A hospital's station serves ambulances (the one enum names the vehicles' service).</summary>
    public static string ServiceName(EmergencyService s) => s switch
    {
        EmergencyService.Ambulance => "Ambulance (medical)",
        EmergencyService.Fire => "Fire",
        EmergencyService.Police => "Police",
        _ => "News",
    };

    private static string NameOf(EntityRepository w, long type)
        => w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t is not null
            ? t.Name : "type " + type.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private const string Form = "station";

    public void Dispose() { }
}

/// <summary>The Station Details view's descriptor — offered for exactly one selected station post, while authoring.</summary>
public static class StationDetailsViewDescriptor
{
    public const string ViewId = "details.station";
    /// <summary>Beside the Animal area view (38).</summary>
    public const int Rank = 39;

    public static DetailsViewDescriptor For(Func<EntityRepository?> world)
    {
        ArgumentNullException.ThrowIfNull(world);
        var instance = new StationDetailsView(world);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Station",
            Rank:      Rank,
            AppliesTo: ctx => DetailsViewPredicates.ExactlyOneEntity(ctx) && world() is { } w && StationDetailsView.StationOf(w, ctx.Entities[0]) is not null,
            Create:    () => instance)
        {
            Availability = new Hrot.Common.Actions.ActionAvailability(Hrot.Common.Actions.ActionModes.InEdit),
        };
    }
}
