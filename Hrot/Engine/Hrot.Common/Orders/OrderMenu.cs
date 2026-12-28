using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Hrot.Core.Tkb;
using Hrot.Map.Definitions.Behavior;
using Hrot.Map.Definitions.Behavior.Orders;

namespace Hrot.Common.Orders
{
    /// <summary>What a front-end must ask the operator before an order can go: nothing, a point, an entity — or more
    /// (⭐ <c>CE-2148</c>: then it needs the order FORM, <see cref="IOrderForm"/>). Counted over the <c>[Required]</c> fields only.</summary>
    // ⭐ CE-6500 — TwoPoints: exactly two required map points, picked in ONE two-click gesture (A, then B)
    public enum OrderPick : byte { None = 0, Point = 1, Entity = 2, Several = 3, TwoPoints = 4 }

    /// <summary>⭐ <c>CE-2148</c> — what kind of value an order field takes: a map point, an entity, or a value typed in.
    /// ⚠ The member names must differ from <see cref="OrderPick"/>'s: the DDS code generator emits every enum of this assembly into ONE
    /// IDL scope per file, where enumerators share a namespace.</summary>
    public enum OrderFieldKind : byte { Value = 0, MapPoint = 1, MapEntity = 2 }

    /// <summary>⭐ <c>CE-2148</c> (F5, F6) — one field of an order's DTO, as a front-end sees it.</summary>
    /// <param name="Name">Its JSON name.</param>
    /// <param name="Required">Marked <c>[Required]</c> (R-2002): the order cannot go without it.</param>
    /// <param name="Presets">The <c>[MapPickableEntity]</c> presets narrowing an entity pick (empty = any entity).</param>
    /// <param name="AnyOf">⭐ R-8316 — the <see cref="RequiredAnyOfAttribute"/> group: the order cannot go with none of the group's fields set (null = not in a group).</param>
    public sealed record OrderField(string Name, Type Type, OrderFieldKind Kind, bool Required, IReadOnlyList<string> Presets, string? AnyOf = null);

    /// <summary>One order of the vocabulary, as a front-end sees it.</summary>
    /// <param name="ActionId">Its unit-menu action id (<see cref="OrderMenu.ActionBase"/> + its index in name order).</param>
    /// <param name="PickField">The JSON name of the field the pick fills (null when <paramref name="Pick"/> is None or Several).</param>
    /// <param name="Fields">⭐ <c>CE-2148</c> — every field of the DTO.</param>
    [Fdp.Core.NotState("order menu table entry from registry")]
    public sealed record OrderInfo(string Name, Type Dto, int ActionId, OrderGesture Gesture, OrderPick Pick, string? PickField,
        IReadOnlyList<OrderField> Fields)
    {
        /// <summary>The field the one pick fills (null when <see cref="Pick"/> is None or Several).</summary>
        public OrderField? PickTarget => PickField == null ? null : Fields.FirstOrDefault(f => f.Name == PickField);
    }

    /// <summary>⭐ <c>CE-2148</c> (F6) — what the operator's gesture points at: the clicked entity (network id) and / or the clicked
    /// point (geodetic <c>[lat, lon]</c>, or <c>[y, x]</c> on a node without a transform — OrderGeo's fallback). It fills a missing
    /// <c>[Required]</c> field of the same kind.</summary>
    public readonly record struct OrderContext(int? Entity, JsonArray? Point)
    {
        public static OrderContext None => default;
    }

    /// <summary>
    /// ⭐ <c>CE-2148</c> (F6, P5b seam) — an order on its way: the units, the order, its params as filled so far and the
    /// <c>[Required]</c> fields still <see cref="Missing"/>. <see cref="Send"/> issues it to every unit (through <c>EntityOrders</c>)
    /// and answers one result per unit — what an order form calls when the operator presses Send.
    /// </summary>
    [Fdp.Core.WorldDerived("in-progress UI order draft; cancelled/reset on restore")]
    public sealed record OrderDraft(IReadOnlyList<int> Units, OrderInfo Order, JsonObject Params, IReadOnlyList<OrderField> Missing,
        Func<string, IReadOnlyList<OrderResult>> Send)
    {
        /// <summary>True when nothing required is missing: the order can go as it is.</summary>
        public bool IsComplete => Missing.Count == 0;
    }

