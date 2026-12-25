using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using StructEdit.Core;
using StructEdit.Core.Attributes;
using StructEdit.Core.Bindings;
using StructEdit.Core.Memory;
using StructEdit.Core.Plugins;
using StructEdit.Core.UnionSupport;

namespace StructEdit.Reflection;

/// <summary>
/// Reflection-based <see cref="IEditDocumentBuilder"/> that scans public fields and properties
/// once per session and builds an immutable <see cref="EditDocument"/> tree.
/// </summary>
public sealed class ReflectionEditDocumentBuilder : IEditDocumentBuilder
{
    private readonly IReadOnlyList<IBufferViewProvider> _providers;
    private readonly IReadOnlyDictionary<Type, ICustomFieldEditor> _fieldEditors;

    /// <summary>Creates a builder with no registered providers or field editors.</summary>
    public ReflectionEditDocumentBuilder() : this(Array.Empty<IBufferViewProvider>()) { }

    /// <summary>Creates a builder with the supplied provider list.</summary>
    public ReflectionEditDocumentBuilder(IReadOnlyList<IBufferViewProvider> providers)
        : this(providers, new Dictionary<Type, ICustomFieldEditor>()) { }

    /// <summary>Creates a builder with provider list and custom field editors.</summary>
    public ReflectionEditDocumentBuilder(
        IReadOnlyList<IBufferViewProvider> providers,
        IReadOnlyDictionary<Type, ICustomFieldEditor> fieldEditors)
    {
        _providers = providers ?? Array.Empty<IBufferViewProvider>();
        _fieldEditors = fieldEditors ?? new Dictionary<Type, ICustomFieldEditor>();
    }

    public EditDocument Build(IEditBuffer buffer, Type componentType, EditScope scope, EditContext? context)
    {
        var idAlloc = new IdAllocator(0);
        var fullRoot = BuildNode(buffer, "$", componentType.Name, componentType,
            nativeOffset: 0, fi: null, pi: null, idAlloc, new HashSet<object>(), _providers, _fieldEditors, context);
        var filteredRoot = ApplyScope(fullRoot, scope);
        return new EditDocument(filteredRoot, componentType, scope);
    }

    // ── node construction ──────────────────────────────────────────────────

    private static EditNode BuildNode(
        IEditBuffer buffer,
        string jsonPath,
        string name,
        Type nodeType,
        int nativeOffset,
        FieldInfo? fi,
        PropertyInfo? pi,
        IdAllocator idAlloc,
        HashSet<object> visited,
        IReadOnlyList<IBufferViewProvider> providers,
        IReadOnlyDictionary<Type, ICustomFieldEditor> fieldEditors,
        EditContext? context,
        IValueBinding? explicitBinding = null,
        IValueBinding? parentBinding = null,
        IReadOnlyList<Attribute>? inheritedAttributes = null)
    {
        var node = BuildNodeCore(buffer, jsonPath, name, nodeType, nativeOffset, fi, pi, idAlloc, visited, providers, fieldEditors, context, explicitBinding, parentBinding, inheritedAttributes);
        // ⭐ S8 (docs/DESIGN_Struct_Editor.md §6) — [EditReadOnly] is APPLIED: the member's node and its whole subtree are read-only (the table greys them, ⌖ still works)
        bool readOnly = (fi?.IsDefined(typeof(EditReadOnlyAttribute), true) ?? false) || (pi?.IsDefined(typeof(EditReadOnlyAttribute), true) ?? false);
        return readOnly ? AsReadOnly(node) : node;
    }

    /// <summary>The node and every descendant marked read-only (the tree is immutable: a copy).</summary>
    internal static EditNode AsReadOnly(EditNode node)
    {
        if (node.IsReadOnly && node.Children.Count == 0) return node;
        var kids = new List<EditNode>(node.Children.Count);
        foreach (var c in node.Children) kids.Add(AsReadOnly(c));
        return new EditNode(node.Id, node.Name, node.JsonPath, node.Kind, node.ClrType, node.Binding, kids, node.Metadata, isReadOnly: true);
    }

