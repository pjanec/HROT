using System;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Weather;

namespace Fdp.Toolkit.Replication
{
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    // ⭐⭐ The AUTHORED types — what a PERSON writes (params DTOs, trigger when / do args, macro params): the resolved answer PLUS
    // the RefSpec saying how it was written. 📄 docs/DESIGN_Scenario_Rules.md §9.8.0 / §9.8.8 SR-140 / §9.8.9 SR-141 / §9.8.4 SR-134.
    // Code-written data uses the INTERNAL types (EntityRef, WorldPoint, WorldRotation, Bearing) — ⛔ never a *Link in a component.
    //
    // JSON (SR-138, S0 as-built): the SHAPE says the form — no "kind" field — and the writer picks the shape from the VALUE's state:
    //   not authored by reference      ⇒ the bare answer (a number / [x,y,z]) — unchanged for every existing client and file
    //   authored, not resolved yet     ⇒ the authored text ("@BlueHQ" / a GUID) — what a hand-written file holds
    //   authored AND resolved          ⇒ both, {"NetworkId": n, "Ref": "@BlueHQ"} — so resolution can rewrite a params JSON in place and
    //                                    the behaviour still reads the answer; a diagnostics dump shows both; every form reads back.
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// ⭐⭐ An AUTHORED reference to an entity: the resolved <see cref="EntityRef"/> (behaviour code reads <see cref="Ref"/>) plus how a
    /// person wrote it (<see cref="Spec"/> — a GUID = this exact entity, <c>"@Key"</c> = whatever entity has that key here, or a bare
    /// network id). Resolution FILLS <see cref="Ref"/> and KEEPS <see cref="Spec"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [JsonConverter(typeof(EntityLinkJsonConverter))]
    [DebuggerDisplay("{ToString(),nq}")]
    public readonly struct EntityLink : IEquatable<EntityLink>
    {
        /// <summary>The resolved answer (<see cref="EntityRef.None"/> until resolved, or when nothing is referenced).</summary>
        public readonly EntityRef Ref;
        /// <summary>How it was authored (<see cref="RefSpec.None"/> = a bare network id).</summary>
        public readonly RefSpec Spec;

        public EntityLink(EntityRef reference, RefSpec spec) { Ref = reference; Spec = spec; }
        public EntityLink(EntityRef reference) { Ref = reference; Spec = default; }

        /// <summary>Nothing referenced.</summary>
        public static EntityLink None => default;

        /// <summary><c>true</c> when neither an answer nor an authored form is present.</summary>
        public bool IsNone => Ref.IsNone && Spec.IsNone;

        /// <summary>The same authored form with a new answer (what resolution and remapping produce).</summary>
        public EntityLink WithRef(EntityRef reference) => new(reference, Spec);

        /// <summary>⭐ CE-4769 — the same answer written as another reference form.</summary>
        public EntityLink WithSpec(RefSpec spec) => new(Ref, spec);

        /// <summary>⭐ SR-168 — this <c>"^param"</c> binding takes <paramref name="value"/>'s answer and KEEPS its form (the binder, SR-164).</summary>
        public EntityLink BoundTo(EntityLink value) => new(value.Ref, Spec.WithBound(value.Spec.Effective));

        /// <summary>⭐ CE-4210 MA-2 — this link written as the binding <c>"^name"</c> (the Param form), its live answer kept: what the editor writes when a field is fed from a param.</summary>
        public EntityLink BindToParam(string name) => new(Ref, RefSpec.ByParam(name).WithBound(Spec.Effective));

        /// <summary>⭐ CE-4210 MA-2 — the binding removed: the link as a bare id of its live answer (the literal stays). A link that is not bound is returned as it is.</summary>
        public EntityLink UnbindParam() => Spec.Form == RefForm.Param ? new EntityLink(Ref) : this;

        /// <summary>A link written as a bare reference (code → param: the picker's id pick, a test, a migration).</summary>
        public static implicit operator EntityLink(EntityRef reference) => new(reference);

        /// <summary>⛔ Explicit: reading the answer drops the authored form — say so at the call site (<c>link.Ref</c> reads better).</summary>
        public static explicit operator EntityRef(EntityLink link) => link.Ref;

        public bool Equals(EntityLink other) => Ref == other.Ref && Spec == other.Spec;
        public override bool Equals(object? obj) => obj is EntityLink l && Equals(l);
        public override int GetHashCode() => HashCode.Combine(Ref, Spec);
        public static bool operator ==(EntityLink a, EntityLink b) => a.Equals(b);
        public static bool operator !=(EntityLink a, EntityLink b) => !a.Equals(b);

        /// <summary><c>@BlueHQ → #9812</c> · <c>@BlueHQ → unresolved</c> · <c>#9812</c> · <c>(none)</c>.</summary>
        public override string ToString()
            => Spec.IsNone ? Ref.ToString() : $"{Spec} → " + (Ref.IsNone ? "unresolved" : Ref.ToString());
    }

