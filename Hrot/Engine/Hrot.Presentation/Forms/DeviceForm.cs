using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Hrot.Common.EntityCreation;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-175 / D-182 / D-183; mockup <c>designs/devices/mockups/devices-equip.svg</c> panel 30) — the Details
/// tab <b>Device</b> (<c>Requires DeviceInfo</c>): opened by selecting a device (a Kit row, a loose device, one at a station). <i>Type</i> and <i>Where</i> read-only ·
/// <b>Link</b>: <i>Sends to</i> / <i>Sends to (2)</i> (combos of the scenario's devices — <c>DeviceLinks.Peer0 / Peer1</c>), <i>Receives from</i> read-only · <b>Stacking</b>:
/// <i>Stacked on</i> (a combo of the devices with a free stacking station that accepts this one), <i>Carries</i> with <i>Take off</i> · <b>Controls</b>: one pick per slot
/// for a device that controls entities (a drone station), else <i>this device controls nothing</i>. ⛔ Every change goes through <see cref="DeviceEquip"/> (the backend's
/// one path: an attribute write, an embark, an unstack) — the form writes no component (Details forms §2.3).
/// <para>Per frame 0 B: every text is a fixed string, the composite ones cached per device and rebuilt only when what they say changes.</para>
/// </summary>
public static partial class DeviceForm
{
    private const string NotStacked = "(not stacked)", NoPeer = "(none)";   // ⚠ ASCII: the forms font has no em dash (rendered "?")

    private static readonly string[] CarriesWords = { "On top" };
    private static readonly FixedString64 ControlsNothing = new("(this device controls nothing)");

    private static readonly string[] ControlsLabels = { "Controls 1", "Controls 2", "Controls 3", "Controls 4" };

    public static readonly FormDecl Decl = new()
    {
        Id = "form.device", Title = "Device", Order = 12, Requires = new[] { typeof(DeviceInfo) },
        Fields = new[]
        {
            new FormField { Label = "Type", Kind = FieldKind.Text, ReadText = TypeText },
            new FormField { Label = "Where", Kind = FieldKind.Text, ReadText = WhereText },
            new FormField
            {
                Label = "Sends to", Section = "Link", Kind = FieldKind.EntityChoice, NoneWord = NoPeer,
                ReadText = (w, d) => PeerName(w, d, 0), EntityChoices = OtherDevices, EntityChoiceName = DeviceWithCarrier,
                EntityChoiceApply = (w, d, peer) => DeviceEquip.SetLink(w, d, 0, peer),
            },
            new FormField
            {
                Label = "Sends to (2)", Kind = FieldKind.EntityChoice, NoneWord = NoPeer,
                ReadText = (w, d) => PeerName(w, d, 1), EntityChoices = OtherDevices, EntityChoiceName = DeviceWithCarrier,
                EntityChoiceApply = (w, d, peer) => DeviceEquip.SetLink(w, d, 1, peer),
            },
            new FormField { Label = "Receives from", Kind = FieldKind.Text, ReadText = ReceivesFromText },
            new FormField
            {
                Label = "Stacked on", Section = "Stacking", Kind = FieldKind.EntityChoice, NoneWord = NotStacked,
                ReadText = StackedOnText, EntityChoices = (w, d, into) => DeviceEquip.StackableHosts(w, d, into), EntityChoiceName = DeviceWithCarrier,
                EntityChoiceApply = (w, d, host) => host.IsNull ? DeviceEquip.Unstack(w, d) : DeviceEquip.StackOn(w, d, host),
            },
            new FormField { Label = "Controls", Section = "Controls", Kind = FieldKind.Text, Has = (w, d) => !Controls(w, d), ReadText = (_, _) => ControlsNothing },
            Controlled(0), Controlled(1), Controlled(2), Controlled(3),
        },
        Lists = new[]
        {
            // D-182 — Carries: the device on THIS one's stacking station; Take off → the one unstack
            new FormList
            {
                Label = "Carries", RowLabels = CarriesWords, Open = HrotForms.SelectItem,
                Fill = (w, d, into) => { var top = DeviceEquip.StackedOn(w, d); if (!top.IsNull) into.Add(new FormListItem(CarriesWords[0], NameOf(w, top), top)); },
                Footer = (w, d) => DeviceEquip.StackedOn(w, d).IsNull ? "nothing on its stacking station" : null,
                RemoveLabel = "Take off",
                Remove = (w, it) => { if (DeviceEquip.Unstack(w, it.Item) is { } why) Fdp.Core.Logging.FdpLog<FormDecl>.Warn("[Device] Take off refused: {0}", why); },
            },
        },
        After = DrawParams,   // ⭐ CE-6672 (§3.10c) — the device's own Parameters section
    };