    private static EditNode BuildNodeCore(
        IEditBuffer buffer,
        string jsonPath,
        string name,
        Type nodeType,
        int nativeOffset,
        FieldInfo? fi,
        PropertyInfo? pi,
        IdAllocator idAlloc,
        HashSet<object> visited,
        IReadOnlyList<IBufferViewProvider> providers,
        IReadOnlyDictionary<Type, ICustomFieldEditor> fieldEditors,
        EditContext? context,
        IValueBinding? explicitBinding,
        IValueBinding? parentBinding,
        IReadOnlyList<Attribute>? inheritedAttributes = null)
    {
        // ⭐ CE-3400 — an ELEMENT of a list / array carries its container member's custom attributes (the picker attributes: <c>[HsmEventPicker]</c> on a <c>List&lt;ushort&gt;</c> names what each element IS), so the
        //   catalogue's field rules match the element nodes too. Only the CUSTOM attributes: a display name / range / read-only of the list is the list's own.
        var metadata = fi == null && pi == null && inheritedAttributes is { Count: > 0 }
            ? new EditNodeMetadata { CustomAttributes = inheritedAttributes }
            : ReadMetadata(fi, pi);
        bool isFixedBuffer = fi?.GetCustomAttribute<FixedBufferAttribute>() != null;
        var kind = isFixedBuffer ? EditNodeKind.FixedBuffer : DetermineKind(nodeType);

        IValueBinding? binding = null;
        List<EditNode>? children = null;

        // Check for custom field editor before the default switch
        if (!isFixedBuffer && fieldEditors.TryGetValue(nodeType, out var customFieldEditor))
        {
            var leafBinding = explicitBinding ?? CreateLeafBinding(buffer, nativeOffset, fi, pi, nodeType, parentBinding);
            if (leafBinding == null)
                return new EditNode(new EditNodeId(idAlloc.Next()), name, jsonPath, EditNodeKind.Unsupported, nodeType);
            var customMetadata = metadata;   // ⭐ CE-4981 (HROT) — an ELEMENT keeps its list's custom attributes here too (CE-3400); ⛔ was ReadMetadata(fi, pi): empty for an element, so a list of entity links lost its picker filter
            var nodeId = new EditNodeId(idAlloc.Next());
            var customNode = customFieldEditor.CreateNode(nodeId, name, jsonPath, leafBinding, customMetadata);
            if (customNode != null)
                return customNode;
        }

        switch (kind)
        {
            case EditNodeKind.Struct:
            case EditNodeKind.Class:
            case EditNodeKind.Record:
                // When building an element node (explicitBinding provided), pass the element
                // binding as parentBinding so leaf fields inside are backed by NestedMemberBinding.
                IValueBinding? childParentBinding = explicitBinding;
                if (childParentBinding == null && (fi != null || pi != null))
                    childParentBinding = CreateLeafBinding(buffer, nativeOffset, fi, pi, nodeType, parentBinding);

                Type actualType = nodeType;
                object? boxedVal = childParentBinding?.GetBoxed();
                if (boxedVal != null)
                    actualType = boxedVal.GetType();

                object cycleKey = (boxedVal != null && !actualType.IsValueType) ? boxedVal : actualType;
                if (visited.Contains(cycleKey))
                {
                    kind = EditNodeKind.Unsupported;
                    binding = childParentBinding;
                    break;
                }

                var newVisited = new HashSet<object>(visited) { cycleKey };

                children = BuildChildren(buffer, jsonPath, actualType, nativeOffset, idAlloc, newVisited,
                    providers, fieldEditors, context,
                    parentBinding: childParentBinding);
                binding = childParentBinding;
                break;

            case EditNodeKind.InlineArray:
            {
                var attr = nodeType.GetCustomAttribute<InlineArrayAttribute>()!;
                var elemType = GetInlineArrayElementType(nodeType);
                if (buffer.IsNative && TryGetSizeOf(elemType, out int elemSize))
                {
                    var cb = new InlineArrayBinding((NativeStructEditBuffer)buffer, nativeOffset, elemType, elemSize, attr.Length);
                    binding = cb;

                    // Provider check: parity with the FixedBuffer path below — an
                    // IBufferViewProvider may claim an [InlineArray] buffer and present a
                    // custom view (e.g. a count-bounded list window) instead of the raw
                    // fixed-count element expansion.
                    if (providers.Count > 0)
                    {
                        var request = new BufferViewRequest
                        {
                            ComponentType = buffer.ComponentType,
                            BufferPath = EditPath.Parse(jsonPath),
                            BufferBinding = cb,
                            ExternalContext = context,
                            Buffer = buffer,
                            NativeOffset = nativeOffset,
                            IdAlloc = idAlloc,
                        };
                        foreach (var provider in providers)
                        {
                            if (provider.CanCreateView(request))
                                return provider.CreateView(request).Node;
                        }
                    }

                    children = BuildArrayElements(buffer, jsonPath, cb, elemType, idAlloc,
                        visited, providers, fieldEditors, context,
                        containerNativeOffset: nativeOffset, elementSize: elemSize, elementAttributes: metadata.CustomAttributes);
                }
                break;
            }

            case EditNodeKind.FixedBuffer:
            {
                var attr = fi!.GetCustomAttribute<FixedBufferAttribute>()!;
                if (buffer.IsNative && TryGetSizeOf(attr.ElementType, out int elemSize))
                {
                    var fixedBinding = new FixedBufferBinding(
                        (NativeStructEditBuffer)buffer, nativeOffset, attr.ElementType, elemSize, attr.Length);
                    binding = fixedBinding;

                    // Provider check: if any provider claims this buffer, return its node instead.
                    if (providers.Count > 0)
                    {
                        var request = new BufferViewRequest
                        {
                            ComponentType = buffer.ComponentType,
                            BufferPath = EditPath.Parse(jsonPath),
                            BufferBinding = fixedBinding,
                            ExternalContext = context,
                            Buffer = buffer,
                            NativeOffset = nativeOffset,
                            IdAlloc = idAlloc,
                        };
                        foreach (var provider in providers)
                        {
                            if (provider.CanCreateView(request))
                                return provider.CreateView(request).Node;
                        }
                    }

                    children = BuildArrayElements(buffer, jsonPath, fixedBinding, fixedBinding.ElementType, idAlloc,
                        visited, providers, fieldEditors, context,
                        containerNativeOffset: nativeOffset, elementSize: elemSize, elementAttributes: metadata.CustomAttributes);
                }
                break;
            }

            case EditNodeKind.DynamicArray:
            {
                var fieldBinding = CreateLeafBinding(buffer, nativeOffset, fi, pi, nodeType, parentBinding); 
                if (fieldBinding != null)
                {
                    var container = fieldBinding.GetBoxed();
                    // ⭐ CE-4981 (HROT, 2026-12-15) — a NULL array is an empty list the user can add to: an empty stand-in container is bound, and the
                    //   binding writes a NEW container back on the first insert (it never writes on its own). ⛔ Was: no binding ⇒ the list drew as
                    //   fixed, with no Add — a Defend order's NoFire areas (`EntityLink[]?`, null by default) could not be given at all.
                    if (container == null && nodeType.IsArray && GetArrayElementType(nodeType) is { } emptyOf)
                        container = Array.CreateInstance(emptyOf, 0);
                    if (container != null)
                    {
                        var elemType = GetArrayElementType(nodeType);
                        var cb = new DynamicArrayBinding(container, fieldBinding, elemType);
                        binding = cb;
                        children = BuildArrayElements(buffer, jsonPath, cb, elemType, idAlloc,
                            visited, providers, fieldEditors, context,
                            containerNativeOffset: -1, elementSize: 0, elementAttributes: metadata.CustomAttributes);
                    }
                }
                break;
            }

            default:
                binding = CreateLeafBinding(buffer, nativeOffset, fi, pi, nodeType, parentBinding);
                break;
        }

        // For element nodes (explicitBinding provided), use it as the binding when not already set.
        if (binding == null && explicitBinding != null)
            binding = explicitBinding;

        return new EditNode(new EditNodeId(idAlloc.Next()), name, jsonPath, kind, nodeType, binding, children, metadata);
    }