    /// <summary>
    /// ⭐⭐ An AUTHORED place: the resolved <see cref="WorldPoint"/> (<see cref="Local"/>, local metres) plus how it was written —
    /// coordinates (<see cref="RefSpec.None"/>; relocated with a macro) or an entity's position (<c>"@Key"</c> / a GUID; resolved into
    /// <see cref="Local"/> ONCE when assigned, never relocated — SR-130 / SR-131). ⛔ No geodetic form (SR-135): lat / lon is the outer edge's.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [JsonConverter(typeof(PointLinkJsonConverter))]
    [DebuggerDisplay("{ToString(),nq}")]
    public readonly struct PointLink : IEquatable<PointLink>
    {
        /// <summary>The place, local metres (the answer).</summary>
        public readonly WorldPoint Local;
        /// <summary>How it was authored (<see cref="RefSpec.None"/> = coordinates).</summary>
        public readonly RefSpec Spec;

        public PointLink(WorldPoint local, RefSpec spec) { Local = local; Spec = spec; }
        public PointLink(WorldPoint local) { Local = local; Spec = default; }

        /// <summary>The same authored form with a new answer.</summary>
        public PointLink WithLocal(WorldPoint local) => new(local, Spec);

        /// <summary>⭐ CE-4769 — the same place written as another reference form.</summary>
        public PointLink WithSpec(RefSpec spec) => new(Local, spec);

        /// <summary>⭐ SR-168 — this <c>"^param"</c> binding takes <paramref name="value"/>'s place and KEEPS its form (the binder, SR-164).
        /// ⭐ Not relocated afterwards: a value that came in through a param belongs to the world outside the macro (SR-131).</summary>
        public PointLink BoundTo(PointLink value) => new(value.Local, Spec.WithBound(value.Spec.Effective));

        /// <summary>⭐ CE-4210 MA-2 — this place written as the binding <c>"^name"</c>, its live answer kept.</summary>
        public PointLink BindToParam(string name) => new(Local, RefSpec.ByParam(name).WithBound(Spec.Effective));

        /// <summary>⭐ CE-4210 MA-2 — the binding removed: the place as plain coordinates (the literal stays).</summary>
        public PointLink UnbindParam() => Spec.Form == RefForm.Param ? new PointLink(Local) : this;

        /// <summary>Coordinates written as a literal (a picked map point, a test, a migration).</summary>
        public static implicit operator PointLink(WorldPoint local) => new(local);
        /// <inheritdoc cref="op_Implicit(WorldPoint)"/>
        public static implicit operator PointLink(Vector3 local) => new(local);
        /// <summary>The place — the authored form is not part of the answer, so reading it is implicit (the ~40 behaviour sites keep compiling).</summary>
        public static implicit operator WorldPoint(PointLink link) => link.Local;
        /// <inheritdoc cref="op_Implicit(PointLink)"/>
        public static implicit operator Vector3(PointLink link) => link.Local;

        public bool Equals(PointLink other) => Local == other.Local && Spec == other.Spec;
        public override bool Equals(object? obj) => obj is PointLink p && Equals(p);
        public override int GetHashCode() => HashCode.Combine(Local, Spec);
        public static bool operator ==(PointLink a, PointLink b) => a.Equals(b);
        public static bool operator !=(PointLink a, PointLink b) => !a.Equals(b);

        public override string ToString() => Spec.IsNone ? Local.ToString() : $"{Spec} → {Local}";
    }