    /// <summary>D-175 — slot <paramref name="slot"/> of a device that controls entities: the entity's name; a pick on the map (or the list) → <see cref="DeviceEquip.SetControlled"/>.</summary>
    private static FormField Controlled(int slot) => new()
    {
        Label = ControlsLabels[slot], Kind = FieldKind.Pick, Has = Controls,
        ReadText = (w, d) => { var e = HasControlled(w, d) ? w.GetComponentRO<ControlledEntities>(d).Resolve(w, slot) : Entity.Null; return e.IsNull ? default : NameOf(w, e); },
        PickApply = (w, d, picked) => DeviceEquip.SetControlled(w, d, slot, picked),
        Apply = (w, d, _, _) => DeviceEquip.SetControlled(w, d, slot, Entity.Null),   // the field's Clear
    };

    private static bool HasControlled(EntityRepository w, Entity d) => w.IsComponentTypeRegistered<ControlledEntities>() && w.HasComponent<ControlledEntities>(d);

    /// <summary>⭐ CE-6666 — a device that COMMANDS: it names entities now, or its type does (a console, a ground station) — a freshly equipped one has no
    /// <c>ControlledEntities</c> yet (the first write adds it, <c>FormAttributes.WriteDeviceRef</c>), so the form must offer the picks from the type.</summary>
    private static bool Controls(EntityRepository w, Entity d)
    {
        if (HasControlled(w, d)) return true;
        if (!w.HasSingletonManaged<ITkbDatabase>() || !w.IsComponentTypeRegistered<TkbIdentity>() || !w.HasComponent<TkbIdentity>(d)) return false;
        var def = w.GetSingletonManaged<ITkbDatabase>()!.GetByType((long)w.GetComponentRO<TkbIdentity>(d).TkbType)?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>();
        if (def is { ControlUnit: true } or { RemoteStation: true }) return true;
        // a fire-control box NOT mounted on a weapon (the 9S415 in a man's kit) commands one; a sight mounted ON its launcher does not need the picks
        return def is { FireControl: true } && !OnAWeapon(w, d);
    }

    private static bool OnAWeapon(EntityRepository w, Entity d)
    {
        var carrier = DeviceEquip.CarrierOf(w, d);
        return !carrier.IsNull && w.HasComponent<TkbIdentity>(carrier)
               && w.GetSingletonManaged<ITkbDatabase>()!.GetByType((long)w.GetComponentRO<TkbIdentity>(carrier).TkbType)?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSystemDto>() != null;
    }

    // ── names (fixed strings: 0 B) ──────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>An entity's own name, else its TKB type's.</summary>
    internal static FixedString64 NameOf(EntityRepository w, Entity e)
    {
        if (w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(e) && w.GetComponentRO<EntityInfo>(e).Name.Length > 0) return w.GetComponentRO<EntityInfo>(e).Name;
        return TypeName(w, e);
    }

    private static FixedString64 TypeName(EntityRepository w, Entity e)
    {
        if (!w.HasSingletonManaged<ITkbDatabase>() || !w.IsComponentTypeRegistered<TkbIdentity>() || !w.HasComponent<TkbIdentity>(e)) return default;
        long type = (long)w.GetComponentRO<TkbIdentity>(e).TkbType;
        var names = t_typeNames ??= new Dictionary<long, (FixedString64 Name, FixedString64 Typed)>();
        if (!names.TryGetValue(type, out var n))
        {
            var t = w.GetSingletonManaged<ITkbDatabase>()!.GetByType(type);
            string name = t?.Name ?? "type " + type;
            n = (new FixedString64(name), new FixedString64($"{name}  (TKB {type})"));
            names[type] = n;
        }
        return n.Name;
    }

    [ThreadStatic] private static Dictionary<long, (FixedString64 Name, FixedString64 Typed)>? t_typeNames;

    private static FixedString64 TypeText(EntityRepository w, Entity d)
    {
        TypeName(w, d);
        return w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(d) && t_typeNames!.TryGetValue((long)w.GetComponentRO<TkbIdentity>(d).TkbType, out var n) ? n.Typed : default;
    }

    /// <summary>A candidate as the combo names it: <i>Laser rangefinder — Rifleman 2</i> (its carrier), or its name alone (allocates — only while the combo is open).</summary>
    private static string DeviceWithCarrier(EntityRepository w, Entity d)
    {
        var carrier = DeviceEquip.CarrierOf(w, d);
        return carrier.IsNull ? NameOf(w, d).ToString() : NameOf(w, d) + " - " + NameOf(w, carrier);
    }