    private static List<EditNode> BuildChildren(
        IEditBuffer buffer,
        string parentPath,
        Type parentType,
        int parentNativeOffset,
        IdAllocator idAlloc,
        HashSet<object> visited,
        IReadOnlyList<IBufferViewProvider> providers,
        IReadOnlyDictionary<Type, ICustomFieldEditor> fieldEditors,
        EditContext? context,
        IValueBinding? parentBinding = null)
    {
        var result = new List<EditNode>();
        var flags = BindingFlags.Public | BindingFlags.Instance;

        // public instance fields — skip compiler-generated (backing fields, etc.)
        foreach (var fi in parentType.GetFields(flags))
        {
            if (fi.Name.StartsWith('<') || fi.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
                continue;

            int childOffset = parentNativeOffset;
            if (buffer.IsNative && parentType.IsValueType)
                childOffset += global::Fdp.Core.Layout.ManagedLayout.OffsetOf(parentType, fi.Name);   // ⭐ CE-2044 — the managed offset (sizes were already managed)

            result.Add(BuildNode(buffer, $"{parentPath}.{fi.Name}", fi.Name, fi.FieldType,
                childOffset, fi, null, idAlloc, visited, providers, fieldEditors, context,
                parentBinding: parentBinding));
        }

        // ⭐ CE-1023 — a NATIVE buffer edits an AUTO-property through its compiler-generated backing field (the offset and the
        //   binding), keeping the property's name, path and attributes. ⛔ It skipped properties outright, so a blittable struct
        //   of auto-properties (every behaviour params DTO: FireAtTarget, MoveToLocation, …) opened as an EMPTY document.
        if (buffer.IsNative && parentType.IsValueType)
        {
            foreach (var pi in parentType.GetProperties(flags))
            {
                if (pi.GetIndexParameters().Length > 0 || pi.GetSetMethod(nonPublic: false) == null) continue;
                var backing = parentType.GetField($"<{pi.Name}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
                if (backing == null)
                {
                    // A COMPUTED property (no storage of its own — e.g. a PickableGeoPoint facade over two doubles) on the ROOT
                    // struct: read-modify-write the whole struct through the root binding. ⛔ Deeper ones stay unsupported.
                    if (parentType == buffer.ComponentType && pi.GetMethod != null)
                        result.Add(BuildNode(buffer, $"{parentPath}.{pi.Name}", pi.Name, pi.PropertyType,
                            0, null, pi, idAlloc, visited, providers, fieldEditors, context));   // bound by CreateLeafBinding
                    continue;
                }
                int childOffset = parentNativeOffset
                    + global::Fdp.Core.Layout.ManagedLayout.OffsetOf(parentType, backing.Name);
                result.Add(BuildNode(buffer, $"{parentPath}.{pi.Name}", pi.Name, pi.PropertyType,
                    childOffset, backing, pi, idAlloc, visited, providers, fieldEditors, context,
                    parentBinding: parentBinding));
            }
        }

        // public instance properties with getter — skip indexers and compiler-generated
        if (!buffer.IsNative)
        {
            foreach (var pi in parentType.GetProperties(flags))
            {
                if (pi.GetMethod == null) continue;
                if (!pi.CanWrite || pi.GetSetMethod(nonPublic: false) == null) continue;
                if (pi.GetIndexParameters().Length > 0) continue;
                if (pi.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)) continue;
                if (pi.Name == "EqualityContract") continue; // record internal

                result.Add(BuildNode(buffer, $"{parentPath}.{pi.Name}", pi.Name, pi.PropertyType,
                    0, null, pi, idAlloc, visited, providers, fieldEditors, context,
                    parentBinding: parentBinding));
            }

            // ⭐ CE-4352 — a GET-ONLY map (a managed component's Dictionary, e.g. EgressPublicationState.LastPublishedTickMap): its entries, READ-ONLY —
            //   each "[i]" with its Key and Value — so a double-clicked entry opens its own fields, never an empty form. (A map is not editable here: the
            //   struct editor has no map kind; a write would have to go through the owner's own path.)
            foreach (var pi in parentType.GetProperties(flags))
            {
                if (pi.GetMethod == null || pi.GetIndexParameters().Length > 0) continue;
                if (pi.CanWrite && pi.GetSetMethod(nonPublic: false) != null) continue;   // a settable one is built above
                if (!typeof(System.Collections.IDictionary).IsAssignableFrom(pi.PropertyType)) continue;
                object? owner = parentBinding?.GetBoxed() ?? (parentType == buffer.ComponentType ? buffer.Box() : null);
                if (owner == null) continue;
                System.Collections.IDictionary? map;
                try { map = pi.GetValue(owner) as System.Collections.IDictionary; } catch { map = null; }
                if (map == null) continue;
                result.Add(BuildMapNode($"{parentPath}.{pi.Name}", pi.Name, pi.PropertyType, map, idAlloc));
            }
        }

        return result;
    }

    /// <summary>⭐ CE-4352 — a read-only map node: one <c>[i]</c> per entry (in the map's order), each with its <c>Key</c> and <c>Value</c> (read-only leaves).</summary>
    private static EditNode BuildMapNode(string path, string name, Type mapType, System.Collections.IDictionary map, IdAllocator idAlloc)
    {
        var entries = new List<EditNode>(map.Count);
        int i = 0;
        foreach (System.Collections.DictionaryEntry kv in map)
        {
            string ep = $"{path}[{i}]";
            var key = new EditNode(new EditNodeId(idAlloc.Next()), "Key", ep + ".Key", LeafKindOf(kv.Key?.GetType()), kv.Key?.GetType() ?? typeof(object),
                new ReadOnlyValueBinding(kv.Key), isReadOnly: true);
            var val = new EditNode(new EditNodeId(idAlloc.Next()), "Value", ep + ".Value", LeafKindOf(kv.Value?.GetType()), kv.Value?.GetType() ?? typeof(object),
                new ReadOnlyValueBinding(kv.Value), isReadOnly: true);
            entries.Add(new EditNode(new EditNodeId(idAlloc.Next()), $"[{i}]", ep, EditNodeKind.Struct, typeof(System.Collections.DictionaryEntry),
                new ReadOnlyValueBinding(kv), children: new[] { key, val }, isReadOnly: true));
            i++;
        }
        return new EditNode(new EditNodeId(idAlloc.Next()), name, path, EditNodeKind.Class, mapType, null, children: entries, isReadOnly: true);
    }

    private static EditNodeKind LeafKindOf(Type? t)
        => t == null ? EditNodeKind.Unsupported : t == typeof(string) ? EditNodeKind.String : t == typeof(bool) ? EditNodeKind.Boolean
         : t.IsEnum ? EditNodeKind.Enum : t.IsPrimitive || t == typeof(decimal) ? EditNodeKind.Scalar : EditNodeKind.Unsupported;

    /// <summary>⭐ CE-4352 — a value shown, never written (a map entry's key or value).</summary>
    private sealed class ReadOnlyValueBinding : IValueBinding
    {
        private readonly object? _value;
        public ReadOnlyValueBinding(object? value) => _value = value;
        public Type ValueType => _value?.GetType() ?? typeof(object);
        public object? GetBoxed() => _value;
        public void SetBoxed(object? value) => throw new NotSupportedException("a map entry is read-only here");
        public bool TryGetSpan(out Span<byte> bytes) { bytes = default; return false; }
    }

    // ── array element node generation ─────────────────────────────────────

    /// <summary>
    /// Generates one child <see cref="EditNode"/> per element of <paramref name="cb"/>.
    /// Each element binding is retrieved via <see cref="IContainerBinding.GetElementBinding"/>
    /// and passed as <c>explicitBinding</c> to <see cref="BuildNode"/>. For struct/class
    /// element types, <see cref="BuildNode"/> will call <see cref="BuildChildren"/> with
    /// the element binding as <c>parentBinding</c> so that leaf fields inside the element
    /// are backed by <see cref="StructEdit.Core.Bindings.NestedMemberBinding"/>.
    /// </summary>
    private static List<EditNode> BuildArrayElements(
        IEditBuffer buffer,
        string parentPath,
        IContainerBinding cb,
        Type elemType,
        IdAllocator idAlloc,
        HashSet<object> visited,
        IReadOnlyList<IBufferViewProvider> providers,
        IReadOnlyDictionary<Type, ICustomFieldEditor> fieldEditors,
        EditContext? context,
        int containerNativeOffset = -1,
        int elementSize = 0,
        IReadOnlyList<Attribute>? elementAttributes = null)
    {
        int count = cb.Count;
        var result = new List<EditNode>(count);
        for (int i = 0; i < count; i++)
        {
            var elemBinding = cb.GetElementBinding(i);
            var elemPath = $"{parentPath}[{i}]";
            var elemName = $"[{i}]";
            int elemNativeOffset = containerNativeOffset >= 0
                ? containerNativeOffset + (i * elementSize)
                : -1;
            result.Add(BuildNode(buffer, elemPath, elemName, elemType,
                nativeOffset: elemNativeOffset, fi: null, pi: null,
                idAlloc, visited, providers, fieldEditors, context,
                explicitBinding: elemBinding,
                parentBinding: null,
                inheritedAttributes: elementAttributes));
        }
        return result;
    }

    // ── kind detection ─────────────────────────────────────────────────────

    private static EditNodeKind DetermineKind(Type t)
    {
        // ⭐ CE-6634 (found walking HROT tutorial T21) — a NULLABLE primitive (bool?, int?, float? …) takes its underlying kind: it was classified a
        //   Struct (Nullable<T> is a value type) with no children, so the form printed "null" where a checkbox / number belongs (a rule's
        //   Start active, Scored). The drawer draws bool? as (default) · Yes · No and a nullable number through its nullable cell.
        if (Nullable.GetUnderlyingType(t) is { } under && (under == typeof(bool) || IsNumericPrimitive(under))) return DetermineKind(under);
        if (t == typeof(bool)) return EditNodeKind.Boolean;
        if (t == typeof(string)) return EditNodeKind.String;
        if (t == typeof(Guid)) return EditNodeKind.Guid;
        if (t == typeof(DateTime)) return EditNodeKind.DateTime;
        if (t.IsEnum) return EditNodeKind.Enum;
        if (IsNumericPrimitive(t)) return EditNodeKind.Scalar;
        if (t.GetCustomAttribute<InlineArrayAttribute>() != null) return EditNodeKind.InlineArray;
        if (t.IsArray || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)))
            return EditNodeKind.DynamicArray;
        if (t.IsValueType) return EditNodeKind.Struct;      // covers record struct
        if (IsRecordClass(t)) return EditNodeKind.Record;
        if (t.IsClass) return EditNodeKind.Class;
        return EditNodeKind.Unsupported;
    }

    private static bool IsNumericPrimitive(Type t)
        => t == typeof(int) || t == typeof(uint)
        || t == typeof(long) || t == typeof(ulong)
        || t == typeof(short) || t == typeof(ushort)
        || t == typeof(byte) || t == typeof(sbyte)
        || t == typeof(float) || t == typeof(double)
        || t == typeof(decimal);

    private static bool IsRecordClass(Type t)
    {
        if (t.IsValueType) return false;
        return t.GetMethod("<Clone>$") != null
            || t.GetProperty("EqualityContract", BindingFlags.Instance | BindingFlags.NonPublic) != null;
    }

    // ── binding factory ────────────────────────────────────────────────────

    private static IValueBinding? CreateLeafBinding(IEditBuffer buffer, int nativeOffset,
        FieldInfo? fi, PropertyInfo? pi, Type valueType, IValueBinding? parentBinding = null)
    {
        if (fi == null && pi == null) return null;

        // When building managed nested members, use NestedMemberBinding so that struct
        // mutations are written back through the parent binding (copy-on-box correctness).
        if (!buffer.IsNative && parentBinding != null)
        {
            MemberInfo member = fi ?? (MemberInfo)pi!;
            return new NestedMemberBinding(member, parentBinding);
        }

        if (buffer.IsNative && fi != null)
        {
            if (!TryGetSizeOf(valueType, out int fieldSize)) return null;
            return new NativeFieldBinding((NativeStructEditBuffer)buffer, nativeOffset, fieldSize, valueType);
        }

        MemberInfo leafMember = fi ?? (MemberInfo)pi!;
        // ⭐ macros S3a ① — a member INHERITED by the root type (BindableNode.Bind on every predicate node) is the root's own member: the
        //   ManagedPropertyBinding below binds it on the boxed root. Only a member of an UNRELATED type is the hierarchy error.
        if (!buffer.IsNative && leafMember.DeclaringType?.IsAssignableFrom(buffer.ComponentType) != true && parentBinding == null)
        {
            throw new InvalidOperationException(
                $"STRUCTEDIT HIERARCHY ERROR: Attempting to bind nested member '{leafMember.Name}' on declaring type '{leafMember.DeclaringType?.Name}', but the root component is '{buffer.ComponentType.Name}' and no parent binding was provided. The document builder MUST flow the current node's binding down to its children during recursive traversal.");
        }
        if (buffer.IsNative && leafMember.DeclaringType != buffer.ComponentType)
        {
            return null;
        }

        // ⭐ CE-1023 — a COMPUTED property on a NATIVE root struct: read-modify-write the whole struct through the root binding.
        //   ⛔ A ManagedPropertyBinding over buffer.Box() would set the property on a throwaway copy — every write lost.
        if (buffer.IsNative && fi == null && pi != null)
            return new NestedMemberBinding(pi, buffer.CreateRootBinding());

        var owner = buffer.Box();
        if (fi != null) return new ManagedFieldBinding(fi, owner, buffer.MarkDirty);
        if (pi != null) return new ManagedPropertyBinding(pi, owner, buffer.MarkDirty);
        return null;
    }

    private static bool TryGetSizeOf(Type t, out int size)
    {
        try { size = RuntimeTypeOpsFactory.Get(t).SizeOf; return true; }
        catch { size = 0; return false; }
    }

    // ── type helpers ───────────────────────────────────────────────────────

    private static Type GetInlineArrayElementType(Type t)
    {
        var field = t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).FirstOrDefault();
        return field?.FieldType ?? typeof(byte);
    }

    private static Type GetArrayElementType(Type t)
    {
        if (t.IsArray) return t.GetElementType()!;
        if (t.IsGenericType) return t.GetGenericArguments()[0];
        return typeof(object);
    }

    // ── metadata ──────────────────────────────────────────────────────────

    private static EditNodeMetadata ReadMetadata(FieldInfo? fi, PropertyInfo? pi)
    {
        if (fi == null && pi == null) return EditNodeMetadata.Empty;
        // ⭐ CE-1023 — an auto-property's attributes live on the PROPERTY, not its backing field (both are passed then).
        var provider = (ICustomAttributeProvider?)pi ?? fi!;

        T? GetAttr<T>() where T : Attribute
            => provider.GetCustomAttributes(typeof(T), false).FirstOrDefault() as T;

        var range = GetAttr<EditRangeAttribute>();
        var unit  = GetAttr<EditUnitAttribute>();
        var dn    = GetAttr<EditDisplayNameAttribute>();
        var ih    = GetAttr<InlineArrayHintAttribute>();
        var fh    = GetAttr<FixedBufferHintAttribute>();

        // Collect all custom (non-StructEdit) attributes
        var allAttrs = provider.GetCustomAttributes(false);
        List<Attribute>? customAttrs = null;
        foreach (var obj in allAttrs)
        {
            if (obj is EditRangeAttribute
                || obj is EditUnitAttribute
                || obj is EditDisplayNameAttribute
                || obj is InlineArrayHintAttribute
                || obj is FixedBufferHintAttribute
                || obj is EditReadOnlyAttribute)
                continue;
            if (obj is Attribute attr)
            {
                customAttrs ??= new List<Attribute>();
                customAttrs.Add(attr);
            }
        }

        if (range == null && unit == null && dn == null && ih == null && fh == null
            && customAttrs == null)
            return EditNodeMetadata.Empty;

        return new EditNodeMetadata
        {
            Min            = range?.Min,
            Max            = range?.Max,
            Unit           = unit?.Unit,
            DisplayName    = dn?.Name,
            FixedLength    = ih?.Length ?? fh?.Length,
            CustomAttributes = customAttrs != null
                ? customAttrs
                : Array.Empty<Attribute>(),
        };
    }

    // ── scope filtering ────────────────────────────────────────────────────

    private static EditNode ApplyScope(EditNode fullRoot, EditScope scope)
    {
        if (scope.IncludedPaths.Count == 0) return fullRoot;

        var filtered = FilterNode(fullRoot, scope);
        if (filtered != null) return filtered;

        // root not retained — collect first retained level from children
        var topLevel = new List<EditNode>();
        CollectRetainedTopLevel(fullRoot, scope, topLevel);
        return topLevel.Count switch
        {
            0 => new EditNode(new EditNodeId(0), "$", "$", EditNodeKind.SelectionRoot, fullRoot.ClrType),
            1 => topLevel[0],
            _ => new EditNode(new EditNodeId(0), "$", "$", EditNodeKind.SelectionRoot, fullRoot.ClrType,
                     children: topLevel),
        };
    }

    private static void CollectRetainedTopLevel(EditNode node, EditScope scope, List<EditNode> result)
    {
        foreach (var child in node.Children)
        {
            var f = FilterNode(child, scope);
            if (f != null) result.Add(f);
            else CollectRetainedTopLevel(child, scope, result);
        }
    }

    private static EditNode? FilterNode(EditNode node, EditScope scope)
    {
        var paths = scope.IncludedPaths;

        bool isDirectMatch = paths.Any(p => p.Value == node.JsonPath);

        // ⭐ CE-4351 — a child is below its parent by "." (a field) OR "[" (an array / buffer element: "$.Entries[0]"); ⛔ testing "." alone dropped every
        //   element of a field-scoped open (the inspector's double-click on a fixed buffer opened "0 / 0 — fixed size")
        bool isDescendant = scope.IncludeChildren
            && paths.Any(p => node.JsonPath.StartsWith(p.Value + ".") || node.JsonPath.StartsWith(p.Value + "["));

        string ancestorPrefix = node.JsonPath == "$" ? "$." : node.JsonPath + ".";
        string ancestorIndex = node.JsonPath + "[";
        bool isAncestor = scope.IncludeParentsForContext
            && paths.Any(p => p.Value.StartsWith(ancestorPrefix) || p.Value.StartsWith(ancestorIndex));

        if (!isDirectMatch && !isDescendant && !isAncestor) return null;

        bool readOnly = isAncestor && !isDirectMatch && !isDescendant;

        // exact match + IncludeChildren=false: include node, strip children
        if (isDirectMatch && !scope.IncludeChildren)
        {
            return new EditNode(node.Id, node.Name, node.JsonPath, node.Kind, node.ClrType,
                node.Binding, null, node.Metadata, readOnly || node.IsReadOnly);
        }

        // recursively filter children
        var filteredChildren = new List<EditNode>();
        bool childrenChanged = false;
        foreach (var child in node.Children)
        {
            var fc = FilterNode(child, scope);
            if (fc == null) { childrenChanged = true; }
            else
            {
                filteredChildren.Add(fc);
                if (!ReferenceEquals(fc, child)) childrenChanged = true;
            }
        }

        if (!readOnly && !childrenChanged) return node;

        return new EditNode(node.Id, node.Name, node.JsonPath, node.Kind, node.ClrType,
            node.Binding, filteredChildren.Count > 0 ? filteredChildren : null,
            node.Metadata, readOnly || node.IsReadOnly);
    }
}