    /// <summary>
    /// ⭐ <c>CE-2148</c> (F6) — THE order form: opened for a draft the gesture could not complete (more than one missing field, or a
    /// value to type in). Modeless; it prefills from <see cref="OrderDraft.Params"/>, lets the operator pick and type, and sends
    /// through <see cref="OrderDraft.Send"/>. Implemented by the ui lane (P5b) and registered as a world singleton; absent, an
    /// incomplete order is refused with "needs the order form".
    /// </summary>
    [ComponentId(GlobalComponentIds.IOrderForm)]
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay)]   // ⭐ CE-3299 D7 — declared: a service / session object, not world state (D7)
    public interface IOrderForm
    {
        void Open(OrderDraft draft);

        /// <summary>⭐ CE-13289 (Mission plan E7) — the station can also APPEND an order to a unit's plan (it has a mission service): the unit menu offers <i>Add to the plan</i>.</summary>
        bool AddsToPlans => false;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2143</c> (D4, docs/DESIGN_Orders_Params_Entity_Classes.md §9) — THE order vocabulary for every front-end (the unit
    /// menu, the RTS tool, the HTTP route): the DTOs marked <c>[Order]</c> in <see cref="ParamsDtoRegistry"/>, and which of them an
    /// entity's class fulfils — answered by the SAME <see cref="OrderResolver"/> the receiver uses (§8), over the behaviours the
    /// registry knows. ⇒ a menu can never offer an order the unit would then ignore, and no front-end names a behaviour.
    /// <para>⚠ Built from <see cref="ParamsDtoRegistry.Default"/>, which finds the behaviours only where <c>Hrot.AI.Behaviors</c>
    /// loads; a host without it offers no orders rather than wrong ones (§9.3).</para>
    /// </summary>
    public static class OrderMenu
    {
        /// <summary>The first unit-menu action id of an order (the fixed ids end at 268); <see cref="MaxOrders"/> are reserved.</summary>
        public const int ActionBase = 400;
        public const int MaxOrders = 64;

        private static readonly object Gate = new();
        private static ParamsDtoRegistry? _builtFrom;
        private static OrderInfo[] _orders = Array.Empty<OrderInfo>();

        /// <summary>Every order, in name order (the index is stable while the vocabulary is).</summary>
        public static IReadOnlyList<OrderInfo> Orders
        {
            get
            {
                var registry = ParamsDtoRegistry.Default;
                lock (Gate)
                {
                    if (!ReferenceEquals(registry, _builtFrom))
                    {
                        _orders = Build(registry);
                        _builtFrom = registry;
                    }
                    return _orders;
                }
            }
        }

        private static OrderInfo[] Build(ParamsDtoRegistry registry)
        {
            var dtos = registry.Dtos.Where(d => d.OrderName != null).OrderBy(d => d.OrderName, StringComparer.Ordinal).Take(MaxOrders).ToArray();
            var list = new OrderInfo[dtos.Length];
            for (int i = 0; i < dtos.Length; i++)
            {
                var type = dtos[i].Type;
                var fields = FieldsOf(type);
                var (pick, field) = PickOf(fields);
                list[i] = new OrderInfo(dtos[i].OrderName!, type, ActionBase + i,
                    type.GetCustomAttribute<OrderAttribute>()?.Gesture ?? OrderGesture.None, pick, field, fields);
            }
            return list;
        }

        /// <summary>⭐ <c>CE-2148</c> — the DTO's public fields as order fields (a property is still read, R-2002 forbids them; a
        /// <c>[JsonIgnore]</c> member is never a field). The KIND comes from the type: a <c>PointLink</c> is a point, an
        /// <c>EntityLink</c> an entity (DESIGN_Map_Picking_Unification P5); <c>[Required]</c> marks it mandatory (F5).</summary>
        public static IReadOnlyList<OrderField> FieldsOf(Type dto)
        {
            const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;
            var members = dto.GetFields(Public).Select(f => ((MemberInfo)f, f.FieldType))
                .Concat(dto.GetProperties(Public).Select(p => ((MemberInfo)p, p.PropertyType)));
            return members
                .Where(m => !m.Item1.IsDefined(typeof(JsonIgnoreAttribute), inherit: true))
                .Select(m => new OrderField(
                    m.Item1.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? m.Item1.Name,
                    m.Item2,
                    m.Item2 == typeof(Fdp.Toolkit.Replication.PointLink) ? OrderFieldKind.MapPoint : m.Item2 == typeof(Fdp.Toolkit.Replication.EntityLink) ? OrderFieldKind.MapEntity : OrderFieldKind.Value,   // ⭐ S0 item 5: the AUTHORED types key the picker
                    m.Item1.IsDefined(typeof(RequiredAttribute), inherit: true),
                    m.Item1.GetCustomAttribute<Fdp.Toolkit.Behavior.Attributes.MapPickableEntityAttribute>()?.FilterPresets ?? Array.Empty<string>(),
                    m.Item1.GetCustomAttribute<RequiredAnyOfAttribute>()?.Group))
                .ToArray();
        }

        /// <summary>⭐ D4-E / <c>CE-2148</c> — the pick an order needs before it can go, over its <c>[Required]</c> fields: none, one
        /// point, one entity — or <see cref="OrderPick.Several"/> (two picks, or a value to type in): the order form's job.</summary>
        public static (OrderPick Pick, string? Field) PickOf(Type dto) => PickOf(FieldsOf(dto));

        private static (OrderPick Pick, string? Field) PickOf(IReadOnlyList<OrderField> fields)
        {
            // ⭐ R-8316 — an any-of group counts as ONE required pick, by its FIRST declared field (Attack: the Target entity the EnemyClick fills)
            var required = fields.Where(f => f.Required || (f.AnyOf != null && fields.First(g => g.AnyOf == f.AnyOf) == f)).ToArray();
            if (required.Length == 0) return (OrderPick.None, null);
            // ⭐ CE-6500 (DESIGN_Bridge_Laying §13 U-1) — two required MAP POINTS (LayBridge's near / far bank): one two-click pick, A then B, in declared order
            if (required.Length == 2 && required[0].Kind == OrderFieldKind.MapPoint && required[1].Kind == OrderFieldKind.MapPoint && required[0].AnyOf == null && required[1].AnyOf == null)
                return (OrderPick.TwoPoints, required[0].Name);
            if (required.Length > 1 || required[0].Kind == OrderFieldKind.Value) return (OrderPick.Several, null);
            return (required[0].Kind == OrderFieldKind.MapPoint ? OrderPick.Point : OrderPick.Entity, required[0].Name);
        }

        /// <summary>⭐ <c>CE-2148</c> (P5-a) — the <c>[Required]</c> fields <paramref name="json"/> does not set: absent (keys match
        /// case-insensitively, R-2005), null, or an entity of 0. THE one rule for "complete" — the front-ends ask it to choose send /
        /// pick / form, and <c>EntityOrders</c> refuses with it.</summary>
        public static IReadOnlyList<OrderField> MissingIn(OrderInfo order, JsonObject? json)
        {
            List<OrderField>? missing = null;
            foreach (var f in order.Fields)
            {
                if (!f.Required && f.AnyOf == null) continue;
                if (!IsSet(f, json))
                {
                    // ⭐ R-8316 — an any-of group is missing while NO member of it is set, and is reported ONCE, by its first declared field (the one a pick fills)
                    if (f.AnyOf != null && !f.Required)
                    {
                        bool groupSet = false;
                        foreach (var g in order.Fields) if (g.AnyOf == f.AnyOf && IsSet(g, json)) { groupSet = true; break; }
                        if (groupSet || order.Fields.First(g => g.AnyOf == f.AnyOf) != f) continue;
                    }
                    (missing ??= new List<OrderField>()).Add(f);
                }
            }
            return missing ?? (IReadOnlyList<OrderField>)Array.Empty<OrderField>();
        }

        private static bool IsSet(OrderField f, JsonObject? json)
        {
            JsonNode? value = null;
            bool found = false;
            if (json != null)
                foreach (var kv in json)
                    if (string.Equals(kv.Key, f.Name, StringComparison.OrdinalIgnoreCase)) { value = kv.Value; found = true; break; }
            // ⚠ an entity of 0 is no entity: compared as JSON text, because a JsonValue built from an int does not answer
            //   TryGetValue<long> (the CE-2148 rail caught it).
            return found && value != null && !(f.Kind == OrderFieldKind.MapEntity && value is JsonValue && value.ToJsonString() == "0");
        }

        /// <summary>⭐ <c>CE-2176</c> — the map-point fields <paramref name="json"/> sets to something that is not a geodetic point:
        /// a <see cref="PickableGeoPoint"/> is <c>[lat, lon]</c> with |lat| ≤ 90 and |lon| ≤ 180. 📐 Measured live: a local <c>[y, x]</c>
        /// (<c>[-195, 720]</c>) was accepted, then the geo transform's <c>ToCartesian</c> threw on the brain and the order vanished without a
        /// word — so the sender refuses it here, named, like a missing <c>[Required]</c> field.</summary>
        public static IReadOnlyList<(OrderField Field, string Why)> MalformedIn(OrderInfo order, JsonObject? json)
        {
            if (json == null) return Array.Empty<(OrderField, string)>();
            List<(OrderField, string)>? bad = null;
            foreach (var f in order.Fields)
            {
                if (f.Kind != OrderFieldKind.MapPoint) continue;
                JsonNode? value = null;
                foreach (var kv in json)
                    if (string.Equals(kv.Key, f.Name, StringComparison.OrdinalIgnoreCase)) { value = kv.Value; break; }
                if (value == null) continue;   // absent: MissingIn's question
                string? why = null;
                // ⭐ S0 item 5 (SR-135): a place is LOCAL METRES [x, y(, z)] — or an authored reference ("@Key" / a GUID / {…}) a person wrote.
                if (value is JsonArray a)
                {
                    if (a.Count is not (2 or 3)) why = "is not [x, y, z] local metres";
                    else foreach (var n in a) if (!TryNumber(n, out _)) { why = "is not numbers [x, y, z] (local metres)"; break; }
                }
                else if (value is not (JsonValue or JsonObject)) why = "is not [x, y, z] local metres"; 
                if (why != null) (bad ??= new List<(OrderField, string)>()).Add((f, why));
            }
            return bad ?? (IReadOnlyList<(OrderField, string)>)Array.Empty<(OrderField, string)>();

            static bool TryNumber(JsonNode? n, out double d)
            {
                d = 0;
                return n is JsonValue v && (v.TryGetValue(out d) || (v.TryGetValue(out long l) && (d = l) == l) || (v.TryGetValue(out int i) && (d = i) == i));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2148</c> (F6, P5-b) — an order on its way: <paramref name="given"/> (explicit JSON, may be null), then the gesture's
        /// <paramref name="context"/> fills a missing <c>[Required]</c> field of its kind when exactly one such field is missing, then
        /// (⭐ <c>CE-2149</c>) the unit's <paramref name="designation"/>s the same way. Explicit values always win.
        /// <paramref name="send"/> is what <see cref="OrderDraft.Send"/> calls.
        /// </summary>
        public static OrderDraft Draft(OrderInfo order, IReadOnlyList<int> units, OrderContext context,
            Func<string, IReadOnlyList<OrderResult>> send, JsonObject? given = null,
            Func<int, DesignationKind, JsonNode?>? designation = null)
        {
            var json = given != null ? (JsonObject)given.DeepClone() : new JsonObject();
            // ⭐ CE-2149 (§13.3) — a clicked ENTITY fills a target, never a route or a sector; a clicked point fills a point.
            Fill(DesignationKind.Target, context.Entity is int e && e != 0 ? JsonValue.Create(e) : null);
            Fill(DesignationKind.MapPoint, context.Point?.DeepClone());
            // ⭐ CE-2149 (F7 stage 1) — then the unit's standing designations, for an operator's draft of ONE unit (the per-unit store
            //   cannot speak for several); explicit values and the gesture already won above.
            if (designation != null && units.Count == 1)
                foreach (DesignationKind kind in Enum.GetValues(typeof(DesignationKind)))
                    if (OneMissing(kind) != null) Fill(kind, designation(units[0], kind));
            return new OrderDraft(units, order, json, MissingIn(order, json), send);

            OrderField? OneMissing(DesignationKind kind)
            {
                var candidates = MissingIn(order, json).Where(f => OrderDesignations.KindOf(f) == kind).ToArray();
                return candidates.Length == 1 ? candidates[0] : null;
            }

            void Fill(DesignationKind kind, JsonNode? value)
            {
                if (value != null && OneMissing(kind) is { } field) json[field.Name] = value;
            }
        }

        public static bool TryGetById(int actionId, out OrderInfo order)
        {
            var all = Orders;
            int i = actionId - ActionBase;
            order = i >= 0 && i < all.Count ? all[i] : null!;
            return order != null;
        }

        /// <summary>The order named <paramref name="name"/> (case-insensitive).</summary>
        public static bool TryGetByName(string name, out OrderInfo order)
        {
            order = Orders.FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase))!;
            return order != null;
        }

        /// <summary>The order a map gesture issues (<see cref="OrderGesture"/>), or null.</summary>
        public static OrderInfo? ByGesture(OrderGesture gesture)
            => gesture == OrderGesture.None ? null : Orders.FirstOrDefault(o => o.Gesture == gesture);

        /// <summary>How <paramref name="order"/> resolves for an entity of type <paramref name="dis"/> — the receiver's own answer (§8).</summary>
        /// <remarks>⭐ CE-4972 (LC-46) — through <see cref="Hrot.Core.Tkb.ResolutionRoutingTable.Default"/> as a physical unit, as the receiver
        /// (<c>TacticalIntentResolutionSystem</c>) does: the name rule first, then the physical fallback rows (X2-C2). ⛔ It asked the name rule only, so a
        /// squad (no <c>InfantrySquadDefend</c>; its Defend is the row <c>InfantrySquad · Defend ⇒ SquadDefend</c>) was offered no Defend.</remarks>
        public static OrderResolver.Result Resolve(DISEntityType dis, string order)
        {
            var registry = ParamsDtoRegistry.Default;
            return Hrot.Core.Tkb.ResolutionRoutingTable.Default.Resolve(EntityClassTable.Default, dis, Fdp.Toolkit.Aggregate.AggregateResolution.Physical, order,
                n => registry.TryGetBehavior(n, out _));
        }

        /// <summary>⭐ D4-D — the orders an entity of type <paramref name="dis"/> fulfils, in name order.</summary>
        public static IReadOnlyList<OrderInfo> OfferedFor(DISEntityType dis)
            => Orders.Where(o => Resolve(dis, o.Name).Outcome == OrderResolution.Resolved).ToList();
    }
}