    /// <summary>
    /// ⭐⭐ An AUTHORED area — one type for every shape (SR-134): a circle (<see cref="Center"/> + radius in <see cref="Size"/>.X), a rotated
    /// rectangle (<see cref="Center"/> + width × length in <see cref="Size"/>, <see cref="Heading"/> the compass direction of its length), or
    /// an AREA ENTITY (<c>"@Village"</c> / a GUID / an id — its <c>EditablePolyline</c> outline; resolved into <see cref="Area"/>).
    /// ⭐ ONE containment for every user: <see cref="Contains"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [JsonConverter(typeof(AreaLinkJsonConverter))]
    [DebuggerDisplay("{ToString(),nq}")]
    public readonly struct AreaLink : IEquatable<AreaLink>
    {
        /// <summary>The area entity (entity form; the answer once resolved).</summary>
        public readonly EntityRef Area;
        /// <summary>The form: <see cref="RefForm.Circle"/> / <see cref="RefForm.Rectangle"/> / <see cref="RefForm.Exact"/> / <see cref="RefForm.Key"/>; <see cref="RefForm.None"/> with <see cref="Area"/> set = a bare id.</summary>
        public readonly RefSpec Spec;
        /// <summary>The shape's centre, local metres (circle / rectangle).</summary>
        public readonly WorldPoint Center;
        /// <summary>Rectangle: X = width (across the heading), Y = length (along it), metres · circle: X = radius.</summary>
        public readonly Vector2 Size;
        /// <summary>Rectangle: the compass direction of its length (0 = north).</summary>
        public readonly Bearing Heading;

        private AreaLink(EntityRef area, RefSpec spec, WorldPoint center, Vector2 size, Bearing heading)
        { Area = area; Spec = spec; Center = center; Size = size; Heading = heading; }

        /// <summary>A circle of <paramref name="radius"/> metres around <paramref name="center"/>.</summary>
        public static AreaLink Circle(WorldPoint center, float radius)
            => new(default, RefSpec.Shape(RefForm.Circle), center, new Vector2(radius, 0f), default);

        /// <summary>A rectangle <paramref name="width"/> × <paramref name="length"/> metres around <paramref name="center"/>, its length along <paramref name="heading"/>.</summary>
        public static AreaLink Rectangle(WorldPoint center, float width, float length, Bearing heading)
            => new(default, RefSpec.Shape(RefForm.Rectangle), center, new Vector2(width, length), heading);

        /// <summary>An area entity, written as <paramref name="spec"/> (a key / GUID) and/or already resolved to <paramref name="area"/>.</summary>
        public static AreaLink OfEntity(EntityRef area, RefSpec spec = default)
            => spec.Form is RefForm.Circle or RefForm.Rectangle ? throw new ArgumentException("an entity area is written as a key, a GUID or an id", nameof(spec))
                                                                : new(area, spec, default, default, default);

        /// <summary>⭐ CE-4210 MA-2 — this area (a shape or an area entity) written as the binding <c>"^name"</c>, its live answer and form kept.</summary>
        public AreaLink BindToParam(string name) => WithParam(RefSpec.ByParam(name));

        /// <summary>⭐ CE-4210 MA-2 — the binding removed, the shape / area entity kept as the literal. A value that is not bound is returned as it is.</summary>
        public AreaLink UnbindParam() => Spec.Form != RefForm.Param ? this : Spec.Effective is RefForm.Circle or RefForm.Rectangle ? WithoutParam() : new(Area, default, default, default, default);

        /// <summary>The same authored form with a new area entity answer.</summary>
        public AreaLink WithArea(EntityRef area) => new(area, Spec, Center, Size, Heading);

        /// <summary>⭐ CE-4769 — the same area (answer, placement) written as another reference form (the macro rebase: a local key / GUID → this instance's child GUID).</summary>
        public AreaLink WithSpec(RefSpec spec) => new(Area, spec, Center, Size, Heading);

        /// <summary>The same shape moved / turned (relocation): a new centre and heading, the size kept.</summary>
        public AreaLink WithPlacement(WorldPoint center, Bearing heading) => new(Area, Spec, center, Size, heading);

        /// <summary>⭐ SR-168 — this <c>"^param"</c> binding takes <paramref name="value"/> (a shape or an area entity) and KEEPS its form;
        /// <see cref="RefSpec.Bound"/> records which, so <see cref="IsShape"/> and <see cref="Contains"/> read it as that.</summary>
        public AreaLink BoundTo(AreaLink value)
            => new(value.Area, Spec.WithBound(value.Spec.Effective), value.Center, value.Size, value.Heading);

        /// <summary><c>true</c> for a circle or a rectangle (the shape is in the value — authored, or a param bound to one); <c>false</c> for an area entity.</summary>
        public bool IsShape => Spec.Effective is RefForm.Circle or RefForm.Rectangle;

        /// <summary><c>true</c> for a shape WRITTEN in this value (a literal) — what relocation moves; a shape that came in through a param does not move (SR-131).</summary>
        public bool IsLiteralShape => Spec.Form is RefForm.Circle or RefForm.Rectangle;

        /// <summary><c>true</c> when nothing is described.</summary>
        public bool IsNone => !IsShape && Area.IsNone && Spec.IsNone;

        /// <summary>
        /// ⭐⭐ Whether <paramref name="point"/> (its XY; heights ignored) is inside — the ONE area containment (SR-134): the circle and
        /// rectangle maths here, an area entity through <see cref="WeatherField.AreaEntityContains"/> (its outline + the even-odd test).
        /// An unresolved or vanished area entity contains nothing.
        /// </summary>
        public bool Contains(EntityRepository? world, Vector3 point)
        {
            var d = new Vector2(point.X - Center.X, point.Y - Center.Y);
            switch (Spec.Effective)
            {
                case RefForm.Circle:
                    return d.LengthSquared() <= Size.X * Size.X;
                case RefForm.Rectangle:
                {
                    float rad = Heading.Degrees * (MathF.PI / 180f);
                    var along  = new Vector2(MathF.Sin(rad), MathF.Cos(rad));    // compass: 0 = +Y (north), 90 = +X (east)
                    var across = new Vector2(along.Y, -along.X);
                    return MathF.Abs(Vector2.Dot(d, across)) <= Size.X * 0.5f && MathF.Abs(Vector2.Dot(d, along)) <= Size.Y * 0.5f;
                }
                default:
                    if (world is null || Area.IsNone) return false;
                    var e = Area.Resolve(world);
                    return !e.IsNull && WeatherField.AreaEntityContains(world, e, new Vector2(point.X, point.Y));
            }
        }

        /// <summary>
        /// ⭐ G-8 (DESIGN_Scenario_Rules §00.12, CE-4230) — the area's BOUNDING CIRCLE, what a remote HUD draws without the area's definition: a circle as authored; a rectangle's centre and half diagonal;
        /// an area entity's outline from its centroid (+ the entity's position) to its farthest vertex. An unresolved / outline-less area entity gives (0,0,0) and radius 0.
        /// </summary>
        public void BoundingCircle(EntityRepository? world, out WorldPoint center, out float radius)
        {
            switch (Spec.Effective)
            {
                case RefForm.Circle: center = Center; radius = Size.X; return;
                case RefForm.Rectangle: center = Center; radius = 0.5f * MathF.Sqrt(Size.X * Size.X + Size.Y * Size.Y); return;
            }
            center = default; radius = 0f;
            if (world is null || Area.IsNone) return;
            var e = Area.Resolve(world);
            if (e.IsNull || !WeatherField.TryOutline(world, e, out var outline) || !world.HasComponent<SimTransform>(e)) return;
            var origin = world.GetComponentRO<SimTransform>(e).Position;
            var pts = outline.Points;   // the outline is relative to the entity's position; a centroid moves with its polygon
            var c = WeatherField.Centroid(pts);
            float max = 0f;
            for (int i = 0; i < pts.Count; i++) max = MathF.Max(max, Vector2.Distance(c, pts[i]));
            center = new WorldPoint(c.X + origin.X, c.Y + origin.Y, origin.Z); radius = max;
        }

        /// <summary>The bound shape as a literal (a param binding's display / writer).</summary>
        internal AreaLink WithoutParam() => Spec.Effective is RefForm.Circle or RefForm.Rectangle
            ? new(default, RefSpec.Shape(Spec.Effective), Center, Size, Heading) : this;

        /// <summary>A shape read back WITH its <c>"^param"</c> binding (the writer's <c>{"circle": …, "Ref": "^area"}</c>).</summary>
        internal AreaLink WithParam(RefSpec param) => new(Area, param.WithBound(Spec.Effective), Center, Size, Heading);

        public bool Equals(AreaLink other)
            => Area == other.Area && Spec == other.Spec && Center == other.Center && Size == other.Size && Heading.Equals(other.Heading);
        public override bool Equals(object? obj) => obj is AreaLink a && Equals(a);
        public override int GetHashCode() => HashCode.Combine(Area, Spec, Center, Size, Heading);
        public static bool operator ==(AreaLink a, AreaLink b) => a.Equals(b);
        public static bool operator !=(AreaLink a, AreaLink b) => !a.Equals(b);

        public override string ToString() => Spec.Form switch
        {
            RefForm.Param when IsShape => $"{Spec} → " + WithoutParam().ToString(),
            RefForm.Circle    => $"circle r={Size.X:0.#} m at {Center}",
            RefForm.Rectangle => $"rect {Size.X:0.#}×{Size.Y:0.#} m at {Center}, {Heading}",
            RefForm.None      => Area.ToString(),
            _                 => $"{Spec} → " + (Area.IsNone ? "unresolved" : Area.ToString()),
        };
    }