    // ── Where (cached per device, rebuilt when its holder, seat or place moves) ───────────────────────────────────────────────

    [ThreadStatic] private static Dictionary<Entity, (Entity Holder, int Seat, int X, int Y, FixedString64 Text)>? t_where;

    private static FixedString64 WhereText(EntityRepository w, Entity d)
    {
        var holder = DeviceEquip.CarrierOf(w, d);
        int seat = !holder.IsNull && w.HasComponent<IsEmbarkedTag>(d) ? w.GetComponentRO<IsEmbarkedTag>(d).Seat : -1;
        var at = w.HasComponent<SimTransform>(d) ? w.GetComponentRO<SimTransform>(d).Position : default;
        int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
        var cache = t_where ??= new Dictionary<Entity, (Entity, int, int, int, FixedString64)>();
        if (cache.TryGetValue(d, out var c) && c.Holder == holder && c.Seat == seat && (!holder.IsNull || (c.X == x && c.Y == y))) return c.Text;
        string text;
        if (holder.IsNull) text = $"lying at {x}, {y}";
        else if (DeviceEquip.IsDevice(w, holder)) text = "stacked on " + NameOf(w, holder);
        else if (Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(w, holder)) text = NameOf(w, holder) + ", Kit " + (KitIndexOf(w, holder, d) + 1);
        else text = NameOf(w, holder) + ", station " + seat;
        var fs = new FixedString64(text);
        cache[d] = (holder, seat, x, y, fs);
        return fs;
    }

    private static int KitIndexOf(EntityRepository w, Entity man, Entity d)
    {
        Span<DeviceEquip.KitSeat> kit = stackalloc DeviceEquip.KitSeat[PassengerBuffer.Capacity];
        int n = DeviceEquip.KitOf(w, man, kit);
        for (int i = 0; i < n; i++) if (kit[i].Device == d) return i;
        return 0;
    }

    // ── Link ────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FixedString64 PeerName(EntityRepository w, Entity d, int slot)
    {
        if (!w.IsComponentTypeRegistered<DeviceLinks>() || !w.HasComponent<DeviceLinks>(d)) return default;
        var links = w.GetComponentRO<DeviceLinks>(d);
        var peer = (slot == 0 ? links.Peer0 : links.Peer1).Ref.Resolve(w);
        return peer.IsNull ? default : NameOf(w, peer);
    }

    [ThreadStatic] private static EntityRepository? t_devicesFor;
    [ThreadStatic] private static EntityQuery? t_devices;

    /// <summary>The scenario's devices other than <paramref name="d"/> (the combo's candidates — read only while it is open).</summary>
    private static int OtherDevices(EntityRepository w, Entity d, Span<Entity> into)
    {
        if (!ReferenceEquals(w, t_devicesFor) || t_devices == null) { t_devices = w.Query().With<DeviceInfo>().Build(); t_devicesFor = w; }
        int n = 0;
        foreach (var e in t_devices)
        {
            if (e == d) continue;
            if (n >= into.Length) break;
            into[n++] = e;
        }
        return n;
    }

    [ThreadStatic] private static Dictionary<Entity, (int Count, Entity First, Entity Second, FixedString64 Text)>? t_receives;

    /// <summary>D-183 — the devices whose links name this one, by name (cached; rebuilt when the set changes).</summary>
    private static FixedString64 ReceivesFromText(EntityRepository w, Entity d)
    {
        Span<Entity> from = stackalloc Entity[16];
        int n = DeviceEquip.ReceivesFrom(w, d, from);
        var first = n > 0 ? from[0] : Entity.Null; var second = n > 1 ? from[1] : Entity.Null;
        var cache = t_receives ??= new Dictionary<Entity, (int, Entity, Entity, FixedString64)>();
        if (cache.TryGetValue(d, out var c) && c.Count == n && c.First == first && c.Second == second) return c.Text;
        string text = n == 0 ? "(none)" : n == 1 ? DeviceWithCarrier(w, first) : DeviceWithCarrier(w, first) + (n == 2 ? ", " + DeviceWithCarrier(w, second) : $" and {n - 1} more");
        var fs = new FixedString64(text);
        cache[d] = (n, first, second, fs);
        return fs;
    }

    // ── Stacking ────────────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FixedString64 StackedOnText(EntityRepository w, Entity d)
    {
        var holder = DeviceEquip.CarrierOf(w, d);
        return !holder.IsNull && DeviceEquip.IsDevice(w, holder) ? NameOf(w, holder) : default;
    }
}
