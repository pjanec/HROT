using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.TestShared
{
    /// <summary>
    /// ⭐ <c>CE-3294</c> — walks every production assembly beside the test (as <see cref="TickModeProbe"/> does) and finds each concrete system
    /// that keeps ENTITIES in its own instance fields (a collection, tuple or array holding <see cref="Entity"/>). A system instance outlives a
    /// reload, and the editor's reload (<c>SoftClear</c>) hands the next run's entities the SAME handles — so such a system must forget at the
    /// world boundary: it calls <c>WorldEpoch.Moved</c> (read from its compiled code, its base classes included), or every such field carries
    /// a written exemption (scratch rebuilt each frame). 📄 <c>docs/blueprints/DESIGN_Paused_And_Stepped_Execution.md</c> §7f.
    /// </summary>
    public static class WorldBoundaryProbe
    {
        public sealed record Result(int Systems, int Holding, IReadOnlyList<string> Missing, IReadOnlyList<string> UnusedExemptions);

        /// <summary>Walks the tree. <paramref name="exempt"/>: <c>"Full.Type.Name._field"</c> → why it needs no reset.</summary>
        public static Result Walk(IReadOnlyDictionary<string, string> exempt)
        {
            int systems = 0, holding = 0;
            var missing = new List<string>();
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var asm in ProductionAssemblies())
                foreach (var type in LoadableTypes(asm))
                {
                    if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters) continue;
                    if (!typeof(IEcsModuleSystem).IsAssignableFrom(type)) continue;
                    systems++;
                    var fields = EntityFields(type).ToList();
                    if (fields.Count == 0) continue;
                    holding++;
                    var open = new List<string>();
                    foreach (var f in fields)
                    {
                        string key = f.DeclaringType!.FullName + "." + f.Name;
                        if (exempt.ContainsKey(key)) used.Add(key);
                        else if (!IsFrameScratch(f)) open.Add(f.Name);   // ⭐ R-4297 — the field says it is scratch, where it is written
                    }
                    if (open.Count > 0 && !CallsWorldEpochMoved(type))
                        missing.Add($"{type.FullName} [{string.Join(", ", open)}]");
                }
            return new Result(systems, holding, missing, exempt.Keys.Where(k => !used.Contains(k)).ToList());
        }

        /// <summary>⭐ R-4297 — the field carries <c>[FrameScratch]</c> (rebuilt before use every run) with a reason: it needs no reset.</summary>
        public static bool IsFrameScratch(FieldInfo f)
        {
            foreach (var a in f.GetCustomAttributes(false))
                if (a.GetType().FullName == "Fdp.Core.FrameScratchAttribute")
                    return a.GetType().GetProperty("Why")?.GetValue(a) is string why && !string.IsNullOrWhiteSpace(why);
            return false;
        }

        /// <summary>
        /// ⭐ R-4297 (④) — does <paramref name="type"/> (or a base) react to a world replacement in its compiled code: <c>WorldEpoch.Moved</c> / <c>Ended</c>, or the
        /// egress shared shape's <c>PublishedInstances&lt;T&gt;.OnFrame</c> (which forgets on <c>WorldEpoch.Moved</c>, CE-4007)?
        /// </summary>
        public static bool ReactsToWorldReplacement(Type type)
        {
            if (CallsWorldEpochMoved(type)) return true;
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    // ⭐ the owner's own re-derive entry point, called by its system (the ELM's OnWorldReplaced, driven by LifecycleSystem)
                    if (m.Name is "OnWorldReplaced" or "OnWorldBoundary" or "ForgetLastWorld") return true;
                    // ⭐ the shared shapes that follow the world themselves: the egress record (CE-4007) and the resumable counter (CE-3337, RestoresOf)
                    if (CallsPrefix(m, "Fdp.Network.Cyclone.Translators.PublishedInstances`1", "OnFrame")
                     || CallsPrefix(m, "Fdp.Toolkit.Replay.ResumableCounter`1", "Step")
                     || CallsName(m, "OnWorldReplaced") || CallsName(m, "OnWorldBoundary") || CallsName(m, "ForgetLastWorld")) return true;
                }
            return false;
        }

        private static bool CallsPrefix(MethodInfo method, string declaringType, string name) => Scan(method, t => t?.Name == name && t.DeclaringType?.IsGenericType == true
            && t.DeclaringType.GetGenericTypeDefinition().FullName == declaringType);

        private static bool CallsName(MethodInfo method, string name) => Scan(method, t => t?.Name == name);

        /// <summary>The instance fields of <paramref name="type"/> and its bases whose type holds an <see cref="Entity"/>.</summary>
        public static IEnumerable<FieldInfo> EntityFields(Type type)
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (f.FieldType != typeof(Entity) && !typeof(Delegate).IsAssignableFrom(f.FieldType) && Holds(f.FieldType, 0)) yield return f;   // a callback is no state
        }

        private static bool Holds(Type t, int depth)
        {
            if (depth > 4) return false;
            if (t == typeof(Entity)) return true;
            if (t.IsArray) return Holds(t.GetElementType()!, depth + 1);
            if (t.IsGenericType && t.GetGenericArguments().Any(x => Holds(x, depth + 1))) return true;
            return depth < 4 && t.IsNested && t.IsClass && OwnCache(t, depth);
        }

        /// <summary>⭐ CE-16015 — a system's own nested cache class (<c>LiftRide.Table</c>'s shape): its instance fields are the system's state. ⚠ Only a NESTED class — a shared
        /// service or another system held in a field is that type's own business.</summary>
        private static bool OwnCache(Type t, int depth)
        {
            if (typeof(Delegate).IsAssignableFrom(t)) return false;
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                if (!typeof(Delegate).IsAssignableFrom(f.FieldType) && Holds(f.FieldType, depth + 1)) return true;
            return false;
        }

        /// <summary>Does any method of <paramref name="type"/> or its bases call <c>WorldEpoch.Moved</c>? Read from the IL.</summary>
        public static bool CallsWorldEpochMoved(Type type)
        {
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (Calls(m, "Fdp.Toolkit.Replication.Services.WorldEpoch", "Moved")
                     || Calls(m, "Fdp.Toolkit.Replication.Services.WorldEpoch", "Ended")) return true;   // ⭐ D4 — Ended: forgets at a boundary, not at a restore
            return false;
        }

        private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => o.Value);

        private static bool Calls(MethodInfo method, string declaringType, string name)
            => Scan(method, target => target?.Name == name && target.DeclaringType?.FullName == declaringType);

        private static bool Scan(MethodInfo method, Func<MethodBase?, bool> match)
        {
            byte[]? il;
            try { il = method.GetMethodBody()?.GetILAsByteArray(); } catch { return false; }
            if (il == null) return false;
            int i = 0;
            while (i < il.Length)
            {
                short value = il[i] == 0xFE && i + 1 < il.Length ? (short)(0xFE00 | il[i + 1]) : il[i];
                if (!OpCodesByValue.TryGetValue(value, out var op)) return false;   // unknown byte: stop reading this body
                i += op.Size;
                if (op.OperandType == OperandType.InlineMethod && (op == OpCodes.Call || op == OpCodes.Callvirt))
                {
                    int token = BitConverter.ToInt32(il, i);
                    // ⭐ CE-4772 / CE-3803 — a method of a GENERIC type or method needs its arguments to resolve its tokens: without them every call read as none (the 12 drone-state egress translators).
                    //    ⛔ Resolve() THROWS, naming the type and member, rather than swallowing ArgumentException: a probe that turns "I could not resolve this" into "this field is unclassified" is why that sat red and unread.
                    if (match(Resolve(method, token))) return true;
                }
                i += OperandSize(op, il, i);
            }
            return false;
        }

        /// <summary>⭐ CE-4772 — the call target of <paramref name="token"/>, in <paramref name="method"/>'s generic context: without the declaring type's arguments a
        /// call on a field typed by them (<c>PublishedInstances&lt;TSample&gt;.OnFrame</c>) does not resolve. ⛔ An unresolvable target THROWS, naming it: swallowed,
        /// it read as "this owner never reacts".</summary>
        private static MethodBase? Resolve(MethodInfo method, int token)
        {
            var declaring = method.DeclaringType;
            try
            {
                return method.Module.ResolveMethod(token, declaring is { IsGenericType: true } ? declaring.GetGenericArguments() : null,
                                                   method.IsGenericMethod ? method.GetGenericArguments() : null);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException($"WorldBoundaryProbe cannot resolve call token 0x{token:X8} in {declaring?.FullName}.{method.Name}: {e.Message}", e);
            }
        }

        private static int OperandSize(OpCode op, byte[] il, int at) => op.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, at),
            _ => 4,
        };

        private static IEnumerable<Assembly> ProductionAssemblies()
        {
            var dir = AppContext.BaseDirectory;
            foreach (var path in Directory.EnumerateFiles(dir, "*.dll").OrderBy(p => p, StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                bool ours = name.StartsWith("Fdp.", StringComparison.Ordinal) || name.StartsWith("Hrot.", StringComparison.Ordinal)
                            || name.StartsWith("HrotStrideApp.", StringComparison.Ordinal);
                if (!ours || name.Contains("Test", StringComparison.Ordinal) || name.Contains("Example", StringComparison.Ordinal)) continue;
                Assembly? asm = null;
                try { asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name) ?? Assembly.LoadFrom(path); }
                catch (BadImageFormatException) { }
                if (asm != null) yield return asm;
            }
        }

        private static IEnumerable<Type> LoadableTypes(Assembly asm)
        {
            try { return asm.GetTypes(); }
            catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null)!; }
        }
    }
}