    // ── the converters ─────────────────────────────────────────────────────────────────────────────────────────────────────

    internal static class LinkJson
    {
        /// <summary>The authored TEXT of a string token — <c>"@Key"</c> or a GUID — or a loud <see cref="JsonException"/>.</summary>
        public static RefSpec Spec(string? text, string type)
        {
            try
            {
                if (RefSpec.TryParse(text, out var spec)) return spec;
            }
            catch (ArgumentException ex) { throw new JsonException($"{type}: {ex.Message}", ex); }
            throw new JsonException($"{type}: '{text}' is neither \"@Key\", \"^param\" nor an entity GUID.");
        }

        public static int ReadId(ref Utf8JsonReader reader, string type) => reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetInt32(),
            JsonTokenType.Null   => 0,
            JsonTokenType.String when int.TryParse(reader.GetString(), out int n) => n,
            _ => throw new JsonException($"{type}: expected a network id, saw {reader.TokenType}."),
        };
    }

    /// <summary><see cref="EntityLink"/>: a number (a bare id) · <c>"@Key"</c> · a GUID · <c>{"NetworkId": n, "Ref": "@Key"}</c> (both) · <c>null</c>.</summary>
    public sealed class EntityLinkJsonConverter : JsonConverter<EntityLink>
    {
        public override EntityLink Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:   return EntityLink.None;
                case JsonTokenType.Number: return new EntityLink(new EntityRef(reader.GetInt32()));
                case JsonTokenType.String:
                    var s = reader.GetString();
                    if (string.IsNullOrWhiteSpace(s)) return EntityLink.None;
                    if (int.TryParse(s, out int id)) return new EntityLink(new EntityRef(id));
                    return new EntityLink(EntityRef.None, LinkJson.Spec(s, nameof(EntityLink)));
                case JsonTokenType.StartObject:
                    int nid = 0; RefSpec spec = default;
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                    {
                        if (reader.TokenType != JsonTokenType.PropertyName) continue;
                        string name = reader.GetString()!;
                        reader.Read();
                        if (name.Equals("NetworkId", StringComparison.OrdinalIgnoreCase)) nid = LinkJson.ReadId(ref reader, nameof(EntityLink));
                        else if (name.Equals("Ref", StringComparison.OrdinalIgnoreCase) && reader.TokenType == JsonTokenType.String)
                            spec = LinkJson.Spec(reader.GetString(), nameof(EntityLink));
                        else reader.Skip();
                    }
                    return new EntityLink(new EntityRef(nid), spec);
                default:
                    throw new JsonException($"EntityLink: unexpected {reader.TokenType}.");
            }
        }

        public override void Write(Utf8JsonWriter writer, EntityLink value, JsonSerializerOptions options)
        {
            if (value.Spec.IsNone) { writer.WriteNumberValue(value.Ref.NetworkId); return; }
            if (value.Ref.IsNone)  { writer.WriteStringValue(value.Spec.ToString()); return; }
            writer.WriteStartObject();
            writer.WriteNumber("NetworkId", value.Ref.NetworkId);
            writer.WriteString("Ref", value.Spec.ToString());
            writer.WriteEndObject();
        }
    }

    /// <summary><see cref="PointLink"/>: <c>[x, y, z]</c> (coordinates — the options' own <see cref="Vector3"/> form) · <c>"@Key"</c> · a GUID · <c>{"Local": [x, y, z], "Ref": "@Key"}</c> (both).</summary>
    public sealed class PointLinkJsonConverter : JsonConverter<PointLink>
    {
        public override PointLink Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:       return default;
                case JsonTokenType.StartArray: return new PointLink(ReadLocal(ref reader));
                case JsonTokenType.String:     return new PointLink(default, LinkJson.Spec(reader.GetString(), nameof(PointLink)));
                case JsonTokenType.StartObject:
                    Vector3 local = default; RefSpec spec = default;
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                    {
                        if (reader.TokenType != JsonTokenType.PropertyName) continue;
                        string name = reader.GetString()!;
                        reader.Read();
                        if (name.Equals("Local", StringComparison.OrdinalIgnoreCase)) local = ReadLocal(ref reader);
                        else if (name.Equals("Ref", StringComparison.OrdinalIgnoreCase) && reader.TokenType == JsonTokenType.String)
                            spec = LinkJson.Spec(reader.GetString(), nameof(PointLink));
                        else reader.Skip();
                    }
                    return new PointLink(local, spec);
                default:
                    throw new JsonException($"PointLink: unexpected {reader.TokenType} (a point is [x, y, z], \"@Key\" or an entity GUID).");
            }
        }

        /// <summary>
        /// ⭐ CE-4575 (X-9) — local metres <c>[x, y]</c> or <c>[x, y, z]</c> (⭐ CE-3713: <c>[x, y]</c> ⇒ z = <see cref="WorldPoint.HeightNotGiven"/>, resolved by the order), the form every sender
        /// writes and the send-time check accepts (<c>OrderMenu.MalformedIn</c>). 📐 It went through the options' <c>Vector3</c> reader, which
        /// takes exactly three numbers ⇒ a two-number point passed the sender's check and then threw on the brain while the order answered ok.
        /// </summary>
        private static Vector3 ReadLocal(ref Utf8JsonReader reader)
        {
            if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("PointLink: a local point is [x, y] or [x, y, z] (metres).");
            Span<float> v = stackalloc float[3];
            int n = 0;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                if (reader.TokenType != JsonTokenType.Number || n == 3)
                    throw new JsonException("PointLink: a local point is [x, y] or [x, y, z] (metres).");
                v[n++] = reader.GetSingle();
            }
            if (n < 2) throw new JsonException("PointLink: a local point is [x, y] or [x, y, z] (metres).");
            return new Vector3(v[0], v[1], n == 3 ? v[2] : WorldPoint.HeightNotGiven);   // ⭐ CE-3713 (R-3150) — [x, y]: the height NOT GIVEN (0 is a real height)
        }

        /// <summary>
        /// ⭐ CE-4974 (walk 4) — the point is written as <c>[x, y, z]</c> WHATEVER the options, because <see cref="ReadLocal"/> reads exactly that and nothing else.
        /// 📐 It went through the options' <c>Vector3</c> writer: under options with no array converter (StructEdit's deep clone of a non-blittable params DTO —
        /// <c>BoxedStructEditBuffer</c>, plain <c>IncludeFields</c>) that wrote <c>{"X":…,"Y":…,"Z":…}</c>, which <see cref="Read"/> skips ⇒ a saved squad Defend's
        /// Position re-opened in the Orders tab as <c>0, 0, 0</c> and an Apply stored it. The same writer the usual options use ⇒ identical text there.
        /// </summary>
        private static readonly Fdp.Core.Serialization.Converters.Vector3ArrayConverter LocalWriter = new();

        /// <summary>⭐ CE-3713 — a point whose height was not given is written back as <c>[x, y]</c> (the sentinel never reaches a file).</summary>
        private static void WriteLocal(Utf8JsonWriter writer, WorldPoint local, JsonSerializerOptions options)
        {
            if (local.HasHeight) { LocalWriter.Write(writer, (Vector3)local, options); return; }
            writer.WriteStartArray(); writer.WriteNumberValue(local.X); writer.WriteNumberValue(local.Y); writer.WriteEndArray();
        }

        public override void Write(Utf8JsonWriter writer, PointLink value, JsonSerializerOptions options)
        {
            if (value.Spec.IsNone) { WriteLocal(writer, value.Local, options); return; }
            if (value.Local == WorldPoint.Zero) { writer.WriteStringValue(value.Spec.ToString()); return; }   // not resolved yet
            writer.WriteStartObject();
            writer.WritePropertyName("Local");
            WriteLocal(writer, value.Local, options);
            writer.WriteString("Ref", value.Spec.ToString());
            writer.WriteEndObject();
        }
    }

    /// <summary>
    /// <see cref="AreaLink"/>: <c>{"circle": {"center": [x, y, z], "radius": r}}</c> · <c>{"rect": {"center": …, "size": [w, l], "heading": h}}</c>
    /// · an area entity <c>"@Key"</c> / a GUID / a number · <c>{"Area": n, "Ref": "@Key"}</c> (both) · <c>null</c>.
    /// </summary>
    public sealed class AreaLinkJsonConverter : JsonConverter<AreaLink>
    {
        public override AreaLink Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:   return default;
                case JsonTokenType.Number: return AreaLink.OfEntity(new EntityRef(reader.GetInt32()));
                case JsonTokenType.String:
                    var s = reader.GetString();
                    if (int.TryParse(s, out int id)) return AreaLink.OfEntity(new EntityRef(id));
                    return AreaLink.OfEntity(EntityRef.None, LinkJson.Spec(s, nameof(AreaLink)));
                case JsonTokenType.StartObject:
                    int area = 0; RefSpec spec = default; AreaLink? shape = null;
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                    {
                        if (reader.TokenType != JsonTokenType.PropertyName) continue;
                        string name = reader.GetString()!;
                        reader.Read();
                        if (name.Equals("circle", StringComparison.OrdinalIgnoreCase)) shape = ReadShape(ref reader, options, RefForm.Circle);
                        else if (name.Equals("rect", StringComparison.OrdinalIgnoreCase)) shape = ReadShape(ref reader, options, RefForm.Rectangle);
                        else if (name.Equals("Area", StringComparison.OrdinalIgnoreCase)) area = LinkJson.ReadId(ref reader, nameof(AreaLink));
                        else if (name.Equals("Ref", StringComparison.OrdinalIgnoreCase) && reader.TokenType == JsonTokenType.String)
                            spec = LinkJson.Spec(reader.GetString(), nameof(AreaLink));
                        else reader.Skip();
                    }
                    if (shape is { } sh) return spec.Form == RefForm.Param ? sh.WithParam(spec) : sh;   // SR-168: a bound shape + its binding
                    return AreaLink.OfEntity(new EntityRef(area), spec);
                default:
                    throw new JsonException($"AreaLink: unexpected {reader.TokenType}.");
            }
        }

        private static AreaLink ReadShape(ref Utf8JsonReader reader, JsonSerializerOptions options, RefForm form)
        {
            if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException($"AreaLink: a {form} is an object.");
            Vector3 center = default; float radius = 0, heading = 0; Vector2 size = default;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (reader.TokenType != JsonTokenType.PropertyName) continue;
                string name = reader.GetString()!.ToLowerInvariant();
                reader.Read();
                switch (name)
                {
                    case "center":  center  = JsonSerializer.Deserialize<Vector3>(ref reader, options); break;
                    case "radius":  radius  = reader.GetSingle(); break;
                    case "size":    size    = JsonSerializer.Deserialize<Vector2>(ref reader, options); break;
                    case "heading": heading = reader.GetSingle(); break;
                    default:        reader.Skip(); break;
                }
            }
            return form == RefForm.Circle ? AreaLink.Circle(center, radius) : AreaLink.Rectangle(center, size.X, size.Y, heading);
        }

        public override void Write(Utf8JsonWriter writer, AreaLink value, JsonSerializerOptions options)
        {
            // ⭐ SR-168 — a "^param" bound to a SHAPE: the shape (the live value) PLUS the binding, so the next load re-binds it.
            if (value.Spec.Form == RefForm.Param && value.IsShape)
            {
                WriteShape(writer, value.WithoutParam(), options, value.Spec.ToString());
                return;
            }
            switch (value.Spec.Form)
            {
                case RefForm.Circle:
                case RefForm.Rectangle:
                    WriteShape(writer, value, options, null);
                    return;
                case RefForm.None:
                    if (value.Area.IsNone) writer.WriteNullValue(); else writer.WriteNumberValue(value.Area.NetworkId);
                    return;
                default:
                    if (value.Area.IsNone) { writer.WriteStringValue(value.Spec.ToString()); return; }
                    writer.WriteStartObject();
                    writer.WriteNumber("Area", value.Area.NetworkId);
                    writer.WriteString("Ref", value.Spec.ToString());
                    writer.WriteEndObject();
                    return;
            }
        }

        private static void WriteShape(Utf8JsonWriter writer, AreaLink shape, JsonSerializerOptions options, string? paramRef)
        {
            writer.WriteStartObject();
            writer.WritePropertyName(shape.Spec.Form == RefForm.Circle ? "circle" : "rect");
            writer.WriteStartObject();
            writer.WritePropertyName("center"); JsonSerializer.Serialize(writer, (Vector3)shape.Center, options);
            if (shape.Spec.Form == RefForm.Circle) writer.WriteNumber("radius", shape.Size.X);
            else
            {
                writer.WritePropertyName("size"); JsonSerializer.Serialize(writer, shape.Size, options);
                writer.WriteNumber("heading", shape.Heading.Degrees);
            }
            writer.WriteEndObject();
            if (paramRef is not null) writer.WriteString("Ref", paramRef);
            writer.WriteEndObject();
        }
    }
}
